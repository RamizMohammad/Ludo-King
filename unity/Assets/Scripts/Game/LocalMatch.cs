// A match played on this phone: against the computer, or pass-and-play.
// Runs the C# rules engine and waits for the board animations before the computer acts.
using System;
using System.Collections.Generic;
using System.Linq;
using Ludo.Engine;

namespace Ludo
{
    public sealed class LocalMatch : IMatch
    {
        static readonly string[] BotNames = { "Maya", "Leo", "Zara", "Rohan", "Sofia", "Kai", "Ivy", "Omar", "Nina", "Arjun" };

        public MatchSetup Setup { get; }
        public MatchSnapshot Latest { get; private set; }
        public bool CanRestart => true;
        public bool SharedScreen => Setup.Kind == MatchKind.PassAndPlay;

        public event Action<MatchSnapshot> Updated;
        public event Action<int, string> Reacted;
        public event Action<string> Problem;
        public event Action<string> Notice;
        public event Action<string> Ended;

        readonly Random rng = new Random();
        readonly string playerName;
        GameState game;
        float wait;
        bool autoMovePending;
        int autoMoveToken = -1;

        bool VsComputer => Setup.Kind == MatchKind.Computer;

        public LocalMatch(MatchSetup setup, string playerName)
        {
            Setup = setup.Copy();
            if (Setup.Kind != MatchKind.PassAndPlay) Setup.Kind = MatchKind.Computer;
            this.playerName = string.IsNullOrWhiteSpace(playerName) ? "You" : playerName;
        }

        public void Start() { NewGame(); }

        void NewGame()
        {
            int n = Setup.Players;
            var names = new List<string>();
            if (VsComputer)
            {
                // The person always plays blue, the last colour in turn order.
                var bots = BotNames.OrderBy(_ => rng.Next()).Take(n - 1);
                names.AddRange(bots);
                names.Add(playerName);
            }
            else
            {
                var colors = Rules.ColorsFor(n);
                for (int i = 0; i < n; i++) names.Add(ColorWord(colors[i]));
            }
            var botFlags = new List<bool>();
            for (int i = 0; i < n; i++) botFlags.Add(VsComputer && i < n - 1);
            game = GameState.New(names, new GameConfig(Setup.Mode, Setup.Tokens), botFlags, Setup.BotLevel, -1, rng);
            wait = 0.9f;
            autoMovePending = false;
            Publish(new List<GameEvent> { new GameEvent { Kind = "start", Seat = game.Current } });
        }

        static string ColorWord(PlayerColor c)
        {
            switch (c)
            {
                case PlayerColor.Red: return "Red";
                case PlayerColor.Green: return "Green";
                case PlayerColor.Yellow: return "Yellow";
                default: return "Blue";
            }
        }

        bool IsYou(int seat) => VsComputer ? seat == game.Players.Count - 1 : false;

        bool HumanTurn => !game.IsOver && !game.CurrentPlayer.IsBot;

        public void Roll()
        {
            if (!HumanTurn || game.Phase != Phase.Roll) return;
            Apply(game.Roll(0, rng));
            // One possible move (or all moves land on the same square): play it for them.
            if (HumanTurn && game.Phase == Phase.Move)
            {
                var moves = game.ValidMoves;
                bool sameSpot = moves.Select(m => game.CurrentPlayer.Tokens[m]).Distinct().Count() == 1;
                if (moves.Count == 1 || sameSpot)
                {
                    autoMovePending = true;
                    autoMoveToken = moves[0];
                    wait = 0.35f;
                }
            }
        }

        public void Move(int token)
        {
            if (!HumanTurn || game.Phase != Phase.Move) return;
            autoMovePending = false;
            try
            {
                Apply(game.Move(token));
            }
            catch (RuleException e)
            {
                Problem?.Invoke(e.Message);
            }
        }

        public void React(string emoji)
        {
            int seat = VsComputer ? game.Players.Count - 1 : game.Current;
            Reacted?.Invoke(seat, emoji);
            // The computer sometimes answers.
            if (VsComputer && rng.NextDouble() < 0.5)
            {
                int bot = rng.Next(game.Players.Count - 1);
                var answer = Art.Reactions[rng.Next(Art.Reactions.Length)];
                Tween.Delay(0.8f + (float)rng.NextDouble(), () => Reacted?.Invoke(bot, answer));
            }
        }

        public void Restart() { NewGame(); }

        public void Leave() { }

        public void Tick(float dt, bool viewBusy)
        {
            if (game == null || game.IsOver || viewBusy) return;
            if (wait > 0)
            {
                wait -= dt;
                return;
            }
            if (autoMovePending)
            {
                autoMovePending = false;
                if (HumanTurn && game.Phase == Phase.Move && game.ValidMoves.Contains(autoMoveToken))
                    Apply(game.Move(autoMoveToken));
                return;
            }
            if (!game.CurrentPlayer.IsBot) return;
            var events = game.Phase == Phase.Roll
                ? game.Roll(0, rng)
                : game.Move(LudoBot.ChooseMove(game, game.CurrentPlayer.BotLevel, rng));
            Apply(events);
            wait = game.Phase == Phase.Move ? 0.35f : 0.45f;
        }

        void Apply(List<GameEvent> events)
        {
            Publish(events);
            if (game.IsOver) wait = 0;
        }

        void Publish(List<GameEvent> events)
        {
            var s = new MatchSnapshot
            {
                Kind = Setup.Kind,
                Mode = Setup.Mode,
                TokensPerPlayer = Setup.Tokens,
                Current = game.Current,
                Phase = game.Phase,
                Dice = game.Dice,
                ViewColor = PlayerColor.Blue,
                Events = events,
            };
            for (int i = 0; i < game.Players.Count; i++)
            {
                var p = game.Players[i];
                s.Seats.Add(new SeatView
                {
                    Seat = i,
                    Name = p.Name,
                    Color = p.Color,
                    Tokens = (int[])p.Tokens.Clone(),
                    Rank = p.Rank,
                    Home = p.HomeCount(),
                    IsYou = IsYou(i),
                    IsBot = p.IsBot,
                    AvatarColor = IsYou(i) ? Rules.Key(Session.Color) : Rules.Key(p.Color),
                });
            }
            bool human = HumanTurn;
            s.CanRoll = human && game.Phase == Phase.Roll;
            s.ValidMoves = human && game.Phase == Phase.Move && !autoMovePending ? new List<int>(game.ValidMoves) : new List<int>();
            var cur = game.CurrentPlayer;
            if (game.IsOver) s.Status = "Match complete";
            else if (!human) s.Status = cur.Name + " is playing…";
            else if (game.Phase == Phase.Roll) s.Status = VsComputer ? "Your turn! Tap the dice to roll" : cur.Name + "'s turn: tap the dice";
            else s.Status = VsComputer ? "Tap a glowing token to move " + game.Dice : cur.Name + ": tap a glowing token";
            if (game.IsOver)
            {
                s.Results = new List<ResultRow>();
                foreach (int i in game.Standings())
                {
                    var p = game.Players[i];
                    s.Results.Add(new ResultRow
                    {
                        Seat = i, Name = p.Name, Color = p.Color, Rank = p.Rank, IsYou = IsYou(i), IsBot = p.IsBot,
                        Captures = p.Captures,
                    });
                }
            }
            Latest = s;
            Updated?.Invoke(s);
        }

        // Unused events for local play, declared for the interface.
        void Silence()
        {
            Notice?.Invoke(null);
            Ended?.Invoke(null);
        }
    }
}
