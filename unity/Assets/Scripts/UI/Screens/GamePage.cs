// 05 Main gameplay, 06 dice rolling and 07 in-game menu.
using System;
using System.Collections;
using System.Collections.Generic;
using Ludo.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo
{
    /// <summary>Runs the game screen's coroutines.</summary>
    public class GameRunner : MonoBehaviour { }

    public class GamePage : Page
    {
        sealed class Panel
        {
            public RectTransform Root, Slot, AvatarHolder;
            public CanvasGroup Group;
            public Image Bg, Border, Timer;
            public Text Name, Sub;
            public int Seat = -1;
            public bool Right;
        }

        public override Color Background => Theme.Navy;

        readonly IMatch match;
        GameRunner runner;
        BoardView board;
        DiceView dice;
        readonly Panel[] panels = new Panel[4]; // by screen corner: 0 TL, 1 TR, 2 BR, 3 BL
        readonly Dictionary<int, Panel> bySeat = new Dictionary<int, Panel>();
        Text status, potLabel;
        RectTransform banners, noticeHolder, reactionPicker;
        Text noticeText;
        readonly Queue<MatchSnapshot> queue = new Queue<MatchSnapshot>();
        readonly List<string> log = new List<string>();
        MatchSnapshot shown;
        bool playing, setupDone, started, winnerShown, rollPending;
        RectTransform connecting;
        float lastTick;

        bool Busy => playing || queue.Count > 0;

        public GamePage(IMatch match) { this.match = match; }

        /// <summary>Starts a match against the computer or pass-and-play.</summary>
        public static void StartLocal(MatchSetup setup)
        {
            App.LastSetup = setup.Copy();
            App.I.Nav.SetRoot(new GamePage(new LocalMatch(setup, Session.Name)), Transition.Fade);
        }

        /// <summary>Goes back into an online match that is already running.</summary>
        public static void Resume(string code, MatchKind kind)
        {
            var conn = RoomConnection.Join(code);
            App.I.Nav.SetRoot(new GamePage(new OnlineMatch(conn, kind)), Transition.Fade);
        }

        /// <summary>Opens the game screen for a room whose match just started (from matchmaking or a lobby).</summary>
        public static void FromRoom(RoomConnection conn, MatchKind kind)
        {
            App.I.Nav.SetRoot(new GamePage(new OnlineMatch(conn, kind)), Transition.Fade);
        }

        public override void Build(RectTransform root)
        {
            App.I.SetBackdrop(Theme.Navy);
            runner = root.gameObject.AddComponent<GameRunner>();
            UI.Background(root, Theme.Hex("#2A3470"), Theme.Hex("#121733"));
            var glow = UI.Img(root, Art.Get("glow"), Theme.A(Theme.Blue, 0.25f), "glow");
            UI.At(glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 700));

            BuildTopBar(root);

            var top = UI.Row(root, 10, UI.Pad(10, 10, 0, 0), TextAnchor.MiddleCenter, "top-panels");
            var topRt = (RectTransform)top.transform;
            topRt.anchorMin = new Vector2(0, 1);
            topRt.anchorMax = new Vector2(1, 1);
            topRt.pivot = new Vector2(0.5f, 1);
            topRt.sizeDelta = new Vector2(0, 84);
            topRt.anchoredPosition = new Vector2(0, -58);
            top.childForceExpandWidth = true;
            panels[0] = BuildPanel(top.transform, false);
            panels[1] = BuildPanel(top.transform, true);

            var bottom = UI.Row(root, 10, UI.Pad(10, 10, 0, 0), TextAnchor.MiddleCenter, "bottom-panels");
            var bottomRt = (RectTransform)bottom.transform;
            bottomRt.anchorMin = new Vector2(0, 0);
            bottomRt.anchorMax = new Vector2(1, 0);
            bottomRt.pivot = new Vector2(0.5f, 0);
            bottomRt.sizeDelta = new Vector2(0, 84);
            bottomRt.anchoredPosition = new Vector2(0, 70);
            bottom.childForceExpandWidth = true;
            panels[3] = BuildPanel(bottom.transform, false);
            panels[2] = BuildPanel(bottom.transform, true);

            var boardArea = UI.Fill(UI.Node(root, "board-area"), 10, 150, 10, 162);
            board = BoardView.Create(boardArea, Session.BoardSkin);
            board.TokenTapped = OnTokenTapped;

            BuildStatusBar(root);

            banners = UI.Fill(UI.Node(root, "banners"));
            dice = DiceView.Create(root, Session.DiceSkin, 56);
            dice.Tapped = OnDiceTapped;
            dice.gameObject.SetActive(false);

            noticeHolder = UI.Node(root, "notice");
            UI.At(noticeHolder, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(220, 34), new Vector2(0.5f, 1));
            var nb = UI.Box(noticeHolder, Theme.Yellow, 17, "bg");
            UI.Fill(nb.rectTransform);
            noticeText = UI.Label(noticeHolder, "Reconnecting…", Theme.Bold, 14, Theme.Navy, TextAnchor.MiddleCenter);
            UI.Fill(noticeText.rectTransform);
            noticeHolder.gameObject.SetActive(false);

            connecting = UI.Fill(UI.Node(root, "connecting"));
            var cbg = UI.Img(connecting, null, new Color(0.07f, 0.09f, 0.2f, 0.85f), "bg", true);
            UI.Fill(cbg.rectTransform);
            var col = UI.Column(connecting, 10, UI.Pad(0), TextAnchor.MiddleCenter);
            UI.Fill((RectTransform)col.transform);
            Widgets.Spinner(col.transform, Theme.Yellow, 48);
            UI.Label(col.transform, "Joining the table…", Theme.Bold, 18, Color.white, TextAnchor.MiddleCenter);

            match.Updated += OnUpdated;
            match.Reacted += OnReacted;
            match.Problem += OnProblem;
            match.Notice += OnNotice;
            match.Ended += OnEnded;
            runner.StartCoroutine(Run());
        }

        void BuildTopBar(RectTransform root)
        {
            var bar = UI.Row(root, 8, UI.Pad(12, 12, 8, 6), TextAnchor.MiddleLeft, "top-bar");
            UI.Strip((RectTransform)bar.transform, true, 56);
            var dark = Theme.Hex("#2C3566");
            UI.IconButton(bar.transform, "menu", OpenMenu, 40, dark, Color.white);
            Button sound = null;
            sound = UI.IconButton(bar.transform, Prefs.Sound ? "volume_on" : "volume_off", () =>
            {
                Prefs.Sound = !Prefs.Sound;
                var img = sound.transform.Find("face/icon-volume_on") ?? sound.transform.Find("face/icon-volume_off");
                if (img != null) img.GetComponent<Image>().sprite = Art.Icon(Prefs.Sound ? "volume_on" : "volume_off");
            }, 40, dark, Color.white);
            UI.Spacer(bar.transform);
            var pill = UI.Box(bar.transform, new Color(0, 0, 0, 0.25f), 18, "pot");
            UI.Size(pill, -1, 36);
            var prow = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            UI.SetRow(prow, 6, UI.Pad(8, 14, 0, 0), TextAnchor.MiddleCenter);
            var coin = UI.Img(pill.transform, Art.Coin, Color.white, "coin");
            UI.Size(coin, 24, 24);
            potLabel = UI.Label(pill.transform, match.Setup.Describe(), Theme.Mono, 14, Color.white);
            potLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Spacer(bar.transform);
            UI.IconButton(bar.transform, "list", OpenLog, 40, dark, Color.white);
            UI.IconButton(bar.transform, "help", Widgets.HowToPlay, 40, dark, Color.white);
        }

        Panel BuildPanel(Transform parent, bool right)
        {
            var p = new Panel { Right = right };
            var root = UI.Node(parent, right ? "panel-right" : "panel-left");
            UI.Size(root, -1, 84, 1);
            p.Root = root;
            p.Group = root.gameObject.AddComponent<CanvasGroup>();
            p.Bg = UI.Box(root, Theme.A(Theme.Hex("#2C3566"), 0.92f), 22, "bg");
            UI.Fill(p.Bg.rectTransform);
            p.Border = UI.Outline(root, Theme.Blue, 22, 2.5f);
            p.Border.enabled = false;
            var row = UI.Row(root, 8, UI.Pad(10, 10, 8, 8), right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            UI.Fill((RectTransform)row.transform);

            RectTransform avatarHolder = UI.Node(row.transform, "avatar");
            UI.Size(avatarHolder, 56, 56);
            p.AvatarHolder = avatarHolder;
            var info = UI.Column(row.transform, 2, UI.Pad(0), right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, "info");
            UI.Size(info, -1, -1, 1);
            p.Name = UI.Label(info.transform, "", Theme.Bold, 15, Color.white, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            UI.Fit(p.Name, 10);
            UI.Size(p.Name, -1, 20);
            p.Sub = UI.Label(info.transform, "", Theme.Semi, 12, new Color(1, 1, 1, 0.65f), right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            UI.Fit(p.Sub, 9);
            UI.Size(p.Sub, -1, 16);
            var slot = UI.Box(row.transform, new Color(1, 1, 1, 0.06f), 14, "dice-slot");
            UI.Size(slot, 56, 56);
            p.Slot = slot.rectTransform;
            if (right)
            {
                // mirror: dice slot first, avatar last
                slot.transform.SetSiblingIndex(0);
                avatarHolder.SetAsLastSibling();
            }
            p.Group.alpha = 0;
            return p;
        }

        void BuildStatusBar(RectTransform root)
        {
            var bar = UI.Row(root, 10, UI.Pad(12, 12, 8, 12), TextAnchor.MiddleCenter, "status-bar");
            UI.Strip((RectTransform)bar.transform, false, 66);
            var pill = UI.Box(bar.transform, new Color(0, 0, 0, 0.28f), 22, "status");
            UI.Size(pill, -1, 46, 1);
            status = UI.Label(pill.transform, "", Theme.Bold, 15, Color.white, TextAnchor.MiddleCenter);
            UI.Fill(status.rectTransform, 12, 0, 12, 0);
            UI.Fit(status, 10);
            var chat = UI.Button3D(bar.transform, "", Btn.Gold, ToggleReactions, "mood", 46, 16, 16);
            UI.Size(chat, 58, 46);
        }

        // ------------------------------------------------------------ events

        public override void OnShown()
        {
            if (started) return;
            started = true;
            match.Start();
        }

        void OnUpdated(MatchSnapshot s)
        {
            queue.Enqueue(s);
        }

        IEnumerator Run()
        {
            while (true)
            {
                if (queue.Count == 0)
                {
                    playing = false;
                    yield return null;
                    continue;
                }
                playing = true;
                var s = queue.Dequeue();
                if (!setupDone)
                {
                    FirstSetup(s);
                    foreach (var e in s.Events)
                        if (e.Kind == "start") yield return PlayEvent(e, s);
                    Apply(s);
                    continue;
                }
                board.ClearHighlights();
                dice.SetTappable(false);
                foreach (var e in s.Events)
                {
                    var line = MatchText.Describe(e, s);
                    if (line != null) AddLog(line);
                    yield return PlayEvent(e, s);
                }
                Apply(s);
            }
        }

        void FirstSetup(MatchSnapshot s)
        {
            setupDone = true;
            connecting.gameObject.SetActive(false);
            board.Setup(s, Session.TokenSkin);
            bySeat.Clear();
            foreach (var p in panels) { p.Seat = -1; p.Group.alpha = 0; }
            foreach (var seat in s.Seats)
            {
                int corner = BoardGeometry.ScreenCorner(seat.Color, board.Turns);
                var p = panels[corner];
                p.Seat = seat.Seat;
                bySeat[seat.Seat] = p;
                p.Group.alpha = 1;
                UI.Clear(p.AvatarHolder);
                var av = UI.Avatar(p.AvatarHolder, seat.Name, seat.Color, 50, seat.IsYou ? Session.FrameSkin : null);
                UI.At(av, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50, 50));
                var timer = UI.Img(p.AvatarHolder, Art.Ring(0.16f), Theme.Green, "timer");
                timer.type = Image.Type.Filled;
                timer.fillMethod = Image.FillMethod.Radial360;
                timer.fillOrigin = (int)Image.Origin360.Top;
                timer.fillClockwise = false;
                UI.At(timer.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
                timer.enabled = false;
                p.Timer = timer;
                p.Border.color = Theme.Main(seat.Color);
                var old = p.Root.Find("stripe");
                if (old != null) UnityEngine.Object.Destroy(old.gameObject);
                var stripe = UI.Box(p.Root, Theme.Main(seat.Color), 3, "stripe");
                var sr = stripe.rectTransform;
                sr.anchorMin = new Vector2(p.Right ? 1 : 0, 0.25f);
                sr.anchorMax = new Vector2(p.Right ? 1 : 0, 0.75f);
                sr.pivot = new Vector2(p.Right ? 1 : 0, 0.5f);
                sr.sizeDelta = new Vector2(5, 0);
                sr.anchoredPosition = Vector2.zero;
            }
            dice.gameObject.SetActive(true);
            dice.SetSkin(Session.DiceSkin);
            dice.transform.SetAsLastSibling();
            banners.SetAsLastSibling();
            noticeHolder.SetAsLastSibling();
            Panel cur;
            if (bySeat.TryGetValue(s.Current, out cur)) dice.MoveTo(cur.Slot, true);
            if (shown == null && s.Dice > 0) dice.Show(s.Dice);
            log.Clear();
            AddLog(MatchText.Who(s, s.Current) + (MatchText.Who(s, s.Current) == "You" ? " go first" : " goes first"));
        }

        IEnumerator PlayEvent(GameEvent e, MatchSnapshot s)
        {
            Panel p;
            switch (e.Kind)
            {
                case "start":
                {
                    if (bySeat.TryGetValue(s.Current, out p)) dice.MoveTo(p.Slot);
                    SetActive(s.Current);
                    var who = MatchText.Who(s, s.Current);
                    Banner(who == "You" ? "You go first!" : who + " goes first", Theme.Main(s.Seats[s.Current].Color));
                    yield return new WaitForSecondsRealtime(1.0f);
                    break;
                }
                case GameEvent.Roll:
                    if (bySeat.TryGetValue(e.Seat, out p)) dice.MoveTo(p.Slot);
                    rollPending = false;
                    yield return dice.Roll(e.Value, false);
                    if (e.Value == 6 && p != null) FloatText(p, "+1 ROLL", Theme.Yellow);
                    break;
                case GameEvent.ThreeSixes:
                    Banner("Three 6s! Turn passes", Theme.Red);
                    AudioFx.Play(Sfx.Error, 0.6f);
                    yield return new WaitForSecondsRealtime(0.9f);
                    break;
                case GameEvent.NoMoves:
                    if (bySeat.TryGetValue(e.Seat, out p)) FloatText(p, "No moves", Color.white);
                    yield return new WaitForSecondsRealtime(0.5f);
                    break;
                case GameEvent.Move:
                    yield return board.AnimateMove(e.Seat, e.Token, e.From, e.To, e.Captured, e.ReachedHome);
                    if (e.Captured.Count > 0 && bySeat.TryGetValue(e.Seat, out p)) FloatText(p, "CAPTURE!", Theme.Red);
                    break;
                case GameEvent.PlayerFinished:
                {
                    var who = MatchText.Who(s, e.Seat);
                    if (e.Seat >= 0 && e.Seat < s.Seats.Count && !(s.Finished && e.Rank > 1))
                    {
                        Banner(who + (who == "You" ? " finished " : " finished ") + Fmt.Ordinal(e.Rank) + "!", Theme.Yellow);
                        AudioFx.Play(Sfx.Home);
                        yield return new WaitForSecondsRealtime(1.0f);
                    }
                    break;
                }
                case GameEvent.Turn:
                    SetActive(e.Seat);
                    if (bySeat.TryGetValue(e.Seat, out p)) dice.MoveTo(p.Slot);
                    if (e.Seat >= 0 && e.Seat < s.Seats.Count && (s.Seats[e.Seat].IsYou || match.SharedScreen))
                        AudioFx.Play(Sfx.Turn, 0.6f);
                    yield return new WaitForSecondsRealtime(0.2f);
                    break;
                case GameEvent.GameOver:
                    yield return new WaitForSecondsRealtime(0.4f);
                    break;
                case "joined":
                case "left":
                    var line = MatchText.Describe(e, s);
                    if (line != null) Toast.Show(line, false, "person");
                    break;
            }
        }

        void Apply(MatchSnapshot s)
        {
            shown = s;
            board.Sync(s);
            if (s.ValidMoves.Count > 0) board.SetHighlights(s.Current, s.ValidMoves);
            else board.ClearHighlights();
            SetActive(s.Finished ? -1 : s.Current);
            foreach (var seat in s.Seats)
            {
                Panel p;
                if (!bySeat.TryGetValue(seat.Seat, out p)) continue;
                p.Name.text = seat.IsYou && !match.SharedScreen ? seat.Name + " (You)" : seat.Name;
                string sub;
                if (seat.Rank > 0) sub = Fmt.Ordinal(seat.Rank) + " place";
                else if (seat.Left) sub = "Left • computer plays";
                else if (!seat.Connected) sub = "Offline…";
                else if (seat.Auto) sub = "Computer plays";
                else sub = seat.Home + "/" + seat.Tokens.Length + " Home";
                p.Sub.text = sub;
            }
            Panel cur;
            if (!s.Finished && bySeat.TryGetValue(s.Current, out cur)) dice.MoveTo(cur.Slot);
            if (s.Dice > 0) dice.Show(s.Dice);
            dice.SetTappable(s.CanRoll && !rollPending);
            status.text = s.Status;
            if (s.Pot > 0) potLabel.text = "POT: " + Fmt.Num(s.Pot);
            else potLabel.text = s.Kind == MatchKind.PassAndPlay ? "Pass & Play" : s.Kind == MatchKind.Computer ? "Vs Computer" : match.Setup.Describe();
            if (s.Finished && s.Results != null && !winnerShown)
            {
                winnerShown = true;
                runner.StartCoroutine(ShowWinner(s));
            }
        }

        IEnumerator ShowWinner(MatchSnapshot s)
        {
            bool won = false;
            foreach (var r in s.Results) if (r.IsYou && r.Rank == 1) won = true;
            if (match.SharedScreen) won = true;
            AudioFx.Play(won ? Sfx.Win : Sfx.Lose);
            if (won) Widgets.Confetti(App.I.OverlayLayer, 50, 2.2f);
            yield return new WaitForSecondsRealtime(1.4f);
            if (match is OnlineMatch online) online.Leave();
            App.I.Nav.SetRoot(new WinnerPage(s, match.Setup, match.SharedScreen), Transition.Fade);
        }

        void SetActive(int seat)
        {
            foreach (var p in panels)
            {
                if (p.Seat < 0) continue;
                bool on = p.Seat == seat;
                p.Border.enabled = on;
                p.Bg.color = on ? Theme.A(Theme.Hex("#36418A"), 0.98f) : Theme.A(Theme.Hex("#2C3566"), 0.92f);
                p.Root.localScale = on ? Vector3.one * 1.02f : Vector3.one;
                p.Group.alpha = on ? 1f : 0.75f;
                if (!on && p.Timer != null) p.Timer.enabled = false;
            }
        }

        public override void Tick(float dt)
        {
            match.Tick(dt, Busy);
            var s = shown;
            if (s == null) return;
            Panel cur;
            if (!s.Finished && s.DeadlineAt > 0 && bySeat.TryGetValue(s.Current, out cur) && cur.Timer != null)
            {
                float left = s.DeadlineAt - Time.realtimeSinceStartup;
                float frac = Mathf.Clamp01(left / Mathf.Max(1f, s.TurnSeconds));
                cur.Timer.enabled = true;
                cur.Timer.fillAmount = frac;
                cur.Timer.color = frac > 0.5f ? Theme.Green : frac > 0.25f ? Theme.Yellow : Theme.Red;
                var you = s.CurrentSeat;
                if (you != null && you.IsYou && left > 0 && left < 4f && Time.realtimeSinceStartup - lastTick > 1f)
                {
                    lastTick = Time.realtimeSinceStartup;
                    AudioFx.Play(Sfx.Tick, 0.7f);
                }
            }
        }

        // ------------------------------------------------------------ input

        void OnDiceTapped()
        {
            var s = shown;
            if (s == null || !s.CanRoll || Busy || rollPending) return;
            rollPending = true;
            dice.SetTappable(false);
            if (match is OnlineMatch)
            {
                dice.StartSpin();
                Tween.Delay(4f, () => { if (rollPending && Alive) { rollPending = false; dice.StopSpin(); if (shown != null) dice.SetTappable(shown.CanRoll); } }, Root);
            }
            match.Roll();
        }

        void OnTokenTapped(int seat, int token)
        {
            var s = shown;
            if (s == null || Busy || seat != s.Current || !s.ValidMoves.Contains(token)) return;
            board.ClearHighlights();
            AudioFx.Play(Sfx.Click, 0.6f);
            match.Move(token);
        }

        void OnReacted(int seat, string emoji)
        {
            Panel p;
            if (!bySeat.TryGetValue(seat, out p)) return;
            var img = UI.Img(banners, Art.Sticker(emoji), Color.white, "reaction");
            var rt = img.rectTransform;
            rt.sizeDelta = new Vector2(64, 64);
            rt.position = p.AvatarHolder.position;
            var start = rt.anchoredPosition;
            rt.localScale = Vector3.zero;
            AudioFx.Play(Sfx.Pop, 0.7f);
            Tween.Scale(rt, 1.15f, 0.35f, Ease.OutBackStrong);
            Tween.Run(2.2f, t =>
            {
                rt.anchoredPosition = start + new Vector2(0, 40 * t + 10);
                if (t > 0.75f) img.color = new Color(1, 1, 1, 1 - (t - 0.75f) / 0.25f);
            }, Ease.Linear, 0.1f, () => UnityEngine.Object.Destroy(rt.gameObject), rt);
        }

        void OnProblem(string message)
        {
            if (rollPending)
            {
                rollPending = false;
                dice.StopSpin();
                if (shown != null) dice.SetTappable(shown.CanRoll);
            }
            Toast.Show(message, true);
        }

        void OnNotice(string text)
        {
            noticeHolder.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (!string.IsNullOrEmpty(text)) noticeText.text = text;
        }

        void OnEnded(string reason)
        {
            if (winnerShown) return;
            var m = Modal.Alert("Match ended", reason ?? "The match has ended.", "Back to Home", "info", Theme.Red);
            m.Dismissable = false;
            m.OnClosed = () => Widgets.OpenTab(0);
        }

        // ------------------------------------------------------------ overlays

        void Banner(string text, Color accent)
        {
            var box = UI.Box(banners, Theme.Navy, 22, "banner");
            var rt = box.rectTransform;
            UI.At(rt, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(300, 64));
            var border = UI.Outline(box.transform, accent, 22, 3);
            var t = UI.Label(box.transform, text, Theme.Display, 30, Color.white, TextAnchor.MiddleCenter);
            UI.Fill(t.rectTransform, 12, 0, 12, 0);
            UI.Fit(t, 16);
            UI.TextShadow(t, Theme.A(accent, 0.9f), 0, -3);
            var cg = box.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            rt.localScale = Vector3.one * 0.6f;
            cg.alpha = 0;
            Tween.Scale(rt, 1f, 0.35f, Ease.OutBackStrong);
            Tween.Fade(cg, 1, 0.15f);
            Tween.Run(0.3f, k => { cg.alpha = 1 - k; rt.anchoredPosition = new Vector2(0, 40 + 30 * k); }, Ease.InQuad, 1.1f,
                () => UnityEngine.Object.Destroy(rt.gameObject), rt);
        }

        void FloatText(Panel p, string text, Color color)
        {
            var t = UI.Label(banners, text, Theme.Display, 24, color, TextAnchor.MiddleCenter, "float");
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.TextShadow(t, new Color(0, 0, 0, 0.5f), 0, -2);
            var rt = t.rectTransform;
            rt.sizeDelta = new Vector2(200, 40);
            rt.position = p.Slot.position;
            var start = rt.anchoredPosition;
            bool topRow = p == panels[0] || p == panels[1];
            Vector2 dir = topRow ? new Vector2(0, -50) : new Vector2(0, 50);
            Tween.Run(1.0f, k =>
            {
                rt.anchoredPosition = start + dir * Tween.Evaluate(Ease.OutCubic, k);
                t.color = new Color(color.r, color.g, color.b, k < 0.7f ? 1 : 1 - (k - 0.7f) / 0.3f);
            }, Ease.Linear, 0, () => UnityEngine.Object.Destroy(rt.gameObject), rt);
        }

        void ToggleReactions()
        {
            if (reactionPicker != null)
            {
                UnityEngine.Object.Destroy(reactionPicker.gameObject);
                reactionPicker = null;
                return;
            }
            var box = UI.Box(Root, Color.white, 22, "reactions", true);
            reactionPicker = box.rectTransform;
            UI.At(reactionPicker, new Vector2(0.5f, 0), new Vector2(0, 74), new Vector2(360, 128), new Vector2(0.5f, 0));
            UI.ShadowFor(box.transform, 22, 12, -6, 0.35f);
            box.transform.SetAsLastSibling();
            var grid = box.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(56, 52);
            grid.spacing = new Vector2(10, 6);
            grid.padding = UI.Pad(12, 12, 10, 10);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            foreach (var emoji in Art.Reactions)
            {
                var e = emoji;
                var img = UI.Img(box.transform, Art.Sticker(e), Color.white, "sticker");
                UI.Tappable(img, () =>
                {
                    match.React(e);
                    if (reactionPicker != null) UnityEngine.Object.Destroy(reactionPicker.gameObject);
                    reactionPicker = null;
                }, false);
            }
            reactionPicker.localScale = Vector3.one * 0.8f;
            Tween.Scale(reactionPicker, 1f, 0.22f, Ease.OutBack);
        }

        void AddLog(string line)
        {
            log.Insert(0, line);
            if (log.Count > 50) log.RemoveAt(log.Count - 1);
        }

        void OpenLog()
        {
            var m = Modal.Show("Match Log", "list", Theme.Blue);
            if (log.Count == 0) m.Message("Nothing has happened yet.");
            for (int i = 0; i < Mathf.Min(12, log.Count); i++)
            {
                var t = UI.Label(m.Body.transform, log[i], i == 0 ? Theme.Bold : Theme.Semi, 15,
                    i == 0 ? Theme.Navy : Theme.OnSurfaceVariant, TextAnchor.MiddleLeft);
                UI.Size(t, -1, 24);
            }
            UI.Gap(m.Body.transform, 4);
            m.AddButton("Close", Btn.Light, null);
        }

        void OpenMenu()
        {
            var m = Modal.Show("Game Paused", "pause", Theme.Blue);
            var s = shown;
            string sub = match.Setup.Describe();
            if (s != null && s.Pot > 0) sub += " • Pot " + Fmt.Num(s.Pot) + " Coins";
            if (match.SharedScreen) sub += " • Pass & Play";
            m.Message(sub, 14);

            var card = UI.Card(m.Body.transform, 6, UI.Pad(14, 14, 10, 10), 16, Theme.SurfaceLow, "sound", false);
            var head = UI.Label(card.transform, "SOUND SETTINGS", Theme.Bold, 12, Theme.Outline);
            UI.Size(head, -1, 18);
            SettingRow(card.transform, "music", "Game Music", Prefs.Music, v => Prefs.Music = v);
            SettingRow(card.transform, "volume_on", "Dice & Token SFX", Prefs.Sound, v => Prefs.Sound = v);
            SettingRow(card.transform, "vibration", "Vibration", Prefs.Vibration, v => Prefs.Vibration = v);

            m.AddButton("Resume Game", Btn.Primary, null, "play");
            if (match.CanRestart)
                m.AddButton("Restart Game", Btn.Light, () =>
                {
                    Modal.Confirm("Restart?", "This match starts over from the beginning.", "Restart", Restart, "Cancel", Btn.Danger, "refresh", Theme.Red);
                }, "refresh");
            m.AddButton("How to Play", Btn.Light, Widgets.HowToPlay, "help");
            m.AddButton("Exit Game", Btn.Danger, ConfirmExit, "logout");
        }

        static void SettingRow(Transform parent, string icon, string label, bool value, Action<bool> onChange)
        {
            var row = UI.Row(parent, 10, UI.Pad(0, 0, 2, 2), TextAnchor.MiddleLeft);
            UI.Size(row, -1, 40);
            UI.Icon(row.transform, icon, Theme.Blue, 22);
            var t = UI.Label(row.transform, label, Theme.Bold, 15, Theme.Navy);
            UI.Size(t, -1, -1, 1);
            UI.Switch(row.transform, value, onChange);
        }

        void Restart()
        {
            queue.Clear();
            setupDone = false;
            winnerShown = false;
            shown = null;
            rollPending = false;
            match.Restart();
        }

        void ConfirmExit()
        {
            bool online = match is OnlineMatch;
            bool finished = shown != null && shown.Finished;
            string msg = online && !finished
                ? "The computer will play for you and your entry coins stay in the pot."
                : "Your progress in this match will be lost.";
            Modal.Confirm("Leave the match?", msg, "Leave", () =>
            {
                match.Leave();
                Widgets.OpenTab(0);
            }, "Keep Playing", Btn.Danger, "logout", Theme.Red);
        }

        public override bool OnBack()
        {
            if (reactionPicker != null)
            {
                ToggleReactions();
                return true;
            }
            OpenMenu();
            return true;
        }

        public override void OnClosed()
        {
            match.Updated -= OnUpdated;
            match.Reacted -= OnReacted;
            match.Problem -= OnProblem;
            match.Notice -= OnNotice;
            match.Ended -= OnEnded;
        }
    }
}
