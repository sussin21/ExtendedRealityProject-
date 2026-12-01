using System;
using UnityEditor;

namespace FactorySafety.CampusEditor
{
    sealed class CampusIndustrialImport : AssetPostprocessor
    {
        const string Root = "Assets/FactoryCampus/Resources/CampusIndustry/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            var model = (ModelImporter)assetImporter;
            model.importAnimation = false;
            model.addCollider = false;
            model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            model.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            var texture = (TextureImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (name.EndsWith("_normal", StringComparison.Ordinal)) texture.textureType = TextureImporterType.NormalMap;
            if (name.EndsWith("_metallic", StringComparison.Ordinal)) texture.sRGBTexture = false;
            texture.maxTextureSize = 1024;
        }
    }
}
