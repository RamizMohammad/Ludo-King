// Online lobbies: quick-play matchmaking and private rooms (09, room half).
using System;
using System.Collections.Generic;
using Ludo.Engine;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    /// <summary>Finds a public table and waits for it to fill (computer players join after a short wait).</summary>
    public class MatchmakingPage : Page
    {
        readonly MatchSetup setup;
        string code;
        RoomConnection conn;
        RectTransform seatsRow;
        Text title, timerText, sub;
        float elapsed;
        bool handedOver, leaving;

        public override Color Background => Theme.Navy;

        public MatchmakingPage(MatchSetup setup, string existingCode = null)
        {
            this.setup = setup.Copy();
            this.setup.Kind = MatchKind.Online;
            code = existingCode;
        }

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.Navy);
            UI.Background(root, Theme.Hex("#2A3470"), Theme.Navy);

            var radar = UI.Node(root, "radar");
            UI.At(radar, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(300, 300));
            for (int i = 0; i < 3; i++)
            {
                var ring = UI.Img(radar, Art.Ring(0.04f), Theme.A(Theme.Blue, 0.6f), "ring");
                UI.Fill(ring.rectTransform);
                float delay = i * 0.7f;
                var rt = ring.rectTransform;
                Tween.Run(2.1f, t =>
                {
                    rt.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.2f, t);
                    ring.color = Theme.A(Theme.Blue, 0.7f * (1 - t));
                }, Ease.OutQuad, delay, null, rt, -1);
            }
            var av = UI.Avatar(radar, Session.Name, Session.Color, 110, Session.FrameSkin,
                Session.User != null ? Session.User.Level : 0);
            UI.At(av, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));

            var col = UI.Column(root, 10, UI.Pad(24, 24, 0, 0), TextAnchor.UpperCenter, "texts");
            var cr = (RectTransform)col.transform;
            cr.anchorMin = new Vector2(0, 0.25f);
            cr.anchorMax = new Vector2(1, 0.45f);
            cr.offsetMin = cr.offsetMax = Vector2.zero;
            title = UI.Label(col.transform, "Finding players…", Theme.Display, 38, Color.white, TextAnchor.MiddleCenter);
            sub = UI.Label(col.transform, setup.Describe() + (setup.EntryCoins > 0 ? " • " + Fmt.Num(setup.EntryCoins) + " coins entry" : " • Free table"),
                Theme.Bold, 15, Theme.Yellow, TextAnchor.MiddleCenter);
            timerText = UI.Label(col.transform, "0:00", Theme.Mono, 18, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
            var hint = UI.Label(col.transform, "Computer players fill empty seats if nobody joins soon.", Theme.Semi, 14,
                new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter);

            var seatsHolder = UI.Row(root, 12, UI.Pad(16, 16, 0, 0), TextAnchor.MiddleCenter, "seats");
            var sr = (RectTransform)seatsHolder.transform;
            sr.anchorMin = new Vector2(0, 0.14f);
            sr.anchorMax = new Vector2(1, 0.25f);
            sr.offsetMin = sr.offsetMax = Vector2.zero;
            seatsRow = sr;
            DrawSeats(null);

            var cancel = UI.Button3D(root, "Cancel", Btn.Dark, Cancel, "close", 54, 18);
            var cancelRt = (RectTransform)cancel.transform;
            UI.At(cancelRt, new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(220, 54), new Vector2(0.5f, 0));
        }

        public override void OnShown()
        {
            if (conn == null) Begin();
        }

        async void Begin()
        {
            try
            {
                if (string.IsNullOrEmpty(code))
                {
                    var room = await Api.QuickMatch(setup);
                    code = (string)room["code"];
                    Session.SetCoins(Session.Coins - setup.EntryCoins);
                }
                if (!Alive || leaving)
                {
                    if (!string.IsNullOrEmpty(code)) LeaveQuietly(code);
                    return;
                }
                conn = new RoomConnection(code);
                conn.State += OnState;
                conn.Error += OnError;
                conn.Ended += OnEnded;
                conn.Open();
            }
            catch (Exception e)
            {
                if (!Alive) return;
                Toast.Show(Api.Explain(e), true);
                App.I.Nav.Pop();
            }
        }

        void OnState(JObject msg)
        {
            var room = msg["room"];
            DrawSeats(room?["seats"] as JArray);
            if ((string)room?["status"] == "playing" && !handedOver)
            {
                handedOver = true;
                Detach();
                title.text = "Let's go!";
                AudioFx.Play(Sfx.Turn);
                GamePage.FromRoom(conn, MatchKind.Online);
            }
        }

        void DrawSeats(JArray seats)
        {
            UI.Clear(seatsRow);
            for (int i = 0; i < setup.Players; i++)
            {
                var cell = UI.Column(seatsRow, 4, UI.Pad(0), TextAnchor.MiddleCenter, "seat");
                cell.childForceExpandWidth = false;
                UI.Size(cell, 72, 90);
                if (seats != null && i < seats.Count)
                {
                    var s = seats[i];
                    var name = (string)s["name"] ?? "Player";
                    var av = UI.Avatar(cell.transform, name, Rules.ParseColor((string)s["avatar_color"]), 56);
                    av.localScale = Vector3.one;
                    var t = UI.Label(cell.transform, name, Theme.Bold, 12, Color.white, TextAnchor.MiddleCenter);
                    UI.Size(t, 72, 18);
                    UI.Fit(t, 9);
                }
                else
                {
                    var empty = UI.Img(cell.transform, Art.Circle, new Color(1, 1, 1, 0.08f), "empty");
                    UI.Size(empty, 56, 56);
                    var q = UI.Label(empty.transform, "?", Theme.Display, 28, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleCenter);
                    UI.Fill(q.rectTransform);
                    q.gameObject.AddComponent<Blink>();
                    var t = UI.Label(cell.transform, "Waiting…", Theme.Semi, 12, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter);
                    UI.Size(t, 72, 18);
                }
            }
        }

        void OnError(string message) { Toast.Show(message, true); }

        void OnEnded(string reason)
        {
            if (handedOver || leaving) return;
            Toast.Show(reason, true);
            Detach();
            App.I.Nav.Pop();
        }

        void Detach()
        {
            if (conn == null) return;
            conn.State -= OnState;
            conn.Error -= OnError;
            conn.Ended -= OnEnded;
        }

        public override void Tick(float dt)
        {
            elapsed += dt;
            int sec = Mathf.FloorToInt(elapsed);
            timerText.text = (sec / 60) + ":" + (sec % 60).ToString("00");
            conn?.Tick();
        }

        void Cancel()
        {
            if (leaving) return;
            leaving = true;
            Detach();
            if (conn != null) conn.Close(true);
            else if (!string.IsNullOrEmpty(code)) LeaveQuietly(code);
            Tween.Delay(0.6f, () => { Session.Refresh().ContinueWith(_ => { }); });
            App.I.Nav.Pop();
        }

        static async void LeaveQuietly(string code)
        {
            try { await Api.LeaveRoom(code); }
            catch (Exception) { }
        }

        public override bool OnBack()
        {
            Cancel();
            return true;
        }

        public override void OnClosed()
        {
            if (!handedOver && !leaving)
            {
                leaving = true;
                Detach();
                conn?.Close(true);
            }
        }
    }

    /// <summary>A private room: share the code, invite friends, the host starts the match.</summary>
    public class LobbyPage : Page
    {
        readonly string code;
        RoomConnection conn;
        RectTransform seatsArea, friendsArea, actionsArea;
        bool handedOver, leaving;
        JArray friends;
        readonly HashSet<int> invited = new HashSet<int>();

        public LobbyPage(string code) { this.code = code; }

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.AppBg);
            var f = Frame.Build(root, "Private Room", Leave, -1, true);
            var c = f.Content;

            var codeCard = UI.GradientCard(c, Theme.Hex("#4C7DF0"), Theme.Hex("#1E46C8"), 8, UI.Pad(20), 24, "code");
            codeCard.childAlignment = TextAnchor.UpperCenter;
            UI.Label(codeCard.transform, "Share this code with up to 3 friends", Theme.Semi, 14, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter);
            var codeRow = UI.Row(codeCard.transform, 10, UI.Pad(0), TextAnchor.MiddleCenter);
            var codeText = UI.Label(codeRow.transform, code, Theme.Mono, 34, Color.white, TextAnchor.MiddleCenter);
            codeText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.IconButton(codeRow.transform, "copy", () =>
            {
                GUIUtility.systemCopyBuffer = code;
                Toast.Show("Room code copied", false, "copy");
            }, 44, new Color(1, 1, 1, 0.2f), Color.white);

            UI.SectionTitle(c, "Players");
            seatsArea = UI.Column(c, 10, UI.Pad(0), TextAnchor.UpperLeft, "seats").GetComponent<RectTransform>();
            Widgets.Spinner(seatsArea);

            actionsArea = UI.Column(c, 10, UI.Pad(0), TextAnchor.UpperLeft, "actions").GetComponent<RectTransform>();

            UI.SectionTitle(c, "Invite Friends");
            friendsArea = UI.Column(c, 10, UI.Pad(0), TextAnchor.UpperLeft, "friends").GetComponent<RectTransform>();
            Widgets.Spinner(friendsArea);
        }

        public override void OnShown()
        {
            if (conn == null)
            {
                conn = new RoomConnection(code);
                conn.State += OnState;
                conn.Error += OnError;
                conn.Ended += OnEnded;
                conn.Open();
            }
            LoadFriends();
        }

        void OnState(JObject msg)
        {
            var room = msg["room"];
            if ((string)room?["status"] == "playing" && !handedOver)
            {
                handedOver = true;
                Detach();
                GamePage.FromRoom(conn, MatchKind.Private);
                return;
            }
            DrawSeats(room);
        }

        void DrawSeats(JToken room)
        {
            if (!Alive || room == null) return;
            UI.Clear(seatsArea);
            var seats = room["seats"] as JArray ?? new JArray();
            int max = (int?)room["settings"]?["max_players"] ?? 4;
            int host = (int?)room["host_id"] ?? 0;
            var settings = room["settings"];
            var info = UI.Label(seatsArea, MatchSetup.FromRoom(settings, MatchKind.Private).Describe() +
                ((int?)settings?["entry_coins"] > 0 ? " • " + Fmt.Num((int?)settings?["entry_coins"] ?? 0) + " coins entry" : " • Free"),
                Theme.Bold, 14, Theme.Outline);
            for (int i = 0; i < max; i++)
            {
                var card = UI.Card(seatsArea, 0, UI.Pad(12), 18);
                var row = UI.Row(card.transform, 12, UI.Pad(0), TextAnchor.MiddleLeft);
                if (i < seats.Count)
                {
                    var s = seats[i];
                    string name = (string)s["name"] ?? "Player";
                    UI.Avatar(row.transform, name, Rules.ParseColor((string)s["avatar_color"]), 44);
                    var t = UI.Label(row.transform, name + ((int?)s["user_id"] == host ? "  (Host)" : ""), Theme.Bold, 16, Theme.Navy);
                    UI.Size(t, -1, -1, 1);
                    bool connected = (bool?)s["connected"] ?? false;
                    UI.Pill(row.transform, connected ? "Ready" : "Joining", connected ? Theme.GreenTint : Theme.SurfaceMid,
                        connected ? Theme.GreenDeep : Theme.Outline, 12, Theme.Bold, connected ? "check" : null, 26);
                }
                else
                {
                    var empty = UI.Img(row.transform, Art.Circle, Theme.SurfaceMid, "empty");
                    UI.Size(empty, 44, 44);
                    var ic = UI.Icon(empty.transform, "add", Theme.Outline, 22);
                    UI.At(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 22));
                    UI.Ignore(ic);
                    var t = UI.Label(row.transform, "Open seat", Theme.Semi, 16, Theme.Outline);
                    UI.Size(t, -1, -1, 1);
                }
            }

            UI.Clear(actionsArea);
            bool isHost = Session.User != null && Session.User.Id == host;
            if (isHost)
            {
                UI.Button3D(actionsArea, "Start Room", Btn.Success, () => conn.Send(new JObject { ["type"] = "start", ["fill_bots"] = true }), "play", 58, 19);
                var note = UI.Label(actionsArea, seats.Count < max ? "Empty seats are filled with computer players." : "Everyone is here!",
                    Theme.Semi, 13, Theme.Outline, TextAnchor.MiddleCenter);
                UI.Size(note, -1, 20);
            }
            else
            {
                var wait = UI.Card(actionsArea, 0, UI.Pad(14), 18, Theme.BlueTint, "waiting", false);
                var r = UI.Row(wait.transform, 10, UI.Pad(0), TextAnchor.MiddleLeft);
                UI.Icon(r.transform, "timer", Theme.Blue, 24);
                UI.Label(r.transform, "Waiting for the host to start…", Theme.Bold, 15, Theme.Navy);
            }
            UI.Button3D(actionsArea, "Share Code", Btn.Light, Share, "share", 50, 16);
        }

        void Share()
        {
            GUIUtility.systemCopyBuffer = "Join my Ludo room: " + code;
            Toast.Show("Invite copied. Paste it to your friends.", false, "share");
        }

        async void LoadFriends()
        {
            try
            {
                var res = await Api.Friends();
                if (!Alive) return;
                friends = res["friends"] as JArray;
                DrawFriends();
            }
            catch (Exception e)
            {
                if (!Alive) return;
                UI.Clear(friendsArea);
                Widgets.ErrorState(friendsArea, Api.Explain(e), LoadFriends);
            }
        }

        void DrawFriends()
        {
            UI.Clear(friendsArea);
            if (friends == null || friends.Count == 0)
            {
                Widgets.Empty(friendsArea, "person_add", "Add friends with their friend code on the Friends tab.");
                return;
            }
            foreach (var fr in friends)
            {
                int id = (int?)fr["user_id"] ?? 0;
                string status = (string)fr["status"] ?? "offline";
                var card = UI.Card(friendsArea, 0, UI.Pad(12), 18);
                var row = UI.Row(card.transform, 12, UI.Pad(0), TextAnchor.MiddleLeft);
                UI.Avatar(row.transform, (string)fr["name"], Rules.ParseColor((string)fr["avatar_color"]), 44, null, (int?)fr["level"] ?? 0);
                var col = UI.Column(row.transform, 2, UI.Pad(0), TextAnchor.MiddleLeft);
                UI.Size(col, -1, -1, 1);
                UI.Label(col.transform, (string)fr["name"], Theme.Bold, 16, Theme.Navy);
                UI.Label(col.transform, FriendsPage.StatusText(status), Theme.Semi, 13, FriendsPage.StatusColor(status));
                if (status == "in_your_room")
                {
                    UI.Pill(row.transform, "Joined", Theme.GreenTint, Theme.GreenDeep, 12, Theme.Bold, "check", 28);
                }
                else if (invited.Contains(id))
                {
                    UI.Pill(row.transform, "Invited", Theme.SurfaceMid, Theme.Outline, 12, Theme.Bold, null, 28);
                }
                else
                {
                    Button b = null;
                    b = UI.Button3D(row.transform, "Invite", Btn.Primary, () => Invite(id, b), null, 40, 14);
                    UI.Size(b, 84, 40);
                }
            }
        }

        async void Invite(int friendId, Button b)
        {
            if (b != null) b.interactable = false;
            try
            {
                await Api.Invite(code, friendId);
                invited.Add(friendId);
                if (!Alive) return;
                Toast.Show("Invite sent", false, "send");
                DrawFriends();
            }
            catch (Exception e)
            {
                if (b != null) b.interactable = true;
                Toast.Show(Api.Explain(e), true);
            }
        }

        void OnError(string message) { Toast.Show(message, true); }

        void OnEnded(string reason)
        {
            if (handedOver || leaving) return;
            Toast.Show(reason, true);
            Detach();
            leaving = true;
            App.I.Nav.Pop();
        }

        void Detach()
        {
            if (conn == null) return;
            conn.State -= OnState;
            conn.Error -= OnError;
            conn.Ended -= OnEnded;
        }

        void Leave()
        {
            Modal.Confirm("Leave the room?", "Your seat is given up and any entry coins come back to you.", "Leave", () =>
            {
                leaving = true;
                Detach();
                conn?.Close(true);
                Tween.Delay(0.8f, () => { Session.Refresh().ContinueWith(_ => { }); });
                if (!App.I.Nav.Pop()) Widgets.OpenTab(2);
            }, "Stay", Btn.Danger, "logout", Theme.Red);
        }

        public override void Tick(float dt) { conn?.Tick(); }

        public override bool OnBack()
        {
            Leave();
            return true;
        }

        public override void OnClosed()
        {
            if (!handedOver && !leaving)
            {
                leaving = true;
                Detach();
                conn?.Close(true);
            }
        }
    }
}
