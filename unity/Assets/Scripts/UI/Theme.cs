// Design tokens from stitch_premium_ludo_mobile_game_ui/ludo_club_design_system.md.
using Ludo.Engine;
using UnityEngine;

namespace Ludo
{
    public static class Theme
    {
        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.magenta;
        }

        public static Color A(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        public static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);

        // Brand and player colours
        public static readonly Color Blue = Hex("#356AE6");
        public static readonly Color BlueTint = Hex("#EEF0FF");
        public static readonly Color BlueDeep = Hex("#003EA6");
        public static readonly Color Red = Hex("#F04452");
        public static readonly Color RedTint = Hex("#FFEDEC");
        public static readonly Color RedDeep = Hex("#BA1830");
        public static readonly Color Yellow = Hex("#FFCA42");
        public static readonly Color YellowTint = Hex("#FFEFD2");
        public static readonly Color YellowDeep = Hex("#775A00");
        public static readonly Color YellowLip = Hex("#D9A21C");
        public static readonly Color Green = Hex("#22B879");
        public static readonly Color GreenTint = Hex("#C0FFD7");
        public static readonly Color GreenDeep = Hex("#006D44");
        public static readonly Color Navy = Hex("#171D35");
        public static readonly Color NavySoft = Hex("#232B4D");
        public static readonly Color NavyLine = Hex("#323B63");
        public static readonly Color AppBg = Hex("#F5F6FC");

        // Semantic
        public static readonly Color Primary = Hex("#1555D1");
        public static readonly Color PrimaryContainer = Hex("#DBE1FF");
        public static readonly Color Surface = Hex("#FFFFFF");
        public static readonly Color SurfaceLow = Hex("#EEF0FF");
        public static readonly Color SurfaceMid = Hex("#E6E9F8");
        public static readonly Color SurfaceHigh = Hex("#DDE1FF");
        public static readonly Color OnSurface = Hex("#171D35");
        public static readonly Color OnSurfaceVariant = Hex("#434654");
        public static readonly Color Outline = Hex("#737685");
        public static readonly Color OutlineVariant = Hex("#C3C6D6");
        public static readonly Color Error = Hex("#BA1A1A");
        public static readonly Color Gold = Hex("#FFC531");
        public static readonly Color GoldDeep = Hex("#B7791F");
        public static readonly Color White = Color.white;

        public static Color Main(PlayerColor c)
        {
            switch (c)
            {
                case PlayerColor.Red: return Red;
                case PlayerColor.Green: return Green;
                case PlayerColor.Yellow: return Yellow;
                default: return Blue;
            }
        }

        public static Color Deep(PlayerColor c)
        {
            switch (c)
            {
                case PlayerColor.Red: return RedDeep;
                case PlayerColor.Green: return GreenDeep;
                case PlayerColor.Yellow: return YellowLip;
                default: return BlueDeep;
            }
        }

        public static Color Tint(PlayerColor c)
        {
            switch (c)
            {
                case PlayerColor.Red: return RedTint;
                case PlayerColor.Green: return GreenTint;
                case PlayerColor.Yellow: return YellowTint;
                default: return BlueTint;
            }
        }

        /// <summary>Text colour that reads on the colour's main shade.</summary>
        public static Color On(PlayerColor c) => c == PlayerColor.Yellow ? Navy : White;

        public static string ColorName(PlayerColor c)
        {
            switch (c)
            {
                case PlayerColor.Red: return "Vibrant Red";
                case PlayerColor.Green: return "Emerald Green";
                case PlayerColor.Yellow: return "Sunshine Yellow";
                default: return "Royal Blue";
            }
        }

        // Fonts
        static Font display, bold, semi, mono;
        public static Font Display => display != null ? display : (display = LoadFont("Fonts/Boogaloo-Regular"));
        public static Font Bold => bold != null ? bold : (bold = LoadFont("Fonts/Fredoka-Bold"));
        public static Font Semi => semi != null ? semi : (semi = LoadFont("Fonts/Fredoka-SemiBold"));
        public static Font Mono => mono != null ? mono : (mono = LoadFont("Fonts/SourceCodePro-Bold"));

        static Font LoadFont(string path)
        {
            var f = Resources.Load<Font>(path);
            if (f == null)
            {
                Debug.LogWarning("Font missing: " + path);
                f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return f;
        }
    }
}
