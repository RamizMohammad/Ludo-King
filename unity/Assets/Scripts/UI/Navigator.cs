// Screens ("pages"), navigation with slide/fade transitions, modals and toasts.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public enum Transition { Slide, Fade, None }

    /// <summary>One full screen. Subclasses build their UI in Build().</summary>
    public abstract class Page
    {
        public RectTransform Root { get; internal set; }
        public CanvasGroup Group { get; internal set; }
        public bool Alive => Root != null;

        /// <summary>Background colour behind the page.</summary>
        public virtual Color Background => Theme.AppBg;

        public abstract void Build(RectTransform root);

        /// <summary>Called every time the page becomes the top page (also when returning to it).</summary>
        public virtual void OnShown() { }

        /// <summary>Called when another page covers this one.</summary>
        public virtual void OnHidden() { }

        /// <summary>Called once when the page is removed for good.</summary>
        public virtual void OnClosed() { }

        /// <summary>Android back button. Return true when handled.</summary>
        public virtual bool OnBack() => false;

        /// <summary>Called every frame while the page is on top.</summary>
        public virtual void Tick(float dt) { }

        /// <summary>Rebuilds the page's content in place.</summary>
        public void Rebuild()
        {
            if (!Alive) return;
            UI.Clear(Root);
            Build(Root);
        }
    }

    public class Navigator
    {
        readonly RectTransform layer;
        readonly List<Page> stack = new List<Page>();
        bool busy;

        public Navigator(RectTransform layer) { this.layer = layer; }

        public Page Top => stack.Count > 0 ? stack[stack.Count - 1] : null;
        public int Depth => stack.Count;

        /// <summary>Clears history and shows a page (used for tab switches and big jumps).</summary>
        public void SetRoot(Page page, Transition transition = Transition.Fade)
        {
            var old = new List<Page>(stack);
            stack.Clear();
            Show(page, transition, false);
            var top = old.Count > 0 ? old[old.Count - 1] : null;
            foreach (var p in old)
            {
                if (p == top) continue;
                Destroy(p);
            }
            if (top != null) Out(top, transition, false, true);
        }

        public void Push(Page page, Transition transition = Transition.Slide)
        {
            var top = Top;
            Show(page, transition, false);
            if (top != null)
            {
                top.OnHidden();
                Out(top, transition, false, false);
            }
        }

        /// <summary>Replaces the top page.</summary>
        public void Replace(Page page, Transition transition = Transition.Slide)
        {
            var top = Top;
            if (top != null) stack.RemoveAt(stack.Count - 1);
            Show(page, transition, false);
            if (top != null) Out(top, transition, false, true);
        }

        public bool Pop(Transition transition = Transition.Slide)
        {
            if (stack.Count <= 1) return false;
            var top = stack[stack.Count - 1];
            stack.RemoveAt(stack.Count - 1);
            var under = Top;
            under.Root.gameObject.SetActive(true);
            In(under, transition, true);
            under.OnShown();
            Out(top, transition, true, true);
            return true;
        }

        /// <summary>Back button: modals first, then the page, then the stack.</summary>
        public void Back()
        {
            if (Modal.CloseTop()) return;
            var top = Top;
            if (top != null && top.OnBack()) return;
            if (!Pop())
            {
                if (top is HomePage) Application.Quit();
                else SetRoot(new HomePage());
            }
        }

        public void Tick(float dt)
        {
            var top = Top;
            if (top != null && top.Alive)
            {
                try { top.Tick(dt); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        void Show(Page page, Transition transition, bool back)
        {
            var root = UI.Fill(UI.Node(layer, page.GetType().Name));
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = page.Background;
            bg.raycastTarget = true;
            page.Root = root;
            page.Group = root.gameObject.AddComponent<CanvasGroup>();
            stack.Add(page);
            try { page.Build(root); }
            catch (Exception e) { Debug.LogException(e); }
            In(page, transition, back);
            page.OnShown();
        }

        void In(Page page, Transition transition, bool back)
        {
            var rt = page.Root;
            rt.SetAsLastSibling();
            float w = layer.rect.width;
            page.Group.blocksRaycasts = true;
            if (transition == Transition.Slide)
            {
                if (back)
                {
                    // the page underneath slides back in from the left
                    rt.anchoredPosition = new Vector2(-w * 0.3f, 0);
                    page.Group.alpha = 0.6f;
                    Tween.Move(rt, Vector2.zero, 0.28f, Ease.OutCubic);
                    Tween.Fade(page.Group, 1, 0.2f);
                }
                else
                {
                    rt.anchoredPosition = new Vector2(w, 0);
                    page.Group.alpha = 1f;
                    Tween.Move(rt, Vector2.zero, 0.32f, Ease.OutCubic);
                }
            }
            else if (transition == Transition.Fade)
            {
                rt.anchoredPosition = Vector2.zero;
                page.Group.alpha = 0;
                rt.localScale = Vector3.one * 1.03f;
                Tween.Fade(page.Group, 1, 0.22f);
                Tween.Scale(rt, 1f, 0.26f, Ease.OutCubic);
            }
            else
            {
                rt.anchoredPosition = Vector2.zero;
                page.Group.alpha = 1;
            }
        }

        void Out(Page page, Transition transition, bool back, bool destroy)
        {
            var rt = page.Root;
            if (rt == null) return;
            page.Group.blocksRaycasts = false;
            float w = layer.rect.width;
            Action done = () =>
            {
                if (destroy) Destroy(page);
                else if (page.Root != null) page.Root.gameObject.SetActive(false);
            };
            if (transition == Transition.Slide)
            {
                if (back)
                {
                    rt.SetAsLastSibling();
                    Tween.Move(rt, new Vector2(w, 0), 0.26f, Ease.InOutCubic, 0, done);
                }
                else
                {
                    Tween.Move(rt, new Vector2(-w * 0.3f, 0), 0.32f, Ease.OutCubic, 0, done);
                    Tween.Fade(page.Group, 0.6f, 0.3f);
                }
            }
            else if (transition == Transition.Fade)
            {
                Tween.Fade(page.Group, 0, 0.18f, Ease.OutQuad, 0, done);
            }
            else done();
        }

        void Destroy(Page page)
        {
            try { page.OnClosed(); }
            catch (Exception e) { Debug.LogException(e); }
            if (page.Root != null) UnityEngine.Object.Destroy(page.Root.gameObject);
            page.Root = null;
        }
    }

    /// <summary>A dialog card over a dimmed screen.</summary>
    public sealed class Modal
    {
        static readonly List<Modal> open = new List<Modal>();

        public RectTransform Root;
        public VerticalLayoutGroup Body;
        public Action OnClosed;
        public bool Dismissable = true;
        CanvasGroup group;
        RectTransform card;
        bool closing;

        public static bool AnyOpen => open.Count > 0;

        /// <summary>Opens a dialog. Fill modal.Body with content.</summary>
        public static Modal Show(string title = null, string icon = null, Color? iconColor = null, bool dark = false, float width = 340)
        {
            var m = new Modal();
            var layer = App.I.OverlayLayer;
            m.Root = UI.Fill(UI.Node(layer, "modal"));
            m.group = m.Root.gameObject.AddComponent<CanvasGroup>();
            var scrim = UI.Img(m.Root, null, new Color(0.09f, 0.11f, 0.21f, 0.72f), "scrim", true);
            UI.Fill(scrim.rectTransform);
            var dismiss = scrim.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(() => { if (m.Dismissable) m.Close(); });

            var cardCol = UI.Column(m.Root, 14, UI.Pad(20, 20, 22, 20), TextAnchor.UpperCenter, "card");
            m.card = (RectTransform)cardCol.transform;
            float maxW = Mathf.Min(width, layer.rect.width - 32);
            UI.At(m.card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(maxW, 100), new Vector2(0.5f, 0.5f));
            var fit = cardCol.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UI.ShadowFor(cardCol.transform, 24, 18, -10, 0.35f);
            var bg = UI.Box(cardCol.transform, dark ? Theme.NavySoft : Color.white, 24, "bg", true);
            UI.Fill(bg.rectTransform);
            UI.Ignore(bg);
            m.Body = cardCol;

            if (icon != null)
            {
                var badge = UI.Img(cardCol.transform, Art.Circle, iconColor ?? Theme.Blue, "badge");
                UI.Size(badge, 64, 64);
                badge.preserveAspect = true;
                var ic = UI.Icon(badge.transform, icon, Color.white, 34);
                UI.At(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34));
            }
            if (title != null)
            {
                var t = UI.Label(cardCol.transform, title, Theme.Bold, 24, dark ? Color.white : Theme.Navy, TextAnchor.MiddleCenter, "title");
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            open.Add(m);
            m.group.alpha = 0;
            Tween.Fade(m.group, 1, 0.18f);
            m.card.localScale = Vector3.one * 0.86f;
            Tween.Scale(m.card, 1f, 0.26f, Ease.OutBack);
            AudioFx.Play(Sfx.Pop, 0.6f);
            return m;
        }

        public Text Message(string text, int size = 16)
        {
            var t = UI.Label(Body.transform, text, Theme.Semi, size, Theme.OnSurfaceVariant, TextAnchor.MiddleCenter, "message");
            return t;
        }

        public Button AddButton(string label, Btn style, Action onClick, string icon = null, bool closes = true)
        {
            return UI.Button3D(Body.transform, label, style, () =>
            {
                if (closes) Close();
                onClick?.Invoke();
            }, icon, 54, 18);
        }

        public void Close()
        {
            if (closing) return;
            closing = true;
            open.Remove(this);
            if (group == null) return;
            group.blocksRaycasts = false;
            Tween.Scale(card, 0.92f, 0.14f, Ease.OutQuad);
            Tween.Fade(group, 0, 0.14f, Ease.OutQuad, 0, () =>
            {
                if (Root != null) UnityEngine.Object.Destroy(Root.gameObject);
            });
            OnClosed?.Invoke();
        }

        public static bool CloseTop()
        {
            if (open.Count == 0) return false;
            var m = open[open.Count - 1];
            if (m.Dismissable) m.Close();
            return true;
        }

        public static void CloseAll()
        {
            foreach (var m in open.ToArray()) m.Close();
        }

        /// <summary>Yes / no question.</summary>
        public static Modal Confirm(string title, string message, string yes, Action onYes, string no = "Cancel",
            Btn yesStyle = Btn.Primary, string icon = null, Color? iconColor = null)
        {
            var m = Show(title, icon, iconColor);
            m.Message(message);
            UI.Gap(m.Body.transform, 4);
            m.AddButton(yes, yesStyle, onYes);
            m.AddButton(no, Btn.Light, null);
            return m;
        }

        public static Modal Alert(string title, string message, string ok = "OK", string icon = "info", Color? iconColor = null)
        {
            var m = Show(title, icon, iconColor);
            m.Message(message);
            UI.Gap(m.Body.transform, 4);
            m.AddButton(ok, Btn.Primary, null);
            return m;
        }
    }

    /// <summary>Short message sliding in at the top of the screen.</summary>
    public static class Toast
    {
        static RectTransform current;

        public static void Show(string message, bool error = false, string icon = null)
        {
            if (App.I == null || string.IsNullOrEmpty(message)) return;
            if (current != null) UnityEngine.Object.Destroy(current.gameObject);
            var layer = App.I.ToastLayer;
            var box = UI.Box(layer, error ? Theme.RedDeep : Theme.Navy, 22, "toast");
            var rt = box.rectTransform;
            current = rt;
            rt.anchorMin = new Vector2(0.5f, 1);
            rt.anchorMax = new Vector2(0.5f, 1);
            rt.pivot = new Vector2(0.5f, 1);
            var row = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            UI.SetRow(row, 8, UI.Pad(16, 18, 12, 12), TextAnchor.MiddleLeft);
            var fit = box.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UI.ShadowFor(box.transform, 22, 12, -6, 0.3f);
            UI.Icon(box.transform, icon ?? (error ? "info" : "check_circle"), error ? Color.white : Theme.Yellow, 22);
            var t = UI.Label(box.transform, message, Theme.Semi, 15, Color.white);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            var le = t.gameObject.AddComponent<LayoutElement>();
            float maxW = Mathf.Min(320, layer.rect.width - 80);
            le.preferredWidth = Mathf.Min(maxW, t.preferredWidth + 2);
            var cg = box.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            rt.anchoredPosition = new Vector2(0, 80);
            Tween.Move(rt, new Vector2(0, -12), 0.35f, Ease.OutBack);
            Tween.Run(0.3f, k => cg.alpha = 1 - k, Ease.OutQuad, 2.6f, () =>
            {
                if (rt != null) UnityEngine.Object.Destroy(rt.gameObject);
            }, rt);
            if (error) AudioFx.Play(Sfx.Error, 0.5f);
        }
    }

    /// <summary>Keeps its rect inside the phone's safe area (notches, rounded corners, nav bar).</summary>
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        Vector2Int lastSize;

        void Update() { Apply(); }

        public void Apply()
        {
            var safe = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (safe == last && size == lastSize) return;
            last = safe;
            lastSize = size;
            if (size.x <= 0 || size.y <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
            rt.anchorMax = new Vector2(safe.xMax / size.x, safe.yMax / size.y);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
