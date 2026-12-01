#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Deadzone.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// Development-build verification of the premium login screen: start the game with "-logintour &lt;folder&gt;".
    /// Waits for the MainMenu login layer, captures a real screenshot, writes tour.txt and quits.
    /// Uses an isolated save folder so the player's own progress is never touched.
    /// </summary>
    public sealed class LoginTour : MonoBehaviour
    {
        public const string Argument = "-logintour";

        private string folder;
        private readonly System.Text.StringBuilder log = new System.Text.StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, Argument);
            if (index < 0) return;
            Game.SaveDirectoryOverride = Path.Combine(Path.GetTempPath(), "deadzone-logintour-" + DateTime.UtcNow.Ticks);
            string target = index + 1 < args.Length && !args[index + 1].StartsWith("-")
                ? args[index + 1]
                : Path.Combine(Application.persistentDataPath, "logintour");
            var go = new GameObject("LoginTour");
            DontDestroyOnLoad(go);
            go.AddComponent<LoginTour>().folder = target;
        }

        private void Start() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            Directory.CreateDirectory(folder);
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline &&
                   (LoginScreenDecorator.Instance == null || !LoginScreenDecorator.Instance.IsBuilt))
                yield return null;
            yield return new WaitForSecondsRealtime(0.8f);

            bool ok = LoginScreenDecorator.Instance != null && LoginScreenDecorator.Instance.IsBuilt;
            log.AppendLine(ok ? "[OK]   Login screen built" : "[FAIL] Login screen not built");
            log.AppendLine(ok ? "[OK]   Buttons: " + LoginScreenDecorator.Instance.ButtonCount : "[FAIL] no buttons");
            if (ok)
            {
                string file = Path.Combine(folder, "01_login.png");
                ScreenCapture.CaptureScreenshot(file, Screen.height < 1920 ? 2 : 1);
                yield return new WaitForSecondsRealtime(1f);
                ok = File.Exists(file);
                log.AppendLine(ok ? "[SHOT] 01_login" : "[FAIL] screenshot missing");
            }

            if (ok)
            {
                Button server = LoginScreenDecorator.Instance.FindButton("ServerButton");
                if (server == null)
                {
                    ok = false;
                    log.AppendLine("[FAIL] no server button");
                }
                else
                {
                    server.onClick.Invoke();
                    yield return new WaitForSecondsRealtime(0.6f);
                    string sheet = Path.Combine(folder, "02_servers.png");
                    ScreenCapture.CaptureScreenshot(sheet, Screen.height < 1920 ? 2 : 1);
                    yield return new WaitForSecondsRealtime(0.8f);
                    bool sheetOk = File.Exists(sheet) && LoginScreenDecorator.Instance.SheetOpen;
                    log.AppendLine(sheetOk ? "[SHOT] 02_servers" : "[FAIL] server sheet");
                    ok &= sheetOk;
                    Button close = LoginScreenDecorator.Instance.FindButton("SheetClose");
                    close?.onClick.Invoke();
                    yield return null;
                }
            }

            log.AppendLine(ok ? "RESULT: PASS" : "RESULT: FAIL");
            File.WriteAllText(Path.Combine(folder, "tour.txt"), log.ToString());
            Debug.Log("[LOGINTOUR]\n" + log);
            Application.Quit();
        }
    }
}
#endif
