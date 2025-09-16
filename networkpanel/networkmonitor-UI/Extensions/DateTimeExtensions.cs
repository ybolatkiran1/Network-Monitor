using System;

namespace networkmonitor_UI.Extensions
{
    public static class DateTimeExtensions
    {
        private static readonly TimeZoneInfo TurkeyTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");

        /// <summary>
        /// DateTime'i Türkiye saatine çevirir
        /// </summary>
        public static DateTime ToTurkeyTime(this DateTime dateTime)
        {
            try
            {
                if (dateTime.Kind == DateTimeKind.Utc)
                {
                    return TimeZoneInfo.ConvertTimeFromUtc(dateTime, TurkeyTimeZone);
                }
                else if (dateTime.Kind == DateTimeKind.Local)
                {
                    return TimeZoneInfo.ConvertTime(dateTime, TimeZoneInfo.Local, TurkeyTimeZone);
                }
                else
                {
                    // DateTimeKind.Unspecified ise, UTC olarak kabul et
                    return TimeZoneInfo.ConvertTimeFromUtc(dateTime, TurkeyTimeZone);
                }
            }
            catch
            {
                // Eğer Turkey Standard Time bulunamazsa, UTC+3 olarak hesapla
                return dateTime.AddHours(3);
            }
        }

        /// <summary>
        /// Şu anki zamanı Türkiye saatine çevirir
        /// </summary>
        public static DateTime NowTurkey()
        {
            try
            {
                return TimeZoneInfo.ConvertTime(DateTime.UtcNow, TurkeyTimeZone);
            }
            catch
            {
                // Eğer Turkey Standard Time bulunamazsa, UTC+3 olarak hesapla
                return DateTime.UtcNow.AddHours(3);
            }
        }

        /// <summary>
        /// UTC zamanı Türkiye saatine çevirir
        /// </summary>
        public static DateTime UtcToTurkey(this DateTime utcDateTime)
        {
            try
            {
                return TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, TurkeyTimeZone);
            }
            catch
            {
                // Eğer Turkey Standard Time bulunamazsa, UTC+3 olarak hesapla
                return utcDateTime.AddHours(3);
            }
        }
    }
}
