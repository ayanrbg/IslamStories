using System;
using System.Globalization;
using UnityEngine;

namespace FairyTales.Lessons.Learn
{
    /// <summary>
    /// The free daily limit of game sessions (plan §2.11): the first day is free in full, then
    /// <see cref="FreeSessions"/> sessions a day; the next one stops in the middle, on the step
    /// where the child looks for the word in the scene (find / hide / show on yourself), with an
    /// offer for the parent. Subscribers never meet it. The numbers will come from /api/config.
    /// </summary>
    public static class DailyLimit
    {
        /// <summary>Free sessions a day after the first day.</summary>
        public static int FreeSessions = 3;

        /// <summary>
        /// Off for the TestFlight build (2026-12-07): testers play without the limit. Turn on
        /// before the store release.
        /// </summary>
        public static bool Enabled = false;

        private const string DayKey = "nooria_limit_day";
        private const string CountKey = "nooria_limit_count";
        private const string FirstKey = "nooria_limit_first";

        /// <summary>Whether a session that is the <paramref name="sessionToday"/>-th of the day stops.</summary>
        public static bool Stops(bool subscribed, DateTime now, DateTime firstDay, int sessionToday, int free)
            => !subscribed && now.Date > firstDay.Date && sessionToday > free;

        /// <summary>Whether the step is where the limit is met: the child's first search in the scene.</summary>
        public static bool IsStopStep(LessonStep step) => step is FindStep || step is HideStep || step is BodyStep;

        /// <summary>Counts a session that starts now; returns its number today (1, 2, …).</summary>
        public static int CountSession(DateTime now)
        {
            if (!PlayerPrefs.HasKey(FirstKey)) PlayerPrefs.SetString(FirstKey, Day(now));
            int count = PlayerPrefs.GetString(DayKey, "") == Day(now) ? PlayerPrefs.GetInt(CountKey, 0) : 0;
            PlayerPrefs.SetString(DayKey, Day(now));
            PlayerPrefs.SetInt(CountKey, ++count);
            PlayerPrefs.Save();
            return count;
        }

        public static DateTime FirstDay(DateTime now) =>
            DateTime.TryParseExact(PlayerPrefs.GetString(FirstKey, ""), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : now;

        /// <summary>Time until a new free session: midnight.</summary>
        public static TimeSpan UntilTomorrow(DateTime now) => now.Date.AddDays(1) - now;

        /// <summary>Forgets the counts (tests, the demo).</summary>
        public static void Reset()
        {
            PlayerPrefs.DeleteKey(DayKey);
            PlayerPrefs.DeleteKey(CountKey);
            PlayerPrefs.DeleteKey(FirstKey);
        }

        private static string Day(DateTime d) => d.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
    }
}
