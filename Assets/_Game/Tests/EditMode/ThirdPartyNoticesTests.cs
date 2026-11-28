using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>10.4.4: the notices that must ship with the game (SIL OFL for the default font) are in Resources, and the license inventory exists.</summary>
    public sealed class ThirdPartyNoticesTests
    {
        [Test]
        public void ShippedNotices_ContainTheFontLicense()
        {
            var notices = Resources.Load<TextAsset>("ThirdPartyNotices");
            Assert.IsNotNull(notices, "Resources/ThirdPartyNotices.txt ships with the build");
            StringAssert.Contains("Liberation", notices.text);
            StringAssert.Contains("SIL OPEN FONT LICENSE", notices.text);
            StringAssert.Contains("original works of the project", notices.text);
        }

        [Test]
        public void LicenseInventory_ExistsWithAGeneratedPackageTable()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string text = File.ReadAllText(Path.Combine(root, "THIRD_PARTY_LICENSES.md"));
            StringAssert.Contains("com.unity.addressables", text);
            StringAssert.Contains("Unity Companion License", text);
            StringAssert.Contains("AUTO:packages:begin", text);
        }
    }
}
