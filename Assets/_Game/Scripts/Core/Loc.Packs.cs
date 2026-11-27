using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Core
{
    [Serializable]
    public sealed class LanguagePackEntry
    {
        public string key;
        public string text;
    }

    /// <summary>
    /// An extra language as data: drop a JSON file in Resources/Localization (code, name, entries) and it appears in the language list; no code change.
    /// Keys missing from a pack fall back to the built-in Turkish/English text, so a partial translation never shows raw keys.
    /// </summary>
    [Serializable]
    public sealed class LanguagePack
    {
        public string code;
        public string name;
        public List<LanguagePackEntry> entries = new List<LanguagePackEntry>();

        private Dictionary<string, string> lookup;

        public bool TryGet(string key, out string text)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<string, string>();
                foreach (LanguagePackEntry e in entries) if (e != null && !string.IsNullOrEmpty(e.key) && !string.IsNullOrEmpty(e.text)) lookup[e.key] = e.text;
            }
            return lookup.TryGetValue(key, out text);
        }

        public int Count { get { TryGet("", out _); return lookup.Count; } }

        public static LanguagePack Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            LanguagePack pack = JsonUtility.FromJson<LanguagePack>(json);
            return pack == null || string.IsNullOrEmpty(pack.code) || string.IsNullOrEmpty(pack.name) ? null : pack;
        }
    }

    public static partial class Loc
    {
        public const string PackPref = "deadzone.language.pack";
        public const string PackFolder = "Localization";

        /// <summary>The extra language in use, or null when Turkish/English (the built-in languages) are used.</summary>
        public static LanguagePack ActivePack { get; private set; }

        public static List<LanguagePack> InstalledPacks()
        {
            var list = new List<LanguagePack>();
            foreach (TextAsset asset in Resources.LoadAll<TextAsset>(PackFolder))
            {
                LanguagePack pack = LanguagePack.Parse(asset.text);
                if (pack != null && !list.Exists(p => p.code == pack.code)) list.Add(pack);
            }
            return list;
        }

        public static void SetPack(LanguagePack pack, bool save = true)
        {
            ActivePack = pack;
            if (save)
            {
                PlayerPrefs.SetString(PackPref, pack == null ? "" : pack.code);
                PlayerPrefs.Save();
            }
            GameEvents.RaiseLanguageChanged();
        }

        /// <summary>Re-activates the pack chosen last time (if it is still installed).</summary>
        public static void RestorePack()
        {
            string code = PlayerPrefs.GetString(PackPref, "");
            if (string.IsNullOrEmpty(code)) return;
            LanguagePack pack = InstalledPacks().Find(p => p.code == code);
            if (pack != null) ActivePack = pack;
        }

        /// <summary>Every built-in key that a pack does not translate yet (for translators and tests).</summary>
        public static List<string> MissingKeys(LanguagePack pack)
        {
            var missing = new List<string>();
            foreach (KeyValuePair<string, string[]> pair in AllEntries())
                if (pack == null || !pack.TryGet(pair.Key, out _)) missing.Add(pair.Key);
            return missing;
        }

        public static int BuiltInKeyCount { get { int n = 0; foreach (var _ in AllEntries()) n++; return n; } }

        private static bool TryPack(string key, out string text)
        {
            text = null;
            return ActivePack != null && ActivePack.TryGet(key, out text);
        }
    }
}
