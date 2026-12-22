using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GharGharLudo
{
    /// <summary>
    /// Light monsoon rain round the courtyard: faint streaks falling over the fields, houses and paths, but never over the
    /// board itself, so pieces, the dice and the move highlights read exactly as they do in fine weather. All streaks are
    /// one mesh and one draw call; their corners are moved on the CPU each frame (a few hundred quads).
    /// Rain zone: outside the plaza square (|x| or |z| beyond <c>inner</c>), and in front of the board (nearest the
    /// camera) only close to the ground, so no streak is drawn across the board on screen.
    /// </summary>
    public sealed class MonsoonRain : MonoBehaviour
    {
        const float Top = 4.2f, Bottom = -0.75f, FrontTop = 0.35f, Speed = 9f, Length = 0.55f, Width = 0.025f;
        Vector3[] _base;          // each streak's x, start height and z
        float[] _phase;
        Vector3[] _verts;
        Mesh _mesh;
        float _intensity = 1f;

        public static MonsoonRain Create(Transform parent, int count, float inner, float outer, float alpha)
        {
            var tex = Art.Tex("fx/streak");
            var mat = tex != null ? Materials3D.Transparent(tex, new Color(0.86f, 0.92f, 1f, alpha)) : null;
            if (mat == null) return null;   // no transparent shader on this device: go without rain
            var go = new GameObject("Rain");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<MonsoonRain>();
            var rnd = new System.Random(17);
            var bases = new List<Vector3>();
            while (bases.Count < count)
            {
                float x = (float)(rnd.NextDouble() * 2 - 1) * outer, z = (float)(rnd.NextDouble() * 2 - 1) * outer;
                if (Mathf.Abs(x) < inner && Mathf.Abs(z) < inner) continue;
                bases.Add(new Vector3(x, (float)rnd.NextDouble(), z));
            }
            r._base = bases.ToArray();
            r._phase = new float[count];
            for (int i = 0; i < count; i++) r._phase[i] = (float)rnd.NextDouble();
            r._verts = new Vector3[count * 4];
            var uv = new Vector2[count * 4];
            var tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(0, 1);
                int v = i * 4, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1; tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            r._mesh = new Mesh { name = "Rain" };
            r._mesh.MarkDynamic();
            r._mesh.vertices = r._verts;
            r._mesh.uv = uv;
            r._mesh.triangles = tris;
            r._mesh.bounds = new Bounds(new Vector3(0, 1.7f, 0), new Vector3(outer * 2 + 2, 6f, outer * 2 + 2));
            go.AddComponent<MeshFilter>().sharedMesh = r._mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            r.Update();
            return r;
        }

        void Update()
        {
            var cam = Camera.main;
            var right = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, Vector3.up) : Vector3.right;
            if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
            right = right.normalized * Width;
            // Reduced motion: the rain slows to a drift instead of stopping, so the place still reads as wet.
            float t = Time.time * (GameSettings.ReducedMotion ? 0.15f : 1f);
            var slant = new Vector3(0.08f, 0, 0.04f);
            for (int i = 0; i < _base.Length; i++)
            {
                var b = _base[i];
                bool front = b.z < -9f && Mathf.Abs(b.x) < 11f;   // in front of the board: keep to ground level
                float top = front ? FrontTop : Top, span = top - Bottom;
                float k = (b.y + _phase[i] + t * Speed / span) % 1f;
                float y = top - k * span;
                var head = new Vector3(b.x, y, b.z) + slant * y;
                var tail = head + new Vector3(-0.08f, 1f, -0.04f) * (front ? Length * 0.5f : Length);
                int v = i * 4;
                _verts[v] = head - right; _verts[v + 1] = head + right; _verts[v + 2] = tail + right; _verts[v + 3] = tail - right;
            }
            _mesh.vertices = _verts;
        }
    }

    /// <summary>Rain rings spreading on the puddles: two rings per puddle, each growing and fading on its own beat.</summary>
    public sealed class PuddleRipples : MonoBehaviour
    {
        readonly List<Transform> _rings = new List<Transform>();
        readonly List<float> _radius = new List<float>();
        readonly List<float> _offset = new List<float>();
        readonly List<Renderer> _renderers = new List<Renderer>();
        MaterialPropertyBlock _block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color");

        public static PuddleRipples Create(Transform parent, List<Vector4> puddles)
        {
            var tex = Art.Tex("fx/ring");
            var mat = tex != null ? Materials3D.Transparent(tex, new Color(0.9f, 0.95f, 1f, 0.5f)) : null;
            if (mat == null || puddles.Count == 0) return null;
            var go = new GameObject("Ripples");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<PuddleRipples>();
            p._block = new MaterialPropertyBlock();
            int n = 0;
            foreach (var at in puddles)
            {
                for (int j = 0; j < 2; j++, n++)
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    var col = q.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    q.transform.SetParent(go.transform, false);
                    // Each ring lands at its own spot inside the puddle.
                    float a = n * 2.39f, d = at.w * 0.45f;
                    q.transform.localPosition = new Vector3(at.x + Mathf.Cos(a) * d, at.y + 0.012f, at.z + Mathf.Sin(a) * d * 0.7f);
                    q.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    var mr = q.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    p._rings.Add(q.transform);
                    p._radius.Add(at.w * 0.9f);
                    p._offset.Add((n * 0.37f) % 1f);
                    p._renderers.Add(mr);
                }
            }
            return p;
        }

        void Update()
        {
            float t = Time.time * (GameSettings.ReducedMotion ? 0.3f : 1f);
            for (int i = 0; i < _rings.Count; i++)
            {
                float k = (t * 0.9f + _offset[i]) % 1f;
                float s = Mathf.Lerp(0.08f, _radius[i], k) * 2f;
                _rings[i].localScale = new Vector3(s, s, 1f);
                var c = new Color(0.9f, 0.95f, 1f, 0.55f * (1f - k) * (1f - k));
                _block.SetColor(BaseColor, c);
                _block.SetColor(ColorId, c);
                _renderers[i].SetPropertyBlock(_block);
            }
        }
    }

    /// <summary>A child's paper boat sailing the brick drain in front of the courtyard, slipping under the slab at the
    /// steps and coming out the other side, then starting again. Two triangles' worth of folded paper, one draw call.</summary>
    public sealed class PaperBoat : MonoBehaviour
    {
        Vector3 _from, _to;
        float _gapFrom, _gapTo;
        Transform _boat;

        public static PaperBoat Create(Transform parent, Vector3 from, Vector3 to, float gapFrom, float gapTo)
        {
            var go = new GameObject("PaperBoat");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<PaperBoat>();
            b._from = from; b._to = to; b._gapFrom = gapFrom; b._gapTo = gapTo;
            var boat = new GameObject("Boat");
            boat.transform.SetParent(go.transform, false);
            boat.AddComponent<MeshFilter>().sharedMesh = BoatMesh();
            var mr = boat.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Materials3D.Unlit(new Color(0.95f, 0.94f, 0.88f));
            mr.shadowCastingMode = ShadowCastingMode.Off;
            b._boat = boat.transform;
            return b;
        }

        /// <summary>A folded paper boat about 22 cm long: a hull of two slanted sides and a tall triangular sail.</summary>
        static Mesh BoatMesh()
        {
            float L = 0.11f, l = 0.07f, w = 0.04f, h = 0.035f, sail = 0.09f;
            var v = new[]
            {
                new Vector3(-L, h, 0), new Vector3(L, h, 0), new Vector3(l, 0, 0), new Vector3(-l, 0, 0),      // keel line
                new Vector3(-L, h, -w), new Vector3(L, h, -w), new Vector3(-L, h, w), new Vector3(L, h, w),     // gunwales
                new Vector3(-0.045f, h, 0), new Vector3(0.045f, h, 0), new Vector3(0, h + sail, 0),             // sail
            };
            int[] t =
            {
                3, 2, 5, 3, 5, 4, 2, 3, 6, 2, 6, 7,     // hull sides
                3, 4, 6, 2, 7, 5,                       // bow and stern
                8, 10, 9,                               // sail
            };
            // Paper has two sides: add every triangle again wound the other way, so no face is culled.
            var both = new int[t.Length * 2];
            for (int i = 0; i < t.Length; i += 3)
            {
                both[i] = t[i]; both[i + 1] = t[i + 1]; both[i + 2] = t[i + 2];
                both[t.Length + i] = t[i]; both[t.Length + i + 1] = t[i + 2]; both[t.Length + i + 2] = t[i + 1];
            }
            var m = new Mesh { name = "PaperBoat", vertices = v, triangles = both };
            return m;
        }

        void Update()
        {
            float t = Time.time * (GameSettings.ReducedMotion ? 0.4f : 1f);
            float run = (_to - _from).magnitude;
            float k = (t * 0.35f / run * 2f) % 1f;          // about 0.35 m/s along the drain
            var p = Vector3.Lerp(_from, _to, k);
            float along = p.x;
            bool hidden = along > _gapFrom && along < _gapTo;  // under the slab at the steps
            _boat.gameObject.SetActive(!hidden);
            p.y += 0.008f * Mathf.Sin(t * 3.1f);
            _boat.localPosition = p;
            _boat.localRotation = Quaternion.Euler(4f * Mathf.Sin(t * 2.3f), 6f * Mathf.Sin(t * 0.7f), 5f * Mathf.Sin(t * 1.7f));
        }
    }
}
