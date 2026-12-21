// 10 Player profile: stats, achievements, match history and account.
using System;
using Ludo.Engine;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class ProfilePage : Page
    {
        RectTransform achArea, historyArea;
        Frame frame;

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.AppBg);
            frame = Frame.Build(root, "Player Profile", null, 4, false);
            UI.IconButton(frame.HeaderRow.transform, "settings", () => App.I.Nav.Push(new SettingsPage()), 42);
            var c = frame.Content;
            var u = Session.User;

            // Identity
            var hero = UI.GradientCard(c, Theme.Hex("#4C7DF0"), Theme.Hex("#1E46C8"), 10, UI.Pad(20), 24, "identity");
            hero.childAlignment = TextAnchor.UpperCenter;
            hero.childForceExpandWidth = false;
            var av = UI.Avatar(hero.transform, Session.Name, Session.Color, 104, Session.FrameSkin, u != null ? u.Level : 0);
            var nameRow = UI.Row(hero.transform, 8, UI.Pad(0), TextAnchor.MiddleCenter);
            var name = UI.Label(nameRow.transform, Session.Name, Theme.Bold, 26, Color.white, TextAnchor.MiddleCenter);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.IconButton(nameRow.transform, "edit", EditName, 36, new Color(1, 1, 1, 0.2f), Color.white);
            string frameName = Session.FrameSkin == "frame_none" ? "No frame" : Session.FrameSkin == "frame_flame" ? "Flame Frame" : "Grandmaster Frame";
            UI.Label(hero.transform, frameName + " • Level " + (u != null ? u.Level : 1) + (u != null && !string.IsNullOrEmpty(u.Username) ? " • @" + u.Username : ""),
                Theme.Semi, 14, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter);

            // Colour picker
            var colors = UI.Row(hero.transform, 12, UI.Pad(0, 0, 6, 0), TextAnchor.MiddleCenter, "colors");
            foreach (PlayerColor pc in new[] { PlayerColor.Blue, PlayerColor.Red, PlayerColor.Green, PlayerColor.Yellow })
            {
                var col = pc;
                bool on = Session.Color == pc;
                var holder = UI.Node(colors.transform, "color");
                UI.Size(holder, 36, 36);
                if (on)
                {
                    var ring = UI.Img(holder, Art.Circle, Color.white, "ring");
                    UI.Fill(ring.rectTransform, -4, -4, -4, -4);
                }
                var dot = UI.Img(holder, Art.Circle, Theme.Main(pc), "dot");
                UI.Fill(dot.rectTransform);
                UI.Tappable(dot, () => SetColor(col));
            }

            // XP
            var xpCard = UI.Card(c, 8, UI.Pad(16), 20);
            var xpRow = UI.Row(xpCard.transform, 8, UI.Pad(0), TextAnchor.MiddleLeft);
            var xpt = UI.Label(xpRow.transform, "XP Progress", Theme.Bold, 16, Theme.Navy);
            UI.Size(xpt, -1, -1, 1);
            int inLevel = u != null ? u.XpInLevel : 0, forNext = u != null ? u.XpForNext : 250;
            var xpv = UI.Label(xpRow.transform, Fmt.Num(inLevel) + " / " + Fmt.Num(forNext), Theme.Mono, 14, Theme.OnSurfaceVariant);
            xpv.horizontalOverflow = HorizontalWrapMode.Overflow;
            var bar = UI.Bar(xpCard.transform, 0, Theme.Yellow, Theme.SurfaceMid, 12);
            float frac = forNext > 0 ? inLevel / (float)forNext : 0;
            Tween.Run(0.8f, t => UI.SetBar(bar, frac * t), Ease.OutCubic, 0.2f, null, bar);

            // Stats
            var stats = UI.Row(c, 10, UI.Pad(0), TextAnchor.MiddleCenter, "stats");
            stats.childForceExpandWidth = true;
            Stat(stats.transform, u != null ? Fmt.Num(u.Games) : "0", "Games", Theme.Blue);
            Stat(stats.transform, u != null ? Fmt.Num(u.Wins) : "0", "Wins", Theme.Green);
            Stat(stats.transform, (u != null ? u.WinRate.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : "0") + "%", "Win Rate", Theme.Red);
            var stats2 = UI.Row(c, 10, UI.Pad(0), TextAnchor.MiddleCenter, "stats2");
            stats2.childForceExpandWidth = true;
            Stat(stats2.transform, u != null ? Fmt.Num(u.Captures) : "0", "Captures", Theme.YellowLip);
            Stat(stats2.transform, u != null ? u.BestStreak.ToString() : "0", "Best Streak", Theme.Hex("#8E5CF7"));
            Stat(stats2.transform, u != null ? Fmt.Short(u.Coins) : "0", "Coins", Theme.GoldDeep);

            UI.SectionTitle(c, "Achievements", u != null ? u.Achievements.Count + " / 12" : null);
            achArea = UI.Column(c, 10, UI.Pad(0), TextAnchor.UpperLeft, "achievements").GetComponent<RectTransform>();
            Widgets.Spinner(achArea);

            UI.SectionTitle(c, "Match History");
            historyArea = UI.Column(c, 10, UI.Pad(0), TextAnchor.UpperLeft, "history").GetComponent<RectTransform>();
            Widgets.Spinner(historyArea);

            UI.SectionTitle(c, "Account");
            BuildAccount(c);
        }

        static void Stat(Transform parent, string value, string label, Color color)
        {
            var card = UI.Card(parent, 2, UI.Pad(8, 8, 12, 12), 18);
            UI.Size(card, -1, 84, 1);
            card.childAlignment = TextAnchor.MiddleCenter;
            var v = UI.Label(card.transform, value, Theme.Display, 30, color, TextAnchor.MiddleCenter);
            UI.Fit(v, 14);
            UI.Size(v, -1, 36);
            var l = UI.Label(card.transform, label, Theme.Bold, 12, Theme.Outline, TextAnchor.MiddleCenter);
            UI.Size(l, -1, 18);
        }

        void BuildAccount(RectTransform c)
        {
            var u = Session.User;
            var card = UI.Card(c, 10, UI.Pad(16), 20);
            if (u == null)
            {
                UI.Label(card.transform, "You're offline. Connect to save your progress.", Theme.Semi, 15, Theme.OnSurfaceVariant);
                return;
            }
            if (!string.IsNullOrEmpty(u.Username))
            {
                UI.Label(card.transform, "Signed in as @" + u.Username, Theme.Bold, 16, Theme.Navy);
                UI.Label(card.transform, "Use this username and your password to play on another phone.", Theme.Semi, 14, Theme.Outline);
                UI.Button3D(card.transform, "Sign Out", Btn.Light, () =>
                {
                    Modal.Confirm("Sign out?", "This phone goes back to its own guest player. You can sign in again any time.", "Sign Out", async () =>
                    {
                        try
                        {
                            await Session.SignOut();
                            if (Alive) Rebuild();
                            OnShown();
                        }
                        catch (Exception e) { Toast.Show(Api.Explain(e), true); }
                    }, "Cancel", Btn.Danger, "logout", Theme.Red);
                }, "logout", 50, 16);
            }
            else
            {
                UI.Label(card.transform, "Guest player", Theme.Bold, 16, Theme.Navy);
                UI.Label(card.transform, "Add a username and password so you can keep this player on a new phone.", Theme.Semi, 14, Theme.Outline);
                UI.Button3D(card.transform, "Add Username", Btn.Primary, () => AccountForm(true), "person_add", 50, 16);
                UI.Button3D(card.transform, "Sign In to Another Account", Btn.Light, () => AccountForm(false), "login", 50, 16);
            }
        }

        void AccountForm(bool register)
        {
            var m = Modal.Show(register ? "Add Username" : "Sign In", register ? "person_add" : "login", Theme.Blue);
            if (!register) m.Message("This phone will switch to that player.", 14);
            var user = UI.Input(m.Body.transform, "Username", "", 32, InputField.ContentType.Alphanumeric);
            user.characterValidation = InputField.CharacterValidation.None;
            var pass = UI.Input(m.Body.transform, "Password (6+ characters)", "", 128, InputField.ContentType.Password);
            m.AddButton(register ? "Save" : "Sign In", Btn.Primary, async () =>
            {
                string un = user.text.Trim(), pw = pass.text;
                try
                {
                    if (register) await Session.Register(un, pw);
                    else await Session.Login(un, pw);
                    Toast.Show(register ? "Username saved" : "Signed in as " + Session.Name, false, "check_circle");
                    if (Alive)
                    {
                        Rebuild();
                        OnShown();
                    }
                }
                catch (Exception e) { Toast.Show(Api.Explain(e), true); }
            }, register ? "check" : "login");
            m.AddButton("Cancel", Btn.Light, null);
        }

        public override void OnShown()
        {
            LoadAchievements();
            LoadHistory();
        }

        async void LoadAchievements()
        {
            try
            {
                var list = await Api.Achievements() as JArray;
                if (!Alive || achArea == null) return;
                UI.Clear(achArea);
                if (list == null) return;
                HorizontalLayoutGroup row = null;
                int i = 0;
                foreach (var a in list)
                {
                    if (i % 3 == 0)
                    {
                        row = UI.Row(achArea, 10, UI.Pad(0), TextAnchor.UpperLeft);
                        row.childForceExpandWidth = true;
                    }
                    Achievement(row.transform, (string)a["id"], (string)a["name"], (string)a["description"], (bool?)a["earned"] ?? false);
                    i++;
                }
                while (i % 3 != 0)
                {
                    var pad = UI.Node(row.transform, "pad");
                    UI.Size(pad, -1, 10, 1);
                    i++;
                }
            }
            catch (Exception e)
            {
                if (!Alive || achArea == null) return;
                UI.Clear(achArea);
                Widgets.ErrorState(achArea, Api.Explain(e), LoadAchievements);
            }
        }

        static void Achievement(Transform parent, string id, string name, string desc, bool earned)
        {
            var card = UI.Card(parent, 4, UI.Pad(8, 8, 12, 10), 18, earned ? Color.white : Theme.SurfaceLow, "achievement", earned);
            UI.Size(card, -1, 118, 1);
            card.childAlignment = TextAnchor.UpperCenter;
            card.childForceExpandWidth = false;
            var badge = UI.Img(card.transform, Art.Circle, earned ? Theme.Yellow : Theme.SurfaceMid, "badge");
            UI.Size(badge, 46, 46);
            var ic = UI.Icon(badge.transform, earned ? IconFor(id) : "lock", earned ? Theme.Navy : Theme.Outline, 26);
            UI.At(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
            UI.Ignore(ic);
            var t = UI.Label(card.transform, name, Theme.Bold, 13, earned ? Theme.Navy : Theme.Outline, TextAnchor.MiddleCenter);
            UI.Size(t, 100, 18);
            UI.Fit(t, 9);
            var d = UI.Label(card.transform, desc, Theme.Semi, 10, Theme.Outline, TextAnchor.UpperCenter);
            UI.Size(d, 100, 30);
            UI.Tappable(card, () => Toast.Show(name + ": " + desc + (earned ? " (earned)" : ""), false, earned ? "medal" : "lock"), false);
        }

        static string IconFor(string id)
        {
            switch (id)
            {
                case "first_win": return "trophy";
                case "ten_wins": return "crown";
                case "streak_3":
                case "streak_10": return "fire";
                case "hat_trick":
                case "hunter": return "swords";
                case "triple_sixes": return "dice";
                case "flawless": return "sparkle";
                case "level_10": return "star";
                case "collector": return "grid";
                default: return "medal";
            }
        }

        async void LoadHistory()
        {
            try
            {
                var list = await Api.Matches(10) as JArray;
                if (!Alive || historyArea == null) return;
                UI.Clear(historyArea);
                if (list == null || list.Count == 0)
                {
                    Widgets.Empty(historyArea, "list", "Your online matches will show up here.");
                    return;
                }
                foreach (var m in list)
                {
                    int rank = (int?)m["rank"] ?? 0;
                    int coins = (int?)m["coins_delta"] ?? 0;
                    bool win = rank == 1;
                    var card = UI.Card(historyArea, 0, UI.Pad(12), 18);
                    var row = UI.Row(card.transform, 12, UI.Pad(0), TextAnchor.MiddleLeft);
                    var badge = UI.Box(row.transform, win ? Theme.GreenTint : Theme.RedTint, 14, "badge");
                    UI.Size(badge, 48, 48);
                    var bi = UI.Icon(badge.transform, win ? "trophy" : "dice", win ? Theme.GreenDeep : Theme.RedDeep, 26);
                    UI.At(bi.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
                    UI.Ignore(bi);
                    var col = UI.Column(row.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
                    UI.Size(col, -1, -1, 1);
                    UI.Label(col.transform, (win ? "WIN" : "LOSS") + " • " + Fmt.Ordinal(rank), Theme.Bold, 15, win ? Theme.GreenDeep : Theme.RedDeep);
                    string mode = (string)m["mode"] ?? "classic";
                    string kind = (string)m["kind"] == "private" ? "Private" : "Online";
                    string when = "";
                    var at = (string)m["finished_at"];
                    DateTime dt;
                    if (at != null && DateTime.TryParse(at, System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out dt))
                        when = " • " + Fmt.Ago(dt);
                    UI.Label(col.transform, char.ToUpper(mode[0]) + mode.Substring(1) + " " + ((int?)m["players"] ?? 4) + "P " + kind + when,
                        Theme.Semi, 13, Theme.Outline);
                    var ct = UI.Label(row.transform, Fmt.Signed(coins), Theme.Mono, 15, coins >= 0 ? Theme.GreenDeep : Theme.RedDeep, TextAnchor.MiddleRight);
                    ct.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
            }
            catch (Exception e)
            {
                if (!Alive || historyArea == null) return;
                UI.Clear(historyArea);
                Widgets.ErrorState(historyArea, Api.Explain(e), LoadHistory);
            }
        }

        void EditName()
        {
            var m = Modal.Show("Your Name", "edit", Theme.Blue);
            var input = UI.Input(m.Body.transform, "Name", Session.Name, 32);
            m.AddButton("Save", Btn.Primary, async () =>
            {
                var n = input.text.Trim();
                if (n.Length == 0) return;
                Prefs.LocalName = n;
                if (Session.User == null)
                {
                    if (Alive) Rebuild();
                    return;
                }
                try
                {
                    Session.SetUser(await Api.UpdateMe(n, null));
                    if (Alive) { Rebuild(); OnShown(); }
                }
                catch (Exception e) { Toast.Show(Api.Explain(e), true); }
            }, "check");
            m.AddButton("Cancel", Btn.Light, null);
        }

        async void SetColor(PlayerColor c)
        {
            if (Session.User == null) return;
            try
            {
                Session.SetUser(await Api.UpdateMe(null, Rules.Key(c)));
                if (Alive) { Rebuild(); OnShown(); }
            }
            catch (Exception e) { Toast.Show(Api.Explain(e), true); }
        }

        public override bool OnBack()
        {
            Widgets.OpenTab(0);
            return true;
        }
    }
}
