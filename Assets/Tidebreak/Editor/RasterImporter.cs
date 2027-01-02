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
            // Leave the uncompressed glyph atlas and its metrics pixel-identical. ETC2 is available
            // on both Android graphics APIs and preserves the independent alpha data of the maps.
            if(EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android && (tiled || assetPath.EndsWith("/Coasts.png")))
            {
                var phone=imp.GetPlatformTextureSettings("Android");
                phone.overridden=true;
                phone.maxTextureSize=1_024;
                phone.format=TextureImporterFormat.ETC2_RGBA8;
                phone.compressionQuality=65;
                imp.SetPlatformTextureSettings(phone);
            }
        }
    }
}
