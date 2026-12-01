using Deadzone.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    public sealed class SoundServiceTests
    {
        private GameObject go;
        private SoundService sound;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("SoundServiceTest");
            sound = go.AddComponent<SoundService>();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(SoundService.VolumeKeyPrefix + SoundChannel.Sfx);
            PlayerPrefs.DeleteKey(SoundService.MuteKeyPrefix + SoundChannel.Sfx);
            PlayerPrefs.DeleteKey(SoundService.VolumeKeyPrefix + SoundChannel.Ui);
            PlayerPrefs.DeleteKey(SoundService.MuteKeyPrefix + SoundChannel.Ui);
            if (go != null) Object.DestroyImmediate(go);
        }

        [Test]
        public void Volume_IsClamped_AndChannelsAreIndependent()
        {
            sound.SetVolume(SoundChannel.Sfx, 1.4f);
            sound.SetVolume(SoundChannel.Ui, -0.5f);
            Assert.AreEqual(1f, sound.GetVolume(SoundChannel.Sfx));
            Assert.AreEqual(0f, sound.GetVolume(SoundChannel.Ui));
            Assert.AreEqual(0.7f, sound.GetVolume(SoundChannel.Music), 0.0001f, "other channels keep their default");
        }

        [Test]
        public void Mute_ZeroesEffectiveVolume_WithoutLosingTheSetting()
        {
            sound.SetVolume(SoundChannel.Sfx, 0.6f);
            sound.SetMuted(SoundChannel.Sfx, true);
            Assert.AreEqual(0f, sound.EffectiveVolume(SoundChannel.Sfx));
            Assert.AreEqual(0.6f, sound.GetVolume(SoundChannel.Sfx), 0.0001f, "the saved volume stays");

            sound.SetMuted(SoundChannel.Sfx, false);
            Assert.AreEqual(0.6f, sound.EffectiveVolume(SoundChannel.Sfx), 0.0001f);
        }

        [Test]
        public void Pools_HaveFixedSizes_AndUnknownNamesFallBackToAPlaceholderTone()
        {
            Assert.AreEqual(8, sound.PoolSize(SoundChannel.Sfx));
            Assert.AreEqual(2, sound.PoolSize(SoundChannel.Ui));
            Assert.AreEqual(1, sound.PoolSize(SoundChannel.Music));
            Assert.IsNull(sound.Play(SoundChannel.Sfx, null), "missing clip returns null");
            Assert.IsFalse(sound.Catalog.Has("no.such.sound"), "no real clip is shipped for the name");

            AudioSource fallback = sound.PlayNamed("no.such.sound");
            Assert.IsNotNull(fallback, "a generated [PLACEHOLDER] tone keeps the cue audible");
            StringAssert.Contains("[PLACEHOLDER]", fallback.clip.name);
        }

        [Test]
        public void Play_UsesPoolSource_AndReportsTheClip()
        {
            AudioClip clip = PlaceholderTone.CreatePlaceholderTone("test", 440f);
            try
            {
                AudioSource source = sound.Play(SoundChannel.Ui, clip, 0.5f);
                Assert.IsNotNull(source);
                Assert.AreEqual(clip, source.clip);
                Assert.AreEqual(0.5f * sound.EffectiveVolume(SoundChannel.Ui), source.volume, 0.0001f);
            }
            finally { Object.DestroyImmediate(clip); }
        }
    }
}
