using GharGharLudo.Core;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// Paints the board top (cells, bases, lanes, stars, centre) into one texture from the same Board map the rules use.
    /// The 3D board lays this on its wooden slab and adds raised pieces on top.
    /// Texture row 0 is the bottom edge of the board (grid row 15).
    /// </summary>
    public static class BoardPainter
    {
        enum Kind : byte { Gap, Track, Start, Lane, Base, Centre }

        static Kind[,] _kind;
        static int[,] _owner;
        static bool[,] _star;

        static void BuildMap()
        {
            if (_kind != null) return;
            _kind = new Kind[15, 15];
            _owner = new int[15, 15];
            _star = new bool[15, 15];
            for (int x = 0; x < 15; x++)
                for (int y = 0; y < 15; y++)
                {
                    _kind[x, y] = Kind.Gap;
                    _owner[x, y] = -1;
                    if ((x < 6 || x > 8) && (y < 6 || y > 8))
                    {
                        _kind[x, y] = Kind.Base;
                        _owner[x, y] = x < 6 ? (y < 6 ? 0 : 3) : (y < 6 ? 1 : 2);
                    }
                    else if (x >= 6 && x <= 8 && y >= 6 && y <= 8) _kind[x, y] = Kind.Centre;
                }
            for (int i = 0; i < Board.TrackLength; i++)
            {
                var p = Board.TrackPoint(i);
                int x = (int)p.X, y = (int)p.Y;
                _kind[x, y] = Board.IsStartCell(i) ? Kind.Start : Kind.Track;
                _owner[x, y] = Board.IsStartCell(i) ? i / 13 : -1;
                _star[x, y] = Board.IsStarCell(i);
            }
            for (int c = 0; c < 4; c++)
                for (int k = 0; k < Board.LaneLength; k++)
                {
                    var p = Board.LanePoint((PlayerColor)c, k);
                    _kind[(int)p.X, (int)p.Y] = Kind.Lane;
                    _owner[(int)p.X, (int)p.Y] = c;
                }
        }

        public static Texture2D Paint(int size = 1024)
        {
            BuildMap();
            var px = new Color32[size * size];
            float cellPx = size / 15f;
            float aa = 1.5f / cellPx; // antialias width in cell units
            Color gapCol = Palette.CreamDark, cream = Palette.Cream;
            Color starInk = Color.Lerp(cream, Palette.Gold, 0.85f);

            for (int py = 0; py < size; py++)
            {
                float gy = 15f - (py + 0.5f) / cellPx;
                int cy = Mathf.Clamp((int)gy, 0, 14);
                for (int pxl = 0; pxl < size; pxl++)
                {
                    float gx = (pxl + 0.5f) / cellPx;
                    int cx = Mathf.Clamp((int)gx, 0, 14);
                    Color col = gapCol;
                    var kind = _kind[cx, cy];
                    float fx = gx - cx - 0.5f, fy = gy - cy - 0.5f; // -0.5..0.5 inside the cell
                    float inset = Mathf.Max(Mathf.Abs(fx), Mathf.Abs(fy)) - 0.465f; // <0 inside the tile
                    float tile = Mathf.Clamp01(0.5f - inset / aa);
                    switch (kind)
                    {
                        case Kind.Track:
                        case Kind.Start:
                        case Kind.Lane:
                        {
                            Color fill = kind == Kind.Track ? cream : Palette.Player((PlayerColor)_owner[cx, cy]);
                            if (kind == Kind.Track && _star[cx, cy])
                            {
                                float s = StarSdf(fx / 0.36f, -fy / 0.36f) * 0.36f;
                                fill = Color.Lerp(fill, starInk, Mathf.Clamp01(0.5f - s / aa));
                            }
                            col = Color.Lerp(gapCol, fill, tile);
                            break;
                        }
                        case Kind.Base:
                            col = BaseColor(gx, gy, _owner[cx, cy], aa);
                            break;
                        case Kind.Centre:
                        {
                            float u = gx - 7.5f, v = gy - 7.5f;
                            int owner = Mathf.Abs(u) >= Mathf.Abs(v) ? (u < 0 ? 0 : 2) : (v < 0 ? 1 : 3);
                            col = Palette.Player((PlayerColor)owner);
                            float seam = Mathf.Abs(Mathf.Abs(u) - Mathf.Abs(v));
                            col = Color.Lerp(cream, col, Mathf.Clamp01(seam / 0.05f));
                            break;
                        }
                    }
                    px[py * size + pxl] = col;
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        static Color BaseColor(float gx, float gy, int owner, float aa)
        {
            var c = (PlayerColor)owner;
            var centre = Board.BaseCentre(c);
            float dx = gx - (float)centre.X, dy = gy - (float)centre.Y;
            Color col = Palette.Player(c);
            // Rounded cream yard.
            float r = 0.6f;
            float qx = Mathf.Abs(dx) - (2.1f - r), qy = Mathf.Abs(dy) - (2.1f - r);
            float yard = Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
            col = Color.Lerp(col, Palette.Cream, Mathf.Clamp01(0.5f - yard / aa));
            // Four slots.
            for (int k = 0; k < 4; k++)
            {
                var s = Board.BaseSlot(c, k);
                float d = Mathf.Sqrt((gx - (float)s.X) * (gx - (float)s.X) + (gy - (float)s.Y) * (gy - (float)s.Y));
                col = Color.Lerp(col, Palette.Player(c), Mathf.Clamp01(0.5f - (d - 0.62f) / aa));
                col = Color.Lerp(col, Palette.PlayerLight(c), Mathf.Clamp01(0.5f - (d - 0.52f) / aa));
            }
            return col;
        }

        static float StarSdf(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(x, y);
            float seg = Mathf.PI * 2f / 5f;
            float m = Mathf.Abs(Mathf.Repeat(a + seg * 0.5f, seg) - seg * 0.5f) / (seg * 0.5f);
            return r - Mathf.Lerp(0.95f, 0.42f, Mathf.SmoothStep(0f, 1f, m));
        }
    }
}
