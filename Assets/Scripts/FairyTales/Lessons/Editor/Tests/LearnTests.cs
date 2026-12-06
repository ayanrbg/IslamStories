using System;
using System.Collections.Generic;
using System.Linq;
using FairyTales.Lessons.Learn;
using NUnit.Framework;

namespace FairyTales.Lessons.EditorTools.Tests
{
    /// <summary>Rules of the learning engine (plan §2.13): levels, spaced review, session plan.</summary>
    public class LearnTests
    {
        private static readonly DateTime Day1 = new(2026, 12, 4);
        private const string Cow = "animals/cow";

        private static GameDef Game(int count = 6, int drawn = 3)
        {
            var ids = new[] { "cow", "bee", "elephant", "ant", "spider", "camel" };
            return new GameDef
            {
                id = "animals",
                items = ids.Take(count).Select((id, i) => new GameItem { id = id, ar = id, art = i < drawn }).ToList(),
            };
        }

        // ─────────────────────────── progress ───────────────────────────

        [Test]
        public void Meeting_makes_level_one_due_tomorrow()
        {
            var p = new LearnProgress();
            Assert.IsTrue(p.Meet(Cow, Day1));
            Assert.IsFalse(p.Meet(Cow, Day1), "second meeting is not new");
            Assert.AreEqual(1, p.Level(Cow));
            Assert.AreEqual("2026-12-05", p.Get(Cow).due);
            Assert.IsEmpty(p.Due("animals", Day1));
            CollectionAssert.AreEqual(new[] { Cow }, p.Due("animals", Day1.AddDays(1)));
        }

        [Test]
        public void Same_day_check_raises_level_but_keeps_schedule()
        {
            var p = new LearnProgress();
            p.Meet(Cow, Day1);
            var a = p.Answer(Cow, LearnCheck.Recognise, true, Day1);
            Assert.IsFalse(a.Review);
            Assert.AreEqual(2, p.Level(Cow));
            Assert.AreEqual("2026-12-05", p.Get(Cow).due);
        }

        [Test]
        public void Right_reviews_walk_the_intervals()
        {
            var p = new LearnProgress();
            p.Meet(Cow, Day1);
            var day = Day1;
            var expected = new[] { 3, 7, 14, 30, 30 };
            foreach (var gap in expected)
            {
                day = LearnProgress.TryParseDay(p.Get(Cow).due, out var d) ? d : day;
                var a = p.Answer(Cow, LearnCheck.Name, true, day);
                Assert.IsTrue(a.Review);
                Assert.AreEqual(LearnProgress.Day(day.AddDays(gap)), p.Get(Cow).due);
            }
            Assert.AreEqual(3, p.Level(Cow));
            Assert.AreEqual(1, p.LearnedCount("animals"));
        }

        [Test]
        public void Wrong_answer_comes_back_tomorrow_a_level_lower()
        {
            var p = new LearnProgress();
            p.Meet(Cow, Day1);
            p.Answer(Cow, LearnCheck.Recognise, true, Day1.AddDays(1));
            p.Answer(Cow, LearnCheck.Name, true, Day1.AddDays(4));
            Assert.AreEqual(3, p.Level(Cow));
            var day = Day1.AddDays(11);
            p.Answer(Cow, LearnCheck.Name, false, day);
            Assert.AreEqual(2, p.Level(Cow));
            Assert.AreEqual(0, p.Get(Cow).box);
            Assert.AreEqual(LearnProgress.Day(day.AddDays(1)), p.Get(Cow).due);
            Assert.AreEqual("2026-12-08", p.Get(Cow).learned, "first learned date stays for the 7-day measure");
        }

        [Test]
        public void Failing_a_harder_check_keeps_the_level()
        {
            var p = new LearnProgress();
            p.Meet(Cow, Day1);
            p.Answer(Cow, LearnCheck.Recognise, false, Day1.AddDays(1));
            Assert.AreEqual(1, p.Level(Cow), "never below 1 once met");
            p.Answer(Cow, LearnCheck.Recognise, true, Day1.AddDays(2));
            p.Answer(Cow, LearnCheck.Name, false, Day1.AddDays(3));
            Assert.AreEqual(2, p.Level(Cow), "naming was not known yet: stays at 2");
        }

