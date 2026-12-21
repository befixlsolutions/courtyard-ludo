using System;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>The token glyphs that tell colours apart without colour (blueprint 6.6).</summary>
    public enum Glyph { Dot = 0, Triangle = 1, Square = 2, Diamond = 3 }

    /// <summary>Every sprite is drawn in code from signed-distance shapes, so the project ships no image files.</summary>
    public static class Sprites
    {
        static Sprite _rounded, _roundedSmall, _circle, _ring, _thinRing, _star, _shadow, _arrow;
        static readonly Sprite[] _glyphs = new Sprite[4];

        public static Sprite Rounded => _rounded != null ? _rounded : (_rounded = RoundedRect(64, 22));
        public static Sprite RoundedSmall => _roundedSmall != null ? _roundedSmall : (_roundedSmall = RoundedRect(32, 8));
        public static Sprite Circle => _circle != null ? _circle : (_circle = Disc(128, 0f));
        public static Sprite Ring => _ring != null ? _ring : (_ring = Disc(128, 0.16f));
        public static Sprite ThinRing => _thinRing != null ? _thinRing : (_thinRing = Disc(128, 0.07f));
        public static Sprite Star => _star != null ? _star : (_star = Shape(128, StarSdf));
        public static Sprite Shadow => _shadow != null ? _shadow : (_shadow = SoftDisc(64));
        public static Sprite Arrow => _arrow != null ? _arrow : (_arrow = Shape(96, ArrowSdf));

        public static Glyph GlyphFor(GharGharLudo.Core.PlayerColor c) => (Glyph)(int)c;

        public static Sprite GlyphSprite(Glyph g)
        {
            int i = (int)g;
            if (_glyphs[i] != null) return _glyphs[i];
            Func<float, float, float> sdf;
            switch (g)
            {
                case Glyph.Triangle: sdf = TriangleSdf; break;
                case Glyph.Square: sdf = (x, y) => Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - 0.62f; break;
                case Glyph.Diamond: sdf = (x, y) => (Mathf.Abs(x) + Mathf.Abs(y)) * 0.7071f - 0.58f; break;
                default: sdf = (x, y) => Mathf.Sqrt(x * x + y * y) - 0.6f; break;
            }
            return _glyphs[i] = Shape(96, sdf);
        }

        // ---------------- builders ----------------

        static Texture2D NewTex(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
        }

        /// <summary>White shape from a signed distance in [-1, 1] square coordinates (negative inside).</summary>
        public static Sprite Shape(int size, Func<float, float, float> sdf)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float aa = 2.2f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float d = sdf(u, v);
                    float a = Mathf.Clamp01(0.5f - d / aa);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite Disc(int size, float ringWidth)
        {
            if (ringWidth <= 0f) return Shape(size, (x, y) => Mathf.Sqrt(x * x + y * y) - 0.96f);
            return Shape(size, (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y);
                return Mathf.Max(r - 0.96f, (0.96f - ringWidth) - r);
            });
        }

        static Sprite SoftDisc(int size)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01(1f - r);
                    px[y * size + x] = new Color32(0, 0, 0, (byte)(a * a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Rounded rectangle for 9-slicing: corner radius in texture pixels.</summary>
        public static Sprite RoundedRect(int size, int radius)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float outside = Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0));
                    float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            float b = radius + 1;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static float TriangleSdf(float x, float y)
        {
            // Equilateral triangle pointing up, centred on its centroid.
            const float k = 1.7320508f;
            float r = 0.62f;
            x = Mathf.Abs(x) - r;
            y = y + r / k;
            if (x + k * y > 0f) { float nx = (x - k * y) / 2f, ny = (-k * x - y) / 2f; x = nx; y = ny; }
            x -= Mathf.Clamp(x, -2f * r, 0f);
            return -Mathf.Sqrt(x * x + y * y) * Mathf.Sign(y);
        }

        static float StarSdf(float x, float y)
        {
            // Five-pointed star via polar modulation; good enough at icon sizes.
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(x, y);
            float seg = Mathf.PI * 2f / 5f;
            float m = Mathf.Abs(Mathf.Repeat(a + seg * 0.5f, seg) - seg * 0.5f) / (seg * 0.5f); // 0 at a point, 1 between points
            float radius = Mathf.Lerp(0.92f, 0.40f, Mathf.SmoothStep(0f, 1f, m));
            return r - radius;
        }

        static float ArrowSdf(float x, float y)
        {
            // Arrow pointing right: shaft plus head.
            float shaft = Mathf.Max(Mathf.Abs(y) - 0.16f, Mathf.Max(-0.8f - x, x - 0.15f));
            float head = Mathf.Max(Mathf.Abs(y) * 1.1f + x - 0.75f, -0.05f - x);
            return Mathf.Min(shaft, head);
        }

        /// <summary>The centre square: four triangles in the players' colours meeting in the middle.</summary>
        public static Sprite CentreHome(int size)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size - 0.5f, v = 0.5f - (y + 0.5f) / size; // v up -> grid down
                    // Which triangle: left = Red (lane enters from the left), top = Green, right = Yellow, bottom = Blue.
                    GharGharLudo.Core.PlayerColor c;
                    if (Mathf.Abs(u) >= Mathf.Abs(v)) c = u < 0 ? GharGharLudo.Core.PlayerColor.Red : GharGharLudo.Core.PlayerColor.Yellow;
                    else c = v < 0 ? GharGharLudo.Core.PlayerColor.Green : GharGharLudo.Core.PlayerColor.Blue;
                    Color col = Palette.Player(c);
                    // Thin cream seams along the diagonals.
                    float seam = Mathf.Abs(Mathf.Abs(u) - Mathf.Abs(v));
                    if (seam < 0.012f) col = Color.Lerp(Palette.Cream, col, seam / 0.012f);
                    px[y * size + x] = col;
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
