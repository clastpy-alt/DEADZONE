using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace Deadzone.Core
{
    /// <summary>Result of one measurement run. Frame times are in milliseconds.</summary>
    [Serializable]
    public sealed class PerformanceReport
    {
        public string note = "Measured on THIS machine only. A PC/editor number is not a mobile device measurement.";
        public string platform;
        public string device;
        public string gpu;
        public int systemMemoryMb;
        public string resolution;
        public string quality;
        public string scene;
        public int frames;
        public float seconds;
        public float averageFps;
        public float averageMs;
        public float p50Ms;
        public float p95Ms;
        public float p99Ms;
        public float worstMs;
        public float allocatedMb;
        public float monoHeapMb;

        /// <summary>Pure statistics over frame times (testable without a running game).</summary>
        public static PerformanceReport FromFrameTimes(IList<float> frameMs)
        {
            var report = new PerformanceReport { frames = frameMs.Count };
            if (frameMs.Count == 0) return report;
            var sorted = new List<float>(frameMs);
            sorted.Sort();
            float sum = 0f;
            foreach (float ms in frameMs) sum += ms;
            report.seconds = sum / 1000f;
            report.averageMs = sum / frameMs.Count;
            report.averageFps = report.averageMs > 0f ? 1000f / report.averageMs : 0f;
            report.p50Ms = Percentile(sorted, 0.50f);
            report.p95Ms = Percentile(sorted, 0.95f);
            report.p99Ms = Percentile(sorted, 0.99f);
            report.worstMs = sorted[sorted.Count - 1];
            return report;
        }

        public static float Percentile(List<float> sorted, float p)
        {
            if (sorted.Count == 0) return 0f;
            int index = Mathf.Clamp(Mathf.CeilToInt(p * sorted.Count) - 1, 0, sorted.Count - 1);
            return sorted[index];
        }
    }

    /// <summary>
    /// Opt-in frame-time probe for playtest builds. Start the game with "-perfprobe SECONDS" (optional "-perfscene Base" and "-perfquit") and it writes
    /// perf_report.json to the persistent data folder. Without the argument it does nothing at all.
    /// </summary>
    public static class PerformanceProbe
    {
        public const string Argument = "-perfprobe";
        public const string ReportFile = "perf_report.json";

        public static string ReportPath => Path.Combine(Application.persistentDataPath, ReportFile);

        public static string ArgumentValue(string[] args, string name)
        {
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }

        public static bool HasFlag(string[] args, string name) => Array.IndexOf(args, name) >= 0;

        /// <summary>Optional "-perfquality low|medium|high" so the same build can be measured per graphics preset.</summary>
        public static bool TryQuality(string value, out Deadzone.Visuals.GraphicsQuality quality)
        {
            quality = Deadzone.Visuals.GraphicsQuality.Medium;
            if (string.IsNullOrWhiteSpace(value)) return false;
            return Enum.TryParse(value, true, out quality) && Enum.IsDefined(typeof(Deadzone.Visuals.GraphicsQuality), quality);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            if (!Application.isPlaying) return;
            string[] args = Environment.GetCommandLineArgs();
            string seconds = ArgumentValue(args, Argument);
            if (seconds == null || !float.TryParse(seconds, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float duration) || duration <= 0f) return;

            var go = new GameObject("[PerformanceProbe]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>().Begin(duration, ArgumentValue(args, "-perfscene"), HasFlag(args, "-perfquit"), ArgumentValue(args, "-perftab"), ArgumentValue(args, "-perfshot"), ArgumentValue(args, "-perfquality"));
        }

        private sealed class Runner : MonoBehaviour
        {
            public void Begin(float duration, string scene, bool quit, string tab, string shot, string quality = null) => StartCoroutine(Run(duration, scene, quit, tab, shot, quality));

            private IEnumerator Run(float duration, string scene, bool quit, string tab, string shot, string quality)
            {
                yield return new WaitForSecondsRealtime(3f); // let the first scene settle
                if (TryQuality(quality, out Deadzone.Visuals.GraphicsQuality preset))
                {
                    Game.EnsureInitialized();
                    Deadzone.Visuals.GraphicsSettingsService.Set(preset, false);
                    yield return new WaitForSecondsRealtime(0.5f);
                }
                if (!string.IsNullOrEmpty(scene))
                {
                    Game.EnsureInitialized();
                    SceneManager.LoadScene(scene);
                    yield return new WaitForSecondsRealtime(4f);
                }

                if (tab == "Loading" && Deadzone.UI.LoadingOverlay.Instance != null) // screenshot helper for the loading screen (09.17)
                {
                    Deadzone.UI.LoadingOverlay.Instance.Show("loading.status.scene", 0.62f);
                    yield return new WaitForSecondsRealtime(1f);
                }
                else if (tab == "Headquarters") // HQ V1 premium screen, read-only: it only opens the screen, the save is not changed
                {
                    Game.EnsureInitialized();
                    Deadzone.UI.HeadquartersScreen.Open();
                    yield return new WaitForSecondsRealtime(2f);
                }
                else if (!string.IsNullOrEmpty(tab) && Enum.TryParse(tab, out Deadzone.UI.MilitaryPanel.Tab panelTab))
                {
                    Game.EnsureInitialized();
                    Deadzone.UI.MilitaryPanel.Open(panelTab);
                    yield return new WaitForSecondsRealtime(2f);
                }

                var frames = new List<float>(4096);
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    yield return null;
                    float ms = Time.unscaledDeltaTime * 1000f;
                    frames.Add(ms);
                    elapsed += Time.unscaledDeltaTime;
                }

                if (!string.IsNullOrEmpty(shot))
                {
                    // Screenshot of what the player sees (used to check layouts without a person at the screen).
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(shot);
                    yield return new WaitForSecondsRealtime(1f);
                }

                PerformanceReport report = PerformanceReport.FromFrameTimes(frames);
                report.platform = Application.platform.ToString() + (Debug.isDebugBuild ? " (development build)" : "");
                report.device = SystemInfo.deviceModel;
                report.gpu = SystemInfo.graphicsDeviceName;
                report.systemMemoryMb = SystemInfo.systemMemorySize;
                report.resolution = Screen.width + "x" + Screen.height;
                report.quality = Deadzone.Visuals.GraphicsSettingsService.Current + (Deadzone.Visuals.GraphicsSettingsService.FrameRateChoice > 0 ? " @" + Deadzone.Visuals.GraphicsSettingsService.FrameRateChoice + "fps" : "");
                report.scene = SceneManager.GetActiveScene().name + (string.IsNullOrEmpty(tab) ? "" : " + panel " + tab);
                report.allocatedMb = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
                report.monoHeapMb = Profiler.GetMonoUsedSizeLong() / (1024f * 1024f);

                try { File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true)); }
                catch (Exception ex) { Debug.LogError("[PerformanceProbe] could not write the report: " + ex.Message); }
                Debug.Log("[PerformanceProbe] " + JsonUtility.ToJson(report));
                if (quit) Application.Quit();
            }
        }
    }
}
