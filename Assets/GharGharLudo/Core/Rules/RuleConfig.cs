using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GharGharLudo.Core
{
    /// <summary>Which dice values bring a piece out of base.</summary>
    public enum EntryRule { SixOnly = 0, OneOrSix = 1 }

    /// <summary>What two or more pieces of one colour on one square do.</summary>
    public enum BlockRule
    {
        /// <summary>Pieces simply share the square; opponents pass and can capture them.</summary>
        Off = 0,
        /// <summary>The pair is a wall: opponents can't land on it or pass it.</summary>
        Wall = 1,
    }

    /// <summary>The named rule presets players pick in the lobby. Custom means the house-rule switches were changed.</summary>
    public enum RulePreset { Classic = 0, Quick = 1, Custom = 2 }

    /// <summary>
    /// Every rule a match uses. The defaults are traditional Indian Ludo as the popular apps play it.
    /// Each switch is shown on the rules card before a match, so nobody argues about house rules mid-game.
    /// </summary>
    public sealed class RuleConfig
    {
        public const string Version = "ggl-rules-1";

        public RulePreset Preset = RulePreset.Classic;
        public int PlayerCount = 4;

        public EntryRule Entry = EntryRule.SixOnly;
        public bool BonusOnSix = true;
        public bool BonusOnCapture = true;
        public bool BonusOnHome = true;
        public bool ThreeSixesEndTurn = true;
        public bool StarsAreSafe = true;
        public BlockRule Blocks = BlockRule.Off;

        /// <summary>Pieces placed on the start square when the match begins (0 classic, 2 Quick).</summary>
        public int PiecesStartOut = 0;
        /// <summary>A player's home lane stays closed until they capture at least once; until then pieces circle the board.</summary>
        public bool CaptureUnlocksHome = false;
        /// <summary>Pieces a player must bring home to finish (4 classic, 1 Quick).</summary>
        public int PiecesToFinish = 4;
        /// <summary>After the first player finishes, the others keep playing for 2nd, 3rd and so on.</summary>
        public bool PlayForPlaces = true;

        public static RuleConfig Classic(int players) => new RuleConfig { PlayerCount = players, Preset = RulePreset.Classic };

        public static RuleConfig Quick(int players) => new RuleConfig
        {
            PlayerCount = players,
            Preset = RulePreset.Quick,
            PiecesStartOut = 2,
            CaptureUnlocksHome = true,
            PiecesToFinish = 1,
            PlayForPlaces = false,
        };

        public RuleConfig Clone() => (RuleConfig)MemberwiseClone();

        /// <summary>Colours used for each player count: two players sit opposite each other.</summary>
        public static PlayerColor[] SeatColors(int players)
        {
            switch (players)
            {
                case 2: return new[] { PlayerColor.Red, PlayerColor.Yellow };
                case 3: return new[] { PlayerColor.Red, PlayerColor.Green, PlayerColor.Yellow };
                default: return new[] { PlayerColor.Red, PlayerColor.Green, PlayerColor.Yellow, PlayerColor.Blue };
            }
        }

        /// <summary>Null when valid, otherwise a short reason.</summary>
        public string Validate()
        {
            if (PlayerCount < 2 || PlayerCount > 4) return "Ludo needs 2 to 4 players.";
            if (PiecesStartOut < 0 || PiecesStartOut > Board.PiecesPerPlayer) return "Pieces out at the start must be 0 to 4.";
            if (PiecesToFinish < 1 || PiecesToFinish > Board.PiecesPerPlayer) return "Pieces to finish must be 1 to 4.";
            return null;
        }

        /// <summary>Plain-language lines for the rules card shown before every match.</summary>
        public List<string> Describe()
        {
            var lines = new List<string>();
            lines.Add(Entry == EntryRule.SixOnly ? "Roll a 6 to bring a piece out." : "Roll a 1 or a 6 to bring a piece out.");
            if (PiecesStartOut > 0) lines.Add($"Everyone starts with {PiecesStartOut} piece{(PiecesStartOut == 1 ? "" : "s")} already out.");
            var bonus = new List<string>();
            if (BonusOnSix) bonus.Add("a 6");
            if (BonusOnCapture) bonus.Add("a capture");
            if (BonusOnHome) bonus.Add("bringing a piece home");
            if (bonus.Count > 0) lines.Add("Extra roll for " + JoinOr(bonus) + ".");
            if (BonusOnSix && ThreeSixesEndTurn) lines.Add("Three 6s in a row end your turn.");
            lines.Add(StarsAreSafe ? "Start squares and star squares are safe." : "Only start squares are safe.");
            lines.Add(Blocks == BlockRule.Wall ? "Two pieces of one colour make a wall nobody can pass." : "Pieces can share a square; there are no walls.");
            if (CaptureUnlocksHome) lines.Add("Capture once to open your home lane; until then you keep circling.");
            lines.Add("You need the exact number to reach home.");
            lines.Add(PiecesToFinish == 4 ? "Bring all 4 pieces home to win." :
                      PiecesToFinish == 1 ? "First piece home wins." : $"Bring {PiecesToFinish} pieces home to win.");
            if (PlayForPlaces && PlayerCount > 2) lines.Add("The others play on for 2nd and 3rd place.");
            return lines;
        }

        static string JoinOr(List<string> items)
        {
            if (items.Count == 1) return items[0];
            if (items.Count == 2) return items[0] + " or " + items[1];
            return string.Join(", ", items.GetRange(0, items.Count - 1)) + " or " + items[items.Count - 1];
        }

        // ---------------- save format ----------------

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("preset=").Append((int)Preset)
              .Append(";players=").Append(PlayerCount)
              .Append(";entry=").Append((int)Entry)
              .Append(";b6=").Append(BonusOnSix ? 1 : 0)
              .Append(";bc=").Append(BonusOnCapture ? 1 : 0)
              .Append(";bh=").Append(BonusOnHome ? 1 : 0)
              .Append(";s3=").Append(ThreeSixesEndTurn ? 1 : 0)
              .Append(";stars=").Append(StarsAreSafe ? 1 : 0)
              .Append(";blocks=").Append((int)Blocks)
              .Append(";out=").Append(PiecesStartOut)
              .Append(";unlock=").Append(CaptureUnlocksHome ? 1 : 0)
              .Append(";finish=").Append(PiecesToFinish)
              .Append(";places=").Append(PlayForPlaces ? 1 : 0);
            return sb.ToString();
        }

        public static RuleConfig Parse(string text)
        {
            var r = new RuleConfig();
            if (string.IsNullOrEmpty(text)) return r;
            foreach (var part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                string k = part.Substring(0, eq);
                if (!int.TryParse(part.Substring(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)) continue;
                switch (k)
                {
                    case "preset": r.Preset = (RulePreset)Math.Max(0, Math.Min(2, v)); break;
                    case "players": r.PlayerCount = v; break;
                    case "entry": r.Entry = v == 1 ? EntryRule.OneOrSix : EntryRule.SixOnly; break;
                    case "b6": r.BonusOnSix = v != 0; break;
                    case "bc": r.BonusOnCapture = v != 0; break;
                    case "bh": r.BonusOnHome = v != 0; break;
                    case "s3": r.ThreeSixesEndTurn = v != 0; break;
                    case "stars": r.StarsAreSafe = v != 0; break;
                    case "blocks": r.Blocks = v == 1 ? BlockRule.Wall : BlockRule.Off; break;
                    case "out": r.PiecesStartOut = v; break;
                    case "unlock": r.CaptureUnlocksHome = v != 0; break;
                    case "finish": r.PiecesToFinish = v; break;
                    case "places": r.PlayForPlaces = v != 0; break;
                }
            }
            return r;
        }
    }
}
