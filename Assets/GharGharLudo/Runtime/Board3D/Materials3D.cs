using System.Collections.Generic;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// Materials for the 3D board. The editor setup saves template materials under Resources so their shaders are
    /// included in builds (built-in Standard or URP Lit, whichever pipeline the project uses); colours are applied per copy.
    /// </summary>
    public static class Materials3D
    {
        static Material _lit;
        static readonly Dictionary<int, Material> _byColor = new Dictionary<int, Material>();

        static Material Template
        {
            get
            {
                if (_lit != null) return _lit;
                _lit = Resources.Load<Material>("GharGharLudoMaterials/Lit");
                if (_lit == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (shader == null) shader = Shader.Find("Standard");
                    _lit = new Material(shader);
                }
                return _lit;
            }
        }

        static int Key(Color c, float smooth) =>
            ((int)(c.r * 255) << 24) ^ ((int)(c.g * 255) << 16) ^ ((int)(c.b * 255) << 8) ^ (int)(c.a * 255) ^ ((int)(smooth * 100) << 3);

        /// <summary>A shared lit material in one colour. Shared so the renderer can batch the many board pieces.</summary>
        public static Material Lit(Color c, float smoothness = 0.25f)
        {
            int k = Key(c, smoothness);
            if (_byColor.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(Template) { color = c };
            SetSmoothness(m, smoothness);
            _byColor[k] = m;
            return m;
        }

        /// <summary>An unshared lit material, for things that change colour (highlights).</summary>
        public static Material LitInstance(Color c, float smoothness = 0.25f)
        {
            var m = new Material(Template) { color = c };
            SetSmoothness(m, smoothness);
            return m;
        }

        /// <summary>A lit material that also glows (diya flames). If the platform strips emission it is simply bright.</summary>
        public static Material Unlit(Color c)
        {
            var m = new Material(Template) { color = c };
            SetSmoothness(m, 0f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 2.5f);
            }
            return m;
        }

        public static Material Textured(Texture2D tex, float smoothness = 0.2f)
        {
            var m = new Material(Template) { color = Color.white, mainTexture = tex };
            // URP Lit reads _BaseMap; Standard reads _MainTex (mainTexture). Set both.
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            SetSmoothness(m, smoothness);
            return m;
        }

        /// <summary>A tiled texture (table tops): repeats <paramref name="tiles"/> times across the surface, tinted.</summary>
        public static Material Tiled(Texture2D tex, float tiles, Color tint, float smoothness)
        {
            tex.wrapMode = TextureWrapMode.Repeat;
            var m = Textured(tex, smoothness);
            m.color = tint;
            m.mainTextureScale = new Vector2(tiles, tiles);
            if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", new Vector2(tiles, tiles));
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            return m;
        }

        /// <summary>A picture with see-through parts lying on the table (rangoli, a puddle): alpha-tested, so no sorting is needed.</summary>
        public static Material Cutout(Texture2D tex, float smoothness = 0.2f)
        {
            var m = Textured(tex, smoothness);
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 1f);  // URP Lit
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 1f);            // Standard: Cutout
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = 2450;
            return m;
        }

        static void SetSmoothness(Material m, float s)
        {
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", s);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", s);
        }
    }
}
