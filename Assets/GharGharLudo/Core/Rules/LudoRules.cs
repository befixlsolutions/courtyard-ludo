using System;
using System.Collections.Generic;

namespace GharGharLudo.Core
{
    public struct PieceRef
    {
        public int Player, Piece;
        public PieceRef(int player, int piece) { Player = player; Piece = piece; }
    }

    /// <summary>One goti cut: whose piece it was, where it stood, and the way back to its yard.</summary>
    public sealed class CaptureInfo
    {
        public int Player, Piece, FromPos;
        /// <summary>The shared-track cell (0..51) where the cut happened.</summary>
        public int Cell = -1;
        /// <summary>
        /// The squares the cut piece runs back over, from the one behind where it stood down to its start square,
        /// ending with Board.Base. Views animate along this so a piece is never simply teleported home.
        /// </summary>
        public List<int> ReturnPath = new List<int>();
    }

    /// <summary>One line of the match's move history.</summary>
    public sealed class MoveRecord
    {
        public int Sequence, Turn, Player, Piece, Roll, From, To;
        public List<CaptureInfo> Captures = new List<CaptureInfo>();
    }

    /// <summary>What happened when a die was rolled.</summary>
    public sealed class RollOutcome
    {
        public int Player;
        public int Value;
        /// <summary>Pieces the player may move with this roll (empty when the turn passes).</summary>
        public List<int> Legal = new List<int>();
        /// <summary>Third 6 in a row: the turn ends with no move.</summary>
        public bool ThreeSixes;
        /// <summary>No piece can use this roll.</summary>
        public bool NoMove;
        /// <summary>No move was possible, but the roll was a 6, so the same player rolls again.</summary>
        public bool RollAgain;
        /// <summary>Who rolls next once this roll is resolved (only set when no move is needed).</summary>
        public int NextPlayer = -1;
    }

    /// <summary>What happened when a piece moved. Views animate along Path, then play reactions for Captures and home arrivals.</summary>
    public sealed class MoveOutcome
    {
        public int Player, Piece, From, To, Roll;
        /// <summary>
        /// This move's number in the match, counting from 1. Views remember the last one they played, so a move can
        /// never be animated (or its capture shown) twice, and a later online match can replay moves in the same order.
        /// </summary>
        public int Sequence;
        /// <summary>Shared-track cell where the piece landed and cut, or -1 when nothing was cut.</summary>
        public int CaptureCell = -1;
        /// <summary>Every position the piece passes through, ending at To. Entering from base gives just [0].</summary>
        public List<int> Path = new List<int>();
        public List<CaptureInfo> Captures = new List<CaptureInfo>();
        public bool Entered;
        public bool ReachedHome;
        public bool LandedSafe;
        public bool EnteredLane;
        public bool LaneUnlocked;
        public bool FormedWall;
        public bool PlayerFinished;
        public int PlaceEarned;
        public bool ExtraRoll;
        public bool GameOver;
        public int NextPlayer;
    }

    /// <summary>
    /// The Ludo rules, shared by the 2D and 3D modes and the computer players. Pure functions over MatchState;
    /// nothing here knows about animation, so the views can never change a result.
    /// </summary>
    public static class LudoRules
    {
        public static MatchState NewMatch(RuleConfig rules, IList<PlayerSetup> setups, ulong seed)
        {
            string err = rules.Validate();
            if (err != null) throw new ArgumentException(err);
            if (setups.Count != rules.PlayerCount) throw new ArgumentException("Need one setup per player.");
            var colors = RuleConfig.SeatColors(rules.PlayerCount);
            var st = new MatchState
            {
                Rules = rules.Clone(),
                Players = new PlayerState[rules.PlayerCount],
                Dice = new DeterministicRandom(seed),
            };
            for (int i = 0; i < rules.PlayerCount; i++)
            {
                var s = setups[i];
                var p = new PlayerState
                {
                    Color = colors[i], Name = s.Name, IsComputer = s.IsComputer, Level = s.Level,
                    Characters = s.Characters != null && s.Characters.Length == 4 ? (string[])s.Characters.Clone() : new[] { "", "", "", "" },
                };
                for (int k = 0; k < rules.PiecesStartOut; k++) p.Pieces[k] = 0;
                st.Players[i] = p;
            }
            return st;
        }

        public static bool CanEnter(RuleConfig r, int roll) => roll == 6 || (r.Entry == EntryRule.OneOrSix && roll == 1);

        /// <summary>All pieces of every player on a shared-track cell.</summary>
        public static List<PieceRef> PiecesOnCell(MatchState s, int cell)
        {
            var list = new List<PieceRef>();
            for (int pl = 0; pl < s.Players.Length; pl++)
            {
                var p = s.Players[pl];
                for (int k = 0; k < Board.PiecesPerPlayer; k++)
                    if (Board.AbsoluteCell(p.Color, p.Pieces[k]) == cell) list.Add(new PieceRef(pl, k));
            }
            return list;
        }

