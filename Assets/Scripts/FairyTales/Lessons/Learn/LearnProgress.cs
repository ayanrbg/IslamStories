using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.Scripting;

namespace FairyTales.Lessons.Learn
{
    /// <summary>
    /// What a check of a word or letter tests (plan §2.13). The value is the level the item
    /// reaches when the check is passed.
    /// </summary>
    public enum LearnCheck
    {
        /// <summary>Hears «бақара» → picks the picture (ступень 2).</summary>
        Recognise = 2,
        /// <summary>Sees the cow → names it (ступень 3; from here the item counts as learned).</summary>
        Name = 3,
        /// <summary>Uses the word: finds it in a scene by the Arabic word alone (ступень 4).</summary>
        Apply = 4,
    }

    /// <summary>
    /// The child's knowledge of each Arabic word and letter (plan §2.13), kept on the phone
    /// in learn.json by <see cref="LearnStore"/>. Pure data and rules: every method takes
    /// "today", so the rules can be checked without a clock.
    ///
    ///  - Levels: 0 — not met, 1 — met (heard, saw, repeated), 2 — recognises by ear,
    ///    3 — names it (learned), 4 — uses it.
    ///  - Spaced review: a met item comes back after 1, 3, 7, 14, 30 days. A right answer on
    ///    the day it is due moves it one interval further; a wrong one brings it back tomorrow
    ///    and, if it tested what the child was supposed to know, a level lower.
    ///  - Practice that is not due (the check right after meeting a word, free play) raises
    ///    the level but leaves the schedule alone.
    /// Items are keyed "game/item" (animals/cow), so games can share the file.
    /// </summary>
    [Serializable, Preserve]
    public class LearnProgress
    {
        public const int CurrentSchema = 1;
        public const int Learned = 3;
        /// <summary>Days to the next review, by box.</summary>
        public static readonly int[] Intervals = { 1, 3, 7, 14, 30 };

        public int schemaVersion = CurrentSchema;
        public Dictionary<string, LearnItem> items = new();

        /// <summary>Fields of a newer build, kept and written back.</summary>
        [JsonExtensionData] public IDictionary<string, JToken> extra;

        public static string Key(string game, string item) => game + "/" + item;

        public LearnItem Get(string key) => items.TryGetValue(key ?? "", out var i) ? i : null;

        public int Level(string key) => Get(key)?.level ?? 0;

        /// <summary>Met items of a game due today or earlier, the most overdue first, then the weakest.</summary>
        public List<string> Due(string game, DateTime today)
        {
            var prefix = game + "/";
            return items
                .Where(p => p.Key.StartsWith(prefix, StringComparison.Ordinal) && p.Value.level > 0
                            && TryParseDay(p.Value.due, out var d) && d <= today.Date)
                .OrderBy(p => p.Value.due, StringComparer.Ordinal)
                .ThenBy(p => p.Value.level)
                .Select(p => p.Key)
                .ToList();
        }

        /// <summary>Items of a game at level 3 or higher — what the parent's report calls learned.</summary>
        public int LearnedCount(string game)
        {
            var prefix = game + "/";
            return items.Count(p => p.Key.StartsWith(prefix, StringComparison.Ordinal) && p.Value.level >= Learned);
        }

        // ─────────────────────────── changes ───────────────────────────

        /// <summary>The child met the item (saw, heard and repeated it). True the first time.</summary>
        public bool Meet(string key, DateTime today)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (items.TryGetValue(key, out var item) && item.level > 0) return false;
            var day = Day(today);
            items[key] = new LearnItem
            {
                level = 1,
                box = 0,
                met = day,
                last = day,
                due = Day(today.AddDays(Intervals[0])),
            };
            return true;
        }

        /// <summary>
        /// The first try of a check. <paramref name="correct"/> is that first try only: a child
        /// who gets it on the second go still needs the item sooner.
        /// </summary>
        public LearnAnswer Answer(string key, LearnCheck check, bool correct, DateTime today)
        {
            var result = new LearnAnswer();
            if (string.IsNullOrEmpty(key)) return result;
            if (!items.TryGetValue(key, out var item) || item.level == 0)
            {
                Meet(key, today);
                item = items[key];
            }

            var day = Day(today);
            result.LevelBefore = item.level;
            result.GapDays = TryParseDay(item.last, out var last) ? (today.Date - last).Days : 0;
            result.Review = TryParseDay(item.due, out var due) && due <= today.Date && item.last != day;
            result.DaysSinceLearned = TryParseDay(item.learned, out var learned) ? (today.Date - learned).Days : -1;

            int tested = (int)check;
            if (correct)
            {
                item.right++;
                item.level = Math.Max(item.level, tested);
                if (result.Review)
                {
                    item.box = Math.Min(item.box + 1, Intervals.Length - 1);
                    item.due = Day(today.AddDays(Intervals[item.box]));
                }
                if (item.level >= Learned && string.IsNullOrEmpty(item.learned)) item.learned = day;
            }
            else
            {
                item.wrong++;
                // Lower only for what the child was supposed to know already.
                if (tested <= item.level) item.level = Math.Max(1, item.level - 1);
                item.box = 0;
                item.due = Day(today.AddDays(Intervals[0]));
            }
            item.last = day;
            result.LevelAfter = item.level;
            return result;
        }

        // ─────────────────────────── days ───────────────────────────

        public static string Day(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public static bool TryParseDay(string s, out DateTime day)
            => DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
    }

    [Serializable, Preserve]
    public class LearnItem
    {
        /// <summary>0 — not met … 4 — uses it.</summary>
        public int level;
        /// <summary>Index into <see cref="LearnProgress.Intervals"/>.</summary>
        public int box;
        /// <summary>Day of the next review (yyyy-MM-dd).</summary>
        public string due;
        /// <summary>Day the child met it.</summary>
        public string met;
        /// <summary>Day of the last check or meeting.</summary>
        public string last;
        /// <summary>Day it first reached level 3 — the 7-day recall measure counts from it.</summary>
        public string learned;
        public int right;
        public int wrong;
    }

    /// <summary>What one answer did — for analytics and the step's reaction.</summary>
    public struct LearnAnswer
    {
        public int LevelBefore;
        public int LevelAfter;
        /// <summary>It was the item's scheduled review (due today or overdue, first check today).</summary>
        public bool Review;
        /// <summary>Days since the item was last seen.</summary>
        public int GapDays;
        /// <summary>Days since it was first learned, -1 if never.</summary>
        public int DaysSinceLearned;
    }
}
