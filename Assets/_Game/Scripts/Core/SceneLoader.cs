using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadzone.Core
{
    public enum SceneLoadState { Idle, Saving, Loading, Failed }

    /// <summary>
    /// Saves, then loads a scene asynchronously and reports the state (the loading overlay listens). The progress is real: it is the scene load operation's own progress.
    /// A scene that cannot be found/loaded or a load that stalls ends in the Failed state; Retry() starts the same load again.
    /// </summary>
    public static class SceneLoader
    {
        /// <summary>A load that makes no progress for this long is reported as failed.</summary>
        public static float StallTimeoutSeconds = 30f;
        /// <summary>Keeps the screen readable for very fast loads (no one-frame flash).</summary>
        public static float MinimumVisibleSeconds = 0.25f;

        public static event Action<SceneLoadState, string, float> Changed;

        public static SceneLoadState State { get; private set; } = SceneLoadState.Idle;
        public static string TargetScene { get; private set; }
        public static float Progress { get; private set; }
        public static string FailureReason { get; private set; }

        private static Runner runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            State = SceneLoadState.Idle;
            runner = null;
            StallTimeoutSeconds = 30f;
            MinimumVisibleSeconds = 0.25f;
        }

        public static void Load(string sceneName)
        {
            Game.EnsureInitialized();
            if (runner == null)
            {
                var go = new GameObject("[SceneLoader]");
                UnityEngine.Object.DontDestroyOnLoad(go);
                runner = go.AddComponent<Runner>();
            }
            TargetScene = sceneName;
            runner.StopAllCoroutines();
            runner.StartCoroutine(LoadRoutine(sceneName));
        }

        public static void Retry()
        {
            if (State == SceneLoadState.Failed && !string.IsNullOrEmpty(TargetScene)) Load(TargetScene);
        }

        private static void Report(SceneLoadState state, float progress, string reason = null)
        {
            State = state;
            Progress = progress;
            FailureReason = reason;
            Changed?.Invoke(state, TargetScene, progress);
        }

        private static IEnumerator LoadRoutine(string sceneName)
        {
            Report(SceneLoadState.Saving, 0f);
            yield return null; // let the overlay draw before the (blocking) save

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneLoader] Scene '{sceneName}' is not in Build Settings. Run Tools > DEADZONE > Setup Phase 01.");
                Report(SceneLoadState.Failed, 0f, "scene");
                yield break;
            }

            try
            {
                Game.Save(false);
                Game.SetState(StateFor(sceneName));
            }
            catch (Exception ex)
            {
                Debug.LogError("[SceneLoader] Saving before the scene change failed: " + ex.Message);
                Report(SceneLoadState.Failed, 0f, "save");
                yield break;
            }

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null) { Report(SceneLoadState.Failed, 0f, "scene"); yield break; }
            operation.allowSceneActivation = false;

            float elapsed = 0f, lastProgress = -1f, sinceProgress = 0f;
            while (operation.progress < 0.9f)
            {
                float shown = Mathf.Clamp01(operation.progress / 0.9f);
                Report(SceneLoadState.Loading, shown);
                elapsed += Time.unscaledDeltaTime;
                if (operation.progress > lastProgress) { lastProgress = operation.progress; sinceProgress = 0f; }
                else sinceProgress += Time.unscaledDeltaTime;
                if (sinceProgress > StallTimeoutSeconds)
                {
                    operation.allowSceneActivation = true; // never leave a half-activated load behind
                    Report(SceneLoadState.Failed, shown, "stalled");
                    yield break;
                }
                yield return null;
            }

            while (elapsed < MinimumVisibleSeconds) { elapsed += Time.unscaledDeltaTime; yield return null; }
            Report(SceneLoadState.Loading, 1f);
            operation.allowSceneActivation = true;
            yield return operation;
            yield return null;
            Report(SceneLoadState.Idle, 1f);
        }

        private static GameState StateFor(string sceneName)
        {
            switch (sceneName)
            {
                case SceneNames.MainMenu: return GameState.MainMenu;
                case SceneNames.Base: return GameState.Base;
                case SceneNames.WorldMap: return GameState.WorldMap;
                case SceneNames.Battle: return GameState.Battle;
                default: return GameState.Booting;
            }
        }

        private sealed class Runner : MonoBehaviour { }
    }
}