        /// <summary>True when walls are on and a player other than <paramref name="mover"/> has two or more pieces on the cell.</summary>
        public static bool IsWallAgainst(MatchState s, int cell, int mover)
        {
            if (s.Rules.Blocks != BlockRule.Wall || cell < 0) return false;
            for (int pl = 0; pl < s.Players.Length; pl++)
            {
                if (pl == mover) continue;
                var p = s.Players[pl];
                int n = 0;
                for (int k = 0; k < Board.PiecesPerPlayer; k++) if (Board.AbsoluteCell(p.Color, p.Pieces[k]) == cell) n++;
                if (n >= 2) return true;
            }
            return false;
        }

        /// <summary>
        /// Positions the piece would pass through with this roll, ending at its destination; null if the move is not allowed.
        /// </summary>
        public static List<int> MovePath(MatchState s, int player, int piece, int roll)
        {
            if (roll < 1 || roll > 6) return null;
            var p = s.Players[player];
            int pos = p.Pieces[piece];
            if (pos >= Board.Home) return null;
            if (pos == Board.Base)
            {
                if (!CanEnter(s.Rules, roll)) return null;
                if (IsWallAgainst(s, Board.AbsoluteCell(p.Color, 0), player)) return null;
                return new List<int> { 0 };
            }
            bool open = s.LaneOpen(player);
            var path = new List<int>(roll);
            for (int i = 0; i < roll; i++)
            {
                if (pos >= Board.Home) return null;               // would overshoot home: exact roll needed
                pos = Board.Step(pos, open);
                if (IsWallAgainst(s, Board.AbsoluteCell(p.Color, pos), player)) return null;
                path.Add(pos);
            }
            return path;
        }

        public static List<int> LegalPieces(MatchState s, int player, int roll)
        {
            var list = new List<int>();
            for (int k = 0; k < Board.PiecesPerPlayer; k++)
                if (MovePath(s, player, k, roll) != null) list.Add(k);
            return list;
        }

        /// <summary>
        /// The opponent pieces this move would cut, without changing anything: empty when the move is illegal, ends
        /// on a safe square (start or star), ends off the shared track, or finds nobody there. Used for hints and the AI.
        /// </summary>
        public static List<PieceRef> WouldCapture(MatchState s, int player, int piece, int roll)
        {
            var list = new List<PieceRef>();
            var path = MovePath(s, player, piece, roll);
            if (path == null) return list;
            int cell = Board.AbsoluteCell(s.Players[player].Color, path[path.Count - 1]);
            if (cell < 0 || Board.IsSafeCell(cell, s.Rules.StarsAreSafe)) return list;
            foreach (var r in PiecesOnCell(s, cell)) if (r.Player != player) list.Add(r);
            return list;
        }

        public static List<int> LegalPieces(MatchState s) =>
            s.Phase == Phase.AwaitMove ? LegalPieces(s, s.Current, s.Roll) : new List<int>();

        /// <summary>Rolls the match's own die and applies the result.</summary>
        public static RollOutcome Roll(MatchState s) => ApplyRoll(s, s.Dice.RollDie());

        /// <summary>Applies a known dice value (from the match's die, a replay or, later, a server).</summary>
        public static RollOutcome ApplyRoll(MatchState s, int value)
        {
            if (s.Phase != Phase.AwaitRoll) throw new InvalidOperationException("Not waiting for a roll.");
            if (value < 1 || value > 6) throw new ArgumentOutOfRangeException(nameof(value));
            var player = s.CurrentPlayer;
            var o = new RollOutcome { Player = s.Current, Value = value };
            s.Roll = value;
            s.RollHistory.Add(value);
            player.Rolls++;
            if (value == 6) { player.Sixes++; s.SixesInRow++; } else s.SixesInRow = 0;

            if (value == 6 && s.SixesInRow >= 3 && s.Rules.BonusOnSix && s.Rules.ThreeSixesEndTurn)
            {
                o.ThreeSixes = true;
                o.NextPlayer = EndTurn(s);
                return o;
            }

            o.Legal = LegalPieces(s, s.Current, value);
            if (o.Legal.Count == 0)
            {
                o.NoMove = true;
                if (value == 6 && s.Rules.BonusOnSix)
                {
                    o.RollAgain = true;
                    o.NextPlayer = s.Current;
                    s.Phase = Phase.AwaitRoll;
                }
                else o.NextPlayer = EndTurn(s);
                return o;
            }
            s.Phase = Phase.AwaitMove;
            return o;
        }

