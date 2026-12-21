// 08 Winner celebration.
using System;
using Ludo.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class WinnerPage : Page
    {
        readonly MatchSnapshot s;
        readonly MatchSetup setup;
        readonly bool shared;

        public override Color Background => Theme.Navy;

        public WinnerPage(MatchSnapshot snapshot, MatchSetup setup, bool sharedScreen)
        {
            s = snapshot;
            this.setup = setup;
            shared = sharedScreen;
        }

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.Navy);
            UI.Background(root, Theme.Hex("#2E3A86"), Theme.Hex("#111631"));

            ResultRow me = null, winner = null;
            foreach (var r in s.Results)
            {
                if (r.IsYou) me = r;
                if (r.Rank == 1) winner = r;
            }
            bool won = shared || (me != null && me.Rank == 1);
            var hero = shared ? winner : me ?? winner;

            var scroll = UI.Scroll(root, out var content, 14, UI.Pad(20, 20, 24, 28));
            content.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

            var eyebrow = UI.Pill(content, "MATCH COMPLETE • " + (hero != null ? Fmt.Ordinal(hero.Rank).ToUpperInvariant() + " PLACE" : "RESULTS"),
                new Color(1, 1, 1, 0.12f), Theme.Yellow, 12, Theme.Bold, null, 28);
            eyebrow.GetComponent<LayoutElement>().flexibleWidth = 0;
            content.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;

            // Trophy with rays
            var stage = UI.Node(content, "stage");
            UI.Size(stage, 320, 230);
            var rays = UI.Img(stage, Art.Get("rays"), Theme.A(Theme.Yellow, won ? 0.35f : 0.12f), "rays");
            UI.At(rays.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 420));
            rays.gameObject.AddComponent<Spin>().DegreesPerSecond = 14f;
            var glow = UI.Img(stage, Art.Get("glow"), Theme.A(Theme.Yellow, 0.4f), "glow");
            UI.At(glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 300));
            if (won)
            {
                var trophy = UI.Img(stage, Art.Get("trophy"), Color.white, "trophy");
                UI.At(trophy.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220, 220));
                trophy.transform.localScale = Vector3.zero;
                Tween.Scale(trophy.transform, 1f, 0.8f, Ease.OutElastic, 0.2f);
                trophy.gameObject.AddComponent<Bob>().Height = 6;
            }
            else if (hero != null)
            {
                var av = UI.Avatar(stage, hero.Name, hero.Color, 130, Session.FrameSkin);
                UI.At(av, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130, 130));
                av.localScale = Vector3.zero;
                Tween.Scale(av, 1f, 0.6f, Ease.OutBack, 0.2f);
            }

            string title = won ? (shared ? (winner != null ? winner.Name + " Wins!" : "Victory!") : "VICTORY!")
                : me != null ? (me.Rank == 2 ? "So Close!" : "Good Game!") : "Match Over";
            var t = UI.Label(content, title, Theme.Display, 54, Color.white, TextAnchor.MiddleCenter, "title");
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Size(t, 340, 64);
            UI.TextShadow(t, Theme.A(won ? Theme.YellowLip : Theme.Blue, 1f), 0, -4);
            t.transform.localScale = Vector3.zero;
            Tween.Scale(t.transform, 1f, 0.5f, Ease.OutBackStrong, 0.5f);

            if (hero != null)
            {
                var sub = UI.Label(content, hero.Name + " • " + Theme.ColorName(hero.Color) + (hero.Rank == 1 ? " Champion" : ""),
                    Theme.Bold, 16, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter);
                UI.Size(sub, 340, 24);
            }

            if (me != null && setup.IsOnline)
            {
                var stats = UI.Row(content, 12, UI.Pad(0), TextAnchor.MiddleCenter, "stats");
                UI.Size(stats, 350, 96);
                stats.childForceExpandWidth = true;
                StatCard(stats.transform, "coin", "Coins Earned", Fmt.Signed(me.Coins), Theme.Yellow, true);
                StatCard(stats.transform, "bolt", "XP Gained", "+" + Fmt.Num(me.Xp) + " XP", Theme.Hex("#8BD3FF"), false);
            }
            else if (!setup.IsOnline && !shared)
            {
                var note = UI.Label(content, "Practice match: play online to win coins and XP.", Theme.Semi, 14, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
                UI.Size(note, 340, -1);
            }

            if (me != null && me.NewAchievements.Count > 0)
            {
                var ach = UI.Row(content, 8, UI.Pad(0), TextAnchor.MiddleCenter, "achievements");
                foreach (var a in me.NewAchievements)
                    UI.Pill(ach.transform, "Unlocked: " + Pretty(a), Theme.Yellow, Theme.Navy, 13, Theme.Bold, "medal", 30);
            }

            // Final rankings
            var card = UI.Column(content, 6, UI.Pad(14, 14, 14, 14), TextAnchor.UpperLeft, "rankings");
            UI.Size(card, 350, -1);
            var bg = UI.Box(card.transform, new Color(1, 1, 1, 0.08f), 22, "bg");
            UI.Fill(bg.rectTransform);
            UI.Ignore(bg);
            var head = UI.Label(card.transform, "Final Rankings", Theme.Bold, 17, Color.white);
            UI.Size(head, -1, 28);
            int i = 0;
            foreach (var r in s.Results)
            {
                var row = UI.Row(card.transform, 10, UI.Pad(10, 12, 6, 6), TextAnchor.MiddleLeft, "rank");
                UI.Size(row, -1, 54);
                var rowBg = UI.Box(row.transform, r.IsYou ? Theme.A(Theme.Blue, 0.45f) : new Color(1, 1, 1, 0.05f), 16, "bg");
                UI.Fill(rowBg.rectTransform);
                UI.Ignore(rowBg);
                var place = UI.Label(row.transform, Fmt.Ordinal(r.Rank), Theme.Display, 22, r.Rank == 1 ? Theme.Yellow : Color.white, TextAnchor.MiddleCenter);
                UI.Size(place, 40, 40);
                UI.Avatar(row.transform, r.Name, r.Color, 38);
                var name = UI.Label(row.transform, r.Name + (r.IsYou ? " (You)" : "") + (r.IsBot ? " • CPU" : ""), Theme.Bold, 15, Color.white);
                UI.Size(name, -1, -1, 1);
                UI.Fit(name, 10);
                if (setup.IsOnline)
                {
                    var coins = UI.Label(row.transform, Fmt.Signed(r.Coins), Theme.Mono, 14, r.Coins > 0 ? Theme.Yellow : new Color(1, 1, 1, 0.6f), TextAnchor.MiddleRight);
                    coins.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                var cg = row.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0;
                Tween.Fade(cg, 1, 0.3f, Ease.OutQuad, 0.8f + i * 0.12f);
                i++;
            }

            UI.Gap(content, 6);
            var buttons = UI.Column(content, 12, UI.Pad(0), TextAnchor.UpperCenter, "buttons");
            UI.Size(buttons, 350, -1);
            UI.Button3D(buttons.transform, "Play Again", Btn.Gold, PlayAgain, "refresh", 60, 20);
            UI.Button3D(buttons.transform, "Back to Home", Btn.Dark, () => Widgets.OpenTab(0), "home", 54, 18);

            if (won) Tween.Delay(0.3f, () => { if (Alive) Widgets.Confetti(root, 80, 3.4f); }, root);
            if (setup.IsOnline) RefreshUser();
        }

        static void StatCard(Transform parent, string icon, string label, string value, Color accent, bool coinIcon)
        {
            var col = UI.Column(parent, 4, UI.Pad(12, 12, 12, 12), TextAnchor.MiddleCenter, "stat");
            UI.Size(col, -1, 96, 1);
            var bg = UI.Box(col.transform, new Color(1, 1, 1, 0.1f), 20, "bg");
            UI.Fill(bg.rectTransform);
            UI.Ignore(bg);
            col.childForceExpandWidth = false;
            if (coinIcon)
            {
                var c = UI.Img(col.transform, Art.Coin, Color.white, "coin");
                UI.Size(c, 28, 28);
            }
            else UI.Icon(col.transform, icon, accent, 28);
            var v = UI.Label(col.transform, value, Theme.Bold, 20, accent, TextAnchor.MiddleCenter);
            v.horizontalOverflow = HorizontalWrapMode.Overflow;
            var l = UI.Label(col.transform, label, Theme.Semi, 12, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
            l.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        static string Pretty(string id)
        {
            switch (id)
            {
                case "first_win": return "First Win";
                case "ten_games": return "Regular";
                case "fifty_games": return "Veteran";
                case "ten_wins": return "Champion";
                case "streak_3": return "On Fire";
                case "streak_10": return "10 Win Streak";
                case "hat_trick": return "Hat-Trick";
                case "hunter": return "Hunter";
                case "triple_sixes": return "Triple Sixes";
                case "flawless": return "Flawless";
                case "level_10": return "Level 10";
                case "collector": return "Collector";
                default: return id;
            }
        }

        async void RefreshUser()
        {
            try { await Session.Refresh(); }
            catch (Exception) { }
        }

        void PlayAgain()
        {
            var again = setup.Copy();
            if (again.Kind == MatchKind.Online) App.I.Nav.SetRoot(new MatchmakingPage(again));
            else if (again.Kind == MatchKind.Private) App.I.Nav.SetRoot(new FriendsPage());
            else GamePage.StartLocal(again);
        }

        public override bool OnBack()
        {
            Widgets.OpenTab(0);
            return true;
        }
    }
}
