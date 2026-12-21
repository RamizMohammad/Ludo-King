// What the game screen draws, whether the match runs on this phone or on the server.
using System;
using System.Collections.Generic;
using Ludo.Engine;
using Newtonsoft.Json.Linq;

namespace Ludo
{
    public enum MatchKind { Computer, PassAndPlay, Online, Private }

    /// <summary>What the player picked on the match setup screen.</summary>
    [Serializable]
    public sealed class MatchSetup
    {
        public MatchKind Kind = MatchKind.Computer;
        public int Players = 4;
        public MatchMode Mode = MatchMode.Classic;
        public int Tokens = 4;
        public BotLevel BotLevel = BotLevel.Med;
        public int EntryCoins;

        public MatchSetup Copy() => (MatchSetup)MemberwiseClone();

        public bool IsOnline => Kind == MatchKind.Online || Kind == MatchKind.Private;

        public string Describe()
        {
            string mode = Mode == MatchMode.Quick ? "Quick" : Mode == MatchMode.Master ? "Master" : "Classic";
            return mode + " " + Players + "P";
        }

        public JObject ToJson() => new JObject
        {
            ["kind"] = Kind.ToString(), ["players"] = Players, ["mode"] = Rules.Key(Mode),
            ["tokens"] = Tokens, ["bot"] = Rules.Key(BotLevel), ["entry"] = EntryCoins,
        };

        public static MatchSetup FromJson(string json)
        {
            var s = new MatchSetup();
            if (string.IsNullOrEmpty(json)) return s;
            try
            {
                var j = JObject.Parse(json);
                MatchKind kind;
                if (Enum.TryParse((string)j["kind"] ?? "", out kind)) s.Kind = kind;
                s.Players = Math.Max(2, Math.Min(4, (int?)j["players"] ?? 4));
                s.Mode = Rules.ParseMode((string)j["mode"]);
                s.Tokens = ((int?)j["tokens"] ?? 4) == 2 ? 2 : 4;
                var bot = (string)j["bot"];
                s.BotLevel = bot == "easy" ? BotLevel.Easy : bot == "pro" ? BotLevel.Pro : BotLevel.Med;
                s.EntryCoins = Math.Max(0, (int?)j["entry"] ?? 0);
            }
            catch (Exception) { }
            return s;
        }

        /// <summary>Settings sent to the server; also used to compare quick-play tables.</summary>
        public static MatchSetup FromRoom(JToken settings, MatchKind kind)
        {
            var s = new MatchSetup { Kind = kind };
            if (settings == null) return s;
            s.Players = (int?)settings["max_players"] ?? 4;
            s.Mode = Rules.ParseMode((string)settings["mode"]);
            s.Tokens = (int?)settings["tokens_per_player"] ?? 4;
            s.EntryCoins = (int?)settings["entry_coins"] ?? 0;
            return s;
        }
    }

    public sealed class SeatView
    {
        public int Seat;
        public string Name;
        public PlayerColor Color;
        public int[] Tokens;
        public int Rank;
        public int Home;
        public bool IsYou;
        public bool IsBot;
        public bool Connected = true;
        public bool Auto;
        public bool Left;
        public string AvatarColor;
        public int UserId;
    }

    public sealed class ResultRow
    {
        public int Seat;
        public string Name;
        public PlayerColor Color;
        public int Rank;
        public int Coins;
        public int Xp;
        public bool IsYou;
        public bool IsBot;
        public int Captures;
        public List<string> NewAchievements = new List<string>();
    }

    public sealed class MatchSnapshot
    {
        public MatchKind Kind;
        public MatchMode Mode;
        public int TokensPerPlayer = 4;
        public List<SeatView> Seats = new List<SeatView>();
        public int Current;
        public Phase Phase;
        public int Dice;
        /// <summary>Tokens the person holding the phone may tap now.</summary>
        public List<int> ValidMoves = new List<int>();
        public bool CanRoll;
        /// <summary>Colour drawn at the bottom-left of the board.</summary>
        public PlayerColor ViewColor = PlayerColor.Blue;
        /// <summary>Time.realtimeSinceStartup when the current turn times out, 0 when there is no timer.</summary>
        public float DeadlineAt;
        public float TurnSeconds = 15f;
        public int Pot;
        public string Status = "";
        public List<GameEvent> Events = new List<GameEvent>();
        public List<ResultRow> Results;

        public bool Finished => Phase == Phase.Finished;
        public SeatView CurrentSeat => Seats.Count > Current && Current >= 0 ? Seats[Current] : null;

        public SeatView You
        {
            get
            {
                foreach (var s in Seats) if (s.IsYou) return s;
                return null;
            }
        }
    }

    public interface IMatch
    {
        MatchSetup Setup { get; }
        MatchSnapshot Latest { get; }
        bool CanRestart { get; }
        /// <summary>True when every player sits at this phone (pass and play).</summary>
        bool SharedScreen { get; }

        /// <summary>A new state with the events that led to it, in order.</summary>
        event Action<MatchSnapshot> Updated;
        event Action<int, string> Reacted;
        /// <summary>Problems worth a toast.</summary>
        event Action<string> Problem;
        /// <summary>Connection notice for the banner; null clears it.</summary>
        event Action<string> Notice;
        /// <summary>The match cannot continue (room closed, kicked...).</summary>
        event Action<string> Ended;

        void Start();
        void Roll();
        void Move(int token);
        void React(string emoji);
        void Restart();
        void Leave();
        /// <summary>Called every frame by the game screen. viewBusy is true while animations play.</summary>
        void Tick(float dt, bool viewBusy);
    }

    public static class MatchText
    {
        public static string Who(MatchSnapshot s, int seat)
        {
            if (seat < 0 || seat >= s.Seats.Count) return "Player";
            var p = s.Seats[seat];
            return p.IsYou && !(s.Kind == MatchKind.PassAndPlay) ? "You" : p.Name;
        }

        /// <summary>One line for the match log, or null.</summary>
        public static string Describe(GameEvent e, MatchSnapshot s)
        {
            switch (e.Kind)
            {
                case GameEvent.Roll: return Who(s, e.Seat) + " rolled a " + e.Value;
                case GameEvent.ThreeSixes: return Who(s, e.Seat) + " rolled three 6s. Turn over!";
                case GameEvent.NoMoves: return Who(s, e.Seat) + " had no moves";
                case GameEvent.Move:
                    if (e.Captured.Count > 0)
                    {
                        var names = new List<string>();
                        foreach (var c in e.Captured) names.Add(Who(s, c.Seat));
                        return Who(s, e.Seat) + " captured " + string.Join(", ", names) + "!";
                    }
                    if (e.ReachedHome) return Who(s, e.Seat) + " brought a token home";
                    if (e.From < 0) return Who(s, e.Seat) + " entered the board";
                    return null;
                case GameEvent.PlayerFinished: return Who(s, e.Seat) + " finished " + Fmt.Ordinal(e.Rank);
                case GameEvent.GameOver: return "Match complete";
                case "joined": return (e.Name ?? "A player") + " joined";
                case "left": return (e.Name ?? "A player") + " left";
                default: return null;
            }
        }
    }
}
