using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GharGharLudo
{
    /// <summary>Small helpers that build uGUI from code with Courtyard Ludo's look (art from Art.cs where present).</summary>
    public static class Ui
    {
        static Font _font;

        public static Font Font => Art.Body != null ? Art.Body : (_font != null ? _font : (_font = LoadFont()));

        /// <summary>The heavy display face for titles and buttons (falls back to the body font in bold).</summary>
        public static Font DisplayFont => Art.Display;

        static Font LoadFont()
        {
            // Unity 2022.2+ ships LegacyRuntime.ttf; older versions call it Arial.ttf.
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
            return f;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = 5;
            return (RectTransform)go.transform;
        }

        /// <summary>Anchors by fractions of the parent, with offsets in canvas units.</summary>
        public static RectTransform Place(this RectTransform rt, float minX, float minY, float maxX, float maxY, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Fixed-size box anchored at a point of the parent.</summary>
        public static RectTransform Box(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Fill(this RectTransform rt) => rt.Place(0, 0, 1, 1);

        public static Image Panel(Transform parent, Color c, string name = "Panel", bool rounded = true)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            if (rounded) { img.sprite = Sprites.Rounded; img.type = Image.Type.Sliced; }
            return img;
        }

        public static Image Icon(Transform parent, Sprite sprite, Color c, string name = "Icon")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = c;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            bool display = style == FontStyle.Bold && DisplayFont != null;
            t.font = display ? DisplayFont : Font;
            t.text = text;
            t.fontSize = size;
            t.color = c;
            t.alignment = align;
            t.fontStyle = display || Art.Body != null && style == FontStyle.Bold ? FontStyle.Normal : style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>A label that shrinks to fit its box.</summary>
        public static Text FitLabel(Transform parent, string text, int maxSize, Color c, TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var t = Label(parent, text, maxSize, c, align, style);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(14, maxSize / 3);
            t.resizeTextMaxSize = maxSize;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        public enum ButtonStyle { Primary, Secondary, Quiet, Green, Stone }

        static string ButtonArt(ButtonStyle style)
        {
            switch (style)
            {
                case ButtonStyle.Primary: return "ui/btn_saffron";
                case ButtonStyle.Secondary: return "ui/btn_maroon";
                case ButtonStyle.Green: return "ui/btn_green";
                case ButtonStyle.Stone: return "ui/btn_stone";
                default: return "ui/track";
            }
        }

        /// <summary>Puts a painted sprite on an image: sliced when the art has borders, scaled down for small rects.</summary>
        public static Image UseArt(this Image img, string path, float borderScale = 1f)
        {
            var sp = Art.Get(path);
            if (sp == null) return img;
            img.sprite = sp;
            img.color = Color.white;
            img.type = Art.IsSliced(path) ? Image.Type.Sliced : Image.Type.Simple;
            if (img.type == Image.Type.Sliced) img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.2f, borderScale);
            return img;
        }

        /// <summary>A dark outline and a soft drop shadow, so light text reads on any background.</summary>
        public static Text Outlined(this Text t, Color outline, float width = 2.5f)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = outline;
            o.effectDistance = new Vector2(width, -width);
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.45f);
            sh.effectDistance = new Vector2(0, -width - 2);
            return t;
        }

        public static Button Button(Transform parent, string label, Action onClick, ButtonStyle style = ButtonStyle.Secondary, int fontSize = 44)
        {
            string art = ButtonArt(style);
            bool painted = Art.Has(art);
            Color bg = style == ButtonStyle.Primary ? Palette.Gold : style == ButtonStyle.Secondary ? Palette.NavyPanel : new Color(1, 1, 1, 0.08f);
            Color fg = painted ? (style == ButtonStyle.Quiet ? Palette.Cream : Color.white) : (style == ButtonStyle.Primary ? Palette.Ink : Palette.Cream);
            var img = Panel(parent, bg, "Button");
            float borderScale = fontSize < 40 ? 0.55f : 0.75f;
            if (painted) img.UseArt(art, borderScale);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f);
            colors.disabledColor = new Color(1, 1, 1, 0.35f);
            colors.fadeDuration = 0.06f;
            b.colors = colors;
            var t = FitLabel(img.transform, label, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (painted && style != ButtonStyle.Quiet)
            {
                // The glossy art has a thicker lower edge; centre the label on the face, not the whole sprite.
                float s = borderScale;
                t.rectTransform.Place(0, 0, 1, 1, 24, 40 * s, 24, 16 * s);
                t.Outlined(new Color(0.25f, 0.08f, 0.05f, 0.85f), 2.5f * s);
            }
            else t.rectTransform.Place(0, 0, 1, 1, 18, 6, 18, 6);
            b.onClick.AddListener(() => { SoundBank.Ui(); onClick?.Invoke(); });
            return b;
        }

        /// <summary>A brass-framed maroon card (or ivory for reading), the base of most panels.</summary>
        public static Image Card(Transform parent, bool ivory = false, string name = "Card")
        {
            var img = Panel(parent, ivory ? Palette.Cream : Palette.NavyLight, name);
            img.UseArt(ivory ? "ui/card_ivory" : "ui/card");
            return img;
        }

        /// <summary>A plain painted picture, aspect kept.</summary>
        public static Image Picture(Transform parent, string path, string name = "Picture")
        {
            var img = Icon(parent, Art.Get(path), Color.white, name);
            if (img.sprite == null) img.enabled = false;
            return img;
        }

        /// <summary>A round brass button with an icon (pause, settings, back...).</summary>
        public static Button RoundButton(Transform parent, string icon, Action onClick, string fallbackLabel)
        {
            var rt = Rect("RoundButton", parent);
            var img = rt.gameObject.AddComponent<Image>();
            var b = rt.gameObject.AddComponent<Button>();
            if (Art.Has("ui/round"))
            {
                img.sprite = Art.Get("ui/round");
                img.preserveAspect = true;
                var ic = Picture(rt, "ui/icon_" + icon, "Icon");
                ic.rectTransform.Place(0.18f, 0.24f, 0.82f, 0.86f);
            }
            else
            {
                img.sprite = Sprites.Circle;
                img.color = new Color(1, 1, 1, 0.08f);
                var t = FitLabel(rt, fallbackLabel, 40, Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                t.rectTransform.Fill();
            }
            b.targetGraphic = img;
            b.onClick.AddListener(() => { SoundBank.Ui(); onClick?.Invoke(); });
            return b;
        }

        /// <summary>A label with an on/off switch at its right; tapping anywhere on the row flips it.</summary>
        public static Button Switch(Transform parent, string label, Func<bool> get, Action<bool> set, int fontSize = 32)
        {
            var rt = Rect("Switch", parent);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            var t = FitLabel(rt, label, fontSize, Palette.Cream, TextAnchor.MiddleLeft);
            t.rectTransform.Place(0, 0, 1, 1, 0, 0, 120, 0);
            var knob = Icon(rt, null, Color.white, "Knob");
            knob.rectTransform.Box(new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(104, 66));
            Action paint = () =>
            {
                bool on = get();
                var sp = Art.Get(on ? "ui/switch_on" : "ui/switch_off");
                if (sp != null) { knob.sprite = sp; knob.color = Color.white; }
                else { knob.sprite = Sprites.Rounded; knob.type = Image.Type.Sliced; knob.color = on ? Palette.Forest : Palette.NavyPanel; }
            };
            paint();
            b.onClick.AddListener(() => { SoundBank.Ui(); set(!get()); paint(); });
            return b;
        }

        public static void SetLabel(this Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        /// <summary>A row of choices where one is selected. Returns the row.</summary>
        public static RectTransform Segmented(Transform parent, string[] options, int selected, Action<int> onChange, int fontSize = 38)
        {
            var row = Rect("Segments", parent);
            bool painted = Art.Has("ui/track") && Art.Has("ui/btn_saffron");
            if (painted)
            {
                var track = row.gameObject.AddComponent<Image>();
                track.UseArt("ui/track");
            }
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = painted ? 4 : 12;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            if (painted) layout.padding = new RectOffset(6, 6, 6, 6);
            var buttons = new Button[options.Length];
            Action<int> select = i =>
            {
                for (int k = 0; k < buttons.Length; k++)
                {
                    var img = buttons[k].GetComponent<Image>();
                    var label = buttons[k].GetComponentInChildren<Text>();
                    if (painted)
                    {
                        if (k == i) { img.UseArt("ui/btn_saffron", 0.45f); label.color = Color.white; }
                        else { img.sprite = null; img.color = new Color(0, 0, 0, 0); label.color = Palette.Cream; }
                    }
                    else
                    {
                        img.color = k == i ? Palette.Gold : Palette.NavyPanel;
                        label.color = k == i ? Palette.Ink : Palette.Cream;
                    }
                }
            };
            for (int i = 0; i < options.Length; i++)
            {
                int idx = i;
                buttons[i] = Button(row, options[i], () => { select(idx); onChange(idx); }, ButtonStyle.Quiet, fontSize);
                if (painted)
                {
                    // Labels without outline on the dark track; centre them on the knob's face.
                    var label = buttons[i].GetComponentInChildren<Text>();
                    label.rectTransform.Place(0, 0, 1, 1, 10, 10, 10, 2);
                    var o = label.gameObject.AddComponent<Shadow>();
                    o.effectColor = new Color(0, 0, 0, 0.4f);
                    o.effectDistance = new Vector2(0, -2);
                }
            }
            select(selected);
            return row;
        }

        /// <summary>A vertical stack that sizes rows by their LayoutElement heights.</summary>
        public static RectTransform Column(Transform parent, float spacing, string name = "Column")
        {
            var rt = Rect(name, parent);
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childAlignment = TextAnchor.UpperCenter;
            return rt;
        }

        public static T Height<T>(this T c, float h) where T : Component
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.minHeight = h;
            le.preferredHeight = h;
            return c;
        }

        public static Canvas Canvas(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = 5;
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<OrientationScaler>();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        /// <summary>A full-screen dimmer that swallows taps, for overlays.</summary>
        public static Image Dimmer(Transform parent, float alpha = 0.72f)
        {
            var img = Panel(parent, new Color(0.08f, 0.01f, 0.04f, alpha), "Dimmer", false);
            img.rectTransform.Fill();
            img.raycastTarget = true;
            return img;
        }

        public static string Initials(string name)
        {
            if (string.IsNullOrEmpty(name)) return "?";
            var parts = name.Trim().Split(' ');
            if (parts.Length >= 2 && parts[1].Length > 0) return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpperInvariant();
            return name.Trim().Substring(0, Math.Min(2, name.Trim().Length)).ToUpperInvariant();
        }
    }

    /// <summary>
    /// Keeps the canvas scale sensible in both orientations: portrait scales to width, landscape to height,
    /// so text stays the same size when the phone turns.
    /// </summary>
    public sealed class OrientationScaler : MonoBehaviour
    {
        CanvasScaler _scaler;
        void Awake() { _scaler = GetComponent<CanvasScaler>(); }
        void Update()
        {
            if (_scaler == null || Screen.height == 0) return;
            bool portrait = Screen.width <= Screen.height;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;
        }
    }
}
