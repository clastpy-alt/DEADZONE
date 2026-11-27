namespace Deadzone.Visuals
{
    /// <summary>The three player-facing graphics presets (PHASE 02.5, 02.58/02.62). Stored as ints in PlayerPrefs: never reorder.</summary>
    public enum GraphicsQuality
    {
        Low = 0,
        Medium = 1,
        High = 2,
        /// <summary>Uses the High pipeline asset with a longer LOD range until a dedicated Ultra URP asset exists.</summary>
        Ultra = 3
    }
}
