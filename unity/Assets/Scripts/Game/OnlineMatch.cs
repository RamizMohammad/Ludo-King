// Online play through the server's rooms (backend/app/game/rooms.py).
// RoomConnection is the live socket for one room (lobby and match); OnlineMatch turns its
// "state" messages into snapshots for the game screen.
using System;
using System.Collections.Generic;
using Ludo.Engine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Ludo
{
    public sealed class RoomConnection
    {
        public readonly string Code;
        public readonly GameSocket Socket;
        public JObject LastState;

        /// <summary>Every "state" message.</summary>
        public event Action<JObject> State;
        public event Action<int, string> Reaction;
        public event Action<string> Error;
        public event Action<bool> Connection;
        public event Action<string> Ended;

        bool closed;

        public RoomConnection(string code)
        {
            Code = code;
            Socket = new GameSocket(code);
            Socket.Message += OnMessage;
            Socket.ConnectionChanged += c => Connection?.Invoke(c);
            Socket.Ended += reason => Ended?.Invoke(reason);
        }

        public JToken Room => LastState?["room"];
        public string Status => (string)Room?["status"] ?? "lobby";
        public int HostId => (int?)Room?["host_id"] ?? 0;
        public bool IsHost => Session.User != null && HostId == Session.User.Id;

        public void Open() { Socket.Open(); }

        public void Send(JObject msg) { Socket.Send(msg); }

        public void Tick() { Socket.Tick(); }

        void OnMessage(JObject msg)
        {
            var type = (string)msg["type"];
            if (type == "state")
            {
                LastState = msg;
                State?.Invoke(msg);
            }
            else if (type == "reaction")
            {
                Reaction?.Invoke((int?)msg["seat"] ?? 0, (string)msg["emoji"]);
            }
            else if (type == "error")
            {
                Error?.Invoke((string)msg["message"] ?? "Something went wrong");
            }
        }

        /// <summary>Closes the socket. With leave, also gives up the seat on the server.</summary>
        public async void Close(bool leave)
        {
            if (closed) return;
            closed = true;
            Socket.Close();
            if (!leave) return;
            try { await Api.LeaveRoom(Code); }
            catch (Exception e) { Debug.LogWarning("Leave room: " + e.Message); }
        }

        /// <summary>Opens a connection for a room the player already sits in.</summary>
        public static RoomConnection Join(string code)
        {
            var c = new RoomConnection(code);
            c.Open();
            return c;
        }
    }

    public sealed class OnlineMatch : IMatch
    {
        public MatchSetup Setup { get; private set; }
        public MatchSnapshot Latest { get; private set; }
        public bool CanRestart => false;
        public bool SharedScreen => false;
        public RoomConnection Connection => conn;

        public event Action<MatchSnapshot> Updated;
        public event Action<int, string> Reacted;
        public event Action<string> Problem;
        public event Action<string> Notice;
        public event Action<string> Ended;

        readonly RoomConnection conn;
        string lastGameJson;
        bool first = true;
        bool left;

        public OnlineMatch(RoomConnection conn, MatchKind kind)
        {
            this.conn = conn;
            Setup = MatchSetup.FromRoom(conn.Room?["settings"], kind);
            conn.State += OnState;
            conn.Reaction += OnReaction;
            conn.Error += OnError;
            conn.Connection += OnConnection;
            conn.Ended += OnEnded;
        }

        public void Start()
        {
            if (conn.LastState != null) OnState(conn.LastState);
        }

        void OnReaction(int seat, string emoji) { Reacted?.Invoke(seat, emoji); }

        void OnError(string message) { Problem?.Invoke(message); }

        void OnConnection(bool connected) { Notice?.Invoke(connected ? null : "Reconnecting…"); }

        void OnEnded(string reason)
        {
            if (left) return;
            Ended?.Invoke(reason);
        }

        void OnState(JObject msg)
        {
            var game = msg["game"] as JObject;
            if (game == null) return;
            var json = game.ToString(Formatting.None);
            bool replay = json == lastGameJson;
            lastGameJson = json;
            if (first) Setup = MatchSetup.FromRoom(msg["room"]?["settings"], Setup.Kind);
            var snap = Parse(msg, game);
            if (replay || first)
            {
                // A repeat (someone connected) or the first state we see: show it without replaying old events.
                var keep = new List<GameEvent>();
                if (!replay) foreach (var e in snap.Events) if (e.Kind == "start") keep.Add(e);
                snap.Events = keep;
            }
            first = false;
            Latest = snap;
            Updated?.Invoke(snap);
        }

        MatchSnapshot Parse(JObject msg, JObject game)
        {
            var room = msg["room"];
            int me = Session.User != null ? Session.User.Id : -1;
            var s = new MatchSnapshot
            {
                Kind = Setup.Kind,
                Mode = Rules.ParseMode((string)game["mode"]),
                TokensPerPlayer = (int?)game["tokens_per_player"] ?? 4,
                Current = (int?)game["current"] ?? 0,
                Phase = Rules.ParsePhase((string)game["phase"]),
                Dice = (int?)game["dice"] ?? 0,
                Pot = (int?)room?["pot"] ?? 0,
            };
            var players = game["players"] as JArray ?? new JArray();
            var seats = room?["seats"] as JArray ?? new JArray();
            int mySeat = -1;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                var seat = i < seats.Count ? seats[i] : null;
                var tokens = new List<int>();
                var tk = p["tokens"] as JArray;
                if (tk != null) foreach (var t in tk) tokens.Add((int)t);
                int uid = (int?)p["user_id"] ?? 0;
                var view = new SeatView
                {
                    Seat = i,
                    Name = (string)p["name"] ?? "Player",
                    Color = Rules.ParseColor((string)p["color"]),
                    Tokens = tokens.ToArray(),
                    Rank = (int?)p["rank"] ?? 0,
                    Home = (int?)p["home"] ?? 0,
                    IsBot = (bool?)p["is_bot"] ?? false,
                    UserId = uid,
                    IsYou = uid != 0 && uid == me,
                    Connected = seat == null || ((bool?)seat["connected"] ?? true),
                    Auto = seat != null && ((bool?)seat["auto"] ?? false),
                    Left = seat != null && ((bool?)seat["left"] ?? false),
                    AvatarColor = (string)seat?["avatar_color"] ?? (string)p["color"],
                };
                if (view.IsYou) mySeat = i;
                s.Seats.Add(view);
            }
            if (mySeat >= 0) s.ViewColor = s.Seats[mySeat].Color;
            bool playing = (string)room?["status"] == "playing";
            bool myTurn = playing && mySeat >= 0 && s.Current == mySeat;
            s.CanRoll = myTurn && s.Phase == Phase.Roll;
            if (myTurn && s.Phase == Phase.Move)
            {
                var vm = game["valid_moves"] as JArray;
                if (vm != null) foreach (var v in vm) s.ValidMoves.Add((int)v);
            }
            long? deadline = (long?)msg["deadline_ms"];
            long? serverNow = (long?)msg["server_time_ms"];
            if (deadline.HasValue && serverNow.HasValue)
                s.DeadlineAt = Time.realtimeSinceStartup + (deadline.Value - serverNow.Value) / 1000f;

            var events = msg["events"] as JArray;
            if (events != null) foreach (var e in events) s.Events.Add(ParseEvent(e));

            var cur = s.CurrentSeat;
            if (s.Finished) s.Status = "Match complete";
            else if (cur == null) s.Status = "";
            else if (myTurn) s.Status = s.Phase == Phase.Roll ? "Your turn! Tap the dice to roll" : "Tap a glowing token to move " + s.Dice;
            else if (cur.Auto || cur.Left) s.Status = cur.Name + " is played by the computer";
            else s.Status = cur.Name + " is playing…";

            var results = msg["results"] as JArray;
            if (results != null)
            {
                s.Results = new List<ResultRow>();
                foreach (var r in results)
                {
                    var row = new ResultRow
                    {
                        Seat = (int?)r["seat"] ?? 0,
                        Name = (string)r["name"] ?? "Player",
                        Color = Rules.ParseColor((string)r["color"]),
                        Rank = (int?)r["rank"] ?? 0,
                        Coins = (int?)r["coins_delta"] ?? 0,
                        Xp = (int?)r["xp_gained"] ?? 0,
                        IsBot = (bool?)r["is_bot"] ?? false,
                        Captures = (int?)r["captures"] ?? 0,
                    };
                    int uid = (int?)r["user_id"] ?? 0;
                    row.IsYou = uid != 0 && uid == me;
                    var ach = r["new_achievements"] as JArray;
                    if (ach != null) foreach (var a in ach) row.NewAchievements.Add((string)a);
                    s.Results.Add(row);
                }
                s.Results.Sort((a, b) => a.Rank.CompareTo(b.Rank));
            }
            return s;
        }

        public static GameEvent ParseEvent(JToken e)
        {
            var ev = new GameEvent
            {
                Kind = (string)e["kind"] ?? "",
                Seat = (int?)e["seat"] ?? -1,
                Value = (int?)e["value"] ?? 0,
                Token = (int?)e["token"] ?? -1,
                From = (int?)e["from"] ?? 0,
                To = (int?)e["to"] ?? 0,
                ReachedHome = (bool?)e["reached_home"] ?? false,
                Rank = (int?)e["rank"] ?? 0,
                Name = (string)e["name"],
            };
            var cap = e["captured"] as JArray;
            if (cap != null)
                foreach (var c in cap) ev.Captured.Add(new Capture { Seat = (int?)c["seat"] ?? 0, Token = (int?)c["token"] ?? 0 });
            var ranking = e["ranking"] as JArray;
            if (ranking != null) foreach (var r in ranking) ev.Ranking.Add((int)r);
            return ev;
        }

        public void Roll()
        {
            if (Latest == null || !Latest.CanRoll) return;
            conn.Send(new JObject { ["type"] = "roll" });
        }

        public void Move(int token)
        {
            if (Latest == null || !Latest.ValidMoves.Contains(token)) return;
            conn.Send(new JObject { ["type"] = "move", ["token"] = token });
        }

        public void React(string emoji)
        {
            conn.Send(new JObject { ["type"] = "reaction", ["emoji"] = emoji });
        }

        public void Restart() { }

        public void Leave()
        {
            if (left) return;
            left = true;
            Detach();
            bool finished = Latest != null && Latest.Finished;
            conn.Close(!finished);
        }

        /// <summary>Stops listening without leaving (used after the match ends).</summary>
        public void Detach()
        {
            conn.State -= OnState;
            conn.Reaction -= OnReaction;
            conn.Error -= OnError;
            conn.Connection -= OnConnection;
            conn.Ended -= OnEnded;
        }

        public void Tick(float dt, bool viewBusy) { conn.Tick(); }
    }
}
