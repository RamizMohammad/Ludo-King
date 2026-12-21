// 09 Friends & private rooms.
using System;
using Ludo.Engine;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    public class FriendsPage : Page
    {
        readonly bool pushed;
        RectTransform listArea;
        JToken data;

        public FriendsPage(bool pushed = false) { this.pushed = pushed; }

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.AppBg);
            var f = Frame.Build(root, "Friends & Rooms", pushed ? () => App.I.Nav.Pop() : (Action)null, pushed ? -1 : 2, false);
            UI.IconButton(f.HeaderRow.transform, "person_add", AddFriend, 42, Theme.Blue, Color.white);
            var c = f.Content;

            // Private room card
            var room = UI.GradientCard(c, Theme.Hex("#2BC48A"), Theme.Hex("#0E8F5B"), 10, UI.Pad(20), 24, "private-room");
            var head = UI.Row(room.transform, 10, UI.Pad(0), TextAnchor.MiddleLeft);
            var badge = UI.Box(head.transform, new Color(1, 1, 1, 0.2f), 14, "badge");
            UI.Size(badge, 46, 46);
            var ki = UI.Icon(badge.transform, "key", Color.white, 26);
            UI.At(ki.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
            UI.Ignore(ki);
            var hcol = UI.Column(head.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
            UI.Size(hcol, -1, -1, 1);
            UI.Label(hcol.transform, "Private Room", Theme.Bold, 22, Color.white);
            UI.Label(hcol.transform, "Play with up to 3 friends", Theme.Semi, 14, new Color(1, 1, 1, 0.85f));
            var buttons = UI.Row(room.transform, 10, UI.Pad(0, 0, 6, 0), TextAnchor.MiddleLeft);
            buttons.childForceExpandWidth = true;
            var create = UI.Button3D(buttons.transform, "Create Room", Btn.Gold, CreateRoom, "add", 52, 16);
            UI.Size(create, -1, 52, 1);
            var join = UI.Button3D(buttons.transform, "Join", Btn.Light, AskForCode, "key", 52, 16);
            UI.Size(join, -1, 52, 1);

            // Friend code
            var codeCard = UI.Card(c, 6, UI.Pad(16), 20);
            var cr = UI.Row(codeCard.transform, 10, UI.Pad(0), TextAnchor.MiddleLeft);
            var ccol = UI.Column(cr.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
            UI.Size(ccol, -1, -1, 1);
            UI.Label(ccol.transform, "Your friend code", Theme.Semi, 13, Theme.Outline);
            string myCode = Session.User != null ? Session.User.FriendCode : "—";
            UI.Label(ccol.transform, myCode, Theme.Mono, 24, Theme.Navy);
            UI.IconButton(cr.transform, "copy", () =>
            {
                GUIUtility.systemCopyBuffer = myCode;
                Toast.Show("Friend code copied", false, "copy");
            }, 44, Theme.BlueTint, Theme.Blue);

            listArea = UI.Column(c, 12, UI.Pad(0), TextAnchor.UpperLeft, "list").GetComponent<RectTransform>();
            Widgets.Spinner(listArea);
        }

        public override void OnShown() { Load(); }

        async void Load()
        {
            try
            {
                if (!Session.Online) await Session.SignIn();
                data = await Api.Friends();
                if (!Alive) return;
                Draw();
            }
            catch (Exception e)
            {
                if (!Alive) return;
                UI.Clear(listArea);
                Widgets.ErrorState(listArea, Api.Explain(e), Load);
            }
        }

        void Draw()
        {
            UI.Clear(listArea);
            var incoming = data["incoming"] as JArray;
            var outgoing = data["outgoing"] as JArray;
            var friends = data["friends"] as JArray;

            if (incoming != null && incoming.Count > 0)
            {
                UI.SectionTitle(listArea, "Friend Requests", incoming.Count.ToString());
                foreach (var r in incoming)
                {
                    int id = (int?)r["user_id"] ?? 0;
                    var row = PersonRow(r, "Wants to be friends", Theme.Primary);
                    var ok = UI.Button3D(row.transform, "Accept", Btn.Success, () => Accept(id), null, 40, 14);
                    UI.Size(ok, 86, 40);
                    UI.IconButton(row.transform, "close", () => Remove(id, (string)r["name"]), 40, Theme.SurfaceMid, Theme.OnSurfaceVariant);
                }
            }

            int online = 0;
            if (friends != null)
                foreach (var fr in friends)
                    if ((string)fr["status"] != "offline") online++;
            UI.SectionTitle(listArea, "Friends" + (friends != null && friends.Count > 0 ? " (" + friends.Count + ")" : ""),
                online > 0 ? online + " online" : null);
            if (friends == null || friends.Count == 0)
            {
                Widgets.Empty(listArea, "group", "No friends yet. Share your friend code or tap + to add someone.");
            }
            else
            {
                foreach (var fr in friends)
                {
                    int id = (int?)fr["user_id"] ?? 0;
                    string status = (string)fr["status"] ?? "offline";
                    var row = PersonRow(fr, StatusText(status) + " • Lvl " + ((int?)fr["level"] ?? 1), StatusColor(status));
                    UI.IconButton(row.transform, "trash", () => Remove(id, (string)fr["name"]), 40, Theme.SurfaceLow, Theme.Outline);
                }
            }

            if (outgoing != null && outgoing.Count > 0)
            {
                UI.SectionTitle(listArea, "Sent Requests");
                foreach (var r in outgoing)
                {
                    int id = (int?)r["user_id"] ?? 0;
                    var row = PersonRow(r, "Waiting for them to accept", Theme.Outline);
                    UI.IconButton(row.transform, "close", () => Remove(id, (string)r["name"]), 40, Theme.SurfaceMid, Theme.OnSurfaceVariant);
                }
            }
        }

        HorizontalLayoutGroup PersonRow(JToken p, string sub, Color subColor)
        {
            var card = UI.Card(listArea, 0, UI.Pad(12), 18);
            var row = UI.Row(card.transform, 12, UI.Pad(0), TextAnchor.MiddleLeft);
            UI.Avatar(row.transform, (string)p["name"], Rules.ParseColor((string)p["avatar_color"]), 46, null, (int?)p["level"] ?? 0);
            var col = UI.Column(row.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
            UI.Size(col, -1, -1, 1);
            var n = UI.Label(col.transform, (string)p["name"] ?? "Player", Theme.Bold, 16, Theme.Navy);
            UI.Fit(n, 11);
            UI.Size(n, -1, 22);
            var s = UI.Label(col.transform, sub, Theme.Semi, 13, subColor);
            UI.Fit(s, 9);
            UI.Size(s, -1, 18);
            return row;
        }

        public static string StatusText(string status)
        {
            switch (status)
            {
                case "in_your_room": return "In your room";
                case "online": return "Online";
                case "in_lobby": return "In a lobby";
                case "in_match": return "In a match";
                default: return "Offline";
            }
        }

        public static Color StatusColor(string status)
        {
            switch (status)
            {
                case "in_your_room":
                case "online": return Theme.GreenDeep;
                case "in_lobby": return Theme.Primary;
                case "in_match": return Theme.RedDeep;
                default: return Theme.Outline;
            }
        }

        async void Accept(int id)
        {
            try
            {
                await Api.AcceptFriend(id);
                Toast.Show("You're now friends!", false, "group");
                if (Alive) Load();
            }
            catch (Exception e) { Toast.Show(Api.Explain(e), true); }
        }

        void Remove(int id, string name)
        {
            Modal.Confirm("Remove " + (name ?? "friend") + "?", "You can add each other again later with a friend code.", "Remove", async () =>
            {
                try
                {
                    await Api.RemoveFriend(id);
                    if (Alive) Load();
                }
                catch (Exception e) { Toast.Show(Api.Explain(e), true); }
            }, "Cancel", Btn.Danger, "trash", Theme.Red);
        }

        void AddFriend()
        {
            var m = Modal.Show("Add a Friend", "person_add", Theme.Blue);
            m.Message("Type their friend code or username.");
            var input = UI.Input(m.Body.transform, "Friend code", "", 32, InputField.ContentType.Alphanumeric, true);
            input.characterValidation = InputField.CharacterValidation.None;
            m.AddButton("Send Request", Btn.Primary, async () =>
            {
                var code = input.text.Trim();
                if (code.Length < 4)
                {
                    Toast.Show("That code looks too short.", true);
                    return;
                }
                try
                {
                    var res = await Api.AddFriend(code);
                    Toast.Show((string)res["status"] == "friends" ? "You're now friends!" : "Request sent", false, "send");
                    if (Alive) Load();
                }
                catch (Exception e) { Toast.Show(Api.Explain(e), true); }
            }, "send");
            m.AddButton("Cancel", Btn.Light, null);
        }

        static void CreateRoom()
        {
            if (!Session.Online)
            {
                Toast.Show("Can't reach the server.", true, "cloud_off");
                return;
            }
            var setup = App.LastSetup.Copy();
            setup.Kind = MatchKind.Private;
            var m = Modal.Show("Create Room", "key", Theme.Green);
            var players = new[] { 2, 3, 4 };
            UI.Label(m.Body.transform, "Players", Theme.Bold, 15, Theme.Navy);
            UI.Segments(m.Body.transform, new[] { "2", "3", "4" }, Array.IndexOf(players, setup.Players) < 0 ? 2 : Array.IndexOf(players, setup.Players),
                i => setup.Players = players[i]);
            UI.Label(m.Body.transform, "Mode", Theme.Bold, 15, Theme.Navy);
            UI.Segments(m.Body.transform, new[] { "Classic", "Quick", "Master" }, (int)setup.Mode, i => setup.Mode = (MatchMode)i);
            UI.Label(m.Body.transform, "Tokens", Theme.Bold, 15, Theme.Navy);
            UI.Segments(m.Body.transform, new[] { "2", "4" }, setup.Tokens == 2 ? 0 : 1, i => setup.Tokens = i == 0 ? 2 : 4);
            UI.Label(m.Body.transform, "Entry coins", Theme.Bold, 15, Theme.Navy);
            var entries = new[] { 0, 100, 500, 2500 };
            int ei = Array.IndexOf(entries, setup.EntryCoins);
            UI.Segments(m.Body.transform, new[] { "Free", "100", "500", "2.5K" }, ei < 0 ? 0 : ei, i => setup.EntryCoins = entries[i]);
            UI.Gap(m.Body.transform, 4);
            m.AddButton("Create", Btn.Success, async () =>
            {
                try
                {
                    var room = await Api.CreateRoom(setup);
                    Session.SetCoins(Session.Coins - setup.EntryCoins);
                    App.I.Nav.Push(new LobbyPage((string)room["code"]));
                }
                catch (Exception e) { Toast.Show(Api.Explain(e), true); }
            }, "play");
            m.AddButton("Cancel", Btn.Light, null);
        }

        /// <summary>Asks for a room code and joins.</summary>
        public static void AskForCode()
        {
            if (!Session.Online)
            {
                Toast.Show("Can't reach the server.", true, "cloud_off");
                return;
            }
            var m = Modal.Show("Join a Room", "key", Theme.NavySoft);
            m.Message("Enter the code your friend shared.");
            var input = UI.Input(m.Body.transform, "LUDO-1234", "LUDO-", 12, InputField.ContentType.Standard, true);
            input.characterValidation = InputField.CharacterValidation.None;
            input.onValidateInput += (text, index, ch) => char.ToUpperInvariant(ch);
            m.AddButton("Join Room", Btn.Primary, () =>
            {
                var code = input.text.Trim().ToUpperInvariant();
                if (!code.StartsWith("LUDO-")) code = "LUDO-" + code.Replace("LUDO", "").Trim('-', ' ');
                JoinRoom(code);
            }, "arrow_forward");
            m.AddButton("Cancel", Btn.Light, null);
        }

        public static async void JoinRoom(string code)
        {
            try
            {
                var room = await Api.JoinRoom(code);
                string actual = (string)room["code"] ?? code;
                if ((string)room["status"] == "playing")
                {
                    GamePage.Resume(actual, (string)room["kind"] == "quick" ? MatchKind.Online : MatchKind.Private);
                    return;
                }
                await Session.Refresh();
                if ((string)room["kind"] == "quick")
                    App.I.Nav.Push(new MatchmakingPage(MatchSetup.FromRoom(room["settings"], MatchKind.Online), actual));
                else
                    App.I.Nav.Push(new LobbyPage(actual));
            }
            catch (Exception e) { Toast.Show(Api.Explain(e), true); }
        }

        public override bool OnBack()
        {
            if (!pushed)
            {
                Widgets.OpenTab(0);
                return true;
            }
            return false;
        }
    }
}
