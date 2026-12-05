using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Scripting;

namespace FairyTales.Lessons.Learn
{
    /// <summary>One stroke of a letter: points in writing order, x, y pairs in the letter box (y down).</summary>
    [Serializable, Preserve]
    public class LetterStroke
    {
        public int[] p;
        /// <summary>
        /// &gt; 0: the stroke starts with a closed loop (the head of ف ق و) that comes back to
        /// point 0 at this index; the child may go round it either way.
        /// </summary>
        public int ring;

        public int Count => p == null ? 0 : p.Length / 2;
        public Vector2 this[int i] => new(p[2 * i], p[2 * i + 1]);
    }

    /// <summary>
    /// A letter to trace (Resources/Letters, made by Tools/games/letters.js from the Naskh font):
    /// the glyph picture <c>Letters/&lt;name&gt;</c> and its strokes and dots in a size×size box.
    /// </summary>
    [Serializable, Preserve]
    public class LetterShape
    {
        public string name;
        [JsonProperty("char")] public string glyph;
        public int size = 1024;
        public List<LetterStroke> strokes = new();
        /// <summary>x, y, radius — right to left.</summary>
        public List<int[]> dots = new();
    }

    public static class LetterBook
    {
        [Serializable, Preserve]
        private class Book
        {
            public List<LetterShape> letters = new();
        }

        private static Dictionary<string, LetterShape> _byChar;

        public static LetterShape Find(string glyph)
        {
            if (_byChar == null)
            {
                _byChar = new Dictionary<string, LetterShape>();
                var asset = Resources.Load<TextAsset>("Letters/letters");
                try
                {
                    var book = asset != null ? JsonConvert.DeserializeObject<Book>(asset.text) : null;
                    if (book?.letters != null)
                        foreach (var l in book.letters)
                            if (!string.IsNullOrEmpty(l?.glyph)) _byChar[l.glyph] = l;
                }
                catch (Exception e) { Debug.LogWarning($"[Letters] {e.Message}"); }
            }
            return glyph != null && _byChar.TryGetValue(glyph, out var shape) ? shape : null;
        }

        /// <summary>A letter game's letter itself, else the first letter of the word.</summary>
        public static LetterShape ForItem(GameItem item) =>
            item == null ? null : !string.IsNullOrEmpty(item.letter) ? Find(item.letter) : ForWord(item.ar);

        /// <summary>The letter a word starts with, its vowel marks dropped; null when there is none to trace.</summary>
        public static LetterShape ForWord(string arabic) => Find(FirstLetter(arabic));

        public static string FirstLetter(string arabic)
        {
            if (string.IsNullOrEmpty(arabic)) return null;
            foreach (var c in arabic)
            {
                // Harakat, shadda, sukun, superscript alif, tatweel.
                if ((c >= 'ً' && c <= 'ٟ') || c == 'ٰ' || c == 'ـ' || char.IsWhiteSpace(c)) continue;
                return c switch
                {
                    'أ' or 'إ' or 'آ' => "ا", // أ إ آ → ا
                    _ => c.ToString(),
                };
            }
            return null;
        }

        public static Sprite Picture(LetterShape shape) =>
            shape == null ? null : Resources.Load<Sprite>("Letters/" + shape.name);
    }
}
