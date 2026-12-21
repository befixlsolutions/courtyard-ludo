using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// The 3D board's themes: the table, the board's wood and trim, its painted top, the light, and the things around it.
    /// Each theme is a small text file under Resources/CourtyardArt/themes (written by tools/themes.py, which the Blender
    /// previews read too), so the previews show exactly what the game builds.
    /// </summary>
    public sealed class BoardTheme
    {
        public string Id, Name = "", Sub = "";
        public Vector3 SunEuler = new Vector3(52f, -35f, 0f);
        public Color SunColor = new Color(1f, 0.95f, 0.86f);
        public float SunIntensity = 1.1f;
        public Color Ambient = new Color(0.52f, 0.48f, 0.44f), Background = new Color(0.39f, 0.2f, 0.14f);
        public Color Table = new Color(0.23f, 0.11f, 0.06f), Body = Palette.Wood, Inlay = Palette.WoodDark, Trim = new Color(0.78f, 0.6f, 0.3f);
        public float TableSmooth = 0.3f, BodySmooth = 0.3f, InlaySmooth = 0.3f, TrimSmooth = 0.3f;
        public string TableTexture, Top = "board/top3d";
        public float TableTiles = 1f;
        public bool Rain, Twinkle;
        public readonly List<Prop> Props = new List<Prop>();
        public readonly List<LampInfo> Lights = new List<LampInfo>();
        public readonly List<Decal> Decals = new List<Decal>();

        public sealed class Prop
        {
            public PrimitiveType Kind;
            public Vector3 Pos, Scale, Euler;
            public Color Color;
            public float Smooth, Emit;
            public string Tag = "";
        }

        public sealed class LampInfo
        {
            public Vector3 Pos;
            public Color Color;
            public float Intensity, Range;
            public bool Flicker;
        }

        public sealed class Decal
        {
            public Vector3 Pos;
            public float SizeX, SizeZ, Yaw;
            public string Texture;
        }

        /// <summary>The themes in the order the setup screen shows them.</summary>
        public static readonly string[] Ids = { "courtyard", "diwali", "palace", "monsoon", "living" };

        public static string DisplayName(string id)
        {
            switch (id)
            {
                case "diwali": return "Diwali Night";
                case "palace": return "Royal Palace";
                case "monsoon": return "Monsoon Garden";
                case "living": return "Living Room";
                default: return "Courtyard Day";
            }
        }

        static readonly Dictionary<string, BoardTheme> Cache = new Dictionary<string, BoardTheme>();

        /// <summary>Loads a theme; an unknown or missing one falls back to the courtyard, and null only if no theme file exists.</summary>
        public static BoardTheme Load(string id)
        {
            if (string.IsNullOrEmpty(id)) id = "courtyard";
            if (Cache.TryGetValue(id, out var cached)) return cached;
            var text = Resources.Load<TextAsset>("CourtyardArt/themes/" + id);
            if (text == null) return id == "courtyard" ? null : Load("courtyard");
            var t = Parse(id, text.text);
            Cache[id] = t;
            return t;
        }

        static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        static Color C(string[] f, int i) => new Color(F(f[i]), F(f[i + 1]), F(f[i + 2]));
        static Vector3 V(string[] f, int i) => new Vector3(F(f[i]), F(f[i + 1]), F(f[i + 2]));

        public static BoardTheme Parse(string id, string text)
        {
            var t = new BoardTheme { Id = id };
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var f = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                try
                {
                    switch (f[0])
                    {
                        case "name": t.Name = line.Substring(5).Trim(); break;
                        case "sub": t.Sub = line.Substring(4).Trim(); break;
                        case "sun": t.SunEuler = new Vector3(F(f[1]), F(f[2]), 0); t.SunColor = C(f, 3); t.SunIntensity = F(f[6]); break;
                        case "ambient": t.Ambient = C(f, 1); break;
                        case "bg": t.Background = C(f, 1); break;
                        case "table":
                            t.Table = C(f, 1); t.TableSmooth = F(f[4]);
                            if (f.Length > 6) { t.TableTexture = f[5]; t.TableTiles = F(f[6]); }
                            break;
                        case "body": t.Body = C(f, 1); t.BodySmooth = F(f[4]); break;
                        case "inlay": t.Inlay = C(f, 1); t.InlaySmooth = F(f[4]); break;
                        case "trim": t.Trim = C(f, 1); t.TrimSmooth = F(f[4]); break;
                        case "top": t.Top = f[1]; break;
                        case "p":
                            t.Props.Add(new Prop
                            {
                                Kind = Kind(f[1]), Pos = V(f, 2), Scale = V(f, 5), Euler = V(f, 8), Color = C(f, 11),
                                Smooth = F(f[14]), Emit = f.Length > 15 ? F(f[15]) : 0f, Tag = f.Length > 16 ? f[16] : "",
                            });
                            break;
                        case "light":
                            t.Lights.Add(new LampInfo { Pos = V(f, 1), Color = C(f, 4), Intensity = F(f[7]), Range = F(f[8]), Flicker = f.Length > 9 && f[9] == "flicker" });
                            break;
                        case "quad":
                            t.Decals.Add(new Decal { Pos = V(f, 1), SizeX = F(f[4]), SizeZ = F(f[5]), Yaw = F(f[6]), Texture = f[7] });
                            break;
                        case "fx":
                            if (f[1] == "rain") t.Rain = true;
                            if (f[1] == "twinkle") t.Twinkle = true;
                            break;
                    }
                }
                catch (Exception e) { Debug.LogWarning("Theme " + id + ": skipped a line (" + e.Message + "): " + line); }
            }
            return t;
        }

        static PrimitiveType Kind(string k)
        {
            switch (k)
            {
                case "sphere": return PrimitiveType.Sphere;
                case "cylinder": return PrimitiveType.Cylinder;
                case "capsule": return PrimitiveType.Capsule;
                default: return PrimitiveType.Cube;
            }
        }
    }

    /// <summary>Flickers a diya's light a little, like a real flame.</summary>
    public sealed class FlameFlicker : MonoBehaviour
    {
        public Light Lamp;
        public float Base = 2f;
        float _seed;

        void Start() { _seed = transform.position.x * 3.1f + transform.position.z * 1.7f; }

        void Update()
        {
            if (Lamp == null || GameSettings.ReducedMotion) return;
            float t = Time.time * 9f + _seed;
            Lamp.intensity = Base * (0.86f + 0.08f * Mathf.Sin(t) + 0.06f * Mathf.Sin(t * 2.7f + 1.3f));
        }
    }

    /// <summary>Fairy lights that brighten and dim one after another.</summary>
    public sealed class Twinkle : MonoBehaviour
    {
        public readonly List<Material> Bulbs = new List<Material>();
        public readonly List<Color> Colors = new List<Color>();

        void Update()
        {
            if (GameSettings.ReducedMotion) return;
            for (int i = 0; i < Bulbs.Count; i++)
            {
                float k = 1.2f + 1.8f * (0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f + i * 0.9f));
                if (Bulbs[i].HasProperty("_EmissionColor")) Bulbs[i].SetColor("_EmissionColor", Colors[i] * k);
            }
        }
    }

    /// <summary>Light monsoon rain over the table: thin streaks falling and starting again at the top.</summary>
    public sealed class RainFx : MonoBehaviour
    {
        readonly List<Transform> _drops = new List<Transform>();
        readonly List<float> _speed = new List<float>();

        public void Build(Transform parent, Material mat, int count)
        {
            var rnd = new System.Random(11);
            for (int i = 0; i < count; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                go.transform.SetParent(parent, false);
                go.transform.localScale = new Vector3(0.035f, 0.3f, 0.035f);
                go.transform.localPosition = new Vector3((float)rnd.NextDouble() * 34f - 17f, (float)rnd.NextDouble() * 12f, (float)rnd.NextDouble() * 30f - 12f);
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                _drops.Add(go.transform);
                _speed.Add(14f + (float)rnd.NextDouble() * 6f);
            }
        }

        void Update()
        {
            if (GameSettings.ReducedMotion) return;
            for (int i = 0; i < _drops.Count; i++)
            {
                var p = _drops[i].localPosition;
                p.y -= _speed[i] * Time.deltaTime;
                p.x -= _speed[i] * 0.12f * Time.deltaTime;
                if (p.y < -0.7f) { p.y += 12f; p.x += 1.5f; }
                _drops[i].localPosition = p;
            }
        }
    }
}
