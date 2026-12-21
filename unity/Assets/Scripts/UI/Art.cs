// Sprites. Pictures (icons, dice, tokens, boards...) are PNGs in Assets/Resources/Art drawn by
// Tools/generate_art.py. Rounded panels and shadows are drawn here at run time so any corner radius works.
using System.Collections.Generic;
using Ludo.Engine;
using UnityEngine;

namespace Ludo
{
    public static class Art
    {
        // Procedural sprites are drawn at this many pixels per UI unit, so they stay sharp on phones.
        const int K = 3;

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>A sprite from Assets/Resources/Art, e.g. "Icons/home".</summary>
        public static Sprite Get(string path)
        {
            Sprite s;
            if (cache.TryGetValue(path, out s) && s != null) return s;
            s = Resources.Load<Sprite>("Art/" + path);
            if (s == null)
            {
                // The texture was imported as a plain texture: make a sprite from it.
                var tex = Resources.Load<Texture2D>("Art/" + path);
                if (tex != null)
                    s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (s == null)
            {
                Debug.LogWarning("Missing art: " + path);
                s = Round(4);
            }
            cache[path] = s;
            return s;
        }

        public static Sprite Icon(string name) => Get("Icons/" + name);

        public static Sprite Coin => Get("coin");

        public static Sprite Dice(string skin, int value)
            => Get("Dice/dice_" + Skin(skin, "dice", "classic") + "_" + Mathf.Clamp(value, 1, 6));

        public static Sprite Token(string skin, PlayerColor color)
            => Get("Tokens/token_" + Skin(skin, "tokens", "classic") + "_" + Rules.Key(color));

        public static Sprite Board(string skin) => Get("Board/board_" + Skin(skin, "board", "classic"));

        public static Sprite Frame(string frame)
        {
            var key = Skin(frame, "frame", "none");
            return key == "none" ? null : Get("Frames/frame_" + key);
        }

        /// <summary>"dice_ember" -> "ember"; unknown values fall back.</summary>
        public static string Skin(string itemId, string slot, string fallback)
        {
            if (string.IsNullOrEmpty(itemId)) return fallback;
            var prefix = slot + "_";
            return itemId.StartsWith(prefix) ? itemId.Substring(prefix.Length) : fallback;
        }

        /// <summary>Picture for a reaction emoji sent by the server.</summary>
        public static Sprite Sticker(string emoji)
        {
            switch (emoji)
            {
                case "👍": return Get("Stickers/thumbs");
                case "😂": return Get("Stickers/laugh");
                case "😮": return Get("Stickers/wow");
                case "😡": return Get("Stickers/angry");
                case "🎉": return Get("Stickers/party");
                case "😢": return Get("Stickers/sad");
                case "🔥": return Get("Stickers/fire");
                case "👋": return Get("Stickers/wave");
                case "🙏": return Get("Stickers/thanks");
                case "😎": return Get("Stickers/cool");
                default: return Get("Stickers/thumbs");
            }
        }

        public static readonly string[] Reactions = { "👍", "😂", "😮", "😡", "🎉", "😢", "🔥", "👋", "🙏", "😎" };

        // ------------------------------------------------------------ procedural

        /// <summary>White rounded rectangle, 9-sliced, corner radius in UI units.</summary>
        public static Sprite Round(float radius)
        {
            radius = Mathf.Max(1f, Mathf.Round(radius));
            var key = "round:" + radius;
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            int R = Mathf.CeilToInt(radius * K);
            int size = R * 2 + 4;
            var r = new Raster(size, size);
            float h = size * 0.5f;
            r.Fill(Shape.Box(h, h, h - 0.5f, h - 0.5f, R), Color.white);
            s = Sliced(r, R + 2, "round" + radius);
            cache[key] = s;
            return s;
        }

        /// <summary>Rounded outline ring, 9-sliced.</summary>
        public static Sprite RoundOutline(float radius, float thickness)
        {
            radius = Mathf.Max(1f, Mathf.Round(radius));
            var key = "outline:" + radius + ":" + thickness;
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            int R = Mathf.CeilToInt(radius * K);
            int size = R * 2 + 4;
            var r = new Raster(size, size);
            float h = size * 0.5f;
            float t = thickness * K;
            r.Fill(Shape.Outline(Shape.Box(h, h, h - 0.5f - t * 0.5f, h - 0.5f - t * 0.5f, R - t * 0.5f), t), Color.white);
            s = Sliced(r, R + 2, "outline" + radius);
            cache[key] = s;
            return s;
        }

        /// <summary>Soft shadow for a rounded panel. Draw it larger than the panel by blur on every side.</summary>
        public static Sprite Shadow(float radius, float blur)
        {
            var key = "shadow:" + radius + ":" + blur;
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            int R = Mathf.CeilToInt(radius * K);
            int B = Mathf.CeilToInt(blur * K);
            int size = (R + B) * 2 + 8;
            var r = new Raster(size, size);
            float h = size * 0.5f;
            r.Glow(Shape.Box(h, h, h - B - 4, h - B - 4, R), Color.white, B * 1.6f);
            s = Sliced(r, R + B + 4, "shadow" + radius);
            cache[key] = s;
            return s;
        }

        public static Sprite Circle
        {
            get
            {
                Sprite s;
                if (cache.TryGetValue("circle", out s) && s != null) return s;
                var r = new Raster(192, 192);
                r.Fill(Shape.Circle(96, 96, 95), Color.white);
                s = Simple(r, "circle");
                cache["circle"] = s;
                return s;
            }
        }

        /// <summary>A ring; thickness as a fraction of the radius.</summary>
        public static Sprite Ring(float thickness = 0.12f)
        {
            var key = "ring:" + thickness;
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            var r = new Raster(192, 192);
            float t = 95 * thickness;
            r.Fill(Shape.Ring(96, 96, 95 - t * 0.5f, t), Color.white);
            s = Simple(r, "ring");
            cache[key] = s;
            return s;
        }

        /// <summary>Vertical gradient, top to bottom, for full-bleed backgrounds.</summary>
        public static Sprite Gradient(Color top, Color bottom)
        {
            var key = "grad:" + ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom);
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            var tex = new Texture2D(4, 128, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[4 * 128];
            for (int y = 0; y < 128; y++)
            {
                Color c = Color.Lerp(bottom, top, y / 127f);
                for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, 4, 128), new Vector2(0.5f, 0.5f), 100f);
            cache[key] = s;
            return s;
        }

        /// <summary>A small soft dot used for confetti and sparkles.</summary>
        public static Sprite Dot
        {
            get
            {
                Sprite s;
                if (cache.TryGetValue("dot", out s) && s != null) return s;
                var r = new Raster(64, 64);
                r.Fill(Shape.Box(32, 32, 30, 30, 10), Color.white);
                s = Simple(r, "dot");
                cache["dot"] = s;
                return s;
            }
        }

        static Sprite Sliced(Raster r, int border, string name)
        {
            var tex = r.ToTexture(name);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f * K, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        static Sprite Simple(Raster r, string name)
        {
            var tex = r.ToTexture(name);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f * K);
        }
    }
}
