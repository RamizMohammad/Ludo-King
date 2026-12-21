// 04 Game mode selection ("Configure Match").
using System;
using Ludo.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class SetupPage : Page
    {
        readonly MatchSetup setup;
        readonly bool asTab;
        Text startLabel;
        Frame frame;

        static readonly int[] EntryOptions = { 0, 100, 500, 2500, 10000 };

        public SetupPage(MatchSetup setup, bool asTab)
        {
            this.setup = (setup ?? new MatchSetup()).Copy();
            this.asTab = asTab;
        }

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.AppBg);
            frame = Frame.Build(root, "Configure Match", asTab ? (Action)null : () => App.I.Nav.Pop(), asTab ? 1 : -1);
            var c = frame.Content;

            // Where to play
            Section(c, "Play");
            UI.Segments(c, new[] { "Online", "Computer", "Pass & Play" }, KindIndex(setup.Kind), i =>
            {
                setup.Kind = i == 0 ? MatchKind.Online : i == 1 ? MatchKind.Computer : MatchKind.PassAndPlay;
                if (setup.Kind == MatchKind.Online && setup.Players == 3) setup.Players = 4;
                Refresh();
            }, 48);

            // Players
            Section(c, "Number of Players");
            var row = UI.Row(c, 10, UI.Pad(0), TextAnchor.MiddleCenter, "players");
            row.childForceExpandWidth = true;
            PlayerOption(row, 2, "2P", "1 vs 1");
            PlayerOption(row, 3, "3P", "3-Way");
            PlayerOption(row, 4, "4P", "Full Table");

            // Mode
            Section(c, "Game Mode");
            ModeOption(c, MatchMode.Classic, "dice", "Classic Mode", "Traditional rules • All tokens home", Theme.Blue);
            ModeOption(c, MatchMode.Quick, "bolt", "Quick Mode", "Only 1 token to finish • Short match", Theme.Yellow);
            ModeOption(c, MatchMode.Master, "crown", "Master Mode", "Capture a rival before entering home", Theme.Red);

            // Tokens and bot level
            var two = UI.Row(c, 12, UI.Pad(0), TextAnchor.UpperLeft, "tokens-bots");
            two.childForceExpandWidth = true;
            var left = UI.Column(two.transform, 8, UI.Pad(0), TextAnchor.UpperLeft);
            UI.Size(left, -1, -1, 1);
            Section(left.transform, "Tokens");
            UI.Segments(left.transform, new[] { "2", "4" }, setup.Tokens == 2 ? 0 : 1, i => setup.Tokens = i == 0 ? 2 : 4);
            if (setup.Kind == MatchKind.Computer)
            {
                var right = UI.Column(two.transform, 8, UI.Pad(0), TextAnchor.UpperLeft);
                UI.Size(right, -1, -1, 1.4f);
                Section(right.transform, "Bot Level");
                UI.Segments(right.transform, new[] { "Easy", "Med", "Pro" }, (int)setup.BotLevel, i => setup.BotLevel = (BotLevel)i,
                    44, Theme.Red);
            }

            // Entry coins (online only)
            if (setup.Kind == MatchKind.Online)
            {
                var head = UI.Row(c, 8, UI.Pad(4, 4, 8, 0), TextAnchor.MiddleLeft);
                var t = UI.Label(head.transform, "Entry Coins", Theme.Bold, 18, Theme.Navy);
                UI.Size(t, -1, 26, 1);
                var pool = UI.Label(head.transform, PoolText(), Theme.Bold, 13, Theme.GreenDeep, TextAnchor.MiddleRight);
                pool.horizontalOverflow = HorizontalWrapMode.Overflow;
                var chips = UI.Row(c, 8, UI.Pad(0), TextAnchor.MiddleLeft, "entry");
                chips.childForceExpandWidth = true;
                var faces = new Image[EntryOptions.Length];
                var labels = new Text[EntryOptions.Length];
                for (int k = 0; k < EntryOptions.Length; k++)
                {
                    int value = EntryOptions[k];
                    var chip = UI.Box(chips.transform, Color.white, 14, "chip");
                    UI.Size(chip, -1, 46, 1);
                    var row2 = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
                    UI.SetRow(row2, 4, UI.Pad(4, 0), TextAnchor.MiddleCenter);
                    if (value > 0)
                    {
                        var coin = UI.Img(chip.transform, Art.Coin, Color.white, "coin");
                        UI.Size(coin, 16, 16);
                    }
                    var lt = UI.Label(chip.transform, value == 0 ? "Free" : Fmt.Short(value), Theme.Bold, 15, Theme.Navy, TextAnchor.MiddleCenter);
                    lt.horizontalOverflow = HorizontalWrapMode.Overflow;
                    faces[k] = chip;
                    labels[k] = lt;
                    UI.Tappable(chip, () =>
                    {
                        setup.EntryCoins = value;
                        Paint(faces, labels);
                        pool.text = PoolText();
                        UpdateStart();
                    });
                }
                Paint(faces, labels);
            }

            if (setup.Kind == MatchKind.PassAndPlay)
            {
                var tip = UI.Card(c, 6, UI.Pad(14), 18, Theme.BlueTint, "tip", false);
                var r = UI.Row(tip.transform, 10, UI.Pad(0), TextAnchor.MiddleLeft);
                UI.Icon(r.transform, "phone", Theme.Blue, 26);
                var tt = UI.Label(r.transform, "Everyone plays on this phone. Pass it on when your turn ends.", Theme.Semi, 14, Theme.Navy);
                UI.Size(tt, -1, -1, 1);
            }

            UI.Gap(c, 6);
            var start = UI.Button3D(c, "Start Match", Btn.Success, Start, "play", 62, 20);
            startLabel = start.GetComponentInChildren<Text>();
            UpdateStart();
        }

        /// <summary>Rebuilds after a choice, keeping the scroll position.</summary>
        void Refresh()
        {
            float y = frame != null && frame.Content != null ? frame.Content.anchoredPosition.y : 0;
            Rebuild();
            Tween.Delay(0.02f, () =>
            {
                if (frame != null && frame.Content != null) frame.Content.anchoredPosition = new Vector2(0, y);
            });
        }

        static int KindIndex(MatchKind k) => k == MatchKind.Computer ? 1 : k == MatchKind.PassAndPlay ? 2 : 0;

        string PoolText()
        {
            if (setup.EntryCoins <= 0) return "Free table";
            return "Prize Pool: " + Fmt.Num(setup.EntryCoins * setup.Players) + " Coins";
        }

        void Paint(Image[] faces, Text[] labels)
        {
            for (int i = 0; i < faces.Length; i++)
            {
                bool on = EntryOptions[i] == setup.EntryCoins;
                faces[i].color = on ? Theme.Yellow : Color.white;
                labels[i].color = Theme.Navy;
                faces[i].transform.localScale = on ? Vector3.one * 1.04f : Vector3.one;
            }
        }

        void UpdateStart()
        {
            if (startLabel == null) return;
            startLabel.text = setup.Kind == MatchKind.Online && setup.EntryCoins > 0
                ? "Start Match • " + Fmt.Num(setup.EntryCoins) + " Coins"
                : setup.Kind == MatchKind.Online ? "Find Players" : "Start Match";
        }

        static void Section(Transform c, string title)
        {
            var t = UI.Label(c, title, Theme.Bold, 18, Theme.Navy);
            UI.Size(t, -1, 30);
        }

        void PlayerOption(HorizontalLayoutGroup row, int n, string big, string small)
        {
            bool on = setup.Players == n;
            bool allowed = !(setup.Kind == MatchKind.Online && n == 3);
            var card = UI.Card(row.transform, 2, UI.Pad(8, 8, 12, 12), 18, on ? Theme.Blue : Color.white, "players-" + n, !on);
            UI.Size(card, -1, 92, 1);
            card.childAlignment = TextAnchor.MiddleCenter;
            var t = UI.Label(card.transform, big, Theme.Display, 30, on ? Color.white : Theme.Navy, TextAnchor.MiddleCenter);
            var s = UI.Label(card.transform, allowed ? small : "Not online", Theme.Bold, 13, on ? new Color(1, 1, 1, 0.85f) : Theme.Outline, TextAnchor.MiddleCenter);
            if (!allowed)
            {
                var g = card.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0.45f;
                return;
            }
            UI.Tappable(card, () => { setup.Players = n; Refresh(); });
        }

        void ModeOption(Transform c, MatchMode mode, string icon, string title, string sub, Color color)
        {
            bool on = setup.Mode == mode;
            var card = UI.Card(c, 0, UI.Pad(14), 18, on ? Theme.BlueTint : Color.white, "mode-" + mode, true);
            if (on) UI.Outline(card.transform, Theme.Blue, 18, 2.4f);
            var row = UI.Row(card.transform, 12, UI.Pad(0), TextAnchor.MiddleLeft);
            var badge = UI.Box(row.transform, color, 14, "badge");
            UI.Size(badge, 46, 46);
            var ic = UI.Icon(badge.transform, icon, color == Theme.Yellow ? Theme.Navy : Color.white, 26);
            UI.At(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
            UI.Ignore(ic);
            var col = UI.Column(row.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
            UI.Size(col, -1, -1, 1);
            UI.Label(col.transform, title, Theme.Bold, 17, Theme.Navy);
            UI.Label(col.transform, sub, Theme.Semi, 13, Theme.Outline);
            UI.Icon(row.transform, on ? "check_circle" : "circle_empty", on ? Theme.Blue : Theme.OutlineVariant, 28);
            UI.Tappable(card, () => { setup.Mode = mode; Refresh(); });
        }

        void Start()
        {
            App.LastSetup = setup.Copy();
            Prefs.LastSetup = setup.ToJson().ToString(Newtonsoft.Json.Formatting.None);
            if (setup.Kind == MatchKind.Online)
            {
                if (!Session.Online)
                {
                    Toast.Show("Can't reach the server. Try Computer or Pass & Play.", true, "cloud_off");
                    return;
                }
                if (setup.EntryCoins > Session.Coins)
                {
                    Toast.Show("Not enough coins for this table.", true);
                    return;
                }
                App.I.Nav.Push(new MatchmakingPage(setup.Copy()));
                return;
            }
            GamePage.StartLocal(setup.Copy());
        }

        public override bool OnBack()
        {
            if (asTab)
            {
                Widgets.OpenTab(0);
                return true;
            }
            return false;
        }
    }
}