        [Test]
        public void Due_lists_most_overdue_first()
        {
            var p = new LearnProgress();
            p.Meet("animals/bee", Day1);
            p.Meet(Cow, Day1.AddDays(-3));
            p.Meet("other/x", Day1.AddDays(-3));
            CollectionAssert.AreEqual(new[] { Cow, "animals/bee" }, p.Due("animals", Day1.AddDays(5)));
        }

        // ─────────────────────────── session plan ───────────────────────────

        private static List<string> Types(GameSession s) => s.Steps.Select(x => x.type).ToList();

        [Test]
        public void First_day_teaches_three_drawn_words()
        {
            var s = SessionPlanner.Plan(Game(), new LearnProgress(), Day1, 5, new Random(1));
            CollectionAssert.AreEqual(new[] { "cow", "bee", "elephant" }, s.Fresh);
            CollectionAssert.AreEqual(new[]
            {
                "pick", "repeat", "find", "reveal", "letter", "fact",
                "pick", "repeat", "find", "reveal", "letter", "fact",
                "repeat", "find", "reveal", "letter", "fact",
                "listen-pick", "listen-pick", "listen-pick",
                "reward",
            }, Types(s));
            for (int i = 0; i < s.Steps.Count; i++) Assert.AreEqual(i, s.Steps[i].index);
            foreach (var f in s.Steps.OfType<FindStep>())
            {
                CollectionAssert.DoesNotContain(f.others, f.item);
                Assert.IsTrue(f.others.All(o => s.Game.Item(o).art), "only drawn animals go into the scene");
                Assert.AreEqual(2, f.others.Count, "three drawn: the item and two more");
            }
            foreach (var l in s.Steps.OfType<ListenPickStep>()) Assert.AreEqual(2, l.others.Count);
        }

        private static GameDef Letters() => new()
        {
            id = "letters", kind = GameDef.Letters,
            items = new[] { ("alif", "ا", "lion"), ("ba", "ب", "duck"), ("ta", "ت", "apple") }
                .Select(l => new GameItem { id = l.Item1, letter = l.Item2, ar = l.Item2, example = l.Item3 }).ToList(),
            words = new[] { "lion", "duck", "apple" }.Select(w => new GameItem { id = w, ar = w }).ToList(),
        };

        [Test]
        public void Letter_game_teaches_two_letters_with_their_words()
        {
            // A three-year-old too: tracing is what the letter game is about.
            var s = SessionPlanner.Plan(Letters(), new LearnProgress(), Day1, 3, new Random(1));
            CollectionAssert.AreEqual(new[] { "alif", "ba" }, s.Fresh);
            CollectionAssert.AreEqual(new[]
            {
                "pick", "repeat", "find", "letter", "reveal", "fact",
                "repeat", "find", "letter", "reveal", "fact",
                "listen-pick", "listen-pick",
                "reward",
            }, Types(s));
            Assert.AreEqual("lion", s.Steps.OfType<RevealStep>().First().art);
            foreach (var f in s.Steps.OfType<FindStep>())
                Assert.IsTrue(f.others.All(o => o is "alif" or "ba" or "ta"), "only letters among letters");

            // The child picks ba first: its duck comes along.
            s.Choose(0, "ba");
            Assert.AreEqual("duck", s.Steps.OfType<RevealStep>().First().art);
            Assert.AreEqual("duck", s.Steps.OfType<FactStep>().First().art);
            Assert.AreEqual("lion", s.Steps.OfType<FactStep>().Last().art);
        }

        [Test]
        public void Food_game_ends_with_a_meal_of_the_new_words()
        {
            var game = Game(drawn: 6);
            game.meal = true;
            var s = SessionPlanner.Plan(game, new LearnProgress(), Day1, 5, new Random(1));
            CollectionAssert.DoesNotContain(Types(s), "listen-pick", "the meal is the closing check");
            Assert.AreEqual("meal", s.Steps[^2].type);
            var meal = (MealStep)s.Steps[^2];
            CollectionAssert.AreEquivalent(s.Fresh, meal.items);
            Assert.IsTrue(meal.others.Count > 0 && meal.others.All(o => !meal.items.Contains(o) && s.Game.Item(o).art),
                "other drawn food on the cloth, not the plate's");
        }

