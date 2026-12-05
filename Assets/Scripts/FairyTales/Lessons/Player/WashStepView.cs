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
    // ─────────────────────────── «Чистота»: покажи у себя, умывание ───────────────────────────

    /// <summary>
    /// The body game's two steps (plan §3, game 4), in a bathroom with the child's own figure,
    /// a kumgan standing in its basin, soap and a towel.
    ///
    /// <b>Show</b> (<see cref="BodyStep"/>, in a word block): «Покажи, где у тебя глаза! ʿайн» — the
    /// child taps that part of their figure; water splashes there and the word's sticker pops
    /// out beside them. Water is the kumgan: a tap and it pours into the basin.
    ///
    /// <b>Wash</b> (<see cref="WashStep"/>, the closing check):
    ///  1. «Бисмиллях» out loud (the microphone ring, or a tap on the phrase);
    ///  2. soap: drag it over both hands (bubbles grow), or tap it and it soaps them itself;
    ///  3. water: a tap on the kumgan pours on the right hand first, then on the left — the
    ///     bubbles wash away;
    ///  4. each new word by ear — «Помой: ʿайн» — the child taps that part (ступень 2);
    ///  5. the towel: rub it over the child (or tap it), they shine, «Чистота — половина веры».
    /// No penalty; after 7 s without a touch the pointing hand shows what to do.
    ///
    /// The parts are found on the figure from its chin and face width (<see cref="AvatarView"/>),
    /// so a photo head works like a drawn one; the hands are measured on the drawn bodies.
    /// </summary>
    [Serializable]
    public class WashStepView : LessonStepView
    {
        public Image background;
        public AspectRatioFitter backgroundFit;
        /// <summary>Everything below lives here (centre anchors), sized and placed for the screen.</summary>
        public RectTransform stage;
        /// <summary>The child: drawn body, the child's own head (an AvatarView).</summary>
        public RectTransform child;
        public Image basin;
        public Image kumgan;
        /// <summary>The soap bar (it is dragged) and its dish (it stays).</summary>
        public Image soap;
        public Image dish;
        public Image towel;
        /// <summary>The stream from the kumgan's spout (pivot at its top).</summary>
        public Image stream;
        /// <summary>The word's sticker on a white disc, popping out beside the child when the part is shown.</summary>
        public RectTransform stickerCard;
        public Image sticker;
        /// <summary>Drops (a circle), clean sparkles (a four-point star) and soap bubbles (a circle with a rim).</summary>
        public Image dotTemplate;
        public Image sparkleTemplate;
        public Image bubbleTemplate;
        public RectTransform fx;
        /// <summary>An empty point the pointing hand aims at (a part of the figure).</summary>
        public RectTransform marker;
        public TracePad pad;
        public Button listen;
        public Button bismillah;
        public Image bismillahRing;

        private enum Phase { Show, Bismillah, Soap, Rinse, Parts, Towel, Done }

        // The child's hands on the drawn bodies (shares of the body sprite, y from the top) —
        // measured on boy, girl, girl with hijab and both friends: 0.11–0.20 / 0.87–0.90, 0.45–0.47.
        private static readonly Vector2 RightHand = new(0.13f, 0.455f), LeftHand = new(0.87f, 0.455f);
        // The kumgan's spout tip in its sprite (shares, y from the top).
        private static readonly Vector2 Spout = new(0.985f, 0.255f);
        private static readonly Color Water = new(0.47f, 0.76f, 0.98f, 0.9f);

        private Phase _phase;
        private BodyStep _show;
        private WashStep _wash;
        private int _target;
        private int _errors;
        private float _idle;
        private bool _busy;
        private bool _said;
        private float _childY;
        private float _h;
        private LessonMic _mic;

        // The finger.
        private Image _held;
        private Vector2 _grab;
        private Vector2 _downAt;
        private Vector2 _last;
        private bool _moved;
        private float _soapR, _soapL, _rub;
        private int _rinsed; // 0: none, 1: right hand, 2: both

        private readonly List<RectTransform> _bubblesR = new(), _bubblesL = new();
        private readonly Dictionary<Image, (Vector2 pos, float rot, int index)> _home = new();

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            dotTemplate.gameObject.SetActive(false);
            sparkleTemplate.gameObject.SetActive(false);
            bubbleTemplate.gameObject.SetActive(false);
            listen.onClick.AddListener(SayPhase);
            bismillah.onClick.AddListener(() => { if (_phase == Phase.Bismillah) Said(); });
            pad.Down += OnDown;
            pad.Drag += OnDrag;
            pad.Up += OnUp;
        }

        public override void Begin(LessonStep step)
        {
            _show = step as BodyStep;
            _wash = step as WashStep;
            Clear();
            _target = _errors = _rinsed = 0;
            _soapR = _soapL = _rub = 0;
            _busy = _said = false;
            _held = null;

            var scene = P.GameSprite(P.Game.scene);
            background.sprite = scene;
            background.enabled = scene != null;
            if (scene != null) backgroundFit.aspectRatio = scene.rect.width / scene.rect.height;
            // The floor stays in sight on a long screen: the wall is cut at the top, not the floor.
            ((RectTransform)backgroundFit.transform).pivot = new Vector2(0.5f, 0f);
            Prop(basin, "basin");
            Prop(kumgan, "kumgan");
            Prop(soap, "soap");
            Prop(dish, "dish");
            Prop(towel, "towel");
            // Soap and towel are for the washing; showing a part needs only the kumgan.
            soap.gameObject.SetActive(_wash != null);
            dish.gameObject.SetActive(_wash != null);
            towel.gameObject.SetActive(_wash != null);
            stream.gameObject.SetActive(false);
            stickerCard.gameObject.SetActive(false);
            LessonPlayerScreen.SetShown(bismillah, false);

            Canvas.ForceUpdateCanvases();
            Layout();
            DOTween.Kill(child);
            child.localScale = Vector3.one;
            child.localEulerAngles = Vector3.zero;
            _childY = child.anchoredPosition.y;

            if (_show != null)
            {
                _phase = Phase.Show;
                SayPhase();
            }
            else StartPhrase();
            P.StepRoutine(Watch());
        }

        private void Prop(Image img, string art)
        {
            img.sprite = P.GameSprite(art);
            img.enabled = img.sprite != null;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        /// <summary>
        /// The child on the left third, tall enough to tap an eye; the kumgan in its basin, the
        /// soap and the towel on the floor to the right; the phrase over the props.
        /// </summary>
        private void Layout()
        {
            var r = stage.rect;
            float w = r.width;
            _h = r.height;
            float bottom = -_h / 2f;
            // The figure's box: ~84 % of the height; the drawn figure keeps its shape inside it.
            float ch = _h * 0.84f, cw = ch * 0.56f;
            Place(child, new Vector2(-w / 2f + w * 0.33f, bottom + _h * 0.035f + ch / 2f), new Vector2(cw, ch));
            Canvas.ForceUpdateCanvases();

            // The props share what is left right of the drawn figure (narrower than its box):
            // basin, dish and towel in a row, as big as the screen's height allows and the width fits.
            var v = View;
            float figRight = FromView(new Vector2(Mathf.Max(v.BodyWidth * 0.5f, v.HeadRect.xMax), 0f)).x;
            float from = figRight + 50f, to = w / 2f - 50f;
            float X(float t) => Mathf.Lerp(from, to, t);
            const float basinW = 330f, dishW = 240f, towelW = 250f, gap = 50f;
            bool washing = _wash != null;
            float row = washing ? basinW + dishW + towelW + gap * 2f : basinW;
            float k = Mathf.Min(_h / 980f, (to - from) / row);
            float floor = bottom + _h * 0.06f;
            float x = washing ? (from + to) / 2f - row * k / 2f : X(0.3f) - basinW * k / 2f;
            Fit(basin, basinW * k, floor, x + basinW * k / 2f);
            Fit(kumgan, 300f * k, floor + basin.rectTransform.sizeDelta.y * 0.38f, x + basinW * k / 2f, byHeight: true);
            x += (basinW + gap) * k;
            Fit(dish, dishW * k, floor, x + dishW * k / 2f);
            // The bar lies in the dish: its foot a little below the dish's middle.
            Fit(soap, 175f * k, floor + dish.rectTransform.sizeDelta.y * 0.32f, x + dishW * k / 2f);
            x += (dishW + gap) * k;
            Fit(towel, towelW * k, floor, x + towelW * k / 2f);
            foreach (var img in new[] { basin, kumgan, dish, soap, towel })
            {
                var rt = img.rectTransform;
                rt.localEulerAngles = Vector3.zero;
                rt.localScale = Vector3.one;
                _home[img] = (rt.anchoredPosition, 0f, rt.GetSiblingIndex());
            }
            // The phrase floats over the props: clear of the child's head and of the speaker up right.
            var holder = (RectTransform)LessonPlayerScreen.Holder(bismillah).transform;
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
            holder.anchoredPosition = new Vector2(X(0.5f), _h * 0.09f);
        }

        private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        /// <summary>Sizes a prop by its width (or height) keeping the sprite's shape; stands it on <paramref name="floor"/>.</summary>
        private static void Fit(Image img, float size, float floor, float x, bool byHeight = false)
        {
            float aspect = img.sprite != null ? img.sprite.rect.width / img.sprite.rect.height : 1f;
            var s = byHeight ? new Vector2(size * aspect, size) : new Vector2(size, size / aspect);
            Place(img.rectTransform, new Vector2(x, floor + s.y / 2f), s);
        }

        // ─────────────────────────── where the parts are ───────────────────────────

        private AvatarView View => child.GetComponent<AvatarView>();

        /// <summary>A point of the figure (local to the avatar view, from its centre) on the stage.</summary>
        private Vector2 FromView(Vector2 local)
        {
            var world = child.TransformPoint(child.rect.center + local);
            return (Vector2)stage.InverseTransformPoint(world) - stage.rect.center;
        }

        private Vector2 FromStage(RectTransform rt)
        {
            var world = rt.TransformPoint(rt.rect.center);
            return (Vector2)stage.InverseTransformPoint(world) - stage.rect.center;
        }

        /// <summary>Face width on the stage (cheek to cheek).</summary>
        private float FaceW
        {
            get
            {
                var v = View;
                return v.FaceWidth > 0 ? v.FaceWidth : v.HeadRect.width * 0.62f;
            }
        }

        /// <summary>A point of the face: shares of the face width from the chin (x right, y up).</summary>
        private Vector2 Face(float x, float y) => FromView(View.Chin + new Vector2(x, y) * FaceW);

        /// <summary>A point of the drawn body: shares of the body sprite, y from the top.</summary>
        private Vector2 Body(Vector2 at)
        {
            var body = child.Find("Body") as RectTransform;
            if (body == null) return FromStage(child);
            var r = body.rect;
            var world = body.TransformPoint(r.center + new Vector2((at.x - 0.5f) * r.width, (0.5f - at.y) * r.height));
            return (Vector2)stage.InverseTransformPoint(world) - stage.rect.center;
        }

        /// <summary>The child's right hand is on the left of the screen: they face us.</summary>
        private Vector2 HandR => Body(RightHand);
        private Vector2 HandL => Body(LeftHand);

        /// <summary>Where the part is (both eyes, both ears, both hands); water — the kumgan.</summary>
        private Vector2[] Spots(string part) => part switch
        {
            "eye" => new[] { Face(-0.27f, 0.5f), Face(0.27f, 0.5f) },
            "ear" => new[] { Face(-0.72f, 0.45f), Face(0.72f, 0.45f) },
            "mouth" => new[] { Face(0f, 0.27f) },
            "face" => new[] { Face(0f, 0.45f) },
            "hand" => new[] { HandR, HandL },
            _ => new[] { FromStage(kumgan.rectTransform) },
        };

        /// <summary>Which part is under the finger, or null (the body, the wall).</summary>
        private string Hit(Vector2 p, Vector2 screen, Camera cam)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(kumgan.rectTransform, screen, cam)
                || RectTransformUtility.RectangleContainsScreenPoint(basin.rectTransform, screen, cam)) return "water";
            float fw = FaceW, hand = View.BodyWidth * 0.14f;
            string best = null;
            float bestD = 1f;
            void Try(string part, float radius)
            {
                foreach (var s in Spots(part))
                {
                    float d = Vector2.Distance(p, s) / radius;
                    if (d < bestD) { bestD = d; best = part; }
                }
            }
            Try("eye", fw * 0.2f);
            Try("mouth", fw * 0.2f);
            Try("ear", fw * 0.26f);
            Try("hand", hand);
            if (best != null) return best;
            // Anywhere else on the face (cheeks, nose, forehead).
            var c = Face(0f, 0.45f);
            if ((p - c).magnitude < fw * 0.62f) return "face";
            return null;
        }

        private static bool Fits(string target, string hit)
            => hit == target || target == "face" && (hit == "eye" || hit == "mouth");

        // ─────────────────────────── finger ───────────────────────────

        private Vector2 ToStage(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(stage, e.position, e.pressEventCamera, out var local);
            return local - stage.rect.center;
        }

        private bool Over(Image img, PointerEventData e)
            => img.gameObject.activeInHierarchy && img.enabled
               && RectTransformUtility.RectangleContainsScreenPoint(img.rectTransform, e.position, e.pressEventCamera);

        private void OnDown(PointerEventData e)
        {
            _idle = 0;
            if (P.Paused || _busy) return;
            var p = ToStage(e);
            _downAt = _last = p;
            _moved = false;
            _held = null;
            var thing = _phase switch
            {
                Phase.Soap => soap,
                Phase.Rinse => kumgan,
                Phase.Towel => towel,
                _ => null,
            };
            if (thing != null && Over(thing, e))
            {
                _held = thing;
                _grab = thing.rectTransform.anchoredPosition - p;
                DOTween.Kill(thing.rectTransform);
                thing.rectTransform.SetAsLastSibling();
                fx.SetAsLastSibling();
                pad.transform.SetAsLastSibling();
                thing.rectTransform.DOScale(1.08f, 0.12f).SetId(P.TweenId);
            }
        }

        private void OnDrag(PointerEventData e)
        {
            _idle = 0;
            if (_held == null || _busy) return;
            var p = ToStage(e);
            if ((p - _downAt).sqrMagnitude > 30f * 30f) _moved = true;
            float step = (p - _last).magnitude;
            _last = p;
            // The kumgan only pours where it should: a drag is a tap.
            if (_held == kumgan) return;
            var rt = _held.rectTransform;
            rt.anchoredPosition = p + _grab;
            if (_held == soap) SoapAt(rt.anchoredPosition, step);
            else if (_held == towel) TowelAt(rt.anchoredPosition, step);
        }

        private void OnUp(PointerEventData e)
        {
            _idle = 0;
            if (P.Paused || _busy) return;
            var held = _held;
            _held = null;
            if (held != null)
            {
                held.rectTransform.DOScale(1f, 0.12f).SetId(P.TweenId);
                if (held == kumgan) { P.StepRoutine(RinseNext()); return; }
                if (_moved) { if (_phase is Phase.Soap or Phase.Towel) GoHome(held); return; }
                // A tap: the soap or the towel does it by itself.
                P.StepRoutine(held == soap ? AutoSoap() : AutoTowel());
                return;
            }
            if (_moved || _phase is not (Phase.Show or Phase.Parts)) return;
            var hit = Hit(ToStage(e), e.position, e.pressEventCamera);
            if (hit == null) return;
            var target = Target;
            if (Fits(target, hit)) P.StepRoutine(Right(ToStage(e)));
            else Wrong();
        }

        private string Target => _show != null ? _show.item
            : _target < _wash.items.Count ? _wash.items[_target] : null;

        // ─────────────────────────── show / parts ───────────────────────────

        private IEnumerator Right(Vector2 at)
        {
            _busy = true;
            var target = Target;
            if (target == "water") yield return Pour(TopOf(basin), towardsRight: true, Vector2.zero);
            else
            {
                // On the part itself, the nearest one of a pair.
                var spots = Spots(target);
                var spot = spots[0];
                foreach (var s in spots) if ((s - at).sqrMagnitude < (spot - at).sqrMagnitude) spot = s;
                if (target == "face") spot = at;
                // Water and clean sparkles on the part; no stars over the face.
                Splash(spot, 14);
                Twinkle(spot, 6);
                Point(spot);
            }
            HopChild(30f);
            if (_show != null)
            {
                // The word's sticker pops out beside the child.
                ShowSticker(target);
                yield return P.SayAndWait(P.NextPraise().clip, P.ArabicClip(target));
                yield return P.Wait(0.7f);
                _phase = Phase.Done;
                Diagnostics.Analytics.Log("game_body", ("game", P.Game.id), ("item", target), ("errors", _errors));
                P.Next();
                yield break;
            }
            LearnStore.Answer(P.ItemKey(target), LearnCheck.Recognise, _errors == 0);
            yield return P.SayAndWait(P.NextPraise().clip, P.ArabicClip(target));
            _errors = 0;
            _target++;
            _busy = false;
            if (Target == null) StartTowel();
            else SayPhase();
        }

        private void Wrong()
        {
            _errors++;
            Moves.Shake(child, P.TweenId);
            P.Say(P.PromptClip("try"), P.ArabicClip(Target));
            if (_errors >= 2) PointAtTarget();
        }

        private void ShowSticker(string item)
        {
            sticker.sprite = P.Picture(item);
            if (sticker.sprite == null) return;
            float d = _h * 0.36f, s = d * 0.72f;
            float aspect = sticker.sprite.rect.width / sticker.sprite.rect.height;
            sticker.rectTransform.sizeDelta = aspect >= 1 ? new Vector2(s, s / aspect) : new Vector2(s * aspect, s);
            var rt = stickerCard;
            rt.sizeDelta = new Vector2(d, d);
            var head = Face(0f, 0.55f);
            rt.anchoredPosition = new Vector2(child.anchoredPosition.x + child.rect.width * 0.5f + d * 0.55f, head.y);
            rt.gameObject.SetActive(true);
            DOTween.Kill(rt);
            rt.localScale = Vector3.zero;
            rt.localEulerAngles = new Vector3(0, 0, -8f);
            rt.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetId(P.TweenId);
            rt.DOLocalRotate(Vector3.zero, 0.45f).SetEase(Ease.OutBack).SetId(P.TweenId);
        }

        // ─────────────────────────── 1. «Бисмиллях» ───────────────────────────

        private void StartPhrase()
        {
            _phase = Phase.Bismillah;
            _said = false;
            bismillahRing.fillAmount = 0f;
            P.PopIn(bismillah);
            var prt = (RectTransform)bismillah.transform;
            DOTween.Kill(prt);
            prt.localScale = Vector3.one;
            prt.DOScale(1.04f, 0.7f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetDelay(0.4f).SetId(prt);
            P.StepRoutine(Listen());
        }

        /// <summary>The voice asks; the microphone ring fills while the child says it (two tries).</summary>
        private IEnumerator Listen()
        {
            yield return P.SayAndWait(P.PromptClip(GameVoice.WashBismillah));
            if (!LessonPermissions.UseMic) yield break; // a tap on the phrase does it
            _mic ??= new LessonMic();
            for (int attempt = 0; attempt < 2 && !_said && _phase == Phase.Bismillah; attempt++)
            {
                MicAttempt? result = null;
                var run = _mic.Listen(() => P.Paused, r => result = r);
                while (!_said && run.MoveNext())
                {
                    bismillahRing.fillAmount = Mathf.Min(0.95f, bismillahRing.fillAmount + _mic.Level * Time.unscaledDeltaTime * 3f);
                    yield return run.Current;
                }
                if (_said || _phase != Phase.Bismillah) { _mic.Stop(); yield break; }
                if (result == MicAttempt.Voice) { Said(); yield break; }
                if (result == MicAttempt.Failed) yield break;
                yield return P.SayAndWait(P.PromptClip(GameVoice.WashBismillah));
            }
        }

        private void Said()
        {
            if (_said || _busy) return;
            _said = true;
            _idle = 0;
            _mic?.Stop();
            var rt = (RectTransform)bismillah.transform;
            DOTween.Kill(rt);
            rt.localScale = Vector3.one;
            bismillahRing.DOFillAmount(1f, 0.25f).SetId(P.TweenId);
            rt.DOPunchScale(Vector3.one * 0.15f, 0.4f, 6).SetId(P.TweenId);
            P.Burst(rt, 12, 300f);
            HopChild(40f);
            P.StepRoutine(AfterBismillah());
        }

        private IEnumerator AfterBismillah()
        {
            _busy = true;
            yield return P.SayAndWait(P.ArabicClip(GameVoice.Bismillah));
            LessonPlayerScreen.SetShown(bismillah, false);
            _busy = false;
            _phase = Phase.Soap;
            Glow(soap);
            SayPhase();
        }

        // ─────────────────────────── 2. Soap ───────────────────────────

        private float SoapNeeded => _h * 0.6f;

        /// <summary>The soap near a hand makes bubbles there.</summary>
        private void SoapAt(Vector2 at, float step)
        {
            float reach = View.BodyWidth * 0.22f;
            if ((at - HandR).magnitude < reach) { _soapR += step; Foam(HandR, _bubblesR, _soapR); }
            if ((at - HandL).magnitude < reach) { _soapL += step; Foam(HandL, _bubblesL, _soapL); }
            if (_soapR >= SoapNeeded && _soapL >= SoapNeeded && _phase == Phase.Soap) P.StepRoutine(Soaped());
        }

        /// <summary>A bubble more on the hand every so often, up to a little cloud.</summary>
        private void Foam(Vector2 hand, List<RectTransform> list, float done)
        {
            int want = Mathf.Min(9, 1 + Mathf.FloorToInt(done / SoapNeeded * 8f));
            while (list.Count < want) list.Add(Bubble(hand));
        }

        private RectTransform Bubble(Vector2 hand)
        {
            var b = UnityEngine.Object.Instantiate(bubbleTemplate, fx);
            b.gameObject.SetActive(true);
            b.name = "Bubble";
            var rt = b.rectTransform;
            float r = View.BodyWidth * 0.09f;
            rt.anchoredPosition = hand + new Vector2(UnityEngine.Random.Range(-r, r), UnityEngine.Random.Range(-r * 0.8f, r * 1.1f));
            float size = _h * UnityEngine.Random.Range(0.035f, 0.07f);
            rt.sizeDelta = new Vector2(size, size);
            rt.localScale = Vector3.zero;
            rt.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetId(P.TweenId);
            rt.DOAnchorPosY(rt.anchoredPosition.y + size * 0.15f, 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(P.TweenId);
            return rt;
        }

        /// <summary>A tap on the soap: it rubs one hand, then the other, by itself.</summary>
        private IEnumerator AutoSoap()
        {
            _busy = true;
            var rt = soap.rectTransform;
            rt.SetAsLastSibling();
            fx.SetAsLastSibling();
            pad.transform.SetAsLastSibling();
            foreach (var hand in new[] { HandR, HandL })
            {
                yield return rt.DOAnchorPos(hand, 0.35f).SetEase(Ease.OutQuad).SetId(P.TweenId).WaitForCompletion();
                for (int i = 0; i < 6; i++)
                {
                    var to = hand + new Vector2(i % 2 == 0 ? 30f : -30f, (i % 3 - 1) * 14f);
                    yield return rt.DOAnchorPos(to, 0.1f).SetId(P.TweenId).WaitForCompletion();
                    SoapAt(to, SoapNeeded / 5f);
                }
            }
            if (_phase == Phase.Soap) yield return Soaped();
        }

        private IEnumerator Soaped()
        {
            if (_phase != Phase.Soap) yield break;
            _phase = Phase.Rinse;
            _busy = true;
            _held = null;
            GoHome(soap);
            HopChild(25f);
            yield return P.SayAndWait(P.NextPraise().clip);
            _busy = false;
            Glow(kumgan);
            SayPhase();
        }

        // ─────────────────────────── 3. Water: right hand first ───────────────────────────

        /// <summary>A tap on the kumgan: water on the right hand, then on the left.</summary>
        private IEnumerator RinseNext()
        {
            if (_phase != Phase.Rinse || _rinsed >= 2) yield break;
            _busy = true;
            bool right = _rinsed == 0;
            var hand = right ? HandR : HandL;
            var bubbles = right ? _bubblesR : _bubblesL;
            // From outside the figure: the right hand (left on screen) gets it from the left.
            yield return Pour(hand, towardsRight: right, hand, bubbles);
            _rinsed++;
            HopChild(25f);
            if (_rinsed == 1)
            {
                yield return P.SayAndWait(P.NextPraise().clip);
                _busy = false;
                SayPhase();
                yield break;
            }
            yield return P.SayAndWait(P.NextPraise().clip);
            _busy = false;
            _phase = Phase.Parts;
            _target = 0;
            SayPhase();
        }

        private static Vector2 TopOf(Image img)
        {
            var rt = img.rectTransform;
            return rt.anchoredPosition + new Vector2(0f, rt.sizeDelta.y * 0.3f);
        }

        /// <summary>
        /// The kumgan flies over <paramref name="at"/>, tilts, and a stream runs down onto it;
        /// <paramref name="wash"/> — bubbles there that wash away.
        /// </summary>
        private IEnumerator Pour(Vector2 at, bool towardsRight, Vector2 splashAt, List<RectTransform> wash = null)
        {
            var rt = kumgan.rectTransform;
            DOTween.Kill(rt);
            rt.SetAsLastSibling();
            fx.SetAsLastSibling();
            pad.transform.SetAsLastSibling();
            float flip = towardsRight ? 1f : -1f;
            float angle = -32f * flip;
            var size = rt.sizeDelta;
            var tipLocal = new Vector2((Spout.x - 0.5f) * size.x * flip, (0.5f - Spout.y) * size.y);
            var tip = (Vector2)(Quaternion.Euler(0, 0, angle) * tipLocal);
            float fall = _h * 0.17f;
            var pos = at + new Vector2(0f, fall) - tip;
            rt.DOScale(new Vector3(flip, 1f, 1f), 0.2f).SetId(P.TweenId);
            rt.DOJumpAnchorPos(pos, 60f, 1, 0.45f).SetEase(Ease.InOutQuad).SetId(P.TweenId);
            yield return rt.DOLocalRotate(new Vector3(0, 0, angle), 0.45f).SetEase(Ease.InOutQuad).SetId(P.TweenId).WaitForCompletion();

            // The stream.
            var s = stream.rectTransform;
            stream.gameObject.SetActive(true);
            stream.transform.SetAsLastSibling();
            pad.transform.SetAsLastSibling();
            s.pivot = new Vector2(0.5f, 1f);
            s.anchoredPosition = at + new Vector2(0f, fall);
            s.sizeDelta = new Vector2(_h * 0.022f, 0f);
            stream.color = Water;
            yield return s.DOSizeDelta(new Vector2(_h * 0.022f, fall), 0.15f).SetId(P.TweenId).WaitForCompletion();
            if (wash != null)
                foreach (var b in wash)
                {
                    var bt = b;
                    DOTween.Kill(bt);
                    bt.DOScale(0f, 0.25f).SetEase(Ease.InBack).SetDelay(UnityEngine.Random.Range(0f, 0.6f)).SetId(P.TweenId)
                        .OnComplete(() => { if (bt != null) UnityEngine.Object.Destroy(bt.gameObject); });
                }
            for (int i = 0; i < 5; i++)
            {
                Splash(splashAt == Vector2.zero ? at : splashAt, 4);
                yield return P.Wait(0.2f);
            }
            wash?.Clear();
            yield return s.DOSizeDelta(new Vector2(_h * 0.022f, 0f), 0.12f).SetId(P.TweenId).WaitForCompletion();
            stream.gameObject.SetActive(false);
            GoHome(kumgan);
            yield return P.Wait(0.3f);
        }

        // ─────────────────────────── 5. Towel ───────────────────────────

        private float TowelNeeded => _h * 1.5f;

        private void StartTowel()
        {
            _phase = Phase.Towel;
            _rub = 0;
            Glow(towel);
            SayPhase();
        }

        private void TowelAt(Vector2 at, float step)
        {
            var c = FromStage(child);
            var half = child.rect.size * 0.5f;
            if (Mathf.Abs(at.x - c.x) > half.x * 1.1f || Mathf.Abs(at.y - c.y) > half.y) return;
            float before = _rub;
            _rub += step;
            if (Mathf.FloorToInt(before / (_h * 0.25f)) != Mathf.FloorToInt(_rub / (_h * 0.25f))) Twinkle(at, 3);
            if (_rub >= TowelNeeded && _phase == Phase.Towel) P.StepRoutine(Dry());
        }

        /// <summary>A tap on the towel: it wipes the face and the hands by itself.</summary>
        private IEnumerator AutoTowel()
        {
            _busy = true;
            var rt = towel.rectTransform;
            rt.SetAsLastSibling();
            fx.SetAsLastSibling();
            pad.transform.SetAsLastSibling();
            var face = Face(0f, 0.4f);
            float fw = FaceW;
            var path = new[]
            {
                face + new Vector2(-fw * 0.3f, 0f), face + new Vector2(fw * 0.3f, 0f), face + new Vector2(-fw * 0.2f, -fw * 0.15f),
                face + new Vector2(fw * 0.25f, -fw * 0.1f), HandR, HandL,
            };
            foreach (var to in path)
            {
                yield return rt.DOAnchorPos(to, 0.22f).SetEase(Ease.InOutSine).SetId(P.TweenId).WaitForCompletion();
                Twinkle(to, 3);
            }
            _rub = TowelNeeded;
            yield return Dry();
        }

        private IEnumerator Dry()
        {
            if (_phase != Phase.Towel) yield break;
            _phase = Phase.Done;
            _busy = true;
            _held = null;
            GoHome(towel);
            // Clean and shining.
            // Sparkles all over, around the figure rather than on the face.
            var c = FromStage(child);
            var half = child.rect.size * 0.5f;
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                Twinkle(c + new Vector2(Mathf.Cos(a) * half.x * 0.95f, Mathf.Sin(a) * half.y * 0.85f), 3);
            }
            HopChild(90f);
            yield return P.SayAndWait(P.PromptClip(GameVoice.WashDone));
            Diagnostics.Analytics.Log("game_wash", ("game", P.Game.id), ("items", _wash.items.Count));
            P.StepRoutine(P.NextAfter(0.6f));
        }

        // ─────────────────────────── effects ───────────────────────────

        /// <summary>Drops jump out of <paramref name="at"/> and fall away.</summary>
        private void Splash(Vector2 at, int count)
        {
            // A soft ring of water spreads where it lands.
            var ring = Dot("Ripple", at, _h * 0.05f, new Color(Water.r, Water.g, Water.b, 0.45f));
            var ringGo = ring.gameObject;
            DOTween.Sequence().SetId(P.TweenId)
                .Append(ring.rectTransform.DOScale(2.4f, 0.45f).SetEase(Ease.OutQuad))
                .Join(ring.DOFade(0f, 0.45f))
                .OnComplete(() => UnityEngine.Object.Destroy(ringGo));
            for (int i = 0; i < count; i++)
            {
                var d = Dot("Drop", at, _h * UnityEngine.Random.Range(0.016f, 0.03f), Water);
                var rt = d.rectTransform;
                var go = d.gameObject;
                float side = UnityEngine.Random.Range(-1f, 1f) * _h * 0.12f;
                DOTween.Sequence().SetId(P.TweenId)
                    .Append(rt.DOJumpAnchorPos(at + new Vector2(side, -_h * UnityEngine.Random.Range(0.08f, 0.16f)), _h * 0.05f, 1, 0.55f).SetEase(Ease.Linear))
                    .Insert(0.35f, d.DOFade(0f, 0.2f))
                    .OnComplete(() => UnityEngine.Object.Destroy(go));
            }
        }

        /// <summary>Little white sparkles that blink and go: clean.</summary>
        private void Twinkle(Vector2 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = at + UnityEngine.Random.insideUnitCircle * _h * 0.06f;
                var d = Dot("Sparkle", p, _h * UnityEngine.Random.Range(0.035f, 0.06f), new Color(1f, 0.95f, 0.62f), sparkleTemplate);
                var rt = d.rectTransform;
                rt.localScale = Vector3.zero;
                rt.localEulerAngles = new Vector3(0, 0, UnityEngine.Random.Range(-20f, 20f));
                var go = d.gameObject;
                DOTween.Sequence().SetId(P.TweenId)
                    .AppendInterval(UnityEngine.Random.Range(0f, 0.25f))
                    .Append(rt.DOScale(1.3f, 0.18f).SetEase(Ease.OutBack))
                    .Append(rt.DOScale(0f, 0.3f).SetEase(Ease.InQuad))
                    .OnComplete(() => UnityEngine.Object.Destroy(go));
            }
        }

        private Image Dot(string name, Vector2 at, float size, Color color, Image template = null)
        {
            var d = UnityEngine.Object.Instantiate(template != null ? template : dotTemplate, fx);
            d.gameObject.SetActive(true);
            d.name = name;
            d.color = color;
            d.raycastTarget = false;
            var rt = d.rectTransform;
            rt.anchoredPosition = at;
            rt.sizeDelta = new Vector2(size, size);
            return d;
        }

        /// <summary>«Me next»: the thing to use breathes until it is taken.</summary>
        private void Glow(Image img)
        {
            var rt = img.rectTransform;
            DOTween.Kill(rt);
            rt.localScale = Vector3.one;
            rt.DOScale(1.07f, 0.6f).SetLoops(4, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(P.TweenId);
        }

        private void GoHome(Image img)
        {
            if (!_home.TryGetValue(img, out var home)) return;
            var rt = img.rectTransform;
            DOTween.Kill(rt);
            rt.DOAnchorPos(home.pos, 0.4f).SetEase(Ease.OutQuad).SetId(P.TweenId);
            rt.DOLocalRotate(Vector3.zero, 0.3f).SetId(P.TweenId);
            rt.DOScale(Vector3.one, 0.25f).SetId(P.TweenId)
                .OnComplete(() => { if (rt != null) rt.SetSiblingIndex(home.index); });
        }

        private void Point(Vector2 at)
        {
            marker.anchoredPosition = at;
            marker.sizeDelta = Vector2.one * 10f;
        }

        private void PointAtTarget()
        {
            switch (_phase)
            {
                case Phase.Bismillah: P.PointAt((RectTransform)bismillah.transform); return;
                case Phase.Soap: P.PointAt(soap.rectTransform); return;
                case Phase.Rinse: P.PointAt(kumgan.rectTransform); return;
                case Phase.Towel: P.PointAt(towel.rectTransform); return;
            }
            var target = Target;
            if (target == null) return;
            if (target == "water") { P.PointAt(kumgan.rectTransform); return; }
            Point(Spots(target)[0]);
            P.PointAt(marker);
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

        private void SayPhase()
        {
            switch (_phase)
            {
                case Phase.Show:
                    P.Say(P.ItemClip(GameVoice.Find(_show.item)), P.ArabicClip(_show.item));
                    break;
                case Phase.Bismillah: P.Say(P.PromptClip(GameVoice.WashBismillah)); break;
                case Phase.Soap: P.Say(P.PromptClip(GameVoice.WashSoap)); break;
                case Phase.Rinse: P.Say(P.PromptClip(_rinsed == 0 ? GameVoice.WashRight : GameVoice.WashLeft)); break;
                case Phase.Parts:
                    if (Target != null)
                        P.Say(P.PromptClip(Target == "water" ? GameVoice.WashWhere : GameVoice.WashPart), P.ArabicClip(Target));
                    break;
                case Phase.Towel: P.Say(P.PromptClip(GameVoice.WashTowel)); break;
            }
        }

        /// <summary>Seven seconds without a touch: the pointing hand shows what to do.</summary>
        private IEnumerator Watch()
        {
            _idle = 0;
            while (_phase != Phase.Done)
            {
                if (!P.Paused && !_busy && _held == null) _idle += Time.unscaledDeltaTime;
                if (_idle > 7f)
                {
                    _idle = 0;
                    PointAtTarget();
                    if (_phase != Phase.Bismillah) SayPhase();
                }
                yield return null;
            }
        }

        private void Clear()
        {
            if (fx != null)
                for (int i = fx.childCount - 1; i >= 0; i--)
                {
                    var c = fx.GetChild(i);
                    if (c != dotTemplate.transform && c != bubbleTemplate.transform && c != sparkleTemplate.transform)
                        UnityEngine.Object.Destroy(c.gameObject);
                }
            _bubblesR.Clear();
            _bubblesL.Clear();
            _held = null;
        }

        public override void End()
        {
            _phase = Phase.Done;
            _mic?.Dispose();
            _mic = null;
            if (child != null) DOTween.Kill(child);
            if (bismillah != null) DOTween.Kill(bismillah.transform);
            Clear();
        }
    }
}
