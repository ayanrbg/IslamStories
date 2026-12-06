using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Opens the new onboarding in Play Mode for screenshots (unity command eval):
    ///   OnboardingDemo.Open("plan"); OnboardingDemo.Tap(0); OnboardingDemo.Primary();
    /// </summary>
    public static class OnboardingDemo
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static OnboardingFlowScreen S => Object.FindAnyObjectByType<OnboardingFlowScreen>();

        /// <summary>The onboarding at <paramref name="page"/> (an id from OnboardingPages), not as the first run.</summary>
        public static string Open(string page = null)
        {
            if (!Application.isPlaying) return "play mode only";
            return OnboardingFlowScreen.Begin(false, page) ? "opened " + page : "no screen";
        }

        /// <summary>Taps the n-th chip, tile or price card on the page.</summary>
        public static string Tap(int n)
        {
            var area = S.area;
            int i = 0;
            foreach (Transform c in area)
            {
                if (!c.gameObject.activeSelf || c.name == "Templates") continue;
                var b = c.GetComponent<Button>();
                if (b == null) continue;
                if (i++ == n) { b.onClick.Invoke(); return "tapped " + c.name; }
            }
            return "no button " + n;
        }

        public static string Primary() { S.primary.onClick.Invoke(); return S.PageId; }
        public static string Secondary() { S.secondary.onClick.Invoke(); return S.PageId; }
        public static string Page() => S.PageId;

        /// <summary>«Для родителей» without the gate.</summary>
        public static string Parents()
        {
            Object.FindAnyObjectByType<FairyTales.UI.Core.ScreenManager>().Show<ParentsScreen>();
            return "parents";
        }

        /// <summary>A week of play for the report: cow learned, bee due today, elephant met today (GameDemo.Forget() clears it).</summary>
        public static string SeedReport()
        {
            var p = Learn.LearnStore.Data;
            var today = System.DateTime.Now.Date;
            string Day(int ago) => Learn.LearnProgress.Day(today.AddDays(-ago));
            p.items["animals/cow"] = new Learn.LearnItem { level = 3, met = Day(5), learned = Day(1), last = Day(1), due = Day(-6) };
            p.items["animals/bee"] = new Learn.LearnItem { level = 2, met = Day(4), last = Day(3), due = Day(0) };
            p.items["animals/elephant"] = new Learn.LearnItem { level = 1, met = Day(0), last = Day(0), due = Day(-1) };
            p.items["letters/alif"] = new Learn.LearnItem { level = 1, met = Day(2), last = Day(1), due = Day(0) };
            return "seeded";
        }

        /// <summary>The daily limit over the game that is on.</summary>
        public static string Limit()
        {
            var p = Object.FindAnyObjectByType<LessonPlayerScreen>();
            if (p == null) return "no player";
            p.limit.SetActive(false);
            p.ShowDailyLimit();
            return "limit";
        }
    }
}
