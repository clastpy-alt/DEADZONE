using Deadzone.Core;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>The placeholder audio: valid samples, loop safety, scene music mapping and volume preferences.</summary>
    public sealed class AudioTests
    {
        private float savedMusic, savedSfx;

        [SetUp]
        public void SetUp()
        {
            savedMusic = PlayerPrefs.GetFloat(AudioDirector.MusicPref, AudioDirector.DefaultMusic);
            savedSfx = PlayerPrefs.GetFloat(AudioDirector.SfxPref, AudioDirector.DefaultSfx);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.SetFloat(AudioDirector.MusicPref, savedMusic);
            PlayerPrefs.SetFloat(AudioDirector.SfxPref, savedSfx);
            PlayerPrefs.Save();
        }

        private static void AssertValid(float[] samples, string name, float minSeconds, float maxSeconds)
        {
            Assert.IsNotNull(samples, name);
            float seconds = samples.Length / (float)ProceduralAudio.SampleRate;
            Assert.That(seconds, Is.InRange(minSeconds, maxSeconds), name + " length");
            foreach (float v in samples) Assert.IsTrue(!float.IsNaN(v) && !float.IsInfinity(v), name + " has a bad sample");
            float peak = ProceduralAudio.Peak(samples);
            Assert.That(peak, Is.InRange(0.05f, 1f), name + " is audible and does not clip");
        }

        [Test]
        public void EverySoundIsAudibleFiniteAndUnclipped()
        {
            AssertValid(ProceduralAudio.Click(), "click", 0.02f, 0.2f);
            AssertValid(ProceduralAudio.Reward(), "reward", 0.2f, 1f);
            AssertValid(ProceduralAudio.Error(), "error", 0.1f, 0.6f);
            AssertValid(ProceduralAudio.Impact(), "impact", 0.2f, 1f);
            AssertValid(ProceduralAudio.AmbienceLoop(), "ambience", 4f, 20f);
            AssertValid(ProceduralAudio.MenuLoop(), "menu", 4f, 30f);
            AssertValid(ProceduralAudio.CombatLoop(), "combat", 4f, 20f);
        }

        [Test]
        public void SoundsAreDeterministic()
        {
            CollectionAssert.AreEqual(ProceduralAudio.Impact(), ProceduralAudio.Impact());
            CollectionAssert.AreEqual(ProceduralAudio.AmbienceLoop(), ProceduralAudio.AmbienceLoop());
        }

        [Test]
        public void Loops_StartAndEndCloseTogetherSoTheLoopPointDoesNotClick()
        {
            foreach (float[] loop in new[] { ProceduralAudio.AmbienceLoop(), ProceduralAudio.MenuLoop(), ProceduralAudio.CombatLoop() })
            {
                float jump = Mathf.Abs(loop[loop.Length - 1] - loop[0]);
                Assert.Less(jump, 0.2f, "the seam between the last and the first sample is small");
            }
        }

        [Test]
        public void AdditionalEffects_AreAudibleAndDistinct()
        {
            float[][] clips = { ProceduralAudio.Victory(), ProceduralAudio.Defeat(), ProceduralAudio.Chest(), ProceduralAudio.Research() };
            foreach (float[] samples in clips)
            {
                Assert.Greater(samples.Length, 1000, "each effect has real duration");
                float peak = 0f;
                foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
                Assert.Greater(peak, 0.05f, "each effect is audible");
                Assert.Less(peak, 1f, "no clipping");
            }
            float difference = 0f;
            int shared = Mathf.Min(clips[0].Length, clips[1].Length);
            for (int i = 0; i < shared; i++) difference += Mathf.Abs(clips[0][i] - clips[1][i]);
            Assert.Greater(difference, 1f, "victory and defeat are different sounds");
        }

        [Test]
        public void WeatherLoops_AreAudibleAndSeamless()
        {
            foreach (float[] samples in new[] { ProceduralAudio.RainLoop(), ProceduralAudio.WindLoop() })
            {
                float peak = 0f;
                foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
                Assert.Greater(peak, 0.02f, "the weather bed is audible");
                Assert.Less(peak, 1f, "no clipping");
                float seam = Mathf.Abs(samples[samples.Length - 1] - samples[0]);
                Assert.Less(seam, 0.25f, "the loop seam is small");
            }
        }

        [Test]
        public void ClipsCanBeCreatedAndAreMarkedAsPlaceholders()
        {
            AudioClip clip = ProceduralAudio.ToClip("click", ProceduralAudio.Click());
            try
            {
                Assert.AreEqual(ProceduralAudio.SampleRate, clip.frequency);
                Assert.IsTrue(clip.name.EndsWith("_PH"));
            }
            finally { Object.DestroyImmediate(clip); }
        }

        [Test]
        public void SceneMusic_FollowsTheScene()
        {
            Assert.AreEqual(MusicTrack.Menu, AudioDirector.TrackForScene("MainMenu"));
            Assert.AreEqual(MusicTrack.Ambience, AudioDirector.TrackForScene("Base"));
            Assert.AreEqual(MusicTrack.Ambience, AudioDirector.TrackForScene("WorldMap"));
            Assert.AreEqual(MusicTrack.Combat, AudioDirector.TrackForScene("Battle"));
            Assert.AreEqual(MusicTrack.None, AudioDirector.TrackForScene("Bootstrap"));
        }

        [Test]
        public void Volumes_AreClampedAndPersistedPerDevice()
        {
            AudioDirector.MusicVolume = 5f;
            AudioDirector.SfxVolume = -3f;
            Assert.AreEqual(1f, AudioDirector.MusicVolume);
            Assert.AreEqual(0f, AudioDirector.SfxVolume);
            AudioDirector.MusicVolume = 0.25f;
            Assert.AreEqual(0.25f, AudioDirector.MusicVolume, 1e-6f);
            Assert.IsFalse(PlayerPrefs.HasKey("deadzone.audio.save"), "audio settings are not part of the save file");
        }
    }
}
