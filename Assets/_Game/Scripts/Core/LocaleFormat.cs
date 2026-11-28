using System;
using System.Text;
using Deadzone.Data;

namespace Deadzone.Core
{
    /// <summary>
    /// Culture-independent date, time, number and money formatting for the two shipped languages. It never reads the device culture, so a Turkish player
    /// on an English phone (or the reverse) sees the same text as in the screenshots, and tests give the same result on every machine. All clock values
    /// are UTC unix seconds; the offset (minutes) turns them into the player's wall-clock time.
    /// </summary>
    public static class LocaleFormat
    {
        private static readonly string[] EnglishMonths = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

        /// <summary>Offset of this device's time zone at the given moment, in minutes (daylight saving included).</summary>
        public static int LocalOffsetMinutes(long utc)
        {
            try { return (int)TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.FromUnixTimeSeconds(utc)).TotalMinutes; }
            catch (Exception) { return 0; }
        }

        private static DateTime Wall(long utc, int offsetMinutes) => DateTimeOffset.FromUnixTimeSeconds(utc).ToOffset(TimeSpan.FromMinutes(offsetMinutes)).DateTime;

        /// <summary>"UTC+3", "UTC-5", "UTC+5:30", "UTC".</summary>
        public static string OffsetLabel(int offsetMinutes)
        {
            if (offsetMinutes == 0) return "UTC";
            int abs = Math.Abs(offsetMinutes);
            string minutes = abs % 60 == 0 ? string.Empty : ":" + (abs % 60).ToString("00");
            return "UTC" + (offsetMinutes < 0 ? "-" : "+") + (abs / 60) + minutes;
        }

        /// <summary>Turkish "28.11.2026", English "Nov 28, 2026".</summary>
        public static string Date(long utc, int offsetMinutes, Language language)
        {
            DateTime d = Wall(utc, offsetMinutes);
            return language == Language.Turkish ? d.ToString("dd.MM.yyyy") : EnglishMonths[d.Month - 1] + " " + d.Day + ", " + d.Year;
        }

        /// <summary>Turkish 24-hour "14:30", English 12-hour "2:30 PM".</summary>
        public static string Time(long utc, int offsetMinutes, Language language)
        {
            DateTime d = Wall(utc, offsetMinutes);
            if (language == Language.Turkish) return d.ToString("HH:mm");
            int hour = d.Hour % 12 == 0 ? 12 : d.Hour % 12;
            return hour + ":" + d.Minute.ToString("00") + (d.Hour < 12 ? " AM" : " PM");
        }

        /// <summary>Compact date and time without the year, for calendar rows: "28.11 14:30" / "Nov 28, 2:30 PM".</summary>
        public static string ShortDateTime(long utc, int offsetMinutes, Language language)
        {
            DateTime d = Wall(utc, offsetMinutes);
            return language == Language.Turkish ? d.ToString("dd.MM") + " " + Time(utc, offsetMinutes, language)
                : EnglishMonths[d.Month - 1] + " " + d.Day + ", " + Time(utc, offsetMinutes, language);
        }

        /// <summary>"28.11 03:00 → 30.11 03:00" in the given offset; add OffsetLabel once next to it.</summary>
        public static string Range(long startUtc, long endUtc, int offsetMinutes, Language language) =>
            ShortDateTime(startUtc, offsetMinutes, language) + " → " + ShortDateTime(endUtc, offsetMinutes, language);

        /// <summary>
        /// A decimal number in the game's language, not the device's: "12,5" (Turkish) / "12.5" (English). 'format' is a custom numeric format such as "0.#" or "0.00".
        /// UI text must never use the device culture, or an English game on a Turkish phone mixes decimal marks.
        /// </summary>
        public static string Decimal(double value, string format, Language language)
        {
            string text = value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
            return language == Language.Turkish ? text.Replace('.', ',') : text;
        }

        /// <summary>A share as a percent with the language's decimal mark: 0.125 -> "12,50%" / "12.50%".</summary>
        public static string Percent(double fraction, int decimals, Language language) =>
            Decimal(fraction * 100.0, decimals <= 0 ? "0" : "0." + new string('0', decimals), language) + "%";

        /// <summary>Whole number with the language's thousands separator: 1.234.567 (Turkish) / 1,234,567 (English).</summary>
        public static string Number(long value, Language language)
        {
            string digits = Math.Abs(value).ToString();
            var sb = new StringBuilder();
            char separator = language == Language.Turkish ? '.' : ',';
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append(separator);
                sb.Append(digits[i]);
            }
            return (value < 0 ? "-" : string.Empty) + sb;
        }

        /// <summary>Store price with the language's decimal mark: "₺49,99" / "$4.99". Only symbols the UI font can draw are used (₺ and $); every other code is printed as a suffix ("1.234,50 EUR").</summary>
        public static string Money(decimal amount, string currencyCode, Language language)
        {
            string symbol = Symbol(currencyCode);
            long cents = (long)Math.Round(Math.Abs(amount) * 100m, MidpointRounding.AwayFromZero);
            string whole = Number(cents / 100, language);
            string text = whole + (language == Language.Turkish ? "," : ".") + (cents % 100).ToString("00");
            if (amount < 0) text = "-" + text;
            return symbol != null ? symbol + text : text + " " + (currencyCode ?? string.Empty).ToUpperInvariant();
        }

        private static string Symbol(string code)
        {
            switch ((code ?? string.Empty).ToUpperInvariant())
            {
                case "TRY": return "₺";
                case "USD": return "$";
                default: return null;
            }
        }
    }
}
