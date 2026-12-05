using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Scripting;

namespace FairyTales.Lessons.Learn
{
    /// <summary>
    /// A word or letter game (plan §2.4, §2.13): the items it teaches and the scene it is
    /// played in. The first four games ship inside the app (Resources/Games/&lt;id&gt;/):
    /// <code>
    ///   game.json             this
    ///   art/&lt;item&gt;          the item's sticker (transparent PNG), art/&lt;scene&gt; the background
    ///   voice/ar/&lt;item&gt;     the Arabic word, one for every language
    ///   voice/&lt;lang&gt;/&lt;key&gt; prompts and facts in the child's language (see <see cref="GameVoice"/>)
    /// </code>
    /// Later games come from the server in the same shape. A session is not stored here:
    /// <see cref="SessionPlanner"/> builds one from the game and the child's progress.
    /// </summary>
    [Serializable, Preserve]
    public class GameDef
    {
        public string id;
        public int contentVersion;
        /// <summary>Language → title.</summary>
        public Dictionary<string, string> title = new();
        /// <summary>«words» (game 1: the items are words) or «letters» (game 2: the items are letters, each with a word on it).</summary>
        public string kind = Words;
        /// <summary>Background of the find step (art/&lt;scene&gt;).</summary>
        public string scene;
        /// <summary>What is learnt: words, or letters.</summary>
        public List<GameItem> items = new();
        /// <summary>A letter game's words on its letters (أسد for ا): pictures and voice, not learnt on their own.</summary>
        public List<GameItem> words = new();
        /// <summary>
        /// Prompts said differently in this game (key of Games/common/prompts.json → language → text),
        /// e.g. «Какую букву будем учить?» for «pick». Their clips are in voice/&lt;lang&gt;/&lt;key&gt;.
        /// </summary>
        public Dictionary<string, Dictionary<string, string>> prompts = new();
        /// <summary>
        /// A food game (game 3): the session ends with a meal instead of the hear-and-pick check —
        /// the new words go onto the plate by ear, then «Бисмиллях», eating, «Альхамдулиллях»
        /// (<see cref="MealStep"/>). Art: art/plate; voice/ar/bismillah, alhamdulillah.
        /// </summary>
        public bool meal;
        /// <summary>
        /// The meal starts with cooking baursaks in the kitchen (MealCook). Art: kitchen, board,
        /// dough, dough_sheet, rolling_pin, baursak_raw, baursak, baursak_sugar, kazan, sieve.
        /// </summary>
        public bool cook;
        /// <summary>
        /// A body game (game 4, «Чистота»): the items are parts of the body (and water), shown on the
        /// child's own figure instead of found in a scene (<see cref="BodyStep"/>), and the session
        /// ends with washing by the sunnah (<see cref="WashStep"/>). Item ids name the place on the
        /// figure: hand, face, mouth, eye, ear; water is the kumgan's. Art: kumgan, soap, towel, basin.
        /// </summary>
        public bool wash;
        /// <summary>
        /// An animal-sounds game (game 5, «Звуки животных»): the find step becomes hide-and-seek by ear
        /// behind haystacks (<see cref="HideStep"/>) and the session ends with «Кто так говорит?» —
        /// each new word by ear, the animal answers with its voice, then all sing together
        /// (<see cref="ChorusStep"/>). Clips: sound/&lt;item&gt; (the animal's voice). Art: hay.
        /// </summary>
        public bool sounds;

        public const string Words = "words", Letters = "letters";

        [JsonIgnore] public string Folder => "Games/" + id;
        [JsonIgnore] public bool IsLetters => kind == Letters;

        public GameItem Item(string itemId) => items.Find(i => i.id == itemId) ?? words?.Find(i => i.id == itemId);

        public bool HasPrompt(string key) => prompts != null && prompts.ContainsKey(key);

        public string Key(string itemId) => LearnProgress.Key(id, itemId);

        public string Title(string lang) => GameItem.Pick(title, lang);

