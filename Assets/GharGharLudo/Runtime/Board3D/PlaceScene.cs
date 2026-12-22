using System;
using System.Collections.Generic;
using GharGharLudo.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GharGharLudo
{
    /// <summary>
    /// Builds a baked place (Haveli Garden, Monsoon Village) in the 3D board's world: its meshes from scene.bytes and its four baked
    /// pictures, shown with an unlit material so the light baked in Blender shows exactly as baked. No light baking is
    /// needed in Unity. The file is written by tools/haveli/bake_place.py; its layout is described there.
    /// </summary>
    public static class PlaceScene
    {
        /// <summary>The atlas pictures, in the order scene.bytes numbers them (the file is read by Core's BakedScene).</summary>
        public static readonly string[] Atlases = { "board", "buildings", "garden", "ground" };

        /// <summary>Builds the place under <paramref name="parent"/>. Returns false if its files are missing.</summary>
        public static bool Build(Transform parent, PlaceLook look)
        {
            if (string.IsNullOrEmpty(look.Scene)) return false;
            var file = Resources.Load<TextAsset>("CourtyardArt/" + look.Scene);
            if (file == null) { Debug.LogWarning("[Courtyard Ludo] Place scene missing: " + look.Scene); return false; }
            BakedScene scene;
            try { scene = BakedScene.Read(file.bytes); }
            catch (Exception e) { Debug.LogWarning("[Courtyard Ludo] Place scene unreadable: " + e.Message); return false; }
            string dir = look.Scene.Substring(0, look.Scene.LastIndexOf('/') + 1);
            var mats = new Material[Atlases.Length];
            for (int i = 0; i < Atlases.Length; i++)
            {
                var tex = Art.Tex(dir + Atlases[i]);
                mats[i] = tex != null ? Materials3D.Baked(tex) : Materials3D.Lit(new Color(0.8f, 0.75f, 0.65f), 0.2f);
            }
            var root = new GameObject("Place").transform;
            root.SetParent(parent, false);
            foreach (var p in scene.Parts)
            {
                int vc = p.VertexCount;
                var verts = new Vector3[vc];
                var uvs = new Vector2[vc];
                for (int i = 0; i < vc; i++)
                {
                    verts[i] = new Vector3(p.Positions[i * 3], p.Positions[i * 3 + 1], p.Positions[i * 3 + 2]);
                    uvs[i] = new Vector2(p.Uvs[i * 2], p.Uvs[i * 2 + 1]);
                }
                var mesh = new Mesh { name = p.Name };
                if (vc > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = p.Indices;
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                var go = new GameObject(p.Name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats[Mathf.Clamp(p.Atlas, 0, mats.Length - 1)];
                mr.shadowCastingMode = ShadowCastingMode.Off;   // its shadows are in the pictures already
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
            }
            AddEffects(root, look);
            return true;
        }

        static void AddEffects(Transform root, PlaceLook look)
        {
            foreach (var fx in look.Fx)
            {
                var f = fx.Split(' ');
                int n = f.Length > 1 && int.TryParse(f[1], out int k) ? k : 6;
                switch (f[0])
                {
                    case "butterflies": Butterflies.Create(root, n); break;
                    case "petals": Petals.Create(root, n); break;
                    case "fountains": foreach (var at in look.Fountains) FountainSpray.Create(root, at); break;
                    case "rain":
                        MonsoonRain.Create(root, n, look.RainInner, look.RainOuter, look.RainAlpha); break;
                    case "ripples": PuddleRipples.Create(root, look.Puddles); break;
                    case "boat":
                        if (look.BoatPath.Count >= 2)
                            PaperBoat.Create(root, look.BoatPath[0], look.BoatPath[1], look.BoatGap.x, look.BoatGap.y);
                        break;
                }
            }
        }
    }

    /// <summary>A few butterflies wandering over the garden beds on slow loops, wings flapping. Purely decorative.</summary>
    public sealed class Butterflies : MonoBehaviour
    {
        sealed class Fly { public Transform T, L, R; public Vector3 Centre; public float Radius, Speed, Phase, Height; }
        readonly List<Fly> _flies = new List<Fly>();

        public static Butterflies Create(Transform parent, int count)
        {
            var go = new GameObject("Butterflies");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<Butterflies>();
            var rnd = new System.Random(5);
            Color[] colors = { new Color(1f, 0.62f, 0.15f), new Color(0.98f, 0.92f, 0.4f), new Color(0.95f, 0.5f, 0.7f), new Color(0.55f, 0.75f, 1f) };
            for (int i = 0; i < count; i++)
            {
                // Over the flower beds along the plaza's sides (radius 11 to 13).
                float a = (float)(rnd.NextDouble() * Math.PI * 2);
                float r = 11.2f + (float)rnd.NextDouble() * 2.2f;
                var fly = new Fly
                {
                    Centre = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r),
                    Radius = 0.8f + (float)rnd.NextDouble() * 1.2f,
                    Speed = 0.6f + (float)rnd.NextDouble() * 0.5f,
                    Phase = (float)rnd.NextDouble() * 10f,
                    Height = -0.2f + (float)rnd.NextDouble() * 0.5f,
                };
                fly.T = new GameObject("Butterfly").transform;
                fly.T.SetParent(go.transform, false);
                var mat = Materials3D.Unlit(colors[i % colors.Length]);
                fly.L = Wing(fly.T, mat, -1); fly.R = Wing(fly.T, mat, 1);
                b._flies.Add(fly);
            }
            return b;
        }

        static Transform Wing(Transform parent, Material mat, int side)
        {
            var pivot = new GameObject("Wing").transform;
            pivot.SetParent(parent, false);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var col = q.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            q.transform.SetParent(pivot, false);
            q.transform.localPosition = new Vector3(side * 0.09f, 0, 0);
            q.transform.localRotation = Quaternion.Euler(90, 0, 0);
            q.transform.localScale = new Vector3(0.18f, 0.14f, 1f);
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return pivot;
        }

        void Update()
        {
            float t = Time.time;
            foreach (var f in _flies)
            {
                float a = t * f.Speed + f.Phase;
                var p = f.Centre + new Vector3(Mathf.Cos(a) * f.Radius, f.Height + 0.25f * Mathf.Sin(a * 2.3f), Mathf.Sin(a * 1.3f) * f.Radius);
                var v = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a * 1.3f) * 1.3f);
                f.T.localPosition = p;
                if (v.sqrMagnitude > 1e-4f) f.T.localRotation = Quaternion.LookRotation(v);
                float flap = GameSettings.ReducedMotion ? 20f : 55f * Mathf.Sin(t * 22f + f.Phase);
                f.L.localRotation = Quaternion.Euler(0, 0, flap);
                f.R.localRotation = Quaternion.Euler(0, 0, -flap);
            }
        }
    }

    /// <summary>Marigold petals drifting down across the plaza on the breeze and starting again upwind.</summary>
    public sealed class Petals : MonoBehaviour
    {
        readonly List<Transform> _petals = new List<Transform>();
        readonly List<Vector3> _spin = new List<Vector3>();

        public static Petals Create(Transform parent, int count)
        {
            var go = new GameObject("Petals");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Petals>();
            var rnd = new System.Random(9);
            var mats = new[] { Materials3D.Unlit(new Color(1f, 0.6f, 0.1f)), Materials3D.Unlit(new Color(1f, 0.78f, 0.2f)) };
            for (int i = 0; i < count; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                var col = q.GetComponent<Collider>();
                if (col != null) Destroy(col);
                q.transform.SetParent(go.transform, false);
                q.transform.localScale = new Vector3(0.09f, 0.06f, 1f);
                q.transform.localPosition = new Vector3((float)rnd.NextDouble() * 24f - 12f, 1f + (float)rnd.NextDouble() * 5f, (float)rnd.NextDouble() * 20f - 10f);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mats[i % 2];
                mr.shadowCastingMode = ShadowCastingMode.Off;
                p._petals.Add(q.transform);
                p._spin.Add(new Vector3((float)rnd.NextDouble() * 200f, (float)rnd.NextDouble() * 160f, 0));
            }
            return p;
        }

        void Update()
        {
            if (GameSettings.ReducedMotion) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < _petals.Count; i++)
            {
                var t = _petals[i];
                var pos = t.localPosition + new Vector3(0.7f, -0.35f, 0.15f) * dt + new Vector3(0, 0.12f * Mathf.Sin(Time.time * 2f + i), 0) * dt;
                if (pos.y < 0.08f || pos.x > 13f) pos = new Vector3(-13f + (i * 1.7f) % 6f, 3f + (i * 0.9f) % 4f, -9f + (i * 3.1f) % 18f);
                t.localPosition = pos;
                t.localRotation = Quaternion.Euler(_spin[i] * Time.time * 0.02f + new Vector3(60, 0, 0));
            }
        }
    }

    /// <summary>A small fountain jet: a few droplets thrown up and falling back into the basin.</summary>
    public sealed class FountainSpray : MonoBehaviour
    {
        readonly List<Transform> _drops = new List<Transform>();

        public static FountainSpray Create(Transform parent, Vector3 at)
        {
            var go = new GameObject("Fountain");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var f = go.AddComponent<FountainSpray>();
            var mat = Materials3D.Unlit(new Color(0.82f, 0.93f, 1f));
            for (int i = 0; i < 10; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var col = s.GetComponent<Collider>();
                if (col != null) Destroy(col);
                s.transform.SetParent(go.transform, false);
                s.transform.localScale = Vector3.one * 0.06f;
                var mr = s.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                f._drops.Add(s.transform);
            }
            return f;
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < _drops.Count; i++)
            {
                float life = 0.9f, k = ((t + i * life / _drops.Count) % life) / life;
                float a = i * 2.4f;
                float r = 0.32f * k;
                float h = 0.75f * 4f * k * (1f - k);
                _drops[i].localPosition = new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
            }
        }
    }
}
