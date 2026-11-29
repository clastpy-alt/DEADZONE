using Deadzone.Core;
using Deadzone.Data;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>06.7: HQ V4 and hero detail strings exist and render real copy in TR/EN (not raw keys or blanks).</summary>
    public sealed class LocalizationScreenKeyTests
    {
        private static readonly string[] HeadquartersKeys =
        {
            "hq.title", "hq.level", "hq.officer", "hq.info", "hq.close", "hq.go", "hq.max", "hq.max.desc",
            "hq.stat.cap", "hq.stat.attack", "hq.stat.sp", "hq.stat.defense", "hq.stat.power", "hq.stat.facility", "hq.stat.time",
            "hq.col.level", "hq.col.cap"
        };

        private static readonly string[] HeroDetailKeys =
        {
            "herodetail.go", "herodetail.coming", "heropreview.empty", "hero.skill.raise", "hq.instant", "up.upgrade.title"
        };

        private Language start;

        [SetUp]
        public void SetUp() => start = Loc.Current;

        [TearDown]
        public void TearDown() => Loc.SetLanguage(start);

        [Test]
        public void HeadquartersAndHeroDetail_KeysExist_InTurkishAndEnglish()
        {
            foreach (Language language in new[] { Language.Turkish, Language.English })
            {
                Loc.SetLanguage(language);
                foreach (string key in HeadquartersKeys)
                {
                    Assert.IsTrue(Loc.Has(key), key);
                    string text = Loc.T(key);
                    Assert.IsNotEmpty(text, key);
                    Assert.AreNotEqual(key, text, language + " shows raw key for " + key);
                }
                foreach (string key in HeroDetailKeys)
                {
                    Assert.IsTrue(Loc.Has(key), key);
                    string text = Loc.T(key);
                    Assert.IsNotEmpty(text, key);
                    Assert.AreNotEqual(key, text, language + " shows raw key for " + key);
                }
            }
        }
    }
}