using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>Preview scene helper: slow turntable and a looping tour through the shared Humanoid Animator states.</summary>
    public sealed class CharacterPreview : MonoBehaviour
    {
        public Animator animator;
        public float degreesPerSecond = 25f;
        public float secondsPerState = 3f;

        private static readonly string[] Tour = { "Idle", "Walk", "Run", "Attack", "Hit", "Death" };
        private float timer;
        private int index;

        private void Update()
        {
            transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
            if (animator == null) return;
            timer += Time.deltaTime;
            if (timer < secondsPerState) return;
            timer = 0f;
            index = (index + 1) % Tour.Length;
            animator.Play(Tour[index], 0, 0f);
        }
    }
}
