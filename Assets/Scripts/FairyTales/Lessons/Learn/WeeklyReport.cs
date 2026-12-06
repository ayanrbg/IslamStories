using System;
using System.Collections.Generic;
using System.Linq;

namespace FairyTales.Lessons.Learn
{
    /// <summary>
    /// The parent's report for the last 7 days (plan §2.13): words the child met for the first
    /// time, words that reached level 3 (remembered days later), what is due to say together,
    /// and a family task that changes every week.
    /// </summary>
    public class WeeklyReport
    {
        public const int Days = 7;

        /// <summary>Item keys (game/item), the newest first.</summary>
        public List<string> met = new();
        public List<string> learned = new();
        public List<string> due = new();

        public static WeeklyReport Make(LearnProgress p, DateTime today)
        {
            var from = today.Date.AddDays(1 - Days);
            bool InWeek(string day) => LearnProgress.TryParseDay(day, out var d) && d >= from && d <= today.Date;
            var r = new WeeklyReport();
            foreach (var (key, item) in p.items.OrderByDescending(i => i.Value.met, StringComparer.Ordinal))
            {
                if (item.level <= 0) continue;
                if (InWeek(item.met)) r.met.Add(key);
                if (item.level >= LearnProgress.Learned && InWeek(item.learned)) r.learned.Add(key);
                if (LearnProgress.TryParseDay(item.due, out var d) && d <= today.Date) r.due.Add(key);
            }
            return r;
        }

        /// <summary>The family task of the week: they come in turn, one a week.</summary>
        public static int TaskIndex(DateTime today, int count)
        {
            if (count <= 0) return 0;
            int weeks = (int)Math.Floor((today.Date - new DateTime(2026, 1, 5)).TotalDays / 7);
            return (weeks % count + count) % count;
        }
    }
}
