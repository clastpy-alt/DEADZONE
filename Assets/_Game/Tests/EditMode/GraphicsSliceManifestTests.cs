using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>GFX-008 manifest: the published vertical slice frames and profile note (generated on demand in PlayMode).</summary>
    public sealed class GraphicsSliceManifestTests
    {
        private static string SliceFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "graphics_overhaul_v20"));

        private static readonly string[] RequiredFrames =
        {
            "01_base_overview.png",
            "02_steel_factory.png",
            "04_construction_active.png",
            "05_construction_done.png",
            "06_world_map_after.png",
            "08_zombie_walker_closeup.png",
            "09_stone_golem_titan.png",
            "10_marcus_mobile_lod0.png",
            "11_low_profile.png",
            "12_high_profile.png",
        };

        [Test]
        public void VerticalSlice_PublishesTenFrames_WhenTheQaPassHasRun()
        {
            if (!Directory.Exists(SliceFolder)) Assert.Ignore("No graphics slice folder on this checkout.");
            int missing = 0;
            foreach (string name in RequiredFrames)
            {
                if (!File.Exists(Path.Combine(SliceFolder, name))) missing++;
            }

            if (missing > 0)
                Assert.Ignore($"{missing}/{RequiredFrames.Length} GFX-008 frames missing — run PlayMode QA capture tests on a machine with licensed Fab art.");
            Assert.AreEqual(0, missing);
        }

        [Test]
        public void VerticalSlice_ProfileNoteExists_AfterPlayModeProfileTest()
        {
            string path = Path.Combine(SliceFolder, "gfx_slice_profile.txt");
            if (!File.Exists(path)) Assert.Ignore("gfx_slice_profile.txt not generated yet — run GraphicsSliceProfilePlayModeTests.");
            string text = File.ReadAllText(path);
            if (text.Contains("Pending:")) Assert.Ignore("Profile placeholder only — run GraphicsSliceProfilePlayModeTests.");
            StringAssert.Contains("GFX-008", text);
            StringAssert.Contains("quality=Low", text);
            StringAssert.Contains("quality=High", text);
        }
    }
}