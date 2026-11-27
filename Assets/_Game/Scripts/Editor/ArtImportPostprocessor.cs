using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Mobile-safe import defaults for NEW art only: Art/Characters (Humanoid), Art/Imported (static models) and Art/Textures.
    /// Existing folders (Models, Commanders, UI) are never touched. Defaults apply on first import only so hand-tuned settings survive.
    /// </summary>
    internal sealed class ArtImportPostprocessor : AssetPostprocessor
    {
        private const string Characters = EditorPaths.Root + "/Art/Characters/";
        private const string Imported = EditorPaths.Root + "/Art/Imported/";
        private const string Textures = EditorPaths.Root + "/Art/Textures/";
        private const string Showcase = EditorPaths.Root + "/Art/Showcase/";

        private void OnPreprocessModel()
        {
            bool character = assetPath.StartsWith(Characters), imported = assetPath.StartsWith(Imported) || assetPath.StartsWith(Showcase);
            if (!character && !imported) return;
            var importer = (ModelImporter)assetImporter;
            if (!importer.importSettingsMissing) return; // first import only

            importer.materialImportMode = ModelImporterMaterialImportMode.None; // one shared URP material is assigned by prefab tools
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            if (character)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
            }
            else importer.importAnimation = false;
        }

        private void OnPreprocessTexture()
        {
            bool atlas = (assetPath.StartsWith(Showcase) || assetPath.StartsWith(Characters)) && (assetPath.Contains("_BaseMap") || assetPath.Contains("_Emission"));
            if (!assetPath.StartsWith(Textures) && !atlas) return;
            var importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing) return;
            if (atlas)
            {
                // Baked atlases (colour + ambient occlusion, emission): sRGB colour, 2K at most, ASTC on Android.
                int atlasSize = assetPath.Contains("/Tile/") ? 2048 : 1024;
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.maxTextureSize = atlasSize;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Compressed;
                var atlasAndroid = importer.GetPlatformTextureSettings("Android");
                atlasAndroid.overridden = true;
                atlasAndroid.maxTextureSize = atlasSize;
                atlasAndroid.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(atlasAndroid);
                return;
            }

            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            bool normal = name.Contains("normal") || name.EndsWith("_nor_gl") || name.EndsWith("_nor_dx") || name.EndsWith("_nrm");
            bool data = normal || name.Contains("rough") || name.Contains("metal") || name.Contains("_ao") || name.Contains("ambientocclusion") || name.Contains("displacement");
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !data;
            importer.maxTextureSize = 1024; // 1K default; raise per asset when justified
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = false;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
        }
    }
}
