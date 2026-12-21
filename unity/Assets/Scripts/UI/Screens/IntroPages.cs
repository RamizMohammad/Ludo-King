// 01 Splash and 02 Onboarding.
using System;
using System.Threading.Tasks;
using Ludo.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class SplashPage : Page
    {
        public override Color Background => Theme.Navy;
        Image bar;
        Text status;
        float shown;
        bool signedIn, failed, leaving;

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.Navy);
            UI.Background(root, Theme.Hex("#26306A"), Theme.Navy);

            var glow = UI.Img(root, Art.Get("glow"), Theme.A(Theme.Blue, 0.45f), "glow");
            UI.At(glow.rectTransform, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(560, 560));
            var rays = UI.Img(root, Art.Get("rays"), new Color(1, 1, 1, 0.06f), "rays");
            UI.At(rays.rectTransform, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(720, 720));
            rays.gameObject.AddComponent<Spin>().DegreesPerSecond = 8f;

            // Floating pieces around the logo.
            Float(root, Art.Token("tokens_classic", PlayerColor.Red), new Vector2(0.18f, 0.78f), 64, -12, 0.0f);
            Float(root, Art.Token("tokens_classic", PlayerColor.Green), new Vector2(0.84f, 0.8f), 58, 10, 0.7f);
            Float(root, Art.Dice("dice_classic", 6), new Vector2(0.86f, 0.42f), 70, 16, 1.3f);
            Float(root, Art.Token("tokens_classic", PlayerColor.Yellow), new Vector2(0.14f, 0.4f), 54, 8, 1.9f);

            var pill = UI.Pill(root, "SEASON 1 • WORLD TOUR", new Color(1, 1, 1, 0.12f), Theme.Yellow, 13, Theme.Bold, null, 30);
            UI.At(pill.rectTransform, new Vector2(0.5f, 0.84f), Vector2.zero, new Vector2(240, 30));

            var logo = UI.Img(root, Art.Get("logo"), Color.white, "logo");
            UI.At(logo.rectTransform, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(220, 220));
            logo.transform.localScale = Vector3.zero;
            Tween.Scale(logo.transform, 1f, 0.7f, Ease.OutBackStrong, 0.1f);
            var bob = logo.gameObject.AddComponent<Bob>();
            bob.Height = 5;

            var title = UI.Label(root, "LUDO", Theme.Display, 72, Color.white, TextAnchor.MiddleCenter, "title");
            UI.At(title.rectTransform, new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(360, 80));
            UI.TextShadow(title, Theme.A(Theme.Blue, 0.9f), 0, -5);
            var tag = UI.Label(root, "Roll. Race. Win!", Theme.Bold, 20, Theme.Yellow, TextAnchor.MiddleCenter, "tagline");
            UI.At(tag.rectTransform, new Vector2(0.5f, 0.36f), Vector2.zero, new Vector2(360, 30));
            var cg = title.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;
            Tween.Fade(cg, 1, 0.5f, Ease.OutQuad, 0.45f);
            var cg2 = tag.gameObject.AddComponent<CanvasGroup>();
            cg2.alpha = 0;
            Tween.Fade(cg2, 1, 0.5f, Ease.OutQuad, 0.65f);

            var track = UI.Box(root, new Color(1, 1, 1, 0.12f), 6, "track");
            UI.At(track.rectTransform, new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(240, 12));
            bar = UI.Box(track.transform, Theme.Yellow, 6, "bar");
            var br = bar.rectTransform;
            br.anchorMin = Vector2.zero;
            br.anchorMax = new Vector2(0.05f, 1);
            br.offsetMin = br.offsetMax = Vector2.zero;
            status = UI.Label(root, "Shuffling dice & setting up board…", Theme.Semi, 14, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, "status");
            UI.At(status.rectTransform, new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(340, 24));
        }

        static void Float(RectTransform root, Sprite s, Vector2 anchor, float size, float angle, float phase)
        {
            var img = UI.Img(root, s, new Color(1, 1, 1, 0.9f), "float");
            UI.At(img.rectTransform, anchor, Vector2.zero, new Vector2(size, size * (s.rect.height / Mathf.Max(1, s.rect.width))));
            img.transform.localRotation = Quaternion.Euler(0, 0, angle);
            var b = img.gameObject.AddComponent<Bob>();
            b.Height = 8;
            b.Speed = 0.8f;
            b.Phase = phase;
        }

        public override void OnShown()
        {
            SignIn();
        }

        async void SignIn()
        {
            try
            {
                await Session.SignIn();
                signedIn = true;
            }
            catch (Exception e)
            {
                failed = true;
                Debug.Log("Sign in failed, continuing offline: " + e.Message);
            }
        }

        public override void Tick(float dt)
        {
            shown += dt;
            float target = signedIn || failed ? 1f : Mathf.Min(0.85f, shown / 2.5f);
            var br = bar.rectTransform;
            br.anchorMax = new Vector2(Mathf.MoveTowards(br.anchorMax.x, Mathf.Max(0.05f, target), dt * 1.4f), 1);
            if (failed) status.text = "Playing offline";
            if (!leaving && (signedIn || failed) && shown > 1.6f && br.anchorMax.x >= 0.99f)
            {
                leaving = true;
                if (!Prefs.OnboardingSeen) App.I.Nav.SetRoot(new OnboardingPage());
                else App.I.Nav.SetRoot(new HomePage());
                if (failed) Toast.Show("Can't reach the server. Computer and Pass & Play still work.", true, "cloud_off");
            }
        }

        public override bool OnBack() => true;
    }

    public class OnboardingPage : Page
    {
        struct Slide
        {
            public string Art, Eyebrow, Icon, Title, Body;
            public Color Accent;
        }

        readonly Slide[] slides =
        {
            new Slide { Art = "illus_board", Eyebrow = "CLASSIC & QUICK MODES", Icon = "dice", Title = "Roll the dice and race your tokens.",
                Body = "Outsmart rivals, land on safe stars, and bring all your tokens home first.", Accent = Theme.Blue },
            new Slide { Art = "illus_friends", Eyebrow = "SOCIAL MULTIPLAYER", Icon = "group", Title = "Challenge your friends and family.",
                Body = "Create private rooms in one tap, send emoji reactions, or play pass-and-play on one phone.", Accent = Theme.Green },
            new Slide { Art = "illus_trophy", Eyebrow = "RANKED LEAGUES", Icon = "trophy", Title = "Become the ultimate Ludo champion.",
                Body = "Climb the leaderboards, win coins and unlock custom dice, tokens and boards.", Accent = Theme.Red },
        };

        int index;
        RectTransform stage;
        Text counter;
        Image[] dots;
        Text buttonLabel;

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.AppBg);
            var top = UI.Row(root, 8, UI.Pad(20, 20, 12, 0), TextAnchor.MiddleLeft, "top");
            UI.Strip((RectTransform)top.transform, true, 56);
            counter = UI.Label(top.transform, "1 of 3", Theme.Bold, 15, Theme.Outline);
            counter.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Spacer(top.transform);
            var skip = UI.Label(top.transform, "Skip", Theme.Bold, 16, Theme.Primary, TextAnchor.MiddleRight);
            skip.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Size(skip, 60, 40);
            UI.Tappable(skip, Finish);

            stage = UI.Fill(UI.Node(root, "stage"), 0, 56, 0, 150);
            var swipe = stage.gameObject.AddComponent<Swipe>();
            var hit = stage.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            swipe.OnSwipe = d => Go(index + d);

            var bottom = UI.Column(root, 18, UI.Pad(24, 24, 0, 28), TextAnchor.LowerCenter, "bottom");
            UI.Strip((RectTransform)bottom.transform, false, 150);
            var dotsRow = UI.Row(bottom.transform, 8, UI.Pad(0), TextAnchor.MiddleCenter, "dots");
            dots = new Image[slides.Length];
            for (int i = 0; i < slides.Length; i++)
            {
                dots[i] = UI.Box(dotsRow.transform, Theme.OutlineVariant, 5, "dot");
                UI.Size(dots[i], 10, 10);
            }
            var btn = UI.Button3D(bottom.transform, "Continue", Btn.Primary, () =>
            {
                if (index < slides.Length - 1) Go(index + 1);
                else Finish();
            }, "arrow_forward", 60, 20);
            buttonLabel = btn.GetComponentInChildren<Text>();
            ShowSlide(0, 0);
        }

        void Go(int i)
        {
            if (i < 0 || i >= slides.Length || i == index) return;
            int dir = i > index ? 1 : -1;
            index = i;
            ShowSlide(i, dir);
        }

        void ShowSlide(int i, int dir)
        {
            var s = slides[i];
            float w = App.I.PageLayer.rect.width;
            for (int k = stage.childCount - 1; k >= 0; k--)
            {
                var old = (RectTransform)stage.GetChild(k);
                Tween.Move(old, new Vector2(-dir * w, 0), 0.32f, Ease.OutCubic, 0, () => UnityEngine.Object.Destroy(old.gameObject));
            }
            var slide = UI.Fill(UI.Node(stage, "slide"));
            var col = UI.Column(slide, 14, UI.Pad(28, 28, 8, 0), TextAnchor.UpperCenter);
            UI.Fill((RectTransform)col.transform);
            var art = UI.Img(col.transform, Art.Get(s.Art), Color.white, "art");
            UI.Size(art, -1, 300);
            var eyebrow = UI.Row(col.transform, 6, UI.Pad(0), TextAnchor.MiddleCenter, "eyebrow");
            eyebrow.childForceExpandWidth = false;
            UI.Icon(eyebrow.transform, s.Icon, s.Accent, 20);
            var e = UI.Label(eyebrow.transform, s.Eyebrow, Theme.Bold, 14, s.Accent, TextAnchor.MiddleCenter);
            e.horizontalOverflow = HorizontalWrapMode.Overflow;
            var title = UI.Label(col.transform, s.Title, Theme.Bold, 28, Theme.Navy, TextAnchor.MiddleCenter, "title");
            title.lineSpacing = 0.95f;
            var body = UI.Label(col.transform, s.Body, Theme.Semi, 16, Theme.OnSurfaceVariant, TextAnchor.MiddleCenter, "body");
            if (dir != 0)
            {
                slide.anchoredPosition = new Vector2(dir * w, 0);
                Tween.Move(slide, Vector2.zero, 0.36f, Ease.OutCubic);
            }
            art.transform.localScale = Vector3.one * 0.8f;
            Tween.Scale(art.transform, 1f, 0.5f, Ease.OutBack, 0.05f);
            counter.text = (i + 1) + " of " + slides.Length;
            for (int k = 0; k < dots.Length; k++)
            {
                bool on = k == i;
                dots[k].color = on ? Theme.Blue : Theme.OutlineVariant;
                UI.Size(dots[k], on ? 28 : 10, 10);
            }
            if (buttonLabel != null) buttonLabel.text = i == slides.Length - 1 ? "Let's Play" : "Continue";
        }

        void Finish()
        {
            Prefs.OnboardingSeen = true;
            App.I.Nav.SetRoot(new HomePage());
        }

        public override bool OnBack()
        {
            if (index > 0) { Go(index - 1); return true; }
            return true;
        }
    }
}
