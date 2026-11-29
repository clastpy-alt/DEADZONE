#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadzone.UI
{
    /// <summary>
    /// Development-build verification of the Headquarters page in a REAL player: start the game with "-hqtour &lt;folder&gt;".
    /// Before anything loads, saves are redirected to a fresh temp folder (the player's real progress is never read or written),
    /// then the eight required states are driven through the live services, each screenshotted and checked; results go to tour.txt.
    /// Without the argument nothing happens. Not compiled into release builds.
    /// </summary>
    public sealed class HeadquartersTour : MonoBehaviour
    {
        public const string Argument = "-hqtour";
        private const string Hq = "headquarters";

        private string folder;
        private readonly StringBuilder log = new StringBuilder();
        private int failures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, Argument);
            if (index < 0) return;
            Game.SaveDirectoryOverride = Path.Combine(Path.GetTempPath(), "deadzone-hqtour-" + DateTime.UtcNow.Ticks);
            string target = index + 1 < args.Length && !args[index + 1].StartsWith("-") ? args[index + 1] : Path.Combine(Application.persistentDataPath, "hqtour");
            var go = new GameObject("HeadquartersTour");
            DontDestroyOnLoad(go);
            go.AddComponent<HeadquartersTour>().folder = target;
        }

        private void Start() => StartCoroutine(Run());

        private void Check(bool ok, string what)
        {
            if (!ok) failures++;
            log.AppendLine((ok ? "[OK]   " : "[FAIL] ") + what);
        }

        private IEnumerator Shot(string name)
        {
            for (int i = 0; i < 20; i++) yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"), Screen.height < 1920 ? 2 : 1);
            yield return new WaitForSecondsRealtime(0.6f);
            log.AppendLine("[SHOT] " + name);
        }

        private static void SetLevel(string id, int level)
        {
            BuildingInstanceData instance = Game.Buildings.GetInstance(id);
            if (instance == null) return;
            instance.level = level;
            Game.Buildings.RecalculatePower();
            GameEvents.RaiseBuildingChanged(id);
        }

        private static void Fill(long amount)
        {
            foreach (ResourceType type in new[] { ResourceType.Food, ResourceType.Wood, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold, ResourceType.Diamonds })
                Game.Wallet.Add(type, amount);
        }

        private IEnumerator Run()
        {
            Directory.CreateDirectory(folder);
            yield return new WaitForSecondsRealtime(3f);
            Game.EnsureInitialized();
            log.AppendLine("save folder (temporary): " + Game.SaveDirectoryOverride);
            SceneManager.LoadScene(SceneNames.Base);
            yield return new WaitForSecondsRealtime(5f);
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);
            Loc.SetLanguage(Language.Turkish);
            Fill(60_000);

            BuildingUpgradePanel page = HeadquartersScreen.Open();
            Check(page != null, "HQ page opens in the player");
            if (page == null) { Finish(); yield break; }
            Check(page.UpgradeButton != null && page.UpgradeButton.interactable, "upgrade possible at HQ 1");
            yield return Shot("01_hq_upgrade");

            SetLevel(Hq, 12); SetLevel("research_lab", 1); SetLevel("steel_factory", 1);
            page.Refresh();
            Check(page.GoButtons.Count > 0 && !page.UpgradeButton.interactable && !page.InstantButton.interactable, "missing requirements block both buttons and offer Go");
            yield return Shot("02_requirements_missing");

            foreach (BuildingRequirement r in Game.Upgrades.CheckUpgrade(Hq).unmetRequirements) SetLevel(r.buildingId, r.level);
            page.Refresh();
            Check(page.GoButtons.Count == 0 && page.UpgradeButton.interactable, "requirements met");
            yield return Shot("03_requirements_met");

            Game.Wallet.TrySpend(ResourceType.Food, Game.Wallet.Get(ResourceType.Food));
            page.Refresh();
            Check(!page.UpgradeButton.interactable, "short of food: upgrade disabled");
            yield return Shot("04_resources_short");

            page.ShowTable();
            page.Table?.Select(13);
            Check(page.TableOpen && page.Table.Rows.Count == 30, "30-row table");
            yield return Shot("05_info_table");
            page.CloseOverlay();

            Fill(60_000);
            long food = Game.Wallet.Get(ResourceType.Food);
            page.OnUpgrade();
            page.OnUpgrade(); // double tap: charged once
            ConstructionJobData job = Game.Upgrades.GetJob(Hq);
            Check(job != null && food - Game.Wallet.Get(ResourceType.Food) == HeadquartersProgression.Row(13).cost.Find(c => c.type == ResourceType.Food).amount, "construction started, food charged once");
            Check(Game.Buildings.GetLevel(Hq) == 12, "level unchanged while building");
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("06_active_construction");

            page.OnSpeedUp();
            Check(Game.Buildings.GetLevel(Hq) == 13 && page.BannerVisible, "finished with diamonds, completion banner");
            yield return Shot("07_instant_finish");

            SetLevel(Hq, 30);
            page.Refresh();
            Check(page.UpgradeButton == null && Game.Heroes.LevelCap == 150, "max level 30, officer cap 150");
            yield return Shot("08_max_level");
            Finish();
        }

        private void Finish()
        {
            log.AppendLine(failures == 0 ? "RESULT: PASS" : "RESULT: FAIL (" + failures + ")");
            File.WriteAllText(Path.Combine(folder, "tour.txt"), log.ToString());
            Debug.Log("[HQTOUR]\n" + log);
            Application.Quit();
        }
    }
}
#endif
