using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GharGharLudo.Core
{
    public enum Phase { AwaitRoll = 0, AwaitMove = 1, GameOver = 2 }

    public enum AiLevel { Easy = 0, Normal = 1, Hard = 2 }

    /// <summary>Who sits in a seat when a match starts.</summary>
    public sealed class PlayerSetup
    {
        public string Name = "Player";
        public bool IsComputer;
        public AiLevel Level = AiLevel.Normal;
        /// <summary>Cosmetic identity of each of the four pieces (for example "dadaji"). Never affects the rules.</summary>
        public string[] Characters = { "", "", "", "" };
    }

    public sealed class PlayerState
    {
        public PlayerColor Color;
        public string Name = "Player";
        public bool IsComputer;
        public AiLevel Level;
        public string[] Characters = { "", "", "", "" };
        public readonly int[] Pieces = { Board.Base, Board.Base, Board.Base, Board.Base };
        /// <summary>Opponent pieces this player has captured.</summary>
        public int Captures;
        /// <summary>Times this player's pieces were captured.</summary>
        public int TimesCaptured;
        public int Sixes;
        public int Rolls;
        /// <summary>Finishing place, 1 = winner; 0 while still playing.</summary>
        public int Place;

        public int PiecesHome
        {
            get { int n = 0; foreach (var p in Pieces) if (p >= Board.Home) n++; return n; }
        }

        public bool Finished => Place > 0;
    }

    /// <summary>Complete, serializable state of one match. Views read it; only LudoRules changes it.</summary>
    public sealed class MatchState
    {
        public RuleConfig Rules;
        public PlayerState[] Players;
        public int Current;
        public Phase Phase = Phase.AwaitRoll;
        /// <summary>The roll waiting to be used (AwaitMove) or the last roll (AwaitRoll).</summary>
        public int Roll;
        public int SixesInRow;
        public int TurnNumber;
        /// <summary>Every dice value in order, for the visible roll history.</summary>
        public readonly List<int> RollHistory = new List<int>();
        /// <summary>Moves made so far; each move's Sequence number.</summary>
        public int MoveCount;
        /// <summary>Every move in order, with the gotis it cut.</summary>
        public readonly List<MoveRecord> History = new List<MoveRecord>();
        /// <summary>Generator for the dice. Saved with the match so a resumed game is identical.</summary>
        public DeterministicRandom Dice;

        public PlayerState CurrentPlayer => Players[Current];

        public bool LaneOpen(int player) => !Rules.CaptureUnlocksHome || Players[player].Captures > 0;

        public int PlayingCount
        {
            get { int n = 0; foreach (var p in Players) if (!p.Finished) n++; return n; }
        }

        /// <summary>Player indices in finishing order (winner first). Only complete once the match is over.</summary>
        public List<int> Standings()
        {
            var list = new List<int>();
            for (int place = 1; place <= Players.Length; place++)
                for (int i = 0; i < Players.Length; i++)
                    if (Players[i].Place == place) list.Add(i);
            return list;
        }

        public int Winner
        {
            get { for (int i = 0; i < Players.Length; i++) if (Players[i].Place == 1) return i; return -1; }
        }

        public MatchState Clone()
        {
            var c = new MatchState
            {
                Rules = Rules.Clone(), Current = Current, Phase = Phase, Roll = Roll, SixesInRow = SixesInRow,
                TurnNumber = TurnNumber, Dice = new DeterministicRandom(1) { State = Dice?.State ?? 1UL },
                Players = new PlayerState[Players.Length],
            };
            c.RollHistory.AddRange(RollHistory);
            c.MoveCount = MoveCount;
            foreach (var m in History) c.History.Add(CopyRecord(m));
            for (int i = 0; i < Players.Length; i++)
            {
                var p = Players[i];
                var q = new PlayerState
                {
                    Color = p.Color, Name = p.Name, IsComputer = p.IsComputer, Level = p.Level,
                    Characters = (string[])p.Characters.Clone(), Captures = p.Captures, TimesCaptured = p.TimesCaptured,
                    Sixes = p.Sixes, Rolls = p.Rolls, Place = p.Place,
                };
                Array.Copy(p.Pieces, q.Pieces, 4);
                c.Players[i] = q;
            }
            return c;
        }

        static MoveRecord CopyRecord(MoveRecord m)
        {
            var r = new MoveRecord { Sequence = m.Sequence, Turn = m.Turn, Player = m.Player, Piece = m.Piece, Roll = m.Roll, From = m.From, To = m.To };
            foreach (var c in m.Captures)
                r.Captures.Add(new CaptureInfo { Player = c.Player, Piece = c.Piece, FromPos = c.FromPos, Cell = c.Cell, ReturnPath = new List<int>(c.ReturnPath) });
            return r;
        }

        // ---------------- save / resume ----------------

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("v=").Append(RuleConfig.Version).Append('\n');
            sb.Append("rules=").Append(Rules.Serialize()).Append('\n');
            sb.Append("state=").Append(Current).Append(',').Append((int)Phase).Append(',').Append(Roll).Append(',')
              .Append(SixesInRow).Append(',').Append(TurnNumber).Append(',')
              .Append((Dice?.State ?? 0UL).ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("history=").Append(string.Join(",", RollHistory)).Append('\n');
            // Move history: seq.turn.player.piece.roll.from.to then one "player:piece:from:cell" per cut goti.
            sb.Append("moves=").Append(MoveCount);
            foreach (var m in History)
            {
                sb.Append(';').Append(m.Sequence).Append('.').Append(m.Turn).Append('.').Append(m.Player).Append('.').Append(m.Piece)
                  .Append('.').Append(m.Roll).Append('.').Append(m.From).Append('.').Append(m.To);
                foreach (var c in m.Captures) sb.Append('/').Append(c.Player).Append(':').Append(c.Piece).Append(':').Append(c.FromPos).Append(':').Append(c.Cell);
            }
            sb.Append('\n');
            foreach (var p in Players)
            {
                sb.Append("player=").Append((int)p.Color).Append(',').Append(p.IsComputer ? 1 : 0).Append(',').Append((int)p.Level).Append(',')
                  .Append(p.Captures).Append(',').Append(p.TimesCaptured).Append(',').Append(p.Sixes).Append(',').Append(p.Rolls).Append(',')
                  .Append(p.Place).Append(',')
                  .Append(string.Join(",", p.Pieces)).Append(',')
                  .Append(Escape(p.Name));
                foreach (var ch in p.Characters) sb.Append(',').Append(Escape(ch));
                sb.Append('\n');
            }
            return sb.ToString();
        }

        static string Escape(string s) => Uri.EscapeDataString(s ?? "");
        static string Unescape(string s) => Uri.UnescapeDataString(s ?? "");

        /// <summary>Restores a saved match, or returns null if the text is damaged or from another rules version.</summary>
        public static MatchState Parse(string text)
        {
            try
            {
                var st = new MatchState();
                var players = new List<PlayerState>();
                string version = null;
                foreach (var raw in text.Split('\n'))
                {
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = raw.Substring(0, eq), val = raw.Substring(eq + 1);
                    switch (key)
                    {
                        case "v": version = val; break;
                        case "rules": st.Rules = RuleConfig.Parse(val); break;
                        case "state":
                        {
                            var f = val.Split(',');
                            st.Current = I(f[0]); st.Phase = (Phase)I(f[1]); st.Roll = I(f[2]);
                            st.SixesInRow = I(f[3]); st.TurnNumber = I(f[4]);
                            st.Dice = new DeterministicRandom(1) { State = ulong.Parse(f[5], CultureInfo.InvariantCulture) };
                            break;
                        }
                        case "history":
                            if (val.Length > 0) foreach (var s in val.Split(',')) st.RollHistory.Add(I(s));
                            break;
                        case "moves":
                        {
                            var recs = val.Split(';');
                            st.MoveCount = I(recs[0]);
                            for (int i = 1; i < recs.Length; i++)
                            {
                                var parts = recs[i].Split('/');
                                var f = parts[0].Split('.');
                                var m = new MoveRecord
                                {
                                    Sequence = I(f[0]), Turn = I(f[1]), Player = I(f[2]), Piece = I(f[3]), Roll = I(f[4]), From = I(f[5]), To = I(f[6]),
                                };
                                for (int k = 1; k < parts.Length; k++)
                                {
                                    var c = parts[k].Split(':');
                                    int from = I(c[2]);
                                    m.Captures.Add(new CaptureInfo { Player = I(c[0]), Piece = I(c[1]), FromPos = from, Cell = I(c[3]), ReturnPath = Board.ReturnPath(from) });
                                }
                                st.History.Add(m);
                            }
                            break;
                        }
                        case "player":
                        {
                            var f = val.Split(',');
                            var p = new PlayerState
                            {
                                Color = (PlayerColor)I(f[0]), IsComputer = I(f[1]) != 0, Level = (AiLevel)I(f[2]),
                                Captures = I(f[3]), TimesCaptured = I(f[4]), Sixes = I(f[5]), Rolls = I(f[6]), Place = I(f[7]),
                            };
                            for (int i = 0; i < 4; i++) p.Pieces[i] = I(f[8 + i]);
                            p.Name = Unescape(f[12]);
                            p.Characters = new string[4];
                            for (int i = 0; i < 4; i++) p.Characters[i] = f.Length > 13 + i ? Unescape(f[13 + i]) : "";
                            players.Add(p);
                            break;
                        }
                    }
                }
                if (version != RuleConfig.Version || st.Rules == null || players.Count < 2) return null;
                st.Players = players.ToArray();
                return st;
            }
            catch (Exception) { return null; }
        }

        static int I(string s) => int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture);
    }
}
