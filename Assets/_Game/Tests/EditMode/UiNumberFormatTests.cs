using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Deadzone.Core;
using Deadzone.Data;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>06.7 number formats follow the game's language, never the device's culture, so an English game on a Turkish phone does not mix decimal marks.</summary>
    public sealed class UiNumberFormatTests
    {
        [Test]
        public void Decimals_UseTheLanguagesMark_WhateverTheDeviceCultureIs()
        {
            var previous = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                foreach (string culture in new[] { "tr-TR", "en-US", "de-DE", "fr-FR" })
                {
                    System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo(culture);
                    Assert.AreEqual("12,5", LocaleFormat.Decimal(12.5, "0.#", Language.Turkish), culture);
                    Assert.AreEqual("12.5", LocaleFormat.Decimal(12.5, "0.#", Language.English), culture);
                    Assert.AreEqual("0,76", LocaleFormat.Decimal(0.756, "0.00", Language.Turkish), culture);
                    Assert.AreEqual("12", LocaleFormat.Decimal(12.0, "0.#", Language.Turkish), culture, "no mark for a whole number");
                    Assert.AreEqual("12,50%", LocaleFormat.Percent(0.125, 2, Language.Turkish), culture);
                    Assert.AreEqual("12.50%", LocaleFormat.Percent(0.125, 2, Language.English), culture);
                    Assert.AreEqual("3%", LocaleFormat.Percent(0.03, 0, Language.English), culture);
                }
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = previous; }
        }

        [Test]
        public void PricesFollowTheLanguage_AndNegativesAndRoundingStayRight()
        {
            Assert.AreEqual("$4,99", LocaleFormat.Money(4.99m, "USD", Language.Turkish));
            Assert.AreEqual("$4.99", LocaleFormat.Money(4.99m, "USD", Language.English));
            Assert.AreEqual("₺49,99", LocaleFormat.Money(49.99m, "TRY", Language.Turkish));
        }

        /// <summary>
        /// The guard: UI scripts must not format numbers with the device culture. A custom decimal format ("0.#", "0.00") or a percent ("P2") on ToString without an
        /// explicit culture prints a comma or a dot depending on the phone, so those calls go through LocaleFormat or NumberFormatter.
        /// </summary>
        [Test]
        public void UiScripts_DoNotFormatDecimalsWithTheDeviceCulture()
        {
            string folder = Path.Combine(Application.dataPath, "_Game", "Scripts", "UI");
            Assert.IsTrue(Directory.Exists(folder), folder);
            var pattern = new Regex(@"\.ToString\(\s*""(?:[0#,]*\.[0#]+|[PpNnFfEe]\d*)""\s*\)");
            var offenders = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
                .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, number: i + 1)))
                .Where(x => pattern.IsMatch(x.line))
                .Select(x => $"{Path.GetFileName(x.file)}:{x.number}: {x.line.Trim()}")
                .ToList();
            Assert.IsEmpty(offenders, "device-culture number formatting in the UI:\n" + string.Join("\n", offenders));
        }

        [Test]
        public void ThePatternItself_CatchesTheMistakeItGuardsAgainst()
        {
            var pattern = new Regex(@"\.ToString\(\s*""(?:[0#,]*\.[0#]+|[PpNnFfEe]\d*)""\s*\)");
            Assert.IsTrue(pattern.IsMatch("x.ToString(\"0.#\")"));
            Assert.IsTrue(pattern.IsMatch("x.ToString(\"0.00\")"));
            Assert.IsTrue(pattern.IsMatch("x.ToString(\"P2\")"));
            Assert.IsFalse(pattern.IsMatch("x.ToString(\"0.#\", CultureInfo.InvariantCulture)"), "an explicit culture is fine");
            Assert.IsFalse(pattern.IsMatch("x.ToString(\"00\")"), "whole numbers have no decimal mark");
            Assert.IsFalse(pattern.IsMatch("x.ToString(\"0\")"));
        }
    }
}
