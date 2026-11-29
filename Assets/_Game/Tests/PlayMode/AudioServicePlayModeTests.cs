using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>The real audio service: ids with a clip play through their category source, silent ids do nothing, a finished construction and a button click play their sounds.</summary>
    public sealed class AudioServicePlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private SoundCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-audio-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            if (GameRuntime.Audio != null) GameRuntime.Audio.UseCatalog(null);               // back to the shipped catalogue before the test one goes
            if (catalog != null) UnityEngine.Object.DestroyImmediate(catalog);
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static SoundEntry Entry(string id, AudioCategory category)
        {
            var entry = new SoundEntry { id = id, category = category, cooldownSeconds = 0f, maxVoices = 8 };
            entry.clips.Add(AudioClip.Create("test_" + id, 4410, 1, 44100, false));
            return entry;
        }

        [UnityTest]
        public IEnumerator SoundsPlayByIdThroughTheirCategory_SilentIdsAndMutedGroupsDoNothing_AndGameEventsAndButtonsPlay()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;

            AudioService audio = GameRuntime.Audio;
            Assert.IsNotNull(audio, "the runtime host creates the audio service");
            catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            catalog.entries.Add(Entry(SoundIds.UiClick, AudioCategory.Ui));
            catalog.entries.Add(Entry(SoundIds.BuildingUpgradeDone, AudioCategory.Building));
            catalog.entries.Add(Entry(SoundIds.ZombieGroan, AudioCategory.Zombie));
            audio.UseCatalog(catalog);
            audio.Settings.SetMaster(1f);
            foreach (AudioCategory c in Enum.GetValues(typeof(AudioCategory))) { audio.Settings.SetMuted(c, false); }
            int before = audio.PlayedCount;

            Assert.IsTrue(audio.Play(SoundIds.ZombieGroan));
            Assert.AreEqual("Audio_Zombie", audio.transform.Cast<Transform>().Select(t => t.name).FirstOrDefault(n => n == "Audio_Zombie"), "one source per category is created on first use");
            Assert.IsFalse(audio.Play(SoundIds.SoldierShot), "an id without a clip is a silent no-op");
            audio.Settings.SetMuted(AudioCategory.Zombie, true);
            Assert.IsFalse(audio.Play(SoundIds.ZombieGroan), "a muted group stays silent");
            audio.Settings.SetMuted(AudioCategory.Zombie, false);
            Assert.AreEqual(before + 1, audio.PlayedCount);

            GameEvents.RaiseConstructionCompleted("headquarters", 2);
            Assert.AreEqual(SoundIds.BuildingUpgradeDone, audio.LastPlayedId, "a finished construction plays its sound");

            var clickable = new GameObject("ClickProbe", typeof(RectTransform), typeof(ButtonPressAnimator));
            ExecuteEvents.Execute(clickable, new PointerEventData(EventSystem.current ?? new GameObject("ES", typeof(EventSystem)).GetComponent<EventSystem>()), ExecuteEvents.pointerClickHandler);
            Assert.AreEqual(SoundIds.UiClick, audio.LastPlayedId, "a button click plays the click sound");
            UnityEngine.Object.Destroy(clickable);
        }

        [UnityTest]
        public IEnumerator TheShippedCatalog_IsValid_AndMasterVolumeScalesMusic()
        {
            yield return null;
            GameRuntime.EnsureExists();
            AudioService audio = GameRuntime.Audio;
            Assert.IsNotNull(audio);
            Assert.IsEmpty(SoundCatalog.Load().Validate(), "the repository catalogue is empty or valid");
            audio.Settings.SetMasterMuted(false);
            audio.Settings.SetMaster(0.5f);
            audio.Settings.SetVolume(AudioCategory.Music, 0.8f);
            Assert.AreEqual(0.4f, audio.MusicVolume, 1e-6f);
            audio.Settings.SetMaster(1f);
            audio.Settings.SetVolume(AudioCategory.Music, AudioSettingsModel.DefaultVolume(AudioCategory.Music));
        }
    }
}
