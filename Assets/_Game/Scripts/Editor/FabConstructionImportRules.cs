using System.IO;
using UnityEditor;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Import rules for the licensed Dekogon Construction props under Assets/_Game/Art/Fab/Construction (not in git).
    /// Fixes the vendor import settings and keeps them fixed on every re-import:
    /// - packed data maps (_MS metallic/smoothness, _AO, _DISP) are linear, not sRGB;
    /// - colour/normal maps max 1024 px, data maps max 512 px; Android uses ASTC 6x6;
    /// - models generate Mesh LODs at import (no extra LOD files), no animation/camera/light import.
    /// </summary>
    public sealed class FabConstructionImportRules : AssetPostprocessor
    {
        public const string Root = "Assets/_Game/Art/Fab/Construction/";
        public const int ColourMaxSize = 1024;
        public const int DataMaxSize = 512;

        private static bool InScope(string path) => path.Replace('\\', '/').StartsWith(Root);

        public static bool IsDataMap(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path).ToUpperInvariant();
            return name.EndsWith("_MS") || name.EndsWith("_AO") || name.EndsWith("_DISP");
        }

        public static bool IsNormalMap(string path) =>
            Path.GetFileNameWithoutExtension(path).ToUpperInvariant().EndsWith("_NRM");

        /// <summary>Stone Golem (TITAN HUNT prototype): only the size cap; colour space stays as the vendor's Shader Graph expects.</summary>
        public const string GolemRoot = "Assets/_Game/Art/Fab/StoneGolem/";
        public const int GolemMaxSize = 2048;

        private void OnPreprocessTexture()
        {
            if (assetPath.Replace('\\', '/').StartsWith(GolemRoot))
            {
                var golem = (TextureImporter)assetImporter;
                golem.maxTextureSize = GolemMaxSize;
                TextureImporterPlatformSettings golemAndroid = golem.GetPlatformTextureSettings("Android");
                golemAndroid.overridden = true;
                golemAndroid.maxTextureSize = GolemMaxSize;
                golemAndroid.format = TextureImporterFormat.ASTC_6x6;
                golem.SetPlatformTextureSettings(golemAndroid);
                return;
            }
            if (!InScope(assetPath)) return;
            var importer = (TextureImporter)assetImporter;
            bool data = IsDataMap(assetPath);
            if (IsNormalMap(assetPath))
            {
                importer.textureType = TextureImporterType.NormalMap;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = !data;
            }
            int max = data ? DataMaxSize : ColourMaxSize;
            importer.maxTextureSize = max;
            importer.mipmapEnabled = true;
            importer.isReadable = false;

            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = max;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
        }

        private void OnPreprocessModel()
        {
            if (!InScope(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = false;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.generateMeshLods = true;
        }
    }
}
