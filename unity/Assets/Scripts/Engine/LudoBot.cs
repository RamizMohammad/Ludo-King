// Computer player. Port of backend/app/game/bot.py: easy (random), med (greedy), pro (greedy + danger).
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ludo.Engine
{
    public static class LudoBot
    {
        /// <summary>True when an opponent token could land on absIndex with one roll.</summary>
        static bool Threatened(GameState state, int seat, int absIndex)
        {
            if (Rules.IsSafe(absIndex)) return false;
            for (int j = 0; j < state.Players.Count; j++)
            {
                var other = state.Players[j];
                if (j == seat || other.Finished) continue;
                foreach (int op in other.Tokens)
                {
                    int oppAbs = Rules.AbsoluteIndex(other.Color, op);
                    if (oppAbs < 0) continue;
                    int distance = ((absIndex - oppAbs) % Rules.TrackLength + Rules.TrackLength) % Rules.TrackLength;
                    if (distance >= 1 && distance <= 6 && op + distance <= Rules.LastTrackProgress) return true;
                }
            }
            return false;
        }

        public static double ScoreMove(GameState state, int token, BotLevel level)
        {
            int seat = state.Current;
            var player = state.Players[seat];
            int dice = state.Dice;
            int before = player.Tokens[token];
            int after = before == Rules.Base ? 0 : before + dice;
            double score = 0;

            int afterAbs = Rules.AbsoluteIndex(player.Color, after);
            if (afterAbs >= 0 && !Rules.IsSafe(afterAbs))
            {
                for (int j = 0; j < state.Players.Count; j++)
                {
                    if (j == seat) continue;
                    var other = state.Players[j];
                    foreach (int op in other.Tokens)
                        if (Rules.AbsoluteIndex(other.Color, op) == afterAbs) score += 100 + op;
                }
            }
            if (after == Rules.Finish) score += 80;
            if (before == Rules.Base) score += 50;
            if (afterAbs >= 0 && Rules.IsSafe(afterAbs)) score += 25;
            if (before <= Rules.LastTrackProgress && Rules.LastTrackProgress < after) score += 30;
            score += after * 0.4;

            if (level == BotLevel.Pro)
            {
                int beforeAbs = Rules.AbsoluteIndex(player.Color, before);
                if (afterAbs >= 0 && Threatened(state, seat, afterAbs)) score -= 60;
                if (beforeAbs >= 0 && Threatened(state, seat, beforeAbs)) score += 35;
            }
            return score;
        }

        public static int ChooseMove(GameState state, BotLevel level, Random rng)
        {
            var moves = state.ValidMoves;
            if (moves.Count == 0) throw new RuleException("no valid moves");
            rng = rng ?? new Random();
            if (level == BotLevel.Easy || moves.Count == 1) return moves[rng.Next(moves.Count)];
            var scored = moves.Select(t => (score: ScoreMove(state, t, level), token: t)).ToList();
            double best = scored.Max(s => s.score);
            var top = scored.Where(s => Math.Abs(s.score - best) < 1e-9).Select(s => s.token).ToList();
            return top[rng.Next(top.Count)];
        }
    }
}
