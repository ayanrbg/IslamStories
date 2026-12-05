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
    /// The meal of a food game (plan §3, game 3). The child, drawn with their own face, is
    /// hungry at the dastarkhan (a thought cloud with an empty plate, a hungry wobble).
    ///
    ///  1. Feed: the voice says «Положи на тарелку» and the Arabic word; the child drags (or taps)
    ///     that food onto the plate — the closing hear-and-pick check of the new words. The rest
    ///     of the food leaves the cloth.
    ///  2. Baursaks are cooked (3 below), then «Бисмиллях» out loud: the phrase in Arabic with a
    ///     microphone ring that fills while the child speaks; then the voice says it right. No
    ///     microphone — a tap on the phrase.
    ///  3. Baursaks: the kitchen fades in and the child cooks them (<see cref="MealCook"/>); back
    ///     in the room they lie on a second plate beside the food.
    ///  4. Eat: «Покорми меня!» — the child taps a food (or drags it to their face) and it jumps
    ///     into their mouth: a squash, crumbs, «ням-ням».
    ///  5. «Альхамдулиллях» out loud like 2, the child jumps for joy, next.
    /// No penalty anywhere; after 7 s without a touch the pointing hand shows what to do.
    /// </summary>
    [Serializable]
    public class MealStepView : LessonStepView
    {
        public Image background;
        public AspectRatioFitter backgroundFit;
        /// <summary>The child: drawn body, the child's own head (an AvatarView).</summary>
        public RectTransform child;
        /// <summary>«I'm hungry»: a thought cloud over the child with an empty plate in it.</summary>
        public RectTransform thought;
        public Image thoughtPlate;
        public Image plate;
        /// <summary>The baursaks' plate, beside the food plate, after the cooking.</summary>
        public Image plate2;
        /// <summary>Plates and food: hidden while the child cooks in the kitchen.</summary>
        public CanvasGroup room;
        /// <summary>Food lives in here (centre anchors), so it shares one coordinate space.</summary>
        public RectTransform table;
        public Image foodTemplate;
        public Button listen;
        public Button bismillah;
        public Image bismillahRing;
        public Button alhamdu;
        public Image alhamduRing;
        public MealCook cook = new();
        /// <summary>Box of one food on the cloth, design units.</summary>
        public float foodSize = 230f;
        public float spacing = 300f;
        /// <summary>The food on the cloth: its height from the plate's centre.</summary>
        public float rowY = 0f;
        /// <summary>The row's centre from the table's centre: off the child on the left.</summary>
        public float rowX = 0f;

        private enum Phase { Feed, Cook, Bismillah, Eat, Alhamdu, Done }

        private class Food
        {
            public string id;
            public RectTransform rt;
            public Vector2 home;
            public Vector2 slot;
            public bool onPlate;
            public bool eaten;
        }

        // On the plate side by side, small, so nothing hides another.
        private static readonly Vector2[] Slots = { new(-80f, 12f), new(80f, 12f), new(0f, 55f), new(0f, -30f) };
        private const float OnPlate = 0.6f;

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
        private bool _said;
        private float _childY;
        private LessonMic _mic;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            foodTemplate.gameObject.SetActive(false);
            listen.onClick.AddListener(SayPhase);
            bismillah.onClick.AddListener(() => { if (_phase == Phase.Bismillah) Said(); });
            alhamdu.onClick.AddListener(() => { if (_phase == Phase.Alhamdu) Said(); });
            cook.Bind(player, child);
        }

        public override void Begin(LessonStep step)
        {
            _step = (MealStep)step;
            Clear();
            _phase = Phase.Feed;
            _target = _errors = _placed = 0;
            _busy = _said = false;

            var scene = P.GameSprite(P.Game.scene);
            background.sprite = scene;
            background.enabled = scene != null;
            if (scene != null) backgroundFit.aspectRatio = scene.rect.width / scene.rect.height;
            plate.sprite = thoughtPlate.sprite = P.GameSprite("plate");
            plate.enabled = thoughtPlate.enabled = plate.sprite != null;
            plate2.sprite = plate.sprite;
            plate2.gameObject.SetActive(false);
            DOTween.Kill(room);
            room.alpha = 1f;
            room.blocksRaycasts = true;
            cook.Hide();
            foreach (var b in new[] { bismillah, alhamdu }) LessonPlayerScreen.SetShown(b, false);

            // The food on the cloth: what goes on the plate and a couple of others, mixed.
            var ids = new List<string>(_step.items);
            foreach (var o in _step.others) if (P.Item(o) != null && !ids.Contains(o)) ids.Add(o);
            for (int i = ids.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (ids[i], ids[j]) = (ids[j], ids[i]);
            }
            Canvas.ForceUpdateCanvases();
            var spots = Spots(ids.Count);
            for (int i = 0; i < ids.Count; i++) AddFood(ids[i], ids[i], i, spots[i]);

            // Hungry: a thought of an empty plate, a little wobble.
            DOTween.Kill(child);
            child.localScale = Vector3.one;
            child.localEulerAngles = Vector3.zero;
            _childY = child.anchoredPosition.y;
            child.DOShakeRotation(1.2f, new Vector3(0, 0, 5f), 8, 0, false).SetDelay(0.3f).SetId(child);
            DOTween.Kill(thought);
            thought.gameObject.SetActive(true);
            thought.localScale = Vector3.zero;
            thought.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetDelay(0.4f).SetId(thought);

            P.Say(P.PromptClip(GameVoice.MealPut), P.ArabicClip(Target));
            P.StepRoutine(Watch());
        }

        private string Target => _target < _step.items.Count ? _step.items[_target] : null;

        /// <summary>
        /// Places on the cloth beside the plate: between the child and the plate, and right of the
        /// plate, as many as fit on this screen — half each side when there is room.
        /// </summary>
        private List<Vector2> Spots(int n)
        {
            var centre = PlateCentre();
            float y = centre.y + rowY;
            float gap = plate.rectTransform.rect.width / 2f + foodSize * 0.6f;
            float leftEnd = ToTable(child, new Vector2(0.3f, 0f)).x + foodSize * 0.55f;
            float rightEnd = table.rect.width / 2f - foodSize * 0.55f - 20f;
            var left = new List<Vector2>();
            var right = new List<Vector2>();
            // A narrow screen (iPad) packs the food closer before it gives up and makes a second row.
            for (float step = spacing; step >= foodSize * 0.8f; step -= 10f)
            {
                left.Clear();
                right.Clear();
                for (float x = centre.x - gap; x >= leftEnd && left.Count < n; x -= step) left.Add(new Vector2(x, y));
                for (float x = centre.x + gap; x <= rightEnd && right.Count < n; x += step) right.Add(new Vector2(x, y));
                if (left.Count + right.Count >= n) break;
            }
            int fromLeft = Mathf.Min(left.Count, n / 2);
            int fromRight = Mathf.Min(right.Count, n - fromLeft);
            fromLeft = Mathf.Min(left.Count, n - fromRight);
            var spots = new List<Vector2>();
            for (int i = fromLeft - 1; i >= 0; i--) spots.Add(left[i]);
            for (int i = 0; i < fromRight; i++) spots.Add(right[i]);
            // Still short (a very narrow screen): a second row in front, beside the plate, not before it.
            for (int i = 0; spots.Count < n; i++)
                spots.Add(new Vector2(centre.x + (i % 2 == 0 ? 1 : -1) * (gap + (i / 2) * foodSize), y - foodSize * 1.1f));
            return spots;
        }

        private Food AddFood(string id, string art, int i, Vector2 home)
        {
            var img = UnityEngine.Object.Instantiate(foodTemplate, table);
            img.gameObject.SetActive(true);
            img.name = "Food_" + id;
            img.sprite = P.Picture(art);
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(foodSize, foodSize);
            rt.anchoredPosition = home;
            rt.localScale = Vector3.zero;
            rt.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetDelay(0.1f + i * 0.08f).SetId(P.TweenId);
            var food = new Food { id = id, rt = rt, home = home };
            var pad = img.GetComponent<TracePad>();
            pad.Down += e => OnDown(food, e);
            pad.Drag += e => OnDrag(food, e);
            pad.Up += e => OnUp(food, e);
            _foods.Add(food);
            return food;
        }

        // ─────────────────────────── finger ───────────────────────────

        private void OnDown(Food f, PointerEventData e)
        {
            _idle = 0;
            if (P.Paused || _busy) return;
            bool canTake = _phase == Phase.Feed ? !f.onPlate : _phase == Phase.Eat && f.onPlate && !f.eaten;
            if (!canTake) return;
            _drag = f;
            _downAt = e.position;
            _moved = false;
            DOTween.Kill(f.rt);
            f.rt.SetAsLastSibling();
            f.rt.DOScale(f.rt.localScale.x * 1.1f, 0.15f).SetId(P.TweenId);
        }

        private void OnDrag(Food f, PointerEventData e)
        {
            if (_drag != f) return;
            _idle = 0;
            if ((e.position - _downAt).sqrMagnitude > 30f * 30f) _moved = true;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(table, e.position, e.pressEventCamera, out var local)) return;
            f.rt.anchoredPosition = local - table.rect.center;
        }

        private void OnUp(Food f, PointerEventData e)
        {
            if (_drag != f) return;
            _drag = null;
            if (_phase == Phase.Eat)
            {
                // A tap: it jumps into the mouth. A drag counts where it is dropped.
                if (!_moved || RectTransformUtility.RectangleContainsScreenPoint(child, e.position, e.pressEventCamera))
                    P.StepRoutine(Eat(f));
                else BackToPlate(f);
                return;
            }
            bool onPlate = !_moved || RectTransformUtility.RectangleContainsScreenPoint(plate.rectTransform, e.position, e.pressEventCamera);
            if (!onPlate) { FlyHome(f); return; }
            if (f.id == Target) Place(f);
            else Wrong(f);
        }

        // ─────────────────────────── 1. Feed ───────────────────────────

        private void Place(Food f)
        {
            f.onPlate = true;
            LearnStore.Answer(P.ItemKey(f.id), LearnCheck.Recognise, _errors == 0);
            f.slot = PlateCentre() + Slots[Mathf.Min(_placed, Slots.Length - 1)];
            _placed++;
            if (_placed == 1)
            {
                // Food is coming: the empty-plate thought goes.
                DOTween.Kill(thought);
                thought.DOScale(0f, 0.3f).SetEase(Ease.InBack).SetId(thought);
            }
            DOTween.Kill(f.rt);
            f.rt.DOAnchorPos(f.slot, 0.35f).SetEase(Ease.OutBack).SetId(P.TweenId);
            f.rt.DOScale(OnPlate, 0.35f).SetId(P.TweenId).OnComplete(() => P.Burst(f.rt, 8, 220f));
            HopChild(30f);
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
            // Everything is on the plate: the rest of the food leaves the cloth.
            var centre = PlateCentre();
            for (int i = 0; i < _foods.Count; i++)
            {
                var f = _foods[i];
                if (f.onPlate) continue;
                float side = f.home.x < centre.x ? -1 : 1;
                f.rt.DOAnchorPos(f.home + new Vector2(side * 1400f, -200f), 0.6f).SetEase(Ease.InBack).SetDelay(i * 0.05f).SetId(P.TweenId);
            }
            yield return P.Wait(0.5f);
            if (P.Game.cook && cook.Ready(P)) P.StepRoutine(Cook());
            else StartPhrase(Phase.Bismillah);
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

        private void PointAtTarget()
        {
            foreach (var f in _foods)
                if (f.id == Target && !f.onPlate) { P.PointAt(f.rt); return; }
        }

        // ─────────────────────────── 2, 5. Say it ───────────────────────────

        private Button PhraseButton => _phase == Phase.Alhamdu ? alhamdu : bismillah;
        private Image PhraseRing => _phase == Phase.Alhamdu ? alhamduRing : bismillahRing;
        private string PhrasePrompt => _phase == Phase.Alhamdu ? GameVoice.MealAlhamdu : GameVoice.MealBismillah;

        private void StartPhrase(Phase phase)
        {
            _phase = phase;
            _said = false;
            PhraseRing.fillAmount = 0f;
            P.PopIn(PhraseButton);
            // A gentle pulse: «say me, or tap me».
            var prt = (RectTransform)PhraseButton.transform;
            DOTween.Kill(prt);
            prt.localScale = Vector3.one;
            prt.DOScale(1.04f, 0.7f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetDelay(0.4f).SetId(prt);
            P.StepRoutine(Listen());
        }

        /// <summary>The voice asks; the microphone ring fills while the child says it (two tries).</summary>
        private IEnumerator Listen()
        {
            var phase = _phase;
            yield return P.SayAndWait(P.PromptClip(PhrasePrompt));
            if (!LessonPermissions.UseMic) yield break; // a tap on the phrase does it
            _mic ??= new LessonMic();
            for (int attempt = 0; attempt < 2 && !_said && _phase == phase; attempt++)
            {
                MicAttempt? result = null;
                var run = _mic.Listen(() => P.Paused, r => result = r);
                while (!_said && run.MoveNext())
                {
                    PhraseRing.fillAmount = Mathf.Min(0.95f, PhraseRing.fillAmount + _mic.Level * Time.unscaledDeltaTime * 3f);
                    yield return run.Current;
                }
                if (_said || _phase != phase) { _mic.Stop(); yield break; }
                if (result == MicAttempt.Voice) { Said(); yield break; }
                if (result == MicAttempt.Failed) yield break;
                yield return P.SayAndWait(P.PromptClip(PhrasePrompt));
            }
        }

        /// <summary>Said (or tapped): the ring closes, the voice says it the right way, on to the next part.</summary>
        private void Said()
        {
            if (_said || _busy) return;
            _said = true;
            _idle = 0;
            _mic?.Stop();
            var phase = _phase;
            var button = PhraseButton;
            var rt = (RectTransform)button.transform;
            DOTween.Kill(rt);
            rt.localScale = Vector3.one;
            PhraseRing.DOFillAmount(1f, 0.25f).SetId(P.TweenId);
            rt.DOPunchScale(Vector3.one * 0.15f, 0.4f, 6).SetId(P.TweenId);
            P.Burst(rt, 12, 300f);
            HopChild(phase == Phase.Alhamdu ? 90f : 40f);
            if (phase == Phase.Alhamdu) P.Burst(child, 14, 420f);
            var clip = P.ArabicClip(phase == Phase.Alhamdu ? GameVoice.Alhamdulillah : GameVoice.Bismillah);
            P.StepRoutine(SayThen(clip, () =>
            {
                LessonPlayerScreen.SetShown(button, false);
                if (phase == Phase.Bismillah) { _phase = Phase.Eat; SayPhase(); return; }
                _phase = Phase.Done;
                Diagnostics.Analytics.Log("game_meal", ("game", P.Game.id), ("items", _step.items.Count));
                P.StepRoutine(P.NextAfter(0.8f));
            }));
        }

        // ─────────────────────────── 3. Baursaks ───────────────────────────

        private IEnumerator Cook()
        {
            _phase = Phase.Cook;
            _busy = true;
            room.blocksRaycasts = false;
            room.DOFade(0f, 0.4f).SetId(room);
            DOTween.Kill(thought);
            thought.DOScale(0f, 0.3f).SetEase(Ease.InBack).SetId(thought);
            yield return cook.Run(HopChild);

            // Back in the room: the baursaks on their own plate beside the food.
            var at = PlateCentre() + new Vector2(PlateGap(), 0f);
            var p2 = plate2.rectTransform;
            p2.gameObject.SetActive(true);
            p2.anchoredPosition = plate.rectTransform.anchoredPosition + new Vector2(PlateGap(), 0f);
            for (int i = 0; i < cook.Count; i++)
            {
                var f = AddFood("baursak", "baursak_sugar", i, at + MealCook.PlateSlot(i, plate.rectTransform.rect.width));
                f.onPlate = true;
                f.slot = f.home;
                DOTween.Kill(f.rt);
                f.rt.localScale = Vector3.one * OnPlate;
            }
            cook.Leave();
            room.DOFade(1f, 0.45f).SetId(room);
            yield return P.Wait(0.5f);
            room.blocksRaycasts = true;
            _busy = false;
            StartPhrase(Phase.Bismillah);
        }

        /// <summary>The baursak plate's distance from the food plate: on the right, inside the screen.</summary>
        private float PlateGap()
        {
            float w = plate.rectTransform.rect.width;
            float room = table.rect.width / 2f - w * 0.6f - PlateCentre().x;
            return Mathf.Min(w * 1.15f, room);
        }

        // ─────────────────────────── 4. Eat ───────────────────────────

        /// <summary>The food jumps into the child's mouth: a squash, crumbs, «ням-ням».</summary>
        private IEnumerator Eat(Food f)
        {
            _busy = true;
            f.eaten = true;
            DOTween.Kill(f.rt);
            var mouth = Mouth();
            f.rt.SetAsLastSibling();
            // Small at the mouth, so the face stays in sight.
            f.rt.DOJumpAnchorPos(mouth, 90f, 1, 0.4f).SetEase(Ease.InOutQuad).SetId(P.TweenId);
            f.rt.DOScale(0.35f, 0.4f).SetId(P.TweenId);
            yield return P.Wait(0.4f);
            f.rt.DOScale(0f, 0.15f).SetEase(Ease.InBack).SetId(P.TweenId);
            Munch();
            P.Say(P.PromptClip(GameVoice.MealYum));
            yield return P.Wait(0.5f);
            _busy = false;
            foreach (var o in _foods) if (o.onPlate && !o.eaten) yield break;
            // All eaten: thanks to Allah.
            yield return P.Wait(0.6f);
            StartPhrase(Phase.Alhamdu);
        }

        /// <summary>A happy chew: the child squashes twice, stars of crumbs.</summary>
        private void Munch()
        {
            DOTween.Kill(child);
            child.localEulerAngles = Vector3.zero;
            child.anchoredPosition = new Vector2(child.anchoredPosition.x, _childY);
            child.localScale = Vector3.one;
            DOTween.Sequence().SetId(child)
                .Append(child.DOScale(new Vector3(1.06f, 0.94f, 1f), 0.1f))
                .Append(child.DOScale(new Vector3(0.97f, 1.04f, 1f), 0.1f))
                .Append(child.DOScale(new Vector3(1.05f, 0.95f, 1f), 0.1f))
                .Append(child.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBack));
            // Crumbs fall from the mouth, down and aside: nothing covers the face.
            var at = Mouth() + new Vector2(0f, -20f);
            for (int i = 0; i < 7; i++)
            {
                var crumb = new GameObject("Crumb", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                crumb.sprite = cook.dotTemplate.sprite;
                crumb.raycastTarget = false;
                crumb.color = i % 2 == 0 ? new Color(0.88f, 0.66f, 0.38f) : new Color(0.96f, 0.82f, 0.55f);
                var rt = crumb.rectTransform;
                rt.SetParent(table, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = Vector2.one * UnityEngine.Random.Range(9f, 16f);
                rt.anchoredPosition = at;
                float side = (i - 3) * 22f + UnityEngine.Random.Range(-8f, 8f);
                var go = crumb.gameObject;
                DOTween.Sequence().SetId(P.TweenId)
                    .Append(rt.DOJumpAnchorPos(at + new Vector2(side, UnityEngine.Random.Range(-140f, -90f)), 30f, 1, 0.6f).SetEase(Ease.Linear))
                    .Insert(0.35f, crumb.DOFade(0f, 0.25f))
                    .OnComplete(() => UnityEngine.Object.Destroy(go));
            }
        }

        private void BackToPlate(Food f)
        {
            DOTween.Kill(f.rt);
            f.rt.DOAnchorPos(f.slot, 0.35f).SetEase(Ease.OutQuad).SetId(P.TweenId);
            f.rt.DOScale(OnPlate, 0.25f).SetId(P.TweenId);
        }

        // ─────────────────────────── helpers ───────────────────────────

        private Vector2 PlateCentre() => ToTable(plate.rectTransform, Vector2.zero);

        /// <summary>The child's mouth: a little below the middle of the head (the upper body without one).</summary>
        private Vector2 Mouth()
        {
            var view = child.GetComponent<AvatarView>();
            var head = view != null && view.HeadImage != null && view.HeadImage.isActiveAndEnabled ? view.HeadImage.rectTransform : null;
            return head != null ? ToTable(head, new Vector2(0f, -0.34f)) : ToTable(child, new Vector2(0f, 0.25f));
        }

        /// <summary>A point of <paramref name="rt"/> (offset in parts of its size from its centre) in the table's anchored space.</summary>
        private Vector2 ToTable(RectTransform rt, Vector2 offset)
        {
            var r = rt.rect;
            var world = rt.TransformPoint(r.center + new Vector2(r.width * offset.x, r.height * offset.y));
            return (Vector2)table.InverseTransformPoint(world) - table.rect.center;
        }

        /// <summary>The child hops (from where they stand, even mid-hop).</summary>
        private void HopChild(float height)
        {
            DOTween.Kill(child);
            child.localScale = Vector3.one;
            child.localEulerAngles = Vector3.zero;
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

        private void SayPhase()
        {
            switch (_phase)
            {
                case Phase.Feed: if (Target != null) P.Say(P.PromptClip(GameVoice.MealPut), P.ArabicClip(Target)); break;
                case Phase.Bismillah: P.Say(P.PromptClip(GameVoice.MealBismillah)); break;
                case Phase.Cook: cook.SayPrompt(); break;
                case Phase.Eat: P.Say(P.PromptClip(GameVoice.MealEat)); break;
                case Phase.Alhamdu: P.Say(P.PromptClip(GameVoice.MealAlhamdu)); break;
            }
        }

        /// <summary>Seven seconds without a touch: the pointing hand shows what to do.</summary>
        private IEnumerator Watch()
        {
            _idle = 0;
            while (_phase != Phase.Done)
            {
                if (!P.Paused && !_busy && _drag == null && _phase != Phase.Cook) _idle += Time.unscaledDeltaTime;
                if (_idle > 7f)
                {
                    _idle = 0;
                    switch (_phase)
                    {
                        case Phase.Feed: PointAtTarget(); SayPhase(); break;
                        case Phase.Bismillah: P.PointAt((RectTransform)bismillah.transform); break;
                        case Phase.Eat:
                            foreach (var f in _foods) if (f.onPlate && !f.eaten) { P.PointAt(f.rt); break; }
                            SayPhase();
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
            if (table != null)
                for (int i = table.childCount - 1; i >= 0; i--)
                    if (table.GetChild(i).name == "Crumb") UnityEngine.Object.Destroy(table.GetChild(i).gameObject);
            _drag = null;
        }

        public override void End()
        {
            _phase = Phase.Done;
            _mic?.Dispose();
            _mic = null;
            if (child != null) DOTween.Kill(child);
            if (thought != null) DOTween.Kill(thought);
            if (room != null) DOTween.Kill(room);
            cook.End();
            foreach (var b in new[] { bismillah, alhamdu }) if (b != null) DOTween.Kill(b.transform);
            Clear();
        }
    }
}
