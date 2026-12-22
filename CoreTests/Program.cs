using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GharGharLudo.Core;

namespace GharGharLudo.Tests
{
    static class Program
    {
        static int Main(string[] args)
        {
            var tests = new List<(string, Action)>
            {
                ("Board: 52 distinct track cells, each next to the one before", TrackShape),
                ("Board: start squares, lanes and homes sit where they should", BoardLandmarks),
                ("Board: every colour's route is 56 steps of distinct points ending at home", RoutesDistinct),
                ("Board: 8 safe squares (starts and stars)", SafeSquares),
                ("Rules: only a 6 brings a piece out; the turn passes otherwise", EntryNeedsSix),
                ("Rules: house rule lets a 1 bring a piece out", EntryOnOne),
                ("Rules: exact roll needed to reach home, extra roll for getting there", ExactFinish),
                ("Rules: capture sends the piece back to base and gives an extra roll", Capture),
                ("Rules: no capture on start or star squares", SafeNoCapture),
                ("Goti cut: the cut piece runs back square by square to its yard, and the cut is in the move history", CaptureReturnPath),
                ("Goti cut: the preview matches what the move cuts, over 300 played matches, never on a safe square", CapturePreview),
                ("Goti cut: a move can't be played twice, a cut piece can't be cut again, moves are numbered in order", CaptureNoDuplicates),
                ("Goti cut: the cutter rolls again and keeps the turn; with that bonus off the turn passes", CaptureTurnFlow),
                ("Goti cut: move history and cuts survive a save and resume", CaptureHistorySaved),
                ("Dice throw: every value ends flat on top and at rest, the same seed throws the same way", DiceThrowLands),
                ("Dice throw: the physical landing is fair and only relabelled, never steered", DiceThrowFair),
                ("Rules: a 6 with no move rolls again; three 6s end the turn", Sixes),
                ("Rules: bonus-roll switches turn off each bonus", BonusSwitches),
                ("Rules: walls block passing and landing; with walls off both pieces are captured", Walls),
                ("Rules: Quick mode circles until a capture opens the lane, first piece home wins", QuickMode),
                ("Rules: finished players are skipped and the rest play for places", Placements),
                ("Rules: seats for 2, 3 and 4 players", Seats),
                ("Rules: illegal moves and out-of-turn calls are refused", IllegalCalls),
                ("Rules: rules card lists each house rule", RulesCard),
                ("Dice: fair over 120,000 rolls", DiceFair),
                ("Save: a resumed match plays on exactly like the original", SaveResume),
                ("Save: rule switches survive a save", RulesRoundTrip),
                ("Replay: the same seed plays the same match", Determinism),
                ("Reactions: the captured Little One says uh-oh first; Short keeps one moment; Off keeps none", ReactionsCapture),
                ("Reactions: rolls react only on Full; every character has a kind line for every moment", ReactionsLines),
                ("AI: takes a capture when one is there", AiCaptures),
                ("AI: moves a threatened piece to safety", AiEscapes),
                ("AI: 600 full matches finish cleanly across modes and player counts", FullMatches),
                ("AI: Normal and Hard beat Easy; Hard beats Normal", AiStrength),
                ("Places: the 9 place files load in order; Haveli Garden and Home Table are free and built", PlacesCatalog),
                ("Places: wins open places in order at 3, 7, 12, 18, 25 and 35, and nothing locks again", PlacesUnlockByWins),
                ("Places: a results screen shown twice counts the win once; only a person's win counts", PlacesWinCounting),
                ("Places: Diwali Rooftop opens for everyone at Diwali, and a win there keeps it", PlacesFestival),
                ("Places: progress survives a save; old 3D theme picks carry over; a broken save starts fresh", PlacesSaves),
                ("Haveli Garden: the baked scene reads back whole, within the phone budget, every square where the game puts pieces", HaveliScene),
                ("Monsoon Village: the baked scene reads back whole, within the phone budget, every square where the game puts pieces", MonsoonScene),
                ("Monsoon Village: its place file names a baked scene, rain kept off the board, and opens at 3 wins", MonsoonPlaceFile),
                ("Music: the home and 2D loops exist, and every place's sound and music lines name files in the project", MusicFiles),
            };
            if (args.Length > 0) tests = tests.Where(t => t.Item1.Contains(args[0])).ToList();
            return Runner.Run(tests);
        }

        // ---------------- helpers ----------------

        static PlayerSetup[] Humans(int n)
        {
            var list = new PlayerSetup[n];
            for (int i = 0; i < n; i++) list[i] = new PlayerSetup { Name = "P" + (i + 1) };
            return list;
        }

        static MatchState New(int players = 4, RuleConfig rules = null, ulong seed = 7)
        {
            rules = rules ?? RuleConfig.Classic(players);
            rules.PlayerCount = players;
            return LudoRules.NewMatch(rules, Humans(players), seed);
        }

        static void Set(MatchState s, int player, params int[] pos)
        {
            for (int k = 0; k < 4; k++) s.Players[player].Pieces[k] = k < pos.Length ? pos[k] : Board.Base;
        }

        /// <summary>Track position for <paramref name="player"/> that lands on the same cell as <paramref name="other"/>'s position.</summary>
        static int SameCell(MatchState s, int player, int other, int otherPos)
        {
            int cell = Board.AbsoluteCell(s.Players[other].Color, otherPos);
            return ((cell - Board.StartCell(s.Players[player].Color)) % 52 + 52) % 52;
        }

