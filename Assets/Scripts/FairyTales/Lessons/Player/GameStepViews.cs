using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using FairyTales.Lessons.Learn;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons
{
    // Steps of the word games (plan §2.4, §2.6, §2.13). Like the lesson steps they are
    // serialized groups of references inside LessonPlayerScreen, built by LessonPlayerBuilder.
    // Every item is a whole sticker: it drops, hops, sways and squashes, nothing moves in parts.

    /// <summary>Sticker motions shared by the game steps.</summary>
    internal static class Moves
    {
        /// <summary>Endless gentle sway, as if the sticker breathes.</summary>
        public static void Sway(RectTransform rt, object id, float angle = 3f, float period = 1.6f)
        {
            rt.localEulerAngles = new Vector3(0, 0, -angle);
            rt.DOLocalRotate(new Vector3(0, 0, angle), period).SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine).SetDelay(UnityEngine.Random.Range(0f, 0.6f)).SetId(id);
        }

        /// <summary>A hop with a squash on landing.</summary>
        public static void Hop(RectTransform rt, object id, float height = 60f)
        {
            var y = rt.anchoredPosition.y;
            var s = rt.localScale;
            float sx = Mathf.Sign(s.x) * Mathf.Abs(s.y); // a mirrored sticker stays mirrored
            DOTween.Sequence().SetId(id)
                .Append(rt.DOAnchorPosY(y + height, 0.18f).SetEase(Ease.OutQuad))
                .Append(rt.DOAnchorPosY(y, 0.16f).SetEase(Ease.InQuad))
                .Append(rt.DOScale(new Vector3(1.12f * sx, 0.86f * s.y, 1f), 0.07f))
                .Append(rt.DOScale(new Vector3(sx, s.y, 1f), 0.22f).SetEase(Ease.OutBack));
        }

        public static void Shake(RectTransform rt, object id)
            => rt.DOShakeAnchorPos(0.45f, new Vector2(18, 0), 14, 0).SetId(id);
    }

    /// <summary>A sticker card of the pick and listen-pick steps.</summary>
    [Serializable]
    public class ItemCard
    {
        public Button button;
        public RectTransform rect;
        public CanvasGroup group;
        public Image picture;
        public TMP_Text caption;
        public GameObject correctGlow;
        public Image hintGlow;
        public RectTransform check;
    }

    // ─────────────────────────── «Кого будем учить?» ───────────────────────────

    /// <summary>
    /// The picker without a word on screen: the voice asks, the cards drop in and bounce;
    /// while the child waits they hop one after another to say «tap one of us».
    /// </summary>
    [Serializable]
    public class PickStepView : LessonStepView
    {
        public Button listen;
        public ItemCard[] cards = Array.Empty<ItemCard>();
        /// <summary>Distance between the card centres.</summary>
        public float spacing = 520f;

        private PickStep _step;
        private readonly List<string> _choices = new();
        private bool _chosen;
        private float _baseY;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            listen.onClick.AddListener(() => P.Say(P.PromptClip(GameVoice.Pick)));
            for (int i = 0; i < cards.Length; i++)
            {
                int slot = i;
                cards[i].button.onClick.AddListener(() => OnCard(slot));
            }
            if (cards.Length > 0) _baseY = cards[0].rect.anchoredPosition.y;
        }

        public override void Begin(LessonStep step)
        {
            _step = (PickStep)step;
            _chosen = false;
            _choices.Clear();
            _choices.AddRange(P.Session.Choices(_step.slot));
            // One word left: nothing to pick.
            if (_choices.Count < 2) { P.Next(); return; }

            int n = Mathf.Min(_choices.Count, cards.Length);
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                bool used = i < n;
                c.rect.gameObject.SetActive(used);
                if (!used) continue;
                c.picture.sprite = P.Picture(_choices[i]);
                c.picture.enabled = c.picture.sprite != null;
                c.group.alpha = 1f;
                c.button.interactable = true;
                c.check.gameObject.SetActive(false);
                c.rect.localScale = Vector3.one;
                c.rect.localEulerAngles = Vector3.zero;
                // Cards drop in one by one and bounce (Speech Blubs' picker).
                float x = (i - (n - 1) / 2f) * spacing;
                c.rect.anchoredPosition = new Vector2(x, _baseY + 1100f);
                c.rect.DOAnchorPosY(_baseY, 0.75f).SetEase(Ease.OutBounce).SetDelay(0.1f + i * 0.14f).SetId(P.TweenId)
                    .OnComplete(() => Moves.Sway(c.rect, P.TweenId, 2f));
            }
            P.Say(P.PromptClip(GameVoice.Pick));
            P.StepRoutine(Invite(n));
        }

        /// <summary>No tap for a while: the cards hop in turn, the question is asked again.</summary>
        private IEnumerator Invite(int n)
        {
            yield return P.Wait(3.5f);
            while (!_chosen)
            {
                for (int i = 0; i < n && !_chosen; i++)
                {
                    Moves.Hop(cards[i].rect, P.TweenId, 50f);
                    yield return P.Wait(0.35f);
                }
                yield return P.Wait(5f);
                if (!_chosen) P.Say(P.PromptClip(GameVoice.Pick));
            }
        }

        private void OnCard(int slot)
        {
            if (_chosen || slot >= _choices.Count) return;
            _chosen = true;
            var id = _choices[slot];
            P.Session.Choose(_step.slot, id);
            Diagnostics.Analytics.Log("game_pick", ("game", P.Game.id), ("item", id), ("slot", _step.slot));

            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                if (!c.rect.gameObject.activeSelf) continue;
                c.button.interactable = false;
                DOTween.Kill(c.rect);
                if (i == slot)
                {
                    c.rect.DOLocalRotate(Vector3.zero, 0.2f).SetId(P.TweenId);
                    c.rect.DOAnchorPos(new Vector2(0, _baseY), 0.45f).SetEase(Ease.OutBack).SetId(P.TweenId);
                    c.rect.DOScale(1.15f, 0.45f).SetEase(Ease.OutBack).SetId(P.TweenId)
                        .OnComplete(() => P.Burst(c.rect, 8, 320f));
                    c.check.gameObject.SetActive(true);
                    c.check.localScale = Vector3.zero;
                    c.check.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetDelay(0.3f).SetId(P.TweenId);
                }
                else
                {
                    float side = c.rect.anchoredPosition.x < 0 ? -1 : 1;
                    c.rect.DOAnchorPos(new Vector2(side * 1500f, _baseY - 300f), 0.55f).SetEase(Ease.InBack).SetId(P.TweenId);
                    c.rect.DOLocalRotate(new Vector3(0, 0, -side * 40f), 0.55f).SetId(P.TweenId);
                    c.group.DOFade(0f, 0.5f).SetId(P.TweenId);
                }
            }
            P.Say(P.ArabicClip(id));
            P.StepRoutine(P.NextAfter(1.6f));
        }
    }

    // ─────────────────────────── «Найди корову!» ───────────────────────────

    [Serializable]
    public class FindStepView : LessonStepView
    {
        /// <summary>The game's scene, envelope-fitted.</summary>
        public Image background;
        public AspectRatioFitter backgroundFit;
        /// <summary>Full-screen layer the stickers are placed in (fractions of its size).</summary>
        public RectTransform field;
        public Button stickerTemplate;
        public Button listen;
        /// <summary>What to find, as a picture — no words (plan §2.14). Hidden when asked by the Arabic word alone.</summary>
        public Image targetIcon;
        public TMP_Text promptAr;
        public RectTransform counter;
        public RectTransform counterStar;
        public TMP_Text counterText;
        /// <summary>Stars fly and rain in here, above everything.</summary>
        public RectTransform effects;
        public Image starTemplate;
        /// <summary>A cow's height as a part of the screen's height.</summary>
        public float baseHeight = 0.24f;
        /// <summary>Design units kept free at the top for the task and the counter.</summary>
        public float topMargin = 350f;

        // Spots as (x, y) fractions of the field from its bottom-left: a front row on the sand, a
        // back row on the grass (drawn smaller — further away), and the air for flyers.
        private static readonly Vector2[] Ground =
        {
            new(0.11f, 0.03f), new(0.31f, 0.02f), new(0.51f, 0.04f), new(0.71f, 0.02f), new(0.90f, 0.04f),
            new(0.21f, 0.27f), new(0.43f, 0.29f), new(0.64f, 0.27f), new(0.84f, 0.30f),
        };
        private static readonly Vector2[] Air = { new(0.30f, 0.50f), new(0.70f, 0.48f), new(0.12f, 0.45f), new(0.52f, 0.53f) };
        private const float BackRow = 0.2f, BackScale = 0.8f;

        private FindStep _step;
        private readonly List<(Button button, string item)> _stickers = new();
        private int _found;
        private int _errors;
        private float _idle;
        private bool _done;
        private Coroutine _watch;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            listen.onClick.AddListener(SayTask);
            stickerTemplate.gameObject.SetActive(false);
            starTemplate.gameObject.SetActive(false);
        }

        public override void Begin(LessonStep step)
        {
            _step = (FindStep)step;
            _found = 0;
            _errors = 0;
            _done = false;
            Clear();

            var item = P.Item(_step.item);
            var scene = P.GameSprite(P.Game.scene);
            background.sprite = scene;
            background.enabled = scene != null;
            if (scene != null) backgroundFit.aspectRatio = scene.rect.width / scene.rect.height;

            targetIcon.sprite = P.Picture(item.id);
            targetIcon.gameObject.SetActive(!_step.byArabic && targetIcon.sprite != null);
            promptAr.text = item.ar;
            counterText.text = $"0/{_step.count}";

            Canvas.ForceUpdateCanvases();
            Place(item);
            SayTask();
            _watch = P.StepRoutine(WatchIdle());
        }

        private void SayTask()
        {
            var item = P.Item(_step.item);
            P.Say(_step.byArabic ? P.PromptClip(GameVoice.FindArabic) : P.ItemClip(GameVoice.Find(item.id)), P.ArabicClip(item.id));
        }

        /// <summary>The target <see cref="FindStep.count"/> times and each other item once (twice when there is room), on free spots.</summary>
        private void Place(GameItem target)
        {
            var list = new List<GameItem>();
            for (int i = 0; i < _step.count; i++) list.Add(target);
            foreach (var id in _step.others) { var o = P.Item(id); if (o != null) list.Add(o); }
            if (list.Count + _step.others.Count <= Ground.Length + Air.Length)
                foreach (var id in _step.others) { var o = P.Item(id); if (o != null && !o.flies) list.Add(o); }

            var ground = Shuffled(Ground);
            var air = Shuffled(Air);
            int g = 0, a = 0;
            var size = field.rect.size;
            float h = size.y * baseHeight;
            var placed = new List<(RectTransform rt, float y)>();
            foreach (var it in list)
            {
                Vector2 spot;
                if (it.flies && a < air.Count) spot = air[a++];
                else if (g < ground.Count) spot = ground[g++];
                else if (a < air.Count) spot = air[a++];
                else break;

                var b = UnityEngine.Object.Instantiate(stickerTemplate, field);
                b.gameObject.SetActive(true);
                b.name = it.id;
                var img = b.GetComponent<Image>();
                img.sprite = P.Picture(it.id);
                img.preserveAspect = true;
                var rt = (RectTransform)b.transform;
                float ih = h * Mathf.Clamp(it.size, 0.3f, 2f) * (!it.flies && spot.y > BackRow ? BackScale : 1f);
                float aspect = img.sprite != null ? img.sprite.rect.width / img.sprite.rect.height : 1f;
                rt.anchorMin = rt.anchorMax = Vector2.zero; // placed below, once the spot is known
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(ih * aspect, ih);
                // Keep the whole sticker on screen and clear of the task.
                float x = Mathf.Clamp(spot.x * size.x, ih * aspect / 2 + 60, size.x - ih * aspect / 2 - 60);
                float y = Mathf.Clamp(spot.y * size.y, 10, size.y - ih - topMargin);
                // Anchored to its spot as a part of the screen: a resize keeps the herd in place.
                rt.anchorMin = rt.anchorMax = new Vector2(x / size.x, y / size.y);
                rt.anchoredPosition = Vector2.zero;
                // Half of them look the other way: a herd, not a copy. Never a letter: it would be wrong.
                if (!P.Game.IsLetters && UnityEngine.Random.value < 0.5f) rt.localScale = new Vector3(-1, 1, 1);
                var flip = rt.localScale;
                rt.localScale = Vector3.zero;
                rt.DOScale(flip, 0.45f).SetEase(Ease.OutBack).SetDelay(0.05f * placed.Count).SetId(P.TweenId);
                if (it.flies)
                    rt.DOAnchorPosY(26f, 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(P.TweenId);
                else Moves.Sway(rt, P.TweenId, 2.5f, 1.4f + UnityEngine.Random.value * 0.6f);

                var id = it.id;
                b.onClick.AddListener(() => OnSticker(b, id));
                _stickers.Add((b, id));
                placed.Add((rt, y));
            }
            // Nearer (lower) stickers in front.
            placed.Sort((p, q) => q.y.CompareTo(p.y));
            foreach (var p in placed) p.rt.SetAsLastSibling();
        }

        private void OnSticker(Button b, string id)
        {
            if (_done || P.Paused || !b.interactable) return;
            _idle = 0;
            var rt = (RectTransform)b.transform;
            if (id != _step.item)
            {
                // No red, no penalty: the sticker wobbles and the task is said again.
                _errors++;
                Moves.Shake(rt, P.TweenId);
                P.Say(P.PromptClip("try"), P.ArabicClip(_step.item));
                if (_errors >= 2) Hint();
                return;
            }

            b.interactable = false;
            _found++;
            DOTween.Kill(rt);
            var flip = new Vector3(Mathf.Sign(rt.localScale.x), 1, 1);
            rt.localScale = flip;
            rt.localEulerAngles = Vector3.zero;
            Moves.Hop(rt, P.TweenId, 80f);
            P.Burst(rt, 7, 200f);
            b.GetComponent<Image>().DOFade(0.45f, 0.5f).SetDelay(0.5f).SetId(P.TweenId);
            FlyStar(rt);
            bool last = _found >= _step.count;
            if (!last) P.Say(P.PromptClip(GameVoice.Found), P.ArabicClip(_step.item));
            else Finish();
        }

        /// <summary>A star pops out of the sticker and flies in an arc to the counter.</summary>
        private void FlyStar(RectTransform from)
        {
            var star = UnityEngine.Object.Instantiate(starTemplate, effects);
            star.gameObject.SetActive(true);
            var srt = (RectTransform)star.transform;
            srt.position = from.TransformPoint(from.rect.center);
            var start = srt.anchoredPosition;
            srt.position = counterStar.position;
            var end = srt.anchoredPosition;
            srt.anchoredPosition = start;
            srt.localScale = Vector3.zero;
            int shown = _found;
            DOTween.Sequence().SetId(P.TweenId)
                .Append(srt.DOScale(1.3f, 0.2f).SetEase(Ease.OutBack))
                .Append(srt.DOJumpAnchorPos(end, 260f, 1, 0.65f).SetEase(Ease.InSine))
                .Join(srt.DOScale(0.7f, 0.65f))
                .Join(srt.DORotate(new Vector3(0, 0, -360), 0.65f, RotateMode.FastBeyond360))
                .OnComplete(() =>
                {
                    UnityEngine.Object.Destroy(star.gameObject);
                    counterText.text = $"{shown}/{_step.count}";
                    DOTween.Kill(counter);
                    counter.localScale = Vector3.one;
                    counter.DOPunchScale(Vector3.one * 0.25f, 0.4f, 6).SetId(P.TweenId).SetTarget(counter);
                });
        }

        private void Finish()
        {
            _done = true;
            if (_step.byArabic)
                LearnStore.Answer(P.ItemKey(_step.item), LearnCheck.Apply, _errors == 0);
            Diagnostics.Analytics.Log("game_find", ("game", P.Game.id), ("item", _step.item),
                ("by_arabic", _step.byArabic), ("errors", _errors));
            P.StepRoutine(Celebrate());
        }

        private IEnumerator Celebrate()
        {
            yield return P.Wait(0.9f);
            StarRain();
            yield return P.SayAndWait(P.PromptClip(GameVoice.AllFound));
            yield return P.Wait(0.8f);
            P.Next();
        }

        /// <summary>Stars pour down over the scene.</summary>
        private void StarRain()
        {
            var size = effects.rect.size;
            for (int i = 0; i < 16; i++)
            {
                var star = UnityEngine.Object.Instantiate(starTemplate, effects);
                star.gameObject.SetActive(true);
                var rt = (RectTransform)star.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                float x = UnityEngine.Random.Range(-0.48f, 0.48f) * size.x;
                rt.anchoredPosition = new Vector2(x, size.y * 0.5f + 100f);
                rt.localScale = Vector3.one * UnityEngine.Random.Range(0.5f, 1.1f);
                float t = UnityEngine.Random.Range(1.2f, 2f);
                rt.DOAnchorPosY(-size.y * 0.5f - 120f, t).SetEase(Ease.InQuad).SetDelay(UnityEngine.Random.Range(0f, 0.6f)).SetId(P.TweenId);
                rt.DORotate(new Vector3(0, 0, UnityEngine.Random.Range(-360f, 360f)), t, RotateMode.FastBeyond360).SetId(P.TweenId);
            }
        }

        /// <summary>After a while without a find, or two misses: a target hops.</summary>
        private IEnumerator WatchIdle()
        {
            _idle = 0;
            while (!_done)
            {
                if (!P.Paused) _idle += Time.unscaledDeltaTime;
                if (_idle > 7f) { _idle = 0; Hint(); }
                yield return null;
            }
        }

        private void Hint()
        {
            foreach (var (b, id) in _stickers)
            {
                if (id != _step.item || !b.interactable) continue;
                var rt = (RectTransform)b.transform;
                rt.DOPunchScale(Vector3.one * 0.18f, 0.7f, 5).SetId(P.TweenId);
                P.PointAt(rt);
                SayTask();
                return;
            }
        }

        private void Clear()
        {
            foreach (var (b, _) in _stickers) if (b != null) UnityEngine.Object.Destroy(b.gameObject);
            _stickers.Clear();
            for (int i = effects.childCount - 1; i >= 0; i--)
            {
                var c = effects.GetChild(i);
                if (c != starTemplate.transform) UnityEngine.Object.Destroy(c.gameObject);
            }
            counter.localScale = Vector3.one;
        }

        public override void End()
        {
            _done = true;
            _watch = null;
            Clear();
        }

        private static List<Vector2> Shuffled(Vector2[] spots)
        {
            var list = new List<Vector2>(spots);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }
    }

    // ─────────────────────────── «Знаешь ли ты?» ───────────────────────────

    /// <summary>
    /// The voice tells the fact (later the explainer video); on screen only the animal, the
    /// Arabic word and the sura. The written fact is for the parent, behind the book button.
    /// </summary>
    [Serializable]
    public class FactStepView : LessonStepView
    {
        public Image sticker;
        /// <summary>The explainer video's place (plan §2.7.1): its id and what it will be.</summary>
        public TMP_Text videoId;
        public TMP_Text videoNote;
        /// <summary>The «did you know» sign: a bulb that glows while the voice tells.</summary>
        public RectTransform bulb;
        public TMP_Text wordAr;
        /// <summary>Small, for the parent reading along: «нахль — пчела».</summary>
        public TMP_Text wordTranslit;
        public TMP_Text sura;
        /// <summary>The fact in writing, for the parent; opens with <see cref="parentText"/>.</summary>
        public GameObject textPanel;
        public TMP_Text text;
        public Button parentText;
        /// <summary>The written fact itself: a tap anywhere closes it.</summary>
        public Button closeText;
        public Button listen;
        public Button next;
        /// <summary>The first letter of a letter's word (rose, as the traced letter at its end).</summary>
        public Color letterMark = new(0.851f, 0.290f, 0.451f);

        private FactStep _step;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            listen.onClick.AddListener(Read);
            next.onClick.AddListener(() => P.Next());
            parentText.onClick.AddListener(() => textPanel.SetActive(true));
            closeText.onClick.AddListener(() => textPanel.SetActive(false));
        }

        public override void Begin(LessonStep step)
        {
            _step = (FactStep)step;
            var item = P.Item(_step.item);
            // A letter's word: its picture and word on screen, the letter's own fact and video.
            var shown = P.Item(_step.art) ?? item;
            var lang = LessonStrings.Lang;
            sticker.sprite = P.Picture(shown.id);
            sticker.enabled = sticker.sprite != null;
            videoId.text = string.IsNullOrEmpty(item.explain) ? "" : $"{item.explain} · {lang}";
            videoNote.text = LessonStrings.T("video_explain");
            text.text = P.Text(item.Fact(lang));
            textPanel.SetActive(false);
            sura.text = shown.sura ?? "";
            sura.gameObject.SetActive(!string.IsNullOrEmpty(shown.sura));
            wordAr.text = shown == item ? item.ar : FirstLetterMarked(shown.ar);
            wordTranslit.text = shown.Reading(lang);

            var rt = sticker.rectTransform;
            rt.localScale = Vector3.zero;
            rt.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetDelay(0.15f).SetId(P.TweenId)
                .OnComplete(() => Moves.Sway(rt, P.TweenId, 3f));
            bulb.localScale = Vector3.one;
            bulb.DOScale(1.12f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(P.TweenId);
            LessonPlayerScreen.SetShown(next, false);
            P.StepRoutine(ReadThenNext());
        }

        /// <summary>
        /// The word with its first letter (and that letter's vowel marks) in the letter colour. A tag
        /// in the middle would cut the word in two for the shaper (بَ and طَّة apart), so the word is
        /// joined here into presentation forms first; ShapedText leaves those as they are.
        /// </summary>
        private string FirstLetterMarked(string ar)
        {
            if (string.IsNullOrEmpty(ar)) return "";
            var sb = new RTLTMPro.FastStringBuilder(ar.Length * 2 + 8);
            RTLTMPro.RTLSupport.FixRTL(ar, sb, farsi: false, fixTextTags: false, preserveNumbers: true);
            sb.Reverse();
            var joined = sb.ToString();
            int n = 1;
            while (n < joined.Length && ((joined[n] >= 'ً' && joined[n] <= 'ٟ') || joined[n] == 'ٰ')) n++;
            return $"<color=#{ColorUtility.ToHtmlStringRGB(letterMark)}>{joined.Substring(0, n)}</color>{joined.Substring(n)}";
        }

        private IEnumerator ReadThenNext()
        {
            if (!string.IsNullOrEmpty(_step.art))
            {
                // «Это буква Ба. С неё начинается батта — утёнок», then the word in Arabic.
                yield return P.SayAndWait(P.ItemClip(GameVoice.Fact(_step.item)), P.ArabicClip(_step.art));
                yield return Done();
                yield break;
            }
            yield return P.SayAndWait(P.PromptClip(GameVoice.FactTitle), P.ItemClip(GameVoice.Fact(_step.item)));
            yield return Done();
        }

        private IEnumerator Done()
        {
            DOTween.Kill(bulb);
            bulb.localScale = Vector3.one;
            P.PopIn(next);
            yield return P.Wait(4f);
            P.PointAt((RectTransform)next.transform);
        }

        private void Read()
        {
            if (string.IsNullOrEmpty(_step.art)) P.Say(P.ItemClip(GameVoice.Fact(_step.item)));
            else P.Say(P.ItemClip(GameVoice.Fact(_step.item)), P.ArabicClip(_step.art));
        }
    }

    // ─────────────────────────── «Покажи, где бақара» ───────────────────────────

    /// <summary>
    /// Ступень 2 without a word on screen: one big speaker says the Arabic word, three pictures
    /// wait. The right one hops, bursts with stars and shows its Arabic word; a wrong one shakes
    /// and fades, and the word is said again. After two misses the hand shows the way.
    /// </summary>
    [Serializable]
    public class ListenPickStepView : LessonStepView
    {
        public Button speaker;
        public RectTransform speakerPulse;
        public ItemCard[] cards = Array.Empty<ItemCard>();

        private ListenPickStep _step;
        private readonly List<string> _order = new();
        private Vector2[] _pos = Array.Empty<Vector2>();
        private int _errors;
        private bool _answered;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            speaker.onClick.AddListener(SayWord);
            _pos = new Vector2[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                int slot = i;
                cards[i].button.onClick.AddListener(() => OnCard(slot));
                _pos[i] = cards[i].rect.anchoredPosition;
            }
        }

        public override void Begin(LessonStep step)
        {
            _step = (ListenPickStep)step;
            _errors = 0;
            _answered = false;

            _order.Clear();
            _order.Add(_step.item);
            foreach (var o in _step.others) if (P.Item(o) != null && _order.Count < cards.Length) _order.Add(o);
            for (int i = _order.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (_order[i], _order[j]) = (_order[j], _order[i]);
            }

            for (int slot = 0; slot < cards.Length; slot++)
            {
                var c = cards[slot];
                bool used = slot < _order.Count;
                c.rect.gameObject.SetActive(used);
                if (!used) continue;
                c.picture.sprite = P.Picture(_order[slot]);
                c.picture.enabled = c.picture.sprite != null;
                c.caption.text = "";
                c.group.alpha = 1f;
                c.button.interactable = true;
                c.rect.anchoredPosition = _pos[slot];
                c.rect.localScale = Vector3.zero;
                c.rect.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetDelay(0.1f + slot * 0.1f).SetId(P.TweenId);
                c.correctGlow.SetActive(false);
                c.hintGlow.gameObject.SetActive(false);
                c.check.gameObject.SetActive(false);
            }
            speakerPulse.localScale = Vector3.one;
            speakerPulse.DOScale(1.15f, 0.7f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(P.TweenId);
            P.Say(P.PromptClip(GameVoice.Where), P.ArabicClip(_step.item));
            P.StepRoutine(Remind());
        }

        /// <summary>No answer for a while: the speaker hops and says the word again.</summary>
        private IEnumerator Remind()
        {
            while (!_answered)
            {
                yield return P.Wait(7f);
                if (_answered) yield break;
                Moves.Hop((RectTransform)speaker.transform, P.TweenId, 40f);
                SayWord();
            }
        }

        private void SayWord() => P.Say(P.ArabicClip(_step.item));

        private void OnCard(int slot)
        {
            if (_answered || slot >= _order.Count) return;
            var c = cards[slot];
            bool right = _order[slot] == _step.item;
            if (right)
            {
                _answered = true;
                LearnStore.Answer(P.ItemKey(_step.item), LearnCheck.Recognise, _errors == 0);
                foreach (var other in cards) other.hintGlow.gameObject.SetActive(false);
                c.correctGlow.SetActive(true);
                c.check.gameObject.SetActive(true);
                c.check.localScale = Vector3.zero;
                c.check.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetId(P.TweenId);
                Moves.Hop(c.rect, P.TweenId, 40f);
                P.Burst(c.rect, 10, 300f);
                // The answer's own word — the one thing worth reading here.
                c.caption.text = P.Item(_step.item).ar;
                DOTween.Kill(speakerPulse);
                P.Say(P.NextPraise().clip, P.ArabicClip(_step.item));
                P.StepRoutine(P.NextAfter(2.4f));
                return;
            }

            _errors++;
            c.button.interactable = false;
            Moves.Shake(c.rect, P.TweenId);
            c.group.DOFade(0.35f, 0.3f).SetId(P.TweenId);
            P.Say(P.PromptClip("try"), P.ArabicClip(_step.item));
            if (_errors >= 2) Hint();
        }

        private void Hint()
        {
            for (int slot = 0; slot < _order.Count; slot++)
            {
                if (_order[slot] != _step.item) continue;
                var glow = cards[slot].hintGlow;
                glow.gameObject.SetActive(true);
                var col = glow.color; col.a = 1f; glow.color = col;
                glow.DOFade(0.4f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(P.TweenId);
                P.PointAt(cards[slot].rect);
            }
        }
    }

    // ─────────────────────────── «Как это по-арабски?» ───────────────────────────

    /// <summary>
    /// Ступень 3: the child sees the picture and says the word. We can't judge Arabic speech
    /// (plan §2.13, «произношение — честно»), so after saying it the child (or the parent) opens
    /// the answer and marks ✓ or ↻. No words on screen: the bulb plays the first sound, the eye
    /// shows the word. A hint means «not yet on its own».
    /// </summary>
    [Serializable]
    public class RecallStepView : LessonStepView
    {
        public Image picture;
        public Button listen;
        public Button hint;
        /// <summary>The first sound, big, after the bulb.</summary>
        public GameObject hintBubble;
        public TMP_Text hintText;
        public Button show;
        public GameObject answer;
        public TMP_Text answerAr;
        /// <summary>Small, for the parent: «бакара — корова».</summary>
        public TMP_Text answerTranslit;
        public Button replay;
        public Button gotIt;
        public Button notYet;

        private RecallStep _step;
        private bool _hinted;
        private bool _shown;
        private bool _answered;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            listen.onClick.AddListener(() => P.Say(P.PromptClip(GameVoice.Recall)));
            hint.onClick.AddListener(OnHint);
            show.onClick.AddListener(Reveal);
            replay.onClick.AddListener(() => P.Say(P.ArabicClip(_step.item)));
            gotIt.onClick.AddListener(() => OnAnswer(true));
            notYet.onClick.AddListener(() => OnAnswer(false));
        }

        public override void Begin(LessonStep step)
        {
            _step = (RecallStep)step;
            _hinted = _shown = _answered = false;
            picture.sprite = P.Picture(_step.item);
            picture.enabled = picture.sprite != null;
            hintBubble.SetActive(false);
            answer.SetActive(false);
            foreach (var b in new[] { gotIt, notYet, hint, show }) LessonPlayerScreen.SetShown(b, false);

            var rt = picture.rectTransform;
            rt.localScale = Vector3.zero;
            rt.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetId(P.TweenId).OnComplete(() => Moves.Sway(rt, P.TweenId, 2.5f));
            P.StepRoutine(Ask());
        }

        private IEnumerator Ask()
        {
            yield return P.SayAndWait(P.PromptClip(GameVoice.Recall));
            // Time to think and say it out loud before the buttons tempt.
            yield return P.Wait(1.5f);
            if (!_shown) { P.PopIn(hint); P.PopIn(show); }
            yield return P.Wait(5f);
            if (!_shown) P.PointAt((RectTransform)show.transform);
        }

        private void OnHint()
        {
            if (_shown || _hinted) return;
            _hinted = true;
            var item = P.Item(_step.item);
            hintText.text = item.hint ?? "";
            hintBubble.SetActive(!string.IsNullOrEmpty(item.hint));
            hintBubble.transform.localScale = Vector3.zero;
            hintBubble.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetId(P.TweenId);
            LessonPlayerScreen.SetShown(hint, false);
            P.Say(P.ArabicClip(GameVoice.Hint(item.id)));
        }

        private void Reveal()
        {
            if (_shown) return;
            _shown = true;
            var item = P.Item(_step.item);
            answerAr.text = item.ar;
            answerTranslit.text = item.Reading(LessonStrings.Lang);
            hintBubble.SetActive(false);
            answer.SetActive(true);
            answer.transform.localScale = Vector3.one * 0.6f;
            answer.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetId(P.TweenId);
            LessonPlayerScreen.SetShown(show, false);
            LessonPlayerScreen.SetShown(hint, false);
            P.StepRoutine(AskResult());
        }

        private IEnumerator AskResult()
        {
            yield return P.SayAndWait(P.ArabicClip(_step.item));
            P.PopIn(gotIt);
            P.PopIn(notYet);
            P.Say(P.PromptClip("recall_check"));
        }

        private void OnAnswer(bool gotItRight)
        {
            if (_answered) return;
            _answered = true;
            LearnStore.Answer(P.ItemKey(_step.item), LearnCheck.Name, gotItRight && !_hinted);
            LessonPlayerScreen.SetShown(gotIt, false);
            LessonPlayerScreen.SetShown(notYet, false);
            Moves.Hop(picture.rectTransform, P.TweenId, 50f);
            if (gotItRight)
            {
                P.Burst(picture.rectTransform, 12, 380f);
                P.Say(P.NextPraise().clip);
                P.StepRoutine(P.NextAfter(1.8f));
            }
            else
            {
                // Once more together, then on: it comes back tomorrow.
                P.Say(P.ArabicClip(_step.item));
                P.StepRoutine(P.NextAfter(2f));
            }
        }
    }
}
