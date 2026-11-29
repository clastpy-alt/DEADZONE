using UnityEngine;

namespace Deadzone.Core
{
    /// <summary>Lives in the Bootstrap scene: initializes services, then loads the first scene.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private string firstScene = SceneNames.MainMenu;

        private void Start()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // Build verification must never load or autosave over the player's real progress.
            bool smoke = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deadzone-smoke") >= 0;
            if (smoke)
            {
                Game.SaveDirectoryOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                    "deadzone-build-smoke-" + System.Guid.NewGuid().ToString("N"));
            }
#endif
            Game.EnsureInitialized();
            SceneLoader.Load(firstScene);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (smoke) Debug.Log("[DEADZONE_SMOKE] Bootstrap initialized with isolated saves.");
#endif
        }
    }
}
