using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Equipment;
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

            // The model stands on the plinth at the standard height.
            Renderer[] renderers = screen.Model.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(renderers, "the model has meshes");
            {
                var lines = new System.Text.StringBuilder();
                foreach (Renderer r in renderers)
                {
                    Mesh mesh = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                    lines.AppendLine($"{r.name} | {r.GetType().Name} | size {r.bounds.size.x:0.00},{r.bounds.size.y:0.00},{r.bounds.size.z:0.00} | min.y {r.bounds.min.y - HeroPreviewScreen.StageOrigin.y:0.00} | verts {(mesh != null ? mesh.vertexCount : 0)} | mat {(r.sharedMaterial != null ? r.sharedMaterial.name : "-")}");
                }
                Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", "Logs"));
                File.WriteAllText(Path.Combine(Application.dataPath, "..", "Logs", "hero_preview_renderers.txt"), lines.ToString());
            }
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
            Assert.That(bounds.size.y, Is.InRange(HeroPreviewScreen.ModelHeight * 0.9f, HeroPreviewScreen.ModelHeight * 1.1f), "standard height");
            Assert.That(bounds.min.y, Is.InRange(-0.15f, 0.15f), "the feet are on the plinth");
            Assert.That(Mathf.Abs(bounds.center.x - HeroPreviewScreen.StageOrigin.x), Is.LessThan(0.6f), "centred on the stage");

            // The camera really draws into the texture: a hangar background and a lit model, not a flat black or white picture.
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

            // Turning and zooming.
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

            // Equipment and entry.
            string worn = Loc.T(Game.EquipDb.Get(weapon.definitionId).nameKey);
            StringAssert.Contains(worn, screen.EquipmentSummary, "the worn weapon is listed");
            StringAssert.Contains(Loc.T("heropreview.empty"), screen.EquipmentSummary, "the empty slots say so");

            // Closing removes the stage, the texture and the overlay.
            HeroPreviewScreen.Close();
            yield return null;
            Assert.IsNull(HeroPreviewScreen.Current);
            Assert.IsNull(GameObject.Find("HeroPreviewStage"), "the stage is gone");
            Assert.IsNull(GameObject.Find("HeroPreview"), "the overlay is gone");
        }

        [UnityTest]
        public IEnumerator ThePortraitOnTheHeroScreen_OpensThePreview()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);

            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            FeatureRouter.Open(HudFeature.Heroes);
            yield return null;
            panel.GetComponentsInChildren<HeroRowView>(false).First(r => r.gameObject.activeInHierarchy).Button.onClick.Invoke();
            yield return null;

            Transform tag = panel.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "PreviewTag");
            Assert.IsNotNull(tag, "the portrait carries a 3D tag so the preview can be found");
            Button portrait = tag.GetComponentInParent<Button>();
            Assert.IsNotNull(portrait);
            Assert.IsNull(HeroPreviewScreen.Current);
            portrait.onClick.Invoke();
            yield return null;
            Assert.IsNotNull(HeroPreviewScreen.Current, "tapping the portrait opens the 3D preview");
            Assert.IsNotNull(HeroPreviewScreen.Current.HeroId);

            // A picture of the whole overlay at 1080x1920 for a visual check.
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
    }
}
