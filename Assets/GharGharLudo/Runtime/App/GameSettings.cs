using GharGharLudo.Core;
using UnityEngine;

namespace GharGharLudo
{
    public enum BoardStyle { Flat2D = 0, Family3D = 1 }

    /// <summary>Player preferences, kept in PlayerPrefs.</summary>
    public static class GameSettings
    {
        const string Prefix = "ggl.";

        static int GetInt(string k, int d) => PlayerPrefs.GetInt(Prefix + k, d);
        static void SetInt(string k, int v) { PlayerPrefs.SetInt(Prefix + k, v); PlayerPrefs.Save(); }

        public static bool Sound { get => GetInt("sound", 1) != 0; set => SetInt("sound", value ? 1 : 0); }
        /// <summary>Background music, separate from the sound effects. On unless turned off; older saves have no entry and get it on.</summary>
        public static bool Music { get => GetInt("music", 1) != 0; set => SetInt("music", value ? 1 : 0); }
        /// <summary>Move automatically when only one piece (or one square) can use the roll.</summary>
        public static bool AutoMoveSingle { get => GetInt("auto", 1) != 0; set => SetInt("auto", value ? 1 : 0); }
        /// <summary>0 normal, 1 fast: shorter computer pauses and quicker piece steps.</summary>
        public static int Speed { get => GetInt("speed", 0); set => SetInt("speed", value); }
        public static ReactionLevel Reactions { get => (ReactionLevel)GetInt("reactions", 0); set => SetInt("reactions", (int)value); }
        public static bool ReducedMotion { get => GetInt("reduced", 0) != 0; set => SetInt("reduced", value ? 1 : 0); }
        public static BoardStyle Style { get => (BoardStyle)GetInt("style", 0); set => SetInt("style", (int)value); }
        /// <summary>The look of the dice: brass, wood, rangoli or diya. Every look rolls the same way.</summary>
        public static string DiceTheme { get => PlayerPrefs.GetString(Prefix + "dice", "brass"); set { PlayerPrefs.SetString(Prefix + "dice", value); PlayerPrefs.Save(); } }
        /// <summary>The old 3D table theme pick (before places). Kept so PlaceLibrary can carry it over; the setup screen now picks a place.</summary>
        public static string BoardTheme { get => PlayerPrefs.GetString(Prefix + "theme", "courtyard"); set { PlayerPrefs.SetString(Prefix + "theme", value); PlayerPrefs.Save(); } }
        public static bool SeenRules { get => GetInt("seenrules", 0) != 0; set => SetInt("seenrules", value ? 1 : 0); }

        public static float StepTime => Speed == 1 ? 0.09f : 0.15f;
        public static float ThinkTime => Speed == 1 ? 0.35f : 0.7f;

        // ---------------- last setup ----------------

        public static MatchSetup LoadSetup(bool passAndPlay) =>
            MatchSetup.Parse(PlayerPrefs.GetString(Prefix + (passAndPlay ? "setup.pnp" : "setup.cpu"), ""), passAndPlay);

        public static void SaveSetup(MatchSetup m)
        {
            PlayerPrefs.SetString(Prefix + (m.PassAndPlay ? "setup.pnp" : "setup.cpu"), m.Serialize());
            PlayerPrefs.Save();
        }

        // ---------------- saved match ----------------

        public static bool HasSavedMatch => !string.IsNullOrEmpty(PlayerPrefs.GetString(Prefix + "match", ""));

        public static void SaveMatch(MatchState s, BoardStyle style)
        {
            if (s == null || s.Phase == Phase.GameOver) { ClearMatch(); return; }
            PlayerPrefs.SetString(Prefix + "match", s.Serialize());
            PlayerPrefs.SetInt(Prefix + "matchstyle", (int)style);
            PlayerPrefs.Save();
        }

        public static MatchState LoadMatch(out BoardStyle style)
        {
            style = (BoardStyle)PlayerPrefs.GetInt(Prefix + "matchstyle", 0);
            string text = PlayerPrefs.GetString(Prefix + "match", "");
            if (string.IsNullOrEmpty(text)) return null;
            var s = MatchState.Parse(text);
            if (s == null) ClearMatch();
            return s;
        }

        public static void ClearMatch()
        {
            PlayerPrefs.DeleteKey(Prefix + "match");
            PlayerPrefs.Save();
        }
    }
}
