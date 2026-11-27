using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>The mobile project settings the first Android build starts from (not measured on a device).</summary>
    public sealed class MobileSettingsTests
    {
        [Test]
        public void TheGameIsPortraitOnly()
        {
            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToLandscapeLeft);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToLandscapeRight);
        }

        [Test]
        public void AndroidUsesIl2CppArm64AndARealPackageId()
        {
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.AreEqual(AndroidArchitecture.ARM64, PlayerSettings.Android.targetArchitectures);
            Assert.GreaterOrEqual((int)PlayerSettings.Android.minSdkVersion, 26);
            Assert.AreEqual("com.deadzone.lastempire", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android));
        }

        [Test]
        public void SaveFolderIdentityIsNotChanged()
        {
            Assert.AreEqual("DefaultCompany", PlayerSettings.companyName, "changing this would orphan every existing save folder");
            Assert.AreEqual("DEADZONE: LAST EMPIRE", PlayerSettings.productName);
        }

        [Test]
        public void TheWindowsPlaytestIsStill540By960()
        {
            Assert.AreEqual(540, PlayerSettings.defaultScreenWidth);
            Assert.AreEqual(960, PlayerSettings.defaultScreenHeight);
        }
    }
}
