using System.Collections.Generic;

namespace Deadzone.UI
{
    /// <summary>Importance of a toast (02.5.7): a refusal the player just caused must not be hidden by a background event, and vice versa nothing is lost.</summary>
    public enum ToastPriority
    {
        /// <summary>Events that happen on their own (construction finished, offline results). They wait for the current message and are never dropped by a newer message.</summary>
        Background = 0,
        /// <summary>Answers to what the player just did (saved, collected). A newer message of the same level replaces the visible one.</summary>
        Info = 1,
        /// <summary>A refused or failed action ("not enough steel"). It interrupts everything lower and is shown at once.</summary>
        Warning = 2
    }

    /// <summary>
    /// Pure state machine behind <see cref="ToastView"/>: one message is visible at a time. Higher priority interrupts, equal priority replaces,
    /// lower priority waits in a short queue (duplicates collapse, the oldest waiting message is dropped past the limit). An interrupted
    /// background message goes back to the front of the queue, so it is still shown afterwards.
    /// </summary>
    public sealed class ToastQueue
    {
        public const float VisibleSeconds = 2.6f;
        public const int WaitingLimit = 3;

        private struct Item
        {
            public string message;
            public ToastPriority priority;
        }

        private readonly List<Item> waiting = new List<Item>();

        public string Current { get; private set; }
        public ToastPriority CurrentPriority { get; private set; }
        public float Remaining { get; private set; }
        public int Waiting => waiting.Count;

        public void Post(string message, ToastPriority priority)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (Current == null) { Display(message, priority); return; }

            if (priority == CurrentPriority)
            {
                if (message == Current) Remaining = VisibleSeconds;     // same message again: keep it on screen a little longer
                else Display(message, priority);                        // newer answer replaces the older one
                return;
            }

            if (priority > CurrentPriority)
            {
                if (CurrentPriority == ToastPriority.Background) waiting.Insert(0, new Item { message = Current, priority = CurrentPriority });
                Display(message, priority);
                return;
            }

            Enqueue(message, priority);                                 // lower priority: wait for the current message
        }

        /// <summary>Advances time. Returns true when the visible message changed (a new one appeared or the last one ended).</summary>
        public bool Tick(float seconds)
        {
            if (Current == null) return false;
            Remaining -= seconds;
            if (Remaining > 0f) return false;
            if (waiting.Count > 0)
            {
                Item next = waiting[0];
                waiting.RemoveAt(0);
                Display(next.message, next.priority);
            }
            else
            {
                Current = null;
                Remaining = 0f;
            }
            return true;
        }

        public void Clear()
        {
            waiting.Clear();
            Current = null;
            Remaining = 0f;
        }

        private void Display(string message, ToastPriority priority)
        {
            Current = message;
            CurrentPriority = priority;
            Remaining = VisibleSeconds;
        }

        private void Enqueue(string message, ToastPriority priority)
        {
            if (waiting.Exists(i => i.message == message)) return;
            // Higher priority waits in front of lower priority, oldest first within a level.
            int index = waiting.Count;
            for (int i = 0; i < waiting.Count; i++)
                if (waiting[i].priority < priority) { index = i; break; }
            waiting.Insert(index, new Item { message = message, priority = priority });
            if (waiting.Count > WaitingLimit) waiting.RemoveAt(waiting.Count - 1);   // drops the least important, most recent one
        }
    }
}
