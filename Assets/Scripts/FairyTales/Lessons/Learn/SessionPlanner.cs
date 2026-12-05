using System;
using System.Collections.Generic;
using System.Linq;

namespace FairyTales.Lessons.Learn
{
    /// <summary>
    /// One sitting of a word game (plan §2.13, «ритм занятия»): the steps in order, and the
    /// blocks of new words the pick steps may reorder.
    /// </summary>
    public class GameSession
    {
        public GameDef Game;
        public readonly List<LessonStep> Steps = new();
        /// <summary>New words of this session, by block.</summary>
        public readonly List<string> Fresh = new();
        /// <summary>Block → the steps that teach that block's word.</summary>
        public readonly List<List<IItemStep>> Blocks = new();
        /// <summary>Items checked before the new words: due reviews, or practice when nothing is due.</summary>
        public readonly List<string> Warmup = new();

        /// <summary>Words a pick step offers: this block's and the later blocks'.</summary>
        public List<string> Choices(int slot)
            => slot >= 0 && slot < Fresh.Count ? Fresh.GetRange(slot, Fresh.Count - slot) : new List<string>();

        /// <summary>The child picked <paramref name="item"/> for block <paramref name="slot"/>: it swaps places with that block's word.</summary>
        public void Choose(int slot, string item)
        {
            int from = Fresh.IndexOf(item);
            if (slot < 0 || slot >= Fresh.Count || from < slot || from == slot) return;
            (Fresh[slot], Fresh[from]) = (Fresh[from], Fresh[slot]);
            Retarget(Blocks[slot], Fresh[from], Fresh[slot]);
            Retarget(Blocks[from], Fresh[slot], Fresh[from]);
        }

        /// <summary>A block's word changes from <paramref name="was"/> to <paramref name="now"/>; its scene keeps the same company.</summary>
        private void Retarget(List<IItemStep> block, string was, string now)
        {
            // A letter's word goes with the letter.
            var example = Game?.Item(now)?.example;
            foreach (var s in block)
            {
                s.Item = now;
                if (s is FindStep f)
                    for (int i = 0; i < f.others.Count; i++)
                        if (f.others[i] == now) f.others[i] = was;
                if (s is HideStep h)
                    for (int i = 0; i < h.others.Count; i++)
                        if (h.others[i] == now) h.others[i] = was;
                if (s is RevealStep r && r.art != null) r.art = example;
                if (s is FactStep fact && fact.art != null) fact.art = example;
            }
        }
    }

    /// <summary>
    /// Builds a session from the game and the child's progress (plan §2.13):
    ///
    ///  1. warm-up — up to 3 items due for review, each checked one level above what the child
    ///     knows: met → hear and pick (2), recognises → name it (3), names → find it in the scene
    ///     by the Arabic word (4), uses → name it again;
    ///  2. new words — up to 3 (2 after a long warm-up), each: pick → watch and repeat (1) →
    ///     find in the scene (a body game: show it on yourself; an animal game: find it behind haystacks by its voice) → rub the silhouette → trace the first letter (from 4) → «Знаешь ли ты?»;
    ///     new letters (a letter game) — up to 2: pick → hear and repeat → find it among other
    ///     letters → trace it → rub out the word on it → «С неё начинается…»;
    ///  3. closing check — hear each new word and pick its picture (2); in a food game, the meal:
    ///     put each new word's food on the plate by ear, «Бисмиллях», right hand, «Альхамдулиллях»;
    ///     in a body game, the washing: soap, the right hand first, each new part by ear, the towel;
    ///     in an animal game, «Где китта?» in a row of animals, each answering with its voice;
    ///  4. reward.
    /// With nothing new and nothing due, the session practises the items seen longest ago.
    /// </summary>
    public static class SessionPlanner
    {
        public const int MaxWarmup = 3;
        public const int MaxNew = 3;
        /// <summary>Letters are harder than words: two new ones a day at most.</summary>
        public const int MaxNewLetters = 2;
        public const int FindCount = 3;

