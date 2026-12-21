using System;
using System.Collections.Generic;

namespace GharGharLudo.Core
{
    /// <summary>
    /// Computer opponents. They see only what a human sees (the board and the current roll) and never the future dice.
    ///   Easy   moves often at random, otherwise pushes its furthest piece.
    ///   Normal weighs captures, safety, entering and getting home for the piece it moves.
    ///   Hard   scores the whole position after each move, including the risk to every one of its pieces.
    /// </summary>
    public static class LudoAi
    {
        /// <summary>Returns the piece to move with the current roll, or -1 when no move is legal.</summary>
        public static int ChoosePiece(MatchState s, AiLevel level, DeterministicRandom rng)
        {
            var legal = LudoRules.LegalPieces(s);
            if (legal.Count == 0) return -1;
            if (legal.Count == 1) return legal[0];
            int pl = s.Current;
            var pieces = s.Players[pl].Pieces;

            // Pieces on the same square make the same move; keep one of each.
            var options = new List<int>();
            foreach (int k in legal)
            {
                bool dup = false;
                foreach (int o in options) if (pieces[o] == pieces[k]) { dup = true; break; }
                if (!dup) options.Add(k);
            }
            if (options.Count == 1) return options[0];

            if (level == AiLevel.Easy)
            {
                if (rng != null && rng.NextDouble() < 0.45) return options[rng.Next(options.Count)];
                int best = options[0];
                foreach (int k in options)
                {
                    int pk = pieces[k], pb = pieces[best];
                    // Enter a new piece if possible, otherwise push the furthest one.
                    if (pk == Board.Base && pb != Board.Base) best = k;
                    else if (pb != Board.Base && pk != Board.Base && Board.Distance(pk) > Board.Distance(pb)) best = k;
                }
                return best;
            }

            int choice = options[0];
            double bestScore = double.NegativeInfinity;
            foreach (int k in options)
            {
                double score = level == AiLevel.Hard ? ScoreHard(s, k) : ScoreNormal(s, k);
                if (rng != null) score += rng.NextDouble() * 0.01; // break exact ties without bias
                if (score > bestScore) { bestScore = score; choice = k; }
            }
            return choice;
        }

        // ---------------- Normal ----------------

        static double ScoreNormal(MatchState s, int piece)
        {
            int pl = s.Current;
            int from = s.Players[pl].Pieces[piece];
            var sim = s.Clone();
            var o = LudoRules.ApplyMove(sim, piece);
            double score = 0;

            foreach (var c in o.Captures) score += 60 + Board.Distance(c.FromPos) * 0.8;
            if (o.ReachedHome) score += 45;
            if (o.Entered) score += 32;
            if (o.EnteredLane) score += 22;
            if (o.LandedSafe) score += 12;
            if (o.FormedWall) score += 10;
            if (o.LaneUnlocked) score += 25;
            if (o.ExtraRoll && o.Captures.Count == 0 && !o.ReachedHome) score += 2;

            double dangerBefore = Danger(s, pl, from);
            double dangerAfter = Danger(sim, pl, o.To);
            double worth = 10 + Board.Distance(from) * 0.6;
            score += dangerBefore * worth * 1.6;   // escaping danger
            score -= dangerAfter * worth * 2.2;    // walking into it
            score += o.Roll * 0.4 + Board.Distance(o.To) * 0.05;
            if (o.GameOver || o.PlayerFinished) score += 500;
            return score;
        }

        // ---------------- Hard ----------------

        const double HardBlend = 0.6;

        static double ScoreHard(MatchState s, int piece)
        {
            int pl = s.Current;
            var sim = s.Clone();
            var o = LudoRules.ApplyMove(sim, piece);
            if (o.PlayerFinished) return 10000 - o.PlaceEarned;
            // The Normal judgement of this move, plus how the whole position changes (risk to every piece, opponents set back).
            double score = ScoreNormal(s, piece) + HardBlend * (Evaluate(sim, pl) - Evaluate(s, pl));
            return score;
        }

        /// <summary>Static value of a position for one player: own progress at risk, minus the opponents' progress.</summary>
        public static double Evaluate(MatchState s, int pl)
        {
            double own = 0;
            var me = s.Players[pl];
            for (int k = 0; k < Board.PiecesPerPlayer; k++)
            {
                int pos = me.Pieces[k];
                double v = PieceValue(pos);
                double d = Danger(s, pl, pos);
                own += v - d * (v + 12);
            }
            if (s.Rules.CaptureUnlocksHome && !s.LaneOpen(pl))
            {
                // Hunting matters more while the home lane is shut.
                own -= 18;
            }

            // Opponents: half the strongest one's progress, half the average, so leaders get attacked first.
            double max = 0, sum = 0;
            int n = 0;
            for (int i = 0; i < s.Players.Length; i++)
            {
                if (i == pl || s.Players[i].Finished) continue;
                double t = 0;
                foreach (int pos in s.Players[i].Pieces) t += PieceValue(pos);
                max = Math.Max(max, t);
                sum += t;
                n++;
            }
            double them = n == 0 ? 0 : 0.5 * max + 0.5 * sum / n;
            return own - 0.55 * them;
        }

        static double PieceValue(int pos)
        {
            if (pos < 0) return 0;
            double v = 12 + Board.Distance(pos);
            if (pos >= Board.Home) v += 18;
            else if (Board.IsInLane(pos)) v += 9;
            return v;
        }

        /// <summary>
        /// Rough chance that the piece at <paramref name="pos"/> is captured before its owner moves again:
        /// for every opponent piece behind it, 1/6 if it is 1 to 6 squares back, 1/36 if 7 to 12 (a 6 and then the rest).
        /// </summary>
        public static double Danger(MatchState s, int pl, int pos)
        {
            var me = s.Players[pl];
            int cell = Board.AbsoluteCell(me.Color, pos);
            if (cell < 0 || Board.IsSafeCell(cell, s.Rules.StarsAreSafe)) return 0;
            if (s.Rules.Blocks == BlockRule.Wall)
            {
                int own = 0;
                foreach (var p in me.Pieces) if (Board.AbsoluteCell(me.Color, p) == cell) own++;
                if (own >= 2) return 0;
            }
            double safe = 1.0;
            for (int i = 0; i < s.Players.Length; i++)
            {
                if (i == pl || s.Players[i].Finished) continue;
                var opp = s.Players[i];
                bool open = s.LaneOpen(i);
                foreach (int start in opp.Pieces)
                {
                    if (!Board.IsOnTrack(start)) continue;
                    int q = start;
                    for (int d = 1; d <= 12; d++)
                    {
                        q = Board.Step(q, open);
                        if (!Board.IsOnTrack(q)) break;
                        if (Board.AbsoluteCell(opp.Color, q) == cell)
                        {
                            double p = d <= 6 ? 1.0 / 6.0 : (s.Rules.BonusOnSix ? 1.0 / 36.0 : 0.0);
                            safe *= 1.0 - p;
                            break;
                        }
                    }
                }
            }
            return 1.0 - safe;
        }
    }
}
