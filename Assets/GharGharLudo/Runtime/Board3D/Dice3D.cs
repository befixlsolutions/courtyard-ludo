using System.Collections;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// A real six-faced die on the 3D board. It is thrown into the roller's yard with a simulated tumble (see
    /// Core.DiceTumble) and settles with the value the rules already rolled facing up, so the top face always matches the tray.
    /// </summary>
    public sealed class Dice3D : MonoBehaviour
    {
        const float Size = 0.62f;
        Transform _cube;
        Texture2D _atlas;

        public static Dice3D Create(Transform parent)
        {
            var go = new GameObject("Dice3D");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<Dice3D>();
            d.Build();
            return d;
        }

        void Build()
        {
            // The look chosen on the Dice screen; the plain ivory die if that art is missing.
            _atlas = Art.Tex("dice/" + GameSettings.DiceTheme + "_atlas");
            if (_atlas == null) _atlas = PaintAtlas(384, 256);
            var cube = new GameObject("Die");
            cube.transform.SetParent(transform, false);
            cube.transform.localScale = new Vector3(Size, Size, Size);
            cube.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Die();
            cube.AddComponent<MeshRenderer>().sharedMaterial = Materials3D.Textured(_atlas, 0.55f);
            _cube = cube.transform;
            _cube.localPosition = new Vector3(0, Size * 0.5f, 0);
            gameObject.SetActive(false);
        }

        /// <summary>Rotation that puts <paramref name="value"/> on top, turned by <paramref name="yaw"/> degrees.</summary>
        public static Quaternion RestingRotation(int value, float yaw)
        {
            var toUp = Quaternion.FromToRotation(MeshFactory.DieFaceNormal(value), Vector3.up);
            return Quaternion.AngleAxis(yaw, Vector3.up) * toUp;
        }

        /// <summary>The die's turn in Unity terms, from the simulation.</summary>
        public static Quaternion ToUnity(Core.Quat q) => new Quaternion((float)q.X, (float)q.Y, (float)q.Z, (float)q.W);

        /// <summary>
        /// Throws the die into the roller's yard: a moment shaking "in the hand", then the simulated tumble with its
        /// bounces (a clack on each), coming to rest with the rolled value on top. <paramref name="throwDir"/> is the
        /// direction it travels across the table. Same match, same throw.
        /// </summary>
        public IEnumerator Roll(Vector3 landAt, int value, ulong seed, Vector3 throwDir, bool sound = true)
        {
            gameObject.SetActive(true);
            transform.localPosition = landAt;
            var tumble = Core.DiceTumble.Throw(value, seed);
            throwDir.y = 0;
            var yaw = Quaternion.FromToRotation(Vector3.right, throwDir.sqrMagnitude > 0.001f ? throwDir.normalized : Vector3.right);
            if (GameSettings.ReducedMotion)
            {
                Place(tumble, tumble.Duration, yaw);
                yield return new WaitForSeconds(0.15f);
                yield break;
            }
            // Anticipation: held above the table, shaking.
            float hold = 0.16f;
            Place(tumble, 0, yaw);
            var p0 = _cube.localPosition; var r0 = _cube.localRotation;
            for (float t = 0f; t < hold; t += Time.deltaTime)
            {
                _cube.localPosition = p0 + new Vector3(Mathf.Sin(t * 70f), Mathf.Abs(Mathf.Sin(t * 53f)), Mathf.Cos(t * 61f)) * 0.05f;
                _cube.localRotation = r0 * Quaternion.Euler(Mathf.Sin(t * 47f) * 14f, 0, Mathf.Cos(t * 39f) * 14f);
                yield return null;
            }
            int hit = 0;
            for (float t = 0f; t < tumble.Duration; t += Time.deltaTime)
            {
                Place(tumble, t, yaw);
                while (hit < tumble.HitTimes.Count && tumble.HitTimes[hit] <= t)
                {
                    if (sound) SoundBank.DiceHit((float)tumble.HitStrengths[hit]);
                    hit++;
                }
                yield return null;
            }
            Place(tumble, tumble.Duration, yaw);
            if (sound) SoundBank.Fx(Sfx.DiceSettle, 0.6f);
        }

        void Place(Core.DiceTumble tumble, double t, Quaternion yaw)
        {
            tumble.Sample(t, out var p, out var q);
            _cube.localPosition = yaw * new Vector3((float)p.X, (float)p.Y, (float)p.Z) * Size;
            _cube.localRotation = yaw * ToUnity(q);
        }

        static readonly Vector2[] Pips =
        {
            new Vector2(0.27f, 0.73f), new Vector2(0.73f, 0.73f),
            new Vector2(0.27f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.73f, 0.5f),
            new Vector2(0.27f, 0.27f), new Vector2(0.73f, 0.27f),
        };

        static readonly int[][] Faces =
        {
            new int[0], new[] { 3 }, new[] { 1, 5 }, new[] { 1, 3, 5 }, new[] { 0, 1, 5, 6 }, new[] { 0, 1, 3, 5, 6 }, new[] { 0, 1, 2, 4, 5, 6 },
        };

        /// <summary>3 x 2 atlas of ivory faces with pips; the 1 has a larger red pip.</summary>
        static Texture2D PaintAtlas(int w, int h)
        {
            var px = new Color32[w * h];
            int tw = w / 3, th = h / 2;
            Color ivory = Palette.Cream, ink = Palette.Ink, red = Palette.Coral, edge = Palette.CreamDark;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int tx = x / tw, ty = y / th;
                    int value = ty * 3 + tx + 1;
                    float u = (x - tx * tw + 0.5f) / tw, v = (y - ty * th + 0.5f) / th;
                    float border = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                    Color c = Color.Lerp(edge, ivory, Mathf.Clamp01(border / 0.08f));
                    foreach (int i in Faces[value])
                    {
                        bool big = value == 1;
                        float r = big ? 0.16f : 0.085f;
                        float d = Mathf.Sqrt((u - Pips[i].x) * (u - Pips[i].x) + (v - Pips[i].y) * (v - Pips[i].y));
                        c = Color.Lerp(c, big ? red : ink, Mathf.Clamp01((r - d) / 0.01f + 0.5f));
                    }
                    px[y * w + x] = c;
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }
    }
}