        public static GameDef Load(string id)
        {
            var asset = Resources.Load<TextAsset>($"Games/{id}/game");
            if (asset == null) return null;
            try
            {
                var game = JsonConvert.DeserializeObject<GameDef>(asset.text);
                if (game != null) { game.items ??= new(); game.words ??= new(); }
                return game;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Game] {id}: {e.Message}");
                return null;
            }
        }
    }

    [Serializable, Preserve]
    public class GameItem
    {
        public string id;
        /// <summary>The word in Arabic with full vowel marks; for a letter, its name (أَلِف).</summary>
        public string ar;
        /// <summary>A letter game's item: the letter itself (ا), traced and drawn as the sticker.</summary>
        public string letter;
        /// <summary>A letter's word (an id in <see cref="GameDef.words"/>): its picture is rubbed and shown after the letter.</summary>
        public string example;
        /// <summary>Language → how to read it (кириллица for ru/kz, latin for en).</summary>
        public Dictionary<string, string> translit = new();
        /// <summary>Language → what it means.</summary>
        public Dictionary<string, string> word = new();
        /// <summary>Language → «Знаешь ли ты?».</summary>
        public Dictionary<string, string> fact = new();
        /// <summary>Language → «Найди корову!» (the Arabic word is said after it).</summary>
        public Dictionary<string, string> find = new();
        /// <summary>Language → «Это корова. По-арабски —» (the Arabic word is said after it).</summary>
        public Dictionary<string, string> meet = new();
        /// <summary>The word's first sound in Arabic (بَـ) — the recall hint, shown and said.</summary>
        public string hint;
        /// <summary>Arabic name of the sura it is linked to, optional.</summary>
        public string sura;
        /// <summary>Id of the video of a child saying the word (plan §2.7.1), e.g. V-1.1.</summary>
        public string video;
        /// <summary>Id of the explainer video, e.g. V-1.1П.</summary>
        public string explain;
        /// <summary>False while the sticker is not drawn: a grey stand-in with the word shows.</summary>
        public bool art = true;
        /// <summary>Height in a scene relative to a cow (elephant 1.35, bee 0.55).</summary>
        public float size = 1f;
        /// <summary>Stands in the air in a scene (a bee), not on the ground.</summary>
        public bool flies;
        /// <summary>Not yet checked by the imam / Arabic teacher (plan §2.12).</summary>
        public bool toCheck;

        public string Translit(string lang) => Pick(translit, lang);
        public string Word(string lang) => Pick(word, lang);
        /// <summary>For the parent: «бакара — корова»; a letter has no meaning, only «алиф».</summary>
        public string Reading(string lang) => string.IsNullOrEmpty(Word(lang)) ? Translit(lang) : $"{Translit(lang)} — {Word(lang)}";
        public string Fact(string lang) => Pick(fact, lang);
        public string Find(string lang) => Pick(find, lang);
        public string Meet(string lang) => Pick(meet, lang);

        internal static string Pick(Dictionary<string, string> map, string lang)
        {
            if (map == null || map.Count == 0) return "";
            if (map.TryGetValue(lang ?? "", out var s) && !string.IsNullOrEmpty(s)) return s;
            if (map.TryGetValue("en", out s) && !string.IsNullOrEmpty(s)) return s;
            foreach (var v in map.Values) if (!string.IsNullOrEmpty(v)) return v;
            return "";
        }
    }

    /// <summary>
    /// Prompts shared by every game (Resources/Games/common/prompts.json): the text on screen;
    /// the same key names the clip in Games/common/voice/&lt;lang&gt;/.
    /// </summary>
    public static class GamePrompts
    {
        private static Dictionary<string, Dictionary<string, string>> _table;

        public static string T(string key, string lang)
        {
            if (_table == null)
            {
                var asset = Resources.Load<TextAsset>("Games/common/prompts");
                try { _table = asset != null ? JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(asset.text) : null; }
                catch (Exception e) { Debug.LogWarning($"[Game] prompts: {e.Message}"); }
                _table ??= new();
            }
            return _table.TryGetValue(key, out var texts) ? GameItem.Pick(texts, lang) : key;
        }
    }

    /// <summary>
    /// Names of the bundled voice clips of a game. Prompts in the child's language are
    /// followed by the Arabic word itself (voice/ar/&lt;item&gt;), so «Найди…» + «бақара»
    /// needs no clip per word and language.
    /// </summary>
    public static class GameVoice
    {
        public const string Pick = "pick";
        public const string Where = "where";
        public const string Recall = "recall";
        public const string FactTitle = "fact_title";
        public const string Found = "found";
        public const string AllFound = "all_found";
        public const string Reveal = "reveal";
        public const string Letter = "letter";
        public const string LetterDot = "letter_dot";
        public const string MealPut = "meal_put";
        public const string MealBismillah = "meal_bismillah";
        public const string MealEat = "meal_eat";
        public const string MealAlhamdu = "meal_alhamdu";
        public const string MealYum = "meal_yum";
        public const string CookKnead = "cook_knead", CookRoll = "cook_roll", CookCut = "cook_cut",
            CookFry = "cook_fry", CookSugar = "cook_sugar", CookDone = "cook_done";
        public const string WashBismillah = "wash_bismillah", WashSoap = "wash_soap", WashRight = "wash_right",
            WashLeft = "wash_left", WashPart = "wash_part", WashWhere = "wash_where", WashTowel = "wash_towel",
            WashDone = "wash_done";
        public const string HideListen = "hide_listen", HideWatch = "hide_watch", HideFound = "hide_found",
            ChorusDone = "chorus_done";
        /// <summary>In voice/ar of a food game, said by the child with the voice.</summary>
        public const string Bismillah = "bismillah", Alhamdulillah = "alhamdulillah";
        public const int PraiseCount = 5;

        public static string Find(string item) => "find_" + item;
        public static string FindArabic => "find_ar";
        public static string Meet(string item) => "meet_" + item;
        public static string Fact(string item) => "fact_" + item;
        public static string Praise(int i) => "praise_" + (i % PraiseCount + 1);
        /// <summary>In voice/ar: the word's first sound.</summary>
        public static string Hint(string item) => "hint_" + item;
    }

    // ─────────────────────────── steps of a game session ───────────────────────────

    /// <summary>A step about one item of the game; the pick step may swap items between word blocks.</summary>
    public interface IItemStep
    {
        string Item { get; set; }
    }

    /// <summary>«Кого будем учить?» — the child picks which of the session's new words comes next.</summary>
    [Serializable, Preserve]
    public class PickStep : LessonStep
    {
        /// <summary>The word block this pick fills.</summary>
        public int slot;
    }

    /// <summary>«Найди корову!» — tap every copy of the item in the scene; stars fly to the counter.</summary>
    [Serializable, Preserve]
    public class FindStep : LessonStep, IItemStep
    {
        public string item;
        /// <summary>Other items in the scene.</summary>
        public List<string> others = new();
        public int count = 3;
        /// <summary>Asked by the Arabic word alone (ступень 4, «применяет»), not «Найди корову».</summary>
        public bool byArabic;
        public string Item { get => item; set => item = value; }
    }

    /// <summary>«Знаешь ли ты?» — the item's link to the Quran or to life, with the explainer video's place.</summary>
    [Serializable, Preserve]
    public class FactStep : LessonStep, IItemStep
    {
        public string item;
        /// <summary>A letter's word shown instead of the item («Это буква Ба. С неё начинается батта»).</summary>
        public string art;
        public string Item { get => item; set => item = value; }
    }

    /// <summary>«Кто там прячется?» — the child rubs a silhouette and the item shows in colour.</summary>
    [Serializable, Preserve]
    public class RevealStep : LessonStep, IItemStep
    {
        public string item;
        /// <summary>The picture rubbed when it is not the item's own: a letter's word (lion for ا).</summary>
        public string art;
        public string Item { get => item; set => item = value; }
    }

    /// <summary>The word's first letter: trace it right to left, then the dots (<see cref="LetterBook"/>).</summary>
    [Serializable, Preserve]
    public class LetterStep : LessonStep, IItemStep
    {
        public string item;
        public string Item { get => item; set => item = value; }
    }

    /// <summary>Hears the Arabic word → picks its picture out of three (ступень 2).</summary>
    [Serializable, Preserve]
    public class ListenPickStep : LessonStep, IItemStep
    {
        public string item;
        /// <summary>The wrong pictures.</summary>
        public List<string> others = new();
        /// <summary>A review of an earlier day (the warm-up).</summary>
        public bool warmup;
        public string Item { get => item; set => item = value; }
    }

    /// <summary>
    /// The meal of a food game (plan §3, game 3): the child hears each Arabic word and puts that
    /// food on the plate (ступень 2, like hear-and-pick), says «Бисмиллях», shows the right hand,
    /// eats and says «Альхамдулиллях».
    /// </summary>
    [Serializable, Preserve]
    public class MealStep : LessonStep
    {
        /// <summary>What goes on the plate, in this order.</summary>
        public List<string> items = new();
        /// <summary>Other food on the cloth, so there is a choice to the last.</summary>
        public List<string> others = new();
    }

    /// <summary>«Покажи, где у тебя глаза!» — a body game's word block: tap the part on the child's own figure.</summary>
    [Serializable, Preserve]
    public class BodyStep : LessonStep, IItemStep
    {
        public string item;
        public string Item { get => item; set => item = value; }
    }

    /// <summary>
    /// The washing of a body game (plan §3, game 4): «Бисмиллях», soap, water on the right hand first,
    /// then each new word by ear — «Помой: ʿайн» and the child taps that part (ступень 2) — and the towel.
    /// </summary>
    [Serializable, Preserve]
    public class WashStep : LessonStep
    {
        /// <summary>Washed in this order.</summary>
        public List<string> items = new();
    }

    /// <summary>
    /// «Кто там прячется?» — an animal game's word block: the item and two others hide behind haystacks;
    /// the child finds the item by its voice, then again after the stacks are shuffled.
    /// </summary>
    [Serializable, Preserve]
    public class HideStep : LessonStep, IItemStep
    {
        public string item;
        /// <summary>Hiding behind the other stacks: they answer a wrong tap with their own voice.</summary>
        public List<string> others = new();
        public string Item { get => item; set => item = value; }
    }

    /// <summary>
    /// The closing check of an animal game: «Где китта?» by the Arabic word (ступень 2), the animal
    /// answers with its voice; at the end all of them sing together.
    /// </summary>
    [Serializable, Preserve]
    public class ChorusStep : LessonStep
    {
        /// <summary>Asked in this order.</summary>
        public List<string> items = new();
        /// <summary>Other animals in the row, so there is a choice to the last.</summary>
        public List<string> others = new();
    }

    /// <summary>Sees the picture → says the Arabic word, then hears it and says whether it was right (ступень 3).</summary>
    [Serializable, Preserve]
    public class RecallStep : LessonStep, IItemStep
    {
        public string item;
        public bool warmup;
        public string Item { get => item; set => item = value; }
    }
}
