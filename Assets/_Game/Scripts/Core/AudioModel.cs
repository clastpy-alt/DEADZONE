using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Core
{
    /// <summary>Sound groups with their own volume and mute. Explicit values: stored in settings and in catalogue assets, never renumber.</summary>
    public enum AudioCategory
    {
        Music = 0,
        Ui = 1,
        Combat = 2,
        Zombie = 3,
        Soldier = 4,
        Footsteps = 5,
        Resource = 6,
        Building = 7,
        Ambient = 8
    }

    /// <summary>The sound ids the game plays. Clips are attached to these ids in the SoundCatalog; an id without a clip is silent, never an error.</summary>
    public static class SoundIds
    {
        public const string UiClick = "ui.click";
        public const string UiOpen = "ui.open";
        public const string UiBack = "ui.back";
        public const string UiDenied = "ui.denied";
        public const string ResourceCollect = "resource.collect";
        public const string BuildingUpgradeStart = "building.upgrade.start";
        public const string BuildingUpgradeDone = "building.upgrade.done";
        public const string CombatHit = "combat.hit";
        public const string CombatVictory = "combat.victory";
        public const string CombatDefeat = "combat.defeat";
        public const string ZombieGroan = "zombie.groan";
        public const string ZombieAttack = "zombie.attack";
        public const string SoldierOrder = "soldier.order";
        public const string SoldierShot = "soldier.shot";
        public const string Footstep = "footstep";
        public const string AmbientWorld = "ambient.world";
        public const string AmbientBase = "ambient.base";

        public static readonly string[] All =
        {
            UiClick, UiOpen, UiBack, UiDenied, ResourceCollect, BuildingUpgradeStart, BuildingUpgradeDone, CombatHit, CombatVictory, CombatDefeat,
            ZombieGroan, ZombieAttack, SoldierOrder, SoldierShot, Footstep, AmbientWorld, AmbientBase
        };
    }

    /// <summary>Master and per-category volume plus mute, kept per device (PlayerPrefs, like the accessibility options), never in the save.</summary>
    public sealed class AudioSettingsModel
    {
        public const string PrefPrefix = "deadzone.audio.";
        private readonly float[] volumes = new float[Enum.GetValues(typeof(AudioCategory)).Length];
        private readonly bool[] muted = new bool[Enum.GetValues(typeof(AudioCategory)).Length];

        public event Action Changed;

        public float Master { get; private set; } = 1f;
        public bool MasterMuted { get; private set; }

        public AudioSettingsModel()
        {
            for (int i = 0; i < volumes.Length; i++) volumes[i] = DefaultVolume((AudioCategory)i);
        }

        /// <summary>Music sits below effects by default so it never covers a warning sound.</summary>
        public static float DefaultVolume(AudioCategory category) => category == AudioCategory.Music ? 0.7f : category == AudioCategory.Ambient ? 0.6f : 1f;

        public float VolumeOf(AudioCategory category) => volumes[(int)category];
        public bool IsMuted(AudioCategory category) => muted[(int)category];

        /// <summary>What the speaker gets: master x category, 0 when either is muted.</summary>
        public float Effective(AudioCategory category) => MasterMuted || muted[(int)category] ? 0f : Master * volumes[(int)category];

        public void SetMaster(float value) { Master = Mathf.Clamp01(value); Changed?.Invoke(); }
        public void SetMasterMuted(bool value) { MasterMuted = value; Changed?.Invoke(); }
        public void SetVolume(AudioCategory category, float value) { volumes[(int)category] = Mathf.Clamp01(value); Changed?.Invoke(); }
        public void SetMuted(AudioCategory category, bool value) { muted[(int)category] = value; Changed?.Invoke(); }

        public void Save(string prefix = PrefPrefix)
        {
            try
            {
                PlayerPrefs.SetFloat(prefix + "master", Master);
                PlayerPrefs.SetInt(prefix + "master.muted", MasterMuted ? 1 : 0);
                for (int i = 0; i < volumes.Length; i++)
                {
                    PlayerPrefs.SetFloat(prefix + "vol." + i, volumes[i]);
                    PlayerPrefs.SetInt(prefix + "mute." + i, muted[i] ? 1 : 0);
                }
                PlayerPrefs.Save();
            }
            catch (Exception) { /* settings are a convenience; the game plays on without them */ }
        }

        public void Load(string prefix = PrefPrefix)
        {
            try
            {
                Master = Mathf.Clamp01(PlayerPrefs.GetFloat(prefix + "master", 1f));
                MasterMuted = PlayerPrefs.GetInt(prefix + "master.muted", 0) == 1;
                for (int i = 0; i < volumes.Length; i++)
                {
                    volumes[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(prefix + "vol." + i, DefaultVolume((AudioCategory)i)));
                    muted[i] = PlayerPrefs.GetInt(prefix + "mute." + i, 0) == 1;
                }
            }
            catch (Exception) { /* keep the defaults */ }
            Changed?.Invoke();
        }
    }

    /// <summary>One game sound: which group it belongs to, its clip variations and how often it may play.</summary>
    [Serializable]
    public sealed class SoundEntry
    {
        public string id;
        public AudioCategory category = AudioCategory.Ui;
        public List<AudioClip> clips = new List<AudioClip>();
        [Range(0f, 1f)] public float volume = 1f;
        public float pitchMin = 1f;
        public float pitchMax = 1f;
        [Tooltip("Seconds that must pass before the same id plays again (stops a held button or a swarm from machine-gunning one sound).")]
        public float cooldownSeconds = 0.05f;
        [Tooltip("How many copies of the sound may overlap.")]
        public int maxVoices = 4;
    }

    /// <summary>
    /// The central list of game sounds (Resources/SoundCatalog). Empty until real clips are licensed and imported; every lookup of an id without
    /// a clip is a silent no-op. Third-party clips live under a git-ignored folder, only this catalogue and its ids are in the repository.
    /// </summary>
    [CreateAssetMenu(menuName = "DEADZONE/Sound Catalog", fileName = "SoundCatalog")]
    public sealed class SoundCatalog : ScriptableObject
    {
        public const string ResourcesName = "SoundCatalog";
        public List<SoundEntry> entries = new List<SoundEntry>();

        private Dictionary<string, SoundEntry> index;

        public SoundEntry Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (index == null || index.Count != entries.Count) Rebuild();
            index.TryGetValue(id, out SoundEntry entry);
            return entry;
        }

        public void Rebuild()
        {
            index = new Dictionary<string, SoundEntry>();
            foreach (SoundEntry e in entries) if (e != null && !string.IsNullOrEmpty(e.id)) index[e.id] = e;
        }

        public static SoundCatalog Load()
        {
            SoundCatalog catalog = Resources.Load<SoundCatalog>(ResourcesName);
            return catalog != null ? catalog : CreateInstance<SoundCatalog>();
        }

        public List<string> Validate()
        {
            var problems = new List<string>();
            var seen = new HashSet<string>();
            foreach (SoundEntry e in entries)
            {
                if (e == null || string.IsNullOrEmpty(e.id)) { problems.Add("a sound without an id"); continue; }
                if (!seen.Add(e.id)) problems.Add(e.id + ": duplicate id");
                if (e.clips == null || e.clips.Count == 0 || e.clips.Exists(c => c == null)) problems.Add(e.id + ": empty or missing clip");
                if (e.pitchMin <= 0f || e.pitchMax < e.pitchMin) problems.Add(e.id + ": bad pitch range");
                if (e.cooldownSeconds < 0f || e.maxVoices < 1) problems.Add(e.id + ": bad cooldown or voice count");
            }
            return problems;
        }
    }

    /// <summary>Decides, without touching any audio device, whether and how a sound plays: cooldown, overlap limit and clip variation. Testable with a fake clock.</summary>
    public sealed class SoundPlayback
    {
        public readonly struct Request
        {
            public readonly SoundEntry entry;
            public readonly AudioClip clip;
            public readonly float volume;
            public readonly float pitch;
            public Request(SoundEntry entry, AudioClip clip, float volume, float pitch) { this.entry = entry; this.clip = clip; this.volume = volume; this.pitch = pitch; }
        }

        private readonly SoundCatalog catalog;
        private readonly AudioSettingsModel settings;
        private readonly Func<double> clock;
        private readonly System.Random random;
        private readonly Dictionary<string, double> lastPlayed = new Dictionary<string, double>();
        private readonly Dictionary<string, List<double>> endTimes = new Dictionary<string, List<double>>();
        private readonly Dictionary<string, int> lastClip = new Dictionary<string, int>();

        public SoundPlayback(SoundCatalog catalog, AudioSettingsModel settings, Func<double> clock, int seed = 1)
        {
            this.catalog = catalog;
            this.settings = settings;
            this.clock = clock;
            random = new System.Random(seed);
        }

        /// <summary>The request to play, or null when the id has no clip, is muted, is cooling down or already at its overlap limit.</summary>
        public Request? Next(string id)
        {
            SoundEntry entry = catalog.Get(id);
            if (entry == null || entry.clips == null || entry.clips.Count == 0) return null;
            float effective = settings.Effective(entry.category);
            if (effective <= 0f) return null;

            double now = clock();
            if (lastPlayed.TryGetValue(id, out double last) && now - last < entry.cooldownSeconds) return null;

            if (!endTimes.TryGetValue(id, out List<double> ends)) { ends = new List<double>(); endTimes[id] = ends; }
            ends.RemoveAll(t => t <= now);
            if (ends.Count >= Mathf.Max(1, entry.maxVoices)) return null;

            int pick = 0;
            if (entry.clips.Count > 1)
            {
                pick = random.Next(entry.clips.Count);
                if (lastClip.TryGetValue(id, out int previous) && pick == previous) pick = (pick + 1) % entry.clips.Count;   // never the same variation twice in a row
            }
            lastClip[id] = pick;
            AudioClip clip = entry.clips[pick];
            if (clip == null) return null;

            lastPlayed[id] = now;
            ends.Add(now + Math.Max(0.05, clip.length));
            float pitch = entry.pitchMax > entry.pitchMin ? entry.pitchMin + (float)random.NextDouble() * (entry.pitchMax - entry.pitchMin) : entry.pitchMin;
            return new Request(entry, clip, Mathf.Clamp01(entry.volume * effective), pitch);
        }
    }
}