        static double Dist(GridPoint a, GridPoint b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        // ---------------- board ----------------

        static void TrackShape()
        {
            var seen = new HashSet<(double, double)>();
            for (int i = 0; i < 52; i++)
            {
                var p = Board.TrackPoint(i);
                Assert.True(seen.Add((p.X, p.Y)), "cell " + i + " repeats " + p);
                Assert.True(p.X > 0 && p.X < 15 && p.Y > 0 && p.Y < 15, "cell " + i + " off the board");
                // In the 3x3 centre no track cell may sit.
                Assert.True(!(p.X > 6 && p.X < 9 && p.Y > 6 && p.Y < 9), "cell " + i + " inside the centre");
                double d = Dist(p, Board.TrackPoint(i + 1));
                Assert.True(d > 0.99 && d < 1.42, $"cells {i} and {i + 1} are {d:0.00} apart");
            }
        }

        static void BoardLandmarks()
        {
            Assert.Equal(Board.TrackPoint(Board.StartCell(PlayerColor.Red)).ToString(), new GridPoint(1.5, 6.5).ToString(), "Red start");
            Assert.Equal(Board.TrackPoint(Board.StartCell(PlayerColor.Green)).ToString(), new GridPoint(8.5, 1.5).ToString(), "Green start");
            Assert.Equal(Board.TrackPoint(Board.StartCell(PlayerColor.Yellow)).ToString(), new GridPoint(13.5, 8.5).ToString(), "Yellow start");
            Assert.Equal(Board.TrackPoint(Board.StartCell(PlayerColor.Blue)).ToString(), new GridPoint(6.5, 13.5).ToString(), "Blue start");
            for (int c = 0; c < 4; c++)
            {
                var col = (PlayerColor)c;
                var last = Board.PiecePoint(col, 0, Board.LastTrackStep);
                var lane0 = Board.LanePoint(col, 0);
                Assert.Near(Dist(last, lane0), 1.0, 1e-9, Board.ColorName(col) + " lane starts next to its last track square");
                var lane4 = Board.LanePoint(col, 4);
                var home = Board.HomePoint(col);
                Assert.True(home.X > 6 && home.X < 9 && home.Y > 6 && home.Y < 9, "home inside the centre");
                Assert.True(Dist(lane4, home) < 1.5, "home next to the lane end");
                var bc = Board.BaseCentre(col);
                for (int k = 0; k < 4; k++) Assert.True(Dist(Board.BaseSlot(col, k), bc) < 1.5, "base slot inside base");
                // The start square sits next to the owner's base.
                Assert.True(Dist(Board.TrackPoint(Board.StartCell(col)), bc) < 4.0, "start square next to base");
            }
        }

        static void RoutesDistinct()
        {
            for (int c = 0; c < 4; c++)
            {
                var col = (PlayerColor)c;
                var pts = new HashSet<string>();
                int pos = 0, steps = 0;
                pts.Add(Board.PiecePoint(col, 0, pos).ToString());
                while (pos < Board.Home)
                {
                    pos = Board.Step(pos, true);
                    steps++;
                    Assert.True(pts.Add(Board.PiecePoint(col, 0, pos).ToString()), "route repeats a point at step " + steps);
                    Assert.True(steps < 100, "route never ends");
                }
                Assert.Equal(steps, 56, Board.ColorName(col) + " route length from the start square (50 track + 5 lane + home)");
            }
        }

        static void SafeSquares()
        {
            var safe = Board.SafeCells(true);
            Assert.Equal(string.Join(",", safe), "0,8,13,21,26,34,39,47", "safe cells");
            Assert.Equal(Board.SafeCells(false).Count, 4, "only starts when stars are off");
        }

        // ---------------- rules ----------------

        static void EntryNeedsSix()
        {
            var s = New(4);
            for (int v = 1; v <= 5; v++)
            {
                int who = s.Current;
                var r = LudoRules.ApplyRoll(s, v);
                Assert.True(r.NoMove && !r.RollAgain, "roll " + v + " can't bring a piece out");
                Assert.Equal(s.Current, (who + 1) % 4, "turn passes after " + v);
            }
            int me = s.Current;
            var six = LudoRules.ApplyRoll(s, 6);
            Assert.Equal(six.Legal.Count, 4, "all four pieces can come out on a 6");
            var m = LudoRules.ApplyMove(s, 2);
            Assert.True(m.Entered && m.To == 0 && m.LandedSafe, "piece enters on its start square");
            Assert.True(m.ExtraRoll && s.Current == me && s.Phase == Phase.AwaitRoll, "6 gives another roll");
            var r2 = LudoRules.ApplyRoll(s, 4);
            Assert.Equal(string.Join(",", r2.Legal), "2", "only the piece out can move a 4");
            var m2 = LudoRules.ApplyMove(s, 2);
            Assert.Equal(m2.To, 4, "moves 4");
            Assert.Equal(string.Join(",", m2.Path), "1,2,3,4", "path passes every square");
            Assert.True(!m2.ExtraRoll && s.Current != me, "turn passes after a 4");
        }

        static void EntryOnOne()
        {
            var rules = RuleConfig.Classic(2);
            rules.Entry = EntryRule.OneOrSix;
            var s = New(2, rules);
            var r = LudoRules.ApplyRoll(s, 1);
            Assert.Equal(r.Legal.Count, 4, "a 1 brings a piece out with the house rule");
            var m = LudoRules.ApplyMove(s, 0);
            Assert.True(m.To == 0 && !m.ExtraRoll, "enters, no extra roll for a 1");
        }

        static void ExactFinish()
        {
            var s = New(2);
            Set(s, 0, 55, Board.Home, Board.Home, Board.Base);
            var r = LudoRules.ApplyRoll(s, 3);
            Assert.True(r.NoMove, "55 + 3 overshoots home");
            s.Current = 0; s.Phase = Phase.AwaitRoll;
            r = LudoRules.ApplyRoll(s, 2);
            Assert.Equal(string.Join(",", r.Legal), "0", "55 + 2 reaches home");
            var m = LudoRules.ApplyMove(s, 0);
            Assert.True(m.ReachedHome && m.ExtraRoll && s.Current == 0, "extra roll for reaching home");
            Assert.Equal(string.Join(",", m.Path), "56,57", "path into home");
            // Turning into the lane from the last track square.
            Set(s, 0, 49, Board.Home, Board.Home, Board.Base);
            s.Phase = Phase.AwaitRoll;
            LudoRules.ApplyRoll(s, 4);
            m = LudoRules.ApplyMove(s, 0);
            Assert.Equal(string.Join(",", m.Path), "50,52,53,54", "turns into the home lane after square 50");
            Assert.True(m.EnteredLane, "entered lane flagged");
        }

        static void Capture()
        {
            var s = New(2);
            Set(s, 1, 20);  // Yellow piece
            int target = SameCell(s, 0, 1, 20);
            Set(s, 0, target - 3);
            LudoRules.ApplyRoll(s, 3);
            var m = LudoRules.ApplyMove(s, 0);
            Assert.Equal(m.Captures.Count, 1, "one capture");
            Assert.Equal(s.Players[1].Pieces[0], Board.Base, "captured piece back in base");
            Assert.True(m.ExtraRoll && s.Current == 0, "capture gives another roll");
            Assert.Equal(s.Players[0].Captures, 1, "capture counted");
            Assert.Equal(s.Players[1].TimesCaptured, 1, "being captured counted");
            Assert.Equal(m.Captures[0].FromPos, 20, "capture remembers where the piece was");
        }

        static void CaptureReturnPath()
        {
            var s = New(2);
            Set(s, 1, 20);
            Set(s, 0, SameCell(s, 0, 1, 20) - 4);
            LudoRules.ApplyRoll(s, 4);
            var m = LudoRules.ApplyMove(s, 0);
            Assert.Equal(m.Captures.Count, 1, "one cut");
            var c = m.Captures[0];
            Assert.Equal(c.Cell, Board.AbsoluteCell(s.Players[0].Color, m.To), "the cut happens on the attacker's square");
            Assert.Equal(m.CaptureCell, c.Cell, "move knows the cut square");
            Assert.Equal(c.ReturnPath.Count, 21, "19 squares back to the start square, the start square, then the yard");
            for (int i = 0; i < c.ReturnPath.Count - 1; i++) Assert.Equal(c.ReturnPath[i], 19 - i, "runs back one square at a time");
            Assert.Equal(c.ReturnPath[c.ReturnPath.Count - 1], Board.Base, "ends in the yard");
            Assert.Equal(Board.ReturnPath(0).Count, 1, "cut on its start square goes straight to the yard");
            Assert.Equal(Board.ReturnPath(Board.LoopStep)[0], 50, "a circling piece runs back from the square before its start");
            Assert.Equal(s.History.Count, 1, "one move in the history");
            var h = s.History[0];
            Assert.True(h.Player == 0 && h.Piece == 0 && h.Roll == 4 && h.To == m.To && h.Captures.Count == 1 && h.Captures[0].Player == 1, "history has the move and the cut");
        }

        static void CapturePreview()
        {
            int cuts = 0;
            for (int game = 0; game < 300; game++)
            {
                var rules = RuleConfig.Classic(2 + game % 3);
                if (game % 4 == 1) rules.StarsAreSafe = false;
                if (game % 5 == 2) rules.Blocks = BlockRule.Wall;
                var s = LudoRules.NewMatch(rules, Humans(rules.PlayerCount), (ulong)(1000 + game));
                var rng = new DeterministicRandom((ulong)(77 + game));
                for (int turn = 0; turn < 600 && s.Phase != Phase.GameOver; turn++)
                {
                    var r = LudoRules.Roll(s);
                    if (s.Phase != Phase.AwaitMove) continue;
                    var legal = LudoRules.LegalPieces(s);
                    int piece = legal[rng.Next(legal.Count)];
                    var predicted = LudoRules.WouldCapture(s, s.Current, piece, s.Roll);
                    var before = s.Clone();
                    var m = LudoRules.ApplyMove(s, piece);
                    Assert.Equal(predicted.Count, m.Captures.Count, "preview count");
                    for (int i = 0; i < predicted.Count; i++)
                        Assert.True(predicted[i].Player == m.Captures[i].Player && predicted[i].Piece == m.Captures[i].Piece, "preview pieces");
                    foreach (var c in m.Captures)
                    {
                        cuts++;
                        Assert.True(!Board.IsSafeCell(c.Cell, rules.StarsAreSafe), "never cut on a safe square");
                        Assert.Equal(c.FromPos, before.Players[c.Player].Pieces[c.Piece], "cut piece was where the history says");
                        Assert.Equal(s.Players[c.Player].Pieces[c.Piece], Board.Base, "cut piece is in its yard");
                        Assert.True(c.Player != m.Player, "never cuts your own piece");
                    }
                }
            }
            Assert.True(cuts > 1000, "plenty of cuts were checked (" + cuts + ")");
        }

        static void CaptureNoDuplicates()
        {
            var s = New(2);
            Set(s, 1, 20);
            Set(s, 0, SameCell(s, 0, 1, 20) - 3, SameCell(s, 0, 1, 20) - 2);
            LudoRules.ApplyRoll(s, 3);
            var m = LudoRules.ApplyMove(s, 0);
            Assert.Equal(m.Sequence, 1, "first move is number 1");
            Assert.Throws(() => LudoRules.ApplyMove(s, 0), "the same move can't be played again before a new roll");
            Assert.Equal(s.Players[0].Captures, 1, "cut counted once");
            // Roll a 2 with the second piece onto the same square: the cut piece is in its yard, so nothing is cut twice.
            LudoRules.ApplyRoll(s, 2);
            var m2 = LudoRules.ApplyMove(s, 1);
            Assert.Equal(m2.Captures.Count, 0, "no second cut on the same square");
            Assert.Equal(m2.Sequence, 2, "second move is number 2");
            Assert.Equal(s.Players[1].TimesCaptured, 1, "victim counted once");
            Assert.Equal(s.History.Count, 2, "two moves in the history");
        }

        static void CaptureTurnFlow()
        {
            var s = New(4);
            Set(s, 2, 10);
            Set(s, 0, SameCell(s, 0, 2, 10) - 5);
            LudoRules.ApplyRoll(s, 5);
            var m = LudoRules.ApplyMove(s, 0);
            Assert.True(m.ExtraRoll && m.NextPlayer == 0 && s.Current == 0 && s.Phase == Phase.AwaitRoll, "cutter rolls again");
            Assert.Equal(s.SixesInRow, 0, "a bonus roll after a cut doesn't count as a six");
            var r = LudoRules.ApplyRoll(s, 2);
            Assert.Equal(r.Player, 0, "the next roll is the cutter's");

            var rules = RuleConfig.Classic(4); rules.BonusOnCapture = false;
            var s2 = New(4, rules);
            Set(s2, 2, 10);
            Set(s2, 0, SameCell(s2, 0, 2, 10) - 5);
            LudoRules.ApplyRoll(s2, 5);
            var m2 = LudoRules.ApplyMove(s2, 0);
            Assert.True(m2.Captures.Count == 1 && !m2.ExtraRoll && s2.Current == 1, "with the cut bonus off the turn passes");
        }

        static void CaptureHistorySaved()
        {
            var s = New(2);
            Set(s, 1, 20);
            Set(s, 0, SameCell(s, 0, 1, 20) - 3);
            LudoRules.ApplyRoll(s, 3);
            LudoRules.ApplyMove(s, 0);
            var back = MatchState.Parse(s.Serialize());
            Assert.True(back != null, "parses");
            Assert.Equal(back.MoveCount, 1, "move count");
            Assert.Equal(back.History.Count, 1, "history length");
            var c = back.History[0].Captures[0];
            Assert.True(c.Player == 1 && c.Piece == 0 && c.FromPos == 20 && c.ReturnPath.Count == 21, "cut restored with its way home");
            Assert.Equal(back.Serialize(), s.Serialize(), "saves the same text again");
            // An old save without move history still loads.
            var old = string.Join("\n", s.Serialize().Split('\n').Where(l => !l.StartsWith("moves=")));
            Assert.True(MatchState.Parse(old) != null, "older saves still load");
        }

        static void DiceThrowLands()
        {
            for (int v = 1; v <= 6; v++)
                for (ulong seed = 1; seed <= 40; seed++)
                {
                    var t = DiceTumble.Throw(v, seed * 7919UL);
                    var q = t.Rotations[t.FrameCount - 1];
                    Assert.Equal(DiceTumble.TopFace(q), v, "value on top");
                    Assert.True(q.Rotate(DiceTumble.FaceNormal(v)).Y > 0.9999, "lies flat");
                    var p = t.Positions[t.FrameCount - 1];
                    Assert.True(Math.Abs(p.X) < 1e-9 && Math.Abs(p.Z) < 1e-9 && Math.Abs(p.Y - 0.5) < 1e-9, "rests at the target");
                    Assert.True(t.Duration > 0.4 && t.Duration < 3.4, "a throw takes under four tenths of a second to three seconds, took " + t.Duration);
                    Assert.True(t.HitTimes.Count >= 1, "hits the table");
                    for (int i = 0; i < t.FrameCount; i++)
                    {
                        // No corner ever sinks noticeably into the table.
                        var pi = t.Positions[i]; var qi = t.Rotations[i];
                        for (int c = 0; c < 8; c++)
                        {
                            var corner = qi.Rotate(new Vec3((c & 1) == 0 ? -0.5 : 0.5, (c & 2) == 0 ? -0.5 : 0.5, (c & 4) == 0 ? -0.5 : 0.5));
                            Assert.True(pi.Y + corner.Y > -0.08, "corner below the table at frame " + i);
                        }
                    }
                    var again = DiceTumble.Throw(v, seed * 7919UL);
                    Assert.Equal(again.FrameCount, t.FrameCount, "same seed, same length");
                    Assert.True(Math.Abs(again.Positions[t.FrameCount / 2].X - t.Positions[t.FrameCount / 2].X) < 1e-12, "same seed, same path");
                }
            var s = New(2);
            ulong a = DiceTumble.SeedFor(s);
            LudoRules.Roll(s);
            Assert.True(DiceTumble.SeedFor(s) != a, "each roll gets its own throw");
        }

        static void DiceThrowFair()
        {
            var counts = new int[7];
            int n = 1200;
            double travel = 0;
            for (int i = 0; i < n; i++)
            {
                var t = DiceTumble.Throw(1 + i % 6, (ulong)(i * 2654435761L + 17));
                counts[t.PhysicalTop]++;
                travel = Math.Max(travel, t.Travel);
                Assert.Equal(DiceTumble.TopFace(t.Rotations[t.FrameCount - 1]), 1 + i % 6, "rules' value on top");
            }
            for (int v = 1; v <= 6; v++) Assert.True(counts[v] > n / 6 * 0.6 && counts[v] < n / 6 * 1.4, $"face {v} lands up physically {counts[v]} of {n}");
            Assert.True(travel < 6.5, "no throw wanders off the tray, furthest " + travel.ToString("0.0"));
            for (int a = 1; a <= 6; a++)
                for (int b = 1; b <= 6; b++)
                {
                    var r = DiceTumble.Relabel(a, b);
                    var moved = r.Rotate(DiceTumble.FaceNormal(a));
                    var want = DiceTumble.FaceNormal(b);
                    Assert.True(Vec3.Dot(moved, want) > 0.9999, $"relabel {a} to {b}");
                    // A cube symmetry: every axis lands on an axis.
                    foreach (var ax in new[] { new Vec3(1, 0, 0), new Vec3(0, 1, 0), new Vec3(0, 0, 1) })
                    {
                        var m = r.Rotate(ax);
                        Assert.True(Math.Abs(Math.Abs(m.X) + Math.Abs(m.Y) + Math.Abs(m.Z) - 1) < 1e-9, "relabel keeps the cube's shape");
                    }
                }
        }

        static void SafeNoCapture()
        {
            var s = New(2);
            // Yellow sits on Red's star square (Red step 8) and on Red's start square.
            int star = SameCell(s, 1, 0, 8);
            Set(s, 1, star, SameCell(s, 1, 0, 0));
            Set(s, 0, 5, Board.Base);
            LudoRules.ApplyRoll(s, 3);
            var m = LudoRules.ApplyMove(s, 0);
            Assert.True(m.Captures.Count == 0 && m.LandedSafe, "no capture on a star");
            Assert.Equal(s.Players[1].Pieces[0], star, "yellow stays");
            s.Current = 0; s.Phase = Phase.AwaitRoll;
            LudoRules.ApplyRoll(s, 6);
            m = LudoRules.ApplyMove(s, 1);
            Assert.True(m.Entered && m.Captures.Count == 0, "no capture on the start square");
            Assert.Equal(LudoRules.PiecesOnCell(s, 0).Count, 2, "both pieces share the start square");
            // With stars off, the star is an ordinary square.
            var rules = RuleConfig.Classic(2); rules.StarsAreSafe = false;
            var s2 = New(2, rules);
            Set(s2, 1, SameCell(s2, 1, 0, 8));
            Set(s2, 0, 5);
            LudoRules.ApplyRoll(s2, 3);
            Assert.Equal(LudoRules.ApplyMove(s2, 0).Captures.Count, 1, "star capture when stars are off");
        }

        static void Sixes()
        {
            var s = New(2);
            Set(s, 0, Board.Home, Board.Home, Board.Home, 54);
            var r = LudoRules.ApplyRoll(s, 6);
            Assert.True(r.NoMove && r.RollAgain && s.Current == 0, "a 6 with no move still rolls again");

            s = New(2);
            Set(s, 0, 10);
            LudoRules.ApplyRoll(s, 6); LudoRules.ApplyMove(s, 0);
            LudoRules.ApplyRoll(s, 6); LudoRules.ApplyMove(s, 0);
            Assert.Equal(s.Players[0].Pieces[0], 22, "first two 6s are played");
            r = LudoRules.ApplyRoll(s, 6);
            Assert.True(r.ThreeSixes && s.Current == 1, "third 6 ends the turn");
            Assert.Equal(s.Players[0].Pieces[0], 22, "earlier moves stand");
            // A capture bonus after a non-6 resets the count.
            s = New(2);
            Set(s, 0, 10);
            LudoRules.ApplyRoll(s, 6); LudoRules.ApplyMove(s, 0);
            Assert.Equal(s.SixesInRow, 1, "one six counted");
            Set(s, 1, SameCell(s, 1, 0, 19));
            LudoRules.ApplyRoll(s, 3); var m = LudoRules.ApplyMove(s, 0);
            Assert.True(m.ExtraRoll && s.SixesInRow == 0, "capture bonus after a 3 resets the six count");
        }

        static void BonusSwitches()
        {
            var rules = RuleConfig.Classic(2);
            rules.BonusOnSix = false; rules.BonusOnCapture = false; rules.BonusOnHome = false;
            var s = New(2, rules);
            Set(s, 0, 10, 55);
            LudoRules.ApplyRoll(s, 6); var m = LudoRules.ApplyMove(s, 0);
            Assert.True(!m.ExtraRoll && s.Current == 1, "no bonus for a 6");
            s.Current = 0; s.Phase = Phase.AwaitRoll;
            LudoRules.ApplyRoll(s, 2); m = LudoRules.ApplyMove(s, 1);
            Assert.True(m.ReachedHome && !m.ExtraRoll, "no bonus for home");
            s.Current = 0; s.Phase = Phase.AwaitRoll;
            Set(s, 1, SameCell(s, 1, 0, 19));
            LudoRules.ApplyRoll(s, 3); m = LudoRules.ApplyMove(s, 0);
            Assert.True(m.Captures.Count == 1 && !m.ExtraRoll, "no bonus for a capture");
        }

        static void Walls()
        {
            var rules = RuleConfig.Classic(2); rules.Blocks = BlockRule.Wall;
            var s = New(2, rules);
            int wall = SameCell(s, 1, 0, 15);
            Set(s, 1, wall, wall);
            Set(s, 0, 12);
            var r = LudoRules.ApplyRoll(s, 5);
            Assert.True(r.NoMove, "can't pass a wall");
            s.Current = 0; s.Phase = Phase.AwaitRoll;
            r = LudoRules.ApplyRoll(s, 3);
            Assert.True(r.NoMove, "can't land on a wall");
            s.Current = 0; s.Phase = Phase.AwaitRoll;
            r = LudoRules.ApplyRoll(s, 2);
            Assert.Equal(r.Legal.Count, 1, "can move up to the wall");
            // Own pieces pass their own wall.
            s = New(2, rules);
            Set(s, 0, 15, 15, 12);
            r = LudoRules.ApplyRoll(s, 5);
            Assert.True(r.Legal.Contains(2), "own wall doesn't block");
            var m = LudoRules.ApplyMove(s, 0);
            // Forming a wall is reported.
            s = New(2, rules);
            Set(s, 0, 15, 12);
            LudoRules.ApplyRoll(s, 3);
            m = LudoRules.ApplyMove(s, 1);
            Assert.True(m.FormedWall, "wall formed");

            // Walls off: pass freely, landing captures both.
            var s2 = New(2);
            Set(s2, 1, SameCell(s2, 1, 0, 15), SameCell(s2, 1, 0, 15));
            Set(s2, 0, 12);
            r = LudoRules.ApplyRoll(s2, 5);
            Assert.Equal(r.Legal.Count, 1, "passes the pair");
            s2.Phase = Phase.AwaitRoll; s2.RollHistory.Clear();
            r = LudoRules.ApplyRoll(s2, 3);
            m = LudoRules.ApplyMove(s2, 0);
            Assert.Equal(m.Captures.Count, 2, "both captured");
        }

        static void QuickMode()
        {
            var s = New(2, RuleConfig.Quick(2));
            Assert.Equal(s.Players[0].Pieces[0], 0, "first piece starts out");
            Assert.Equal(s.Players[0].Pieces[1], 0, "second piece starts out");
            Assert.Equal(s.Players[0].Pieces[2], Board.Base, "others in base");
            Set(s, 0, 48, 0);
            LudoRules.ApplyRoll(s, 5);
            var m = LudoRules.ApplyMove(s, 0);
            Assert.Equal(string.Join(",", m.Path), "49,50,51,0,1", "lane locked: circles past the start");
            Assert.True(!m.EnteredLane, "not in lane");
            // Capture opens the lane.
            s = New(2, RuleConfig.Quick(2));
            Set(s, 0, 46, 0);
            Set(s, 1, SameCell(s, 1, 0, 48), Board.Base);
            LudoRules.ApplyRoll(s, 2);
            m = LudoRules.ApplyMove(s, 0);
            Assert.True(m.LaneUnlocked && m.Captures.Count == 1, "capture unlocks the lane");
            LudoRules.ApplyRoll(s, 3);
            m = LudoRules.ApplyMove(s, 0);
            Assert.Equal(string.Join(",", m.Path), "49,50,52", "now turns into the lane");
            // First piece home wins.
            s.Players[0].Pieces[0] = 55; s.Phase = Phase.AwaitRoll; s.Current = 0;
            LudoRules.ApplyRoll(s, 2);
            m = LudoRules.ApplyMove(s, 0);
            Assert.True(m.ReachedHome && m.PlayerFinished && m.GameOver, "first piece home ends the match");
            Assert.Equal(s.Winner, 0, "winner");
            Assert.Equal(s.Players[1].Place, 2, "other player second");
            Assert.Equal(s.Phase, Phase.GameOver, "game over");
        }

        static void Placements()
        {
            var s = New(3);
            Set(s, 0, Board.Home, Board.Home, Board.Home, 55);
            Set(s, 1, 5, 6);
            Set(s, 2, 30);
            LudoRules.ApplyRoll(s, 2);
            var m = LudoRules.ApplyMove(s, 3);
            Assert.True(m.PlayerFinished && m.PlaceEarned == 1 && !m.GameOver, "first place, game goes on");
            Assert.True(!m.ExtraRoll, "no extra roll once finished");
            Assert.Equal(s.Current, 1, "next player");
            // Player 2 rolls a 1 with no legal move, so the turn skips the finished Red seat.
            Set(s, 2, Board.Base);
            LudoRules.ApplyRoll(s, 1); LudoRules.ApplyMove(s, 0);
            Assert.Equal(s.Current, 2, "to player 3");
            var r = LudoRules.ApplyRoll(s, 2);
            Assert.True(r.NoMove && s.Current == 1, "finished player skipped");
            Set(s, 1, Board.Home, Board.Home, Board.Home, 56);
            LudoRules.ApplyRoll(s, 1);
            m = LudoRules.ApplyMove(s, 3);
            Assert.True(m.PlaceEarned == 2 && m.GameOver, "second place ends a 3-player match");
            Assert.Equal(string.Join(",", s.Standings()), "0,1,2", "standings");
        }

        static void Seats()
        {
            Assert.Equal(string.Join(",", RuleConfig.SeatColors(2)), "Red,Yellow", "2 players sit opposite");
            Assert.Equal(string.Join(",", RuleConfig.SeatColors(3)), "Red,Green,Yellow", "3 players");
            Assert.Equal(RuleConfig.SeatColors(4).Length, 4, "4 players");
            Assert.True(RuleConfig.Classic(5).Validate() != null, "5 players refused");
        }

        static void IllegalCalls()
        {
            var s = New(2);
            bool threw = false;
            try { LudoRules.ApplyMove(s, 0); } catch (InvalidOperationException) { threw = true; }
            Assert.True(threw, "move before roll refused");
            LudoRules.ApplyRoll(s, 6);
            threw = false;
            try { LudoRules.ApplyRoll(s, 3); } catch (InvalidOperationException) { threw = true; }
            Assert.True(threw, "second roll before moving refused");
            Set(s, 0, Board.Home, Board.Base);
            threw = false;
            try { LudoRules.ApplyMove(s, 0); } catch (InvalidOperationException) { threw = true; }
            Assert.True(threw, "moving a finished piece refused");
        }

        static void RulesCard()
        {
            var lines = RuleConfig.Classic(4).Describe();
            Assert.True(lines.Any(l => l.Contains("Roll a 6")), "entry line");
            Assert.True(lines.Any(l => l.Contains("Three 6s")), "three sixes line");
            Assert.True(lines.Any(l => l.Contains("a 6, a capture or bringing a piece home")), "bonus line: " + string.Join(" | ", lines));
            var q = RuleConfig.Quick(2).Describe();
            Assert.True(q.Any(l => l.Contains("First piece home wins")), "quick win line");
            Assert.True(q.Any(l => l.Contains("Capture once")), "quick unlock line");
        }

        static void DiceFair()
        {
            var rng = new DeterministicRandom(12345);
            var counts = new int[7];
            const int n = 120000;
            for (int i = 0; i < n; i++) counts[rng.RollDie()]++;
            for (int f = 1; f <= 6; f++) Assert.Near(counts[f] / (double)n, 1 / 6.0, 0.006, "face " + f);
            Assert.Equal(counts[0], 0, "no zeros");
        }

        // ---------------- save / replay ----------------

        static void PlaySome(MatchState s, int moves, DeterministicRandom ai)
        {
            for (int i = 0; i < moves && s.Phase != Phase.GameOver; i++)
            {
                if (s.Phase == Phase.AwaitRoll) LudoRules.Roll(s);
                if (s.Phase == Phase.AwaitMove) LudoRules.ApplyMove(s, LudoAi.ChoosePiece(s, AiLevel.Normal, ai));
            }
        }

        static void SaveResume()
        {
            var s = New(4, RuleConfig.Classic(4), 99);
            s.Players[2].Name = "Dadi, the; champ=1";
            s.Players[1].Characters = new[] { "dadaji", "papa", "mummy", "little-one" };
            PlaySome(s, 60, new DeterministicRandom(5));
            var copy = MatchState.Parse(s.Serialize());
            Assert.True(copy != null, "parses");
            Assert.Equal(copy.Serialize(), s.Serialize(), "same text after a round trip");
            Assert.Equal(copy.Players[2].Name, "Dadi, the; champ=1", "names with separators survive");
            Assert.Equal(copy.Players[1].Characters[3], "little-one", "characters survive");
            PlaySome(s, 400, new DeterministicRandom(6));
            PlaySome(copy, 400, new DeterministicRandom(6));
            Assert.Equal(copy.Serialize(), s.Serialize(), "resumed match continues identically");
            Assert.True(MatchState.Parse("garbage") == null, "damaged save refused");
            Assert.True(MatchState.Parse(s.Serialize().Replace(RuleConfig.Version, "old")) == null, "other version refused");
        }

        static void RulesRoundTrip()
        {
            var r = RuleConfig.Quick(3);
            r.Blocks = BlockRule.Wall; r.Entry = EntryRule.OneOrSix; r.StarsAreSafe = false; r.BonusOnCapture = false;
            var q = RuleConfig.Parse(r.Serialize());
            Assert.Equal(q.Serialize(), r.Serialize(), "rules round trip");
        }

        static string RunMatch(RuleConfig rules, ulong seed, AiLevel[] levels, ulong aiSeed, out MatchState final)
        {
            var setups = new PlayerSetup[rules.PlayerCount];
            for (int i = 0; i < setups.Length; i++) setups[i] = new PlayerSetup { Name = "C" + i, IsComputer = true, Level = levels[i % levels.Length] };
            var s = LudoRules.NewMatch(rules, setups, seed);
            var ai = new DeterministicRandom(aiSeed);
            int guard = 0;
            var log = new System.Text.StringBuilder();
            while (s.Phase != Phase.GameOver)
            {
                if (++guard > 20000) throw new TestFailure("match never ended");
                if (s.Phase == Phase.AwaitRoll)
                {
                    var r = LudoRules.Roll(s);
                    log.Append(r.Value);
                }
                if (s.Phase == Phase.AwaitMove)
                {
                    int k = LudoAi.ChoosePiece(s, s.CurrentPlayer.Level, ai);
                    var m = LudoRules.ApplyMove(s, k);
                    log.Append('m').Append(k);
                    CheckInvariants(s, m);
                }
            }
            final = s;
            return log.ToString();
        }

        static void CheckInvariants(MatchState s, MoveOutcome m)
        {
            // A non-safe track square never holds two colours.
            var owners = new Dictionary<int, int>();
            for (int pl = 0; pl < s.Players.Length; pl++)
            {
                var p = s.Players[pl];
                foreach (int pos in p.Pieces)
                {
                    Assert.True(pos >= Board.Base && pos <= Board.Home, "position in range");
                    int cell = Board.AbsoluteCell(p.Color, pos);
                    if (cell < 0 || Board.IsSafeCell(cell, s.Rules.StarsAreSafe)) continue;
                    if (owners.TryGetValue(cell, out int o)) Assert.True(o == pl, "two colours on cell " + cell);
                    else owners[cell] = pl;
                }
            }
            if (!s.LaneOpen(m.Player)) foreach (int pos in m.Path) Assert.True(!Board.IsInLane(pos), "entered a locked lane");
            Assert.True(m.Path.Count == (m.Entered ? 1 : m.Roll), "path length matches roll");
        }

        static void Determinism()
        {
            var levels = new[] { AiLevel.Hard, AiLevel.Easy, AiLevel.Normal };
            string a = RunMatch(RuleConfig.Classic(3), 42, levels, 9, out var fa);
            string b = RunMatch(RuleConfig.Classic(3), 42, levels, 9, out var fb);
            Assert.Equal(a, b, "same seed, same match");
            string c = RunMatch(RuleConfig.Classic(3), 43, levels, 9, out _);
            Assert.True(a != c, "different seed, different match");
        }

        // ---------------- reactions ----------------

        static void ReactionsCapture()
        {
            var s = New(2);
            s.Players[0].Characters = new[] { "dadaji", "papa", "mummy", "little-one" };
            s.Players[1].Characters = new[] { "little-one", "papa", "mummy", "dadaji" };
            Set(s, 1, SameCell(s, 1, 0, 24));
            Set(s, 0, 20);
            LudoRules.ApplyRoll(s, 4);
            var m = LudoRules.ApplyMove(s, 0);
            var full = ReactionPlanner.ForMove(s, m, ReactionLevel.Full);
            Assert.Equal(full.Count, 2, "captured and capturer");
            Assert.Equal(full[0].Type, ReactionType.Captured, "captured first");
            Assert.Equal(full[0].Character, "little-one", "the Little One was captured");
            Assert.Equal(full[0].Caption, "Uh-oh!", "cute uh-oh");
            Assert.Equal(full[1].Character, "dadaji", "Dadaji captured");
            Assert.Equal(full[1].Type, ReactionType.Capturer, "capturer");
            var shortList = ReactionPlanner.ForMove(s, m, ReactionLevel.Short);
            Assert.Equal(shortList.Count, 1, "Short keeps one");
            Assert.True(shortList[0].Seconds < full[0].Seconds, "Short is shorter");
            Assert.Equal(ReactionPlanner.ForMove(s, m, ReactionLevel.Off).Count, 0, "Off keeps none");
        }

        static void ReactionsLines()
        {
            var s = New(2);
            var six = LudoRules.ApplyRoll(s, 6);
            Assert.Equal(ReactionPlanner.ForRoll(s, six, ReactionLevel.Full).Count, 1, "a 6 gets a moment on Full");
            Assert.Equal(ReactionPlanner.ForRoll(s, six, ReactionLevel.Short).Count, 0, "not on Short");
            foreach (var ch in new[] { "dadaji", "papa", "mummy", "little-one" })
                foreach (ReactionType t in Enum.GetValues(typeof(ReactionType)))
                {
                    string line = ReactionPlanner.Caption(ch, t);
                    Assert.True(!string.IsNullOrEmpty(line), ch + " " + t + " has a line");
                    string low = line.ToLowerInvariant();
                    Assert.True(!low.Contains("cry") && !low.Contains("stupid") && !low.Contains("loser"), "kind line: " + line);
                }
        }

        // ---------------- AI ----------------

        static void AiCaptures()
        {
            foreach (var level in new[] { AiLevel.Normal, AiLevel.Hard })
            {
                var s = New(2);
                Set(s, 1, SameCell(s, 1, 0, 24));
                Set(s, 0, 20, 30, 40);
                LudoRules.ApplyRoll(s, 4);
                Assert.Equal(LudoAi.ChoosePiece(s, level, null), 0, level + " captures");
            }
        }

        static void AiEscapes()
        {
            foreach (var level in new[] { AiLevel.Normal, AiLevel.Hard })
            {
                var s = New(2);
                // Red piece 0 at step 30 has a Yellow piece 2 behind it; a 4 takes it to the star at 34? Stars are at 8 + 13k, so use 30 -> 34 (cell 34 is a star).
                Set(s, 0, 30, 5);
                Set(s, 1, SameCell(s, 1, 0, 28));
                LudoRules.ApplyRoll(s, 4);
                Assert.Equal(LudoAi.ChoosePiece(s, level, null), 0, level + " runs to the star");
            }
        }

        static void FullMatches()
        {
            int games = 0;
            var sw = Stopwatch.StartNew();
            var levels = new[] { AiLevel.Easy, AiLevel.Normal, AiLevel.Hard };
            for (int seed = 1; seed <= 600; seed++)
            {
                int players = 2 + seed % 3;
                RuleConfig rules;
                switch (seed % 4)
                {
                    case 0: rules = RuleConfig.Quick(players); break;
                    case 1: rules = RuleConfig.Classic(players); rules.Blocks = BlockRule.Wall; break;
                    case 2: rules = RuleConfig.Classic(players); rules.Entry = EntryRule.OneOrSix; rules.StarsAreSafe = false; break;
                    default: rules = RuleConfig.Classic(players); break;
                }
                RunMatch(rules, (ulong)seed * 7919UL, levels, (ulong)seed, out var s);
                var places = s.Players.Select(p => p.Place).OrderBy(x => x).ToArray();
                for (int i = 0; i < places.Length; i++) Assert.Equal(places[i], i + 1, "places 1..n");
                games++;
            }
            Console.WriteLine($"      {games} matches in {sw.ElapsedMilliseconds} ms");
        }

        static double WinRate(AiLevel a, AiLevel b, int games, RuleConfig template)
        {
            int wins = 0;
            for (int g = 0; g < games; g++)
            {
                // Alternate seats so going first doesn't decide it.
                var levels = g % 2 == 0 ? new[] { a, b } : new[] { b, a };
                var rules = template.Clone(); rules.PlayerCount = 2;
                RunMatch(rules, 1000UL + (ulong)g * 31UL, levels, 77UL + (ulong)g, out var s);
                int aSeat = g % 2 == 0 ? 0 : 1;
                if (s.Winner == aSeat) wins++;
            }
            return wins / (double)games;
        }

        static void AiStrength()
        {
            var sw = Stopwatch.StartNew();
            double ne = WinRate(AiLevel.Normal, AiLevel.Easy, 400, RuleConfig.Classic(2));
            double he = WinRate(AiLevel.Hard, AiLevel.Easy, 400, RuleConfig.Classic(2));
            double hn = WinRate(AiLevel.Hard, AiLevel.Normal, 400, RuleConfig.Classic(2));
            double qhe = WinRate(AiLevel.Hard, AiLevel.Easy, 300, RuleConfig.Quick(2));
            Console.WriteLine($"      Normal vs Easy {ne:P0}, Hard vs Easy {he:P0}, Hard vs Normal {hn:P0}, Quick Hard vs Easy {qhe:P0} ({sw.ElapsedMilliseconds} ms)");
            Assert.True(ne > 0.60, "Normal should beat Easy");
            Assert.True(he > 0.62, "Hard should beat Easy");
            Assert.True(hn > 0.50, "Hard should beat Normal");
            Assert.True(qhe > 0.55, "Hard should beat Easy in Quick");
        }
    
        // ---------------- places and unlocks ----------------

        static PlaceCatalog Catalog()
        {
            string dir = System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../Assets/GharGharLudo/Resources/CourtyardArt/places");
            return PlaceCatalog.Load(name =>
            {
                var path = System.IO.Path.Combine(dir, name + ".txt");
                return System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : null;
            });
        }

        static readonly DateTime Plain = new DateTime(2027, 3, 1);

        static void PlacesCatalog()
        {
            var cat = Catalog();
            var ids = string.Join(",", cat.Places.Select(p => p.Id));
            Assert.Equal(ids, "haveli,home,monsoon,desert,backwater,himalaya,charbagh,mela,diwali", "place order");
            Assert.Equal(cat.DefaultId, "haveli", "new players start in Haveli Garden");
            var free = cat.Places.Where(p => p.WinsNeeded == 0 && !p.Festival).Select(p => p.Id).ToArray();
            Assert.Equal(string.Join(",", free), "haveli,home", "free places");
            Assert.True(cat.Get("haveli").Built && cat.Get("home").Built, "free places are built");
            Assert.Equal(cat.Get("haveli").Look, "haveli", "Haveli Garden is the built scene");
            var byWins = cat.Places.Where(p => !p.Festival && p.WinsNeeded > 0).Select(p => p.WinsNeeded).ToArray();
            Assert.Equal(string.Join(",", byWins), "3,7,12,18,25,35", "wins needed, in unlock order");
            Assert.True(cat.Get("diwali").Festival && cat.Get("diwali").FestivalDays.Count >= 9, "Diwali Rooftop has festival dates");
            Assert.True(cat.Get("haveli").Extra.Any(l => l.StartsWith("scene ")), "the 3D view's lines are passed through");
            Assert.Equal(cat.ForLegacy("palace").Id, "charbagh", "old Royal Palace theme grows into Charbagh");
            Assert.Equal(cat.ForLegacy("courtyard").Id, "haveli", "old Courtyard Day becomes Haveli Garden");
            Assert.True(cat.Get("nowhere") == null && cat.ForLegacy("nowhere") == null, "unknown ids give nothing");
        }

        static void PlacesUnlockByWins()
        {
            var cat = Catalog();
            var pr = new PlaceProgress();
            var expectOpen = new Dictionary<int, string> { { 3, "monsoon" }, { 7, "desert" }, { 12, "backwater" }, { 18, "himalaya" }, { 25, "charbagh" }, { 35, "mela" } };
            Assert.True(pr.IsUnlocked(cat.Get("haveli"), Plain) && pr.IsUnlocked(cat.Get("home"), Plain), "free at start");
            Assert.True(!pr.IsUnlocked(cat.Get("monsoon"), Plain), "Monsoon Village starts locked");
            Assert.Equal(pr.WinsToGo(cat.Get("monsoon")), 3, "3 wins to go");
            Assert.Equal(pr.NextByWins(cat).Id, "monsoon", "next place to open");
            var everOpen = new HashSet<string>();
            for (int w = 1; w <= 40; w++)
            {
                var opened = pr.RecordWin(cat, "haveli", Plain, "m" + w);
                Assert.Equal(pr.Wins, w, "win counted");
                string want = expectOpen.TryGetValue(w, out var id) ? id : "";
                Assert.Equal(string.Join(",", opened.Select(p => p.Id)), want, $"places opened by win {w}");
                foreach (var p in cat.Places) if (pr.IsUnlocked(p, Plain)) everOpen.Add(p.Id);
                foreach (var e in everOpen) Assert.True(pr.IsUnlocked(cat.Get(e), Plain), $"{e} stays open after win {w}");
            }
            Assert.True(pr.NextByWins(cat) == null, "everything opened by wins");
            Assert.True(!pr.IsUnlocked(cat.Get("diwali"), Plain), "wins alone never open the festival place");
            Assert.True(pr.IsPlayable(cat.Get("charbagh"), Plain) && !pr.IsPlayable(cat.Get("desert"), Plain), "an open place without a scene yet can't be picked");
        }

        static void PlacesWinCounting()
        {
            var cat = Catalog();
            var pr = new PlaceProgress();
            pr.RecordWin(cat, "haveli", Plain, "abc");
            pr.RecordWin(cat, "haveli", Plain, "abc");
            Assert.Equal(pr.Wins, 1, "same match counted once");
            pr.RecordWin(cat, "haveli", Plain, "def");
            Assert.Equal(pr.Wins, 2, "next match counts");

            RunMatch(RuleConfig.Classic(2), 77, new[] { AiLevel.Normal }, 5, out var computers);
            Assert.True(!PlaceProgress.CountsAsWin(computers), "a computer winning doesn't count");
            computers.Players[computers.Winner].IsComputer = false;
            Assert.True(PlaceProgress.CountsAsWin(computers), "a person winning counts");
            var unfinished = LudoRules.NewMatch(RuleConfig.Classic(2), Humans(2), 3);
            Assert.True(!PlaceProgress.CountsAsWin(unfinished), "an unfinished match doesn't count");
            string k1 = PlaceProgress.MatchKey(computers), k2 = PlaceProgress.MatchKey(computers);
            Assert.True(k1 == k2 && k1.Length == 16, "match fingerprint is stable");
            RunMatch(RuleConfig.Classic(2), 78, new[] { AiLevel.Normal }, 5, out var other);
            Assert.True(PlaceProgress.MatchKey(other) != k1, "different matches, different fingerprints");
        }

        static void PlacesFestival()
        {
            var cat = Catalog();
            var diwali = cat.Get("diwali");
            var pr = new PlaceProgress();
            Assert.True(pr.IsUnlocked(diwali, new DateTime(2027, 10, 29)), "open on Diwali 2027");
            Assert.True(pr.IsUnlocked(diwali, new DateTime(2027, 10, 26)) && pr.IsUnlocked(diwali, new DateTime(2027, 11, 1)), "open 3 days either side");
            Assert.True(!pr.IsUnlocked(diwali, new DateTime(2027, 10, 25)) && !pr.IsUnlocked(diwali, new DateTime(2027, 11, 2)), "closed outside the window");
            Assert.Equal(diwali.NextFestival(new DateTime(2027, 3, 1)).Value, new DateTime(2027, 10, 26), "next festival start");

            pr.RecordWin(cat, "haveli", new DateTime(2027, 10, 29), "a");
            Assert.True(!pr.IsUnlocked(diwali, Plain), "winning elsewhere during Diwali doesn't keep it");
            pr.RecordWin(cat, "diwali", new DateTime(2027, 10, 29), "b");
            Assert.True(pr.IsUnlocked(diwali, Plain), "a win on the rooftop during Diwali keeps it for good");
        }

        static void PlacesSaves()
        {
            var cat = Catalog();
            var pr = new PlaceProgress();
            for (int i = 0; i < 8; i++) pr.RecordWin(cat, "haveli", Plain, "m" + i);
            pr.RecordWin(cat, "diwali", new DateTime(2026, 11, 8), "fest");
            var back = PlaceProgress.Parse(pr.Serialize());
            Assert.Equal(back.Wins, 9, "wins saved");
            Assert.Equal(back.LastCounted, "fest", "last match saved");
            foreach (var p in cat.Places) Assert.Equal(back.IsUnlocked(p, Plain), pr.IsUnlocked(p, Plain), $"{p.Id} same after a save");

            foreach (var bad in new[] { "", "nonsense", "wins=lots;keep=", "v=1;wins=-4" })
            {
                var f = PlaceProgress.Parse(bad);
                Assert.Equal(f.Wins, 0, $"'{bad}' starts fresh");
                Assert.True(f.IsUnlocked(cat.Get("haveli"), Plain) && !f.IsUnlocked(cat.Get("monsoon"), Plain), $"'{bad}' keeps the free places only");
            }

            var palace = PlaceProgress.FromLegacy(cat, "palace");
            Assert.True(palace.IsUnlocked(cat.Get("charbagh"), Plain) && palace.Wins == 0, "Royal Palace players keep Charbagh");
            var dw = PlaceProgress.FromLegacy(cat, "diwali");
            Assert.True(dw.IsUnlocked(cat.Get("diwali"), Plain), "Diwali Night players keep the rooftop all year");
            var court = PlaceProgress.FromLegacy(cat, "courtyard");
            Assert.True(!court.Kept.Any(), "Courtyard Day players need nothing kept: Haveli Garden is free");
            Assert.True(!PlaceProgress.FromLegacy(cat, null).Kept.Any(), "no old theme, nothing kept");
        }

        static void HaveliScene() => PlaceSceneCheck("haveli");
        static void MonsoonScene() => PlaceSceneCheck("monsoon");

        static string Art(string rel) => System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../Assets/GharGharLudo/Resources/CourtyardArt/" + rel);

        static void MonsoonPlaceFile()
        {
            var lines = System.IO.File.ReadAllLines(Art("places/monsoon.txt")).Select(l => l.Trim()).ToList();
            Assert.True(lines.Contains("wins 3"), "opens at 3 wins");
            Assert.True(lines.Contains("look monsoon") && lines.Contains("scene places/monsoon/scene"), "a baked place, not an old table");
            Assert.True(System.IO.File.Exists(Art("places/monsoon/scene.bytes")), "its scene is in the project");
            foreach (var a in new[] { "board", "buildings", "garden", "ground" })
                Assert.True(System.IO.File.Exists(Art("places/monsoon/" + a + ".png")), a + " picture is in the project");
            Assert.True(System.IO.File.Exists(Art("audio/ambience_monsoon.wav")), "its rain sound is in the project");
            // The rain never falls inside the plaza square: the board's octagon reaches 9.25 from the centre.
            var rain = lines.FirstOrDefault(l => l.StartsWith("rain "));
            Assert.True(rain != null, "has a rain line");
            var f = rain.Split(' ');
            double inner = double.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture);
            double alpha = double.Parse(f[3], System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(inner >= 9.5, $"rain starts outside the board (inner {inner})");
            Assert.True(alpha <= 0.3, $"rain stays faint (alpha {alpha})");
        }

        static void MusicFiles()
        {
            Assert.True(System.IO.File.Exists(Art("audio/music_home.ogg")), "home screen loop");
            Assert.True(System.IO.File.Exists(Art("audio/music_board2d.ogg")), "2D board loop");
            int music = 0;
            foreach (var file in System.IO.Directory.GetFiles(Art("places"), "*.txt"))
                foreach (var line in System.IO.File.ReadAllLines(file))
                {
                    var f = line.Trim().Split(' ');
                    if (f.Length < 2 || (f[0] != "music" && f[0] != "sound")) continue;
                    if (f[0] == "music") music++;
                    bool there = System.IO.File.Exists(Art("audio/" + f[1] + ".ogg")) || System.IO.File.Exists(Art("audio/" + f[1] + ".wav"));
                    Assert.True(there, System.IO.Path.GetFileName(file) + ": " + f[1] + " is in audio/");
                }
            Assert.True(music >= 2, $"Haveli Garden and Monsoon Village bring their own music (found {music})");
        }

        static double[] Sub(double[] a, double[] b) => new[] { a[0] - b[0], a[1] - b[1], a[2] - b[2] };
        static double Dot(double[] a, double[] b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
        static double[] Cross(double[] a, double[] b) => new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };

        static bool RayHits(double[] o, double[] d, double[] a, double[] b, double[] c)
        {
            var e1 = Sub(b, a); var e2 = Sub(c, a); var p = Cross(d, e2); double det = Dot(e1, p);
            if (Math.Abs(det) < 1e-12) return false;
            double inv = 1 / det; var s = Sub(o, a); double u = Dot(s, p) * inv;
            if (u < 0 || u > 1) return false;
            var q = Cross(s, e1); double v = Dot(d, q) * inv;
            if (v < 0 || u + v > 1) return false;
            return Dot(e2, q) * inv > 1e-4;
        }

        static void PlaceSceneCheck(string place)
        {
            string path = Art("places/" + place + "/scene.bytes");
            var scene = BakedScene.Read(System.IO.File.ReadAllBytes(path));
            Assert.Equal(string.Join(",", scene.Parts.Select(p => p.Atlas).Distinct().OrderBy(a => a)), "0,1,2,3", "board, havelis, garden and ground");
            Assert.True(scene.Triangles < 90000, $"under 90,000 triangles (got {scene.Triangles})");
            foreach (var p in scene.Parts)
            {
                Assert.True(p.Uvs.All(u => u >= 0 && u <= 1), p.Name + ": uvs inside the picture");
                Assert.True(p.Positions.All(v => Math.Abs(v) < 60), p.Name + ": inside the garden");
            }
            // Faces must point the way Unity draws them (front = Cross(b - a, c - a)), or the phone hides them: every
            // flat surface faces up (faces under things were removed before baking), and walls face out, which shows as
            // a fair share of them looking out at open sky. Turned inside out, almost none would.
            double up = 0, down = 0;
            var tris = new List<(double[] a, double[] b, double[] c, double[] n)>();
            foreach (var p in scene.Parts)
                for (int t = 0; t < p.Indices.Length; t += 3)
                {
                    double[] V(int i) => new double[] { p.Positions[i * 3], p.Positions[i * 3 + 1], p.Positions[i * 3 + 2] };
                    var a = V(p.Indices[t]); var b = V(p.Indices[t + 1]); var c = V(p.Indices[t + 2]);
                    var n = Cross(Sub(b, a), Sub(c, a)); double len = Math.Sqrt(Dot(n, n));
                    if (len < 1e-9) continue;
                    double ny = n[1] / len, area = len / 2;
                    if (ny > 0.9) up += area; else if (ny < -0.9) down += area;
                    tris.Add((a, b, c, new[] { n[0] / len, n[1] / len, n[2] / len }));
                }
            Assert.True(up > 100 && down < up * 0.01, $"{place}: flat surfaces face up (up {up:F0}, down {down:F0})");
            var walls = tris.Where(t => Math.Abs(t.n[1]) < 0.3 && Math.Sqrt(Dot(Sub(t.b, t.a), Sub(t.b, t.a))) > 0.05).ToList();
            int sampled = 0, sky = 0;
            for (int k = 0; k < walls.Count && sampled < 200; k += Math.Max(1, walls.Count / 200), sampled++)
            {
                var w = walls[k];
                var o = new double[3]; for (int i = 0; i < 3; i++) o[i] = (w.a[i] + w.b[i] + w.c[i]) / 3 + w.n[i] * 0.01;
                if (!tris.Any(t => RayHits(o, w.n, t.a, t.b, t.c))) sky++;
            }
            Assert.True(sky * 10 >= sampled, $"{place}: walls face out ({sky} of {sampled} sampled walls look out at open sky)");

            // The board's squares must sit exactly where the 3D view stands pieces (one unit per square, centred), at the
            // place's floor height: a flat top within half a square of every position a piece can take.
            var board = scene.Parts.Where(p => p.Atlas == 0).ToList();
            bool FlatAt(double x, double z, double r)
            {
                int n = 0;
                foreach (var p in board)
                    for (int i = 0; i < p.VertexCount; i++)
                        if (Math.Abs(p.Positions[i * 3 + 1] - 0.07) < 0.006 && Math.Abs(p.Positions[i * 3] - x) < r && Math.Abs(p.Positions[i * 3 + 2] - z) < r) n++;
                return n >= 3;
            }
            foreach (PlayerColor c in Enum.GetValues(typeof(PlayerColor)))
                for (int pos = -1; pos <= Board.Home; pos++)
                    for (int k = 0; k < 4; k++)
                    {
                        if (pos >= 0 && k > 0) break;
                        var g = Board.PiecePoint(c, k, pos);
                        Assert.True(FlatAt(g.X - 7.5, 7.5 - g.Y, pos == Board.Home ? 1.6 : 0.5), $"{c} square {pos} (piece {k}) has a standing surface at the floor height");
                    }
        }
}
}