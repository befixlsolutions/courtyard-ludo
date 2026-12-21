using UnityEditor;
using UnityEngine;

namespace GharGharLudo.EditorTools
{
    /// <summary>
    /// Import settings for Courtyard Ludo's painted art (Assets/GharGharLudo/Resources/CourtyardArt). The game turns
    /// these textures into sprites itself (Art.cs), so they only need to look crisp: no mipmaps on UI pieces, clamped
    /// edges, alpha kept, and high-quality compression for the large pictures. Theme table textures repeat; the goti-cut
    /// and dice sounds under audio/ import with Unity's defaults (decompressed on load, as short effects should be).
    /// </summary>
    public sealed class CourtyardArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/CourtyardArt/")) return;
            var ti = assetImporter as TextureImporter;
            if (ti == null) return;
            bool themes = path.Contains("/themes/");
            bool board3d = path.EndsWith("board/top3d.png") || path.Contains("/dice/") && path.EndsWith("_atlas.png") || themes;
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            // Table textures tile across the table; everything else is one picture with clamped edges.
            bool tiles = themes && !path.Contains("top3d_") && !path.Contains("_thumb") && !path.EndsWith("puddle.png");
            ti.wrapMode = tiles ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.mipmapEnabled = board3d;              // the 3D board and dice are seen at an angle
            ti.maxTextureSize = 2048;
            bool big = path.EndsWith("ui/bg.png") || path.Contains("/board/") || path.EndsWith("chars/family.png") || themes;
            ti.textureCompression = big || board3d ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        }
    }
}
