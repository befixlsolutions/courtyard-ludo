using GharGharLudo.Core;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>Design tokens for Courtyard Ludo (blueprint section 6.2, retuned for the festive redesign).</summary>
    public static class Palette
    {
        static Color Hex(uint rgb) => new Color(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f);

        // Courtyard Ludo's festive palette: deep maroon room, teak and brass, ivory, marigold. The old names stay so
        // every screen picks up the new look; Navy* are now the maroon shades.
        public static readonly Color Navy = Hex(0x2A0A14);        // deep maroon background
        public static readonly Color NavyLight = Hex(0x4B1826);   // raised maroon panel
        public static readonly Color NavyPanel = Hex(0x5C1E30);   // maroon control
        public static readonly Color Cream = Hex(0xFFF6E2);       // ivory
        public static readonly Color CreamDark = Hex(0xEEDDBB);
        public static readonly Color Gold = Hex(0xFFB21E);        // marigold
        public static readonly Color Coral = Hex(0xE66D61);
        public static readonly Color Ink = Hex(0x2B1408);         // dark brown text on ivory
        public static readonly Color Wood = Hex(0x6B3A1C);        // teak
        public static readonly Color WoodDark = Hex(0x3E200F);
        public static readonly Color Brass = Hex(0xC8923A);
        public static readonly Color BrassLight = Hex(0xF5D58A);
        public static readonly Color Saffron = Hex(0xF28C1B);
        public static readonly Color Maroon = Hex(0x5C1428);
        public static readonly Color Muted = new Color(0.96f, 0.84f, 0.54f, 0.9f); // soft brass for secondary text

        public static readonly Color Ruby = Hex(0xD63447);
        public static readonly Color Forest = Hex(0x1E9A6E);
        public static readonly Color Amber = Hex(0xF4B315);
        public static readonly Color Azure = Hex(0x2F6FD6);

        public static Color Player(PlayerColor c)
        {
            switch (c)
            {
                case PlayerColor.Red: return Ruby;
                case PlayerColor.Green: return Forest;
                case PlayerColor.Yellow: return Amber;
                default: return Azure;
            }
        }

        /// <summary>A lighter tint of the player colour for base courtyards and lanes.</summary>
        public static Color PlayerLight(PlayerColor c) => Color.Lerp(Player(c), Color.white, 0.55f);

        public static Color PlayerDark(PlayerColor c) => Color.Lerp(Player(c), Color.black, 0.35f);

        /// <summary>Text that reads on top of the player colour.</summary>
        public static Color OnPlayer(PlayerColor c) => c == PlayerColor.Yellow ? Ink : Color.white;
    }
}
