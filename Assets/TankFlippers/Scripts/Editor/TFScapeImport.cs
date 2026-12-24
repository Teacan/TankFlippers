using UnityEditor;
using UnityEngine;

namespace TF
{
    /// <summary>Import settings for the pictures of the aquascapes (Resources/Scape): N_* = repeating solids (alpha = height), L_* = the
    /// cut-out leaves (their mip levels keep their coverage, or distant moss would go bald). All of one kind must have the same size and
    /// format: Art/Props/NatArt.cs stacks them into arrays.</summary>
    public class TFScapeImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Scape/")) return;
            var ti = (TextureImporter)assetImporter;
            bool leaf = System.IO.Path.GetFileNameWithoutExtension(assetPath).StartsWith("L_");
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = false;
            ti.isReadable = false;
            ti.mipmapEnabled = true;
            ti.wrapMode = leaf ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.mipMapsPreserveCoverage = leaf;
            ti.alphaTestReferenceValue = 0.42f;
            ti.maxTextureSize = leaf ? 1024 : 512;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            var ps = ti.GetPlatformTextureSettings("Standalone");
            ps.overridden = true;
            ps.maxTextureSize = ti.maxTextureSize;
            ps.format = TextureImporterFormat.BC7;
            ps.compressionQuality = 50;
            ti.SetPlatformTextureSettings(ps);
        }
    }
}
