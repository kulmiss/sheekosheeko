using System;
using UnityEditor;
using UnityEngine;

namespace Sheeko.EditorTools
{
    /// <summary>Import settings by folder, so a new picture or recording is right without touching the Inspector.</summary>
    public sealed class ImportRules : AssetPostprocessor
    {
        const string Art = Folders.Root + "/Art/", Audio = Folders.Root + "/Audio/";

        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Art, StringComparison.Ordinal)) return;
            var t = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(Art + "Icon/", StringComparison.Ordinal))
            {
                t.textureType = TextureImporterType.Default;
                t.mipmapEnabled = false;
                t.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = SpriteImportMode.Single;
            t.spritePixelsPerUnit = 100;
            t.alphaIsTransparency = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.maxTextureSize = 2048;
            t.npotScale = TextureImporterNPOTScale.None;
            // drawings are often shown smaller than they are, and shimmer without mip maps
            t.mipmapEnabled = !assetPath.StartsWith(Art + "Land/", StringComparison.Ordinal);

            var settings = new TextureImporterSettings();
            t.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            t.SetTextureSettings(settings);
            if (assetPath.EndsWith("/round.png", StringComparison.Ordinal)) t.spriteBorder = new Vector4(62, 62, 62, 62);

            // a compressed sky shows bands and a compressed glow shows blocks, and both are small
            var soft = assetPath.StartsWith(Art + "Land/sky_", StringComparison.Ordinal) || assetPath.EndsWith("/glow.png", StringComparison.Ordinal);
            t.textureCompression = soft ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            foreach (var platform in new[] { "Android", "iPhone" })
                if (soft) t.ClearPlatformTextureSettings(platform);
                else t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_6x6 });
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Audio, StringComparison.Ordinal)) return;
            var a = (AudioImporter)assetImporter;
            a.forceToMono = true;
            var s = a.defaultSampleSettings;
            if (assetPath.StartsWith(Audio + "Music/", StringComparison.Ordinal))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.5f;
                a.loadInBackground = true;
            }
            else if (assetPath.StartsWith(Audio + "Voice/", StringComparison.Ordinal))
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
            }
            else
            {
                // effects must start at once
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
            }
            a.defaultSampleSettings = s;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!Any(imported) && !Any(deleted) && !Any(moved) && !Any(movedFrom)) return;
            EditorApplication.delayCall -= LibraryBuilder.RefreshIfPresent;
            EditorApplication.delayCall += LibraryBuilder.RefreshIfPresent;
        }

        static bool Any(string[] paths)
        {
            foreach (var p in paths)
                foreach (var f in Folders.Sources)
                    if (p.StartsWith(f + "/", StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
