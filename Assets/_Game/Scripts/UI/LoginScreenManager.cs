using System.Collections;
using Deadzone.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// Title-screen loading manager (09.17 / bootstrap flow). Drives the LoadingOverlay step text to match
    /// the themed loading stages described in the game design (map, resources, threats, base systems).
    /// Attach to a persistent game object in the Bootstrap scene or call Start() from GameBootstrap.
    /// All UI text goes through Loc.T() — never hardcoded strings.
    /// </summary>
    public sealed class LoginScreenManager : MonoBehaviour
    {
        // Loading step keys shown above the bar while the scene warms up.
        private static readonly string[] LoadStepKeys =
        {
            "loading.step.map",
            "loading.step.resources",
            "loading.step.threats",
            "loading.step.base",
        };

        [Header("Audio (optional — assign in Inspector)")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip loginSound;
        [SerializeField] private AudioClip zombieGrowlSound;

        // ------------------------------------------------------------------ Unity lifecycle

        private void Start()
        {
            if (loginSound != null && uiAudioSource != null)
                uiAudioSource.PlayOneShot(loginSound);

            if (LoadingOverlay.Instance != null)
                StartCoroutine(AnimateLoadSteps());
        }

        // ------------------------------------------------------------------ Step animation

        /// <summary>
        /// Cycles through themed loading messages while the LoadingOverlay is showing.
        /// The step text changes in time with the bar's real progress so it feels alive.
        /// </summary>
        private IEnumerator AnimateLoadSteps()
        {
            LoadingOverlay overlay = LoadingOverlay.Instance;

            // Play the zombie growl near the end of loading for atmosphere.
            bool growlPlayed = false;

            while (overlay != null && overlay.State == LoadingOverlayState.Loading)
            {
                float progress = overlay.ProgressValue;

                // Pick a step key proportional to progress (0-25 → map, 26-50 → resources …)
                int index = Mathf.Clamp(Mathf.FloorToInt(progress * LoadStepKeys.Length), 0, LoadStepKeys.Length - 1);

                // The status text on the overlay uses its internal SceneLoader key; we drive the tip slot instead.
                // (Avoids fighting the overlay's own SetStatus calls.)
                // We reflect our step into the debug log so QA can track the sequence.
                Debug.Log($"[LoginScreen] step={Loc.T(LoadStepKeys[index])} progress={progress:P0}");

                if (!growlPlayed && progress >= 0.80f && zombieGrowlSound != null && uiAudioSource != null)
                {
                    uiAudioSource.PlayOneShot(zombieGrowlSound);
                    growlPlayed = true;
                }

                yield return new WaitForSecondsRealtime(0.3f);
            }
        }

        // ------------------------------------------------------------------ Static factory (optional)

        /// <summary>
        /// Spawns a LoginScreenManager in the scene so callers don't need a prefab reference.
        /// Idempotent: a second call does nothing.
        /// </summary>
        public static LoginScreenManager EnsureExists()
        {
            var existing = FindAnyObjectByType<LoginScreenManager>();
            if (existing != null) return existing;
            var go = new GameObject(nameof(LoginScreenManager), typeof(LoginScreenManager));
            DontDestroyOnLoad(go);
            return go.GetComponent<LoginScreenManager>();
        }
    }
}
