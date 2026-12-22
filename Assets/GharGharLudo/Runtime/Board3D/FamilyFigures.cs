using GharGharLudo.Core;
using UnityEngine;

namespace GharGharLudo
{
    public enum CharacterKind { Dadaji, Papa, Mummy, LittleOne }

    /// <summary>
    /// Toy-like stand-in figures built from simple shapes, so the 3D board is playable before the real character
    /// models exist. Each keeps the silhouette the blueprint asks for: Dadaji's lathi, Papa's blazer and tie,
    /// Mummy's saree, the Little One on hands and knees. Each family is dressed in its player's colour (a main, a light
    /// and a dark shade), so teams read at a glance from any angle; the plinth carries the colour too. A real model from
    /// the character library keeps its own clothes.
    /// </summary>
    public static class FamilyFigures
    {
        static readonly Color Skin = new Color(0.80f, 0.58f, 0.43f);
        static readonly Color SkinDark = new Color(0.70f, 0.48f, 0.35f);
        static readonly Color Ivory = new Color(0.96f, 0.92f, 0.80f);
        static readonly Color Silver = new Color(0.90f, 0.90f, 0.88f);
        static readonly Color Shirt = new Color(0.95f, 0.96f, 0.98f);
        static readonly Color TieRed = new Color(0.72f, 0.16f, 0.20f);
        static readonly Color HairDark = new Color(0.12f, 0.08f, 0.06f);
        static readonly Color SareeBorder = new Color(0.93f, 0.70f, 0.25f);
        static readonly Color Wood = new Color(0.45f, 0.27f, 0.14f);
        static readonly Color Glass = new Color(0.20f, 0.17f, 0.12f);

        public static CharacterKind KindFor(string id, int piece)
        {
            switch (id)
            {
                case "dadaji": return CharacterKind.Dadaji;
                case "papa": return CharacterKind.Papa;
                case "mummy": return CharacterKind.Mummy;
                case "little-one": return CharacterKind.LittleOne;
                default: return (CharacterKind)(piece % 4);
            }
        }

        public static string DisplayName(CharacterKind k)
        {
            switch (k)
            {
                case CharacterKind.Dadaji: return "Dadaji";
                case CharacterKind.Papa: return "Papa";
                case CharacterKind.Mummy: return "Mummy";
                default: return "Little One";
            }
        }

