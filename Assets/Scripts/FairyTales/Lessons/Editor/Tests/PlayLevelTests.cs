using System.Collections.Generic;
using System.Linq;
using FairyTales.Lessons.Learn;
using FairyTales.Lessons.Play;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace FairyTales.Lessons.EditorTools.Tests
{
    /// <summary>
    /// Every level of the simple games (Resources/Play/levels) is whole: it parses, its steps name props and
    /// shots that exist, every picture loads, every voice prompt has a text, every letter has strokes.
    /// A broken level would otherwise show up only as a stuck game on a child's phone.
    /// </summary>
    public class PlayLevelTests
    {
        private static readonly string[] Types = { "drag", "tap", "rub", "shake", "pour", "swipe", "trace", "cook", "scrub", "faucet" };

        private static IEnumerable<TextAsset> Levels() => Resources.LoadAll<TextAsset>("Play/levels");

        private static HashSet<string> PromptKeys()
        {
            var keys = new HashSet<string>();
            foreach (var path in new[] { "Play/prompts", "Games/common/prompts" })
            {
                var t = Resources.Load<TextAsset>(path);
                if (t != null) foreach (var p in JObject.Parse(t.text).Properties()) keys.Add(p.Name);
            }
            return keys;
        }

        [Test]
        public void There_are_levels() => Assert.That(Levels().Count(), Is.GreaterThan(0));

        [Test]
        public void Every_level_is_whole()
        {
            var prompts = PromptKeys();
            var problems = new List<string>();
            foreach (var asset in Levels())
            {
                PlayLevel lvl;
                try { lvl = JsonConvert.DeserializeObject<PlayLevel>(asset.text); }
                catch (JsonException e) { problems.Add($"{asset.name}: bad JSON — {e.Message}"); continue; }
                void Bad(string what) => problems.Add($"{asset.name}: {what}");

                var props = new HashSet<string>();
                foreach (var p in lvl.props)
                {
                    if (string.IsNullOrEmpty(p.id)) { Bad("a prop without id"); continue; }
                    if (!props.Add(p.id)) Bad($"prop {p.id} twice");
                    if (string.IsNullOrEmpty(p.sprite) && string.IsNullOrEmpty(p.color)) Bad($"prop {p.id}: no sprite and no colour");
                    if (!string.IsNullOrEmpty(p.sprite) && !Loads(lvl, p.sprite)) Bad($"prop {p.id}: no picture {p.sprite}");
                    if (p.states != null)
                        foreach (var s in p.states.Values)
                        {
                            if (!Loads(lvl, s)) Bad($"prop {p.id}: no picture {s} for a state");
                            // A state is cross-faded in the same box: another shape of picture would be stretched.
                            else if (Load(lvl, p.sprite) is { } a && Load(lvl, s) is { } b
                                     && Mathf.Abs(a.rect.height / a.rect.width - b.rect.height / b.rect.width) > 0.02f)
                                Bad($"prop {p.id}: state {s} is {b.rect.width}×{b.rect.height}, the prop {a.rect.width}×{a.rect.height} — put both on one canvas");
                        }
                    if (p.w <= 0f) Bad($"prop {p.id}: width {p.w}");
                    if (p.on != null && (p.on == p.id || !lvl.props.Exists(q => q.id == p.on))) Bad($"prop {p.id}: sits on {p.on}, no such prop");
                    if (Mathf.Abs(p.flat - 1f) > 0.001f) Bad($"prop {p.id}: squashed ×{p.flat} — draw the picture at that angle instead");
                }

                bool Shot(string id) => id == null || (lvl.shots != null && lvl.shots.ContainsKey(id));
                if (!Shot(lvl.startShot)) Bad($"no start shot {lvl.startShot}");
                if (!Shot(lvl.endShot)) Bad($"no end shot {lvl.endShot}");
                if (lvl.steps.Count == 0) Bad("no steps");

                // Islam inside the game (§2.15): every phrase has its Arabic and its three voice lines, the
                // sticker has a picture and a fact.
                void Phrase(string id, string where)
                {
                    if (string.IsNullOrEmpty(id)) return;
                    if (PhraseBook.Find(id) is not { ar: { Length: > 0 } }) Bad($"{where}: no phrase {id} in Play/phrases.json");
                    // The bubble is a picture: the child can't read the Arabic (user, 2026-12-11).
                    else if (Resources.Load<Sprite>(PhraseBook.Find(id).picture ?? "") == null) Bad($"{where}: no picture for phrase {id}");
                    foreach (var key in new[] { PhraseBook.Voice(id), PhraseBook.Intro(id) })
                        if (!prompts.Contains(key)) Bad($"{where}: no prompt text «{key}»");
                }
                Phrase(lvl.begin, "begin");
                Phrase(lvl.end, "end");
                if (lvl.sticker != null)
                {
                    if (string.IsNullOrEmpty(lvl.sticker.id)) Bad("sticker without id");
                    if (!Loads(lvl, lvl.sticker.sprite)) Bad($"sticker: no picture {lvl.sticker.sprite}");
                    if (lvl.sticker.say == null || !prompts.Contains(lvl.sticker.say)) Bad($"sticker: no fact «{lvl.sticker.say}»");
                }
                int phrases = 0;
                foreach (var st in lvl.steps)
                    if (!string.IsNullOrEmpty(st.phrase)) { phrases++; Phrase(st.phrase, $"step {st.type}"); }
                if (phrases > 1) Bad($"{phrases} phrases of the moment — one per level at most (§2.15)");

                for (int i = 0; i < lvl.steps.Count; i++)
                {
                    var s = lvl.steps[i];
                    string at = $"step {i + 1} ({s.type})";
                    if (!Types.Contains(s.type)) { Bad($"{at}: unknown type"); continue; }
                    if (!Shot(s.shot)) Bad($"{at}: no shot {s.shot}");
                    foreach (var id in Ids(s))
                        if (!props.Contains(id)) Bad($"{at}: no prop {id}");
                    if (s.say != null && !prompts.Contains(s.say)) Bad($"{at}: no prompt text «{s.say}»");
                    if (s.fx != null && !FxPreset.All.ContainsKey(s.fx)) Bad($"{at}: no particles {s.fx}");
                    switch (s.type)
                    {
                        case "drag" when s.items is not { Count: > 0 } || s.target == null:
                            Bad($"{at}: needs items and a target"); break;
                        case "shake" or "pour" or "cook" or "scrub" when s.tool == null:
                            Bad($"{at}: needs a tool"); break;
                        case "trace" when LetterBook.Find(s.letter) is not { strokes: { Count: > 0 } }:
                            Bad($"{at}: no strokes for letter {s.letter}"); break;
                        case "drag" when s.stack && (s.slots == null || s.slots.Count < s.items.Count):
                            Bad($"{at}: a stack needs a slot for every item"); break;
                        case "faucet" when s.from is not { Length: 2 } || s.to is not { Length: 2 }:
                            Bad($"{at}: needs from (the spout) and to (where the water lands)"); break;
                        case "swipe" when s.from is not { Length: 2 } || s.to is not { Length: 2 }:
                            Bad($"{at}: needs from and to"); break;
                    }
                    if (s.type is "drag" or "tap" or "rub" or "swipe" or "trace" or "pour" or "cook" or "faucet" && s.target == null) Bad($"{at}: needs a target");
                }
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        /// <summary>The home's games (Resources/Play/games.json): titles in the three languages, levels that exist,
        /// a card picture for every game that is on the home.</summary>
        [Test]
        public void Every_game_is_whole()
        {
            PlayGames.ResetForTests();
            var problems = new List<string>();
            var ids = new HashSet<string>();
            Assert.That(PlayGames.All, Is.Not.Empty, "no games in Play/games.json");
            foreach (var g in PlayGames.All)
            {
                if (string.IsNullOrEmpty(g.id) || !ids.Add(g.id)) problems.Add($"game id «{g.id}» empty or twice");
                foreach (var lang in new[] { "ru", "kz", "en" })
                    if (!g.title.TryGetValue(lang, out var t) || string.IsNullOrEmpty(t)) problems.Add($"{g.id}: no title in {lang}");
                foreach (var l in g.levels)
                    if (Resources.Load<TextAsset>(PlayGame.LevelPath(l)) == null) problems.Add($"{g.id}: no level {l}");
                if (g.levels.Count > 0 && Resources.Load<Sprite>(g.card) == null) problems.Add($"{g.id}: no card picture {g.card}");
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        private static IEnumerable<string> Ids(PlayStepData s)
        {
            if (s.target != null) yield return s.target;
            if (s.tool != null) yield return s.tool;
            foreach (var l in new[] { s.items, s.become, s.show, s.showAfter, s.hideAfter })
                if (l != null) foreach (var id in l) yield return id;
        }

        private static bool Loads(PlayLevel lvl, string name) => Load(lvl, name) != null;

        private static Sprite Load(PlayLevel lvl, string name) =>
            string.IsNullOrEmpty(name) ? null
            : lvl.art.Select(f => Resources.Load<Sprite>(f + "/" + name)).FirstOrDefault(s => s != null) ?? Resources.Load<Sprite>(name);
    }
}
