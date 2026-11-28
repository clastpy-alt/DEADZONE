using TMPro;
using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>Short non-blocking message ("locked", "saved"). Show() is a no-op if no toast exists. Priorities: see <see cref="ToastQueue"/>.</summary>
    public sealed class ToastView : MonoBehaviour
    {
        private static ToastView instance;

        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text label;

        private readonly ToastQueue queue = new ToastQueue();

        public void Bind(CanvasGroup canvasGroup, TMP_Text text)
        {
            group = canvasGroup;
            label = text;
        }

        /// <summary>Answer to something the player just did.</summary>
        public static void Show(string message) => Post(message, ToastPriority.Info);

        /// <summary>A refused or failed action: shown at once, interrupts lower messages.</summary>
        public static void Warn(string message) => Post(message, ToastPriority.Warning);

        /// <summary>An event that happened on its own (construction finished): waits for the current message instead of hiding it.</summary>
        public static void Background(string message) => Post(message, ToastPriority.Background);

        /// <summary>The message on screen right now (null when none), for tests and diagnostics.</summary>
        public static string CurrentMessage => instance != null ? instance.queue.Current : null;

        private static void Post(string message, ToastPriority priority)
        {
            if (instance != null) instance.Display(message, priority);
        }

        private void Awake()
        {
            instance = this;
            if (group != null) group.alpha = 0f;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Display(string message, ToastPriority priority)
        {
            queue.Post(message, priority);
            Apply();
        }

        private void Apply()
        {
            if (label != null && queue.Current != null) label.text = queue.Current;
            if (group != null) group.alpha = queue.Current == null ? 0f : 1f;
        }

        private void Update()
        {
            if (queue.Current == null) return;
            if (queue.Tick(Time.unscaledDeltaTime)) { Apply(); return; }
            if (group != null) group.alpha = Mathf.Clamp01(queue.Remaining / 0.4f);
        }
    }
}
