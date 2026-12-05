using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Drives the baursak cooking in Play Mode for screenshots (unity command eval): jumps into
    /// the meal's cooking and plays the child's gestures through the stage's TracePad.
    ///   GameDemo.Play("dastarkhan"); CookDemo.Start(); CookDemo.Knead(); … CookDemo.Sugar();
    /// Works with LessonDemo.Hold (the canvas through a camera) and without it.
    /// </summary>
    public static class CookDemo
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static LessonPlayerScreen Player => Object.FindObjectOfType<LessonPlayerScreen>();
        private static MealStepView Meal => Player.meal;
        private static MealCook Cook => Meal.cook;

        /// <summary>Shows the meal step and starts the cooking at once (the food part skipped).</summary>
        public static string Start()
        {
            var p = Player;
            if (p == null || p.Session == null) return "no game";
            int i = p.Session.Steps.FindIndex(s => s.type == LessonStepType.Meal);
            if (i < 0) return "no meal step";
            typeof(LessonPlayerScreen).GetMethod("ShowStep", Any).Invoke(p, new object[] { i });
            var routine = (IEnumerator)typeof(MealStepView).GetMethod("Cook", Any).Invoke(Meal, null);
            p.StepRoutine(routine);
            return "cooking";
        }

        /// <summary>Shows the meal step from its start (the food onto the plate).</summary>
        public static string Feed()
        {
            var p = Player;
            int i = p.Session.Steps.FindIndex(s => s.type == LessonStepType.Meal);
            typeof(LessonPlayerScreen).GetMethod("ShowStep", Any).Invoke(p, new object[] { i });
            return "meal";
        }

        private static Vector2 Screen(Vector2 local)
        {
            var stage = Cook.stage;
            var world = stage.TransformPoint(local + stage.rect.center);
            var canvas = stage.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, world);
        }

        private static PointerEventData Event(Vector2 local)
        {
            var e = new PointerEventData(EventSystem.current) { position = Screen(local) };
            var raycaster = Cook.stage.GetComponentInParent<Canvas>().rootCanvas.GetComponent<GraphicRaycaster>();
            e.pointerPressRaycast = new RaycastResult { module = raycaster };
            return e;
        }

        /// <summary>A finger path in stage coordinates: down at the first point, up at the last.</summary>
        public static void Path(params Vector2[] points)
        {
            var pad = Cook.pad;
            pad.OnPointerDown(Event(points[0]));
            for (int i = 1; i < points.Length; i++)
            {
                // Small steps, like a real finger.
                var a = points[i - 1];
                var b = points[i];
                int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 25f));
                for (int k = 1; k <= n; k++) pad.OnDrag(Event(Vector2.Lerp(a, b, k / (float)n)));
            }
            pad.OnPointerUp(Event(points[^1]));
        }

        public static string Tap(Vector2 at) { Path(at); return "tap"; }

        private static Vector2 Pos(Image img) => img.rectTransform.anchoredPosition;

        /// <summary>Rubs the dough in circles; <paramref name="turns"/> × ~600 units of travel.</summary>
        public static string Knead(int turns = 5, bool lift = true)
        {
            var c = Pos(Cook.dough);
            var pts = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i <= turns * 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                pts.Add(c + new Vector2(Mathf.Cos(a) * 100f, Mathf.Sin(a) * 70f));
            }
            if (lift) Path(pts.ToArray());
            else
            {
                var pad = Cook.pad;
                pad.OnPointerDown(Event(pts[0]));
                foreach (var p in pts) pad.OnDrag(Event(p));
            }
            return "kneaded " + turns;
        }

        /// <summary>Moves the rolling pin left and right <paramref name="passes"/> times.</summary>
        public static string Roll(int passes = 6)
        {
            var c = Pos(Cook.pin);
            var pts = new System.Collections.Generic.List<Vector2> { c };
            for (int i = 0; i < passes; i++) pts.Add(c + new Vector2(i % 2 == 0 ? 200f : -200f, 0));
            Path(pts.ToArray());
            return "rolled " + passes;
        }

        /// <summary>Slides along the vertical (or horizontal) dashed line.</summary>
        public static string Cut(bool vertical)
        {
            var g = vertical ? Cook.guideV : Cook.guideH;
            var c = g.anchoredPosition;
            var half = g.sizeDelta * 0.5f;
            if (vertical) Path(c + new Vector2(5, half.y), c + new Vector2(-5, -half.y));
            else Path(c + new Vector2(-half.x, 4), c + new Vector2(half.x, -4));
            return "cut";
        }

        /// <summary>Taps the next raw piece (it jumps into the kazan).</summary>
        public static string FryNext()
        {
            foreach (Transform t in Cook.stage)
            {
                if (t.name != "Baursak" || !t.gameObject.activeSelf) continue;
                var img = t.GetComponent<Image>();
                if (img.sprite == null || img.sprite.name != "baursak_raw") continue;
                var rt = (RectTransform)t;
                // Raw pieces still on the board are the ones away from the kazan.
                if (Mathf.Abs(rt.anchoredPosition.x - Pos(Cook.kazan).x) < Cook.kazan.rectTransform.sizeDelta.x * 0.5f) continue;
                Tap(rt.anchoredPosition);
                return "fried " + rt.anchoredPosition;
            }
            return "none";
        }

        /// <summary>Moves the sieve over the plate, left and right; <paramref name="hold"/> keeps the finger down.</summary>
        public static string Sugar(int passes = 6, bool hold = false)
        {
            var plate = Pos(Cook.serve);
            var size = Cook.sieve.rectTransform.sizeDelta;
            // The finger holds the handle: the bowl over the plate means the finger lower right of it.
            var y = plate.y + 80f - size.y * 0.285f;
            var x = plate.x + size.x * 0.28f;
            var pts = new System.Collections.Generic.List<Vector2> { new(x - 150f, y) };
            for (int i = 0; i < passes; i++) pts.Add(new Vector2(x + (i % 2 == 0 ? 150f : -150f), y));
            if (!hold) Path(pts.ToArray());
            else
            {
                var pad = Cook.pad;
                pad.OnPointerDown(Event(pts[0]));
                for (int i = 1; i < pts.Count; i++)
                {
                    int n = Mathf.CeilToInt((pts[i] - pts[i - 1]).magnitude / 25f);
                    for (int k = 1; k <= n; k++) pad.OnDrag(Event(Vector2.Lerp(pts[i - 1], pts[i], k / (float)n)));
                }
            }
            return "sugar " + passes;
        }

        /// <summary>Taps the food the voice asks for (it goes onto the plate).</summary>
        public static string PutNext()
        {
            var target = (string)typeof(MealStepView).GetProperty("Target", Any).GetValue(Meal);
            if (target == null) return "none";
            var t = Meal.table.Find("Food_" + target);
            return t == null ? "no " + target : TapFood(t);
        }

        /// <summary>Taps the next uneaten food on a plate (it jumps into the mouth).</summary>
        public static string EatNext()
        {
            foreach (Transform t in Meal.table)
            {
                if (!t.name.StartsWith("Food_") || !t.gameObject.activeSelf || t.localScale.x < 0.1f) continue;
                if (((RectTransform)t).anchoredPosition.x < -2000f || Mathf.Abs(((RectTransform)t).anchoredPosition.x) > 1400f) continue;
                return TapFood(t);
            }
            return "none";
        }

        private static string TapFood(Transform t)
        {
            {
                var pad = t.GetComponent<TracePad>();
                var rt = (RectTransform)t;
                var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
                var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                var e = new PointerEventData(EventSystem.current)
                {
                    position = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center)),
                    pointerPressRaycast = new RaycastResult { module = canvas.GetComponent<GraphicRaycaster>() },
                };
                pad.OnPointerDown(e);
                pad.OnPointerUp(e);
                return "tapped " + t.name;
            }
        }
    }
}
