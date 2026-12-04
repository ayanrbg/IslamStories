using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace FairyTales.Lessons.Learn
{
    /// <summary>
    /// Loads and saves <see cref="LearnProgress"/> (persistentDataPath/learn.json, with a
    /// backup). Only on the phone for now; syncing with the server comes with the parent's
    /// report (plan stage 2).
    /// </summary>
    public static class LearnStore
    {
        private const string FileName = "learn.json";
        private const string AgeKey = "nooria_child_age";

        private static LearnProgress _data;

        public static event Action Changed;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static LearnProgress Data => _data ??= Load();

        /// <summary>
        /// The child's age in years, 3–8; 0 — not asked yet (the new onboarding asks it,
        /// plan §2.10). Sets which steps a session shows.
        /// </summary>
        public static int ChildAge
        {
            get => PlayerPrefs.GetInt(AgeKey, 0);
            set { PlayerPrefs.SetInt(AgeKey, Mathf.Clamp(value, 0, 12)); PlayerPrefs.Save(); }
        }

        public static bool Meet(string key)
        {
            var first = Data.Meet(key, DateTime.Now);
            if (first) Save();
            return first;
        }

        public static LearnAnswer Answer(string key, LearnCheck check, bool correct)
        {
            var result = Data.Answer(key, check, correct, DateTime.Now);
            Save();
            // The measure of the whole method (plan §2.13): of the words learned a week ago
            // or more, how many the child still recalls. The server sums these up.
            Diagnostics.Analytics.Log("learn_answer", ("item", key), ("check", check.ToString().ToLowerInvariant()),
                ("correct", correct), ("review", result.Review), ("gap_days", result.GapDays),
                ("since_learned", result.DaysSinceLearned), ("level", result.LevelAfter));
            return result;
        }

        public static void Save()
        {
            if (_data == null) return;
            try
            {
                LessonFiles.WriteAtomic(FilePath, JsonConvert.SerializeObject(_data), keepBackup: true);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Learn] save failed: {e.Message}");
                Diagnostics.RemoteLog.Event("learn_save_fail", e.Message);
            }
            Changed?.Invoke();
        }

        private static LearnProgress Load()
            => TryRead(FilePath) ?? TryRead(FilePath + ".bak") ?? new LearnProgress();

        private static LearnProgress TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var data = JsonConvert.DeserializeObject<LearnProgress>(File.ReadAllText(path));
                if (data != null) data.items ??= new();
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Learn] {Path.GetFileName(path)} unreadable: {e.Message}");
                return null;
            }
        }

        /// <summary>Forget the loaded copy so the next access reads the file again.</summary>
        internal static void ResetForTests() => _data = null;
    }
}
