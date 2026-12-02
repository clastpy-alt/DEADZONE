using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deadzone.Core
{
    public enum MusicTrack { None, Menu, Ambience, Combat }
    public enum Sfx { Click, Reward, Error, Impact, Victory, Defeat, Chest, Research }

    /// <summary>
    /// [PLACEHOLDER audio] Plays the synthesized loops and effects: music by scene, a click on every UI button, a chime when gold/diamonds arrive or a
    /// construction finishes. Music and effect volumes are per-device preferences (not part of the save). Created automatically; needs no scene setup.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public const string MusicPref = "deadzone.audio.music";
        public const string SfxPref = "deadzone.audio.sfx";
        public const float DefaultMusic = 0.5f;
        public const float DefaultSfx = 0.9f;

        private static AudioDirector instance;

        private AudioSource music;
        private AudioSource sfx;
        private readonly Dictionary<Sfx, AudioClip> sfxClips = new Dictionary<Sfx, AudioClip>();
        private readonly Dictionary<MusicTrack, AudioClip> musicClips = new Dictionary<MusicTrack, AudioClip>();
        private MusicTrack track;
        private float lastChime = -10f;
        private long lastGold = -1, lastDiamonds = -1;

        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicPref, DefaultMusic));
            set { PlayerPrefs.SetFloat(MusicPref, Mathf.Clamp01(value)); PlayerPrefs.Save(); if (instance != null) instance.ApplyVolumes(); }
        }

        public static float SfxVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxPref, DefaultSfx));
            set { PlayerPrefs.SetFloat(SfxPref, Mathf.Clamp01(value)); PlayerPrefs.Save(); if (instance != null) instance.ApplyVolumes(); }
        }

        /// <summary>Which music a scene uses. Pure, so it is unit-tested.</summary>
        public static MusicTrack TrackForScene(string sceneName)
        {
            switch (sceneName)
            {
                case "MainMenu": return MusicTrack.Menu;
                case "Base":
                case "WorldMap": return MusicTrack.Ambience;
                case "Battle": return MusicTrack.Combat;
                default: return MusicTrack.None;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null || !Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("[AudioDirector]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioDirector>();
        }

        public static void Play(Sfx effect)
        {
            if (instance == null || SfxVolume <= 0f) return;
            if (instance.sfxClips.TryGetValue(effect, out AudioClip clip)) instance.sfx.PlayOneShot(clip, SfxVolume);
        }

        private void Awake()
        {
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            ApplyVolumes();

            sfxClips[Sfx.Click] = ProceduralAudio.ToClip("click", ProceduralAudio.Click());
            sfxClips[Sfx.Reward] = ProceduralAudio.ToClip("reward", ProceduralAudio.Reward());
            sfxClips[Sfx.Error] = ProceduralAudio.ToClip("error", ProceduralAudio.Error());
            sfxClips[Sfx.Impact] = ProceduralAudio.ToClip("impact", ProceduralAudio.Impact());
            sfxClips[Sfx.Victory] = ProceduralAudio.ToClip("victory", ProceduralAudio.Victory());
            sfxClips[Sfx.Defeat] = ProceduralAudio.ToClip("defeat", ProceduralAudio.Defeat());
            sfxClips[Sfx.Chest] = ProceduralAudio.ToClip("chest", ProceduralAudio.Chest());
            sfxClips[Sfx.Research] = ProceduralAudio.ToClip("research", ProceduralAudio.Research());
            musicClips[MusicTrack.Menu] = ProceduralAudio.ToClip("menu", ProceduralAudio.MenuLoop());
            musicClips[MusicTrack.Ambience] = ProceduralAudio.ToClip("ambience", ProceduralAudio.AmbienceLoop());
            musicClips[MusicTrack.Combat] = ProceduralAudio.ToClip("combat", ProceduralAudio.CombatLoop());

            SceneManager.sceneLoaded += OnSceneLoaded;
            GameEvents.ResourceChanged += OnResource;
            GameEvents.ConstructionCompleted += OnConstruction;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            GameEvents.ResourceChanged -= OnResource;
            GameEvents.ConstructionCompleted -= OnConstruction;
            if (instance == this) instance = null;
        }

        private void ApplyVolumes()
        {
            if (music != null) music.volume = MusicVolume;
            if (sfx != null) sfx.volume = SfxVolume;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            MusicTrack wanted = TrackForScene(scene.name);
            if (wanted == track && music.isPlaying) return;
            track = wanted;
            if (wanted == MusicTrack.None || !musicClips.TryGetValue(wanted, out AudioClip clip)) { music.Stop(); return; }
            music.clip = clip;
            music.Play();
        }

        private void OnResource(Data.ResourceType type, long amount)
        {
            if (type == Data.ResourceType.Gold)
            {
                if (lastGold >= 0 && amount > lastGold) Chime();
                lastGold = amount;
            }
            else if (type == Data.ResourceType.Diamonds)
            {
                if (lastDiamonds >= 0 && amount > lastDiamonds) Chime();
                lastDiamonds = amount;
            }
        }

        private void OnConstruction(string buildingId, int level) => Chime();

        private void Chime()
        {
            if (Time.unscaledTime - lastChime < 0.4f) return;
            lastChime = Time.unscaledTime;
            Play(Sfx.Reward);
        }

        private void Update()
        {
            // One click sound per press on an enabled button; no per-button setup needed.
            Pointer pointer = Pointer.current;
            if (pointer == null || EventSystem.current == null || !pointer.press.wasReleasedThisFrame) return;
            var data = new PointerEventData(EventSystem.current) { position = pointer.position.ReadValue() };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            foreach (RaycastResult hit in hits)
            {
                Button button = hit.gameObject.GetComponentInParent<Button>();
                if (button != null) { if (button.IsInteractable()) Play(Sfx.Click); return; }
                if (hit.gameObject.GetComponent<Graphic>() != null && hit.gameObject.GetComponent<Graphic>().raycastTarget) return; // something else is on top
            }
        }
    }
}
