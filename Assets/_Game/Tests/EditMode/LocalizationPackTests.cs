using System.Linq;
using Deadzone.Core;
using Deadzone.Data;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>Extensible localization: extra languages as data packs on top of the built-in Turkish and English.</summary>
    public sealed class LocalizationPackTests
    {
        private const string Json = "{ \"code\": \"xx\", \"name\": \"Testish\", \"entries\": [ { \"key\": \"building.upgrade\", \"text\": \"Upgradeo\" }, { \"key\": \"building.level\", \"text\": \"\" }, { \"key\": \"\", \"text\": \"x\" } ] }";

        [TearDown]
        public void TearDown()
        {
            Loc.SetPack(null, false);
            Loc.SetLanguage(Language.Turkish);
        }

        [Test]
        public void Parse_AcceptsAValidPackAndRejectsBrokenOnes()
        {
            LanguagePack pack = LanguagePack.Parse(Json);
            Assert.IsNotNull(pack);
            Assert.AreEqual("xx", pack.code);
            Assert.AreEqual(1, pack.Count, "empty keys and empty texts are ignored");
            Assert.IsNull(LanguagePack.Parse(""));
            Assert.IsNull(LanguagePack.Parse("{ \"name\": \"NoCode\" }"));
            Assert.IsNull(LanguagePack.Parse("{ \"code\": \"yy\" }"));
        }

        [Test]
        public void AnActivePack_ReplacesTextAndMissingKeysFallBackToTheBuiltInLanguage()
        {
            Loc.SetLanguage(Language.English);
            string before = Loc.T("building.level");
            Loc.SetPack(LanguagePack.Parse(Json), false);
            Assert.AreEqual("Upgradeo", Loc.T("building.upgrade"));
            Assert.AreEqual(before, Loc.T("building.level"), "an untranslated key shows the built-in text, never the raw key");
            Assert.AreNotEqual("building.level", Loc.T("building.level"));

            Loc.SetPack(null, false);
            Assert.AreEqual("Upgrade", Loc.T("building.upgrade"));
        }

        [Test]
        public void ChangingThePackRaisesTheLanguageChangedEvent()
        {
            int raised = 0;
            void Handler() => raised++;
            GameEvents.LanguageChanged += Handler;
            try
            {
                Loc.SetPack(LanguagePack.Parse(Json), false);
                Loc.SetPack(null, false);
            }
            finally { GameEvents.LanguageChanged -= Handler; }
            Assert.AreEqual(2, raised);
        }

        [Test]
        public void MissingKeys_ListsEverythingATranslatorStillHasToDo()
        {
            LanguagePack pack = LanguagePack.Parse(Json);
            var missing = Loc.MissingKeys(pack);
            Assert.AreEqual(Loc.BuiltInKeyCount - 1, missing.Count);
            Assert.IsFalse(missing.Contains("building.upgrade"));
            Assert.IsTrue(missing.Contains("building.level"));
            Assert.AreEqual(Loc.BuiltInKeyCount, Loc.MissingKeys(null).Count);
        }

        [Test]
        public void TheBuiltInLanguagesStayComplete()
        {
            Assert.IsEmpty(Loc.FindIncompleteKeys().ToList(), "every built-in key has Turkish and English text");
            Assert.Greater(Loc.BuiltInKeyCount, 500);
        }

        [Test]
        public void InstalledPacks_DoNotFailWhenNoneAreShipped()
        {
            Assert.DoesNotThrow(() => Loc.InstalledPacks());
        }
    }
}
