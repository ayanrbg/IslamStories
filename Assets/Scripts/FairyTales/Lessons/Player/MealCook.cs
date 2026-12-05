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
    // ─────────────────────────── «Дастархан»: готовим баурсаки ───────────────────────────

    /// <summary>
    /// Cooking baursaks in the kitchen, a part of the meal (<see cref="MealStepView"/>), the way
    /// Speech Blubs cooks pizza: big objects on the table, one short gesture each, something
    /// always happens under the finger. The child (with their own face) stands on the left
    /// and hops at every success.
    ///
    ///  1. Knead: rub the dough ball — it squishes after the finger, flour puffs, it grows.
    ///  2. Roll: drag the rolling pin left and right — the ball flattens into a sheet.
    ///  3. Cut: slide along the two dashed lines (or tap one) — four pieces pop apart.
    ///  4. Fry: tap or drag each piece into the kazan — it sizzles and puffs up golden;
    ///     then all of them jump onto a plate.
    ///  5. Sugar: move the sieve over the plate — powdered sugar falls on the baursaks.
    /// No wrong moves anywhere; after 7 s without a touch the hand shows what to do.
    /// Everything is laid out in code from the safe area, so long phones and iPads fit.
    /// </summary>
    [Serializable]
    public class MealCook
    {
        /// <summary>The kitchen background, behind the child; fades in over the room.</summary>
        public CanvasGroup kitchen;
        public Image background;
        public AspectRatioFitter backgroundFit;
        /// <summary>
        /// The front of the background's table (art/kitchen_front: its bottom strip), over the child and
        /// under the cooking things: the child stands behind the table, not on it.
        /// </summary>
        public Image front;
        /// <summary>The cooking things, in front of the child; centre anchors.</summary>
        public RectTransform stage;
        public CanvasGroup stageGroup;
        /// <summary>Takes every touch on the stage.</summary>
        public TracePad pad;
        public Image board, dough, sheet, pin, kazan, serve, sieve;
        /// <summary>The dashed lines to cut along and the cuts themselves (filled images).</summary>
        public RectTransform guideV, guideH;
        public Image cutV, cutH;
        public Image pieceTemplate;
        /// <summary>A soft white dot: flour, bubbles, sugar.</summary>
        public Image dotTemplate;
        public RectTransform fx;

        private enum Stage { Knead, Roll, Cut, Fry, Serve, Sugar, Finish, Done }

        private class Piece
        {
            public RectTransform rt;
            public Image img;
            public Image sugarImg;
            public Vector2 home;
            public bool inPot, fried;
            public float sugar;
        }

        /// <summary>Finger travel to finish: kneading (design units at full size), rolling (in pin reaches: ~5 swipes).</summary>
        private const float KneadTravelFull = 2600f, RollReaches = 9f;
        private const float Idle = 7f;

        private LessonPlayerScreen P;
        private RectTransform _child;
        private Action<float> _hop;
        private Stage _stage;
        private bool _busy;
        private float _idle;
        private readonly List<Piece> _pieces = new();
        private readonly List<GameObject> _spawned = new();

        // Layout, from the stage size.
        private float _k, _base, _x0, _avail;
        private Vector2 _boardHome, _kazanHome, _serveHome;

        // Finger.
        private bool _touching;
        private Vector2 _finger, _downAt;
        private float _travel;
        private float _wobble;
        private float _flourAt;
        private Piece _held;
        private Vector2 _heldFrom;
        private readonly List<Vector2> _path = new();
        private bool _cutVDone, _cutHDone;
        private float _sugarAt;

        public void Bind(LessonPlayerScreen player, RectTransform child)
        {
            P = player;
            _child = child;
            pieceTemplate.gameObject.SetActive(false);
            dotTemplate.gameObject.SetActive(false);
            pad.Down += OnDown;
            pad.Drag += OnDrag;
            pad.Up += OnUp;
            Hide();
        }

        /// <summary>The game has everything cooking needs.</summary>
        public bool Ready(LessonPlayerScreen p)
        {
            foreach (var n in new[] { "kitchen", "board", "dough", "dough_sheet", "rolling_pin", "baursak_raw", "baursak", "baursak_sugar", "kazan", "sieve" })
                if (p.GameSprite(n) == null) return false;
            return true;
        }

        public void Hide()
        {
            kitchen.alpha = 0f;
            kitchen.gameObject.SetActive(false);
            stageGroup.alpha = 0f;
            stage.gameObject.SetActive(false);
        }

        // ─────────────────────────── run ───────────────────────────

        /// <summary>The whole cooking, from the kitchen fading in to the sugared baursaks.</summary>
        public IEnumerator Run(Action<float> hop)
        {
            _hop = hop;
            Clear();
            Setup();
            kitchen.gameObject.SetActive(true);
            stage.gameObject.SetActive(true);
            kitchen.DOFade(1f, 0.5f).SetId(P.TweenId);
            stageGroup.DOFade(1f, 0.5f).SetId(P.TweenId);
            stageGroup.blocksRaycasts = true;
            Canvas.ForceUpdateCanvases();
            PlaceFront();

            // The board slides in with the dough on it.
            Enter(board.rectTransform, _boardHome, new Vector2(0, -900f), 0.1f);
            Enter(dough.rectTransform, DoughHome, new Vector2(0, -900f), 0.18f);
            yield return P.Wait(0.7f);
            _stage = Stage.Knead;
            SayPrompt();
            var watch = P.StepRoutine(Watch());
            while (_stage != Stage.Done) { Animate(); yield return null; }
            P.StopCoroutine(watch);
        }

        private void Setup()
        {
            var r = stage.rect;
            float w = r.width, h = r.height;
            float childRight = ToStage(_child, new Vector2(0.5f, 0f)).x;
            float left = childRight + 30f, right = w / 2f - 50f;
            _avail = right - left;
            _x0 = (left + right) / 2f;
            _k = Mathf.Clamp(_avail / 1150f, 0.82f, 1.05f);
            _base = -0.36f * h; // where things stand: on the kitchen table of the background

            background.sprite = P.GameSprite("kitchen");
            if (background.sprite != null) backgroundFit.aspectRatio = background.sprite.rect.width / background.sprite.rect.height;

            // Board and sheet are drawn from above: squashed, they lie on the table.
            Set(board, "board", 640f, 0.5f);
            Set(dough, "dough", 300f);
            Set(sheet, "dough_sheet", 540f, 0.56f);
            Set(pin, "rolling_pin", 520f);
            Set(kazan, "kazan", 500f);
            Set(serve, "plate", 440f, 0.62f);
            Set(sieve, "sieve", 230f);

            _boardHome = new Vector2(_x0, -0.33f * h);
            _kazanHome = new Vector2(_x0 + _avail * 0.23f, _base + Size(kazan).y * 0.5f - 30f * _k);
            _serveHome = new Vector2(_x0 - _avail * 0.2f, -0.33f * h);

            foreach (var img in new[] { board, dough, sheet, pin, kazan, serve, sieve })
            {
                DOTween.Kill(img.rectTransform);
                img.gameObject.SetActive(false);
                img.rectTransform.localScale = Vector3.one;
                img.rectTransform.localEulerAngles = Vector3.zero;
                img.color = Color.white;
            }
            sheet.color = new Color(1, 1, 1, 0);

            // The cut lines across the sheet's middle.
            var sh = Size(sheet);
            Line(guideV, cutV, new Vector2(18f, sh.y * 0.86f));
            Line(guideH, cutH, new Vector2(sh.x * 0.86f, 18f));
            cutV.fillMethod = Image.FillMethod.Vertical;
            cutH.fillMethod = Image.FillMethod.Horizontal;
            _cutVDone = _cutHDone = false;
            _travel = _wobble = 0f;
            _busy = false;
            _held = null;
            _touching = false;
        }

        /// <summary>The ball sits on the board; the sheet lies on it.</summary>
        private float KneadTravel => KneadTravelFull * _k;
        private float RollTravel => RollReaches * Size(sheet).x * 0.32f;

        private Vector2 DoughHome => _boardHome + new Vector2(0, Size(dough).y * 0.4f);
        private Vector2 SheetHome => _boardHome + new Vector2(0, 6f * _k);

        /// <summary>The table front over the background's own table, wherever the background's fit put it.</summary>
        private void PlaceFront()
        {
            front.sprite = P.GameSprite("kitchen_front");
            front.enabled = front.sprite != null;
            if (front.sprite == null) return;
            var corners = new Vector3[4];
            background.rectTransform.GetWorldCorners(corners);
            Vector2 bl = (Vector2)stage.InverseTransformPoint(corners[0]) - stage.rect.center;
            Vector2 tr = (Vector2)stage.InverseTransformPoint(corners[2]) - stage.rect.center;
            float w = tr.x - bl.x, h = (tr.y - bl.y) * front.sprite.rect.height / FullHeight(front.sprite);
            var rt = front.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2((bl.x + tr.x) / 2f, bl.y + h / 2f);
        }

        /// <summary>The background's height at the front strip's width (the strip is cut from it).</summary>
        private float FullHeight(Sprite strip) => background.sprite != null
            ? strip.rect.width * background.sprite.rect.height / background.sprite.rect.width
            : strip.rect.height;

        private void Set(Image img, string art, float width, float squash = 1f)
        {
            img.sprite = P.GameSprite(art);
            img.preserveAspect = squash >= 1f;
            var s = img.sprite;
            float aspect = (s != null ? s.rect.height / s.rect.width : 1f) * squash;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.sizeDelta = new Vector2(width * _k, width * _k * aspect);
        }

        private static Vector2 Size(Image img) => img.rectTransform.sizeDelta;

        private void Line(RectTransform guide, Image cut, Vector2 size)
        {
            guide.anchorMin = guide.anchorMax = new Vector2(0.5f, 0.5f);
            guide.sizeDelta = size;
            guide.gameObject.SetActive(false);
            cut.rectTransform.anchorMin = cut.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            cut.rectTransform.sizeDelta = size;
            cut.type = Image.Type.Filled;
            cut.fillAmount = 0f;
            cut.gameObject.SetActive(false);
            // Dashes along the guide: every other child shown, built by the builder.
        }

        private void Enter(RectTransform rt, Vector2 home, Vector2 from, float delay)
        {
            rt.gameObject.SetActive(true);
            rt.anchoredPosition = home + from;
            rt.DOAnchorPos(home, 0.55f).SetEase(Ease.OutBack).SetDelay(delay).SetId(rt);
        }

        // ─────────────────────────── voice ───────────────────────────

        public void SayPrompt()
        {
            var key = _stage switch
            {
                Stage.Knead => GameVoice.CookKnead,
                Stage.Roll => GameVoice.CookRoll,
                Stage.Cut => GameVoice.CookCut,
                Stage.Fry => GameVoice.CookFry,
                Stage.Sugar => GameVoice.CookSugar,
                _ => null,
            };
            if (key != null) P.Say(P.PromptClip(key));
        }

        private IEnumerator Watch()
        {
            _idle = 0f;
            while (_stage != Stage.Done)
            {
                if (!P.Paused && !_busy && !_touching) _idle += Time.unscaledDeltaTime;
                if (_idle > Idle)
                {
                    _idle = 0f;
                    var target = HintTarget();
                    if (target != null) P.PointAt(target);
                    SayPrompt();
                }
                yield return null;
            }
        }

        private RectTransform HintTarget()
        {
            switch (_stage)
            {
                case Stage.Knead: return dough.rectTransform;
                case Stage.Roll: return pin.rectTransform;
                case Stage.Cut: return !_cutVDone ? guideV : guideH;
                case Stage.Fry:
                    foreach (var p in _pieces) if (!p.inPot) return p.rt;
                    return null;
                case Stage.Sugar: return sieve.rectTransform;
                default: return null;
            }
        }

        // ─────────────────────────── finger ───────────────────────────

        private Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(stage, e.position, e.pressEventCamera, out var p);
            return p - stage.rect.center;
        }

        private void OnDown(PointerEventData e)
        {
            _idle = 0f;
            if (P.Paused || _busy) return;
            _touching = true;
            _finger = _downAt = Local(e);
            _path.Clear();
            _path.Add(_finger);
            if (_stage == Stage.Fry)
            {
                _held = null;
                foreach (var p in _pieces)
                    if (!p.inPot && Near(p.rt, _finger, 1.25f)) { _held = p; break; }
                if (_held != null)
                {
                    DOTween.Kill(_held.rt);
                    _heldFrom = _held.rt.anchoredPosition;
                    _held.rt.SetAsLastSibling();
                    _held.rt.DOScale(1.12f, 0.12f).SetId(P.TweenId);
                }
            }
            if (_stage == Stage.Sugar) MoveSieve(_finger, 0.15f);
        }

        private void OnDrag(PointerEventData e)
        {
            if (!_touching) return;
            _idle = 0f;
            if (P.Paused || _busy) return;
            var now = Local(e);
            var delta = now - _finger;
            _finger = now;
            _path.Add(now);
            switch (_stage)
            {
                case Stage.Knead: Knead(delta); break;
                case Stage.Roll: Roll(delta); break;
                case Stage.Fry:
                    if (_held != null) _held.rt.anchoredPosition = now;
                    break;
                case Stage.Sugar: Sprinkle(delta); break;
            }
        }

        private void OnUp(PointerEventData e)
        {
            if (!_touching) return;
            _touching = false;
            if (P.Paused || _busy) { DropHeld(false); return; }
            var up = Local(e);
            bool tap = (up - _downAt).magnitude < 30f;
            switch (_stage)
            {
                case Stage.Cut: TryCut(tap); break;
                case Stage.Fry:
                    if (_held == null) break;
                    if (tap || Near(kazan.rectTransform, up, 1.1f)) { var p = _held; _held = null; P.StepRoutine(Fry(p)); }
                    else DropHeld(true);
                    break;
                case Stage.Sugar:
                    if (tap) Sprinkle(Vector2.right * 60f); // a tap shakes the sieve once
                    break;
            }
        }

        private void DropHeld(bool home)
        {
            if (_held == null) return;
            var p = _held;
            _held = null;
            DOTween.Kill(p.rt);
            p.rt.DOAnchorPos(home ? p.home : _heldFrom, 0.3f).SetEase(Ease.OutQuad).SetId(P.TweenId);
            p.rt.DOScale(1f, 0.2f).SetId(P.TweenId);
        }

        // ─────────────────────────── 1. Knead ───────────────────────────

        private void Knead(Vector2 delta)
        {
            if (!Near(dough.rectTransform, _finger, 1.35f)) return;
            _travel += delta.magnitude;
            _wobble = Mathf.Min(1f, _wobble + delta.magnitude / 160f);
            if (_travel - _flourAt > 140f) { _flourAt = _travel; Flour(_finger); }
            if (_travel >= KneadTravel) P.StepRoutine(Kneaded());
        }

        private IEnumerator Kneaded()
        {
            _busy = true;
            _touching = false;
            _wobble = 0f;
            var rt = dough.rectTransform;
            DOTween.Kill(rt);
            rt.localScale = Vector3.one;
            rt.DOAnchorPos(DoughHome, 0.2f).SetId(rt);
            rt.DOPunchScale(new Vector3(0.18f, -0.12f, 0), 0.5f, 6).SetId(rt);
            P.Burst(rt, 10, 320f * _k);
            _hop(50f);
            yield return P.SayAndWait(P.NextPraise().clip);

            // The rolling pin comes down onto the dough.
            _stage = Stage.Roll;
            _travel = 0f;
            var prt = pin.rectTransform;
            prt.SetAsLastSibling();
            Enter(prt, PinAt(0f), new Vector2(0, 700f), 0f);
            yield return P.Wait(0.5f);
            _busy = false;
            SayPrompt();
        }

        // ─────────────────────────── 2. Roll ───────────────────────────

        private void Roll(Vector2 delta)
        {
            var prt = pin.rectTransform;
            float reach = Size(sheet).x * 0.32f;
            var home = PinAt(Mathf.Clamp01(_travel / RollTravel));
            float x = Mathf.Clamp(_finger.x - home.x, -reach, reach);
            float moved = Mathf.Abs(x - (prt.anchoredPosition.x - home.x));
            DOTween.Kill(prt);
            _travel += moved;
            prt.anchoredPosition = new Vector2(home.x + x, PinAt(Mathf.Clamp01(_travel / RollTravel)).y);
            if (moved > 1f && _travel - _flourAt > 260f) { _flourAt = _travel; Flour(prt.anchoredPosition + new Vector2(0, -30f * _k)); }
            Flatten(Mathf.Clamp01(_travel / RollTravel));
            if (_travel >= RollTravel) P.StepRoutine(Rolled());
        }

        /// <summary>The pin lies on the dough: high on the ball, low on the sheet.</summary>
        private Vector2 PinAt(float t) => new(SheetHome.x, Mathf.Lerp(DoughHome.y, SheetHome.y + 10f * _k, t));

        /// <summary>The ball spreads and fades, the sheet grows in its place.</summary>
        private void Flatten(float t)
        {
            var d = dough.rectTransform;
            d.localScale = new Vector3(1f + 0.45f * t, 1f - 0.55f * t, 1f);
            d.anchoredPosition = Vector2.Lerp(DoughHome, SheetHome, t);
            dough.color = new Color(1, 1, 1, 1f - Smooth(0.45f, 0.85f, t));
            if (!sheet.gameObject.activeSelf)
            {
                sheet.gameObject.SetActive(true);
                sheet.rectTransform.anchoredPosition = SheetHome;
                sheet.rectTransform.SetSiblingIndex(dough.rectTransform.GetSiblingIndex());
            }
            sheet.color = new Color(1, 1, 1, Smooth(0.3f, 0.7f, t));
            float s = Mathf.Lerp(0.55f, 1f, t);
            sheet.rectTransform.localScale = new Vector3(s, s, 1f);
        }

        private IEnumerator Rolled()
        {
            _busy = true;
            _touching = false;
            Flatten(1f);
            dough.gameObject.SetActive(false);
            var prt = pin.rectTransform;
            DOTween.Kill(prt);
            prt.DOAnchorPos(prt.anchoredPosition + new Vector2(0, 800f), 0.5f).SetEase(Ease.InBack).SetId(prt)
                .OnComplete(() => pin.gameObject.SetActive(false));
            sheet.rectTransform.DOPunchScale(Vector3.one * 0.08f, 0.4f, 6).SetId(P.TweenId);
            P.Burst(sheet.rectTransform, 10, 360f * _k);
            _hop(50f);
            yield return P.SayAndWait(P.NextPraise().clip);

            // Two dashed lines to cut along.
            _stage = Stage.Cut;
            foreach (var g in new[] { guideV, guideH })
            {
                g.anchoredPosition = SheetHome;
                g.SetAsLastSibling();
                g.gameObject.SetActive(true);
                g.localScale = Vector3.zero;
                g.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetId(g)
                    .OnComplete(() => g.DOScale(1.05f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(g));
            }
            foreach (var c in new[] { cutV, cutH })
            {
                c.rectTransform.anchoredPosition = SheetHome;
                c.rectTransform.SetAsLastSibling();
            }
            _busy = false;
            SayPrompt();
        }

        // ─────────────────────────── 3. Cut ───────────────────────────

        private void TryCut(bool tap)
        {
            var c = SheetHome;
            var sh = Size(sheet) * 0.5f;
            float near = 80f * _k;
            // How well the finger went along each line: a slide along most of it, or a tap on it.
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            float dV = 0f, dH = 0f;
            foreach (var p in _path)
            {
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                dV += Mathf.Abs(p.x - c.x);
                dH += Mathf.Abs(p.y - c.y);
            }
            dV /= _path.Count;
            dH /= _path.Count;
            bool inside = _path.TrueForAll(p => Mathf.Abs(p.x - c.x) < sh.x + near && Mathf.Abs(p.y - c.y) < sh.y + near);
            if (!inside && tap) return;
            bool alongV = !_cutVDone && dV < near && (tap || maxY - minY > sh.y * 0.7f);
            bool alongH = !_cutHDone && dH < near && (tap || maxX - minX > sh.x * 0.7f);
            if (alongV && alongH) { if (dV < dH) alongH = false; else alongV = false; }
            if (alongV) P.StepRoutine(Cut(true, _path[0].y > _path[^1].y));
            else if (alongH) P.StepRoutine(Cut(false, _path[0].x < _path[^1].x));
        }

        private IEnumerator Cut(bool vertical, bool forward)
        {
            _busy = true;
            if (vertical) _cutVDone = true; else _cutHDone = true;
            var guide = vertical ? guideV : guideH;
            var cut = vertical ? cutV : cutH;
            DOTween.Kill(guide);
            guide.gameObject.SetActive(false);
            cut.gameObject.SetActive(true);
            // Fill from where the finger started: top-down or left-right (or back).
            cut.fillOrigin = vertical ? (forward ? 1 : 0) : (forward ? 0 : 1);
            cut.fillAmount = 0f;
            cut.DOFillAmount(1f, 0.25f).SetEase(Ease.OutQuad).SetId(P.TweenId);
            sheet.rectTransform.DOPunchScale(new Vector3(0.03f, -0.03f, 0), 0.3f, 6).SetId(P.TweenId);
            yield return P.Wait(0.25f);
            P.Burst(cut.rectTransform, 6, 200f * _k);
            if (!(_cutVDone && _cutHDone)) { _busy = false; yield break; }

            // Both cuts: the sheet falls apart into four pieces.
            yield return P.Wait(0.3f);
            sheet.gameObject.SetActive(false);
            cutV.gameObject.SetActive(false);
            cutH.gameObject.SetActive(false);
            var c = SheetHome;
            var q = Size(sheet) * 0.25f;
            int i = 0;
            // Two rows standing on the board: the back one higher, the front one over it.
            foreach (var (sx, sy) in new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) })
            {
                var piece = AddPiece(c + new Vector2(sx * q.x, sy * q.y));
                var spread = c + new Vector2(sx * (sy > 0 ? 72f : 86f) * _k, sy > 0 ? 40f * _k : -22f * _k);
                piece.home = spread;
                piece.rt.localScale = Vector3.one * 0.85f;
                piece.rt.DOAnchorPos(spread, 0.4f).SetEase(Ease.OutBack).SetDelay(i * 0.04f).SetId(P.TweenId);
                piece.rt.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetDelay(i * 0.04f).SetId(P.TweenId);
                i++;
            }
            P.Burst(board.rectTransform, 10, 380f * _k);
            _hop(60f);
            yield return P.SayAndWait(P.NextPraise().clip);

            // The kazan comes; the board with the pieces moves aside.
            _stage = Stage.Fry;
            var boardTo = new Vector2(_x0 - _avail * 0.22f, _boardHome.y);
            board.rectTransform.DOAnchorPos(boardTo, 0.5f).SetEase(Ease.InOutQuad).SetId(P.TweenId);
            board.rectTransform.DOScale(0.82f, 0.5f).SetId(P.TweenId);
            foreach (var p in _pieces)
            {
                // Closer together on the smaller board.
                p.home = boardTo + (p.home - _boardHome) * 0.82f;
                p.rt.DOAnchorPos(p.home, 0.5f).SetEase(Ease.InOutQuad).SetId(P.TweenId);
            }
            Enter(kazan.rectTransform, _kazanHome, new Vector2(900f, 0), 0.1f);
            yield return P.Wait(0.7f);
            _busy = false;
            SayPrompt();
        }

        private Piece AddPiece(Vector2 at)
        {
            var img = UnityEngine.Object.Instantiate(pieceTemplate, stage);
            img.gameObject.SetActive(true);
            img.name = "Baursak";
            img.sprite = P.GameSprite("baursak_raw");
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(128f, 128f) * _k;
            fx.SetAsLastSibling(); // flour, bubbles and sugar over the pieces
            rt.anchoredPosition = at;
            var sugarImg = rt.GetChild(0).GetComponent<Image>();
            sugarImg.sprite = P.GameSprite("baursak_sugar");
            sugarImg.preserveAspect = true;
            sugarImg.color = new Color(1, 1, 1, 0);
            var p = new Piece { rt = rt, img = img, sugarImg = sugarImg, home = at };
            _pieces.Add(p);
            _spawned.Add(img.gameObject);
            return p;
        }

        // ─────────────────────────── 4. Fry ───────────────────────────

        /// <summary>Where the pieces float: a row across the oil (the oil is the upper part of the pot).</summary>
        private Vector2 OilSpot(int i)
        {
            var size = Size(kazan);
            var oil = _kazanHome + new Vector2(0, size.y * 0.17f);
            float x = (i - 1.5f) * size.x * 0.13f;
            float y = (i % 2 == 0 ? 1 : -1) * size.y * 0.03f;
            return oil + new Vector2(x, y);
        }

        private IEnumerator Fry(Piece p)
        {
            int slot = 0;
            foreach (var o in _pieces) if (o.inPot) slot++;
            p.inPot = true;
            DOTween.Kill(p.rt);
            var spot = OilSpot(slot);
            p.rt.SetAsLastSibling();
            p.rt.DOJumpAnchorPos(spot, 160f * _k, 1, 0.45f).SetEase(Ease.Linear).SetId(P.TweenId);
            p.rt.DOScale(0.75f, 0.45f).SetId(P.TweenId);
            yield return P.Wait(0.45f);

            // Splash, then it sizzles: bubbles, a little bob.
            Splash(spot);
            kazan.rectTransform.DOPunchScale(new Vector3(0.03f, -0.03f, 0), 0.3f, 6).SetId(P.TweenId);
            p.rt.DOPunchRotation(new Vector3(0, 0, 8f), 1.4f, 10).SetId(P.TweenId);
            for (float t = 0; t < 1.5f; t += 0.1f)
            {
                Bubble(spot + new Vector2(UnityEngine.Random.Range(-55f, 55f), UnityEngine.Random.Range(-10f, 15f)) * _k);
                yield return P.Wait(0.1f);
            }
            // Puffed up golden.
            p.img.sprite = P.GameSprite("baursak");
            p.fried = true;
            p.rt.localEulerAngles = Vector3.zero;
            p.rt.DOPunchScale(Vector3.one * 0.35f, 0.45f, 5).SetId(P.TweenId);
            P.Burst(p.rt, 6, 180f * _k);
            _hop(25f);
            foreach (var o in _pieces) if (!o.fried) yield break;
            if (_stage != Stage.Fry) yield break;
            _stage = Stage.Serve;
            P.StepRoutine(ServeAll());
        }

        private IEnumerator ServeAll()
        {
            _busy = true;
            yield return P.Wait(0.5f);
            P.Say(P.NextPraise().clip);
            // The board goes, a plate comes, the baursaks jump onto it one by one.
            board.rectTransform.DOAnchorPos(board.rectTransform.anchoredPosition + new Vector2(-1500f, 0), 0.5f).SetEase(Ease.InBack).SetId(P.TweenId);
            Enter(serve.rectTransform, _serveHome, new Vector2(-1500f, 0), 0.25f);
            yield return P.Wait(0.8f);
            board.gameObject.SetActive(false);
            for (int i = 0; i < _pieces.Count; i++)
            {
                var p = _pieces[i];
                p.home = _serveHome + PlateSlot(i, Size(serve).x);
                p.rt.SetAsLastSibling();
                p.rt.DOJumpAnchorPos(p.home, 220f * _k, 1, 0.5f).SetId(P.TweenId);
                p.rt.DOScale(1f, 0.5f).SetId(P.TweenId);
                yield return P.Wait(0.22f);
            }
            yield return P.Wait(0.5f);
            _hop(50f);
            // The kazan goes; the plate with the baursaks moves to the middle for the sugar.
            kazan.rectTransform.DOAnchorPos(_kazanHome + new Vector2(1500f, 0), 0.5f).SetEase(Ease.InBack).SetId(P.TweenId);
            var to = new Vector2(_x0, _serveHome.y);
            var shift = to - _serveHome;
            serve.rectTransform.DOAnchorPos(to, 0.5f).SetEase(Ease.InOutQuad).SetId(P.TweenId);
            foreach (var p in _pieces)
            {
                p.home += shift;
                p.rt.DOAnchorPos(p.home, 0.5f).SetEase(Ease.InOutQuad).SetId(P.TweenId);
            }
            _serveHome = to;
            yield return P.Wait(0.6f);
            kazan.gameObject.SetActive(false);

            // The sieve with sugar drops in above the plate.
            _stage = Stage.Sugar;
            var srt = sieve.rectTransform;
            srt.SetAsLastSibling();
            srt.SetAsLastSibling();
            fx.SetAsLastSibling();
            Enter(srt, SieveFor(_serveHome + new Vector2(-Size(serve).x * 0.3f, 250f * _k)), new Vector2(0, 700f), 0f);
            yield return P.Wait(0.5f);
            _busy = false;
            SayPrompt();
        }

        /// <summary>Four baursaks on a plate: two in front, two behind.</summary>
        public static Vector2 PlateSlot(int i, float plateWidth)
        {
            var slots = new[] { new Vector2(-0.14f, 0.13f), new Vector2(0.14f, 0.13f), new Vector2(-0.16f, 0f), new Vector2(0.16f, 0f) };
            return slots[i % slots.Length] * plateWidth;
        }

        // ─────────────────────────── 5. Sugar ───────────────────────────

        /// <summary>The sieve's centre for a point under its bowl (it is held by the handle, down right).</summary>
        private Vector2 SieveFor(Vector2 bowl) => bowl - new Vector2(0, Size(sieve).y * 0.135f);
        private Vector2 BowlOf(Vector2 sieveCentre) => sieveCentre + new Vector2(0, Size(sieve).y * 0.135f);

        private void MoveSieve(Vector2 finger, float time)
        {
            // The finger holds the handle: the bowl is up and left of it.
            var size = Size(sieve);
            var centre = finger + new Vector2(-size.x * 0.28f, size.y * 0.42f);
            var srt = sieve.rectTransform;
            DOTween.Kill(srt);
            if (time <= 0f) srt.anchoredPosition = centre;
            else srt.DOAnchorPos(centre, time).SetId(srt);
        }

        private void Sprinkle(Vector2 delta)
        {
            if (_touching) MoveSieve(_finger, 0f);
            var srt = sieve.rectTransform;
            srt.localEulerAngles = new Vector3(0, 0, Mathf.Clamp(-delta.x * 0.4f, -10f, 10f));
            float amount = Mathf.Min(delta.magnitude, 80f) / 80f;
            if (amount <= 0f) return;
            var bowl = BowlOf(srt.anchoredPosition);
            var below = bowl - new Vector2(0, Size(sieve).y * 0.27f);
            float plateY = _serveHome.y;
            if (Time.unscaledTime - _sugarAt > 0.03f)
            {
                _sugarAt = Time.unscaledTime;
                for (int i = 0; i < 2; i++) SugarFall(below + new Vector2(UnityEngine.Random.Range(-45f, 45f) * _k, 0), plateY);
            }
            // The baursaks under the bowl get sugar.
            bool all = true;
            foreach (var p in _pieces)
            {
                var pos = p.rt.anchoredPosition;
                if (Mathf.Abs(pos.x - bowl.x) < 85f * _k && below.y > pos.y - 20f)
                {
                    float before = p.sugar;
                    p.sugar = Mathf.Min(1f, p.sugar + amount * 0.06f);
                    p.sugarImg.color = new Color(1, 1, 1, p.sugar);
                    if (before < 1f && p.sugar >= 1f) { p.rt.DOPunchScale(Vector3.one * 0.12f, 0.3f, 6).SetId(P.TweenId); P.Burst(p.rt, 4, 120f * _k); }
                }
                if (p.sugar < 1f) all = false;
            }
            if (all && _stage == Stage.Sugar) P.StepRoutine(Sugared());
        }

        private IEnumerator Sugared()
        {
            _stage = Stage.Finish;
            _busy = true;
            _touching = false;
            var srt = sieve.rectTransform;
            DOTween.Kill(srt);
            srt.DOAnchorPos(srt.anchoredPosition + new Vector2(300f, 900f), 0.5f).SetEase(Ease.InBack).SetId(srt);
            serve.rectTransform.DOPunchScale(Vector3.one * 0.08f, 0.4f, 6).SetId(P.TweenId);
            foreach (var p in _pieces) p.rt.DOPunchScale(Vector3.one * 0.15f, 0.4f, 6).SetId(P.TweenId);
            P.Burst(serve.rectTransform, 16, 480f * _k);
            _hop(90f);
            yield return P.SayAndWait(P.PromptClip(GameVoice.CookDone));
            _stage = Stage.Done;
        }

        // ─────────────────────────── the end: back to the room ───────────────────────────

        /// <summary>The kitchen fades out (the room shows again under it).</summary>
        public void Leave()
        {
            stageGroup.blocksRaycasts = false;
            kitchen.DOFade(0f, 0.45f).SetId(P.TweenId);
            stageGroup.DOFade(0f, 0.45f).SetId(P.TweenId).OnComplete(() => { Clear(); Hide(); });
        }

        // ─────────────────────────── per frame ───────────────────────────

        private void Animate()
        {
            if (_stage != Stage.Knead || _busy) return;
            // The dough squishes after the finger and settles; it grows as it is kneaded.
            var rt = dough.rectTransform;
            if (DOTween.IsTweening(rt)) return;
            _wobble = Mathf.Max(0f, _wobble - Time.unscaledDeltaTime * 1.6f);
            float grow = Mathf.Lerp(0.86f, 1.04f, _travel / KneadTravel);
            float sq = 0.11f * _wobble * Mathf.Sin(Time.unscaledTime * 24f);
            rt.localScale = new Vector3(grow * (1f + sq), grow * (1f - sq), 1f);
            var pull = _touching ? Vector2.ClampMagnitude(_finger - DoughHome, 120f) * 0.12f * _wobble : Vector2.zero;
            rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, DoughHome + pull, 0.25f);
        }

        // ─────────────────────────── little effects ───────────────────────────

        private Image Dot(Vector2 at, float size, Color color)
        {
            var img = UnityEngine.Object.Instantiate(dotTemplate, fx);
            img.gameObject.SetActive(true);
            img.color = color;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.one * size * _k;
            rt.anchoredPosition = at;
            _spawned.Add(img.gameObject);
            return img;
        }

        private void Flour(Vector2 at)
        {
            var d = Dot(at + UnityEngine.Random.insideUnitCircle * 30f, UnityEngine.Random.Range(16f, 28f), new Color(1f, 0.99f, 0.95f, 0.9f));
            var rt = d.rectTransform;
            rt.localScale = Vector3.one * 0.5f;
            DOTween.Sequence().SetId(P.TweenId)
                .Append(rt.DOAnchorPos(rt.anchoredPosition + new Vector2(UnityEngine.Random.Range(-60f, 60f), UnityEngine.Random.Range(40f, 110f)) * _k, 0.7f).SetEase(Ease.OutQuad))
                .Join(rt.DOScale(1.4f, 0.7f))
                .Join(d.DOFade(0f, 0.7f).SetEase(Ease.InQuad))
                .OnComplete(() => Kill(d.gameObject));
        }

        private void Bubble(Vector2 at)
        {
            var d = Dot(at, UnityEngine.Random.Range(14f, 26f), new Color(1f, 0.97f, 0.8f, 0.95f));
            var rt = d.rectTransform;
            rt.localScale = Vector3.zero;
            DOTween.Sequence().SetId(P.TweenId)
                .Append(rt.DOScale(1f, 0.2f).SetEase(Ease.OutBack))
                .Join(rt.DOAnchorPosY(at.y + UnityEngine.Random.Range(30f, 70f) * _k, 0.55f).SetEase(Ease.OutQuad))
                .Insert(0.3f, d.DOFade(0f, 0.25f))
                .OnComplete(() => Kill(d.gameObject));
        }

        private void Splash(Vector2 at)
        {
            for (int i = 0; i < 7; i++)
            {
                var d = Dot(at, UnityEngine.Random.Range(14f, 24f), new Color(1f, 0.88f, 0.45f, 1f));
                var rt = d.rectTransform;
                float a = Mathf.Lerp(20f, 160f, i / 6f) * Mathf.Deg2Rad;
                var to = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(60f, 110f) * _k;
                DOTween.Sequence().SetId(P.TweenId)
                    .Append(rt.DOJumpAnchorPos(to, 30f * _k, 1, 0.4f))
                    .Insert(0.2f, d.DOFade(0f, 0.2f))
                    .OnComplete(() => Kill(d.gameObject));
            }
        }

        private void SugarFall(Vector2 from, float plateY)
        {
            var d = Dot(from, UnityEngine.Random.Range(8f, 15f), new Color(1f, 1f, 1f, 0.95f));
            var rt = d.rectTransform;
            float to = plateY + UnityEngine.Random.Range(-10f, 40f) * _k;
            float t = Mathf.Max(0.2f, (from.y - to) / 900f);
            DOTween.Sequence().SetId(P.TweenId)
                .Append(rt.DOAnchorPos(new Vector2(from.x + UnityEngine.Random.Range(-12f, 12f), to), t).SetEase(Ease.InQuad))
                .Append(d.DOFade(0f, 0.25f))
                .OnComplete(() => Kill(d.gameObject));
        }

        private void Kill(GameObject go)
        {
            _spawned.Remove(go);
            if (go != null) UnityEngine.Object.Destroy(go);
        }

        // ─────────────────────────── helpers ───────────────────────────

        private static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        /// <summary>The point is on the thing (its box grown by <paramref name="grow"/>).</summary>
        private bool Near(RectTransform rt, Vector2 p, float grow)
        {
            var c = rt.anchoredPosition;
            var half = Vector2.Scale(rt.sizeDelta, rt.localScale) * 0.5f * grow;
            return Mathf.Abs(p.x - c.x) <= half.x && Mathf.Abs(p.y - c.y) <= half.y;
        }

        private Vector2 ToStage(RectTransform rt, Vector2 offset)
        {
            var r = rt.rect;
            var world = rt.TransformPoint(r.center + new Vector2(r.width * offset.x, r.height * offset.y));
            return (Vector2)stage.InverseTransformPoint(world) - stage.rect.center;
        }

        /// <summary>The finished baursaks for the meal: how many, their sprite.</summary>
        public int Count => 4;

        private void Clear()
        {
            foreach (var go in _spawned) if (go != null) UnityEngine.Object.Destroy(go);
            _spawned.Clear();
            _pieces.Clear();
            _held = null;
        }

        public void End()
        {
            _stage = Stage.Done;
            foreach (var img in new[] { board, dough, sheet, pin, kazan, serve, sieve }) if (img != null) DOTween.Kill(img.rectTransform);
            foreach (var g in new[] { guideV, guideH }) if (g != null) DOTween.Kill(g);
            Clear();
            if (kitchen != null) Hide();
        }
    }
}
