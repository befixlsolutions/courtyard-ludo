using System.Collections.Generic;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// Courtyard Ludo's painted art pieces (buttons, cards, the board, pieces, dice, portraits, effects).
    /// They live under Resources/CourtyardArt as plain PNGs and are turned into sprites here, with 9-slice borders
    /// from the table below, so they work whatever import type Unity gave them. If a piece is missing the UI falls
    /// back to the shapes drawn in code (Sprites.cs), so the game still runs.
    /// </summary>
    public static class Art
    {
        const string Root = "CourtyardArt/";

        /// <summary>9-slice borders in pixels: left, bottom, right, top.</summary>
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "ui/btn_saffron", new Vector4(76, 92, 76, 66) },
            { "ui/btn_green", new Vector4(76, 92, 76, 66) },
            { "ui/btn_stone", new Vector4(76, 92, 76, 66) },
            { "ui/btn_maroon", new Vector4(76, 92, 76, 66) },
            { "ui/btn_blue", new Vector4(76, 92, 76, 66) },
            { "ui/card", new Vector4(60, 64, 60, 60) },
            { "ui/card_ivory", new Vector4(74, 78, 74, 70) },
            { "ui/tile", new Vector4(40, 40, 40, 40) },
            { "ui/tile_sel", new Vector4(40, 40, 40, 40) },
            { "ui/track", new Vector4(50, 50, 50, 50) },
            { "ui/plate", new Vector4(30, 30, 30, 30) },
            { "ui/plate_glow", new Vector4(34, 34, 34, 34) },
            { "ui/bubble", new Vector4(44, 44, 44, 44) },
            { "ui/ribbon", new Vector4(110, 40, 110, 40) },
        };

        /// <summary>The 2D board picture includes its teak frame; this is the frame's width as a fraction of the playfield.</summary>
        public const float Board2DFrame = 0.035f;

        /// <summary>Glossy buttons are drawn with a shadow and a thicker lower edge; labels sit this far above centre.</summary>
        public const float ButtonLabelLift = 10f;

        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        static Font _display, _body;
        static bool _fontsTried;

        public static Texture2D Tex(string path)
        {
            if (_textures.TryGetValue(path, out var t)) return t;
            t = Resources.Load<Texture2D>(Root + path);
            if (t != null) t.wrapMode = TextureWrapMode.Clamp;
            _textures[path] = t;
            return t;
        }

        /// <summary>A sprite for an art piece, or null when the piece isn't in the project.</summary>
        public static Sprite Get(string path)
        {
            if (_sprites.TryGetValue(path, out var s)) return s;
            var t = Tex(path);
            if (t != null)
            {
                var border = Borders.TryGetValue(path, out var b) ? b : new Vector4(0, 0, 0, 0);
                s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
                s.name = path;
            }
            _sprites[path] = s;
            return s;
        }

        public static bool Has(string path) => Get(path) != null;
        public static bool IsSliced(string path) => Borders.ContainsKey(path);

        /// <summary>Baloo 2 ExtraBold for titles and buttons, SemiBold for body text (SIL Open Font License, see fonts/OFL.txt).</summary>
        public static Font Display { get { LoadFonts(); return _display; } }
        public static Font Body { get { LoadFonts(); return _body; } }

        static void LoadFonts()
        {
            if (_fontsTried) return;
            _fontsTried = true;
            _display = Resources.Load<Font>(Root + "fonts/Baloo2-ExtraBold");
            _body = Resources.Load<Font>(Root + "fonts/Baloo2-SemiBold");
        }

        public static readonly string[] DiceThemes = { "brass", "wood", "rangoli", "diya" };
        public static readonly string[] DiceNames = { "Brass", "Sheesham", "Rangoli", "Diya" };
        public static readonly string[] DiceLines =
        {
            "Polished pital with ruby enamel pips",
            "Carved wood with ivory and brass inlay",
            "Hand-painted rangoli on every face",
            "Terracotta with glowing gold pips",
        };

        /// <summary>Portrait art name for a character id ("dadaji", "papa", "mummy", "little-one").</summary>
        public static string Portrait(string id, bool caught = false)
        {
            if (id == "little-one") return "chars/little";
            if (id == "dadaji" && caught) return "chars/dadaji_caught";
            return "chars/" + id;
        }
    }
}
