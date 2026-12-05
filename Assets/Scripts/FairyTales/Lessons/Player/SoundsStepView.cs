using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using FairyTales.Lessons.Learn;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons
{
    // ─────────────────────────── «Звуки животных»: прятки, хор ───────────────────────────

    /// <summary>
    /// The animal game's two steps (game 5), in the steppe by the yurt.
    ///
    /// <b>Hide</b> (<see cref="HideStep"/>, in a word block) — «Кто там прячется?»: three haystacks,
    /// the word's animal behind one, two other animals behind the others.
    ///  1. One stack shakes and the animal's voice comes out of it; a tap and the animal jumps out:
    ///     «Нашёл! Это китта».
    ///  2. «Смотри!» — it hides again, the stacks swap places, and «Где китта?» with its voice:
    ///     the child follows the stack (or listens to the shake after a while).
    /// A wrong stack: its animal peeks out with its own voice and hides again. No penalty; two
    /// misses or 7 s without a touch and the right stack shakes, then the hand points.
    ///
    /// <b>Chorus</b> (<see cref="ChorusStep"/>, the closing check): the animals stand on the path.
    /// «Где китта?» by the Arabic word (ступень 2), the right one hops and answers with its voice;
    /// at the end all of them sing in turn, «Всё живое прославляет Аллаха».
    ///
    /// Everything is placed on <see cref="stage"/> from its centre (pivots at the stickers' feet)
    /// and sized from its height, so a long phone and an iPad get the same scene.
    /// </summary>
    [Serializable]
    public class SoundsStepView : LessonStepView
    {
        public Image background;
        public AspectRatioFitter backgroundFit;
        /// <summary>Animals and stacks live here (centre anchors, pivots at their feet).</summary>
        public RectTransform stage;
        public Button animalTemplate;
        public Button hayTemplate;
        public Button listen;
        /// <summary>Sparkles of a find (a four-point star, no face), in their own layer above the animals.</summary>
        public RectTransform fx;
        public Image sparkleTemplate;

        /// <summary>The haystack's height as a part of the stage's height.</summary>
        public float hayHeight = 0.36f;
        /// <summary>A cow's height in the chorus row, as a part of the stage's height.</summary>
        public float rowHeight = 0.34f;
        /// <summary>Where the feet stand, from the stage's bottom (part of its height).</summary>
        public float ground = 0.08f;

        private const string HayArt = "hay";

        private class Spot
        {
            public string item;
            public RectTransform hay;
            public Button hayButton;
            public RectTransform animal;
            public Image animalImage;
            public bool shown;
        }

        private HideStep _hide;
        private ChorusStep _chorus;
        private readonly List<Spot> _spots = new();
        private readonly List<(Button button, string item)> _row = new();
        private AudioSource _sfx;
        private int _round;
        private int _asked;
        private int _errors;
        private int _idleHints;
        private float _idle;
        private bool _busy;
        private bool _done;
        private float _hayH, _hayW, _baseY, _spacing;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            animalTemplate.gameObject.SetActive(false);
            sparkleTemplate.gameObject.SetActive(false);
            hayTemplate.gameObject.SetActive(false);
            listen.onClick.AddListener(Repeat);
            // The chorus sings over itself: its own source, so the voices overlap.
            _sfx = root.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
        }

        public override void Begin(LessonStep step)
        {
            Clear();
            _hide = step as HideStep;
            _chorus = step as ChorusStep;
            _round = _asked = _errors = _idleHints = 0;
            _busy = _done = false;
            _idle = 0;

            var scene = P.GameSprite(P.Game.scene);
            background.sprite = scene;
            background.enabled = scene != null;
            if (scene != null) backgroundFit.aspectRatio = scene.rect.width / scene.rect.height;
            Canvas.ForceUpdateCanvases();

            var size = stage.rect.size;
            _baseY = -size.y / 2 + size.y * ground;
            if (_hide != null) BeginHide(size);
            else BeginChorus(size);
            P.StepRoutine(WatchIdle());
        }

        private string Sound(string item) => P.Game == null ? null : $"{P.Game.Folder}/sound/{item}";

        // ─────────────────────────── Hide ───────────────────────────

        private void BeginHide(Vector2 size)
        {
            var hayArt = P.GameSprite(HayArt);
            float aspect = hayArt != null ? hayArt.rect.width / hayArt.rect.height : 1.47f;
            // Three stacks side by side with a little air between them, on any screen.
            _hayH = Mathf.Min(size.y * hayHeight, size.x * 0.88f / 3f / aspect / 1.06f);
            _hayW = _hayH * aspect;
            _spacing = Mathf.Min(size.x * 0.3f, _hayW * 1.3f);

            var items = new List<string> { _hide.item };
            foreach (var o in _hide.others) if (P.Item(o) != null && items.Count < 3) items.Add(o);
            while (items.Count < 3) items.Add(null); // an empty stack only rustles
            Shuffle(items);

            for (int i = 0; i < 3; i++)
            {
                var s = new Spot { item = items[i] };
                float x = (i - 1) * _spacing;
                if (s.item != null)
                {
                    var a = UnityEngine.Object.Instantiate(animalTemplate, stage);
                    a.gameObject.SetActive(true);
                    a.name = s.item;
                    s.animal = (RectTransform)a.transform;
                    s.animalImage = a.GetComponent<Image>();
                    s.animalImage.sprite = P.Picture(s.item);
                    s.animalImage.raycastTarget = false;
                    Size(s.animal, s.animalImage.sprite, AnimalHeight(s.item, _hayH));
                    Hidden(s, x);
                }
                var h = UnityEngine.Object.Instantiate(hayTemplate, stage);
                h.gameObject.SetActive(true);
                h.name = "Hay" + (i + 1);
                s.hay = (RectTransform)h.transform;
                s.hayButton = h;
                h.GetComponent<Image>().sprite = hayArt;
                Size(s.hay, hayArt, _hayH);
                s.hay.anchoredPosition = new Vector2(x, _baseY);
                // Every other stack mirrored: three stacks, not one copied.
                if (i == 1) s.hay.localScale = new Vector3(-1, 1, 1);
                var spot = s;
                h.onClick.AddListener(() => OnStack(spot));
                _spots.Add(s);
            }
            Order();
            // The stacks drop in one by one.
            for (int i = 0; i < _spots.Count; i++)
            {
                var hay = _spots[i].hay;
                var flip = hay.localScale;
                hay.localScale = new Vector3(flip.x * 0.2f, 0.2f, 1);
                hay.DOScale(flip, 0.45f).SetEase(Ease.OutBack).SetDelay(0.1f + i * 0.12f).SetId(P.TweenId);
            }
            P.StepRoutine(Round1());
        }

        /// <summary>The animal's height next to a stack: a cow is a little taller than it.</summary>
        private float AnimalHeight(string item, float unit)
        {
            var it = P.Item(item);
            return unit * Mathf.Clamp(it != null ? it.size : 1f, 0.45f, 1.3f);
        }

        private static void Size(RectTransform rt, Sprite sprite, float height)
        {
            float aspect = sprite != null ? sprite.rect.width / sprite.rect.height : 1f;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(height * aspect, height);
        }

        /// <summary>Behind its stack, out of sight.</summary>
        private void Hidden(Spot s, float x)
        {
            s.shown = false;
            s.animal.anchoredPosition = new Vector2(x, _baseY + _hayH * 0.1f);
            s.animal.localScale = Vector3.one;
            s.animal.localEulerAngles = Vector3.zero;
            s.animalImage.color = new Color(1, 1, 1, 0);
        }

        /// <summary>Animals behind the stacks, an animal that is out in front of them.</summary>
        private void Order()
        {
            foreach (var s in _spots) if (s.animal != null && !s.shown) s.animal.SetAsLastSibling();
            foreach (var s in _spots) s.hay.SetAsLastSibling();
            foreach (var s in _spots) if (s.animal != null && s.shown) s.animal.SetAsLastSibling();
            fx.SetAsLastSibling();
        }

        private Spot Target => _spots.Find(s => s.item == _hide.item);

        private IEnumerator Round1()
        {
            _busy = true;
            yield return P.Wait(0.7f);
            yield return P.SayAndWait(P.PromptClip(GameVoice.HideListen));
            _busy = false;
            yield return Call(true);
        }

        /// <summary>The animal calls from its stack; <paramref name="shake"/> — the stack shakes with it.</summary>
        private IEnumerator Call(bool shake)
        {
            var t = Target;
            if (t == null) yield break;
            if (shake) Rustle(t.hay, 1.6f);
            yield return P.SayAndWait(Sound(t.item));
        }

        private void Rustle(RectTransform hay, float time)
        {
            DOTween.Kill(hay);
            var flip = new Vector3(Mathf.Sign(hay.localScale.x), 1, 1);
            hay.localScale = flip;
            hay.localEulerAngles = Vector3.zero;
            int n = Mathf.RoundToInt(time / 0.16f);
            var seq = DOTween.Sequence().SetId(P.TweenId).SetTarget(hay);
            for (int i = 0; i < n; i++)
                seq.Append(hay.DOLocalRotate(new Vector3(0, 0, i % 2 == 0 ? 4f : -4f), 0.08f).SetEase(Ease.InOutSine))
                    .Join(hay.DOScale(new Vector3(flip.x * 1.04f, 0.96f, 1), 0.08f));
            seq.Append(hay.DOLocalRotate(Vector3.zero, 0.08f)).Join(hay.DOScale(flip, 0.12f));
        }

        private void OnStack(Spot s)
        {
            if (_done || _busy || P.Paused || _hide == null) return;
            _idle = 0;
            if (s.item == _hide.item) { Found(s); return; }

            _errors++;
            P.StepRoutine(Peek(s));
        }

        /// <summary>A wrong stack: its animal looks out with its own voice and hides again.</summary>
        private IEnumerator Peek(Spot s)
        {
            _busy = true;
            Rustle(s.hay, 0.5f);
            if (s.animal != null)
            {
                var x = s.hay.anchoredPosition.x;
                float h = s.animal.rect.height;
                s.animalImage.DOFade(1f, 0.12f).SetId(P.TweenId);
                s.animal.DOAnchorPosY(_baseY + _hayH * 0.9f - h * 0.55f, 0.3f).SetEase(Ease.OutBack).SetId(P.TweenId);
                yield return P.SayAndWait(Sound(s.item));
                s.animal.DOAnchorPosY(_baseY + _hayH * 0.1f, 0.25f).SetEase(Ease.InBack).SetId(P.TweenId);
                s.animalImage.DOFade(0f, 0.15f).SetDelay(0.12f).SetId(P.TweenId);
                yield return P.Wait(0.3f);
                Hidden(s, x);
            }
            else yield return P.Wait(0.5f);
            _busy = false;
            // «Попробуй ещё» and the right one calls again; after two misses its stack shakes.
            yield return P.SayAndWait(P.PromptClip("try"));
            yield return Call(_round == 0 || _errors >= 2);
            if (_errors >= 2) P.PointAt(Target.hay);
        }

        private void Found(Spot s)
        {
            _busy = true;
            P.StepRoutine(_round == 0 ? FoundFirst(s) : FoundAgain(s));
        }

        /// <summary>Out from behind the stack in a jump, to stand in front of it.</summary>
        private void JumpOut(Spot s, float delay = 0f)
        {
            DOTween.Kill(s.animal);
            s.shown = true;
            Order();
            var x = s.hay.anchoredPosition.x;
            s.animalImage.DOFade(1f, 0.1f).SetDelay(delay).SetId(P.TweenId);
            Jump(s.animal, new Vector2(x + _hayW * 0.12f, _baseY - _hayH * 0.08f), _hayH * 0.9f, 0.6f, delay)
                .OnComplete(() =>
                {
                    Moves.Hop(s.animal, P.TweenId, 30f);
                    Moves.Sway(s.animal, P.TweenId, 2.5f, 1.5f);
                });
        }

        /// <summary>
        /// A jump in absolute positions: DOJumpAnchorPos moves y relatively and, started after a
        /// delay, lands far off screen (game 5, 2026-12-05).
        /// </summary>
        private Sequence Jump(RectTransform rt, Vector2 end, float height, float time, float delay = 0f)
        {
            var seq = DOTween.Sequence().SetId(P.TweenId).SetTarget(rt);
            seq.AppendInterval(delay);
            seq.AppendCallback(() =>
            {
                var start = rt.anchoredPosition;
                float peak = Mathf.Max(start.y, end.y) + height;
                DOTween.Sequence().SetId(P.TweenId).SetTarget(rt)
                    .Append(rt.DOAnchorPosX(end.x, time).SetEase(Ease.Linear))
                    .Join(rt.DOAnchorPosY(peak, time / 2).SetEase(Ease.OutQuad))
                    .Insert(time / 2, rt.DOAnchorPosY(end.y, time / 2).SetEase(Ease.InQuad));
            });
            seq.AppendInterval(time);
            return seq;
        }

        private IEnumerator FoundFirst(Spot s)
        {
            JumpOut(s);
            yield return P.Wait(0.6f);
            Twinkle(s.animal, 8);
            yield return P.SayAndWait(P.PromptClip(GameVoice.HideFound), P.ArabicClip(s.item));
            yield return P.Wait(0.5f);

            // Round 2: it hides again, the stacks swap places — follow it.
            _round = 1;
            _errors = 0;
            _idleHints = 0;
            yield return P.SayAndWait(P.PromptClip(GameVoice.HideWatch));
            DOTween.Kill(s.animal);
            s.animal.localEulerAngles = Vector3.zero;
            var x = s.hay.anchoredPosition.x;
            Jump(s.animal, new Vector2(x, _baseY + _hayH * 0.1f), _hayH * 0.7f, 0.5f);
            yield return P.Wait(0.3f);
            s.shown = false;
            Order();
            yield return P.Wait(0.35f);
            Hidden(s, x);
            yield return P.Wait(0.3f);

            // Two or three swaps, never ending where it started.
            int start = _spots.IndexOf(s), swaps = UnityEngine.Random.Range(2, 4);
            for (int k = 0; k < swaps || _spots.IndexOf(s) == start; k++)
            {
                int a = UnityEngine.Random.Range(0, 3), b = (a + UnityEngine.Random.Range(1, 3)) % 3;
                yield return Swap(a, b);
            }
            _busy = false;
            _idle = 0;
            yield return P.SayAndWait(P.PromptClip(GameVoice.Where), P.ArabicClip(_hide.item));
            yield return Call(false);
        }

        /// <summary>Two stacks change places, one over the other's head; their animals go with them.</summary>
        private IEnumerator Swap(int a, int b)
        {
            var sa = _spots[a];
            var sb = _spots[b];
            float xa = sa.hay.anchoredPosition.x, xb = sb.hay.anchoredPosition.x;
            const float t = 0.55f;
            Jump(sa.hay, new Vector2(xb, _baseY), _hayH * 0.35f, t);
            sb.hay.DOAnchorPosX(xa, t).SetEase(Ease.InOutSine).SetId(P.TweenId);
            sa.hay.SetAsLastSibling();
            if (sa.animal != null) sa.animal.anchoredPosition = new Vector2(xb, sa.animal.anchoredPosition.y);
            if (sb.animal != null) sb.animal.anchoredPosition = new Vector2(xa, sb.animal.anchoredPosition.y);
            (_spots[a], _spots[b]) = (_spots[b], _spots[a]);
            yield return P.Wait(t + 0.12f);
        }

        private IEnumerator FoundAgain(Spot s)
        {
            _done = true;
            Diagnostics.Analytics.Log("game_hide", ("game", P.Game.id), ("item", _hide.item), ("errors", _errors));
            JumpOut(s);
            // The others come out too: everyone was hiding.
            foreach (var o in _spots) if (o != s && o.animal != null) JumpOut(o, 0.35f);
            yield return P.Wait(0.6f);
            Twinkle(s.animal, 12);
            yield return P.SayAndWait(P.NextPraise().clip, P.ArabicClip(s.item));
            yield return P.Wait(0.6f);
            P.Next();
        }

        // ─────────────────────────── Chorus ───────────────────────────

        private void BeginChorus(Vector2 size)
        {
            var ids = new List<string>(_chorus.items);
            foreach (var o in _chorus.others) if (P.Item(o) != null && !ids.Contains(o)) ids.Add(o);
            Shuffle(ids);

            // A row on the path, as big as fits: tall animals shrink the row on a narrow screen.
            float unit = size.y * rowHeight;
            float Width(float u)
            {
                float w = 0;
                foreach (var id in ids)
                {
                    var sp = P.Picture(id);
                    float aspect = sp != null ? sp.rect.width / sp.rect.height : 1f;
                    w += AnimalHeight(id, u) * aspect;
                }
                return w;
            }
            float free = size.x * 0.9f;
            float gap = size.x * 0.03f;
            float total = Width(unit) + gap * (ids.Count - 1);
            if (total > free) unit *= (free - gap * (ids.Count - 1)) / Width(unit);
            total = Width(unit) + gap * (ids.Count - 1);

            float x = -total / 2;
            for (int i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                var b = UnityEngine.Object.Instantiate(animalTemplate, stage);
                b.gameObject.SetActive(true);
                b.name = id;
                var rt = (RectTransform)b.transform;
                var img = b.GetComponent<Image>();
                img.sprite = P.Picture(id);
                img.raycastTarget = true;
                img.color = Color.white;
                Size(rt, img.sprite, AnimalHeight(id, unit));
                float w = rt.sizeDelta.x;
                rt.anchoredPosition = new Vector2(x + w / 2, _baseY);
                x += w + gap;
                rt.localScale = Vector3.zero;
                rt.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetDelay(0.1f + i * 0.12f).SetId(P.TweenId)
                    .OnComplete(() => Moves.Sway(rt, P.TweenId, 2.5f, 1.4f + UnityEngine.Random.value * 0.5f));
                b.onClick.AddListener(() => OnAnimal(b, id));
                _row.Add((b, id));
            }
            P.StepRoutine(Ask(0.8f));
        }

        private string Asked => _chorus != null && _asked < _chorus.items.Count ? _chorus.items[_asked] : null;

        private IEnumerator Ask(float delay)
        {
            _busy = true;
            yield return P.Wait(delay);
            _busy = false;
            _idle = 0;
            yield return P.SayAndWait(P.PromptClip(GameVoice.Where), P.ArabicClip(Asked));
        }

        private void OnAnimal(Button b, string id)
        {
            if (_done || _busy || P.Paused || _chorus == null || Asked == null) return;
            _idle = 0;
            var rt = (RectTransform)b.transform;
            if (id != Asked)
            {
                _errors++;
                Moves.Shake(rt, P.TweenId);
                P.Say(P.PromptClip("try"), P.ArabicClip(Asked));
                if (_errors >= 2) PointAtAsked();
                return;
            }
            _busy = true;
            LearnStore.Answer(P.ItemKey(id), LearnCheck.Recognise, _errors == 0);
            P.StepRoutine(Answered(rt, id));
        }

        private IEnumerator Answered(RectTransform rt, string id)
        {
            DOTween.Kill(rt);
            rt.localEulerAngles = Vector3.zero;
            rt.localScale = Vector3.one;
            Moves.Hop(rt, P.TweenId, 70f);
            Twinkle(rt, 9);
            // The animal answers to its name.
            yield return P.SayAndWait(Sound(id), P.NextPraise().clip);
            Moves.Sway(rt, P.TweenId, 2.5f, 1.5f);
            _asked++;
            _errors = 0;
            _idleHints = 0;
            if (Asked != null) { P.StepRoutine(Ask(0.4f)); yield break; }
            yield return Sing();
        }

        /// <summary>All of them in turn, each with its voice over the last one's.</summary>
        private IEnumerator Sing()
        {
            _done = true;
            yield return P.Wait(0.4f);
            foreach (var (b, id) in _row)
            {
                var rt = (RectTransform)b.transform;
                DOTween.Kill(rt);
                rt.localEulerAngles = Vector3.zero;
                rt.localScale = Vector3.one;
                Moves.Hop(rt, P.TweenId, 60f);
                var clip = Resources.Load<AudioClip>(Sound(id));
                if (clip != null) _sfx.PlayOneShot(clip, 0.8f);
                yield return P.Wait(0.55f);
            }
            yield return P.Wait(1.2f);
            foreach (var (b, _) in _row) Twinkle((RectTransform)b.transform, 5);
            yield return P.SayAndWait(P.PromptClip(GameVoice.ChorusDone));
            yield return P.Wait(0.6f);
            P.Next();
        }

        private void PointAtAsked()
        {
            foreach (var (b, id) in _row)
            {
                if (id != Asked) continue;
                var rt = (RectTransform)b.transform;
                rt.DOPunchScale(Vector3.one * 0.15f, 0.6f, 5).SetId(P.TweenId);
                P.PointAt(rt);
                return;
            }
        }

        // ─────────────────────────── shared ───────────────────────────

        /// <summary>The speaker: the task again.</summary>
        private void Repeat()
        {
            if (_done || _busy) return;
            _idle = 0;
            if (_hide != null) P.StepRoutine(Call(_round == 0));
            else if (Asked != null) P.Say(P.PromptClip(GameVoice.Where), P.ArabicClip(Asked));
        }

        /// <summary>7 s without a touch: the task again; the second time, with the hand.</summary>
        private IEnumerator WatchIdle()
        {
            while (!_done)
            {
                if (!P.Paused && !_busy) _idle += Time.unscaledDeltaTime;
                if (_idle > 7f)
                {
                    _idle = 0;
                    _idleHints++;
                    if (_hide != null)
                    {
                        P.StepRoutine(Call(true));
                        if (_idleHints >= 2 && Target != null) P.PointAt(Target.hay);
                    }
                    else if (Asked != null)
                    {
                        P.Say(P.PromptClip(GameVoice.Where), P.ArabicClip(Asked));
                        if (_idleHints >= 2) PointAtAsked();
                    }
                }
                yield return null;
            }
        }

        /// <summary>Yellow sparkles blink around the sticker and go (no faces near the animals).</summary>
        private void Twinkle(RectTransform around, int count)
        {
            var r = around.rect;
            fx.anchorMin = fx.anchorMax = new Vector2(0.5f, 0.5f);
            fx.anchoredPosition = Vector2.zero;
            fx.SetAsLastSibling();
            // Pivots at the feet, anchors at the stage centre: the middle of the sticker in fx terms.
            var centre = around.anchoredPosition + new Vector2(0, r.height / 2);
            float reach = Mathf.Max(r.width, r.height) * 0.6f;
            for (int i = 0; i < count; i++)
            {
                var d = UnityEngine.Object.Instantiate(sparkleTemplate, fx);
                d.gameObject.SetActive(true);
                d.raycastTarget = false;
                d.color = new Color(1f, 0.84f, 0.2f);
                var rt = d.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                float a = (i + UnityEngine.Random.value * 0.5f) / count * Mathf.PI * 2;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                rt.anchoredPosition = centre + dir * reach * 0.4f;
                float size = Mathf.Max(r.height, r.width) * UnityEngine.Random.Range(0.2f, 0.3f);
                rt.sizeDelta = new Vector2(size, size);
                rt.localScale = Vector3.zero;
                rt.localEulerAngles = new Vector3(0, 0, UnityEngine.Random.Range(-20f, 20f));
                var go = d.gameObject;
                DOTween.Sequence().SetId(P.TweenId)
                    .AppendInterval(UnityEngine.Random.Range(0f, 0.2f))
                    .Append(rt.DOScale(1.2f, 0.2f).SetEase(Ease.OutBack))
                    .Join(rt.DOAnchorPos(centre + dir * reach, 0.6f).SetEase(Ease.OutQuad))
                    .Insert(0.45f, rt.DOScale(0f, 0.35f).SetEase(Ease.InQuad))
                    .OnComplete(() => UnityEngine.Object.Destroy(go));
            }
        }

        private void Clear()
        {
            for (int i = fx.childCount - 1; i >= 0; i--)
            {
                var c = fx.GetChild(i);
                if (c != sparkleTemplate.transform) UnityEngine.Object.Destroy(c.gameObject);
            }
            foreach (var s in _spots)
            {
                if (s.animal != null) UnityEngine.Object.Destroy(s.animal.gameObject);
                if (s.hay != null) UnityEngine.Object.Destroy(s.hay.gameObject);
            }
            _spots.Clear();
            foreach (var (b, _) in _row) if (b != null) UnityEngine.Object.Destroy(b.gameObject);
            _row.Clear();
        }

        public override void End()
        {
            _done = true;
            if (_sfx != null) _sfx.Stop();
            Clear();
        }

        public override void Pause(bool pause)
        {
            if (_sfx == null) return;
            if (pause) _sfx.Pause(); else _sfx.UnPause();
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
