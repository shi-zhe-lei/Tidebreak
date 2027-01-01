using UnityEditor;
using UnityEngine;

namespace Tidebreak.Tools
{
    /// <summary>Retain linear data channels and the full glyph alpha range on every target.</summary>
    sealed class RasterImporter:AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/Tidebreak/")) return;
            var imp=(TextureImporter)assetImporter;
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.sRGBTexture=assetPath.EndsWith("/Icon.png") || assetPath.EndsWith("/Coasts.png");
            // The chart packs three rows of 512 x 256 photographs. Power-of-two resampling
            // would blur fine detail and add a third to its memory footprint.
            if(assetPath.EndsWith("/Coasts.png")) imp.npotScale=TextureImporterNPOTScale.None;
            bool tiled=assetPath.EndsWith("/Roughness.png") || assetPath.Contains("/Laminate") ||
                assetPath.EndsWith("/SprayFilm.png");
            imp.wrapMode=tiled?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            imp.filterMode=FilterMode.Trilinear;
            imp.alphaSource=TextureImporterAlphaSource.FromInput;
            imp.mipmapEnabled=true;
            imp.maxTextureSize=4096;
        }
    }
}
