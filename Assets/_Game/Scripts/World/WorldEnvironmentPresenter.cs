using Deadzone.Core;
using Deadzone.VFX;
using Deadzone.Visuals;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadzone.World
{
    /// <summary>
    /// WM.08 renderer hook: applies the day/night values of <see cref="WorldTimeOfDay"/> to the active scene light,
    /// ambient and fog, and shows deterministic biome weather from <see cref="WorldWeatherService"/> as particles/fog.
    /// Visual only: it never changes gameplay, timers, production or combat. Night keeps a readable floor.
    /// Respects LOW/MEDIUM/HIGH budgets and the reduced-motion setting.
    /// </summary>
    public sealed class WorldEnvironmentPresenter : MonoBehaviour
    {
        public const string ObjectName = "[WorldEnvironment]";

        /// <summary>Tests and cutscenes can pause the presenter without destroying it.</summary>
        public static bool Enabled = true;

        public static WorldEnvironmentPresenter Instance { get; private set; }

        public bool WeatherActive => weather != null && weather.gameObject.activeSelf;
        public int WeatherParticleCount => WeatherActive ? weather.particleCount : 0;
        public Material WeatherMaterial => weatherRenderer != null ? weatherRenderer.sharedMaterial : null;
        public bool WeatherAudioActive => weatherAudio != null && weatherAudio.isPlaying;

        private AudioSource weatherAudio;
        private AudioClip rainClip, windClip;

        /// <summary>Test hook: forces a weather state without waiting for the 20-minute slot.</summary>
        public void ForceWeatherForTests(WorldWeather kind, float strength)
        {
            weatherKind = kind;
            weatherStrength = Mathf.Clamp01(strength);
            if (!Application.isPlaying) return;
            EnsureWeather();
            ConfigureWeatherParticles(WorldQualityBudget.For(GraphicsQuality.High));
        }

        // Night floor: the authored light is dimmed to at most 60% so the base stays playable.
        public static float SunScale(long utcSeconds) => Mathf.Lerp(0.60f, 1f, WorldTimeOfDay.SunIntensity(utcSeconds));
        public static Color AmbientFor(long utcSeconds, Color authored) => Color.Lerp(authored, WorldTimeOfDay.Ambient(utcSeconds), 0.35f);
        public static float FogScale(long utcSeconds) => Mathf.Lerp(1.15f, 1f, WorldTimeOfDay.SunIntensity(utcSeconds));

        private Light sun;
        private Camera view;
        private Color authoredSunColor;
        private float authoredSunIntensity;
        private Color authoredAmbient;
        private Color authoredFogColor;
        private float authoredFogDensity;
        private bool bound;

        private ParticleSystem weather;
        private ParticleSystemRenderer weatherRenderer;
        private WorldWeather weatherKind = WorldWeather.Clear;
        private float weatherStrength;
        private float nextClockApply;
        private float nextWeatherCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<WorldEnvironmentPresenter>();
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
            SceneManager.sceneLoaded += OnStaticSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Enabled = true;
            Instance = null;
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
        }

        private static void OnStaticSceneLoaded(Scene scene, LoadSceneMode mode) => Instance?.OnSceneLoaded(scene, mode);

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Enabled || (scene.name != SceneNames.Base && scene.name != SceneNames.WorldMap))
            {
                Unbind();
                return;
            }
            Bind();
        }

        private void Bind()
        {
            Unbind();
            sun = null;
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional) { sun = light; break; }
            }
            if (sun != null)
            {
                authoredSunColor = sun.color;
                authoredSunIntensity = sun.intensity;
            }
            authoredAmbient = RenderSettings.ambientLight;
            authoredFogColor = RenderSettings.fogColor;
            authoredFogDensity = RenderSettings.fogDensity;
            view = Camera.main;
            bound = true;
            weatherKind = WorldWeather.Clear;
            weatherStrength = 0f;
            Apply(Now());
            if (Application.isPlaying) EnsureWeather();
        }

        private void Unbind()
        {
            bound = false;
            sun = null;
            view = null;
            if (weather != null)
            {
                if (Application.isPlaying) Destroy(weather.gameObject);
                else DestroyImmediate(weather.gameObject);
                weather = null;
                weatherRenderer = null;
            }
        }

        private static long Now() => Game.Clock.UtcNowSeconds;

        /// <summary>Test hook: captures the authored lighting from a light without waiting for a scene load.</summary>
        public void BindForTests(Light directional)
        {
            sun = directional;
            authoredSunColor = directional != null ? directional.color : Color.white;
            authoredSunIntensity = directional != null ? directional.intensity : 1f;
            authoredAmbient = RenderSettings.ambientLight;
            authoredFogColor = RenderSettings.fogColor;
            authoredFogDensity = RenderSettings.fogDensity;
            bound = true;
            weatherKind = WorldWeather.Clear;
            weatherStrength = 0f;
        }

        private void Update()
        {
            if (!bound || !Enabled) return;
            float now = Time.unscaledTime;
            if (now >= nextClockApply)
            {
                nextClockApply = now + 1f;
                Apply(Now());
                if (view == null) view = Camera.main;
                if (weather != null && view != null)
                    weather.transform.position = view.transform.position + Vector3.up * 12f;
            }
            if (now >= nextWeatherCheck)
            {
                nextWeatherCheck = now + 20f;
                RefreshWeather(Now());
            }
        }

        /// <summary>Applies day/night to the captured light/ambient/fog. Call with an explicit UTC time in tests.</summary>
        public void Apply(long utcSeconds)
        {
            if (sun != null)
            {
                sun.intensity = authoredSunIntensity * SunScale(utcSeconds);
                float daylight = WorldTimeOfDay.SunIntensity(utcSeconds);
                Color nightTint = new Color(0.42f, 0.50f, 0.72f);
                sun.color = Color.Lerp(nightTint, authoredSunColor, 0.25f + 0.75f * daylight);
            }
            RenderSettings.ambientLight = AmbientFor(utcSeconds, authoredAmbient);
            RenderSettings.fogColor = Color.Lerp(authoredFogColor, RenderSettings.ambientLight, 0.25f);
            RenderSettings.fogDensity = authoredFogDensity * FogScale(utcSeconds);
            ApplyWeatherOverlay();
        }

        private void ApplyWeatherOverlay()
        {
            if (!bound) return;
            if (weatherKind == WorldWeather.Fog || weatherKind == WorldWeather.Storm)
            {
                float add = weatherKind == WorldWeather.Storm ? 0.0008f : 0.0005f;
                RenderSettings.fogDensity = authoredFogDensity * FogScale(Now()) + add * weatherStrength;
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.55f, 0.58f, 0.62f), 0.25f * weatherStrength);
            }
            if (weatherKind == WorldWeather.Storm && sun != null)
                sun.intensity *= 1f - 0.20f * weatherStrength;
        }

        private void RefreshWeather(long utcSeconds)
        {
            WorldQualityBudget budget = WorldQualityBudget.For(GraphicsSettingsService.Current);
            if (!budget.WeatherEffects || AccessibilitySettings.ReduceMotion)
            {
                weatherKind = WorldWeather.Clear;
                weatherStrength = 0f;
                StopWeatherParticles();
                Apply(utcSeconds);
                return;
            }

            WorldBiome biome = SceneManager.GetActiveScene().name == SceneNames.WorldMap
                ? WorldRegions.BiomeAt(WorldSettings.WorldCenter.x, WorldSettings.WorldCenter.y)
                : WorldBiome.SurvivorOutskirts;
            WorldWeather kind = WorldWeatherService.WeatherAt(biome, utcSeconds);
            float strength = WorldWeatherService.IntensityAt(biome, utcSeconds);
            if (kind == weatherKind && Mathf.Abs(strength - weatherStrength) < 0.01f)
            {
                ApplyWeatherOverlay();
                return;
            }
            weatherKind = kind;
            weatherStrength = strength;
            Apply(utcSeconds);
            ConfigureWeatherParticles(budget);
        }

        private void EnsureWeather()
        {
            if (weather != null) return;
            var go = new GameObject("Weather_PH");
            go.transform.SetParent(transform, false);
            weather = go.AddComponent<ParticleSystem>();
            weather.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = weather.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.maxParticles = 300;
            ParticleSystem.EmissionModule emission = weather.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = weather.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(48f, 0.5f, 48f);
            weatherRenderer = go.GetComponent<ParticleSystemRenderer>();
            if (weatherRenderer != null)
            {
                weatherRenderer.sharedMaterial = BattleVfxPresets.ParticleMaterial;
                weatherRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                weatherRenderer.receiveShadows = false;
                weatherRenderer.maxParticleSize = 0.5f;
            }
            weather.gameObject.SetActive(false);
            EnsureWeatherAudio();
        }

        private void EnsureWeatherAudio()
        {
            if (weatherAudio != null) return;
            var go = new GameObject("WeatherAudio");
            go.transform.SetParent(transform, false);
            weatherAudio = go.AddComponent<AudioSource>();
            weatherAudio.playOnAwake = false;
            weatherAudio.loop = true;
            weatherAudio.spatialBlend = 0f;
        }

        private void UpdateWeatherAudio(bool audible, bool snow)
        {
            EnsureWeatherAudio();
            if (weatherAudio == null) return;
            if (!audible)
            {
                weatherAudio.Stop();
                return;
            }
            if (rainClip == null) rainClip = ProceduralAudio.ToClip("rain", ProceduralAudio.RainLoop());
            if (windClip == null) windClip = ProceduralAudio.ToClip("wind", ProceduralAudio.WindLoop());
            AudioClip clip = snow ? windClip : rainClip;
            if (weatherAudio.clip != clip) weatherAudio.clip = clip;
            weatherAudio.volume = 0.35f * Core.AudioDirector.SfxVolume * (0.35f + weatherStrength * 0.65f);
            if (!weatherAudio.isPlaying) weatherAudio.Play();
        }

        private void StopWeatherParticles()
        {
            if (weather != null)
            {
                weather.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                weather.gameObject.SetActive(false);
            }
            if (weatherAudio != null) weatherAudio.Stop();
        }

        private void ConfigureWeatherParticles(WorldQualityBudget budget)
        {
            EnsureWeather();
            if (weather == null) return;
            bool visible = weatherKind == WorldWeather.Rain || weatherKind == WorldWeather.Storm || weatherKind == WorldWeather.Snow;
            if (!visible)
            {
                StopWeatherParticles();
                return;
            }

            bool rain = weatherKind != WorldWeather.Snow;
            ParticleSystem.MainModule main = weather.main;
            main.startLifetime = rain ? new ParticleSystem.MinMaxCurve(0.9f, 1.4f) : new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = rain ? new ParticleSystem.MinMaxCurve(10f, 14f) : new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = rain ? 0.04f : 0.09f;
            main.startColor = rain
                ? new ParticleSystem.MinMaxGradient(new Color(0.65f, 0.75f, 0.9f, 0.45f))
                : new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.97f, 1f, 0.85f));
            main.gravityModifier = rain ? 0.4f : 0.05f;
            main.maxParticles = Mathf.Min(budget.MaxParticles, rain ? 260 : 180);

            ParticleSystem.EmissionModule emission = weather.emission;
            emission.enabled = true;
            emission.rateOverTime = (rain ? 140f : 55f) * Mathf.Clamp01(weatherStrength + 0.25f);

            if (weatherRenderer != null)
            {
                weatherRenderer.renderMode = rain ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
                weatherRenderer.velocityScale = rain ? 0.035f : 0f;
                weatherRenderer.lengthScale = rain ? 2.2f : 1f;
            }

            weather.gameObject.SetActive(true);
            if (view != null) weather.transform.position = view.transform.position + Vector3.up * 12f;
            if (Application.isPlaying) weather.Play();
            UpdateWeatherAudio(true, !rain);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
            Unbind();
        }
    }
}