        /// <summary>Age 0 is «not told»: the steps of a five-year-old.</summary>
        public static bool TracesLetters(int age) => age == 0 || age >= 4;

        public static GameSession Plan(GameDef game, LearnProgress progress, DateTime today, int age, Random rng)
        {
            var s = new GameSession { Game = game };
            if (game?.items == null || game.items.Count == 0) return s;
            progress ??= new LearnProgress();
            rng ??= new Random();

            // 1. Warm-up.
            var prefix = game.id + "/";
            var due = progress.Due(game.id, today)
                .Select(k => k.Substring(prefix.Length))
                .Where(id => game.Item(id) != null)
                .Take(MaxWarmup)
                .ToList();
            foreach (var id in due) s.Steps.Add(Check(game, progress, id, warmup: true, rng));
            s.Warmup.AddRange(due);

            // 2. New words.
            int maxNew = game.IsLetters ? MaxNewLetters : MaxNew;
            if (due.Count >= 2) maxNew--;
            s.Fresh.AddRange(game.items
                .Where(i => progress.Level(game.Key(i.id)) == 0)
                .Take(maxNew)
                .Select(i => i.id));

            if (s.Fresh.Count == 0 && due.Count == 0)
            {
                // Everything met, nothing due: practise what was seen longest ago. Not a review —
                // the schedule stays as it is (LearnProgress.Answer).
                var practice = game.items
                    .Select(i => i.id)
                    .OrderBy(id => progress.Get(game.Key(id))?.last ?? "", StringComparer.Ordinal)
                    .Take(MaxWarmup)
                    .ToList();
                foreach (var id in practice) s.Steps.Add(Check(game, progress, id, warmup: false, rng));
                s.Warmup.AddRange(practice);
            }

            for (int slot = 0; slot < s.Fresh.Count; slot++)
            {
                var id = s.Fresh[slot];
                if (s.Fresh.Count - slot >= 2) s.Steps.Add(new PickStep { type = LessonStepType.Pick, slot = slot });
                var block = new List<IItemStep>
                {
                    new RepeatStep
                    {
                        type = LessonStepType.Repeat, item = id,
                        // The drawn friend standing in for the video child (plan §2.7): girl and boy in turns.
                        friendBody = slot % 2 == 0 ? "girl" : "boy",
                    },
                    // A body game shows the part on the child's own figure, not in a scene.
                    game.wash
                        ? new BodyStep { type = LessonStepType.Body, item = id } as IItemStep
                        // An animal game: hide-and-seek by the animal's voice.
                        : game.sounds
                        ? new HideStep
                        {
                            type = LessonStepType.Hide, item = id,
                            others = Others(game, progress, id, 2, rng, preferMet: false, drawnOnly: true),
                        }
                        : new FindStep
                        {
                            type = LessonStepType.Find, item = id, count = FindCount,
                            others = Others(game, progress, id, 3, rng, preferMet: false, drawnOnly: true),
                        },
                };
                if (game.IsLetters)
                {
                    // A letter (plan §3, game 2): trace it right to left — the point of the game, so at
                    // any age; then rub out the word on it, and hear «С неё начинается…».
                    var example = game.Item(id)?.example;
                    block.Add(new LetterStep { type = LessonStepType.Letter, item = id });
                    if (game.Item(example) != null)
                    {
                        block.Add(new RevealStep { type = LessonStepType.Reveal, item = id, art = example });
                        block.Add(new FactStep { type = LessonStepType.Fact, item = id, art = example });
                    }
                }
                else
                {
                    // Then the colour comes back under the finger, and the word's first letter is traced
                    // (from 4: a three-year-old has no tracing, plan §2.13).
                    block.Add(new RevealStep { type = LessonStepType.Reveal, item = id });
                    if (TracesLetters(age) && LetterBook.FirstLetter(game.Item(id)?.ar) != null)
                        block.Add(new LetterStep { type = LessonStepType.Letter, item = id });
                    block.Add(new FactStep { type = LessonStepType.Fact, item = id });
                }
                s.Blocks.Add(block);
                foreach (var step in block) s.Steps.Add((LessonStep)step);
            }

            // 3. Closing check: each new word by ear, in a fresh order. A food game checks it at the
            // meal: the child puts the food it hears onto the plate.
            if (game.meal)
            {
                var plate = Shuffle(s.Fresh.Count > 0 ? s.Fresh : s.Warmup, rng);
                if (plate.Count > 0)
                    s.Steps.Add(new MealStep
                    {
                        type = LessonStepType.Meal, items = plate,
                        others = Others(game, progress, plate[0], 4, rng, preferMet: true, drawnOnly: true)
                            .Where(o => !plate.Contains(o)).Take(2).ToList(),
                    });
            }
            else if (game.wash)
            {
                // A body game checks it while washing: «Помой: ʿайн» and the child taps that part.
                var parts = Shuffle(s.Fresh.Count > 0 ? s.Fresh : s.Warmup, rng);
                if (parts.Count > 0) s.Steps.Add(new WashStep { type = LessonStepType.Wash, items = parts });
            }
            else if (game.sounds)
            {
                // An animal game: «Где китта?» in a row of animals; each answers with its voice.
                var asked = Shuffle(s.Fresh.Count > 0 ? s.Fresh : s.Warmup, rng);
                if (asked.Count > 0)
                    s.Steps.Add(new ChorusStep
                    {
                        type = LessonStepType.Chorus, items = asked,
                        others = Others(game, progress, asked[0], 5, rng, preferMet: true, drawnOnly: true)
                            .Where(o => !asked.Contains(o)).Take(Math.Max(0, 4 - asked.Count)).ToList(),
                    });
            }
            else foreach (var id in Shuffle(s.Fresh, rng))
                s.Steps.Add(new ListenPickStep
                {
                    type = LessonStepType.ListenPick, item = id,
                    others = Others(game, progress, id, 2, rng, preferMet: true, alsoMet: s.Fresh),
                });

            // 4. Reward.
            s.Steps.Add(new RewardStep { type = LessonStepType.Reward });
            for (int i = 0; i < s.Steps.Count; i++) s.Steps[i].index = i;
            return s;
        }

