using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Equipment;
using Deadzone.Heroes;
using Deadzone.Inventory;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// Premium hero screen: the 3D preview builds a real stage, the model stands on the plinth at the standard height, the camera really draws (not a black texture),
    /// dragging turns the model, zoom stays inside its limits, the worn equipment is listed, the portrait button opens it and closing removes everything.
    /// </summary>
    public sealed class HeroPreviewPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private Camera shotCamera;
        private RenderTexture shotTexture;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-heropreview-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            HeroPreviewScreen.Close();
            if (shotCamera != null) UnityEngine.Object.Destroy(shotCamera.gameObject);
            if (shotTexture != null) shotTexture.Release();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static void Save(Texture2D texture, string name)
        {
            try
            {
                string folder = Path.Combine(Application.dataPath, "..", "Logs", "tour");
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            }
            catch (Exception) { /* a picture is a bonus */ }
        }

        private static Texture2D Read(RenderTexture rt)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            return texture;
        }

        [UnityTest]
        public IEnumerator ThePreview_BuildsAStage_DrawsTheModel_TurnsZoomsListsEquipment_AndCleansUp()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);

            EquipmentInstanceData weapon = Game.Player.equipment.Find(e => Game.EquipDb.Get(e.definitionId).slot == EquipmentSlot.Weapon);
            Assert.AreEqual(EquipmentResult.Success, Game.Equipment.Equip("marcus", weapon.instanceId));

            HeroPreviewScreen screen = HeroPreviewScreen.Open("marcus");
            Assert.IsNotNull(screen, "the hero has a model prefab and the preview opens");
            for (int i = 0; i < 6; i++) yield return null;

            Renderer[] renderers = screen.Model.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(renderers, "the model has meshes");
            Assert.IsEmpty(renderers.Where(r => r.name.ToLowerInvariant().StartsWith("icosphere")), "the stray default Icosphere of the commander FBX is not part of the preview");
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
            Assert.That(bounds.size.y, Is.InRange(HeroPreviewScreen.ModelHeight * 0.9f, HeroPreviewScreen.ModelHeight * 1.1f), "standard height");
            Assert.That(bounds.min.y, Is.InRange(-0.15f, 0.15f), "the feet are on the plinth");
            Assert.That(Mathf.Abs(bounds.center.x - HeroPreviewScreen.StageOrigin.x), Is.LessThan(0.6f), "centred on the stage");

            Assert.AreEqual(HeroPreviewScreen.TextureWidth, screen.Texture.width);
            Texture2D picture = Read(screen.Texture);
            Color[] pixels = picture.GetPixels();
            float min = 1f, max = 0f; int bright = 0;
            foreach (Color c in pixels)
            {
                float v = (c.r + c.g + c.b) / 3f;
                min = Mathf.Min(min, v); max = Mathf.Max(max, v);
                if (v > 0.12f) bright++;
            }
            Save(picture, "hero_preview_marcus");
            Assert.Greater(max - min, 0.15f, "the picture has contrast");
            Assert.Greater(bright / (float)pixels.Length, 0.03f, "the model and the stage are lit");
            UnityEngine.Object.Destroy(picture);

            float yaw = screen.Yaw;
            screen.Rotate(90f);
            Assert.AreEqual(Mathf.Repeat(yaw + 90f, 360f), screen.Yaw, 0.01f);
            Assert.AreEqual(screen.Yaw, screen.Model.transform.eulerAngles.y, 0.5f, "the model follows");
            float farDistance = Vector3.Distance(screen.StageCamera.transform.position, screen.Model.transform.position);
            screen.ZoomBy(5f);
            Assert.AreEqual(1f, screen.Zoom, "zoom stops at its limit");
            Assert.Less(Vector3.Distance(screen.StageCamera.transform.position, screen.Model.transform.position), farDistance, "zooming in brings the camera closer");
            screen.ZoomBy(-5f);
            Assert.AreEqual(0f, screen.Zoom);

            string worn = Loc.T(Game.EquipDb.Get(weapon.definitionId).nameKey);
            StringAssert.Contains(worn, screen.EquipmentSummary, "the worn weapon is listed");
            StringAssert.Contains(Loc.T("heropreview.empty"), screen.EquipmentSummary, "the empty slots say so");

            HeroPreviewScreen.Close();
            yield return null;
            Assert.IsNull(HeroPreviewScreen.Current);
            Assert.IsNull(GameObject.Find("HeroPreviewStage"), "the stage is gone");
            Assert.IsNull(GameObject.Find("HeroPreview"), "the overlay is gone");
        }

        [UnityTest]
        public IEnumerator MarcusDetail_ShowsFourAbilities_ClassWeapon_AndNavigatesToHeadquarters()
        {
            var load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);
            var screen = HeroPreviewScreen.Open("marcus");
            screen.SelectTab(HeroPreviewScreen.DetailTab.Abilities);
            yield return null;
            for (int i = 0; i < 4; i++) Assert.IsNotNull(screen.Content.Find("Ability" + i));
            screen.SelectTab(HeroPreviewScreen.DetailTab.Parts);
            yield return null;
            Assert.IsTrue(screen.Content.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text == Loc.T("equip.weapon.class.0")));
            Game.Heroes.Get("marcus").level = Game.Heroes.LevelCap;
            screen.SelectTab(HeroPreviewScreen.DetailTab.Stats);
            yield return null;
            var go = screen.Content.GetComponentsInChildren<Button>().Single(b => b.GetComponentInChildren<TMPro.TMP_Text>().text == Loc.T("herodetail.go"));
            go.onClick.Invoke();
            yield return null;
            Assert.IsNull(HeroPreviewScreen.Current);
            Assert.IsNotNull(BuildingSelectionController.Current);
            Assert.AreEqual(BuildingType.Headquarters, BuildingSelectionController.Current.Definition.type);
        }

        [UnityTest]
        public IEnumerator TappingAnOwnedHeroCard_OpensTheFullScreenDetail_WithThreeTabs()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);

            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            FeatureRouter.Open(HudFeature.Heroes);
            yield return null;
            Assert.IsNull(HeroPreviewScreen.Current);
            panel.GetComponentsInChildren<HeroCardTile>(false).First(r => r.gameObject.activeInHierarchy).Button.onClick.Invoke();
            yield return null;
            Assert.IsNotNull(HeroPreviewScreen.Current, "tapping an owned hero card opens the full-screen 3D detail");
            Assert.IsNotNull(HeroPreviewScreen.Current.HeroId);
            Assert.AreEqual(HeroPreviewScreen.DetailTab.Stats, HeroPreviewScreen.Current.CurrentTab, "the statistics tab is the first one");

            foreach (HeroPreviewScreen.DetailTab tab in new[] { HeroPreviewScreen.DetailTab.Abilities, HeroPreviewScreen.DetailTab.Parts, HeroPreviewScreen.DetailTab.Stats })
            {
                HeroPreviewScreen.Current.SelectTab(tab);
                yield return null;
                Assert.Greater(HeroPreviewScreen.Current.Content.childCount, 0, tab + " tab has content");
            }
            Assert.AreEqual(HeroRules.LevelCapFor(1), Game.Heroes.LevelCap, "a fresh base (headquarters level 1) allows hero level 5");

            shotCamera = new GameObject("HeroPreviewShotCamera").AddComponent<Camera>();
            shotCamera.orthographic = true;
            shotCamera.clearFlags = CameraClearFlags.SolidColor;
            shotCamera.backgroundColor = Color.black;
            shotTexture = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            shotCamera.targetTexture = shotTexture;
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = shotCamera;
                canvas.planeDistance = 1f;
            }
            for (int i = 0; i < 6; i++) yield return null;
            Texture2D whole = Read(shotTexture);
            Save(whole, "hero_preview_screen");
            UnityEngine.Object.Destroy(whole);
        }

        [UnityTest]
        public IEnumerator AbilityBook_RaisesMarcusSkill_WhenLevelAndStarsAllow()
        {
            var load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);

            HeroInstanceData hero = Game.Heroes.Get("marcus");
            hero.stars = 1;
            hero.level = 4;
            int cost = Game.HeroProgression.Config.SkillBookCost(2);
            Game.Inventory.Add(HeroProgressionService.AbilityBookId, cost);
            int booksBefore = Game.Inventory.Count(HeroProgressionService.AbilityBookId);
            Assert.AreEqual(1, hero.SkillLevel("rally_cry"));

            var screen = HeroPreviewScreen.Open("marcus");
            screen.SelectTab(HeroPreviewScreen.DetailTab.Abilities);
            yield return null;
            var raise = screen.Content.GetComponentsInChildren<Button>()
                .First(b => b.interactable && b.GetComponentInChildren<TMPro.TMP_Text>()?.text == Loc.T("hero.skill.raise"));
            raise.onClick.Invoke();
            yield return null;

            Assert.AreEqual(2, hero.SkillLevel("rally_cry"));
            Assert.AreEqual(booksBefore - cost, Game.Inventory.Count(HeroProgressionService.AbilityBookId));
            HeroPreviewScreen.Close();
        }

        [UnityTest]
        public IEnumerator NonMarcus_AbilitiesTab_ShowsComingSoon_InTurkishAndEnglish()
        {
            var load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);

            foreach (Language language in new[] { Language.Turkish, Language.English })
            {
                Game.SetLanguage(language);
                var screen = HeroPreviewScreen.Open("raven");
                screen.SelectTab(HeroPreviewScreen.DetailTab.Abilities);
                yield return null;
                Assert.IsTrue(screen.Content.GetComponentsInChildren<TMPro.TMP_Text>()
                    .Any(t => t.text == Loc.T("herodetail.coming")), language.ToString());

                shotCamera = new GameObject("HeroDetailShot").AddComponent<Camera>();
                shotCamera.orthographic = true;
                shotCamera.clearFlags = CameraClearFlags.SolidColor;
                shotCamera.backgroundColor = Color.black;
                shotTexture = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
                shotCamera.targetTexture = shotTexture;
                foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
                {
                    if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = shotCamera;
                    canvas.planeDistance = 1f;
                }
                for (int i = 0; i < 4; i++) yield return null;
                Texture2D shot = Read(shotTexture);
                try
                {
                    string folder = Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "hero_detail");
                    Directory.CreateDirectory(folder);
                    File.WriteAllBytes(Path.Combine(folder, "raven_abilities_" + (language == Language.Turkish ? "tr" : "en") + ".png"), shot.EncodeToPNG());
                }
                catch (Exception) { /* optional */ }
                UnityEngine.Object.Destroy(shot);
                HeroPreviewScreen.Close();
                if (shotCamera != null) UnityEngine.Object.Destroy(shotCamera.gameObject);
                shotCamera = null;
                if (shotTexture != null) shotTexture.Release();
                shotTexture = null;
                yield return null;
            }
        }
    }
}