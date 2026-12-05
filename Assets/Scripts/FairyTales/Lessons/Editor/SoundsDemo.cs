using System.Collections;
using System.Linq;
using System.Reflection;
using FairyTales.Lessons.Learn;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Drives the animal game's steps in Play Mode for screenshots (unity command eval):
    ///   GameDemo.Play("aswat"); SoundsDemo.Hide("cat"); SoundsDemo.Stack(1); SoundsDemo.Target();
    ///   SoundsDemo.Chorus("cat,horse"); SoundsDemo.Animal("cat");
    /// Taps go through the buttons, like a finger.
    /// </summary>
    public static class SoundsDemo
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static LessonPlayerScreen Player => Object.FindObjectOfType<LessonPlayerScreen>();
        private static SoundsStepView V => Player.sounds;

        private static string Jump(LessonStep step)
        {
            var p = Player;
            if (p == null || p.Session == null) return "no game";
            int i = p.Session.Steps.FindIndex(s => s.GetType() == step.GetType());
            if (i < 0) { i = 0; p.Session.Steps.Insert(0, step); }
            else p.Session.Steps[i] = step;
            step.index = i;
            typeof(LessonPlayerScreen).GetMethod("ShowStep", Any).Invoke(p, new object[] { i });
            return "step " + i;
        }

        /// <summary>«Кто там прячется?» for <paramref name="item"/> with two others.</summary>
        public static string Hide(string item = "cat", string others = "horse,sheep")
            => Jump(new HideStep { type = LessonStepType.Hide, item = item, others = others.Split(',').ToList() });

        /// <summary>The closing row asking these items (others fill the row to four).</summary>
        public static string Chorus(string items = "cat,horse,sheep", string others = "duck")
            => Jump(new ChorusStep { type = LessonStepType.Chorus, items = items.Split(',').ToList(), others = others.Split(',').ToList() });

        private static IList Spots => (IList)typeof(SoundsStepView).GetField("_spots", Any).GetValue(V);

        private static string Item(object spot) => (string)spot.GetType().GetField("item").GetValue(spot);

        private static string Press(object spot)
        {
            var b = (Button)spot.GetType().GetField("hayButton").GetValue(spot);
            b.onClick.Invoke();
            return "stack " + (Item(spot) ?? "empty");
        }

        /// <summary>Taps stack <paramref name="i"/> from the left.</summary>
        public static string Stack(int i) => Press(Spots[i]);

        /// <summary>Taps the stack the step's animal hides behind.</summary>
        public static string Target()
        {
            var hide = (HideStep)typeof(SoundsStepView).GetField("_hide", Any).GetValue(V);
            foreach (var s in Spots) if (Item(s) == hide.item) return Press(s);
            return "no target";
        }

        /// <summary>Taps a stack that is not the target's.</summary>
        public static string Wrong()
        {
            var hide = (HideStep)typeof(SoundsStepView).GetField("_hide", Any).GetValue(V);
            foreach (var s in Spots) if (Item(s) != hide.item && Item(s) != null) return Press(s);
            return "no other";
        }

        /// <summary>Taps the animal <paramref name="id"/> in the chorus row.</summary>
        public static string Animal(string id)
        {
            var row = (IList)typeof(SoundsStepView).GetField("_row", Any).GetValue(V);
            foreach (var r in row)
            {
                var t = r.GetType();
                var item = (string)t.GetField("Item2").GetValue(r);
                if (item != id) continue;
                ((Button)t.GetField("Item1").GetValue(r)).onClick.Invoke();
                return "animal " + id;
            }
            return "no " + id;
        }

        /// <summary>The animal asked now in the chorus.</summary>
        public static string Asked() => (string)typeof(SoundsStepView).GetProperty("Asked", Any).GetValue(V);
    }
}
