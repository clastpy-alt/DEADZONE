using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// One-click Windows playtest build: Builds/Windows/Playtest/DEADZONE.exe (x64, development, 540x960 portrait window).
    /// The new build is made in a staging folder and replaces the working one only when it succeeded; a failed build keeps the old version.
    /// Save files live in the user profile (persistentDataPath), never in the build folder, so progress survives every update.
    /// Batch mode: Unity -batchmode -quit -projectPath . -executeMethod Deadzone.EditorTools.WindowsBuildTools.BuildPlaytestBatch
    /// </summary>
    public static class WindowsBuildTools
    {
        public const string PlaytestFolder = "Builds/Windows/Playtest";
        private const string StagingFolder = "Builds/Windows/_Staging";
        private const string PreviousFolder = "Builds/Windows/_Previous";
        public const string ExeName = "DEADZONE.exe";
        public const string IconPath = "Assets/_Game/Art/UI/AppIcon_PH.png";

        [MenuItem("Tools/DEADZONE/Build Windows Playtest", priority = 40)]
        public static void BuildPlaytestMenu() => Build();

        public static void BuildPlaytestBatch() => EditorApplication.Exit(Build() ? 0 : 1);

        /// <summary>Builds without installing: the external recovery runner must smoke-test staging before replacing the working player.</summary>
        public static void BuildStagedBatch() => EditorApplication.Exit(Build(false) ? 0 : 1);

        public static bool Build(bool promote = true)
        {
            try
            {
                ConfigurePlayer();
                string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                if (scenes.Length == 0 || !scenes[0].EndsWith("Bootstrap.unity", StringComparison.Ordinal))
                {
                    Debug.LogError("[DEADZONE] Build scenes must start with Bootstrap.unity (Tools > DEADZONE > Setup Phase 01).");
                    return false;
                }

                if (Directory.Exists(StagingFolder)) Directory.Delete(StagingFolder, true);
                Directory.CreateDirectory(StagingFolder);

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = StagingFolder + "/" + ExeName,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.Development
                };
                BuildReport report;
                using (LicensedBuildGuard.Exclude())   // DZ-024: licence-unverified licensed sets stay out of the build
                    report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError("[DEADZONE] Windows build FAILED (" + report.summary.totalErrors + " errors). The previous playtest build was kept.");
                    return false;
                }

                if (promote && !Promote()) return false;
                string outputFolder = promote ? PlaytestFolder : StagingFolder;
                Debug.Log("[DEADZONE] Windows playtest build OK: " + outputFolder + "/" + ExeName + " v" + Application.version + ", "
                    + report.summary.totalSize / (1024 * 1024) + " MB, " + (int)report.summary.totalTime.TotalSeconds + " s.");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[DEADZONE] Windows build failed, previous build kept: " + ex.Message);
                return false;
            }
        }

        /// <summary>Swaps staging into place. Any problem (for example the game is still running) restores the previous build.</summary>
        private static bool Promote()
        {
            if (Directory.Exists(PreviousFolder)) Directory.Delete(PreviousFolder, true);
            bool hadOld = Directory.Exists(PlaytestFolder);
            try
            {
                if (hadOld) Directory.Move(PlaytestFolder, PreviousFolder);
                Directory.Move(StagingFolder, PlaytestFolder);
                if (Directory.Exists(PreviousFolder)) Directory.Delete(PreviousFolder, true);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[DEADZONE] Could not replace the playtest build (is DEADZONE.exe still running?): " + ex.Message);
                if (hadOld && !Directory.Exists(PlaytestFolder) && Directory.Exists(PreviousFolder)) Directory.Move(PreviousFolder, PlaytestFolder);
                return false;
            }
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultIsNativeResolution = false;

            EnsureIcon();
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new[] { icon }, IconKind.Application);
        }

        /// <summary>No DEADZONE logo exists yet, so a placeholder icon is generated once (listed in ASSET_REGISTER.md). Replace the file to change the icon.</summary>
        private static void EnsureIcon()
        {
            if (File.Exists(IconPath)) return;
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var background = new Color(0.063f, 0.078f, 0.098f, 1f);
            var gold = new Color(0.831f, 0.686f, 0.388f, 1f);
            var green = new Color(0.275f, 0.341f, 0.267f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - size / 2f) / (size / 2f);
                    float dy = Mathf.Abs(y - size / 2f) / (size / 2f);
                    float edge = dx * 0.866f + dy * 0.5f;
                    bool hex = edge < 0.82f && dx < 0.76f;
                    bool rim = hex && (edge > 0.72f || dx > 0.66f);
                    bool bar = x > 80 && x < 112 && y > 58 && y < 198;
                    float bx = (x - 112f) / 76f;
                    float by = (y - 128f) / 70f;
                    float hx = (x - 112f) / 44f;
                    float hy = (y - 128f) / 34f;
                    bool bowl = x >= 112 && x < 188 && bx * bx + by * by < 1f && !(hx * hx + hy * hy < 1f);
                    Color c = !hex ? background : (bar || bowl || rim) ? gold : green;
                    texture.SetPixel(x, y, c);
                }
            }
            texture.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
            File.WriteAllBytes(IconPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(IconPath);
        }
    }
}
