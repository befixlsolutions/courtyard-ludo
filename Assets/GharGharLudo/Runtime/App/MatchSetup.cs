using System;
using System.Globalization;
using GharGharLudo.Core;

namespace GharGharLudo
{
    /// <summary>Everything chosen in the lobby before a match. Remembered between sessions.</summary>
    public sealed class MatchSetup
    {
        public bool PassAndPlay;
        public int Players = 4;
        public readonly bool[] Computer = { false, true, true, true };
        public AiLevel Level = AiLevel.Normal;
        public RuleConfig Rules = RuleConfig.Classic(4);
        public BoardStyle Style = BoardStyle.Flat2D;

        static readonly string[] BotNames = { "Meera", "Kabir", "Anya" };

        /// <summary>The default four-piece family team (cosmetic; the 3D board shows these characters).</summary>
        public static readonly string[] DefaultTeam = { "dadaji", "papa", "mummy", "little-one" };

        public static MatchSetup VsComputer(int players) => new MatchSetup { PassAndPlay = false, Players = players, Rules = RuleConfig.Classic(players) };

        public static MatchSetup PassPlay(int players)
        {
            var m = new MatchSetup { PassAndPlay = true, Players = players, Rules = RuleConfig.Classic(players) };
            for (int i = 0; i < 4; i++) m.Computer[i] = false;
            return m;
        }

        public PlayerSetup[] ToSetups()
        {
            var list = new PlayerSetup[Players];
            int bot = 0, human = 0;
            int humans = 0;
            for (int i = 0; i < Players; i++) if (!IsComputer(i)) humans++;
            for (int i = 0; i < Players; i++)
            {
                bool cpu = IsComputer(i);
                string name = cpu ? BotNames[bot++ % BotNames.Length] : (humans == 1 ? "You" : "Player " + (++human));
                list[i] = new PlayerSetup { Name = name, IsComputer = cpu, Level = Level, Characters = (string[])DefaultTeam.Clone() };
            }
            return list;
        }

        /// <summary>Seat 1 is always a person when playing against the computer.</summary>
        public bool IsComputer(int seat) => PassAndPlay ? Computer[seat] : seat != 0;

        public RuleConfig FinalRules()
        {
            var r = Rules.Clone();
            r.PlayerCount = Players;
            return r;
        }

        public string Serialize()
        {
            return string.Join("|", PassAndPlay ? 1 : 0, Players,
                (Computer[0] ? 1 : 0) + "" + (Computer[1] ? 1 : 0) + (Computer[2] ? 1 : 0) + (Computer[3] ? 1 : 0),
                (int)Level, (int)Style, Rules.Serialize());
        }

        public static MatchSetup Parse(string text, bool passAndPlay)
        {
            var fallback = passAndPlay ? PassPlay(4) : VsComputer(4);
            if (string.IsNullOrEmpty(text)) return fallback;
            try
            {
                var f = text.Split('|');
                if (f.Length < 6 || (f[0] == "1") != passAndPlay) return fallback;
                var m = new MatchSetup { PassAndPlay = passAndPlay };
                m.Players = Math.Max(2, Math.Min(4, int.Parse(f[1], CultureInfo.InvariantCulture)));
                for (int i = 0; i < 4 && i < f[2].Length; i++) m.Computer[i] = f[2][i] == '1';
                m.Level = (AiLevel)Math.Max(0, Math.Min(2, int.Parse(f[3], CultureInfo.InvariantCulture)));
                m.Style = (BoardStyle)Math.Max(0, Math.Min(1, int.Parse(f[4], CultureInfo.InvariantCulture)));
                m.Rules = RuleConfig.Parse(f[5]);
                return m;
            }
            catch (Exception) { return fallback; }
        }
    }
}
