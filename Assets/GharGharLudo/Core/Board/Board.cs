using System;
using System.Collections.Generic;

namespace GharGharLudo.Core
{
    /// <summary>The four seats, clockwise from the top-left base.</summary>
    public enum PlayerColor { Red = 0, Green = 1, Yellow = 2, Blue = 3 }

    /// <summary>A point on the 15 x 15 board grid in cell units. Cell (c, r) has its centre at (c + 0.5, r + 0.5); y grows downwards.</summary>
    public struct GridPoint
    {
        public double X, Y;
        public GridPoint(double x, double y) { X = x; Y = y; }
        public override string ToString() => $"({X:0.##}, {Y:0.##})";
    }

    /// <summary>
    /// The canonical board. Rules work only with positions along each colour's route; the 2D and 3D views
    /// both turn those positions into board points through this one map, so the two modes always agree.
    ///
    /// A piece position is one number on its owner's route:
    ///   -1          in base
    ///   0 .. 50     on the shared track, counted from the owner's start square
    ///   51          the square just before the start square; only reached while the home lane is locked (Quick mode)
    ///   52 .. 56    the owner's coloured home lane
    ///   57          home (finished)
    /// </summary>
    public static class Board
    {
        public const int TrackLength = 52;
        public const int Base = -1;
        public const int LastTrackStep = 50;     // last shared square before turning into the home lane
        public const int LoopStep = 51;          // square before the start, used only when circling
        public const int LaneStart = 52;
        public const int LaneLength = 5;
        public const int Home = 57;
        public const int StarOffset = 8;         // star (safe) square 8 steps after each start square
        public const int PiecesPerPlayer = 4;
        public const int GridSize = 15;

        /// <summary>Steps from the start square to home along the normal route: 50 on the track, 5 in the lane, 1 into home.</summary>
        public const int RouteSteps = 56;

        public static int StartCell(PlayerColor c) => (int)c * 13;

        public static bool IsOnTrack(int pos) => pos >= 0 && pos <= LoopStep;
        public static bool IsInLane(int pos) => pos >= LaneStart && pos < Home;

        /// <summary>Shared-track cell index 0..51 for a track position, or -1 when the piece is not on the shared track.</summary>
        public static int AbsoluteCell(PlayerColor c, int pos) => IsOnTrack(pos) ? (StartCell(c) + pos) % TrackLength : -1;

        public static bool IsStartCell(int cell) => cell >= 0 && cell % 13 == 0;
        public static bool IsStarCell(int cell) => cell >= 0 && cell % 13 == StarOffset;
        public static bool IsSafeCell(int cell, bool starsAreSafe) => IsStartCell(cell) || (starsAreSafe && IsStarCell(cell));

        /// <summary>One step forward along the owner's route. When the home lane is locked, the route circles the track instead of turning in.</summary>
        public static int Step(int pos, bool laneOpen)
        {
            if (pos < 0 || pos >= Home) return pos;
            if (pos < LastTrackStep) return pos + 1;
            if (pos == LastTrackStep) return laneOpen ? LaneStart : LoopStep;
            if (pos == LoopStep) return 0;
            return pos + 1;
        }

        /// <summary>
        /// The route positions a cut piece runs back over to its yard: every square behind <paramref name="pos"/> down
        /// to its own start square, then Base. A piece cut on its start square (only possible when start squares are not
        /// safe) goes straight to Base. Home-lane and home positions can't be cut, so they return just Base.
        /// </summary>
        public static List<int> ReturnPath(int pos)
        {
            var list = new List<int>();
            if (IsOnTrack(pos))
            {
                int p = pos == LoopStep ? LoopStep : pos;
                for (int q = p - 1; q >= 0; q--) list.Add(q);
            }
            list.Add(Base);
            return list;
        }

        /// <summary>How far along the route a position is, 0 (base) to 57 (home). Circling pieces count as near the end of the track.</summary>
        public static int Distance(int pos)
        {
            if (pos < 0) return 0;
            if (pos <= LastTrackStep) return pos + 1;
            if (pos == LoopStep) return LastTrackStep + 1;
            return pos;  // 52..57 already sit after 51
        }

        // ---------------- grid geometry ----------------

        static readonly (int x, int y)[] QuarterTrack =
        {
            (1, 6), (2, 6), (3, 6), (4, 6), (5, 6),
            (6, 5), (6, 4), (6, 3), (6, 2), (6, 1), (6, 0),
            (7, 0), (8, 0),
        };

        static GridPoint[] _track;

        static GridPoint RotateCw(GridPoint p, int quarterTurns)
        {
            for (int i = 0; i < quarterTurns; i++) p = new GridPoint(15.0 - p.Y, p.X);
            return p;
        }

        static GridPoint Cell(int x, int y) => new GridPoint(x + 0.5, y + 0.5);

        /// <summary>Centre of a shared-track cell, 0..51. Cell 0 is Red's start square; the route runs clockwise.</summary>
        public static GridPoint TrackPoint(int cell)
        {
            if (_track == null)
            {
                var t = new GridPoint[TrackLength];
                for (int q = 0; q < 4; q++)
                    for (int i = 0; i < 13; i++)
                        t[q * 13 + i] = RotateCw(Cell(QuarterTrack[i].x, QuarterTrack[i].y), q);
                _track = t;
            }
            return _track[((cell % TrackLength) + TrackLength) % TrackLength];
        }

        /// <summary>Centre of a home-lane cell, laneIndex 0..4 from the track inwards.</summary>
        public static GridPoint LanePoint(PlayerColor c, int laneIndex) => RotateCw(Cell(1 + laneIndex, 7), (int)c);

        /// <summary>Where finished pieces gather, inside the owner's triangle of the centre square.</summary>
        public static GridPoint HomePoint(PlayerColor c) => RotateCw(new GridPoint(6.85, 7.5), (int)c);

        /// <summary>Centre of the owner's 6 x 6 base corner.</summary>
        public static GridPoint BaseCentre(PlayerColor c) => RotateCw(new GridPoint(3.0, 3.0), (int)c);

        /// <summary>One of the four waiting spots inside the base.</summary>
        public static GridPoint BaseSlot(PlayerColor c, int slot)
        {
            double dx = (slot % 2 == 0) ? -1.0 : 1.0, dy = (slot < 2) ? -1.0 : 1.0;
            return RotateCw(new GridPoint(3.0 + dx, 3.0 + dy), (int)c);
        }

        /// <summary>Board point for any piece position. Base pieces use their own slot so they never overlap.</summary>
        public static GridPoint PiecePoint(PlayerColor c, int slot, int pos)
        {
            if (pos < 0) return BaseSlot(c, slot);
            if (pos >= Home) return HomePoint(c);
            if (IsInLane(pos)) return LanePoint(c, pos - LaneStart);
            return TrackPoint(AbsoluteCell(c, pos));
        }

        /// <summary>The 8 safe track cells (start squares, then star squares when stars are on).</summary>
        public static List<int> SafeCells(bool starsAreSafe)
        {
            var list = new List<int>();
            for (int i = 0; i < TrackLength; i++) if (IsSafeCell(i, starsAreSafe)) list.Add(i);
            return list;
        }

        public static string ColorName(PlayerColor c)
        {
            switch (c)
            {
                case PlayerColor.Red: return "Red";
                case PlayerColor.Green: return "Green";
                case PlayerColor.Yellow: return "Yellow";
                default: return "Blue";
            }
        }
    }
}
