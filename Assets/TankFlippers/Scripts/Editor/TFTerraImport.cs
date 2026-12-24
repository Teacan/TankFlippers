using UnityEditor;
using UnityEngine;

namespace TF
{
    /// <summary>Import settings for the pictures that come with the Blender models (Resources/Terra): animal skins, the repeating
    /// wall and floor tiles (TW*, TF*) and the posters (TP*).</summary>
    public class TFTerraImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Terra/")) return;
            var ti = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool tile = n.StartsWith("TW") || n.StartsWith("TF") || n.StartsWith("TP");
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.isReadable = false;
            ti.mipmapEnabled = true;
            ti.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = tile ? 4 : 1;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
