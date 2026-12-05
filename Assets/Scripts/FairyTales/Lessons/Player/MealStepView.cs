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
    ///  2. «Бисмиллях» out loud: the phrase in Arabic with a microphone ring that fills while
    ///     the child speaks; then the voice says it right. No microphone — a tap on the phrase.
    ///  3. The right hand: the child's own two palms rise from below; the right one waves, the
    ///     left one shyly wobbles. The right hand stays and feeds.
    ///  4. Eat: the child carries food from the plate to their own mouth (drag, or a tap and the
    ///     hand does it): «ням-ням», crumbs, three bites a food.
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
        /// <summary>Food and hands live in here (centre anchors), so they share one coordinate space.</summary>
        public RectTransform table;
        public Image foodTemplate;
        public Button listen;
        public Button bismillah;
        public Image bismillahRing;
        public Button alhamdu;
        public Image alhamduRing;
        /// <summary>The child's palms (art/hand_left, hand_right), rising from below.</summary>
        public Button leftHand;
        public Button rightHand;
        /// <summary>Box of one food on the cloth, design units.</summary>
        public float foodSize = 230f;
        public float spacing = 300f;
        /// <summary>The food on the cloth: its height from the plate's centre.</summary>
        public float rowY = 0f;
        /// <summary>The row's centre from the table's centre: off the child on the left.</summary>
        public float rowX = 0f;

        private enum Phase { Feed, Bismillah, Hand, Eat, Alhamdu, Done }

        private class Food
        {
            public string id;
            public RectTransform rt;
            public Vector2 home;
            public Vector2 slot;
            public bool onPlate;
            public int bites;
        }

        // On the plate side by side, small, so nothing hides another.
        private static readonly Vector2[] Slots = { new(-80f, 12f), new(80f, 12f), new(0f, 55f), new(0f, -30f) };
        private const float OnPlate = 0.6f;
        private const int Bites = 3;
        /// <summary>Where the hand holds a food from: below and to the right of it.</summary>
        private static readonly Vector2 HoldOffset = new(45f, -80f);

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
        private Vector2 _leftHome, _rightHome;
        private LessonMic _mic;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            foodTemplate.gameObject.SetActive(false);
            listen.onClick.AddListener(SayPhase);
            bismillah.onClick.AddListener(() => { if (_phase == Phase.Bismillah) Said(); });
            alhamdu.onClick.AddListener(() => { if (_phase == Phase.Alhamdu) Said(); });
            rightHand.onClick.AddListener(() => OnHand(true));
            leftHand.onClick.AddListener(() => OnHand(false));
            _leftHome = ((RectTransform)leftHand.transform).anchoredPosition;
            _rightHome = ((RectTransform)rightHand.transform).anchoredPosition;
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
            leftHand.image.sprite = P.GameSprite("hand_left");
            rightHand.image.sprite = P.GameSprite("hand_right");
            foreach (var b in new[] { bismillah, alhamdu }) LessonPlayerScreen.SetShown(b, false);
            foreach (var h in new[] { leftHand, rightHand }) h.gameObject.SetActive(false);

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
            for (int i = 0; i < ids.Count; i++) AddFood(ids[i], i, spots[i]);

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
        private RectTransform HandRt => (RectTransform)rightHand.transform;
        private Vector2 HandRest => PlateCentre() + new Vector2(270f, -60f);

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
                spots.Add(new Vector2(centre.x + (i % 2 == 0 ? 1 : -1) * (gap + (i / 2) * foodSize), y - foodSize * 0.9f));
            return spots;
        }

        private void AddFood(string id, int i, Vector2 home)
        {
            var img = UnityEngine.Object.Instantiate(foodTemplate, table);
            img.gameObject.SetActive(true);
            img.name = "Food_" + id;
            img.sprite = P.Picture(id);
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
        }

        // ─────────────────────────── finger ───────────────────────────

        private void OnDown(Food f, PointerEventData e)
        {
            _idle = 0;
            if (P.Paused || _busy) return;
            bool canTake = _phase == Phase.Feed ? !f.onPlate : _phase == Phase.Eat && f.onPlate && f.bites < Bites;
            if (!canTake) return;
            _drag = f;
            _downAt = e.position;
            _moved = false;
            DOTween.Kill(f.rt);
            f.rt.SetAsLastSibling();
            f.rt.DOScale(f.rt.localScale.x * 1.1f, 0.15f).SetId(P.TweenId);
            if (_phase == Phase.Eat)
            {
                // The hand goes under the food it holds.
                DOTween.Kill(HandRt);
                HandRt.SetSiblingIndex(f.rt.GetSiblingIndex());
            }
        }

        private void OnDrag(Food f, PointerEventData e)
        {
            if (_drag != f) return;
            _idle = 0;
            if ((e.position - _downAt).sqrMagnitude > 30f * 30f) _moved = true;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(table, e.position, e.pressEventCamera, out var local)) return;
            f.rt.anchoredPosition = local - table.rect.center;
            if (_phase == Phase.Eat) HandRt.anchoredPosition = f.rt.anchoredPosition + HoldOffset;
        }

        private void OnUp(Food f, PointerEventData e)
        {
            if (_drag != f) return;
            _drag = null;
            if (_phase == Phase.Eat)
            {
                // A tap: the hand takes it to the mouth. A drag counts where it is dropped.
                if (!_moved || RectTransformUtility.RectangleContainsScreenPoint(child, e.position, e.pressEventCamera))
                    P.StepRoutine(Feed(f, !_moved));
                else { BackToPlate(f); RestHand(); }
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
            StartPhrase(Phase.Bismillah);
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
                if (phase == Phase.Bismillah) { ShowHands(); return; }
                _phase = Phase.Done;
                Diagnostics.Analytics.Log("game_meal", ("game", P.Game.id), ("items", _step.items.Count));
                P.StepRoutine(P.NextAfter(0.8f));
            }));
        }

        // ─────────────────────────── 3. The right hand ───────────────────────────

        private void ShowHands()
        {
            _phase = Phase.Hand;
            foreach (var (b, home, delay) in new[] { (leftHand, _leftHome, 0f), (rightHand, _rightHome, 0.12f) })
            {
                var rt = (RectTransform)b.transform;
                DOTween.Kill(rt);
                b.gameObject.SetActive(true);
                b.image.raycastTarget = true;
                rt.SetAsLastSibling();
                rt.localScale = Vector3.one;
                rt.localEulerAngles = Vector3.zero;
                rt.anchoredPosition = home + new Vector2(0, -700f);
                rt.DOAnchorPos(home, 0.6f).SetEase(Ease.OutBack).SetDelay(delay).SetId(rt)
                    .OnComplete(() =>
                    {
                        // A gentle «here I am» sway while waiting.
                        rt.localEulerAngles = new Vector3(0, 0, -4f);
                        rt.DOLocalRotate(new Vector3(0, 0, 4f), 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(rt);
                    });
            }
            SayPhase();
        }

        private void OnHand(bool right)
        {
            if (_phase != Phase.Hand || _busy) return;
            _idle = 0;
            var rt = (RectTransform)(right ? rightHand : leftHand).transform;
            DOTween.Kill(rt);
            rt.localEulerAngles = Vector3.zero;
            if (!right)
            {
                // Shy: ducks a little, wobbles, comes back.
                DOTween.Sequence().SetId(rt)
                    .Append(rt.DOScale(0.88f, 0.15f))
                    .Append(rt.DOShakeRotation(0.5f, new Vector3(0, 0, 14f), 10, 0))
                    .Append(rt.DOScale(1f, 0.2f).SetEase(Ease.OutBack));
                P.Say(P.PromptClip(GameVoice.MealLeft));
                return;
            }
            // The right hand waves «it's me!», the left one goes.
            P.Burst(rt, 10, 240f);
            DOTween.Sequence().SetId(rt)
                .Append(rt.DOScale(1.15f, 0.2f).SetEase(Ease.OutBack))
                .Append(rt.DOLocalRotate(new Vector3(0, 0, -18f), 0.14f))
                .Append(rt.DOLocalRotate(new Vector3(0, 0, 18f), 0.14f))
                .Append(rt.DOLocalRotate(new Vector3(0, 0, -18f), 0.14f))
                .Append(rt.DOLocalRotate(new Vector3(0, 0, 18f), 0.14f))
                .Append(rt.DOLocalRotate(Vector3.zero, 0.12f));
            var left = (RectTransform)leftHand.transform;
            DOTween.Kill(left);
            left.DOAnchorPos(_leftHome + new Vector2(0, -700f), 0.5f).SetEase(Ease.InBack).SetDelay(0.7f).SetId(left);
            P.StepRoutine(SayThen(P.NextPraise().clip, () =>
            {
                leftHand.gameObject.SetActive(false);
                // The right hand stays by the plate: it is the one that feeds.
                rightHand.image.raycastTarget = false;
                _phase = Phase.Eat;
                RestHand();
                SayPhase();
            }));
        }

        // ─────────────────────────── 4. Eat ───────────────────────────

        private void RestHand()
        {
            DOTween.Kill(HandRt);
            HandRt.DOAnchorPos(HandRest, 0.4f).SetEase(Ease.OutQuad).SetId(HandRt);
            HandRt.DOScale(0.42f, 0.4f).SetId(HandRt);
            HandRt.DOLocalRotate(Vector3.zero, 0.3f).SetId(HandRt);
        }

        /// <summary>The food goes to the mouth with the hand, a bite, the rest back on the plate.</summary>
        private IEnumerator Feed(Food f, bool carry)
        {
            _busy = true;
            DOTween.Kill(f.rt);
            DOTween.Kill(HandRt);
            HandRt.SetSiblingIndex(f.rt.GetSiblingIndex());
            var mouth = Mouth();
            if (carry)
            {
                // The hand reaches for the food first.
                HandRt.DOAnchorPos(f.rt.anchoredPosition + HoldOffset, 0.25f).SetEase(Ease.OutQuad).SetId(HandRt);
                HandRt.DOScale(0.42f, 0.25f).SetId(HandRt);
                yield return P.Wait(0.25f);
            }
            // Small at the mouth, so the face stays in sight.
            f.rt.DOAnchorPos(mouth, 0.35f).SetEase(Ease.InOutQuad).SetId(P.TweenId);
            f.rt.DOScale(0.4f * (1f - f.bites * 0.25f), 0.35f).SetId(P.TweenId);
            // The hand stays below the chin, the food just at the mouth.
            HandRt.DOScale(0.32f, 0.35f).SetId(HandRt);
            HandRt.DOAnchorPos(mouth + new Vector2(25f, -85f), 0.35f).SetEase(Ease.InOutQuad).SetId(HandRt);
            yield return P.Wait(0.35f);

            f.bites++;
            HopChild(28f);
            P.Say(P.PromptClip(GameVoice.MealYum));
            if (f.bites < Bites)
            {
                f.rt.DOPunchScale(Vector3.one * -0.1f, 0.2f, 6).SetId(P.TweenId);
                yield return P.Wait(0.25f);
                BackToPlate(f);
            }
            else f.rt.DOScale(0f, 0.25f).SetEase(Ease.InBack).SetId(P.TweenId);
            RestHand();
            yield return P.Wait(0.4f);
            _busy = false;
            foreach (var o in _foods) if (o.onPlate && o.bites < Bites) yield break;
            // All eaten: thanks to Allah.
            yield return P.Wait(0.5f);
            DOTween.Kill(HandRt);
            HandRt.DOAnchorPos(_rightHome + new Vector2(0, -700f), 0.5f).SetEase(Ease.InBack).SetId(HandRt);
            StartPhrase(Phase.Alhamdu);
        }

        private void BackToPlate(Food f)
        {
            DOTween.Kill(f.rt);
            f.rt.DOAnchorPos(f.slot, 0.35f).SetEase(Ease.OutQuad).SetId(P.TweenId);
            f.rt.DOScale(OnPlate * (1f - f.bites * 0.25f), 0.25f).SetId(P.TweenId);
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
                case Phase.Hand: P.Say(P.PromptClip(GameVoice.MealRight)); break;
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
                if (!P.Paused && !_busy && _drag == null) _idle += Time.unscaledDeltaTime;
                if (_idle > 7f)
                {
                    _idle = 0;
                    switch (_phase)
                    {
                        case Phase.Feed: PointAtTarget(); SayPhase(); break;
                        case Phase.Bismillah: P.PointAt((RectTransform)bismillah.transform); break;
                        case Phase.Hand: P.PointAt(HandRt); SayPhase(); break;
                        case Phase.Eat:
                            foreach (var f in _foods) if (f.onPlate && f.bites < Bites) { P.PointAt(f.rt); break; }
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
            _drag = null;
        }

        public override void End()
        {
            _phase = Phase.Done;
            _mic?.Dispose();
            _mic = null;
            if (child != null) DOTween.Kill(child);
            if (thought != null) DOTween.Kill(thought);
            foreach (var h in new[] { leftHand, rightHand }) if (h != null) DOTween.Kill(h.transform);
            foreach (var b in new[] { bismillah, alhamdu }) if (b != null) DOTween.Kill(b.transform);
            Clear();
        }
    }
}
