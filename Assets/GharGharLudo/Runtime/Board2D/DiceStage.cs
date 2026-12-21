using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GharGharLudo
{
    /// <summary>
    /// A tiny 3D stage for the dice tray: a real die (the chosen look's atlas) thrown with the same simulated tumble as
    /// the 3D board, filmed by its own camera into a transparent picture over the tray, with a soft shadow on the tray.
    /// It only runs while a roll plays; at rest the tray shows the crisp painted face again.
    /// </summary>
    public sealed class DiceStage : MonoBehaviour
    {
        /// <summary>Unity layer for the stage, so its light touches only the die and the board camera never sees it.</summary>
        public const int Layer = 30;
        public const int LayerMask = 1 << Layer;

        /// <summary>Horizontal throw distance kept on the tray (the tumble is the same; it just covers less ground).</summary>
        const float Spread = 0.38f;
        /// <summary>The picture covers this many tray widths, so the die can fly in from beyond the tray.</summary>
        public const float Cover = 3.2f;
        /// <summary>The painted die fills this much of the tray's width.</summary>
        const float DieInTray = 0.85f;

        static int _instances;
        Camera _cam;
        RenderTexture _rt;
        Transform _world, _die;
        RawImage _img;
        Image _shadow;
        RectTransform _area;

        public RawImage Picture => _img;

        public static DiceStage Create(RectTransform tray, Texture2D atlas)
        {
            if (atlas == null) return null;
            var area = Ui.Rect("DiceStage", tray);
            float pad = (Cover - 1f) * 0.5f;
            area.Place(-pad, -pad, 1 + pad, 1 + pad);
            var st = area.gameObject.AddComponent<DiceStage>();
            st.Build(area, atlas);
            return st;
        }

        void Build(RectTransform area, Texture2D atlas)
        {
            _area = area;
            _shadow = Ui.Picture(area, "fx/glow", "Shadow");
            _shadow.preserveAspect = false;
            _shadow.color = new Color(0.05f, 0.01f, 0.02f, 0f);
            _shadow.raycastTarget = false;
            var view = Ui.Rect("View", area);
            view.Fill();
            _img = view.gameObject.AddComponent<RawImage>();
            _img.raycastTarget = false;
            _img.enabled = false;

            _world = new GameObject("DiceStageWorld").transform;
            _world.position = new Vector3(0, 900f + 40f * _instances++, 0);
            var die = new GameObject("Die");
            die.layer = Layer;
            die.transform.SetParent(_world, false);
            die.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Die();
            die.AddComponent<MeshRenderer>().sharedMaterial = Materials3D.Textured(atlas, 0.6f);
            _die = die.transform;

            var lightGo = new GameObject("Key");
            lightGo.layer = Layer;
            lightGo.transform.SetParent(_world, false);
            lightGo.transform.localRotation = Quaternion.Euler(55f, -30f, 0f);
            var key = lightGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.95f, 0.86f);
            key.intensity = 1.15f;
            key.cullingMask = LayerMask;
            key.shadows = LightShadows.None;

            var camGo = new GameObject("DiceCamera");
            camGo.transform.SetParent(_world, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0, 0, 0, 0);
            _cam.cullingMask = LayerMask;
            _cam.fieldOfView = 30f;
            _cam.nearClipPlane = 0.5f;
            _cam.farClipPlane = 60f;
            // Looking down at 62 degrees, like someone leaning over the tray, framed so the resting die is the same size
            // as the painted die (about 0.85 of the tray) and sits on the tray's centre.
            float pitch = 62f;
            var fwd = Quaternion.Euler(pitch, 0, 0) * Vector3.forward;
            float dist = 0.5f * Cover / DieInTray / Mathf.Tan(15f * Mathf.Deg2Rad);
            _cam.transform.localPosition = new Vector3(0, 0.5f, 0) - fwd * dist;
            _cam.transform.localRotation = Quaternion.LookRotation(fwd, Vector3.up);
            _cam.enabled = false;
        }

        void OnDestroy()
        {
            if (_world != null) Destroy(_world.gameObject);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }

        void EnsureTarget()
        {
            var canvas = _area.GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            int px = Mathf.Clamp(Mathf.RoundToInt(_area.rect.width * scale), 128, 768);
            if (_rt != null && _rt.width == px) return;
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            _rt = new RenderTexture(px, px, 16) { antiAliasing = 4, name = "DiceStageRT" };
            _rt.Create();
            _cam.targetTexture = _rt;
            _img.texture = _rt;
        }

        /// <summary>Direction the top face's picture points "up" on each face of the die mesh (see MeshFactory.Die).</summary>
        static Vector3 FaceUp(int v)
        {
            var n = MeshFactory.DieFaceNormal(v);
            var u = (v == 1 || v == 6) ? Vector3.forward : Vector3.up;
            return Vector3.Cross(n, u);
        }

        /// <summary>
        /// Plays the throw. The whole throw is turned about the vertical so the die comes to rest square to the tray with
        /// its face upright, exactly as the painted face that replaces it at the end.
        /// </summary>
        public IEnumerator Roll(int value, ulong seed, bool sound)
        {
            EnsureTarget();
            var tumble = Core.DiceTumble.Throw(value, seed);
            var end = Dice3D.ToUnity(tumble.Rotations[tumble.FrameCount - 1]);
            var up = end * FaceUp(value);
            up.y = 0;
            var yaw = Quaternion.FromToRotation(up.sqrMagnitude > 1e-4f ? up.normalized : Vector3.forward, Vector3.forward);
            _img.enabled = true;
            _cam.enabled = true;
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
            yield return null;
        }

        /// <summary>Hides the stage once the painted face has taken over.</summary>
        public void Hide()
        {
            _img.enabled = false;
            _cam.enabled = false;
            _shadow.color = new Color(0.05f, 0.01f, 0.02f, 0f);
        }

        public void SetAlpha(float a)
        {
            _img.color = new Color(1, 1, 1, a);
        }

        void Place(Core.DiceTumble tumble, double t, Quaternion yaw)
        {
            tumble.Sample(t, out var p, out var q);
            var pos = yaw * new Vector3((float)p.X * Spread, (float)p.Y, (float)p.Z * Spread);
            _die.localPosition = pos;
            _die.localRotation = yaw * Dice3D.ToUnity(q);
            // Shadow on the tray right under the die: smaller and fainter the higher it flies.
            var ground = _world.TransformPoint(new Vector3(pos.x, 0, pos.z));
            var vp = _cam.WorldToViewportPoint(ground);
            float h = Mathf.Max(0f, pos.y - 0.5f);
            float size = (1.25f - 0.12f * h) / Cover;
            float a = Mathf.Clamp01(0.5f - h * 0.12f);
            _shadow.rectTransform.anchorMin = new Vector2(vp.x - size * 0.6f, vp.y - size * 0.45f);
            _shadow.rectTransform.anchorMax = new Vector2(vp.x + size * 0.6f, vp.y + size * 0.35f);
            _shadow.rectTransform.offsetMin = _shadow.rectTransform.offsetMax = Vector2.zero;
            _shadow.color = new Color(0.05f, 0.01f, 0.02f, a);
        }
    }
}
