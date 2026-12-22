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
        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            var ai = assetImporter as AudioImporter;
            if (ai == null) return;
            if (path.Contains("/Resources/CourtyardArt/audio/music_"))
            {
                // Music loops (40 to 50 s, stereo): streamed from the compressed file, so only a small buffer is in memory.
                var m = ai.defaultSampleSettings;
                m.loadType = AudioClipLoadType.Streaming;
                m.compressionFormat = AudioCompressionFormat.Vorbis;
                m.quality = 0.45f;
                ai.defaultSampleSettings = m;
                ai.forceToMono = false;
                return;
            }
            if (!path.Contains("/Resources/CourtyardArt/audio/ambience_")) return;
            // Long background loops: kept compressed in memory rather than decompressed (a 16 s loop is 1.4 MB raw).
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.5f;
            ai.defaultSampleSettings = s;
            ai.forceToMono = true;
        }

        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/CourtyardArt/")) return;
            var ti = assetImporter as TextureImporter;
            if (ti == null) return;
            if (path.Contains("/places/"))
            {
                // A baked place's pictures: seen at an angle (mipmaps), clamped, no alpha, and the light is in the colour,
                // so they stay sRGB. ASTC 6x6 on Android keeps four 2048 pictures near 7 MB.
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.alphaSource = TextureImporterAlphaSource.None;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = !path.EndsWith("_thumb.png");
                ti.anisoLevel = 4;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                var android = ti.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 2048;
                android.format = path.EndsWith("ground.png") ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(android);
                return;
            }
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
