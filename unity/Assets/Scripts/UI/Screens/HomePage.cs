// 03 Home: player header, Play Now, game modes, daily reward, quest, weekly rank and invites.
using System;
using Ludo.Engine;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class HomePage : Page
    {
        Frame frame;
        RectTransform liveArea;
        JToken home;
        bool loading;

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.AppBg);
            frame = Frame.Build(root, null, null, 0);
            var c = frame.Content;

            BuildHeader(c);

            // Live area: online count, rejoin, invites (filled after /home answers).
            liveArea = UI.Column(c, 10, UI.Pad(0), TextAnchor.UpperLeft, "live").GetComponent<RectTransform>();
            UI.Pill(liveArea, Session.Online ? "CONNECTING…" : "OFFLINE", Theme.SurfaceMid, Theme.OnSurfaceVariant, 12, Theme.Bold,
                Session.Online ? "fire" : "cloud_off", 28);

            BuildHero(c);

            UI.SectionTitle(c, "Game Modes", "6 Available");
            var row1 = ModeRow(c);
            ModeTile(row1, "bolt", "Quick Play", "First token home wins", Theme.Yellow, Theme.Navy, () => PlayOnline(MatchMode.Quick));
            ModeTile(row1, "group", "With Friends", "Invite your squad", Theme.Green, Color.white, () => App.I.Nav.Push(new FriendsPage(true)));
            var row2 = ModeRow(c);
            ModeTile(row2, "globe", "Online", "Global tables", Theme.Blue, Color.white, () => OpenSetup(MatchKind.Online));
            ModeTile(row2, "robot", "Computer", "Practice vs bots", Theme.Red, Color.white, () => OpenSetup(MatchKind.Computer));
            var row3 = ModeRow(c);
            ModeTile(row3, "phone", "Pass & Play", "One phone, up to 4", Theme.Hex("#8E5CF7"), Color.white, () => OpenSetup(MatchKind.PassAndPlay));
            ModeTile(row3, "key", "Private Room", "Enter a code", Theme.NavySoft, Color.white, () => FriendsPage.AskForCode());

            UI.SectionTitle(c, "Today");
            rewardsArea = UI.Column(c, 12, UI.Pad(0), TextAnchor.UpperLeft, "rewards").GetComponent<RectTransform>();
            BuildRewards();
        }

        RectTransform rewardsArea;

        void BuildHeader(RectTransform c)
        {
            var row = UI.Row(c, 10, UI.Pad(0, 0, 0, 4), TextAnchor.MiddleLeft, "header");
            var user = Session.User;
            var avatar = UI.Avatar(row.transform, Session.Name, Session.Color, 54, Session.FrameSkin, user != null ? user.Level : 1);
            UI.Tappable(avatar, () => Widgets.OpenTab(4));
            var info = UI.Column(row.transform, 4, UI.Pad(0), TextAnchor.MiddleLeft, "info");
            UI.Size(info, -1, -1, 1);
            var name = UI.Label(info.transform, Session.Name, Theme.Bold, 18, Theme.Navy);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            float xp = user != null && user.XpForNext > 0 ? user.XpInLevel / (float)user.XpForNext : 0f;
            var xpRow = UI.Row(info.transform, 8, UI.Pad(0), TextAnchor.MiddleLeft);
            var bar = UI.Bar(xpRow.transform, 0, Theme.Yellow, Theme.SurfaceMid, 8);
            UI.Size(bar.transform.parent.GetComponent<Image>(), 90, 8);
            Tween.Run(0.8f, t => UI.SetBar(bar, xp * t), Ease.OutCubic, 0.3f, null, bar);
            var pct = UI.Label(xpRow.transform, Mathf.RoundToInt(xp * 100) + "% XP", Theme.Bold, 12, Theme.Outline);
            pct.horizontalOverflow = HorizontalWrapMode.Overflow;
            Widgets.LiveCoins(row.transform, false);
            UI.IconButton(row.transform, "settings", () => App.I.Nav.Push(new SettingsPage()), 40);
        }

        void BuildHero(RectTransform c)
        {
            var hero = UI.GradientCard(c, Theme.Hex("#4C7DF0"), Theme.Hex("#1E46C8"), 8, UI.Pad(20, 20, 20, 20));
            UI.Size(hero, -1, 210);
            var art = UI.Img(hero.transform, Art.Get("illus_board"), Color.white, "art");
            var ar = art.rectTransform;
            UI.At(ar, new Vector2(1, 0.5f), new Vector2(40, 18), new Vector2(230, 180), new Vector2(1, 0.5f));
            UI.Ignore(art);
            art.gameObject.AddComponent<Bob>().Height = 4;
            var pill = UI.Pill(hero.transform, "LIVE TABLES", new Color(1, 1, 1, 0.18f), Color.white, 11, Theme.Bold, "bolt", 24);
            hero.childForceExpandWidth = false;
            var t = UI.Label(hero.transform, "Ready to Play?", Theme.Display, 36, Color.white);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.TextShadow(t, new Color(0, 0, 0, 0.2f), 0, -2);
            var s = UI.Label(hero.transform, "Jump into a live\n4-player match now.", Theme.Semi, 15, new Color(1, 1, 1, 0.85f));
            UI.Size(s, 190, -1);
            UI.Gap(hero.transform, 4);
            var play = UI.Button3D(hero.transform, "PLAY NOW", Btn.Gold, () => PlayOnline(MatchMode.Classic), "play", 54, 20);
            UI.Size(play, 190, 54);
            var pulse = play.gameObject.AddComponent<Pulse>();
            pulse.Amount = 0.025f;
        }

        static HorizontalLayoutGroup ModeRow(RectTransform c)
        {
            var row = UI.Row(c, 12, UI.Pad(0), TextAnchor.MiddleLeft, "modes");
            row.childForceExpandWidth = true;
            return row;
        }

        static void ModeTile(HorizontalLayoutGroup row, string icon, string title, string sub, Color color, Color iconColor, Action onTap)
        {
            var card = UI.Card(row.transform, 8, UI.Pad(14, 14, 14, 14), 20, null, "tile-" + title);
            UI.Size(card, -1, 124, 1);
            card.childForceExpandWidth = false;
            var badge = UI.Box(card.transform, color, 14, "badge");
            UI.Size(badge, 44, 44);
            var ic = UI.Icon(badge.transform, icon, iconColor, 26);
            UI.At(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
            UI.Ignore(ic);
            var t = UI.Label(card.transform, title, Theme.Bold, 17, Theme.Navy);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var s = UI.Label(card.transform, sub, Theme.Semi, 13, Theme.Outline);
            s.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Tappable(card, onTap);
        }

        void OpenSetup(MatchKind kind)
        {
            var s = App.LastSetup.Copy();
            s.Kind = kind;
            App.I.Nav.Push(new SetupPage(s, false));
        }

        void PlayOnline(MatchMode mode)
        {
            var s = new MatchSetup { Kind = MatchKind.Online, Players = 4, Mode = mode, Tokens = 4, EntryCoins = 0 };
            if (!Session.Online)
            {
                Toast.Show("You're offline, so here's a match against the computer.", false, "robot");
                s.Kind = MatchKind.Computer;
                GamePage.StartLocal(s);
                return;
            }
            App.I.Nav.Push(new MatchmakingPage(s));
        }

        public override void OnShown()
        {
            Load();
        }

        async void Load()
        {
            if (loading) return;
            loading = true;
            try
            {
                if (!Session.Online) await Session.SignIn();
                home = await Api.Home();
                if (!Alive) return;
                Session.SetUser(home["user"]);
                FillLive();
                BuildRewards();
            }
            catch (Exception e)
            {
                if (!Alive) return;
                UI.Clear(liveArea);
                var row = UI.Row(liveArea, 8, UI.Pad(0), TextAnchor.MiddleLeft);
                UI.Pill(row.transform, "OFFLINE", Theme.SurfaceMid, Theme.OnSurfaceVariant, 12, Theme.Bold, "cloud_off", 28);
                var retry = UI.Label(row.transform, "Retry", Theme.Bold, 14, Theme.Primary);
                retry.horizontalOverflow = HorizontalWrapMode.Overflow;
                UI.Tappable(retry, Load);
                Debug.Log("Home: " + e.Message);
            }
            finally
            {
                loading = false;
            }
        }

        void FillLive()
        {
            UI.Clear(liveArea);
            int online = (int?)home["online_count"] ?? 0;
            var row = UI.Row(liveArea, 8, UI.Pad(0), TextAnchor.MiddleLeft);
            var p = UI.Pill(row.transform, Fmt.Num(Mathf.Max(1, online)) + " ONLINE", Theme.RedTint, Theme.RedDeep, 12, Theme.Bold, "fire", 28);
            var dot = UI.Img(p.transform, Art.Circle, Theme.Green, "live-dot");
            UI.Size(dot, 8, 8);
            dot.gameObject.AddComponent<Blink>();

            var current = (string)home["current_room"];
            if (!string.IsNullOrEmpty(current))
            {
                var card = UI.Card(liveArea, 10, UI.Pad(14), 18, Theme.YellowTint);
                var r = UI.Row(card.transform, 10, UI.Pad(0), TextAnchor.MiddleLeft);
                UI.Icon(r.transform, "timer", Theme.YellowDeep, 28);
                var t = UI.Label(r.transform, "You have a match in progress", Theme.Bold, 15, Theme.Navy);
                UI.Size(t, -1, -1, 1);
                var b = UI.Button3D(r.transform, "Rejoin", Btn.Gold, () => Rejoin(current), null, 42, 15);
                UI.Size(b, 100, 42);
            }

            var invites = home["invites"] as JArray;
            if (invites != null)
            {
                foreach (var inv in invites)
                {
                    string code = (string)inv["code"];
                    var card = UI.Card(liveArea, 8, UI.Pad(14), 18);
                    var r = UI.Row(card.transform, 10, UI.Pad(0), TextAnchor.MiddleLeft);
                    UI.Avatar(r.transform, (string)inv["from_name"], PlayerColor.Green, 40);
                    var col = UI.Column(r.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
                    UI.Size(col, -1, -1, 1);
                    UI.Label(col.transform, (string)inv["from_name"] + " invited you", Theme.Bold, 15, Theme.Navy);
                    int entry = (int?)inv["entry_coins"] ?? 0;
                    string mode = (string)inv["mode"] ?? "classic";
                    UI.Label(col.transform, char.ToUpper(mode[0]) + mode.Substring(1) + (entry > 0 ? " • " + Fmt.Num(entry) + " coins" : " • Free"), Theme.Semi, 13, Theme.Outline);
                    var b = UI.Button3D(r.transform, "Join", Btn.Success, () => FriendsPage.JoinRoom(code), null, 42, 15);
                    UI.Size(b, 80, 42);
                }
            }
        }

        async void Rejoin(string code)
        {
            try
            {
                var room = await Api.Room(code);
                if (!Alive) return;
                var status = (string)room["status"];
                var kind = (string)room["kind"] == "quick" ? MatchKind.Online : MatchKind.Private;
                if (status == "playing") GamePage.Resume(code, kind);
                else if (status == "lobby")
                {
                    if (kind == MatchKind.Private) App.I.Nav.Push(new LobbyPage(code));
                    else App.I.Nav.Push(new MatchmakingPage(MatchSetup.FromRoom(room["settings"], MatchKind.Online), code));
                }
                else Toast.Show("That match has finished.");
            }
            catch (Exception e)
            {
                Toast.Show(Api.Explain(e), true);
            }
        }

        void BuildRewards()
        {
            if (rewardsArea == null) return;
            UI.Clear(rewardsArea);
            var daily = home?["daily"];
            var quest = home?["quest"];
            var weekly = home?["weekly"];

            // Daily reward
            {
                int day = (int?)daily?["day"] ?? 1;
                int amount = (int?)daily?["amount"] ?? 100;
                bool claimable = (bool?)daily?["claimable"] ?? false;
                var card = UI.Card(rewardsArea, 10, UI.Pad(14), 20);
                var r = UI.Row(card.transform, 12, UI.Pad(0), TextAnchor.MiddleLeft);
                var badge = UI.Box(r.transform, Theme.YellowTint, 16, "badge");
                UI.Size(badge, 52, 52);
                var gi = UI.Icon(badge.transform, "gift", Theme.YellowLip, 30);
                UI.At(gi.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
                UI.Ignore(gi);
                if (claimable) badge.gameObject.AddComponent<Pulse>().Amount = 0.06f;
                var col = UI.Column(r.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
                UI.Size(col, -1, -1, 1);
                UI.Label(col.transform, "Daily Reward • Day " + day, Theme.Bold, 16, Theme.Navy);
                UI.Label(col.transform, daily == null ? "Sign in to collect coins every day" :
                    claimable ? "Claim +" + Fmt.Num(amount) + " coins" : "Collected. Come back tomorrow!", Theme.Semi, 13, Theme.Outline);
                if (claimable)
                {
                    Button b = null;
                    b = UI.Button3D(r.transform, "Claim", Btn.Gold, () => ClaimDaily(b), null, 42, 15);
                    UI.Size(b, 86, 42);
                }
                else
                {
                    UI.Icon(r.transform, "chevron_right", Theme.Outline, 24);
                    UI.Tappable(card, () => App.I.Nav.Push(new StorePage()));
                }
            }

            // Quest
            if (quest != null)
            {
                int progress = (int?)quest["progress"] ?? 0;
                int target = Mathf.Max(1, (int?)quest["target"] ?? 2);
                bool claimable = (bool?)quest["claimable"] ?? false;
                bool claimed = (bool?)quest["claimed"] ?? false;
                var card = UI.Card(rewardsArea, 10, UI.Pad(14), 20);
                var r = UI.Row(card.transform, 12, UI.Pad(0), TextAnchor.MiddleLeft);
                var badge = UI.Box(r.transform, Theme.GreenTint, 16, "badge");
                UI.Size(badge, 52, 52);
                var qi = UI.Icon(badge.transform, "task", Theme.GreenDeep, 30);
                UI.At(qi.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
                UI.Ignore(qi);
                var col = UI.Column(r.transform, 6, UI.Pad(0), TextAnchor.MiddleLeft);
                UI.Size(col, -1, -1, 1);
                UI.Label(col.transform, "Daily Quest", Theme.Bold, 16, Theme.Navy);
                UI.Label(col.transform, (string)quest["title"] ?? "Win matches today", Theme.Semi, 13, Theme.Outline);
                var barRow = UI.Row(col.transform, 8, UI.Pad(0), TextAnchor.MiddleLeft);
                var bar = UI.Bar(barRow.transform, progress / (float)target, Theme.Green, Theme.SurfaceMid, 8);
                UI.Size(bar.transform.parent.GetComponent<Image>(), -1, 8, 1);
                var count = UI.Label(barRow.transform, progress + " / " + target, Theme.Mono, 12, Theme.OnSurfaceVariant);
                count.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (claimable)
                {
                    Button b = null;
                    b = UI.Button3D(r.transform, "+" + Fmt.Short((int?)quest["reward"] ?? 300), Btn.Success, () => ClaimQuest(b), null, 42, 15);
                    UI.Size(b, 86, 42);
                }
                else if (claimed)
                {
                    UI.Icon(r.transform, "check_circle", Theme.Green, 28);
                }
            }

            // Weekly rank
            if (weekly != null)
            {
                var card = UI.Card(rewardsArea, 10, UI.Pad(14), 20);
                var r = UI.Row(card.transform, 12, UI.Pad(0), TextAnchor.MiddleLeft);
                int? rank = (int?)weekly["rank"];
                var badge = UI.Box(r.transform, Theme.BlueTint, 16, "badge");
                UI.Size(badge, 52, 52);
                var rt = UI.Label(badge.transform, rank.HasValue ? "#" + rank.Value : "—", Theme.Display, 22, Theme.Blue, TextAnchor.MiddleCenter);
                UI.Fill(rt.rectTransform);
                UI.Ignore(rt);
                var col = UI.Column(r.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
                UI.Size(col, -1, -1, 1);
                UI.Label(col.transform, "Weekly Leaderboard", Theme.Bold, 16, Theme.Navy);
                int pts = (int?)weekly["points"] ?? 0;
                int? top = (int?)weekly["top_percent"];
                UI.Label(col.transform, rank.HasValue ? "Top " + top + "% • " + Fmt.Num(pts) + " pts" : "Win a match to get ranked", Theme.Semi, 13, Theme.Outline);
                UI.Icon(r.transform, "chevron_right", Theme.Outline, 24);
                UI.Tappable(card, () => Widgets.OpenTab(3));
            }

            // Store
            {
                var card = UI.Card(rewardsArea, 10, UI.Pad(14), 20);
                var r = UI.Row(card.transform, 12, UI.Pad(0), TextAnchor.MiddleLeft);
                var badge = UI.Box(r.transform, Theme.RedTint, 16, "badge");
                UI.Size(badge, 52, 52);
                var si = UI.Icon(badge.transform, "spin", Theme.Red, 30);
                UI.At(si.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
                UI.Ignore(si);
                var col = UI.Column(r.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
                UI.Size(col, -1, -1, 1);
                UI.Label(col.transform, "Rewards & Store", Theme.Bold, 16, Theme.Navy);
                bool spin = (bool?)daily?["spin_available"] ?? false;
                UI.Label(col.transform, spin ? "Your free spin is ready!" : "Dice, tokens, boards and frames", Theme.Semi, 13, Theme.Outline);
                UI.Icon(r.transform, "chevron_right", Theme.Outline, 24);
                UI.Tappable(card, () => App.I.Nav.Push(new StorePage()));
            }
        }

        async void ClaimDaily(Button b)
        {
            if (b != null) b.interactable = false;
            try
            {
                var res = await Api.ClaimDaily();
                Session.SetCoins((int?)res["coins"] ?? Session.Coins);
                if (!Alive) return;
                AudioFx.Play(Sfx.Coin);
                if (b != null) Widgets.CoinBurst((RectTransform)b.transform, 12);
                Toast.Show("+" + Fmt.Num((int?)res["amount"] ?? 0) + " coins collected!", false, "gift");
                Load();
            }
            catch (Exception e)
            {
                if (b != null) b.interactable = true;
                Toast.Show(Api.Explain(e), true);
            }
        }

        async void ClaimQuest(Button b)
        {
            if (b != null) b.interactable = false;
            try
            {
                var res = await Api.ClaimQuest();
                Session.SetCoins((int?)res["coins"] ?? Session.Coins);
                if (!Alive) return;
                if (b != null) Widgets.CoinBurst((RectTransform)b.transform, 12);
                Toast.Show("Quest complete! +" + Fmt.Num((int?)res["amount"] ?? 0) + " coins", false, "task");
                Load();
            }
            catch (Exception e)
            {
                if (b != null) b.interactable = true;
                Toast.Show(Api.Explain(e), true);
            }
        }
    }
}
