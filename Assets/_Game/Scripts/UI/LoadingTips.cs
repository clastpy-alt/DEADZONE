using System;
using Deadzone.Data;
using UnityEngine;

namespace Deadzone.UI
{
    [Serializable]
    public sealed class LoadingTipEntry
    {
        public string tr;
        public string en;
    }

    [Serializable]
    public sealed class LoadingTipFile
    {
        public LoadingTipEntry[] tips;
    }

    /// <summary>
    /// 7.txt / loading tips: data-driven, localized gameplay tips shown on the loading screen.
    /// Source: Assets/_Game/Resources/LoadingTips.json (editable without recompiling).
    /// Every tip must describe an actually implemented mechanic; the test suite enforces the minimum count,
    /// full TR/EN coverage and uniqueness. If the resource is missing the overlay falls back to Loc keys.
    /// </summary>
    public static class LoadingTips
    {
        public const string ResourcePath = "LoadingTips";
        public const int MinimumTipCount = 30;

        private static readonly string[] FallbackKeys =
        {
            "loading.tip.1", "loading.tip.2", "loading.tip.3", "loading.tip.4"
        };

        private static LoadingTipEntry[] cached;
        private static bool attempted;

        public static int Count => Entries.Length;

        public static LoadingTipEntry[] Entries
        {
            get
            {
                EnsureLoaded();
                return cached ?? Array.Empty<LoadingTipEntry>();
            }
        }

        /// <summary>Index for a new screen; safe when the data file is missing.</summary>
        public static int RandomIndex()
        {
            int count = Count;
            return count == 0 ? 0 : UnityEngine.Random.Range(0, count);
        }

        /// <summary>Localized tip text for an index. Falls back to the built-in Loc tips when the file is absent.</summary>
        public static string TextAt(int index)
        {
            LoadingTipEntry[] entries = Entries;
            if (entries.Length == 0)
            {
                if (FallbackKeys.Length == 0) return string.Empty;
                int fallback = Mathf.Abs(index) % FallbackKeys.Length;
                return Core.Loc.T(FallbackKeys[fallback]);
            }

            LoadingTipEntry entry = entries[Mathf.Abs(index) % entries.Length];
            string text = Core.Loc.Current == Language.English ? entry.en : entry.tr;
            return string.IsNullOrWhiteSpace(text) ? entry.tr : text;
        }

        /// <summary>True when the shipped data file is present, complete and large enough.</summary>
        public static bool Validate(out string reason)
        {
            LoadingTipFile file = LoadFile();
            if (file == null || file.tips == null)
            {
                reason = $"Resources/{ResourcePath}.json is missing or unreadable";
                return false;
            }
            if (file.tips.Length < MinimumTipCount)
            {
                reason = $"only {file.tips.Length} tips; at least {MinimumTipCount} required";
                return false;
            }
            var tr = new System.Collections.Generic.HashSet<string>();
            var en = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < file.tips.Length; i++)
            {
                LoadingTipEntry tip = file.tips[i];
                if (tip == null || string.IsNullOrWhiteSpace(tip.tr) || string.IsNullOrWhiteSpace(tip.en))
                {
                    reason = $"tip {i} is missing its TR or EN text";
                    return false;
                }
                if (!tr.Add(tip.tr.Trim()))
                {
                    reason = $"tip {i} repeats a Turkish text";
                    return false;
                }
                if (!en.Add(tip.en.Trim()))
                {
                    reason = $"tip {i} repeats an English text";
                    return false;
                }
            }
            reason = $"{file.tips.Length} localized tips";
            return true;
        }

        /// <summary>Test hook: clears the cache so the next call re-reads Resources.</summary>
        public static void Invalidate()
        {
            cached = null;
            attempted = false;
        }

        private static void EnsureLoaded()
        {
            if (attempted) return;
            attempted = true;
            LoadingTipFile file = LoadFile();
            if (file != null && file.tips != null && file.tips.Length > 0) cached = file.tips;
        }

        private static LoadingTipFile LoadFile()
        {
            TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text)) return null;
            try
            {
                return JsonUtility.FromJson<LoadingTipFile>(asset.text);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
