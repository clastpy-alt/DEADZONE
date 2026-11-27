using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Deadzone.Visuals
{
    /// <summary>
    /// PHASE 09.5 quality sample controller (developer showcase, not part of the game loop): orbit/zoom camera in the game's isometric angle,
    /// Marcus patrols the road, T cycles the headquarters upgrade look (tier 1-7), Space plays Marcus' attack, 1/2/3 focus HQ/Marcus/tile.
    /// Uses only the new Input System. Launch from the playtest build with the "-qualitysample" argument.
    /// </summary>
    public sealed class QualitySampleController : MonoBehaviour
    {
        public const string SceneName = "QualitySample";
        public const string Argument = "-qualitysample";

        public Camera view;
        public Transform marcus;
        public Animator marcusAnimator;
        public Deadzone.Buildings.BuildingVisualTiers headquarters;
        public Vector3 hqFocus = new Vector3(-19f, 2f, 0f);
        public Vector3 tileFocus = Vector3.zero;
        public float patrolSpeed = 1.6f;

        private Vector3 focus;
        private float yaw = 45f, pitch = 35.264f, size = 15.5f, targetSize = 15.5f;
        private int tier = 7;
        private float patrolY = -8f;
        private int patrolDir = 1;
        private float attackUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void LaunchFromArgument()
        {
            if (SceneManager.GetActiveScene().name == SceneName) return;
            foreach (string arg in System.Environment.GetCommandLineArgs())
            {
                if (arg != Argument) continue;
                var go = new GameObject("[QualitySampleLauncher]");
                DontDestroyOnLoad(go);
                go.AddComponent<Launcher>();
                return;
            }
        }

        /// <summary>Waits for the normal boot flow to settle, then opens the sample (the bootstrap would otherwise override an immediate load).</summary>
        private sealed class Launcher : MonoBehaviour
        {
            private System.Collections.IEnumerator Start()
            {
                yield return new WaitForSecondsRealtime(2.5f);
                if (Application.CanStreamedLevelBeLoaded(SceneName)) SceneManager.LoadScene(SceneName);
                Destroy(gameObject);
            }
        }

        /// <summary>X of the road centre at a given Y (same curve as the Blender tile and its ground material).</summary>
        public static float RoadX(float y) => 1.4f * Mathf.Sin(y * 0.22f);

        private void Start()
        {
            if (view == null) view = Camera.main;
            focus = tileFocus;
            if (headquarters != null) headquarters.ShowTier(tier);
            ApplyCamera();
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed) { yaw += mouse.delta.ReadValue().x * 0.25f; pitch = Mathf.Clamp(pitch - mouse.delta.ReadValue().y * 0.2f, 15f, 80f); }
                if (mouse.leftButton.isPressed) focus -= PanVector(mouse.delta.ReadValue()) * size * 0.0025f;
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) targetSize = Mathf.Clamp(targetSize * (scroll > 0 ? 0.9f : 1.1f), 2f, 30f);
            }
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) Focus(hqFocus, 6f);
                if (keyboard.digit2Key.wasPressedThisFrame && marcus != null) Focus(marcus.position + Vector3.up, 2.2f);
                if (keyboard.digit3Key.wasPressedThisFrame) Focus(tileFocus, 15.5f);
                if (keyboard.tKey.wasPressedThisFrame && headquarters != null) { tier = tier % 7 + 1; headquarters.ShowTier(tier); }
                if (keyboard.spaceKey.wasPressedThisFrame && marcusAnimator != null) { marcusAnimator.Play("Attack", 0, 0f); attackUntil = Time.time + 1.2f; }
            }
            size = Mathf.Lerp(size, targetSize, 1f - Mathf.Exp(-8f * Time.deltaTime));
            Patrol();
            ApplyCamera();
        }

        private void Focus(Vector3 point, float orthoSize)
        {
            focus = point;
            targetSize = orthoSize;
        }

        private Vector3 PanVector(Vector2 delta)
        {
            Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
            return flat * new Vector3(delta.x, 0f, delta.y * 1.4f);
        }

        private void Patrol()
        {
            if (marcus == null) return;
            bool attacking = Time.time < attackUntil;
            if (!attacking)
            {
                patrolY += patrolDir * patrolSpeed * Time.deltaTime;
                if (patrolY > 8f) { patrolY = 8f; patrolDir = -1; }
                if (patrolY < -8f) { patrolY = -8f; patrolDir = 1; }
            }
            float x = RoadX(patrolY) + 0.5f;
            Vector3 next = new Vector3(x, 0f, patrolY);
            Vector3 heading = new Vector3(RoadX(patrolY + 0.1f * patrolDir) - RoadX(patrolY), 0f, 0.1f * patrolDir);
            marcus.position = tileFocus + next + GroundOffset(next);
            if (heading.sqrMagnitude > 1e-6f) marcus.rotation = Quaternion.LookRotation(heading.normalized, Vector3.up);
            if (marcusAnimator != null && !attacking) marcusAnimator.SetFloat("Speed", patrolSpeed);
        }

        private static Vector3 GroundOffset(Vector3 p) => Vector3.zero; // the road corridor is flat

        private void ApplyCamera()
        {
            if (view == null) return;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            view.orthographic = true;
            view.orthographicSize = size;
            view.transform.rotation = rotation;
            view.transform.position = focus - rotation * Vector3.forward * 80f;
        }
    }
}
