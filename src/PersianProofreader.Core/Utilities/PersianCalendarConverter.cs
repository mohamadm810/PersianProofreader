using System;
using System.Globalization;

namespace PersianProofreader.Core.Utilities
{
    /// <summary>Offline conversion between Gregorian dates and the Solar Hijri calendar.</summary>
    public static class PersianCalendarConverter
    {
        private static readonly PersianCalendar Calendar = new PersianCalendar();

        public static DateTime ToGregorianDate(int year, int month, int day)
        {
            if (year < 1 || year > 9378)
                throw new ArgumentOutOfRangeException(nameof(year));
            if (month < 1 || month > 12)
                throw new ArgumentOutOfRangeException(nameof(month));
            int maximumDay = Calendar.GetDaysInMonth(year, month);
            if (day < 1 || day > maximumDay)
                throw new ArgumentOutOfRangeException(nameof(day));
            return Calendar.ToDateTime(year, month, day, 0, 0, 0, 0);
        }

        public static DateTime ToGregorianDate(string persianDate)
        {
            if (string.IsNullOrWhiteSpace(persianDate))
                throw new ArgumentException("Persian date cannot be empty.", nameof(persianDate));

            string normalized = persianDate.Trim()
                .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2')
                .Replace('۳', '3').Replace('۴', '4').Replace('۵', '5')
                .Replace('۶', '6').Replace('۷', '7').Replace('۸', '8')
                .Replace('۹', '9').Replace('٠', '0').Replace('١', '1')
                .Replace('٢', '2').Replace('٣', '3').Replace('٤', '4')
                .Replace('٥', '5').Replace('٦', '6').Replace('٧', '7')
                .Replace('٨', '8').Replace('٩', '9')
                .Replace('-', '/').Replace('.', '/');

            string[] parts = normalized.Split('/');
            if (parts.Length != 3 ||
                !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int year) ||
                !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int month) ||
                !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int day))
                throw new FormatException("Date must use year/month/day format.");

            return ToGregorianDate(year, month, day);
        }

        public static string ToPersianDate(DateTime gregorianDate, bool usePersianDigits = true)
        {
            string value = Calendar.GetYear(gregorianDate).ToString("0000", CultureInfo.InvariantCulture) + "/" +
                Calendar.GetMonth(gregorianDate).ToString("00", CultureInfo.InvariantCulture) + "/" +
                Calendar.GetDayOfMonth(gregorianDate).ToString("00", CultureInfo.InvariantCulture);
            return usePersianDigits ? ToPersianDigits(value) : value;
        }

        public static string ToPersianDigits(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            return value.Replace('0', '۰').Replace('1', '۱').Replace('2', '۲')
                .Replace('3', '۳').Replace('4', '۴').Replace('5', '۵')
                .Replace('6', '۶').Replace('7', '۷').Replace('8', '۸').Replace('9', '۹');
        }

        public static string ToLatinDigits(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            return value.Replace('۰', '0').Replace('۱', '1').Replace('۲', '2')
                .Replace('۳', '3').Replace('۴', '4').Replace('۵', '5')
                .Replace('۶', '6').Replace('۷', '7').Replace('۸', '8').Replace('۹', '9')
                .Replace('٠', '0').Replace('١', '1').Replace('٢', '2')
                .Replace('٣', '3').Replace('٤', '4').Replace('٥', '5')
                .Replace('٦', '6').Replace('٧', '7').Replace('٨', '8').Replace('٩', '9');
        }
    }
}