        [Test]
        public void Body_game_shows_on_yourself_and_ends_with_washing()
        {
            var game = Game(drawn: 6);
            game.wash = true;
            var s = SessionPlanner.Plan(game, new LearnProgress(), Day1, 5, new Random(1));
            CollectionAssert.DoesNotContain(Types(s), "find", "parts are shown on the child, not found in a scene");
            CollectionAssert.DoesNotContain(Types(s), "listen-pick", "the washing is the closing check");
            Assert.AreEqual(s.Fresh.Count, s.Steps.OfType<BodyStep>().Count());
            Assert.AreEqual("wash", s.Steps[^2].type);
            CollectionAssert.AreEquivalent(s.Fresh, ((WashStep)s.Steps[^2]).items);

            // The pick still swaps the shown part with the block.
            var second = s.Fresh[1];
            s.Choose(0, second);
            Assert.AreEqual(second, s.Steps.OfType<BodyStep>().First().item);
        }

        [Test]
        public void Animal_game_hides_behind_haystacks_and_ends_with_a_chorus()
        {
            var game = Game(drawn: 6);
            game.sounds = true;
            var s = SessionPlanner.Plan(game, new LearnProgress(), Day1, 5, new Random(1));
            CollectionAssert.DoesNotContain(Types(s), "find", "the animals hide, they are not found in a scene");
            CollectionAssert.DoesNotContain(Types(s), "listen-pick", "the chorus is the closing check");
            var hides = s.Steps.OfType<HideStep>().ToList();
            Assert.AreEqual(s.Fresh.Count, hides.Count);
            Assert.IsTrue(hides.All(h => h.others.Count == 2 && !h.others.Contains(h.item)), "two others behind the other stacks");

            Assert.AreEqual("chorus", s.Steps[^2].type);
            var chorus = (ChorusStep)s.Steps[^2];
            CollectionAssert.AreEquivalent(s.Fresh, chorus.items);
            Assert.IsTrue(chorus.others.All(o => !chorus.items.Contains(o)), "others are not asked");
            Assert.AreEqual(4, chorus.items.Count + chorus.others.Count, "four animals in the row");

            // The pick swaps the hidden animal; the one it replaced never hides beside itself.
            var second = s.Fresh[1];
            s.Choose(0, second);
            var first = s.Steps.OfType<HideStep>().First();
            Assert.AreEqual(second, first.item);
            CollectionAssert.DoesNotContain(first.others, second);
        }

        [Test]
        public void A_three_year_old_does_not_trace()
        {
            var s = SessionPlanner.Plan(Game(), new LearnProgress(), Day1, 3, new Random(1));
            CollectionAssert.DoesNotContain(Types(s), "letter");
            Assert.AreEqual(3, s.Steps.OfType<RevealStep>().Count());
            var unknown = SessionPlanner.Plan(Game(), new LearnProgress(), Day1, 0, new Random(1));
            Assert.AreEqual(3, unknown.Steps.OfType<LetterStep>().Count(), "age not told: the steps of a five-year-old");
        }

        [Test]
        public void First_letter_skips_vowel_marks()
        {
            Assert.AreEqual("ب", LetterBook.FirstLetter("بَقَرَة"));
            Assert.AreEqual("ا", LetterBook.FirstLetter("أَسَد"));
            Assert.IsNull(LetterBook.FirstLetter("َ"));
            foreach (var w in new[] { "بَقَرَة", "نَحْل", "فِيل", "عَنْكَبُوت" })
                Assert.IsNotNull(LetterBook.ForWord(w), "bundled letter for " + w);
        }