        public static MoveOutcome ApplyMove(MatchState s, int piece)
        {
            if (s.Phase != Phase.AwaitMove) throw new InvalidOperationException("Not waiting for a move.");
            int pl = s.Current;
            var player = s.Players[pl];
            var path = MovePath(s, pl, piece, s.Roll);
            if (path == null) throw new InvalidOperationException("That piece can't move " + s.Roll + ".");

            var o = new MoveOutcome { Player = pl, Piece = piece, From = player.Pieces[piece], Roll = s.Roll, Path = path };
            o.Entered = o.From == Board.Base;
            int to = path[path.Count - 1];
            o.To = to;
            bool laneWasOpen = s.LaneOpen(pl);
            player.Pieces[piece] = to;

            int cell = Board.AbsoluteCell(player.Color, to);
            if (cell >= 0)
            {
                if (Board.IsSafeCell(cell, s.Rules.StarsAreSafe)) o.LandedSafe = true;
                else
                {
                    foreach (var r in PiecesOnCell(s, cell))
                    {
                        if (r.Player == pl) continue;
                        var victim = s.Players[r.Player];
                        int from = victim.Pieces[r.Piece];
                        o.Captures.Add(new CaptureInfo { Player = r.Player, Piece = r.Piece, FromPos = from, Cell = cell, ReturnPath = Board.ReturnPath(from) });
                        victim.Pieces[r.Piece] = Board.Base;
                        victim.TimesCaptured++;
                        player.Captures++;
                    }
                }
                if (s.Rules.Blocks == BlockRule.Wall)
                {
                    int own = 0;
                    foreach (var r in PiecesOnCell(s, cell)) if (r.Player == pl) own++;
                    o.FormedWall = own >= 2;
                }
            }
            if (o.Captures.Count > 0) o.CaptureCell = cell;
            s.MoveCount++;
            o.Sequence = s.MoveCount;
            s.History.Add(new MoveRecord
            {
                Sequence = o.Sequence, Turn = s.TurnNumber, Player = pl, Piece = piece, Roll = s.Roll, From = o.From, To = to,
                Captures = new List<CaptureInfo>(o.Captures),
            });
            o.EnteredLane = Board.IsInLane(to) && !Board.IsInLane(o.From);
            o.LaneUnlocked = !laneWasOpen && s.LaneOpen(pl);
            o.ReachedHome = to >= Board.Home;

            if (o.ReachedHome && player.PiecesHome >= s.Rules.PiecesToFinish)
            {
                o.PlayerFinished = true;
                o.PlaceEarned = AssignPlace(s, pl);
                if (!s.Rules.PlayForPlaces || s.PlayingCount <= 1)
                {
                    FinishMatch(s);
                    o.GameOver = true;
                    o.NextPlayer = -1;
                    return o;
                }
            }

            bool extra = !o.PlayerFinished &&
                         ((s.Roll == 6 && s.Rules.BonusOnSix) ||
                          (o.Captures.Count > 0 && s.Rules.BonusOnCapture) ||
                          (o.ReachedHome && s.Rules.BonusOnHome));
            if (extra)
            {
                o.ExtraRoll = true;
                if (s.Roll != 6) s.SixesInRow = 0;
                s.Phase = Phase.AwaitRoll;
                o.NextPlayer = pl;
            }
            else o.NextPlayer = EndTurn(s);
            return o;
        }

        static int AssignPlace(MatchState s, int pl)
        {
            int place = 1;
            foreach (var p in s.Players) if (p.Finished) place++;
            s.Players[pl].Place = place;
            return place;
        }

        /// <summary>Ends the match: anyone still playing is ranked by how far their pieces have travelled.</summary>
        static void FinishMatch(MatchState s)
        {
            var rest = new List<int>();
            for (int i = 0; i < s.Players.Length; i++) if (!s.Players[i].Finished) rest.Add(i);
            rest.Sort((a, b) =>
            {
                int c = TotalDistance(s.Players[b]).CompareTo(TotalDistance(s.Players[a]));
                return c != 0 ? c : a.CompareTo(b);
            });
            foreach (int i in rest) AssignPlace(s, i);
            s.Phase = Phase.GameOver;
        }

        public static int TotalDistance(PlayerState p)
        {
            int d = 0;
            foreach (var pos in p.Pieces) d += Board.Distance(pos);
            return d;
        }

        /// <summary>Passes the turn to the next player still in the game. Returns that player's index.</summary>
        static int EndTurn(MatchState s)
        {
            s.SixesInRow = 0;
            s.TurnNumber++;
            int n = s.Players.Length;
            for (int i = 1; i <= n; i++)
            {
                int c = (s.Current + i) % n;
                if (!s.Players[c].Finished) { s.Current = c; break; }
            }
            s.Phase = Phase.AwaitRoll;
            return s.Current;
        }

        /// <summary>
        /// Used when a turn timer runs out: picks the move a careful player would make, or -1 if none is legal.
        /// </summary>
        public static int AutoMove(MatchState s) => s.Phase == Phase.AwaitMove ? LudoAi.ChoosePiece(s, AiLevel.Normal, null) : -1;
    }
}
