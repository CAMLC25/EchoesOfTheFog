using UnityEditor;
using UnityEngine;

namespace OddfolkUI.Editor
{
    public sealed class OddfolkMaterialImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var vellum = assetPath.EndsWith("/Resources/OddfolkUI/VellumSkinNeutral.png", System.StringComparison.Ordinal);
            var grain = assetPath.EndsWith("/Resources/OddfolkUI/SatinMicrograin.jpg", System.StringComparison.Ordinal);
            var mineral = assetPath.EndsWith("/Resources/OddfolkUI/MineralSatinGrain.png", System.StringComparison.Ordinal);
            var backdrop = assetPath.EndsWith("/Resources/OddfolkUI/LastLightPastelScene.png", System.StringComparison.Ordinal);
            var tool = assetPath.EndsWith("/Resources/OddfolkUI/LanternTool.png", System.StringComparison.Ordinal)
                || assetPath.EndsWith("/Resources/OddfolkUI/OldKeyTool.png", System.StringComparison.Ordinal)
                || assetPath.EndsWith("/Resources/OddfolkUI/SeedPouchTool.png", System.StringComparison.Ordinal);
            var expedition = OddfolkExpeditionTextures.TryGetAlpha(assetPath, out var expeditionAlpha);
            if (!vellum && !grain && !mineral && !backdrop && !tool && !expedition) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.alphaSource = vellum || tool || expeditionAlpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = vellum || tool || expeditionAlpha;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = grain || mineral ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.sRGBTexture = true;
        }
    }
}
