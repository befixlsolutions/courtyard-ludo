using System.Collections.Generic;

namespace GharGharLudo.Core
{
    /// <summary>How much character personality plays during a match (blueprint 6.6 and 17.5).</summary>
    public enum ReactionLevel { Full = 0, Short = 1, Off = 2 }

    public enum ReactionType
    {
        Captured,     // this piece was just sent home
        Capturer,     // this piece just sent someone home
        ReachedHome,  // this piece reached the centre
        Finished,     // the player brought their last piece home
        RolledSix,
        EnteredBoard,
        ThreeSixes,   // turn lost to three 6s
    }

    /// <summary>One character moment to play. Purely cosmetic: reactions never change the rules or hold up a turn.</summary>
    public struct Reaction
    {
        public int Player, Piece;
        public ReactionType Type;
        public string Character;
        public string Caption;
        public float Seconds;
        public override string ToString() => $"{Character}:{Type}";
    }

    /// <summary>
    /// Decides which reactions follow a roll or a move, and what each character says. Lines are playful and kind:
    /// nobody is mocked, and the Little One's captured moment is a cute "uh-oh" and a pout, never crying.
    /// </summary>
    public static class ReactionPlanner
    {
        public static float Duration(ReactionLevel level) => level == ReactionLevel.Full ? 1.4f : level == ReactionLevel.Short ? 0.6f : 0f;

        public static List<Reaction> ForMove(MatchState s, MoveOutcome m, ReactionLevel level)
        {
            var list = new List<Reaction>();
            if (level == ReactionLevel.Off) return list;
            float d = Duration(level);
            var me = s.Players[m.Player];

            // The captured piece gets the spotlight first: it's the moment people remember.
            foreach (var c in m.Captures)
                list.Add(Make(s, c.Player, c.Piece, ReactionType.Captured, d));
            if (m.Captures.Count > 0) list.Add(Make(s, m.Player, m.Piece, ReactionType.Capturer, d));
            if (m.PlayerFinished) list.Add(Make(s, m.Player, m.Piece, ReactionType.Finished, d * 1.3f));
            else if (m.ReachedHome) list.Add(Make(s, m.Player, m.Piece, ReactionType.ReachedHome, d));
            else if (m.Entered && level == ReactionLevel.Full && m.Captures.Count == 0)
                list.Add(Make(s, m.Player, m.Piece, ReactionType.EnteredBoard, d * 0.7f));

            // Short keeps only the single most important moment.
            if (level == ReactionLevel.Short && list.Count > 1) list.RemoveRange(1, list.Count - 1);
            return list;
        }

        public static List<Reaction> ForRoll(MatchState s, RollOutcome r, ReactionLevel level)
        {
            var list = new List<Reaction>();
            if (level != ReactionLevel.Full) return list;
            var p = s.Players[r.Player];
            int piece = LeadPiece(p);
            if (r.ThreeSixes) list.Add(Make(s, r.Player, piece, ReactionType.ThreeSixes, Duration(level)));
            else if (r.Value == 6) list.Add(Make(s, r.Player, piece, ReactionType.RolledSix, Duration(level) * 0.7f));
            return list;
        }

        /// <summary>The piece that speaks for the player: the furthest one still playing, or the first.</summary>
        public static int LeadPiece(PlayerState p)
        {
            int best = 0, bestD = -1;
            for (int k = 0; k < Board.PiecesPerPlayer; k++)
            {
                int pos = p.Pieces[k];
                if (pos >= Board.Home) continue;
                int d = Board.Distance(pos);
                if (d > bestD) { bestD = d; best = k; }
            }
            return best;
        }

        static Reaction Make(MatchState s, int player, int piece, ReactionType t, float seconds)
        {
            string ch = s.Players[player].Characters != null && piece < s.Players[player].Characters.Length ? s.Players[player].Characters[piece] : "";
            if (string.IsNullOrEmpty(ch)) ch = DefaultCharacter(piece);
            return new Reaction { Player = player, Piece = piece, Type = t, Character = ch, Caption = Caption(ch, t), Seconds = seconds };
        }

        public static string DefaultCharacter(int piece)
        {
            switch (piece % 4)
            {
                case 0: return "dadaji";
                case 1: return "papa";
                case 2: return "mummy";
                default: return "little-one";
            }
        }

        public static string CharacterName(string id)
        {
            switch (id)
            {
                case "dadaji": return "Dadaji";
                case "papa": return "Papa";
                case "mummy": return "Mummy";
                case "little-one": return "Little One";
                default: return "";
            }
        }

        /// <summary>What the character says, shown as a caption so sound is never the only cue.</summary>
        public static string Caption(string character, ReactionType t)
        {
            switch (character)
            {
                case "dadaji":
                    switch (t)
                    {
                        case ReactionType.Captured: return "Arre! Back to the start, then.";
                        case ReactionType.Capturer: return "Ho ho! Experience counts.";
                        case ReactionType.ReachedHome: return "Shabash!";
                        case ReactionType.Finished: return "Shabash! All home.";
                        case ReactionType.RolledSix: return "Chhakka!";
                        case ReactionType.EnteredBoard: return "Chalo, let's walk.";
                        default: return "Hmm. Patience.";
                    }
                case "papa":
                    switch (t)
                    {
                        case ReactionType.Captured: return "Okay, okay. Rescheduling.";
                        case ReactionType.Capturer: return "Deal closed!";
                        case ReactionType.ReachedHome: return "Right on schedule.";
                        case ReactionType.Finished: return "Target achieved!";
                        case ReactionType.RolledSix: return "Six! Bonus approved.";
                        case ReactionType.EnteredBoard: return "Let's get moving.";
                        default: return "Three sixes? Fair enough.";
                    }
                case "mummy":
                    switch (t)
                    {
                        case ReactionType.Captured: return "Achha? We'll see about that!";
                        case ReactionType.Capturer: return "Sorry, beta!";
                        case ReactionType.ReachedHome: return "Ghar aa gayi!";
                        case ReactionType.Finished: return "Everyone's home!";
                        case ReactionType.RolledSix: return "Six! Perfect.";
                        case ReactionType.EnteredBoard: return "Chalo!";
                        default: return "Too many sixes!";
                    }
                default: // the Little One
                    switch (t)
                    {
                        case ReactionType.Captured: return "Uh-oh!";
                        case ReactionType.Capturer: return "Hee hee!";
                        case ReactionType.ReachedHome: return "Yay!";
                        case ReactionType.Finished: return "Yaaay!";
                        case ReactionType.RolledSix: return "Ooh, six!";
                        case ReactionType.EnteredBoard: return "Wheee!";
                        default: return "Hmph.";
                    }
            }
        }
    }
}
