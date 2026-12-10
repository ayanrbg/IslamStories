using System;
using FairyTales.Lessons.Learn;
using FairyTales.Lessons.Play;
using NUnit.Framework;
using UnityEngine;

namespace FairyTales.Lessons.EditorTools.Tests
{
    /// <summary>
    /// The phrase ladder of §2.15: voice alone → together → the child alone, never more than one rung past
    /// meeting on the first day, kept on the learning engine's schedule.
    /// </summary>
    public class PhraseLadderTests
    {
        private static readonly DateTime Day1 = new(2026, 12, 10);
        private static readonly string Key = PhraseBook.Key("bismillah");

        private static PhraseStage At(LearnProgress p, DateTime d) => PhraseLadder.StageOf(p, Key, d);

        [Test]
        public void A_new_phrase_is_met_first()
            => Assert.AreEqual(PhraseStage.Meet, At(new LearnProgress(), Day1));

        [Test]
        public void The_first_day_stays_together()
        {
            var p = new LearnProgress();
            p.Meet(Key, Day1);
            Assert.AreEqual(PhraseStage.Together, At(p, Day1));
            p.Answer(Key, LearnCheck.Recognise, true, Day1);
            Assert.AreEqual(2, p.Level(Key));
            Assert.AreEqual(PhraseStage.Together, At(p, Day1), "no rushing up the ladder in one sitting");
        }

        [Test]
        public void Next_day_the_child_says_it_alone_and_learns_it()
        {
            var p = new LearnProgress();
            p.Meet(Key, Day1);
            p.Answer(Key, LearnCheck.Recognise, true, Day1);
            var day2 = Day1.AddDays(1);
            Assert.AreEqual(PhraseStage.Alone, At(p, day2));
            p.Answer(Key, LearnCheck.Name, true, day2);
            Assert.AreEqual(LearnProgress.Learned, p.Level(Key));
            Assert.AreEqual(PhraseStage.Alone, At(p, day2.AddDays(3)));
        }

        [Test]
        public void Met_but_never_said_together_is_together_again()
        {
            var p = new LearnProgress();
            p.Meet(Key, Day1);
            Assert.AreEqual(PhraseStage.Together, At(p, Day1.AddDays(5)));
        }

        [Test]
        public void Every_phrase_has_arabic_and_voice_texts()
        {
            var prompts = Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("Play/prompts").text);
            Assert.IsNotNull(prompts[PhraseBook.Together], "ph_together");
            Assert.That(PhraseBook.All.Count, Is.GreaterThanOrEqualTo(6));
            foreach (var kv in PhraseBook.All)
            {
                Assert.IsNotEmpty(kv.Value.ar, kv.Key);
                Assert.IsNotNull(prompts[PhraseBook.Voice(kv.Key)], PhraseBook.Voice(kv.Key));
                Assert.IsNotNull(prompts[PhraseBook.Intro(kv.Key)], PhraseBook.Intro(kv.Key));
            }
        }
    }
}
