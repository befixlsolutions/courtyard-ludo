using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GharGharLudo
{
    /// <summary>
    /// The die in the tray: a painted die in the look chosen on the Dice screen (brass, wood, rangoli or diya), or a flat
    /// die with pips if the art is missing. It only shows a value the rules already rolled; the animation never decides the number.
    /// </summary>
    public sealed class DiceView2D : MonoBehaviour
    {
        public event Action Tapped;

        RectTransform _root, _face;
        Image _faceImg, _border, _glow;
        Image[] _pips = new Image[7];
        Button _button;
        Text _hint;
        bool _canRoll;
        string _theme;
        int _value = 6;
        DiceStage _stage;

        /// <summary>When the 3D board throws its own die with sound, the tray's die stays quiet.</summary>
        public bool Quiet { get; set; }

        // Pip slots: 0 TL, 1 TR, 2 ML, 3 C, 4 MR, 5 BL, 6 BR.
        static readonly Vector2[] Slots =
        {
            new Vector2(0.26f, 0.74f), new Vector2(0.74f, 0.74f),
            new Vector2(0.26f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.74f, 0.5f),
            new Vector2(0.26f, 0.26f), new Vector2(0.74f, 0.26f),
        };

        static readonly int[][] Faces =
        {
            new int[0],
            new[] { 3 },
            new[] { 1, 5 },
            new[] { 1, 3, 5 },
            new[] { 0, 1, 5, 6 },
            new[] { 0, 1, 3, 5, 6 },
            new[] { 0, 1, 2, 4, 5, 6 },
        };

        public int Value => _value;

        public static DiceView2D Create(Transform parent)
        {
            var rt = Ui.Rect("Dice", parent);
            var d = rt.gameObject.AddComponent<DiceView2D>();
            d.Build(rt);
            return d;
        }

        void Build(RectTransform rt)
        {
            _root = rt;
            _theme = GameSettings.DiceTheme;
            if (Art.Has("dice/" + _theme + "_1")) { BuildPainted(rt); return; }
            _theme = null;
            _glow = Ui.Icon(rt, Sprites.Circle, new Color(1f, 0.95f, 0.8f, 0f), "Glow");
            _glow.rectTransform.Place(-0.35f, -0.35f, 1.35f, 1.35f);
            _border = Ui.Panel(rt, Palette.Gold, "Border");
            _border.rectTransform.Fill();
            _face = Ui.Rect("Face", rt);
            _face.Place(0.07f, 0.07f, 0.93f, 0.93f);
            _faceImg = _face.gameObject.AddComponent<Image>();
            _faceImg.sprite = Sprites.Rounded;
            _faceImg.type = Image.Type.Sliced;
            _faceImg.color = Palette.Cream;
            for (int i = 0; i < 7; i++)
            {
                var pip = Ui.Icon(_face, Sprites.Circle, Palette.Ink, "Pip");
                var s = Slots[i];
                pip.rectTransform.Place(s.x - 0.1f, s.y - 0.1f, s.x + 0.1f, s.y + 0.1f);
                _pips[i] = pip;
            }
            _button = rt.gameObject.AddComponent<Button>();
            _button.targetGraphic = _faceImg;
            _button.onClick.AddListener(() => { if (_canRoll) Tapped?.Invoke(); });
            _hint = Ui.Label(rt, "Tap to roll", 34, Palette.Cream, TextAnchor.UpperCenter, FontStyle.Bold);
            _hint.rectTransform.Place(-1f, -0.55f, 2f, -0.08f);
            SetFace(6);
            SetCanRoll(false, Palette.Gold);
        }

        void BuildPainted(RectTransform rt)
        {
            _glow = Ui.Picture(rt, "fx/glow", "Glow");
            _glow.preserveAspect = false;
            _glow.color = new Color(1f, 0.9f, 0.5f, 0f);
            _glow.rectTransform.Place(-0.45f, -0.45f, 1.45f, 1.45f);
            _border = Ui.Icon(rt, null, new Color(0, 0, 0, 0), "Border");
            _border.rectTransform.Fill();
            _face = Ui.Rect("Face", rt);
            _face.Fill();
            _faceImg = _face.gameObject.AddComponent<Image>();
            _faceImg.preserveAspect = true;
            for (int i = 0; i < 7; i++) { _pips[i] = Ui.Icon(_face, null, Color.white, "Pip"); _pips[i].enabled = false; }
            // The real tumbling die for rolls; null (and the flat animation is used) if the 3D art is missing.
            _stage = DiceStage.Create(rt, Art.Tex("dice/" + _theme + "_atlas"));
            _button = rt.gameObject.AddComponent<Button>();
            _button.targetGraphic = _faceImg;
            _button.onClick.AddListener(() => { if (_canRoll) Tapped?.Invoke(); });
            // The HUD says "Tap the dice to roll" in its own line, so the tray needs no label under the die.
            _hint = Ui.Label(rt, "", 30, Palette.Cream, TextAnchor.UpperCenter, FontStyle.Bold);
            _hint.rectTransform.Place(-1f, -0.5f, 2f, -0.1f);
            _hint.enabled = false;
            SetFace(6);
            SetCanRoll(false, Palette.Gold);
        }

        /// <summary>Shows a value without animation (used when a saved match resumes mid-turn).</summary>
        public void Show(int v) { if (v >= 1 && v <= 6) SetFace(v); }

        void SetFace(int v)
        {
            _value = v;
            if (_theme != null)
            {
                _faceImg.sprite = Art.Get("dice/" + _theme + "_" + Mathf.Clamp(v, 1, 6));
                return;
            }
            for (int i = 0; i < 7; i++) _pips[i].enabled = false;
            foreach (int i in Faces[Mathf.Clamp(v, 1, 6)]) _pips[i].enabled = true;
            // The 1 gets a larger red pip, as on many Indian dice.
            var c = _pips[3].rectTransform;
            bool one = v == 1;
            c.Place(one ? 0.36f : 0.4f, one ? 0.36f : 0.4f, one ? 0.64f : 0.6f, one ? 0.64f : 0.6f);
            _pips[3].color = one ? Palette.Coral : Palette.Ink;
        }

        /// <summary>Turns the "tap to roll" invitation on or off and tints the die for the current player.</summary>
        public void SetCanRoll(bool can, Color playerColor, string hint = "Tap to roll")
        {
            _canRoll = can;
            if (_theme == null) _border.color = playerColor;
            _hint.text = can ? hint : "";
            _button.interactable = can;
        }

        void Update()
        {
            float a = _canRoll ? 0.18f + 0.14f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
            _glow.color = new Color(1f, 0.95f, 0.8f, a);
            if (_canRoll && !GameSettings.ReducedMotion)
            {
                float s = 1f + 0.035f * Mathf.Sin(Time.unscaledTime * 5f);
                _face.localScale = new Vector3(s, s, 1);
            }
        }

        /// <summary>
        /// Rolls the die: a short shake in the hand, then a real tumble across the tray (the same simulated throw as the
        /// 3D board, from <paramref name="seed"/>), landing on the value the rules rolled, with a glow and a little pop.
        /// </summary>
        public IEnumerator Roll(int value, ulong seed)
        {
            _canRoll = false;
            _hint.text = "";
            if (_stage == null || GameSettings.ReducedMotion) { yield return FlatRoll(value); yield break; }

            // Anticipation: the die is picked up and shaken.
            if (!Quiet) SoundBank.Fx(Sfx.DiceShake, 0.8f);
            float hold = 0.2f;
            for (float t = 0f; t < hold; t += Time.deltaTime)
            {
                float u = t / hold;
                float s = 1f + 0.12f * Mathf.SmoothStep(0, 1, u);
                _face.localScale = new Vector3(s, s, 1);
                _face.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 60f) * 10f * u);
                _face.localPosition = new Vector3(Mathf.Sin(t * 47f) * 6f * u, Mathf.Abs(Mathf.Sin(t * 39f)) * 8f * u, 0);
                yield return null;
            }
            _face.localRotation = Quaternion.identity;
            _face.localPosition = Vector3.zero;
            _face.localScale = Vector3.one;
            _faceImg.enabled = false;
            _stage.SetAlpha(1f);
            yield return _stage.Roll(value, seed, !Quiet);

            // Hand over to the painted face: a quick cross-fade, then a pop and a glow.
            SetFace(value);
            _faceImg.enabled = true;
            float f = 0.12f;
            for (float t = 0f; t < f; t += Time.deltaTime)
            {
                float u = t / f;
                _stage.SetAlpha(1f - u);
                _faceImg.color = new Color(1, 1, 1, u);
                yield return null;
            }
            _faceImg.color = Color.white;
            _stage.Hide();
            if (value == 6) SoundBank.Fx(Sfx.Six, 0.8f);
            float b = 0.22f;
            for (float t = 0f; t < b; t += Time.deltaTime)
            {
                float u = t / b;
                float s = 1f + 0.1f * Mathf.Sin(u * Mathf.PI);
                _face.localScale = new Vector3(s, s, 1);
                _glow.color = new Color(1f, 0.9f, 0.5f, 0.55f * Mathf.Sin(u * Mathf.PI));
                yield return null;
            }
            _face.localScale = Vector3.one;
        }

        /// <summary>The old flat roll, kept for reduced motion and for when the 3D die art is missing.</summary>
        IEnumerator FlatRoll(int value)
        {
            SoundBank.Fx(Sfx.DiceShake);
            float d = GameSettings.ReducedMotion ? 0.2f : (GameSettings.Speed == 1 ? 0.35f : 0.55f);
            float t = 0f, nextFace = 0f;
            int last = _value;
            while (t < d)
            {
                t += Time.deltaTime;
                if (t >= nextFace)
                {
                    // Tumbling shows neighbouring faces only (opposite faces add up to 7).
                    int f;
                    do f = UnityEngine.Random.Range(1, 7); while (f == last || f + last == 7);
                    last = f;
                    SetFace(f);
                    nextFace = t + 0.06f;
                }
                if (!GameSettings.ReducedMotion)
                {
                    float wob = Mathf.Sin(t * 40f) * 18f * (1f - t / d);
                    _face.localRotation = Quaternion.Euler(0, 0, wob);
                    float s = 1f + 0.12f * Mathf.Sin(t / d * Mathf.PI);
                    _face.localScale = new Vector3(s, s, 1);
                }
                yield return null;
            }
            _face.localRotation = Quaternion.identity;
            _face.localScale = Vector3.one;
            SetFace(value);
            SoundBank.Fx(Sfx.DiceLand);
            if (value == 6) SoundBank.Fx(Sfx.Six, 0.8f);
            float b = 0f;
            while (b < 0.14f && !GameSettings.ReducedMotion)
            {
                b += Time.deltaTime;
                float s = 1f + 0.08f * Mathf.Sin(b / 0.14f * Mathf.PI);
                _face.localScale = new Vector3(s, s, 1);
                yield return null;
            }
            _face.localScale = Vector3.one;
        }
    }
}