        [Test]
        public void Next_day_starts_with_warm_up_and_two_new_words()
        {
            var p = new LearnProgress();
            foreach (var id in new[] { "cow", "bee", "elephant" })
            {
                p.Meet("animals/" + id, Day1);
                p.Answer("animals/" + id, LearnCheck.Recognise, true, Day1);
            }
            var s = SessionPlanner.Plan(Game(), p, Day1.AddDays(1), 5, new Random(2));
            Assert.AreEqual(3, s.Warmup.Count);
            CollectionAssert.AreEqual(new[] { "recall", "recall", "recall" }, Types(s).Take(3).ToList(),
                "level 2 → asked to name it");
            CollectionAssert.AreEqual(new[] { "ant", "spider" }, s.Fresh);
        }

        [Test]
        public void Warm_up_check_follows_the_level()
        {
            var p = new LearnProgress();
            var tomorrow = Day1.AddDays(1);
            p.Meet("animals/cow", Day1);                                    // 1 → listen-pick
            p.Meet("animals/bee", Day1);
            p.Answer("animals/bee", LearnCheck.Recognise, true, Day1);       // 2 → recall
            p.Meet("animals/elephant", Day1);
            p.Answer("animals/elephant", LearnCheck.Name, true, Day1);       // 3 → find by Arabic
            var s = SessionPlanner.Plan(Game(), p, tomorrow, 5, new Random(3));
            var warm = s.Steps.Take(3).ToList();
            Assert.IsInstanceOf<ListenPickStep>(warm.Single(x => ((IItemStep)x).Item == "cow"));
            Assert.IsInstanceOf<RecallStep>(warm.Single(x => ((IItemStep)x).Item == "bee"));
            var find = (FindStep)warm.Single(x => ((IItemStep)x).Item == "elephant");
            Assert.IsTrue(find.byArabic);
        }

        [Test]
        public void Nothing_new_nothing_due_practises_oldest()
        {
            var p = new LearnProgress();
            var g = Game(3);
            p.Meet("animals/cow", Day1.AddDays(-2));
            p.Meet("animals/bee", Day1);
            p.Meet("animals/elephant", Day1.AddDays(-1));
            foreach (var k in p.items.Values) k.due = "2027-01-01";
            var s = SessionPlanner.Plan(g, p, Day1, 5, new Random(4));
            Assert.IsEmpty(s.Fresh);
            CollectionAssert.AreEqual(new[] { "cow", "elephant", "bee" },
                s.Steps.OfType<IItemStep>().Select(x => x.Item).ToList());
            Assert.AreEqual("reward", s.Steps.Last().type);
        }

        [Test]
        public void Pick_swaps_whole_blocks()
        {
            var s = SessionPlanner.Plan(Game(), new LearnProgress(), Day1, 5, new Random(5));
            CollectionAssert.AreEqual(new[] { "cow", "bee", "elephant" }, s.Choices(0));
            s.Choose(0, "elephant");
            CollectionAssert.AreEqual(new[] { "elephant", "bee", "cow" }, s.Fresh);
            Assert.IsTrue(s.Blocks[0].All(x => x.Item == "elephant"));
            Assert.IsTrue(s.Blocks[2].All(x => x.Item == "cow"));
            foreach (var f in s.Steps.OfType<FindStep>())
                CollectionAssert.DoesNotContain(f.others, f.item, "a scene never has its target among the others");
            CollectionAssert.AreEqual(new[] { "bee", "cow" }, s.Choices(1));
            s.Choose(1, "bee");
            CollectionAssert.AreEqual(new[] { "elephant", "bee", "cow" }, s.Fresh, "picking the block's own word changes nothing");
        }

        // ─────────────────────────── reward ───────────────────────────

        [Test]
        public void A_game_gives_a_star_per_word_every_session()
        {
            var p = new LessonProgress();
            var first = p.CompleteLesson("game.animals", "Animals", Day1, words: 3);
            Assert.AreEqual(3, first.Stars);
            Assert.IsTrue(first.Leaf);
            var again = p.CompleteLesson("game.animals", "Animals", Day1.AddHours(2), words: 2);
            Assert.AreEqual(2, again.Stars, "a second sitting the same day still earns its stars");
            Assert.IsFalse(again.Leaf);
            Assert.AreEqual(5, p.stars);

            // A lesson keeps its rule: one star a day.
            p.CompleteLesson("bismillah", "Bismillah", Day1);
            Assert.AreEqual(0, p.CompleteLesson("bismillah", "Bismillah", Day1).Stars);
            Assert.AreEqual(1, p.CompleteLesson("bismillah", "Bismillah", Day1.AddDays(1)).Stars);
            Assert.AreEqual(7, p.stars);
        }

