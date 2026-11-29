using System;
using System.Collections.Generic;

namespace Deadzone.Core
{
    /// <summary>Where an external asset stands. Explicit values; the order is the order of readiness.</summary>
    public enum AssetStatus
    {
        /// <summary>Cannot be used: wrong engine, no usable format, ripped from a game, or not owned. Recorded and skipped.</summary>
        Blocked = 0,
        /// <summary>Listed but the licence wording or the files have not been verified yet. Nothing may be imported.</summary>
        NeedsVerification = 1,
        /// <summary>Licence verified, files in the inbox: may be imported and optimised.</summary>
        Ready = 2,
        /// <summary>Already imported and in use.</summary>
        Integrated = 3
    }

    /// <summary>
    /// One external asset package (Fab, Unity Asset Store, own work). Metadata only: the raw licensed files never go into the repository, this record does.
    /// The same rules decide every package: engine and format must allow Unity, the licence must be verified, nothing may come from another game, and a package
    /// that forbids AI use must never be opened, viewed or screenshotted by an AI tool.
    /// </summary>
    [Serializable]
    public sealed class AssetManifest
    {
        public string id;
        public string title;
        public string seller;
        public string source;                 // fab | unity-asset-store | own
        public string listingUrl;
        public string price;                  // free | owned | paid | unknown
        public string licenseKind;            // standard | professional | ue-only | cc0 | own | unknown
        public string licenseQuote;           // wording copied from the listing, empty when the page shows none
        public bool licenseVerified;
        public bool aiUsageAllowed = true;    // the listing's "Allows usage with AI"; false means file handling only, no AI viewing
        public bool generatedWithAi;
        public bool extractedFromGame;        // must stay false; true is always blocked
        public bool downloaded;               // the files are on this machine
        public string[] engines = Array.Empty<string>();   // unity | unreal | godot ...
        public string[] formats = Array.Empty<string>();   // fbx | glb | png | wav ...
        public int sizeMb;
        public int maxTextureSize;            // largest texture in the package, 0 = unknown
        public string purpose;
        public string notes;
    }

    [Serializable]
    public sealed class AssetManifestFile
    {
        public AssetManifest[] assets = Array.Empty<AssetManifest>();
    }

    public static class AssetManifestRules
    {
        /// <summary>Formats that can be turned into Unity assets with the official tools (the task list: FBX, GLB, GLTF, BLEND, PNG, TGA, WAV).</summary>
        public static readonly string[] UsableFormats = { "fbx", "glb", "gltf", "blend", "png", "tga", "wav", "unitypackage", "sbsar" };

        /// <summary>Above this a mobile texture is reduced before it ships (the budget targets 1K and 2K maps).</summary>
        public const int MobileTextureLimit = 2048;
        /// <summary>A package larger than this is reviewed before import; the whole game must stay under 5 GB.</summary>
        public const int LargePackageMb = 300;

        private static bool Has(string[] list, string value) =>
            list != null && Array.Exists(list, x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase));

        public static AssetStatus Classify(AssetManifest m)
        {
            if (m == null) return AssetStatus.Blocked;
            if (m.extractedFromGame) return AssetStatus.Blocked;
            if (string.Equals(m.licenseKind, "ue-only", StringComparison.OrdinalIgnoreCase)) return AssetStatus.Blocked;
            if (string.Equals(m.price, "paid", StringComparison.OrdinalIgnoreCase)) return AssetStatus.Blocked;      // never buy: owned or free only
            bool engineOk = Has(m.engines, "unity");
            bool convertible = m.formats != null && Array.Exists(m.formats, f => Has(UsableFormats, f));
            if (!engineOk && !convertible) return AssetStatus.Blocked;
            if (!m.licenseVerified || !m.downloaded) return AssetStatus.NeedsVerification;
            return AssetStatus.Ready;
        }

        /// <summary>Why a package is not Ready, in one line each; empty when it is.</summary>
        public static List<string> Reasons(AssetManifest m)
        {
            var reasons = new List<string>();
            if (m == null) { reasons.Add("no record"); return reasons; }
            if (m.extractedFromGame) reasons.Add("taken from another game");
            if (string.Equals(m.licenseKind, "ue-only", StringComparison.OrdinalIgnoreCase)) reasons.Add("Unreal Engine only licence");
            if (string.Equals(m.price, "paid", StringComparison.OrdinalIgnoreCase)) reasons.Add("paid (never bought automatically)");
            if (!Has(m.engines, "unity") && !(m.formats != null && Array.Exists(m.formats, f => Has(UsableFormats, f)))) reasons.Add("no Unity support and no convertible format");
            if (!m.licenseVerified) reasons.Add("licence wording not verified");
            if (!m.downloaded) reasons.Add("files not on this machine");
            return reasons;
        }

        /// <summary>True when no AI tool may read, view, screenshot or transfer the files.</summary>
        public static bool FileHandlingOnly(AssetManifest m) => m != null && !m.aiUsageAllowed;

        /// <summary>Problems with the record itself (missing fields, impossible combinations), one message each.</summary>
        public static List<string> Validate(AssetManifest m)
        {
            var problems = new List<string>();
            if (m == null) { problems.Add("null record"); return problems; }
            string label = string.IsNullOrEmpty(m.id) ? "(no id)" : m.id;
            if (string.IsNullOrEmpty(m.id)) problems.Add(label + ": no id");
            if (string.IsNullOrEmpty(m.title)) problems.Add(label + ": no title");
            if (string.IsNullOrEmpty(m.source)) problems.Add(label + ": no source");
            if (string.IsNullOrEmpty(m.purpose)) problems.Add(label + ": no purpose");
            if (m.source == "fab" && string.IsNullOrEmpty(m.listingUrl) && m.downloaded) problems.Add(label + ": a downloaded Fab package needs its listing URL");
            if (m.licenseVerified && string.IsNullOrEmpty(m.licenseQuote) && m.licenseKind != "own") problems.Add(label + ": a verified licence needs its quoted wording");
            if (m.licenseVerified && (string.IsNullOrEmpty(m.licenseKind) || m.licenseKind == "unknown")) problems.Add(label + ": a verified licence needs its kind");
            if (m.sizeMb < 0 || m.maxTextureSize < 0) problems.Add(label + ": negative size");
            if (m.maxTextureSize > MobileTextureLimit && !(m.notes ?? string.Empty).Contains("downsample")) problems.Add(label + $": textures up to {m.maxTextureSize} px need a downsample plan in the notes");
            if (m.extractedFromGame && Classify(m) != AssetStatus.Blocked) problems.Add(label + ": an asset taken from a game must be blocked");
            return problems;
        }
    }
}
