using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using FairyTales.Lessons.Learn;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FairyTales.Lessons
{
    // ─────────────────────────── «Потри пальчиком! Кто там прячется?» ───────────────────────────

    /// <summary>
    /// The word's animal stands in its scene as a dark silhouette; where the finger rubs, its
    /// colours come back (shader Nooria/UI/Reveal and a small painted mask). Once most of it
    /// shows, the rest appears at once, the animal hops and says its Arabic word. Nothing to
    /// get wrong: any rubbing helps, and the brush grows if it takes long.
    /// </summary>
    [Serializable]
    public class RevealStepView : LessonStepView
    {
        public Image background;
        public AspectRatioFitter backgroundFit;
        /// <summary>The animal, with the Reveal material; fitted into its rect's size at the start.</summary>
        public Image sticker;
        /// <summary>Catches the finger a good way around the animal.</summary>
        public TracePad pad;
        public RectTransform hand;
        public Button listen;
        public Color shadow = new(0.33f, 0.27f, 0.52f, 1f);
        /// <summary>Brush radius as a part of the animal's longer side.</summary>
        public float brush = 0.1f;
        /// <summary>How much of the animal must show before it shows itself.</summary>
        [Range(0.2f, 1f)] public float enough = 0.65f;

        private const int Res = 128;
        private static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");
        private static readonly int MaskRectId = Shader.PropertyToID("_MaskRect");
        private static readonly int ShadowId = Shader.PropertyToID("_Shadow");
        private static readonly int RevealId = Shader.PropertyToID("_Reveal");

        private RevealStep _step;
        /// <summary>What is rubbed out: the item, or a letter's word.</summary>
        private string Shown => string.IsNullOrEmpty(_step.art) ? _step.item : _step.art;
        private Material _mat;
        private Texture2D _maskTex;
        private readonly byte[] _mask = new byte[Res * Res];
        private bool[] _body = Array.Empty<bool>();
        private int _bodyCount, _shown;
        private Vector2 _box, _last;
        private bool _done, _hasLast;
        private float _startedAt, _lastRub;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            listen.onClick.AddListener(() => P.Say(P.PromptClip(GameVoice.Reveal)));
            pad.Down += e => { _hasLast = false; Rub(e); };
            pad.Drag += Rub;
            pad.Up += _ => _hasLast = false;
            _box = sticker.rectTransform.sizeDelta;
            hand.gameObject.SetActive(false);
            pad.gameObject.SetActive(false);
        }

        public override void Begin(LessonStep step)
        {
            _step = (RevealStep)step;
            _done = false;
            _shown = 0;
            _hasLast = false;
            var sprite = P.Picture(Shown);
            if (sprite == null) { P.Next(); return; }

            var scene = P.GameSprite(P.Game.scene);
            background.sprite = scene;
            background.enabled = scene != null;
            if (scene != null) backgroundFit.aspectRatio = scene.rect.width / scene.rect.height;

            // The rect is the picture itself, so a finger maps straight onto the mask.
            float aspect = sprite.rect.width / sprite.rect.height;
            var size = aspect >= _box.x / _box.y ? new Vector2(_box.x, _box.x / aspect) : new Vector2(_box.y * aspect, _box.y);
            var rt = sticker.rectTransform;
            rt.sizeDelta = size;
            sticker.sprite = sprite;
            sticker.preserveAspect = false;

            if (_mat == null)
            {
                _mat = new Material(sticker.material) { name = "Reveal (step)" };
                _maskTex = new Texture2D(Res, Res, TextureFormat.Alpha8, false)
                    { name = "Reveal mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            }
            Array.Clear(_mask, 0, _mask.Length);
            UploadMask();
            var tex = sprite.texture;
            var r = sprite.textureRect;
            _mat.SetTexture(MaskTexId, _maskTex);
            _mat.SetVector(MaskRectId, new Vector4(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height));
            _mat.SetColor(ShadowId, shadow);
            _mat.SetFloat(RevealId, 0f);
            sticker.material = _mat;
            ReadBody(sprite);

            rt.localScale = Vector3.zero;
            rt.localEulerAngles = Vector3.zero;
            rt.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetDelay(0.15f).SetId(P.TweenId);
            pad.gameObject.SetActive(true);
            _startedAt = _lastRub = Time.realtimeSinceStartup;
            P.Say(P.PromptClip(GameVoice.Reveal));
            P.StepRoutine(Hints());
        }

        /// <summary>Which mask cells lie on the animal (alpha), read once through a small render texture.</summary>
        private void ReadBody(Sprite sprite)
        {
            if (_body.Length != Res * Res) _body = new bool[Res * Res];
            var tex = sprite.texture;
            var r = sprite.textureRect;
            var rt = RenderTexture.GetTemporary(Res, Res, 0, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            Graphics.Blit(tex, rt, new Vector2(r.width / tex.width, r.height / tex.height), new Vector2(r.x / tex.width, r.y / tex.height));
            RenderTexture.active = rt;
            var read = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, Res, Res), 0, 0);
            read.Apply(false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels32();
            Object.Destroy(read);
            _bodyCount = 0;
            for (int i = 0; i < px.Length; i++)
            {
                _body[i] = px[i].a > 128;
                if (_body[i]) _bodyCount++;
            }
            // A picture we could not read: count the whole box.
            if (_bodyCount < Res * Res / 20)
            {
                for (int i = 0; i < _body.Length; i++) _body[i] = true;
                _bodyCount = _body.Length;
            }
        }

        private void Rub(PointerEventData e)
        {
            if (_done || P.Paused) return;
            var rt = sticker.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local)) return;
            var rect = rt.rect;
            var uv = new Vector2((local.x - rect.xMin) / rect.width, (local.y - rect.yMin) / rect.height);
            // Taking long: a wider brush.
            float radius = brush * Res * (Time.realtimeSinceStartup - _startedAt > 10f ? 1.5f : 1f);
            var at = uv * Res;
            // Fast strokes leave no gaps.
            if (_hasLast)
            {
                float d = Vector2.Distance(_last, at);
                int n = Mathf.CeilToInt(d / (radius * 0.35f));
                for (int k = 1; k < n; k++) Stamp(Vector2.Lerp(_last, at, k / (float)n), radius);
            }
            Stamp(at, radius);
            _last = at;
            _hasLast = true;
            _lastRub = Time.realtimeSinceStartup;
            UploadMask();
            if (hand.gameObject.activeSelf) { DOTween.Kill(hand); hand.gameObject.SetActive(false); }
            if (_shown >= _bodyCount * enough) Finish();
        }

        /// <summary>A soft round dab: full in the middle, fading over the outer third.</summary>
        private void Stamp(Vector2 c, float radius)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - radius)), x1 = Mathf.Min(Res - 1, Mathf.CeilToInt(c.x + radius));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - radius)), y1 = Mathf.Min(Res - 1, Mathf.CeilToInt(c.y + radius));
            float soft = radius * 0.35f;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                float v = Mathf.Clamp01((radius - d) / soft);
                if (v <= 0) continue;
                int i = y * Res + x;
                byte b = (byte)(v * 255);
                if (b <= _mask[i]) continue;
                if (_mask[i] < 128 && b >= 128 && _body[i]) _shown++;
                _mask[i] = b;
            }
        }

        private void UploadMask()
        {
            _maskTex.SetPixelData(_mask, 0);
            _maskTex.Apply(false);
        }

        /// <summary>The hand rubs over the animal: at the start and whenever the finger rests.</summary>
        private IEnumerator Hints()
        {
            yield return P.Wait(2.2f);
            int shownHints = 0;
            while (!_done)
            {
                if (Time.realtimeSinceStartup - _lastRub > 5f || _shown == 0)
                {
                    if (shownHints > 0 && shownHints % 2 == 0) P.Say(P.PromptClip(GameVoice.Reveal));
                    if (shownHints > 0) Moves.Hop(sticker.rectTransform, P.TweenId, 40f);
                    yield return RubHand();
                    shownHints++;
                    yield return P.Wait(4f);
                }
                else yield return P.Wait(0.5f);
            }
        }

        private IEnumerator RubHand()
        {
            var rt = sticker.rectTransform;
            var rect = rt.rect;
            var img = hand.GetComponent<Image>();
            DOTween.Kill(hand);
            hand.gameObject.SetActive(true);
            Vector3 P0(float x, float y) => rt.TransformPoint(new Vector3(rect.center.x + x * rect.width, rect.center.y + y * rect.height));
            hand.position = P0(0.22f, 0.05f);
            if (img != null) { img.color = new Color(1, 1, 1, 0); img.DOFade(1f, 0.2f).SetId(P.TweenId).SetTarget(hand); }
            var seq = DOTween.Sequence().SetId(P.TweenId).SetTarget(hand);
            for (int k = 0; k < 3; k++)
            {
                seq.Append(hand.DOMove(P0(-0.22f, -0.04f + k * 0.03f), 0.32f).SetEase(Ease.InOutSine));
                seq.Append(hand.DOMove(P0(0.22f, 0.02f + k * 0.03f), 0.32f).SetEase(Ease.InOutSine));
            }
            if (img != null) seq.Append(img.DOFade(0f, 0.25f));
            seq.OnComplete(() => hand.gameObject.SetActive(false));
            yield return seq.WaitForCompletion();
        }

        private void Finish()
        {
            _done = true;
            pad.gameObject.SetActive(false);
            DOTween.Kill(hand);
            hand.gameObject.SetActive(false);
            float v = 0f;
            DOTween.To(() => v, x => { v = x; _mat.SetFloat(RevealId, x); }, 1f, 0.6f).SetId(P.TweenId);
            Moves.Hop(sticker.rectTransform, P.TweenId, 80f);
            P.Burst(sticker.rectTransform, 12, 420f);
            Diagnostics.Analytics.Log("game_reveal", ("game", P.Game.id), ("item", _step.item),
                ("seconds", Mathf.RoundToInt(Time.realtimeSinceStartup - _startedAt)));
            P.StepRoutine(Celebrate());
        }

        private IEnumerator Celebrate()
        {
            yield return P.Wait(0.35f);
            yield return P.SayAndWait(P.ArabicClip(Shown));
            yield return P.Wait(0.9f);
            P.Next();
        }

        public override void End()
        {
            _done = true;
            if (pad != null) pad.gameObject.SetActive(false);
            if (hand != null) { DOTween.Kill(hand); hand.gameObject.SetActive(false); }
        }
    }

    // ─────────────────────────── «Обведи первую букву» ───────────────────────────

    /// <summary>
    /// The word's first letter, big, next to its animal (from 4, plan §2.13). The child pulls a
    /// crayon line along the letter in its writing order (a green dot waits where to go next,
    /// a loop may go either way), then taps the dots in. Then the letter takes its colour and
    /// says its sound and the word. Like the coloring trace: the line follows the letter, not
    /// the raw finger, and wandering off loses nothing.
    /// </summary>
    [Serializable]
    public class LetterStepView : LessonStepView
    {
        public Image picture;
        public TMP_Text word;
        public RectTransform card;
        /// <summary>The letter box (LetterShape.size square): the glyph, with guide and ink over it.</summary>
        public Image glyph;
        public RawImage guide;
        public RawImage ink;
        public TracePad pad;
        public RectTransform dot;
        public RectTransform hand;
        /// <summary>A pulsing ring where a letter's dot goes.</summary>
        public RectTransform dotMarkTemplate;
        public Button listen;

        public Color glyphIdle = new(0.95f, 0.93f, 1f, 1f);
        public Color glyphDone = new(0.88f, 0.34f, 0.48f, 1f);
        public Color guideColor = new(0.48f, 0.36f, 0.84f, 0.8f);
        public Color inkColor = new(0.88f, 0.34f, 0.48f, 1f);
        /// <summary>How far from the path a finger still counts, letter box units (the box is 1024).</summary>
        public float tolerance = 100f;
        /// <summary>How many points ahead the line may be pulled (points are 12 units apart).</summary>
        public int lookAhead = 7;

        private const int Scale = 2; // guide and ink at half the box's resolution

        private LetterStep _step;
        private LetterShape _shape;
        private readonly List<Vector2[]> _strokes = new();
        private readonly List<int> _rings = new();
        private readonly List<(RectTransform mark, Vector2 at, float r)> _dots = new();
        private int _s, _reached, _dotsLeft;
        private bool _chose, _dotPhase, _done;
        private float _startedAt, _lastProgress;
        private Texture2D _guideTex, _inkTex;
        private Color32[] _inkPx;
        private int _tw;

        public override void Bind(LessonPlayerScreen player)
        {
            base.Bind(player);
            listen.onClick.AddListener(SayTask);
            pad.Down += OnFinger;
            pad.Drag += OnFinger;
            dotMarkTemplate.gameObject.SetActive(false);
            Hide();
        }

        public override void Begin(LessonStep step)
        {
            _step = (LetterStep)step;
            var item = P.Item(_step.item);
            _shape = LetterBook.ForItem(item);
            var sprite = LetterBook.Picture(_shape);
            if (_shape == null || sprite == null || _shape.strokes.Count == 0) { P.Next(); return; }

            picture.sprite = P.Picture(item.id);
            picture.enabled = picture.sprite != null;
            word.text = item.ar;
            glyph.sprite = sprite;
            glyph.color = glyphIdle;

            _strokes.Clear();
            _rings.Clear();
            foreach (var st in _shape.strokes)
            {
                var pts = new Vector2[st.Count];
                for (int i = 0; i < pts.Length; i++) pts[i] = st[i];
                if (pts.Length < 2) continue;
                _strokes.Add(pts);
                _rings.Add(st.ring > 2 && st.ring < pts.Length ? st.ring : 0);
            }
            _s = 0;
            _reached = 0;
            _chose = _rings[0] == 0;
            _dotPhase = _done = false;
            _startedAt = _lastProgress = Time.realtimeSinceStartup;

            DrawGuide();
            ClearInk();
            ClearDots();
            pad.gameObject.SetActive(true);
            dot.gameObject.SetActive(true);
            PlaceDot();
            DOTween.Kill(dot);
            dot.localScale = Vector3.one;
            dot.DOScale(1.2f, 0.55f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(P.TweenId).SetTarget(dot);

            var prt = picture.rectTransform;
            prt.localScale = Vector3.zero;
            prt.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetDelay(0.1f).SetId(P.TweenId)
                .OnComplete(() => Moves.Sway(prt, P.TweenId, 2.5f));
            card.localScale = Vector3.one * 0.7f;
            card.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetDelay(0.25f).SetId(P.TweenId);
            SayTask();
            P.StepRoutine(Hints());
        }

        private void SayTask()
        {
            if (_dotPhase) P.Say(P.PromptClip(GameVoice.LetterDot));
            else P.Say(P.PromptClip(GameVoice.Letter), P.ArabicClip(GameVoice.Hint(_step.item)));
        }

        // ─────────────────────────── the finger ───────────────────────────

        private void OnFinger(PointerEventData e)
        {
            if (_done || P.Paused) return;
            var rt = glyph.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local)) return;
            var r = rt.rect;
            float size = _shape.size;
            var f = new Vector2((local.x - r.xMin) / r.width * size, (1f - (local.y - r.yMin) / r.height) * size);

            bool help = Time.realtimeSinceStartup - _lastProgress > 12f;
            float tol = tolerance * (help ? 1.5f : 1f);
            if (_dotPhase) { TapDot(f, tol * 1.2f); return; }

            int ahead = help ? lookAhead + 4 : lookAhead;
            float tol2 = tol * tol;
            var path = _strokes[_s];

            // A loop may go either way round: wait until the finger has clearly taken one.
            if (!_chose)
            {
                int ring = _rings[_s];
                int fwd = Mathf.Max(0, Farthest(path, f, 1, Mathf.Min(ahead, ring - 1), tol2)), back = 0;
                for (int k = 1; k <= ahead && ring - k > 0; k++)
                    if ((path[ring - k] - f).sqrMagnitude <= tol2) back = k;
                if (Mathf.Abs(fwd - back) < 3) return;
                if (back > fwd) { Array.Reverse(path, 1, ring - 1); DrawGuide(); }
                _chose = true;
            }

            int to = Farthest(path, f, _reached + 1, _reached + ahead, tol2);
            if (to <= _reached) return;
            InkAlong(path, _reached, to);
            _reached = to;
            _lastProgress = Time.realtimeSinceStartup;
            HideHand();
            if (_reached < path.Length - 2) { PlaceDot(); return; }

            InkAlong(path, _reached, path.Length - 1);
            _s++;
            _reached = 0;
            if (_s < _strokes.Count) { _chose = _rings[_s] == 0; PlaceDot(); return; }
            if (_shape.dots != null && _shape.dots.Count > 0) StartDots();
            else Finish();
        }

        private static int Farthest(Vector2[] path, Vector2 f, int from, int to, float tol2)
        {
            int best = -1;
            to = Mathf.Min(to, path.Length - 1);
            for (int i = from; i <= to; i++)
                if ((path[i] - f).sqrMagnitude <= tol2) best = i;
            return best;
        }

        private void PlaceDot()
        {
            var path = _strokes[_s];
            dot.anchoredPosition = ToLocal(path[Mathf.Min(_reached + (_reached == 0 ? 0 : 1), path.Length - 1)]);
        }

        private Vector2 ToLocal(Vector2 box)
        {
            var r = glyph.rectTransform.rect;
            return new Vector2((box.x / _shape.size - 0.5f) * r.width, (0.5f - box.y / _shape.size) * r.height);
        }

        // ─────────────────────────── the dots ───────────────────────────

        private void StartDots()
        {
            _dotPhase = true;
            _lastProgress = Time.realtimeSinceStartup;
            DOTween.Kill(dot);
            dot.gameObject.SetActive(false);
            var r = glyph.rectTransform.rect;
            foreach (var d in _shape.dots)
            {
                var at = new Vector2(d[0], d[1]);
                float rad = d.Length > 2 ? d[2] : 40;
                var mark = Object.Instantiate(dotMarkTemplate, dotMarkTemplate.parent);
                mark.gameObject.SetActive(true);
                mark.anchoredPosition = ToLocal(at);
                float side = Mathf.Max(90f, rad * 2.6f / _shape.size * r.width);
                mark.sizeDelta = new Vector2(side, side);
                mark.localScale = Vector3.zero;
                var m = mark;
                mark.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetId(P.TweenId).SetTarget(mark)
                    .OnComplete(() => m.DOScale(1.18f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(P.TweenId).SetTarget(m));
                _dots.Add((mark, at, rad));
            }
            _dotsLeft = _dots.Count;
            P.Say(P.PromptClip(GameVoice.LetterDot));
        }

        private void TapDot(Vector2 f, float tol)
        {
            for (int i = 0; i < _dots.Count; i++)
            {
                var (mark, at, rad) = _dots[i];
                if (mark == null || !mark.gameObject.activeSelf) continue;
                if ((at - f).magnitude > tol + rad) continue;
                DOTween.Kill(mark);
                mark.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetId(P.TweenId).SetTarget(mark)
                    .OnComplete(() => mark.gameObject.SetActive(false));
                Paint(_inkPx, at, at, rad / Scale + 3f, inkColor);
                _inkTex.SetPixels32(_inkPx);
                _inkTex.Apply(false);
                P.Burst(mark, 5, 140f);
                _lastProgress = Time.realtimeSinceStartup;
                HideHand();
                if (--_dotsLeft <= 0) Finish();
                return;
            }
        }

        private void ClearDots()
        {
            foreach (var (mark, _, _) in _dots) if (mark != null) { DOTween.Kill(mark); Object.Destroy(mark.gameObject); }
            _dots.Clear();
        }

        // ─────────────────────────── hints ───────────────────────────

        /// <summary>The hand: along the next bit of the letter, or to a dot; at the start and after 5 s without progress.</summary>
        private IEnumerator Hints()
        {
            yield return P.Wait(3.2f);
            int n = 0;
            while (!_done)
            {
                bool idle = Time.realtimeSinceStartup - _lastProgress > 5f || (n == 0 && _s == 0 && _reached == 0);
                if (!idle) { yield return P.Wait(0.5f); continue; }
                if (n > 0 && n % 2 == 0) SayTask();
                n++;
                if (_dotPhase)
                {
                    foreach (var (mark, _, _) in _dots)
                        if (mark != null && mark.gameObject.activeSelf) { P.PointAt(mark); break; }
                    yield return P.Wait(1.8f);
                }
                else yield return SlideHand();
                yield return P.Wait(3f);
            }
        }

        private IEnumerator SlideHand()
        {
            var path = _strokes[_s];
            int a = _reached, b = Mathf.Min(_reached + 14, path.Length - 1);
            var img = hand.GetComponent<Image>();
            hand.gameObject.SetActive(true);
            hand.anchoredPosition = ToLocal(path[a]);
            img.color = new Color(1, 1, 1, 0);
            img.DOFade(1f, 0.2f).SetId(P.TweenId).SetTarget(hand);
            yield return P.Wait(0.3f);
            const float dur = 1.4f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (_done || _dotPhase || !hand.gameObject.activeSelf) yield break;
                float k = Mathf.SmoothStep(0, 1, t / dur);
                float idx = Mathf.Lerp(a, b, k);
                int i0 = Mathf.FloorToInt(idx), i1 = Mathf.Min(i0 + 1, path.Length - 1);
                hand.anchoredPosition = ToLocal(Vector2.Lerp(path[i0], path[i1], idx - i0));
                yield return null;
            }
            img.DOFade(0f, 0.25f).SetId(P.TweenId).SetTarget(hand);
            yield return P.Wait(0.3f);
            hand.gameObject.SetActive(false);
        }

        private void HideHand()
        {
            if (!hand.gameObject.activeSelf) return;
            DOTween.Kill(hand);
            hand.gameObject.SetActive(false);
        }

        // ─────────────────────────── drawing ───────────────────────────

        private void DrawGuide()
        {
            _tw = _shape.size / Scale;
            if (_guideTex == null) _guideTex = NewTex("Letter guide");
            var px = new Color32[_tw * _tw];
            Color32 c = guideColor;
            // Dots every third point (~36 units), the crayon line covers them.
            foreach (var path in _strokes)
                for (int i = 0; i < path.Length; i += 3) Paint(px, path[i], path[i], 8f, c);
            // The start of each stroke a little bigger: where the pen goes down.
            foreach (var path in _strokes) Paint(px, path[0], path[0], 12f, c);
            _guideTex.SetPixels32(px);
            _guideTex.Apply(false);
            guide.texture = _guideTex;
            guide.color = Color.white;
            guide.enabled = true;
        }

        private void ClearInk()
        {
            if (_inkTex == null) _inkTex = NewTex("Letter ink");
            _inkPx = new Color32[_tw * _tw];
            _inkTex.SetPixels32(_inkPx);
            _inkTex.Apply(false);
            ink.texture = _inkTex;
            DOTween.Kill(ink);
            ink.color = Color.white;
            ink.enabled = true;
        }

        private void InkAlong(Vector2[] path, int from, int to)
        {
            for (int i = from; i < to; i++) Paint(_inkPx, path[i], path[i + 1], 22f, inkColor);
            _inkTex.SetPixels32(_inkPx);
            _inkTex.Apply(false);
        }

        private Texture2D NewTex(string name)
        {
            int n = _shape.size / Scale;
            return new Texture2D(n, n, TextureFormat.RGBA32, false)
                { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        }

        /// <summary>A round-capped line between two box points into a half-size buffer (y up), soft edged.</summary>
        private void Paint(Color32[] px, Vector2 a, Vector2 b, float radius, Color32 c)
        {
            int size = _shape.size;
            Vector2 A = new(a.x / Scale, (size - a.y) / Scale), B = new(b.x / Scale, (size - b.y) / Scale);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.x, B.x) - radius - 1));
            int x1 = Mathf.Min(_tw - 1, Mathf.CeilToInt(Mathf.Max(A.x, B.x) + radius + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, B.y) - radius - 1));
            int y1 = Mathf.Min(_tw - 1, Mathf.CeilToInt(Mathf.Max(A.y, B.y) + radius + 1));
            var ab = B - A;
            float len2 = Mathf.Max(ab.sqrMagnitude, 1e-4f);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x, y);
                float t = Mathf.Clamp01(Vector2.Dot(p - A, ab) / len2);
                float d = (p - (A + ab * t)).magnitude;
                float cover = Mathf.Clamp01(radius + 0.5f - d);
                if (cover <= 0) continue;
                int i = y * _tw + x;
                byte alpha = (byte)(c.a * cover);
                if (alpha > px[i].a) px[i] = new Color32(c.r, c.g, c.b, alpha);
            }
        }

        // ─────────────────────────── finished ───────────────────────────

        private void Finish()
        {
            _done = true;
            pad.gameObject.SetActive(false);
            DOTween.Kill(dot);
            dot.gameObject.SetActive(false);
            HideHand();
            guide.enabled = false;
            // The crayon gives way to the letter itself, in colour.
            glyph.DOColor(glyphDone, 0.5f).SetId(P.TweenId);
            ink.DOFade(0f, 0.8f).SetDelay(0.35f).SetId(P.TweenId).SetTarget(ink);
            card.DOPunchScale(Vector3.one * 0.12f, 0.5f, 6).SetId(P.TweenId);
            P.Burst(card, 12, 460f);
            Moves.Hop(picture.rectTransform, P.TweenId, 60f);
            Diagnostics.Analytics.Log("game_letter", ("game", P.Game.id), ("item", _step.item), ("letter", _shape.name),
                ("seconds", Mathf.RoundToInt(Time.realtimeSinceStartup - _startedAt)));
            P.StepRoutine(Celebrate());
        }

        private IEnumerator Celebrate()
        {
            yield return P.Wait(0.4f);
            yield return P.SayAndWait(P.ArabicClip(GameVoice.Hint(_step.item)), P.ArabicClip(_step.item));
            yield return P.Wait(1f);
            P.Next();
        }

        private void Hide()
        {
            guide.enabled = ink.enabled = false;
            dot.gameObject.SetActive(false);
            hand.gameObject.SetActive(false);
            pad.gameObject.SetActive(false);
        }

        public override void End()
        {
            _done = true;
            DOTween.Kill(dot);
            DOTween.Kill(ink);
            HideHand();
            ClearDots();
            Hide();
        }
    }
}