        [Test]
        public void Practice_counts_as_the_warm_up()
        {
            var g = Game(3, 3);
            var p = new LearnProgress();
            foreach (var i in g.items) p.Meet(g.Key(i.id), Day1);
            foreach (var i in g.items) p.Answer(g.Key(i.id), LearnCheck.Recognise, true, Day1.AddDays(1));
            var s = SessionPlanner.Plan(g, p, Day1.AddDays(2), 5, new Random(1));
            Assert.AreEqual(0, s.Fresh.Count);
            Assert.AreEqual(3, s.Warmup.Count, "the reward has words to show");
        }

        [Test]
        public void Daily_limit_stops_from_the_second_day_after_the_free_sessions_never_for_subscribers()
        {
            var first = new DateTime(2026, 12, 1, 9, 0, 0);
            var second = first.AddDays(1);
            Assert.IsFalse(DailyLimit.Stops(false, first.AddHours(10), first, 9, 3), "the first day is free in full");
            Assert.IsFalse(DailyLimit.Stops(false, second, first, 3, 3));
            Assert.IsTrue(DailyLimit.Stops(false, second, first, 4, 3));
            Assert.IsFalse(DailyLimit.Stops(true, second, first, 9, 3), "a subscriber never meets it");
            Assert.IsTrue(DailyLimit.IsStopStep(new FindStep()));
            Assert.IsTrue(DailyLimit.IsStopStep(new HideStep()));
            Assert.IsFalse(DailyLimit.IsStopStep(new RepeatStep()));
            Assert.AreEqual(TimeSpan.FromHours(3), DailyLimit.UntilTomorrow(new DateTime(2026, 12, 2, 21, 0, 0)));
        }

        [Test]
        public void Family_gift_comes_once_after_two_refusals_or_from_the_third_day()
        {
            var first = new DateTime(2026, 12, 1, 9, 0, 0);
            Assert.IsFalse(FamilyGift.Due(false, first.AddDays(1), first, 1, false));
            Assert.IsTrue(FamilyGift.Due(false, first.AddDays(1), first, 2, false), "two refusals");
            Assert.IsTrue(FamilyGift.Due(false, first.AddDays(2), first, 0, false), "the third day");
            Assert.IsFalse(FamilyGift.Due(false, first.AddDays(5), first, 5, true), "only once");
            Assert.IsFalse(FamilyGift.Due(true, first.AddDays(5), first, 5, false), "not for subscribers");
        }

        [Test]
        public void Weekly_report_counts_the_last_seven_days_and_the_task_changes_weekly()
        {
            var today = new DateTime(2026, 12, 10);
            var p = new LearnProgress();
            p.items["animals/cow"] = new LearnItem { level = 3, met = "2026-12-05", learned = "2026-12-09", due = "2026-12-16" };
            p.items["animals/bee"] = new LearnItem { level = 1, met = "2026-12-01", due = "2026-12-10" };
            p.items["animals/ant"] = new LearnItem { level = 3, met = "2026-11-01", learned = "2026-11-20", due = "2026-12-20" };
            var r = WeeklyReport.Make(p, today);
            CollectionAssert.AreEqual(new[] { "animals/cow" }, r.met, "bee was met 9 days ago");
            CollectionAssert.AreEqual(new[] { "animals/cow" }, r.learned, "ant was learned before the week");
            CollectionAssert.AreEqual(new[] { "animals/bee" }, r.due);
            int a = WeeklyReport.TaskIndex(today, 4), b = WeeklyReport.TaskIndex(today.AddDays(7), 4);
            Assert.AreEqual((a + 1) % 4, b);
        }
    }
}
