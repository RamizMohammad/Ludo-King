// Helpers that build uGUI objects from code, so the whole interface lives in C# and needs no prefabs.
using System;
using Ludo.Engine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ludo
{
    public enum Btn { Primary, Danger, Success, Gold, Light, Soft, Dark }

    public static class UI
    {
        // ------------------------------------------------------------- nodes

        public static RectTransform Node(Transform parent, string name = "node")
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Stretches to fill the parent with insets (left, top, right, bottom).</summary>
        public static RectTransform Fill(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Places at an anchor point of the parent with a fixed size.</summary>
        public static RectTransform At(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        /// <summary>Full width strip pinned to the top or bottom of the parent.</summary>
        public static RectTransform Strip(RectTransform rt, bool top, float height, float offset = 0)
        {
            rt.anchorMin = new Vector2(0, top ? 1 : 0);
            rt.anchorMax = new Vector2(1, top ? 1 : 0);
            rt.pivot = new Vector2(0.5f, top ? 1 : 0);
            rt.sizeDelta = new Vector2(0, height);
            rt.anchoredPosition = new Vector2(0, top ? -offset : offset);
            return rt;
        }

        public static Image Img(Transform parent, Sprite sprite, Color color, string name = "image", bool raycast = false)
        {
            var rt = Node(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            img.preserveAspect = sprite != null;
            return img;
        }

        public static Image Icon(Transform parent, string icon, Color color, float size)
        {
            var img = Img(parent, Art.Icon(icon), color, "icon-" + icon);
            Size(img, size, size);
            return img;
        }

        /// <summary>A rounded rectangle (sliced sprite).</summary>
        public static Image Box(Transform parent, Color color, float radius, string name = "box", bool raycast = false)
        {
            var img = Img(parent, Art.Round(radius), color, name, raycast);
            img.type = Image.Type.Sliced;
            img.preserveAspect = false;
            return img;
        }

        public static Image Outline(Transform parent, Color color, float radius, float thickness = 1.5f)
        {
            var img = Img(parent, Art.RoundOutline(radius, thickness), color, "outline");
            img.type = Image.Type.Sliced;
            img.preserveAspect = false;
            Fill(img.rectTransform);
            Ignore(img);
            return img;
        }

        /// <summary>Soft drop shadow behind a rounded box. Add it first so it renders underneath.</summary>
        public static Image ShadowFor(Transform parent, float radius, float blur = 10, float y = -5, float alpha = 0.12f)
        {
            var img = Img(parent, Art.Shadow(radius, blur), new Color(0.09f, 0.11f, 0.21f, alpha), "shadow");
            img.type = Image.Type.Sliced;
            img.preserveAspect = false;
            Fill(img.rectTransform, -blur, -blur - y, -blur, -blur + y);
            Ignore(img);
            return img;
        }

        public static Text Label(Transform parent, string text, Font font, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, string name = "label")
        {
            var rt = Node(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1f;
            return t;
        }

        /// <summary>Single line text that shrinks to fit its box.</summary>
        public static Text Fit(Text t, int min = 10)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = t.fontSize;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        public static Shadow TextShadow(Graphic g, Color c, float dx = 0, float dy = -2)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = c;
            s.effectDistance = new Vector2(dx, dy);
            return s;
        }

        // ------------------------------------------------------------ layout

        public static RectOffset Pad(int all) => new RectOffset(all, all, all, all);

        public static RectOffset Pad(int horizontal, int vertical) => new RectOffset(horizontal, horizontal, vertical, vertical);

        public static RectOffset Pad(int left, int right, int top, int bottom) => new RectOffset(left, right, top, bottom);

        public static LayoutElement Size(Component c, float prefW = -1, float prefH = -1, float flexW = -1, float flexH = -1)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = prefW;
            le.preferredHeight = prefH;
            le.flexibleWidth = flexW;
            le.flexibleHeight = flexH;
            if (prefW >= 0) le.minWidth = prefW;
            if (prefH >= 0) le.minHeight = prefH;
            return le;
        }

        /// <summary>Takes the object out of its parent's layout group.</summary>
        public static void Ignore(Component c)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
        }

        public static VerticalLayoutGroup Column(Transform parent, float spacing = 0, RectOffset pad = null,
            TextAnchor align = TextAnchor.UpperLeft, string name = "column")
        {
            var rt = Node(parent, name);
            return SetColumn(rt.gameObject.AddComponent<VerticalLayoutGroup>(), spacing, pad, align);
        }

        public static VerticalLayoutGroup SetColumn(VerticalLayoutGroup g, float spacing, RectOffset pad, TextAnchor align)
        {
            g.spacing = spacing;
            g.padding = pad ?? new RectOffset();
            g.childAlignment = align;
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = true;
            g.childForceExpandHeight = false;
            return g;
        }

        public static HorizontalLayoutGroup Row(Transform parent, float spacing = 0, RectOffset pad = null,
            TextAnchor align = TextAnchor.MiddleLeft, string name = "row")
        {
            var rt = Node(parent, name);
            return SetRow(rt.gameObject.AddComponent<HorizontalLayoutGroup>(), spacing, pad, align);
        }

        public static HorizontalLayoutGroup SetRow(HorizontalLayoutGroup g, float spacing, RectOffset pad, TextAnchor align)
        {
            g.spacing = spacing;
            g.padding = pad ?? new RectOffset();
            g.childAlignment = align;
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = false;
            g.childForceExpandHeight = false;
            return g;
        }

        /// <summary>Grows to fill leftover space in a row or column.</summary>
        public static RectTransform Spacer(Transform parent, float flexible = 1, float fixedSize = 0)
        {
            var rt = Node(parent, "spacer");
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = flexible;
            le.flexibleHeight = flexible;
            le.preferredHeight = fixedSize;
            le.preferredWidth = fixedSize;
            le.minHeight = fixedSize;
            le.minWidth = fixedSize;
            return rt;
        }

        public static RectTransform Gap(Transform parent, float size) => Spacer(parent, 0, size);

        /// <summary>A vertical scroll view filling its parent. Add children to content.</summary>
        public static ScrollRect Scroll(RectTransform parent, out RectTransform content, float spacing = 16,
            RectOffset pad = null, string name = "scroll")
        {
            var root = Fill(Node(parent, name));
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Fill(Node(root, "viewport"));
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            content = Node(viewport, "content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            content.anchoredPosition = Vector2.zero;
            SetColumn(content.gameObject.AddComponent<VerticalLayoutGroup>(), spacing, pad ?? Pad(16, 16, 16, 24), TextAnchor.UpperCenter);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.12f;
            scroll.scrollSensitivity = 24f;
            scroll.decelerationRate = 0.12f;
            return scroll;
        }

        /// <summary>A horizontal scroll strip of fixed height.</summary>
        public static ScrollRect HScroll(Transform parent, float height, out RectTransform content, float spacing = 12, RectOffset pad = null)
        {
            var root = Node(parent, "hscroll");
            Size(root, -1, height);
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Fill(Node(root, "viewport"));
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            content = Node(viewport, "content");
            content.anchorMin = new Vector2(0, 0);
            content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 0.5f);
            content.sizeDelta = Vector2.zero;
            var row = SetRow(content.gameObject.AddComponent<HorizontalLayoutGroup>(), spacing, pad ?? Pad(0), TextAnchor.MiddleLeft);
            row.childControlHeight = true;
            row.childForceExpandHeight = true;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            return scroll;
        }

        // --------------------------------------------------------- controls

        public static void Colors(Btn style, out Color face, out Color lip, out Color text)
        {
            switch (style)
            {
                case Btn.Danger: face = Theme.Red; lip = Theme.RedDeep; text = Color.white; break;
                case Btn.Success: face = Theme.Green; lip = Theme.GreenDeep; text = Color.white; break;
                case Btn.Gold: face = Theme.Yellow; lip = Theme.YellowLip; text = Theme.Navy; break;
                case Btn.Light: face = Color.white; lip = Theme.OutlineVariant; text = Theme.Navy; break;
                case Btn.Soft: face = Theme.SurfaceLow; lip = Theme.SurfaceHigh; text = Theme.Primary; break;
                case Btn.Dark: face = Theme.NavySoft; lip = Theme.Hex("#0D1124"); text = Color.white; break;
                default: face = Theme.Blue; lip = Theme.BlueDeep; text = Color.white; break;
            }
        }

        /// <summary>The design system's chunky button: a face sitting on a darker lip that presses down.</summary>
        public static Button Button3D(Transform parent, string label, Btn style, Action onClick, string icon = null,
            float height = 56, int fontSize = 18, float radius = 16)
        {
            Color face, lip, text;
            Colors(style, out face, out lip, out text);
            var root = Node(parent, "button-" + label);
            Size(root, -1, height);
            var lipImg = root.gameObject.AddComponent<Image>();
            lipImg.sprite = Art.Round(radius);
            lipImg.type = Image.Type.Sliced;
            lipImg.color = lip;
            var faceImg = Box(root, face, radius, "face");
            Fill(faceImg.rectTransform, 0, 0, 0, 4);
            var gloss = Box(faceImg.transform, new Color(1, 1, 1, 0.16f), radius, "gloss");
            var gr = gloss.rectTransform;
            gr.anchorMin = new Vector2(0, 0.5f);
            gr.anchorMax = new Vector2(1, 1);
            gr.offsetMin = new Vector2(3, 0);
            gr.offsetMax = new Vector2(-3, -3);
            var content = Row(faceImg.transform, 8, Pad(14, 4), TextAnchor.MiddleCenter, "content");
            Fill((RectTransform)content.transform);
            if (!string.IsNullOrEmpty(icon)) Icon(content.transform, icon, text, fontSize + 6);
            if (!string.IsNullOrEmpty(label))
            {
                var t = Label(content.transform, label, Theme.Bold, fontSize, text, TextAnchor.MiddleCenter);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (style == Btn.Primary || style == Btn.Danger || style == Btn.Success || style == Btn.Dark)
                    TextShadow(t, new Color(0, 0, 0, 0.18f), 0, -1.5f);
            }
            var btn = root.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = lipImg;
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            var fx = root.gameObject.AddComponent<PressFx>();
            fx.Face = faceImg.rectTransform;
            fx.Depth = 3;
            if (onClick != null) btn.onClick.AddListener(() => { AudioFx.Play(Sfx.Click); onClick(); });
            return btn;
        }

        /// <summary>Round icon button (white disc with an icon).</summary>
        public static Button IconButton(Transform parent, string icon, Action onClick, float size = 44,
            Color? bg = null, Color? fg = null, string name = null)
        {
            var root = Node(parent, name ?? "icon-button-" + icon);
            Size(root, size, size);
            var lip = root.gameObject.AddComponent<Image>();
            lip.sprite = Art.Round(size * 0.5f);
            lip.type = Image.Type.Sliced;
            var face = bg ?? Color.white;
            lip.color = Color.Lerp(face, Theme.Navy, 0.22f);
            var faceImg = Box(root, face, size * 0.5f, "face");
            Fill(faceImg.rectTransform, 0, 0, 0, 3);
            var ic = Icon(faceImg.transform, icon, fg ?? Theme.Navy, size * 0.52f);
            At(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.52f, size * 0.52f));
            var btn = root.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = lip;
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            var fx = root.gameObject.AddComponent<PressFx>();
            fx.Face = faceImg.rectTransform;
            fx.Depth = 2;
            if (onClick != null) btn.onClick.AddListener(() => { AudioFx.Play(Sfx.Click); onClick(); });
            return btn;
        }

        /// <summary>Makes any object tappable with a light squash.</summary>
        public static Button Tappable(Component c, Action onClick, bool sound = true)
        {
            var g = c.GetComponent<Graphic>();
            if (g == null)
            {
                g = c.gameObject.AddComponent<Image>();
                g.color = new Color(0, 0, 0, 0);
            }
            g.raycastTarget = true;
            var btn = c.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = g;
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            c.gameObject.AddComponent<PressScale>();
            if (onClick != null) btn.onClick.AddListener(() => { if (sound) AudioFx.Play(Sfx.Click); onClick(); });
            return btn;
        }

        /// <summary>White card with soft shadow, rounded corners and a hairline border. Returns the card's column.</summary>
        public static VerticalLayoutGroup Card(Transform parent, float spacing = 12, RectOffset pad = null, float radius = 20,
            Color? color = null, string name = "card", bool border = true)
        {
            var col = Column(parent, spacing, pad ?? Pad(16), TextAnchor.UpperLeft, name);
            ShadowFor(col.transform, radius, 12, -6, 0.10f);
            var bg = Box(col.transform, color ?? Color.white, radius, "bg");
            Fill(bg.rectTransform);
            Ignore(bg);
            if (border) Outline(col.transform, new Color(0.76f, 0.78f, 0.84f, 0.55f), radius, 1.2f);
            return col;
        }

        /// <summary>Card whose background is a vertical gradient (hero banners).</summary>
        public static VerticalLayoutGroup GradientCard(Transform parent, Color top, Color bottom, float spacing = 10,
            RectOffset pad = null, float radius = 24, string name = "hero")
        {
            var col = Column(parent, spacing, pad ?? Pad(20), TextAnchor.UpperLeft, name);
            ShadowFor(col.transform, radius, 14, -8, 0.22f);
            var mask = Box(col.transform, Color.white, radius, "mask");
            Fill(mask.rectTransform);
            Ignore(mask);
            var m = mask.gameObject.AddComponent<Mask>();
            m.showMaskGraphic = true;
            var grad = Img(mask.transform, Art.Gradient(top, bottom), Color.white, "gradient");
            grad.preserveAspect = false;
            Fill(grad.rectTransform);
            return col;
        }

        /// <summary>Rounded pill with text (badges, chips). Sizes itself to its text.</summary>
        public static Image Pill(Transform parent, string text, Color bg, Color fg, int fontSize = 12, Font font = null,
            string icon = null, float height = 24)
        {
            parent = Hug(parent);
            var box = Box(parent, bg, height * 0.5f, "pill");
            var row = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            SetRow(row, 4, Pad(10, 0), TextAnchor.MiddleCenter);
            FitIfFree(box);
            Size(box, -1, height);
            if (icon != null) Icon(box.transform, icon, fg, fontSize + 4);
            var t = Label(box.transform, text, font ?? Theme.Bold, fontSize, fg, TextAnchor.MiddleCenter);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return box;
        }

        /// <summary>Inside a column, wraps the next element in a row so it keeps its own width instead of stretching.</summary>
        static Transform Hug(Transform parent)
        {
            var col = parent.GetComponent<VerticalLayoutGroup>();
            if (col == null) return parent;
            var wrap = Row(parent, 0, Pad(0), col.childAlignment == TextAnchor.UpperCenter || col.childAlignment == TextAnchor.MiddleCenter
                ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, "hug");
            return wrap.transform;
        }

        /// <summary>Lets an element size itself when no layout group controls it.</summary>
        static void FitIfFree(Component c)
        {
            var parent = c.transform.parent;
            if (parent != null && parent.GetComponent<LayoutGroup>() != null) return;
            var fitter = c.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        /// <summary>Coin balance pill. Returns the number text so it can be updated.</summary>
        public static Text CoinPill(Transform parent, int coins, bool dark = false)
        {
            var box = Box(parent, dark ? new Color(1, 1, 1, 0.1f) : Color.white, 18, "coins");
            Size(box, -1, 36);
            var row = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            SetRow(row, 6, Pad(6, 14, 0, 0), TextAnchor.MiddleLeft);
            FitIfFree(box);
            if (!dark) Outline(box.transform, Theme.A(Theme.OutlineVariant, 0.8f), 18, 1.2f);
            var coin = Img(box.transform, Art.Coin, Color.white, "coin");
            Size(coin, 26, 26);
            var t = Label(box.transform, Fmt.Num(coins), Theme.Mono, 15, dark ? Color.white : Theme.Navy, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        /// <summary>Round avatar with initials, an optional frame and level badge.</summary>
        public static RectTransform Avatar(Transform parent, string name, PlayerColor color, float size,
            string frame = null, int level = 0, bool ring = true)
        {
            var root = Node(parent, "avatar");
            Size(root, size, size);
            var shadow = Img(root, Art.Circle, new Color(0.09f, 0.11f, 0.21f, 0.18f), "shadow");
            At(shadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -size * 0.04f), new Vector2(size, size));
            if (ring)
            {
                var outer = Img(root, Art.Circle, Color.white, "ring");
                At(outer.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            }
            float inner = ring ? size * 0.86f : size;
            var disc = Img(root, Art.Circle, Theme.Main(color), "disc");
            At(disc.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(inner, inner));
            var hl = Img(root, Art.Circle, new Color(1, 1, 1, 0.18f), "highlight");
            At(hl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-inner * 0.12f, inner * 0.14f), new Vector2(inner * 0.6f, inner * 0.6f));
            var t = Label(root, Initials(name), Theme.Display, Mathf.RoundToInt(size * 0.42f), Theme.On(color), TextAnchor.MiddleCenter, "initials");
            Fill(t.rectTransform);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var frameSprite = Art.Frame(frame);
            if (frameSprite != null)
            {
                var f = Img(root, frameSprite, Color.white, "frame");
                At(f.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 1.22f, size * 1.22f));
            }
            if (level > 0)
            {
                float b = Mathf.Max(20, size * 0.36f);
                var badge = Img(root, Art.Circle, Theme.Yellow, "level");
                At(badge.rectTransform, new Vector2(1, 0), new Vector2(b * 0.15f, -b * 0.1f), new Vector2(b, b), new Vector2(1, 0));
                var bt = Label(badge.transform, level.ToString(), Theme.Bold, Mathf.RoundToInt(b * 0.5f), Theme.Navy, TextAnchor.MiddleCenter);
                Fill(bt.rectTransform);
                bt.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            return root;
        }

        public static string Initials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            var parts = name.Trim().Split(new[] { ' ', '_', '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2) return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpperInvariant();
            return parts[0].Substring(0, Mathf.Min(2, parts[0].Length)).ToUpperInvariant();
        }

        /// <summary>Thin progress bar. Returns the fill image (set fillAmount).</summary>
        public static Image Bar(Transform parent, float value, Color fill, Color track, float height = 8)
        {
            var bg = Box(parent, track, height * 0.5f, "bar");
            Size(bg, -1, height);
            var f = Box(bg.transform, fill, height * 0.5f, "fill");
            var rt = f.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(value), 1);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return f;
        }

        public static void SetBar(Image fill, float value)
        {
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(value), 1);
        }

        /// <summary>Segmented control. Returns a setter for the selected index.</summary>
        public static Action<int> Segments(Transform parent, string[] labels, int selected, Action<int> onSelect,
            float height = 44, Color? active = null)
        {
            var bg = Box(parent, Theme.SurfaceMid, 14, "segments");
            Size(bg, -1, height);
            var row = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            SetRow(row, 4, Pad(4), TextAnchor.MiddleCenter);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            var faces = new Image[labels.Length];
            var texts = new Text[labels.Length];
            Color on = active ?? Theme.Blue;
            Action<int> set = null;
            set = i =>
            {
                for (int k = 0; k < faces.Length; k++)
                {
                    faces[k].color = k == i ? on : new Color(1, 1, 1, 0);
                    texts[k].color = k == i ? Color.white : Theme.OnSurfaceVariant;
                }
            };
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                var face = Box(bg.transform, Color.clear, 11, "segment");
                Size(face, -1, -1, 1, 1);
                var t = Label(face.transform, labels[i], Theme.Bold, 15, Theme.OnSurfaceVariant, TextAnchor.MiddleCenter);
                Fill(t.rectTransform);
                Fit(t, 10);
                faces[i] = face;
                texts[i] = t;
                Tappable(face, () => { set(idx); onSelect?.Invoke(idx); });
            }
            set(selected);
            return set;
        }

        /// <summary>On/off switch. Returns the toggle setter.</summary>
        public static Action<bool> Switch(Transform parent, bool value, Action<bool> onChange)
        {
            var track = Box(parent, Theme.OutlineVariant, 16, "switch");
            Size(track, 56, 32);
            var knob = Img(track.transform, Art.Circle, Color.white, "knob");
            var kr = knob.rectTransform;
            At(kr, new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(24, 24), new Vector2(0, 0.5f));
            bool state = value;
            Action<bool> apply = v =>
            {
                state = v;
                track.color = v ? Theme.Green : Theme.OutlineVariant;
                Tween.Run(0.18f, t => kr.anchoredPosition = new Vector2(Mathf.Lerp(kr.anchoredPosition.x, v ? 28 : 4, t), 0), Ease.OutCubic, 0, null, kr);
            };
            apply(value);
            Tappable(track, () => { apply(!state); onChange?.Invoke(state); });
            return apply;
        }

        /// <summary>Single line text input in the design's rounded style.</summary>
        public static InputField Input(Transform parent, string placeholder, string value = "", int maxLength = 32,
            InputField.ContentType type = InputField.ContentType.Standard, bool mono = false)
        {
            var bg = Box(parent, Theme.SurfaceLow, 14, "input", true);
            Size(bg, -1, 52);
            Outline(bg.transform, Theme.OutlineVariant, 14, 1.4f);
            var text = Label(bg.transform, "", mono ? Theme.Mono : Theme.Semi, 17, Theme.Navy, TextAnchor.MiddleLeft, "text");
            Fill(text.rectTransform, 16, 4, 16, 4);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.supportRichText = false;
            var ph = Label(bg.transform, placeholder, Theme.Semi, 17, Theme.Outline, TextAnchor.MiddleLeft, "placeholder");
            Fill(ph.rectTransform, 16, 4, 16, 4);
            var input = bg.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = text;
            input.placeholder = ph;
            input.characterLimit = maxLength;
            input.contentType = type;
            input.lineType = InputField.LineType.SingleLine;
            input.customCaretColor = true;
            input.caretColor = Theme.Blue;
            input.selectionColor = Theme.A(Theme.Blue, 0.3f);
            input.text = value ?? "";
            return input;
        }

        public static Text SectionTitle(Transform parent, string title, string right = null)
        {
            var row = Row(parent, 8, Pad(4, 4, 8, 0), TextAnchor.MiddleLeft, "section");
            var t = Label(row.transform, title, Theme.Bold, 20, Theme.Navy);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Size(t, -1, 28, 1);
            if (right != null)
            {
                var r = Label(row.transform, right, Theme.Bold, 13, Theme.Primary, TextAnchor.MiddleRight);
                r.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            return t;
        }

        /// <summary>Full screen background colour or gradient behind a page.</summary>
        public static Image Background(RectTransform page, Color top, Color bottom)
        {
            var img = Img(page, Art.Gradient(top, bottom), Color.white, "background", true);
            img.preserveAspect = false;
            Fill(img.rectTransform);
            img.transform.SetAsFirstSibling();
            return img;
        }

        /// <summary>Removes all children.</summary>
        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }
    }

    /// <summary>Moves a button's face down while pressed, like a physical key.</summary>
    public class PressFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform Face;
        public float Depth = 3;
        bool down;

        public void OnPointerDown(PointerEventData e)
        {
            var sel = GetComponent<Selectable>();
            if (sel != null && !sel.interactable) return;
            Set(true);
        }

        public void OnPointerUp(PointerEventData e) { Set(false); }

        public void OnPointerExit(PointerEventData e) { Set(false); }

        void Set(bool pressed)
        {
            if (Face == null || pressed == down) return;
            down = pressed;
            Face.offsetMax = new Vector2(Face.offsetMax.x, pressed ? -Depth : 0);
            Face.offsetMin = new Vector2(Face.offsetMin.x, pressed ? 4 - Depth : 4);
            if (Face.offsetMin.y < 0) Face.offsetMin = new Vector2(Face.offsetMin.x, 0);
        }

        void OnDisable()
        {
            if (down) Set(false);
        }
    }

    /// <summary>Shrinks slightly while pressed.</summary>
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float Scale = 0.96f;
        bool down;

        public void OnPointerDown(PointerEventData e) { down = true; transform.localScale = Vector3.one * Scale; }

        public void OnPointerUp(PointerEventData e) { Release(); }

        public void OnPointerExit(PointerEventData e) { Release(); }

        void Release()
        {
            if (!down) return;
            down = false;
            transform.localScale = Vector3.one;
        }
    }

    /// <summary>Formatting helpers.</summary>
    public static class Fmt
    {
        public static string Num(int n) => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        public static string Short(int n)
        {
            if (n >= 1000000) return (n / 1000000f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "M";
            if (n >= 1000) return (n / 1000f).ToString(n % 1000 == 0 ? "0" : "0.#", System.Globalization.CultureInfo.InvariantCulture) + "K";
            return n.ToString();
        }

        public static string Signed(int n) => (n > 0 ? "+" : n < 0 ? "−" : "") + Num(Mathf.Abs(n));

        public static string Ordinal(int n)
        {
            switch (n)
            {
                case 1: return "1st";
                case 2: return "2nd";
                case 3: return "3rd";
                default: return n + "th";
            }
        }

        public static string Ago(DateTime utc)
        {
            var span = DateTime.UtcNow - utc;
            if (span.TotalMinutes < 1) return "just now";
            if (span.TotalMinutes < 60) return (int)span.TotalMinutes + " min ago";
            if (span.TotalHours < 24) return (int)span.TotalHours + (span.TotalHours < 2 ? " hour ago" : " hours ago");
            if (span.TotalDays < 7) return (int)span.TotalDays + ((int)span.TotalDays == 1 ? " day ago" : " days ago");
            return utc.ToLocalTime().ToString("d MMM");
        }
    }
}
