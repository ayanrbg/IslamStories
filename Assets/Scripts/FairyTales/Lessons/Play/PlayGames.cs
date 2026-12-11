using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace FairyTales.Lessons.Play
{
    /// <summary>
    /// One of the 9 simple games of the MVP (plan §2.3) as the home shows it: a card and the levels it plays
    /// in turn. Resources/Play/games.json; a game without levels yet is not on the home (no «soon» cards).
    /// </summary>
    public class PlayGame
    {
        public string id;
        /// <summary>ru | kz | en → the card's title.</summary>
        public Dictionary<string, string> title = new();
        /// <summary>The card picture in Resources (Play/cards/&lt;id&gt;, made by Tools/games/card.js play_&lt;id&gt;).</summary>
        public string card;
        /// <summary>The card's colour behind the picture.</summary>
        public string color = "#F2B27A";
        /// <summary>Level ids (Resources/Play/levels/&lt;id&gt;), played in this order, then round again.</summary>
        public List<string> levels = new();

        public string Title(string lang) =>
            title.TryGetValue(lang, out var t) && !string.IsNullOrEmpty(t) ? t
            : title.TryGetValue("en", out var en) ? en : id;

        public static string LevelPath(string level) => "Play/levels/" + level;
    }

    public static class PlayGames
    {
        private static List<PlayGame> _all;

        public static List<PlayGame> All => _all ??= Load();

        /// <summary>The games that can be played today: the ones with at least one level.</summary>
        public static IEnumerable<PlayGame> Playable => All.Where(g => g.levels is { Count: > 0 });

        public static PlayGame Find(string id) => All.FirstOrDefault(g => g.id == id);

        private static List<PlayGame> Load()
        {
            var t = Resources.Load<TextAsset>("Play/games");
            if (t == null) return new List<PlayGame>();
            try { return JsonConvert.DeserializeObject<List<PlayGame>>(t.text) ?? new List<PlayGame>(); }
            catch (JsonException e) { Debug.LogWarning("[Play] games.json: " + e.Message); return new List<PlayGame>(); }
        }

        private static string DoneKey(string game) => "play_done_" + game;

        /// <summary>How many levels of the game the child has finished (a round of all of them counts on).</summary>
        public static int Done(string game) => PlayerPrefs.GetInt(DoneKey(game), 0);

        /// <summary>The level to play now: the first not played yet, then round again.</summary>
        public static string NextLevel(PlayGame g) => g.levels.Count == 0 ? null : g.levels[Done(g.id) % g.levels.Count];

        public static void MarkDone(PlayGame g)
        {
            PlayerPrefs.SetInt(DoneKey(g.id), Done(g.id) + 1);
            PlayerPrefs.Save();
        }

        public static void ResetForTests() => _all = null;
    }
}
