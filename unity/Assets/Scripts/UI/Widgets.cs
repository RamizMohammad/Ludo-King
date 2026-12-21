// Shared pieces of the screens: page frame with header and tab bar, loading and error states, effects.
using System;
using System.Collections.Generic;
using Ludo.Engine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ludo
{
    /// <summary>Header, scrolling content and optional bottom tab bar for a light page.</summary>
    public sealed class Frame
    {
        public RectTransform Header;
        public HorizontalLayoutGroup HeaderRow;
        public RectTransform Content;
        public ScrollRect Scroll;

        public const float HeaderHeight = 64;
        public const float TabHeight = 76;

        public static Frame Build(RectTransform root, string title, Action onBack = null, int tab = -1,
            bool coins = true, float spacing = 16)
        {
            var f = new Frame();
            float top = title != null ? HeaderHeight : 0;
            float bottom = tab >= 0 ? TabHeight : 0;
            var body = UI.Fill(UI.Node(root, "body"), 0, top, 0, bottom);
            f.Scroll = UI.Scroll(body, out f.Content, spacing, UI.Pad(16, 16, title != null ? 4 : 16, 28));
            if (title != null)
            {
                f.Header = UI.Strip(UI.Node(root, "header"), true, HeaderHeight);
                var bg = UI.Img(f.Header, null, Theme.AppBg, "bg");
                UI.Fill(bg.rectTransform);
                f.HeaderRow = UI.Row(f.Header, 10, UI.Pad(16, 16, 8, 8), TextAnchor.MiddleLeft);
                UI.Fill((RectTransform)f.HeaderRow.transform);
                if (onBack != null) UI.IconButton(f.HeaderRow.transform, "arrow_back", onBack, 42);
                var t = UI.Label(f.HeaderRow.transform, title, Theme.Bold, 24, Theme.Navy);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                UI.Size(t, -1, 40, 1);
                if (coins) Widgets.LiveCoins(f.HeaderRow.transform, false);
            }
            if (tab >= 0) Widgets.TabBar(root, tab);
            return f;
        }
    }

    public static class Widgets
    {
        static readonly string[] TabIcons = { "home", "dice", "group", "leaderboard", "person" };
        static readonly string[] TabNames = { "Home", "Play", "Friends", "Ranks", "Profile" };

        public static void OpenTab(int index)
        {
            Page page;
            switch (index)
            {
                case 1: page = new SetupPage(App.LastSetup, true); break;
                case 2: page = new FriendsPage(); break;
                case 3: page = new LeaderboardPage(); break;
                case 4: page = new ProfilePage(); break;
                default: page = new HomePage(); break;
            }
            App.I.Nav.SetRoot(page, Transition.Fade);
        }

        public static void TabBar(RectTransform root, int active)
        {
            var bar = UI.Strip(UI.Node(root, "tab-bar"), false, Frame.TabHeight);
            var shadow = UI.Img(bar, Art.Gradient(new Color(0.09f, 0.11f, 0.21f, 0f), new Color(0.09f, 0.11f, 0.21f, 0.08f)), Color.white, "shadow");
            shadow.preserveAspect = false;
            UI.Strip(shadow.rectTransform, true, 14, -14);
            var bg = UI.Img(bar, null, Color.white, "bg", true);
            UI.Fill(bg.rectTransform);
            var line = UI.Img(bar, null, Theme.A(Theme.OutlineVariant, 0.6f), "line");
            UI.Strip(line.rectTransform, true, 1);
            var row = UI.Row(bar, 0, UI.Pad(8, 8, 8, 10), TextAnchor.MiddleCenter);
            UI.Fill((RectTransform)row.transform);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            for (int i = 0; i < TabNames.Length; i++)
            {
                int idx = i;
                bool on = i == active;
                var cell = UI.Column(row.transform, 2, UI.Pad(0), TextAnchor.MiddleCenter, "tab-" + TabNames[i]);
                cell.childForceExpandWidth = false;
                UI.Size(cell, -1, -1, 1, 1);
                var pill = UI.Box(cell.transform, on ? Theme.BlueTint : Color.clear, 16, "pill");
                UI.Size(pill, 56, 32);
                var ic = UI.Icon(pill.transform, TabIcons[i], on ? Theme.Blue : Theme.Outline, 24);
                UI.At(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
                UI.Ignore(ic);
                var t = UI.Label(cell.transform, TabNames[i], Theme.Bold, 12, on ? Theme.Blue : Theme.Outline, TextAnchor.MiddleCenter);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                UI.Size(t, -1, 16);
                if (!on) UI.Tappable(cell, () => OpenTab(idx));
            }
        }

        /// <summary>Coin pill that follows the signed-in balance; tapping opens the store.</summary>
        public static Text LiveCoins(Transform parent, bool dark)
        {
            var t = UI.CoinPill(parent, Session.Coins, dark);
            var watcher = t.gameObject.AddComponent<CoinWatcher>();
            watcher.Label = t;
            var pill = t.transform.parent;
            UI.Tappable(pill.GetComponent<Image>(), () =>
            {
                if (!(App.I.Nav.Top is StorePage)) App.I.Nav.Push(new StorePage());
            });
            return t;
        }

        public static RectTransform Spinner(Transform parent, Color? color = null, float size = 40)
        {
            var holder = UI.Node(parent, "spinner");
            UI.Size(holder, -1, size + 24);
            var img = UI.Img(holder, Art.Icon("dice"), color ?? Theme.Blue, "dice");
            UI.At(img.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            img.gameObject.AddComponent<Spin>().DegreesPerSecond = -220f;
            return holder;
        }

        public static void ErrorState(Transform parent, string message, Action retry, bool dark = false)
        {
            var col = UI.Column(parent, 10, UI.Pad(16, 24), TextAnchor.MiddleCenter, "error");
            col.childForceExpandWidth = false;
            var ic = UI.Icon(col.transform, "cloud_off", dark ? Color.white : Theme.Outline, 44);
            var t = UI.Label(col.transform, message, Theme.Semi, 15, dark ? new Color(1, 1, 1, 0.8f) : Theme.OnSurfaceVariant, TextAnchor.MiddleCenter);
            UI.Size(t, 300, -1);
            if (retry != null)
            {
                var b = UI.Button3D(col.transform, "Try Again", Btn.Soft, retry, "refresh", 46, 16);
                UI.Size(b, 180, 46);
            }
        }

        public static void Empty(Transform parent, string icon, string message)
        {
            var col = UI.Column(parent, 8, UI.Pad(16, 20), TextAnchor.MiddleCenter, "empty");
            col.childForceExpandWidth = false;
            UI.Icon(col.transform, icon, Theme.OutlineVariant, 40);
            var t = UI.Label(col.transform, message, Theme.Semi, 15, Theme.Outline, TextAnchor.MiddleCenter);
            UI.Size(t, 300, -1);
        }

        /// <summary>Coins fly from a point to the top of the screen (after a reward).</summary>
        public static void CoinBurst(RectTransform from, int count = 10)
        {
            if (from == null || App.I == null) return;
            var layer = App.I.OverlayLayer;
            Vector3 start = from.position;
            var target = new Vector2(layer.rect.width * 0.25f, layer.rect.height * 0.5f - 40);
            for (int i = 0; i < count; i++)
            {
                var c = UI.Img(layer, Art.Coin, Color.white, "coin");
                var rt = c.rectTransform;
                rt.sizeDelta = new Vector2(30, 30);
                rt.position = start;
                Vector2 p0 = rt.anchoredPosition;
                Vector2 spread = p0 + new Vector2(UnityEngine.Random.Range(-70f, 70f), UnityEngine.Random.Range(20f, 110f));
                float delay = i * 0.04f;
                rt.localScale = Vector3.zero;
                Tween.Scale(rt, 1f, 0.25f, Ease.OutBack, delay);
                Tween.Run(0.75f, t =>
                {
                    Vector2 a = Vector2.Lerp(p0, spread, t);
                    Vector2 b = Vector2.Lerp(spread, target, t);
                    rt.anchoredPosition = Vector2.Lerp(a, b, t);
                }, Ease.InOutQuad, delay, () =>
                {
                    AudioFx.Play(Sfx.Coin, 0.35f, 1f + UnityEngine.Random.Range(-0.1f, 0.15f));
                    UnityEngine.Object.Destroy(rt.gameObject);
                }, rt);
            }
        }

        /// <summary>Confetti falling over the whole screen.</summary>
        public static void Confetti(RectTransform layer, int count = 70, float duration = 3.2f)
        {
            Color[] colors = { Theme.Blue, Theme.Red, Theme.Yellow, Theme.Green, Color.white, Theme.Hex("#8E5CF7") };
            float w = layer.rect.width, h = layer.rect.height;
            for (int i = 0; i < count; i++)
            {
                var c = UI.Img(layer, Art.Dot, colors[i % colors.Length], "confetti");
                var rt = c.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                float size = UnityEngine.Random.Range(7f, 13f);
                rt.sizeDelta = new Vector2(size, size * UnityEngine.Random.Range(0.45f, 1.1f));
                float x0 = UnityEngine.Random.Range(-w * 0.5f, w * 0.5f);
                float drift = UnityEngine.Random.Range(-60f, 60f);
                float spin = UnityEngine.Random.Range(-540f, 540f);
                float delay = UnityEngine.Random.Range(0f, 0.9f);
                float dur = duration * UnityEngine.Random.Range(0.7f, 1.1f);
                float sway = UnityEngine.Random.Range(1.5f, 3.5f);
                rt.anchoredPosition = new Vector2(x0, 20);
                Tween.Run(dur, t =>
                {
                    rt.anchoredPosition = new Vector2(x0 + drift * t + Mathf.Sin(t * Mathf.PI * sway) * 18f, 20 - (h + 60) * t);
                    rt.localRotation = Quaternion.Euler(0, 0, spin * t);
                }, Ease.InQuad, delay, () => UnityEngine.Object.Destroy(rt.gameObject), rt);
            }
        }

        /// <summary>Small stars bursting from a point (token reaching home, six rolled).</summary>
        public static void Sparkle(RectTransform at, Color color, int count = 10, float radius = 60)
        {
            if (at == null) return;
            var parent = (RectTransform)at.parent;
            for (int i = 0; i < count; i++)
            {
                var s = UI.Img(parent, Art.Icon("star"), color, "sparkle");
                var rt = s.rectTransform;
                rt.anchorMin = at.anchorMin;
                rt.anchorMax = at.anchorMax;
                rt.sizeDelta = new Vector2(16, 16);
                Vector2 p0 = at.anchoredPosition;
                float a = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.2f, 0.2f);
                Vector2 p1 = p0 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * UnityEngine.Random.Range(0.6f, 1.1f);
                rt.anchoredPosition = p0;
                Tween.Run(0.6f, t =>
                {
                    rt.anchoredPosition = Vector2.Lerp(p0, p1, t);
                    rt.localScale = Vector3.one * (1f - t * 0.8f);
                    s.color = new Color(color.r, color.g, color.b, 1f - t);
                }, Ease.OutCubic, 0, () => UnityEngine.Object.Destroy(rt.gameObject), rt);
            }
        }

        public static void HowToPlay()
        {
            var m = Modal.Show("How to Play", "help", Theme.Blue);
            string[] lines =
            {
                "<b>Roll a 6</b> to bring a token out of your yard.",
                "Move clockwise around the board, then up your colour's home column to the centre.",
                "<b>Land on a rival</b> to send it back to its yard. Stars and start squares are safe.",
                "A <b>6</b>, a capture or a token reaching home gives you another roll. Three 6s in a row end your turn.",
                "<b>Classic:</b> bring every token home. <b>Quick:</b> the first token home wins. <b>Master:</b> you must capture before entering your home column.",
            };
            foreach (var l in lines)
            {
                var row = UI.Row(m.Body.transform, 10, UI.Pad(0), TextAnchor.UpperLeft);
                var dot = UI.Img(row.transform, Art.Circle, Theme.Yellow, "dot");
                UI.Size(dot, 10, 10);
                var t = UI.Label(row.transform, l, Theme.Semi, 15, Theme.OnSurfaceVariant, TextAnchor.UpperLeft);
                UI.Size(t, -1, -1, 1);
            }
            UI.Gap(m.Body.transform, 4);
            m.AddButton("Got It", Btn.Primary, null);
        }
    }

    /// <summary>Keeps a coin label in step with the signed-in balance.</summary>
    public class CoinWatcher : MonoBehaviour
    {
        public Text Label;
        int shown = -1;

        void OnEnable()
        {
            Session.Changed += Refresh;
            Refresh();
        }

        void OnDisable() { Session.Changed -= Refresh; }

        void Refresh()
        {
            if (Label == null) return;
            int target = Session.Coins;
            if (shown < 0 || !gameObject.activeInHierarchy)
            {
                shown = target;
                Label.text = Fmt.Num(target);
                return;
            }
            int from = shown;
            shown = target;
            if (from == target) return;
            Tween.Run(0.6f, t => { if (Label != null) Label.text = Fmt.Num(Mathf.RoundToInt(Mathf.Lerp(from, target, t))); }, Ease.OutCubic, 0, null, Label);
            Tween.Punch(Label.transform.parent, 0.12f, 0.3f);
        }
    }

    /// <summary>Reports horizontal swipes (onboarding pages).</summary>
    public class Swipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<int> OnSwipe; // -1 = towards previous, +1 = towards next
        Vector2 start;

        public void OnBeginDrag(PointerEventData e) { start = e.position; }

        public void OnDrag(PointerEventData e) { }

        public void OnEndDrag(PointerEventData e)
        {
            var d = e.position - start;
            if (Mathf.Abs(d.x) > 60 && Mathf.Abs(d.x) > Mathf.Abs(d.y)) OnSwipe?.Invoke(d.x < 0 ? 1 : -1);
        }
    }
}
