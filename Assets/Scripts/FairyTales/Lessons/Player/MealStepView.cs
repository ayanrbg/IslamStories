using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using FairyTales.Lessons.Learn;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FairyTales.Lessons
{
    // ─────────────────────────── «Дастархан»: трапеза ───────────────────────────

    /// <summary>
    /// The meal of a food game (plan §3, game 3), without a word on screen except the two
    /// phrases in Arabic. The child, drawn with their own face, sits at the dastarkhan.
    ///
    ///  1. Feed: the voice says «Положи на тарелку» and the Arabic word; the child drags (or
    ///     taps) that food onto the plate — the closing hear-and-pick check of the new words.
    ///  2. «Бисмиллях»: a bubble with بِسْمِ اللَّهِ; a tap says it.
    ///  3. The right hand: two hands, the right one is right.
    ///  4. Eat: a tap on the food on the plate is a bite, three bites and it is gone.
    ///  5. «Альхамдулиллях»: a bubble with الْحَمْدُ لِلَّهِ; a tap says it, the child hops, next.
    /// No penalty anywhere: a wrong food flies back, the left hand wobbles, the voice helps.
    /// </summary>
    [Serializable]
    public class MealStepView : LessonStepView
    {
        public Image background;
        public AspectRatioFitter backgroundFit;
        /// <summary>The child: drawn body, the child's own head.</summary>
        public RectTransform child;
        public Image plate;
        /// <summary>The food sits in here (centre anchors), under the plate's layer for the drag.</summary>
        public RectTransform table;
        public Image foodTemplate;
        public Button listen;
        public Button bismillah;
        public Button alhamdu;
        public Button leftHand;
        public Button rightHand;
        /// <summary>Box of one food on the cloth, design units.</summary>
        public float foodSize = 230f;
        public float spacing = 300f;
        /// <summary>The cloth row's height from the table's centre.</summary>
        public float rowY = -330f;
        /// <summary>The row's centre from the table's centre: off the child on the left.</summary>
        public float rowX = 0f;

        private enum Phase { Feed, Bismillah, Hand, Eat, Alhamdu, Done }

        private class Food
        {
            public string id;
            public RectTransform rt;
            public Vector2 home;
            public bool onPlate;
            public int bites;
        }

        private static readonly Vector2[] Slots = { new(-75f, 5f), new(75f, 5f), new(0f, 50f), new(0f, -35f) };

        private MealStep _step;
        private readonly List<Food> _foods = new();
        private Phase _phase;
        private int _target;
        private int _errors;
        private int _placed;
        private float _idle;
        private Food _drag;
        private Vector2 _downAt;
        private bool _moved;
        private bool _busy;
        private float _childY;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            foodTemplate.gameObject.SetActive(false);
            listen.onClick.AddListener(SayPhase);
            bismillah.onClick.AddListener(OnBismillah);
            alhamdu.onClick.AddListener(OnAlhamdu);
            rightHand.onClick.AddListener(() => OnHand(true));
            leftHand.onClick.AddListener(() => OnHand(false));
        }

        public override void Begin(LessonStep step)
        {
            _step = (MealStep)step;
            Clear();
            _phase = Phase.Feed;
            _target = _errors = _placed = 0;
            _busy = false;

            var scene = P.GameSprite(P.Game.scene);
            background.sprite = scene;
            background.enabled = scene != null;
            if (scene != null) backgroundFit.aspectRatio = scene.rect.width / scene.rect.height;
            plate.sprite = P.GameSprite("plate");
            plate.enabled = plate.sprite != null;
            foreach (var b in new[] { bismillah, alhamdu, leftHand, rightHand }) LessonPlayerScreen.SetShown(b, false);

            // The food on the cloth: what goes on the plate and a couple of others, mixed.
            var ids = new List<string>(_step.items);
            foreach (var o in _step.others) if (P.Item(o) != null && !ids.Contains(o)) ids.Add(o);
            for (int i = ids.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (ids[i], ids[j]) = (ids[j], ids[i]);
            }
            for (int i = 0; i < ids.Count; i++) AddFood(ids[i], i, ids.Count);

            DOTween.Kill(child);
            child.localScale = Vector3.one;
            _childY = child.anchoredPosition.y;
            P.Say(P.PromptClip(GameVoice.MealPut), P.ArabicClip(Target));
            P.StepRoutine(Watch());
        }

        private string Target => _target < _step.items.Count ? _step.items[_target] : null;

        private void AddFood(string id, int i, int n)
        {
            var img = UnityEngine.Object.Instantiate(foodTemplate, table);
            img.gameObject.SetActive(true);
            img.name = "Food_" + id;
            img.sprite = P.Picture(id);
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(foodSize, foodSize);
            float step = Mathf.Min(spacing, (table.rect.width - foodSize) / Mathf.Max(1, n - 1));
            var home = new Vector2(rowX + (i - (n - 1) / 2f) * step, rowY);
            rt.anchoredPosition = home;
            rt.localScale = Vector3.zero;
            rt.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetDelay(0.1f + i * 0.08f).SetId(P.TweenId);
            var food = new Food { id = id, rt = rt, home = home };
            var pad = img.GetComponent<TracePad>();
            pad.Down += e => OnDown(food, e);
            pad.Drag += e => OnDrag(food, e);
            pad.Up += e => OnUp(food, e);
            _foods.Add(food);
        }

        // ─────────────────────────── 1. Feed ───────────────────────────

        private void OnDown(Food f, PointerEventData e)
        {
            _idle = 0;
            if (P.Paused || _busy) return;
            if (_phase == Phase.Eat) { if (f.onPlate && f.bites < 3) Bite(f); return; }
            if (_phase != Phase.Feed || f.onPlate) return;
            _drag = f;
            _downAt = e.position;
            _moved = false;
            DOTween.Kill(f.rt);
            f.rt.SetAsLastSibling();
            f.rt.DOScale(1.12f, 0.15f).SetId(P.TweenId);
        }

        private void OnDrag(Food f, PointerEventData e)
        {
            if (_drag != f) return;
            _idle = 0;
            if ((e.position - _downAt).sqrMagnitude > 30f * 30f) _moved = true;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(table, e.position, e.pressEventCamera, out var local))
                f.rt.anchoredPosition = local - table.rect.center;
        }

        private void OnUp(Food f, PointerEventData e)
        {
            if (_drag != f) return;
            _drag = null;
            // A tap counts as «this one»; a drag counts where it is dropped.
            bool onPlate = !_moved || RectTransformUtility.RectangleContainsScreenPoint(plate.rectTransform, e.position, e.pressEventCamera);
            if (!onPlate) { FlyHome(f); return; }
            if (f.id == Target) Place(f);
            else Wrong(f);
        }

        private void Place(Food f)
        {
            f.onPlate = true;
            LearnStore.Answer(P.ItemKey(f.id), LearnCheck.Recognise, _errors == 0);
            var slot = PlateCentre() + Slots[Mathf.Min(_placed, Slots.Length - 1)];
            _placed++;
            DOTween.Kill(f.rt);
            f.rt.DOAnchorPos(slot, 0.35f).SetEase(Ease.OutBack).SetId(P.TweenId);
            f.rt.DOScale(0.8f, 0.35f).SetId(P.TweenId).OnComplete(() => P.Burst(f.rt, 8, 220f));
            P.Say(P.NextPraise().clip, P.ArabicClip(f.id));
            _errors = 0;
            _target++;
            P.StepRoutine(AfterPlace());
        }

        private IEnumerator AfterPlace()
        {
            _busy = true;
            yield return P.Wait(1.8f);
            _busy = false;
            if (Target != null) { SayPhase(); yield break; }
            // Everything is on the plate: the meal starts with the name of Allah.
            _phase = Phase.Bismillah;
            yield return P.Wait(0.3f);
            P.PopIn(bismillah);
            HopChild(40f);
            SayPhase();
        }

        private void Wrong(Food f)
        {
            _errors++;
            FlyHome(f);
            Moves.Shake(f.rt, P.TweenId);
            P.Say(P.PromptClip("try"), P.ArabicClip(Target));
            if (_errors >= 2) PointAtTarget();
        }

        private void FlyHome(Food f)
        {
            DOTween.Kill(f.rt);
            f.rt.DOAnchorPos(f.home, 0.35f).SetEase(Ease.OutQuad).SetId(P.TweenId);
            f.rt.DOScale(1f, 0.25f).SetId(P.TweenId);
        }

        private Vector2 PlateCentre()
        {
            var world = plate.rectTransform.TransformPoint(plate.rectTransform.rect.center);
            return (Vector2)table.InverseTransformPoint(world) - table.rect.center;
        }

        private void PointAtTarget()
        {
            foreach (var f in _foods)
                if (f.id == Target && !f.onPlate) { P.PointAt(f.rt); return; }
        }

        // ─────────────────────────── 2–5 ───────────────────────────

        private void OnBismillah()
        {
            if (_phase != Phase.Bismillah || _busy) return;
            _idle = 0;
            var rt = (RectTransform)bismillah.transform;
            rt.DOPunchScale(Vector3.one * 0.15f, 0.4f, 6).SetId(P.TweenId);
            P.Burst(rt, 10, 260f);
            P.StepRoutine(SayThen(P.ArabicClip(GameVoice.Bismillah), () =>
            {
                LessonPlayerScreen.SetShown(bismillah, false);
                _phase = Phase.Hand;
                P.PopIn(leftHand);
                P.PopIn(rightHand);
                SayPhase();
            }));
        }

        private void OnHand(bool right)
        {
            if (_phase != Phase.Hand || _busy) return;
            _idle = 0;
            var rt = (RectTransform)(right ? rightHand : leftHand).transform;
            if (!right)
            {
                Moves.Shake(rt, P.TweenId);
                P.Say(P.PromptClip(GameVoice.MealLeft));
                return;
            }
            Moves.Hop(rt, P.TweenId, 50f);
            P.Burst(rt, 8, 200f);
            P.StepRoutine(SayThen(P.NextPraise().clip, () =>
            {
                LessonPlayerScreen.SetShown(leftHand, false);
                LessonPlayerScreen.SetShown(rightHand, false);
                _phase = Phase.Eat;
                SayPhase();
            }));
        }

        /// <summary>One bite: the food gets smaller; after the third it is gone.</summary>
        private void Bite(Food f)
        {
            f.bites++;
            DOTween.Kill(f.rt);
            HopChild(25f);
            if (f.bites < 3)
            {
                float s = 0.8f * (1f - f.bites * 0.25f);
                f.rt.DOScale(s, 0.2f).SetEase(Ease.OutBack).SetId(P.TweenId);
                f.rt.DOPunchRotation(new Vector3(0, 0, 12f), 0.3f, 8).SetId(P.TweenId);
                return;
            }
            P.Burst(f.rt, 6, 160f);
            f.rt.DOScale(0f, 0.25f).SetEase(Ease.InBack).SetId(P.TweenId);
            foreach (var o in _foods) if (o.onPlate && o.bites < 3) return;
            _phase = Phase.Alhamdu;
            P.StepRoutine(AfterMeal());
        }

        private IEnumerator AfterMeal()
        {
            _busy = true;
            yield return P.Wait(0.7f);
            _busy = false;
            P.PopIn(alhamdu);
            SayPhase();
        }

        private void OnAlhamdu()
        {
            if (_phase != Phase.Alhamdu || _busy) return;
            _phase = Phase.Done;
            var rt = (RectTransform)alhamdu.transform;
            rt.DOPunchScale(Vector3.one * 0.15f, 0.4f, 6).SetId(P.TweenId);
            P.Burst(rt, 10, 260f);
            HopChild(90f);
            P.Burst(child, 14, 420f);
            Diagnostics.Analytics.Log("game_meal", ("game", P.Game.id), ("items", _step.items.Count));
            P.StepRoutine(SayThen(P.ArabicClip(GameVoice.Alhamdulillah), () => P.StepRoutine(P.NextAfter(1.2f))));
        }

        /// <summary>The child hops (from where they stand, even mid-hop).</summary>
        private void HopChild(float height)
        {
            DOTween.Kill(child);
            child.localScale = Vector3.one;
            child.anchoredPosition = new Vector2(child.anchoredPosition.x, _childY);
            Moves.Hop(child, child, height);
        }

        private IEnumerator SayThen(string clip, Action then)
        {
            _busy = true;
            yield return P.SayAndWait(clip);
            _busy = false;
            then();
        }

        // ─────────────────────────── voice and hints ───────────────────────────

        private void SayPhase()
        {
            switch (_phase)
            {
                case Phase.Feed: if (Target != null) P.Say(P.PromptClip(GameVoice.MealPut), P.ArabicClip(Target)); break;
                case Phase.Bismillah: P.Say(P.PromptClip(GameVoice.MealBismillah)); break;
                case Phase.Hand: P.Say(P.PromptClip(GameVoice.MealRight)); break;
                case Phase.Eat: P.Say(P.PromptClip(GameVoice.MealEat)); break;
                case Phase.Alhamdu: P.Say(P.PromptClip(GameVoice.MealAlhamdu)); break;
            }
        }

        /// <summary>Seven seconds without a touch: the hand shows what to do.</summary>
        private IEnumerator Watch()
        {
            _idle = 0;
            while (_phase != Phase.Done)
            {
                if (!P.Paused && !_busy && _drag == null) _idle += Time.unscaledDeltaTime;
                if (_idle > 7f)
                {
                    _idle = 0;
                    switch (_phase)
                    {
                        case Phase.Feed: PointAtTarget(); SayPhase(); break;
                        case Phase.Bismillah: P.PointAt((RectTransform)bismillah.transform); break;
                        case Phase.Hand: P.PointAt((RectTransform)rightHand.transform); break;
                        case Phase.Eat:
                            foreach (var f in _foods) if (f.onPlate && f.bites < 3) { P.PointAt(f.rt); break; }
                            break;
                        case Phase.Alhamdu: P.PointAt((RectTransform)alhamdu.transform); break;
                    }
                }
                yield return null;
            }
        }

        private void Clear()
        {
            foreach (var f in _foods) if (f.rt != null) UnityEngine.Object.Destroy(f.rt.gameObject);
            _foods.Clear();
            _drag = null;
        }

        public override void End()
        {
            _phase = Phase.Done;
            if (child != null) DOTween.Kill(child);
            Clear();
        }
    }
}
