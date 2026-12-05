using System.Linq;
using System.Reflection;
using FairyTales.Lessons.Learn;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Drives the body game's steps in Play Mode for screenshots (unity command eval):
    ///   GameDemo.Play("tahara"); WashDemo.Show("eye"); WashDemo.Part("eye");
    ///   WashDemo.Wash(); WashDemo.Bismillah(); WashDemo.Soap(); WashDemo.Kumgan(); … WashDemo.Towel();
    /// Gestures go through the stage's TracePad, like a finger.
    /// </summary>
    public static class WashDemo
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static LessonPlayerScreen Player => Object.FindObjectOfType<LessonPlayerScreen>();
        private static WashStepView V => Player.wash;

        private static string Jump(LessonStep step)
        {
            var p = Player;
            if (p == null || p.Session == null) return "no game";
            // Put the step in place of the current one and show it.
            int i = p.Session.Steps.FindIndex(s => s.GetType() == step.GetType());
            if (i < 0) { i = 0; p.Session.Steps.Insert(0, step); }
            else p.Session.Steps[i] = step;
            step.index = i;
            typeof(LessonPlayerScreen).GetMethod("ShowStep", Any).Invoke(p, new object[] { i });
            return "step " + i;
        }

        /// <summary>«Покажи, где у тебя …» for <paramref name="item"/>.</summary>
        public static string Show(string item) => Jump(new BodyStep { type = LessonStepType.Body, item = item });

        /// <summary>The washing with these parts (default: the session's new words, else three).</summary>
        public static string Wash(string items = "eye,hand,water")
            => Jump(new WashStep { type = LessonStepType.Wash, items = items.Split(',').ToList() });

        private static Vector2 Screen(Vector2 stage)
        {
            var rt = V.stage;
            var world = rt.TransformPoint(stage + rt.rect.center);
            var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, world);
        }

        private static PointerEventData Event(Vector2 stage)
        {
            var canvas = V.stage.GetComponentInParent<Canvas>().rootCanvas;
            var e = new PointerEventData(EventSystem.current) { position = Screen(stage) };
            e.pointerPressRaycast = new RaycastResult { module = canvas.GetComponent<GraphicRaycaster>() };
            return e;
        }

        /// <summary>A finger path in stage coordinates; <paramref name="lift"/> false keeps it down.</summary>
        public static void Path(bool lift, params Vector2[] points)
        {
            var pad = V.pad;
            pad.OnPointerDown(Event(points[0]));
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 20f));
                for (int k = 1; k <= n; k++) pad.OnDrag(Event(Vector2.Lerp(a, b, k / (float)n)));
            }
            if (lift) pad.OnPointerUp(Event(points[^1]));
        }

        private static Vector2 Spot(string part, int which = 0)
        {
            var spots = (Vector2[])typeof(WashStepView).GetMethod("Spots", Any).Invoke(V, new object[] { part });
            return spots[Mathf.Min(which, spots.Length - 1)];
        }

        private static Vector2 At(Image img) => img.rectTransform.anchoredPosition;

        /// <summary>Taps a part of the figure (eye, ear, mouth, face, hand) or the kumgan (water).</summary>
        public static string Part(string part, int which = 0) { var s = Spot(part, which); Path(true, s); return part + " " + s; }

        /// <summary>Taps a point of the stage.</summary>
        public static string Tap(float x, float y) { Path(true, new Vector2(x, y)); return "tap"; }

        public static string Bismillah() { V.bismillah.onClick.Invoke(); return "bismillah"; }

        /// <summary>Drags the soap over the right hand, then the left (<paramref name="rubs"/> strokes each); 0 — a tap.</summary>
        public static string Soap(int rubs = 6, bool lift = true)
        {
            var from = At(V.soap);
            if (rubs == 0) { Path(true, from); return "soap tap"; }
            var pts = new System.Collections.Generic.List<Vector2> { from };
            foreach (var hand in new[] { Spot("hand", 0), Spot("hand", 1) })
                for (int i = 0; i < rubs; i++) pts.Add(hand + new Vector2(i % 2 == 0 ? 45f : -45f, (i % 3 - 1) * 15f));
            Path(lift, pts.ToArray());
            return "soap " + rubs;
        }

        public static string Kumgan() { Path(true, At(V.kumgan)); return "kumgan"; }

        /// <summary>Rubs the towel over the face and the body; 0 — a tap.</summary>
        public static string Towel(int passes = 8, bool lift = true)
        {
            var from = At(V.towel);
            if (passes == 0) { Path(true, from); return "towel tap"; }
            var face = Spot("face");
            var pts = new System.Collections.Generic.List<Vector2> { from };
            for (int i = 0; i < passes; i++) pts.Add(face + new Vector2(i % 2 == 0 ? 120f : -120f, -i * 25f));
            Path(lift, pts.ToArray());
            return "towel " + passes;
        }
    }
}
