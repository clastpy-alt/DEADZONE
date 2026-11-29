using System.Collections.Generic;
using System.Linq;
using Deadzone.Core;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>Audio manager rules without a sound device: category volume and mute, catalogue lookup and validation, cooldown, overlap limit and clip variation.</summary>
    public sealed class AudioModelTests
    {
        private readonly List<Object> created = new List<Object>();
        private double now;

        [SetUp]
        public void SetUp() => now = 0;                  // each test starts its own clock at zero

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
            PlayerPrefs.DeleteKey("deadzone.audio.test.master");
        }

        private AudioClip Clip(string name, float seconds = 0.5f)
        {
            AudioClip clip = AudioClip.Create(name, Mathf.RoundToInt(44100 * seconds), 1, 44100, false);
            created.Add(clip);
            return clip;
        }

        private SoundCatalog Catalog(params SoundEntry[] entries)
        {
            var catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            created.Add(catalog);
            catalog.entries.AddRange(entries);
            return catalog;
        }

        private SoundEntry Entry(string id, AudioCategory category, int clips = 1, float cooldown = 0.1f, int voices = 2)
        {
            var entry = new SoundEntry { id = id, category = category, cooldownSeconds = cooldown, maxVoices = voices };
            for (int i = 0; i < clips; i++) entry.clips.Add(Clip(id + i));
            return entry;
        }

        private SoundPlayback Playback(SoundCatalog catalog, AudioSettingsModel settings = null) =>
            new SoundPlayback(catalog, settings ?? new AudioSettingsModel(), () => now);

        // ---------------------------------------------------------------- settings

        [Test]
        public void EffectiveVolume_IsMasterTimesCategory_AndMuteSilencesIt()
        {
            var settings = new AudioSettingsModel();
            settings.SetMaster(0.5f);
            settings.SetVolume(AudioCategory.Combat, 0.8f);
            Assert.AreEqual(0.4f, settings.Effective(AudioCategory.Combat), 1e-6f);
            settings.SetMuted(AudioCategory.Combat, true);
            Assert.AreEqual(0f, settings.Effective(AudioCategory.Combat));
            Assert.Greater(settings.Effective(AudioCategory.Ui), 0f, "muting one group leaves the others");
            settings.SetMuted(AudioCategory.Combat, false);
            settings.SetMasterMuted(true);
            foreach (AudioCategory c in System.Enum.GetValues(typeof(AudioCategory))) Assert.AreEqual(0f, settings.Effective(c), c.ToString());
        }

        [Test]
        public void Volumes_AreClamped_AndMusicDefaultsBelowEffects()
        {
            var settings = new AudioSettingsModel();
            settings.SetMaster(3f);
            settings.SetVolume(AudioCategory.Ui, -1f);
            Assert.AreEqual(1f, settings.Master);
            Assert.AreEqual(0f, settings.VolumeOf(AudioCategory.Ui));
            Assert.Less(AudioSettingsModel.DefaultVolume(AudioCategory.Music), AudioSettingsModel.DefaultVolume(AudioCategory.Combat));
        }

        [Test]
        public void Settings_SurviveASaveAndLoad_AndABrokenStoreFallsBackToDefaults()
        {
            const string prefix = "deadzone.audio.test.";
            var settings = new AudioSettingsModel();
            settings.SetMaster(0.3f);
            settings.SetVolume(AudioCategory.Zombie, 0.2f);
            settings.SetMuted(AudioCategory.Footsteps, true);
            settings.Save(prefix);

            var loaded = new AudioSettingsModel();
            loaded.Load(prefix);
            Assert.AreEqual(0.3f, loaded.Master, 1e-6f);
            Assert.AreEqual(0.2f, loaded.VolumeOf(AudioCategory.Zombie), 1e-6f);
            Assert.IsTrue(loaded.IsMuted(AudioCategory.Footsteps));

            var fresh = new AudioSettingsModel();
            fresh.Load("deadzone.audio.nothing.stored.");
            Assert.AreEqual(1f, fresh.Master);
            Assert.AreEqual(AudioSettingsModel.DefaultVolume(AudioCategory.Music), fresh.VolumeOf(AudioCategory.Music));
            foreach (AudioCategory c in System.Enum.GetValues(typeof(AudioCategory)))
            {
                PlayerPrefs.DeleteKey(prefix + "vol." + (int)c);
                PlayerPrefs.DeleteKey(prefix + "mute." + (int)c);
            }
            PlayerPrefs.DeleteKey(prefix + "master"); PlayerPrefs.DeleteKey(prefix + "master.muted");
        }

        // ---------------------------------------------------------------- catalogue

        [Test]
        public void TheCatalog_FindsEntriesById_AndAnEmptyOneIsValidAndSilent()
        {
            SoundCatalog catalog = Catalog(Entry("a", AudioCategory.Ui), Entry("b", AudioCategory.Combat));
            Assert.AreEqual(AudioCategory.Combat, catalog.Get("b").category);
            Assert.IsNull(catalog.Get("missing"));
            Assert.IsNull(catalog.Get(null));
            Assert.IsEmpty(catalog.Validate());
            Assert.IsNull(Playback(Catalog()).Next(SoundIds.UiClick), "no clip for the id: silent, not an error");
        }

        [Test]
        public void Validation_FindsDuplicatesMissingClipsAndBadNumbers()
        {
            SoundEntry noClip = new SoundEntry { id = "empty", category = AudioCategory.Ui };
            SoundEntry badPitch = Entry("pitch", AudioCategory.Ui); badPitch.pitchMin = 1.2f; badPitch.pitchMax = 1.0f;
            SoundEntry badVoices = Entry("voices", AudioCategory.Ui); badVoices.maxVoices = 0;
            SoundCatalog catalog = Catalog(Entry("dup", AudioCategory.Ui), Entry("dup", AudioCategory.Ui), noClip, badPitch, badVoices);
            string all = string.Join("; ", catalog.Validate());
            StringAssert.Contains("dup: duplicate id", all);
            StringAssert.Contains("empty: empty or missing clip", all);
            StringAssert.Contains("pitch: bad pitch range", all);
            StringAssert.Contains("voices: bad cooldown or voice count", all);
        }

        [Test]
        public void EveryGameSoundId_IsUniqueAndNamed()
        {
            Assert.AreEqual(SoundIds.All.Length, SoundIds.All.Distinct().Count());
            foreach (string id in SoundIds.All) StringAssert.DoesNotContain(" ", id);
            Assert.GreaterOrEqual(SoundIds.All.Length, 15, "ui, resources, buildings, combat, zombies, soldiers, footsteps and ambience are all named");
        }

        // ---------------------------------------------------------------- playback rules

        [Test]
        public void ACooldown_StopsTheSameSoundFromMachineGunning()
        {
            SoundPlayback playback = Playback(Catalog(Entry("click", AudioCategory.Ui, cooldown: 0.2f, voices: 8)));
            Assert.IsNotNull(playback.Next("click"));
            now = 0.1;
            Assert.IsNull(playback.Next("click"), "still cooling down");
            now = 0.25;
            Assert.IsNotNull(playback.Next("click"));
        }

        [Test]
        public void TheOverlapLimit_CapsHowManyCopiesPlayAtOnce_AndFreesAsTheyEnd()
        {
            SoundPlayback playback = Playback(Catalog(Entry("hit", AudioCategory.Combat, cooldown: 0f, voices: 2)));   // each clip is 0.5 s long
            Assert.IsNotNull(playback.Next("hit"));
            Assert.IsNotNull(playback.Next("hit"));
            Assert.IsNull(playback.Next("hit"), "two copies are already playing");
            now = 0.6;
            Assert.IsNotNull(playback.Next("hit"), "the first ones have ended");
        }

        [Test]
        public void MutedCategories_PlayNothing_AndVolumeFollowsTheSettings()
        {
            var settings = new AudioSettingsModel();
            SoundPlayback playback = Playback(Catalog(Entry("groan", AudioCategory.Zombie, cooldown: 0f)), settings);
            settings.SetMaster(0.5f);
            settings.SetVolume(AudioCategory.Zombie, 0.5f);
            SoundPlayback.Request request = playback.Next("groan").Value;
            Assert.AreEqual(0.25f, request.volume, 1e-6f);
            settings.SetMuted(AudioCategory.Zombie, true);
            now = 5;
            Assert.IsNull(playback.Next("groan"));
        }

        [Test]
        public void VariationsRotate_NeverTheSameClipTwiceInARow_AndPitchStaysInRange()
        {
            SoundEntry entry = Entry("step", AudioCategory.Footsteps, clips: 3, cooldown: 0f, voices: 99);
            entry.pitchMin = 0.9f; entry.pitchMax = 1.1f;
            SoundPlayback playback = Playback(Catalog(entry));
            AudioClip previous = null;
            for (int i = 0; i < 40; i++)
            {
                now = i;
                SoundPlayback.Request r = playback.Next("step").Value;
                Assert.AreNotSame(previous, r.clip, "repeat at " + i);
                Assert.That(r.pitch, Is.InRange(0.9f, 1.1f));
                previous = r.clip;
            }
        }
    }
}
