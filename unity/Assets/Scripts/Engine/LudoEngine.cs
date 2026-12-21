// Ludo rules engine. C# port of backend/app/game/engine.py (backend branch).
// Pure C#, no Unity types, so it behaves exactly like the server. Keep the two in step.
//
// A token's progress is counted from its own start square:
//   -1       in the yard
//   0..50    on the 52-square main track
//   51..55   in the colour's home column
//   56       finished
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ludo.Engine
{
    public enum PlayerColor { Red = 0, Green = 1, Yellow = 2, Blue = 3 }

    public enum MatchMode { Classic, Quick, Master }

    public enum Phase { Roll, Move, Finished }

    public enum BotLevel { Easy, Med, Pro }

    public class RuleException : Exception
    {
        public RuleException(string message) : base(message) { }
    }

    public static class Rules
    {
        public const int TrackLength = 52;
        public const int Base = -1;
        public const int LastTrackProgress = 50;
        public const int Finish = 56;

        static readonly HashSet<int> SafeIndices = new HashSet<int> { 0, 8, 13, 21, 26, 34, 39, 47 };

        public static int StartIndex(PlayerColor color) => (int)color * 13;

        public static bool IsSafe(int absIndex) => SafeIndices.Contains(absIndex);

        /// <summary>Square on the 52-square track, or -1 when the token is not on the track.</summary>
        public static int AbsoluteIndex(PlayerColor color, int progress)
        {
            if (progress < 0 || progress > LastTrackProgress) return -1;
            return (StartIndex(color) + progress) % TrackLength;
        }

        /// <summary>Colours used for each table size, in turn order. Blue is always in.</summary>
        public static PlayerColor[] ColorsFor(int players)
        {
            switch (players)
            {
                case 2: return new[] { PlayerColor.Green, PlayerColor.Blue };
                case 3: return new[] { PlayerColor.Red, PlayerColor.Green, PlayerColor.Blue };
                case 4: return new[] { PlayerColor.Red, PlayerColor.Green, PlayerColor.Yellow, PlayerColor.Blue };
                default: throw new RuleException("a game needs 2, 3 or 4 players");
            }
        }

        public static string Key(PlayerColor c) => c.ToString().ToLowerInvariant();

        public static PlayerColor ParseColor(string s)
        {
            switch ((s ?? "").ToLowerInvariant())
            {
                case "red": return PlayerColor.Red;
                case "green": return PlayerColor.Green;
                case "yellow": return PlayerColor.Yellow;
                default: return PlayerColor.Blue;
            }
        }

        public static string Key(MatchMode m) => m.ToString().ToLowerInvariant();

        public static MatchMode ParseMode(string s)
        {
            switch ((s ?? "").ToLowerInvariant())
            {
                case "quick": return MatchMode.Quick;
                case "master": return MatchMode.Master;
                default: return MatchMode.Classic;
            }
        }

        public static Phase ParsePhase(string s)
        {
            switch ((s ?? "").ToLowerInvariant())
            {
                case "move": return Phase.Move;
                case "finished": return Phase.Finished;
                default: return Phase.Roll;
            }
        }

        public static string Key(BotLevel b) => b.ToString().ToLowerInvariant();
    }

    public sealed class Capture
    {
        public int Seat;
        public int Token;
    }

    /// <summary>One thing that happened. Kinds match the server's event dicts.</summary>
    public sealed class GameEvent
    {
        public const string Roll = "roll";
        public const string ThreeSixes = "three_sixes";
        public const string NoMoves = "no_moves";
        public const string Move = "move";
        public const string PlayerFinished = "player_finished";
        public const string GameOver = "game_over";
        public const string Turn = "turn";

        public string Kind;
        public int Seat = -1;
        public int Value;
        public int Token = -1;
        public int From;
        public int To;
        public List<Capture> Captured = new List<Capture>();
        public bool ReachedHome;
        public int Rank;
        public List<int> Ranking = new List<int>();
        public string Name;
    }

    public sealed class GameConfig
    {
        public MatchMode Mode;
        public int TokensPerPlayer;

        public GameConfig(MatchMode mode = MatchMode.Classic, int tokensPerPlayer = 4)
        {
            if (tokensPerPlayer != 2 && tokensPerPlayer != 4) throw new RuleException("tokens_per_player must be 2 or 4");
            Mode = mode;
            TokensPerPlayer = tokensPerPlayer;
        }
    }

    public sealed class Player
    {
        public PlayerColor Color;
        public string Name;
        public int[] Tokens;
        public bool IsBot;
        public BotLevel BotLevel = BotLevel.Med;
        public int Rank; // 0 = still playing
        public int Captures;
        public int SixesRolled;
        public int MaxCapturesInTurn;
        public int TokensLost;
        public bool RolledTripleSix;

        public bool Finished => Rank > 0;

        public int HomeCount()
        {
            int n = 0;
            foreach (var p in Tokens) if (p == Rules.Finish) n++;
            return n;
        }

        public int TotalProgress() => Tokens.Sum();
    }

    public sealed class GameState
    {
        public GameConfig Config;
        public List<Player> Players;
        public int Current;
        public Phase Phase = Phase.Roll;
        public int Dice; // 0 = none
        public int SixesInRow;
        public int CapturesThisTurn;
        public List<int> ValidMoves = new List<int>();
        public int TurnNumber;

        public static GameState New(IList<string> names, GameConfig config, IList<bool> bots = null,
            BotLevel botLevel = BotLevel.Med, int first = -1, Random rng = null)
        {
            int n = names.Count;
            var colors = Rules.ColorsFor(n);
            config = config ?? new GameConfig();
            rng = rng ?? new Random();
            var players = new List<Player>();
            for (int i = 0; i < n; i++)
            {
                var tokens = new int[config.TokensPerPlayer];
                for (int t = 0; t < tokens.Length; t++) tokens[t] = Rules.Base;
                players.Add(new Player
                {
                    Color = colors[i],
                    Name = names[i],
                    Tokens = tokens,
                    IsBot = bots != null && bots[i],
                    BotLevel = botLevel,
                });
            }
            return new GameState
            {
                Config = config,
                Players = players,
                Current = first >= 0 ? first : rng.Next(n),
            };
        }

        public Player CurrentPlayer => Players[Current];
        public bool IsOver => Phase == Phase.Finished;

        public bool CanMove(Player player, int token, int dice)
        {
            int p = player.Tokens[token];
            if (p == Rules.Finish) return false;
            if (p == Rules.Base) return dice == 6;
            int target = p + dice;
            if (target > Rules.Finish) return false;
            if (Config.Mode == MatchMode.Master && player.Captures == 0 && target > Rules.LastTrackProgress) return false;
            return true;
        }

        public List<int> ComputeValidMoves(int dice)
        {
            var player = CurrentPlayer;
            var list = new List<int>();
            for (int i = 0; i < player.Tokens.Length; i++)
                if (CanMove(player, i, dice)) list.Add(i);
            return list;
        }

        /// <summary>Player indexes, best first (finished by rank, others by progress).</summary>
        public List<int> Standings()
        {
            var finished = Enumerable.Range(0, Players.Count).Where(i => Players[i].Rank > 0)
                .OrderBy(i => Players[i].Rank).ToList();
            var rest = Enumerable.Range(0, Players.Count).Where(i => Players[i].Rank == 0)
                .OrderByDescending(i => Players[i].HomeCount())
                .ThenByDescending(i => Players[i].TotalProgress()).ToList();
            finished.AddRange(rest);
            return finished;
        }

        public List<GameEvent> Roll(int value = 0, Random rng = null)
        {
            if (Phase != Phase.Roll) throw new RuleException("not time to roll");
            if (value == 0) value = (rng ?? new Random()).Next(1, 7);
            if (value < 1 || value > 6) throw new RuleException("dice must be 1..6");
            var player = CurrentPlayer;
            Dice = value;
            var events = new List<GameEvent> { new GameEvent { Kind = GameEvent.Roll, Seat = Current, Value = value } };
            if (value != 6)
            {
                SixesInRow = 0;
            }
            else
            {
                SixesInRow++;
                player.SixesRolled++;
                if (SixesInRow == 3)
                {
                    player.RolledTripleSix = true;
                    events.Add(new GameEvent { Kind = GameEvent.ThreeSixes, Seat = Current });
                    NextPlayer(events);
                    return events;
                }
            }
            var moves = ComputeValidMoves(value);
            if (moves.Count == 0)
            {
                events.Add(new GameEvent { Kind = GameEvent.NoMoves, Seat = Current });
                NextPlayer(events);
                return events;
            }
            ValidMoves = moves;
            Phase = Phase.Move;
            return events;
        }

        public List<GameEvent> Move(int token)
        {
            if (Phase != Phase.Move || Dice == 0) throw new RuleException("not time to move");
            if (!ValidMoves.Contains(token)) throw new RuleException("that token cannot move");
            int seat = Current;
            var player = CurrentPlayer;
            int dice = Dice;
            int before = player.Tokens[token];
            int after = before == Rules.Base ? 0 : before + dice;
            player.Tokens[token] = after;

            var captured = new List<Capture>();
            int abs = Rules.AbsoluteIndex(player.Color, after);
            if (abs >= 0 && !Rules.IsSafe(abs))
            {
                for (int j = 0; j < Players.Count; j++)
                {
                    if (j == seat) continue;
                    var other = Players[j];
                    for (int k = 0; k < other.Tokens.Length; k++)
                    {
                        if (Rules.AbsoluteIndex(other.Color, other.Tokens[k]) == abs)
                        {
                            other.Tokens[k] = Rules.Base;
                            other.TokensLost++;
                            captured.Add(new Capture { Seat = j, Token = k });
                        }
                    }
                }
            }
            if (captured.Count > 0)
            {
                player.Captures += captured.Count;
                CapturesThisTurn += captured.Count;
                player.MaxCapturesInTurn = Math.Max(player.MaxCapturesInTurn, CapturesThisTurn);
            }

            bool reachedHome = after == Rules.Finish;
            var events = new List<GameEvent>
            {
                new GameEvent
                {
                    Kind = GameEvent.Move, Seat = seat, Token = token, From = before, To = after,
                    Captured = captured, ReachedHome = reachedHome,
                },
            };

            bool playerDone = Config.Mode != MatchMode.Quick
                ? player.HomeCount() == player.Tokens.Length
                : player.HomeCount() >= 1;
            if (playerDone)
            {
                FinishPlayer(seat, events);
                if (Config.Mode == MatchMode.Quick || UnfinishedCount() <= 1)
                {
                    EndGame(events);
                    return events;
                }
                NextPlayer(events);
                return events;
            }

            bool bonus = dice == 6 || captured.Count > 0 || reachedHome;
            if (bonus) SamePlayerAgain();
            else NextPlayer(events);
            return events;
        }

        /// <summary>One automatic step for the current player (bots and timeouts).</summary>
        public List<GameEvent> AutoPlay(Random rng)
        {
            if (Phase == Phase.Roll) return Roll(0, rng);
            if (Phase == Phase.Move)
            {
                var level = CurrentPlayer.IsBot ? CurrentPlayer.BotLevel : BotLevel.Med;
                return Move(LudoBot.ChooseMove(this, level, rng));
            }
            return new List<GameEvent>();
        }

        int UnfinishedCount() => Players.Count(p => !p.Finished);

        void FinishPlayer(int seat, List<GameEvent> events)
        {
            int rank = Players.Count(p => p.Finished) + 1;
            Players[seat].Rank = rank;
            events.Add(new GameEvent { Kind = GameEvent.PlayerFinished, Seat = seat, Rank = rank });
        }

        void EndGame(List<GameEvent> events)
        {
            foreach (int idx in Standings())
                if (!Players[idx].Finished) FinishPlayer(idx, events);
            Phase = Phase.Finished;
            ValidMoves = new List<int>();
            Dice = 0;
            events.Add(new GameEvent { Kind = GameEvent.GameOver, Ranking = Standings() });
        }

        void SamePlayerAgain()
        {
            Phase = Phase.Roll;
            ValidMoves = new List<int>();
            TurnNumber++;
        }

        void NextPlayer(List<GameEvent> events)
        {
            int n = Players.Count;
            int next = Current;
            for (int i = 0; i < n; i++)
            {
                next = (next + 1) % n;
                if (!Players[next].Finished) break;
            }
            Current = next;
            Phase = Phase.Roll;
            ValidMoves = new List<int>();
            SixesInRow = 0;
            CapturesThisTurn = 0;
            TurnNumber++;
            events.Add(new GameEvent { Kind = GameEvent.Turn, Seat = next });
        }
    }
}
