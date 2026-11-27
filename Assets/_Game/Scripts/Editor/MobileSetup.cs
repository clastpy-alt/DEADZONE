using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Android/mobile project settings (portrait only, IL2CPP, ARM64, proper package id). Idempotent. The Android build module is NOT installed on this
    /// machine, so nothing here has been built or measured on a device; these are the settings a first Android build will start from.
    /// The company and product names are deliberately left alone: they decide the save folder of existing players.
    /// </summary>
    public static class MobileSetup
    {
        public const string AndroidPackageId = "com.deadzone.lastempire";

        [MenuItem("Tools/DEADZONE/Setup Mobile Project Settings", priority = 70)]
        public static void Apply()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)Mathf.Max(26, (int)PlayerSettings.Android.minSdkVersion);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidPackageId);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            Debug.Log("[DEADZONE] Mobile project settings applied.");
        }
    }
}
