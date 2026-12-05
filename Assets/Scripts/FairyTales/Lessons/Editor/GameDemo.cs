using System;
using System.IO;
using FairyTales.Lessons.Learn;
using UnityEditor;
using UnityEngine;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Plays a bundled word game in Play Mode, before it has a card on the home screen:
    ///
    ///   Nooria ▸ Games ▸ Play «Animals of the Quran» / «Alif-Ba» / «Dastarkhan»
    ///   Nooria ▸ Games ▸ Forget word progress     — deletes learn.json: the first day again
    ///   Nooria ▸ Games ▸ Next day                  — moves every review a day earlier
    /// </summary>
    public static class GameDemo
    {
        [MenuItem("Nooria/Games/Play «Animals of the Quran»")]
        public static void PlayAnimals() => Play("animals");

        [MenuItem("Nooria/Games/Play «Alif-Ba»")]
        public static void PlayLetters() => Play("letters");

        [MenuItem("Nooria/Games/Play «Dastarkhan»")]
        public static void PlayDastarkhan() => Play("dastarkhan");

        [MenuItem("Nooria/Games/Play «Cleanliness»")]
        public static void PlayTahara() => Play("tahara");

        [MenuItem("Nooria/Games/Play «Animal Sounds»")]
        public static void PlayAswat() => Play("aswat");

        public static string Play(string id)
        {
            if (!Application.isPlaying) return "enter Play Mode first";
            var game = GameDef.Load(id);
            if (game == null) return "no game " + id;
            bool ok = LessonPlayerScreen.Open(new LessonLaunch
            {
                Id = "game." + id, Game = id, Title = game.Title(LessonStrings.Lang), InstalledOnly = true,
            });
            return ok ? "playing " + id : "no lesson player in the scene";
        }

        [MenuItem("Nooria/Games/Forget word progress")]
        public static string Forget()
        {
            foreach (var p in new[] { LearnStore.FilePath, LearnStore.FilePath + ".bak" })
                if (File.Exists(p)) File.Delete(p);
            LearnStore.ResetForTests();
            return "learn.json deleted";
        }

        /// <summary>Pretends a day has passed: every met item's dates move one day back.</summary>
        [MenuItem("Nooria/Games/Next day")]
        public static string NextDay()
        {
            var data = LearnStore.Data;
            foreach (var item in data.items.Values)
            {
                item.due = Back(item.due);
                item.met = Back(item.met);
                item.last = Back(item.last);
                item.learned = Back(item.learned);
            }
            LearnStore.Save();
            return $"moved {data.items.Count} items a day back";

            static string Back(string day) => LearnProgress.TryParseDay(day, out var d)
                ? LearnProgress.Day(d.AddDays(-1)) : day;
        }

        /// <summary>The child's word progress as text, for checks.</summary>
        public static string Dump()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var p in LearnStore.Data.items)
                sb.Append($"{p.Key}: L{p.Value.level} box{p.Value.box} due {p.Value.due} last {p.Value.last} +{p.Value.right}/-{p.Value.wrong}\n");
            return sb.Length == 0 ? "(no progress)" : sb.ToString();
        }
    }
}