        /// <summary>The check one level above what the child knows of the item.</summary>
        private static LessonStep Check(GameDef game, LearnProgress progress, string id, bool warmup, Random rng)
        {
            int level = progress.Level(game.Key(id));
            return level switch
            {
                <= 1 => new ListenPickStep
                {
                    type = LessonStepType.ListenPick, item = id, warmup = warmup,
                    others = Others(game, progress, id, 2, rng, preferMet: true),
                },
                3 => new FindStep
                {
                    type = LessonStepType.Find, item = id, byArabic = true, count = 2,
                    others = Others(game, progress, id, 3, rng, preferMet: true, drawnOnly: true),
                },
                _ => new RecallStep { type = LessonStepType.Recall, item = id, warmup = warmup },
            };
        }

        /// <summary>
        /// Other items to show next to <paramref name="id"/>: drawn ones first (a grey stand-in
        /// in a scene looks broken), then — for checks — ones the child has met, so the choice
        /// is between words they know.
        /// </summary>
        private static List<string> Others(GameDef game, LearnProgress progress, string id, int count, Random rng,
            bool preferMet, IEnumerable<string> alsoMet = null, bool drawnOnly = false)
        {
            var met = new HashSet<string>(alsoMet ?? Enumerable.Empty<string>());
            var pool = game.items.Where(i => i.id != id).ToList();
            // A scene takes fewer animals rather than a grey stand-in among drawn ones.
            if (drawnOnly && pool.Any(i => i.art)) pool = pool.Where(i => i.art).ToList();
            return Shuffle(pool, rng)
                .OrderBy(i => i.art ? 0 : 1)
                .ThenBy(i => preferMet && (met.Contains(i.id) || progress.Level(game.Key(i.id)) > 0) ? 0 : 1)
                .Take(count)
                .Select(i => i.id)
                .ToList();
        }

        private static List<T> Shuffle<T>(IEnumerable<T> source, Random rng)
        {
            var list = source.ToList();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }
    }
}
