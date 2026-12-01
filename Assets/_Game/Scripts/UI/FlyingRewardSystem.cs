using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// Pooled reward icons that fly from a screen point to the HUD (UI-004). Code-only: its own overlay
    /// canvas, 20 icons, a quadratic Bezier arc and a 0.8 s EaseOutCubic flight. Reduced motion makes the
    /// icon arrive instantly. The system never blocks gameplay and never throws on bad input.
    /// </summary>
    public sealed class FlyingRewardSystem : MonoBehaviour
    {
        public const int PoolSize = 20;
        public const int SortingOrder = 600;

        private static FlyingRewardSystem instance;

        private RectTransform canvasRect;
        private readonly List<Icon> pool = new List<Icon>(PoolSize);
        private readonly List<Icon> busy = new List<Icon>(PoolSize);
        private readonly Dictionary<Icon, Coroutine> flights = new Dictionary<Icon, Coroutine>(PoolSize);

        public static FlyingRewardSystem Instance => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        public static FlyingRewardSystem EnsureExists()
        {
            if (instance != null) return instance;
            var go = new GameObject("[FlyingRewardSystem]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<FlyingRewardSystem>();
            instance.Build();
            return instance;
        }

        /// <summary>Flies one icon. from/to are screen pixels; a missing sprite flies an amount label only.</summary>
        public void Fly(Sprite icon, Vector2 fromScreen, Vector2 toScreen, int amount = 0, Action onArrive = null)
        {
            if (canvasRect == null) Build();
            Icon item = Rent();
            if (item == null) return;

            Vector2 from = ToCanvas(fromScreen);
            Vector2 to = ToCanvas(toScreen);
            item.Rect.anchoredPosition = from;
            item.Image.sprite = icon;
            item.Image.enabled = icon != null;
            item.Count.text = amount > 0 ? "+" + amount : string.Empty;

            busy.Add(item);
            float duration = FlyingRewardMath.Duration();
            if (duration <= 0f)
            {
                Finish(item, onArrive);
                return;
            }
            flights[item] = StartCoroutine(FlyRoutine(item, from, to, duration, onArrive));
        }

        private IEnumerator FlyRoutine(Icon item, Vector2 from, Vector2 to, float duration, Action onArrive)
        {
            Vector2 control = FlyingRewardMath.ControlPoint(from, to);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = FlyingRewardMath.EaseOutCubic(elapsed / duration);
                item.Rect.anchoredPosition = FlyingRewardMath.Bezier(from, control, to, t);
                yield return null;
            }
            Finish(item, onArrive);
        }

        /// <summary>Returns an icon to the pool and fires its arrival callback once.</summary>
        private void Finish(Icon item, Action onArrive)
        {
            if (item == null) return;
            flights.Remove(item);
            busy.Remove(item);
            item.Root.SetActive(false);
            if (!pool.Contains(item)) pool.Add(item);
            onArrive?.Invoke();
        }

        private Icon Rent()
        {
            if (pool.Count == 0) FinishOldest();
            if (pool.Count == 0) return null;
            Icon item = pool[0];
            pool.RemoveAt(0);
            item.Root.SetActive(true);
            return item;
        }

        /// <summary>Stops only the oldest flight when all 20 icons are in use.</summary>
        private void FinishOldest()
        {
            if (busy.Count == 0) return;
            Icon oldest = busy[0];
            if (flights.TryGetValue(oldest, out Coroutine handle) && handle != null) StopCoroutine(handle);
            Finish(oldest, null);
        }

        private Vector2 ToCanvas(Vector2 screen)
        {
            if (canvasRect == null) return screen;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local)
                ? local
                : screen;
        }

        private void Build()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = (RectTransform)transform;

            for (int i = 0; i < PoolSize; i++)
            {
                var root = new GameObject("Reward_" + i, typeof(RectTransform));
                var rect = (RectTransform)root.transform;
                rect.SetParent(canvasRect, false);
                rect.sizeDelta = new Vector2(96f, 96f);
                root.SetActive(false);

                var image = root.AddComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = true;

                var labelGo = new GameObject("Amount", typeof(RectTransform), typeof(TextMeshProUGUI));
                var labelRect = (RectTransform)labelGo.transform;
                labelRect.SetParent(rect, false);
                labelRect.anchorMin = new Vector2(0f, 0f);
                labelRect.anchorMax = new Vector2(1f, 0.4f);
                labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
                var label = labelGo.GetComponent<TextMeshProUGUI>();
                label.fontSize = 30f;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.color = new Color(0.86f, 0.70f, 0.36f, 1f);
                label.raycastTarget = false;

                pool.Add(new Icon(root, rect, image, label));
            }
        }

        private sealed class Icon
        {
            public readonly GameObject Root;
            public readonly RectTransform Rect;
            public readonly Image Image;
            public readonly TMP_Text Count;

            public Icon(GameObject root, RectTransform rect, Image image, TMP_Text count)
            {
                Root = root; Rect = rect; Image = image; Count = count;
            }
        }
    }
}
