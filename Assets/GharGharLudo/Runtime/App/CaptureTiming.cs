using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// The beats of a goti cut, shared by the 2D and 3D boards so both feel the same:
    ///   pounce   the attacker crouches and leaps onto the last square (whoosh)
    ///   impact   it lands on the victim: hit sound, burst, sparks, dust, glow, a small shake; GOTI CUT! pops up
    ///   knock    the victim is knocked up and back, spinning
    ///   run      it runs back over every square it had travelled, faster and faster (a tap per square)
    ///   yard     it hops into its own yard slot and lands with a bump
    /// Every duration comes from the move itself, so the same move always plays the same way on every screen.
    /// </summary>
    public static class CaptureTiming
    {
        static float Pace => GameSettings.Speed == 1 ? 0.8f : 1f;

        public static float Crouch => GameSettings.ReducedMotion ? 0f : 0.08f * Pace;
        public static float Pounce => (GameSettings.ReducedMotion ? 0.18f : 0.3f) * Pace;
        public static float Knock => (GameSettings.ReducedMotion ? 0.12f : 0.36f) * Pace;
        public static float YardHop => (GameSettings.ReducedMotion ? 0.15f : 0.32f) * Pace;
        public static float Shake => GameSettings.ReducedMotion ? 0f : 0.26f;
        public static float BannerHold => GameSettings.ReducedMotion ? 1.0f : 1.35f;

        /// <summary>Time per square on the run home: the whole run takes about a second however far it is.</summary>
        public static float PerSquare(int squares) =>
            (GameSettings.ReducedMotion ? 0.012f : Mathf.Clamp(0.95f / Mathf.Max(1, squares), 0.028f, 0.075f)) * Pace;

        /// <summary>How long the run home takes, squares counted without the final hop into the yard.</summary>
        public static float Run(int squares) => PerSquare(squares) * squares;

        /// <summary>Pitch of the tap on square <paramref name="i"/> of <paramref name="n"/>: it drops as the piece nears its yard.</summary>
        public static float TickPitch(int i, int n) => 1.15f - 0.35f * i / Mathf.Max(1, n - 1);

        /// <summary>The headline over the board.</summary>
        public static string Headline(int cuts) => cuts > 1 ? "DOUBLE CUT!" : "GOTI CUT!";
    }
}