        static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color c, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler.x, euler.y, euler.z);
            go.GetComponent<MeshRenderer>().sharedMaterial = Materials3D.Lit(c);
            return go;
        }

        static GameObject MeshPart(Transform parent, Mesh mesh, Vector3 pos, Color c, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Materials3D.Lit(c);
            return go;
        }

        static Mesh _kurta, _vest, _pajama, _blazer, _trousers, _saree, _blouse;

        /// <summary>The team's clothing shades: main, light and dark.</summary>
        static void TeamCloth(PlayerColor owner, out Color main, out Color light, out Color dark)
        {
            main = Palette.Player(owner);
            light = Color.Lerp(main, Color.white, 0.35f);
            dark = Color.Lerp(Palette.PlayerDark(owner), main, 0.35f);
        }

        public static string IdFor(CharacterKind k)
        {
            switch (k)
            {
                case CharacterKind.Dadaji: return "dadaji";
                case CharacterKind.Papa: return "papa";
                case CharacterKind.Mummy: return "mummy";
                default: return "little-one";
            }
        }

        /// <summary>
        /// Puts a real model (from the character library) on the figure's body, scaled to its board height and
        /// standing on the plinth. Returns false when there is no model for this character.
        /// </summary>
        static bool TryAttachModel(FamilyFigure fig, Transform body, CharacterKind kind)
        {
            var lib = CharacterLibrary.Instance;
            var entry = lib != null ? lib.Find(IdFor(kind)) : null;
            if (entry == null) return false;
            var model = Object.Instantiate(entry.Model, body, false);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0, entry.YawOffset, 0);
            model.transform.localScale = Vector3.one;
            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.Destroy(c);

            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) { Object.Destroy(model); return false; }
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float height = entry.Height > 0 ? entry.Height : CharacterLibrary.DefaultHeight(IdFor(kind));
            float scale = b.size.y > 1e-4f ? height / b.size.y : 1f;
            model.transform.localScale = new Vector3(scale, scale, scale);
            // Stand the model's feet (or knees) on the plinth, centred.
            var origin = body.position;
            var offset = new Vector3(b.center.x - origin.x, b.min.y - origin.y, b.center.z - origin.z) * scale;
            model.transform.localPosition = -offset;
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true;

            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null && entry.Clips != null && entry.Clips.Length > 0) animator = model.AddComponent<Animator>();
            var ma = model.AddComponent<ModelAnimator>();
            ma.Init(entry, animator);
            fig.Model = ma;
            return true;
        }

        public static FamilyFigure Build(Transform parent, CharacterKind kind, PlayerColor owner)
        {
            var root = new GameObject(DisplayName(kind));
            root.transform.SetParent(parent, false);
            var fig = root.AddComponent<FamilyFigure>();
            fig.Kind = kind;

            // Plinth in the owner's colour, with a darker rim and the colour's glyph shape as a small inlay.
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0, 0.035f, 0), new Vector3(0.74f, 0.035f, 0.74f), Palette.PlayerDark(owner));
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0, 0.05f, 0), new Vector3(0.66f, 0.03f, 0.66f), Palette.Player(owner));
            var halo = Part(root.transform, PrimitiveType.Cylinder, new Vector3(0, 0.012f, 0), new Vector3(0.95f, 0.01f, 0.95f), Color.white);
            halo.GetComponent<MeshRenderer>().sharedMaterial = Materials3D.LitInstance(new Color(1f, 0.95f, 0.75f));
            halo.SetActive(false);
            fig.Halo = halo;

            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            body.localPosition = new Vector3(0, 0.08f, 0);
            fig.Body = body;

            if (TryAttachModel(fig, body, kind)) return fig;
            switch (kind)
            {
                case CharacterKind.Dadaji: BuildDadaji(fig, body, owner); break;
                case CharacterKind.Papa: BuildPapa(fig, body, owner); break;
                case CharacterKind.Mummy: BuildMummy(fig, body, owner); break;
                default: BuildLittleOne(fig, body, owner); break;
            }
            return fig;
        }

        static void Head(FamilyFigure fig, Transform body, float y, float size, Color hair, bool hairCap = true)
        {
            var head = Part(body, PrimitiveType.Sphere, new Vector3(0, y, 0), new Vector3(size, size * 1.05f, size), Skin);
            fig.Head = head.transform;
            if (hairCap) Part(head.transform, PrimitiveType.Sphere, new Vector3(0, 0.16f, -0.06f), new Vector3(1.04f, 0.72f, 1.0f), hair);
            // Eyes: two small dark dots facing forward (+z).
            Part(head.transform, PrimitiveType.Sphere, new Vector3(-0.17f, 0.05f, 0.45f), new Vector3(0.1f, 0.12f, 0.06f), Glass);
            Part(head.transform, PrimitiveType.Sphere, new Vector3(0.17f, 0.05f, 0.45f), new Vector3(0.1f, 0.12f, 0.06f), Glass);
            Part(head.transform, PrimitiveType.Sphere, new Vector3(0, -0.06f, 0.5f), new Vector3(0.12f, 0.12f, 0.1f), SkinDark);
        }

        static void BuildDadaji(FamilyFigure fig, Transform body, PlayerColor owner)
        {
            TeamCloth(owner, out var main, out _, out var dark);
            if (_pajama == null) { _pajama = MeshFactory.Frustum(0.17f, 0.15f, 0.26f); _kurta = MeshFactory.Frustum(0.25f, 0.2f, 0.42f); _vest = MeshFactory.Frustum(0.265f, 0.215f, 0.26f); }
            MeshPart(body, _pajama, Vector3.zero, Ivory, "Pajama");
            MeshPart(body, _kurta, new Vector3(0, 0.22f, 0), main, "Kurta");
            MeshPart(body, _vest, new Vector3(0, 0.38f, 0), dark, "Vest");
            Head(fig, body, 0.78f, 0.3f, Silver);
            // Glasses and moustache.
            Part(fig.Head, PrimitiveType.Cylinder, new Vector3(-0.17f, 0.06f, 0.47f), new Vector3(0.24f, 0.01f, 0.24f), new Color(0.8f, 0.62f, 0.25f), new Vector3(90, 0, 0));
            Part(fig.Head, PrimitiveType.Cylinder, new Vector3(0.17f, 0.06f, 0.47f), new Vector3(0.24f, 0.01f, 0.24f), new Color(0.8f, 0.62f, 0.25f), new Vector3(90, 0, 0));
            Part(fig.Head, PrimitiveType.Capsule, new Vector3(0, -0.2f, 0.44f), new Vector3(0.18f, 0.22f, 0.12f), Silver, new Vector3(0, 0, 90));
            // Arm and hand on the lathi.
            Part(body, PrimitiveType.Capsule, new Vector3(0.24f, 0.5f, 0.06f), new Vector3(0.1f, 0.14f, 0.1f), main, new Vector3(-20, 0, 25));
            Part(body, PrimitiveType.Sphere, new Vector3(0.3f, 0.4f, 0.12f), new Vector3(0.08f, 0.08f, 0.08f), Skin);
            // The lathi is its own pivot so it can swing with each step.
            var lathi = new GameObject("Lathi").transform;
            lathi.SetParent(body, false);
            lathi.localPosition = new Vector3(0.31f, 0.4f, 0.13f);
            Part(lathi, PrimitiveType.Cylinder, new Vector3(0, -0.2f, 0), new Vector3(0.035f, 0.24f, 0.035f), Wood);
            Part(lathi, PrimitiveType.Sphere, new Vector3(0, 0.05f, 0), new Vector3(0.06f, 0.06f, 0.06f), Wood);
            fig.Lathi = lathi;
        }

        static void BuildPapa(FamilyFigure fig, Transform body, PlayerColor owner)
        {
            TeamCloth(owner, out var main, out _, out var dark);
            if (_trousers == null) { _trousers = MeshFactory.Frustum(0.17f, 0.17f, 0.3f); _blazer = MeshFactory.Frustum(0.25f, 0.23f, 0.4f); }
            MeshPart(body, _trousers, Vector3.zero, dark, "Trousers");
            MeshPart(body, _blazer, new Vector3(0, 0.28f, 0), main, "Blazer");
            Part(body, PrimitiveType.Cube, new Vector3(0, 0.52f, 0.215f), new Vector3(0.12f, 0.28f, 0.02f), Shirt, new Vector3(-6, 0, 0));
            Part(body, PrimitiveType.Cube, new Vector3(0, 0.5f, 0.228f), new Vector3(0.045f, 0.22f, 0.02f), SareeBorder, new Vector3(-6, 0, 0));
            Part(body, PrimitiveType.Capsule, new Vector3(-0.27f, 0.5f, 0), new Vector3(0.1f, 0.17f, 0.1f), main, new Vector3(0, 0, -8));
            Part(body, PrimitiveType.Capsule, new Vector3(0.27f, 0.5f, 0), new Vector3(0.1f, 0.17f, 0.1f), main, new Vector3(0, 0, 8));
            Head(fig, body, 0.84f, 0.3f, HairDark);
        }

        static void BuildMummy(FamilyFigure fig, Transform body, PlayerColor owner)
        {
            TeamCloth(owner, out var main, out _, out var dark);
            if (_saree == null) { _saree = MeshFactory.Frustum(0.31f, 0.19f, 0.46f); _blouse = MeshFactory.Frustum(0.2f, 0.18f, 0.24f); }
            MeshPart(body, _saree, Vector3.zero, main, "Saree");
            MeshPart(body, MeshFactory.Frustum(0.315f, 0.3f, 0.05f), Vector3.zero, SareeBorder, "SareeBorder");
            MeshPart(body, _blouse, new Vector3(0, 0.44f, 0), dark, "Blouse");
            // Pallu over the shoulder.
            Part(body, PrimitiveType.Cube, new Vector3(0.04f, 0.56f, 0.02f), new Vector3(0.09f, 0.42f, 0.44f), SareeBorder, new Vector3(0, 0, -35));
            Head(fig, body, 0.82f, 0.29f, HairDark);
            Part(fig.Head, PrimitiveType.Sphere, new Vector3(0, 0.1f, -0.5f), new Vector3(0.45f, 0.45f, 0.45f), HairDark);
            Part(fig.Head, PrimitiveType.Sphere, new Vector3(0, 0.22f, 0.48f), new Vector3(0.06f, 0.06f, 0.03f), TieRed);
            // Bangles on both wrists.
            Part(body, PrimitiveType.Capsule, new Vector3(-0.24f, 0.45f, 0.04f), new Vector3(0.09f, 0.15f, 0.09f), Skin, new Vector3(0, 0, -10));
            Part(body, PrimitiveType.Capsule, new Vector3(0.24f, 0.45f, 0.04f), new Vector3(0.09f, 0.15f, 0.09f), Skin, new Vector3(0, 0, 10));
            Part(body, PrimitiveType.Cylinder, new Vector3(-0.25f, 0.34f, 0.04f), new Vector3(0.1f, 0.012f, 0.1f), SareeBorder);
            Part(body, PrimitiveType.Cylinder, new Vector3(0.25f, 0.34f, 0.04f), new Vector3(0.1f, 0.012f, 0.1f), SareeBorder);
        }

        static void BuildLittleOne(FamilyFigure fig, Transform body, PlayerColor owner)
        {
            TeamCloth(owner, out var main, out var light, out _);
            // On hands and knees: body horizontal, big round head in front, limbs down to the board.
            var torso = Part(body, PrimitiveType.Capsule, new Vector3(0, 0.2f, -0.02f), new Vector3(0.24f, 0.2f, 0.22f), main, new Vector3(90, 0, 0));
            Part(torso.transform, PrimitiveType.Sphere, new Vector3(0, 0.55f, 0), new Vector3(0.95f, 0.5f, 0.95f), light);
            var head = Part(body, PrimitiveType.Sphere, new Vector3(0, 0.3f, 0.24f), new Vector3(0.27f, 0.27f, 0.27f), Skin);
            fig.Head = head.transform;
            Part(head.transform, PrimitiveType.Sphere, new Vector3(0, 0.42f, -0.05f), new Vector3(0.35f, 0.3f, 0.35f), HairDark);
            Part(head.transform, PrimitiveType.Sphere, new Vector3(-0.17f, 0.05f, 0.45f), new Vector3(0.12f, 0.14f, 0.06f), Glass);
            Part(head.transform, PrimitiveType.Sphere, new Vector3(0.17f, 0.05f, 0.45f), new Vector3(0.12f, 0.14f, 0.06f), Glass);
            Part(head.transform, PrimitiveType.Sphere, new Vector3(-0.3f, -0.12f, 0.36f), new Vector3(0.14f, 0.1f, 0.06f), new Color(0.95f, 0.55f, 0.5f));
            Part(head.transform, PrimitiveType.Sphere, new Vector3(0.3f, -0.12f, 0.36f), new Vector3(0.14f, 0.1f, 0.06f), new Color(0.95f, 0.55f, 0.5f));
            fig.Limbs = new Transform[4];
            fig.Limbs[0] = Part(body, PrimitiveType.Capsule, new Vector3(-0.1f, 0.08f, 0.13f), new Vector3(0.065f, 0.08f, 0.065f), Skin).transform;   // left hand
            fig.Limbs[1] = Part(body, PrimitiveType.Capsule, new Vector3(0.1f, 0.08f, 0.13f), new Vector3(0.065f, 0.08f, 0.065f), Skin).transform;    // right hand
            fig.Limbs[2] = Part(body, PrimitiveType.Capsule, new Vector3(-0.1f, 0.06f, -0.15f), new Vector3(0.08f, 0.08f, 0.08f), main, new Vector3(70, 0, 0)).transform; // left knee
            fig.Limbs[3] = Part(body, PrimitiveType.Capsule, new Vector3(0.1f, 0.06f, -0.15f), new Vector3(0.08f, 0.08f, 0.08f), main, new Vector3(70, 0, 0)).transform;  // right knee
        }
    }

    /// <summary>
    /// Procedural motion for a stand-in figure: idle breathing, a character-specific walk, and a highlight bounce.
    /// Every figure takes the same time per square, so Dadaji's slow gait never slows his turn (blueprint 17.5).
    /// </summary>
    public sealed class FamilyFigure : MonoBehaviour
    {
        public CharacterKind Kind;
        public Transform Body, Head, Lathi;
        public Transform[] Limbs;
        public GameObject Halo;
        /// <summary>Set when a real model replaces the stand-in; plays its clips.</summary>
        public ModelAnimator Model;

        bool _walking, _highlighted;
        float _walkPhase, _seed;
        Vector3[] _limbRest;

        void Awake() { _seed = Random.Range(0f, 10f); }

        ReactionType _reaction;
        float _reactUntil, _reactLength;

        /// <summary>Starts a short character moment: a celebration, a playful raised lathi, or the Little One's pout.</summary>
        public void React(ReactionType type, float seconds)
        {
            if (seconds <= 0f) return;
            _reaction = type;
            _reactLength = seconds;
            _reactUntil = Time.time + seconds;
        }

        bool Reacting => Time.time < _reactUntil;

        public void SetWalking(bool on) { _walking = on; if (!on) _walkPhase = 0f; }

        public void SetHighlighted(bool on)
        {
            _highlighted = on;
            if (Halo != null) Halo.SetActive(on);
        }

        /// <summary>Turns the figure to face a direction on the board plane.</summary>
        public void Face(Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 1e-6f) return;
            transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        void Update()
        {
            if (Body == null) return;
            float t = Time.time + _seed;
            bool reduced = GameSettings.ReducedMotion;
            if (_walking) _walkPhase += Time.deltaTime / Mathf.Max(0.05f, GameSettings.StepTime) * Mathf.PI;

            Vector3 pos = new Vector3(0, 0.08f, 0);
            Vector3 euler = Vector3.zero;
            float breathe = reduced ? 1f : 1f + 0.015f * Mathf.Sin(t * 2.2f);

            switch (Kind)
            {
                case CharacterKind.Dadaji:
                    if (_walking)
                    {
                        pos.y += Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.04f;
                        euler.x = 7f;                                   // gentle forward lean
                        euler.z = Mathf.Sin(_walkPhase) * 4f;
                    }
                    if (Lathi != null) Lathi.localRotation = Quaternion.Euler(_walking ? Mathf.Sin(_walkPhase) * 16f : 0f, 0, 0);
                    break;
                case CharacterKind.LittleOne:
                    if (_walking)
                    {
                        euler.z = Mathf.Sin(_walkPhase) * 9f;           // rocking crawl
                        pos.y += Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.015f;
                        AnimateLimbs(_walkPhase);
                    }
                    else AnimateLimbs(0f);
                    if (Head != null && !reduced) Head.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 0.9f) * 18f, 0); // curious look-around
                    break;
                default:
                    if (_walking)
                    {
                        pos.y += Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.06f;
                        euler.z = Mathf.Sin(_walkPhase) * 5f;
                    }
                    break;
            }
            if (_highlighted && !_walking && !reduced) pos.y += 0.05f + 0.05f * Mathf.Sin(Time.time * 6f);
            float spin = 0f;
            if (Reacting && !_walking) ApplyReaction(ref pos, ref euler, ref spin, reduced);
            Body.localPosition = pos;
            Body.localRotation = Quaternion.Euler(euler.x, spin, euler.z);
            if (Model != null) Model.Play(CurrentMotion());
            Body.localScale = new Vector3(1f, breathe, 1f);
            if (Halo != null && _highlighted)
            {
                float s = 0.95f + 0.08f * Mathf.Sin(Time.time * 6f);
                Halo.transform.localScale = new Vector3(s, 0.01f, s);
            }
        }

        CharacterLibrary.Motion CurrentMotion()
        {
            if (_walking) return Kind == CharacterKind.LittleOne ? CharacterLibrary.Motion.Crawl : CharacterLibrary.Motion.Walk;
            if (Reacting)
                return _reaction == ReactionType.Captured || _reaction == ReactionType.ThreeSixes ? CharacterLibrary.Motion.Sad : CharacterLibrary.Motion.Happy;
            return CharacterLibrary.Motion.Idle;
        }

        void ApplyReaction(ref Vector3 pos, ref Vector3 euler, ref float spin, bool reduced)
        {
            float u = 1f - (_reactUntil - Time.time) / Mathf.Max(0.01f, _reactLength); // 0..1
            float env = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);                          // in and out
            float amp = reduced ? 0.3f : 1f;
            bool sad = _reaction == ReactionType.Captured || _reaction == ReactionType.ThreeSixes;
            if (sad)
            {
                if (Kind == CharacterKind.LittleOne)
                {
                    // The pout: sits back on its knees and shakes its head slowly. Cute, not crying.
                    euler.x = -18f * env * amp;
                    pos.y += 0.02f * env;
                    if (Head != null) Head.localRotation = Quaternion.Euler(8f * env, Mathf.Sin(u * Mathf.PI * 4f) * 22f * env * amp, 0);
                }
                else
                {
                    // A rueful head shake with a small slump.
                    euler.x = 8f * env * amp;
                    if (Head != null) Head.localRotation = Quaternion.Euler(0, Mathf.Sin(u * Mathf.PI * 4f) * 20f * env * amp, 0);
                    if (Lathi != null) Lathi.localRotation = Quaternion.Euler(-10f * env, 0, 0);
                }
                return;
            }
            // Happy moments.
            pos.y += Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f)) * 0.18f * env * amp;
            switch (Kind)
            {
                case CharacterKind.Dadaji:
                    if (Lathi != null) Lathi.localRotation = Quaternion.Euler(-120f * env * amp, 0, -15f * env);   // cane raised high
                    break;
                case CharacterKind.Mummy:
                    spin = 360f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u)) * amp;                               // a twirl
                    break;
                case CharacterKind.LittleOne:
                    euler.x = -22f * env * amp;                                                                  // rears up to clap
                    AnimateLimbs(u * Mathf.PI * 8f);
                    break;
                default:
                    euler.z = Mathf.Sin(u * Mathf.PI * 4f) * 8f * env * amp;                                     // a little victory sway
                    break;
            }
        }

        void AnimateLimbs(float phase)
        {
            if (Limbs == null) return;
            if (_limbRest == null)
            {
                _limbRest = new Vector3[Limbs.Length];
                for (int i = 0; i < Limbs.Length; i++) _limbRest[i] = Limbs[i].localPosition;
            }
            for (int i = 0; i < Limbs.Length; i++)
            {
                // Diagonal pairs move together, as babies crawl: left hand with right knee.
                float side = (i == 0 || i == 3) ? 1f : -1f;
                var p = _limbRest[i];
                p.z += Mathf.Sin(phase) * 0.05f * side;
                p.y += Mathf.Max(0f, Mathf.Sin(phase) * side) * 0.03f;
                Limbs[i].localPosition = p;
            }
        }
    }
}
