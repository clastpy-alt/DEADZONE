using System;
using Deadzone.Visuals;
using UnityEngine;

namespace Deadzone.World
{
    /// <summary>WM.08 day/night cycle: pure values the renderer can consume (sun angle, light, ambient tint).</summary>
    public static class WorldTimeOfDay
    {
        public const float DayStart = 6f / 24f;
        public const float NightStart = 19f / 24f;

        /// <summary>0..1 fraction of the UTC day.</summary>
        public static float Fraction(long utcSeconds)
        {
            long day = ((utcSeconds % 86400) + 86400) % 86400;
            return day / 86400f;
        }

        public static bool IsNight(long utcSeconds)
        {
            float fraction = Fraction(utcSeconds);
            return fraction < DayStart || fraction >= NightStart;
        }

        /// <summary>Sun rotation in degrees: -90 at midnight, 0 at sunrise, 90 at noon, 180 at sunset.</summary>
        public static float SunAngle(long utcSeconds)
        {
            float fraction = Fraction(utcSeconds);
            return (fraction - 0.25f) * 360f;
        }

        /// <summary>Sun intensity 0..1 with a soft dawn/dusk ramp.</summary>
        public static float SunIntensity(long utcSeconds)
        {
            float angle = SunAngle(utcSeconds);
            float height = Mathf.Sin(angle * Mathf.Deg2Rad);
            return Mathf.Clamp01((height + 0.15f) / 1.15f);
        }

        /// <summary>Ambient tint: cold blue at night, warm orange at dawn/dusk, neutral at noon.</summary>
        public static Color Ambient(long utcSeconds)
        {
            Color night = new Color(0.10f, 0.13f, 0.22f);
            Color dawn = new Color(0.72f, 0.46f, 0.30f);
            Color day = new Color(0.72f, 0.76f, 0.80f);
            float fraction = Fraction(utcSeconds);
            if (fraction < DayStart || fraction >= NightStart) return night;
            float morning = Mathf.InverseLerp(DayStart, DayStart + 0.08f, fraction);
            float evening = Mathf.InverseLerp(NightStart - 0.08f, NightStart, fraction);
            if (morning < 1f) return Color.Lerp(night, dawn, morning);
            if (evening > 0f) return Color.Lerp(day, dawn, evening * 0.5f);
            return Color.Lerp(dawn, day, Mathf.InverseLerp(DayStart + 0.08f, DayStart + 0.2f, fraction));
        }
    }

    public enum WorldWeather { Clear = 0, Rain = 1, Fog = 2, Storm = 3, Snow = 4 }

    /// <summary>WM.08 deterministic weather per biome: every 20 minutes a slot picks weather + intensity.</summary>
    public static class WorldWeatherService
    {
        public const int SlotSeconds = 20 * 60;

        public static long Slot(long utcSeconds) => utcSeconds / SlotSeconds;

        public static WorldWeather WeatherAt(WorldBiome biome, long utcSeconds)
        {
            int hash = Hash(biome, Slot(utcSeconds));
            return biome switch
            {
                WorldBiome.FrozenFrontier => (hash % 10) < 6 ? WorldWeather.Snow : WorldWeather.Clear,
                WorldBiome.DesertBadlands => (hash % 10) < 5 ? WorldWeather.Clear : WorldWeather.Fog,
                WorldBiome.InfectedForest => (hash % 10) < 4 ? WorldWeather.Fog : WorldWeather.Rain,
                WorldBiome.DeadzoneCore => (hash % 10) < 4 ? WorldWeather.Storm : WorldWeather.Fog,
                WorldBiome.QuarantineZone => (hash % 10) < 3 ? WorldWeather.Fog : WorldWeather.Rain,
                _ => (hash % 10) < 6 ? WorldWeather.Clear : ((hash % 10) < 8 ? WorldWeather.Rain : WorldWeather.Fog)
            };
        }

        /// <summary>0..1 strength of the current weather (never changes mid-slot).</summary>
        public static float IntensityAt(WorldBiome biome, long utcSeconds)
        {
            int hash = Hash(biome, Slot(utcSeconds));
            if (WeatherAt(biome, utcSeconds) == WorldWeather.Clear) return 0f;
            return 0.25f + (hash % 75) / 100f;
        }

        private static int Hash(WorldBiome biome, long slot)
        {
            unchecked
            {
                int hash = WorldSettings.Seed * 397 ^ (int)slot;
                hash = hash * 397 ^ (int)biome;
                return hash & 0x7fffffff;
            }
        }
    }

    /// <summary>WM.08 quality mapping used by the world renderer and the streamer.</summary>
    public readonly struct WorldQualityBudget
    {
        public readonly int ChunkRadius;
        public readonly int NaturePropsPerChunk;
        public readonly int MaxParticles;
        public readonly bool Shadows;
        public readonly bool WeatherEffects;

        public WorldQualityBudget(int chunkRadius, int naturePropsPerChunk, int maxParticles, bool shadows, bool weatherEffects)
        {
            ChunkRadius = chunkRadius;
            NaturePropsPerChunk = naturePropsPerChunk;
            MaxParticles = maxParticles;
            Shadows = shadows;
            WeatherEffects = weatherEffects;
        }

        public static WorldQualityBudget For(GraphicsQuality quality) => quality switch
        {
            GraphicsQuality.Low => new WorldQualityBudget(2, 4, 40, false, false),
            GraphicsQuality.Medium => new WorldQualityBudget(3, 10, 120, true, true),
            _ => new WorldQualityBudget(4, 18, 300, true, true)
        };
    }
}
