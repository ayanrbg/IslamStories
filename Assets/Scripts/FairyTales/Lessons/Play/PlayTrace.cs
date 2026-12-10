using System;
using System.Collections.Generic;
using DG.Tweening;
using FairyTales.Lessons.Learn;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FairyTales.Lessons.Play
{
    /// <summary>
    /// Trace a letter (Alif-Ba, the tracing game): the target prop is the letter's picture (Letters/&lt;name&gt;),
    /// the step's <c>letter</c> is the glyph. The child pulls a crayon line along the letter in writing order:
    /// a pulsing ring waits where to go next, a loop may go either way, wandering off loses nothing. Then the
    /// dots are tapped in, the letter takes its colour and jumps. Same rules as the lesson trace
    /// (<c>LetterStepView</c>), on the new stage.
    /// </summary>
    public class TraceStep : PlayStep
    {
        private const float Tolerance = 105f; // letter box units (the box is 1024)
        private const int LookAhead = 7;      // points ahead the line may be pulled (points are ~12 units apart)
        private const int Scale = 2;          // ink at half the box's resolution

        private static readonly Color GlyphIdle = new(0.8f, 0.74f, 0.96f, 1f); // a soft lilac road to trace, visible on any pastel wall
        private static readonly Color GlyphDone = new(0.88f, 0.34f, 0.48f, 1f);
        private static readonly Color32 GuideColor = new(122, 92, 214, 200);
        private static readonly Color32 InkColor = new(224, 87, 122, 255);
        private static Sprite _ring;

        private LetterShape _shape;
        private readonly List<Vector2[]> _strokes = new();
        private readonly List<int> _rings = new();
        private readonly List<(RectTransform mark, Vector2 at, float r)> _dots = new();
        private int _s, _reached, _dotsLeft, _fxAt;
        private bool _chose, _dotPhase, _down;
        private float _lastProgress;
        private RawImage _guide, _ink;
        private Texture2D _guideTex, _inkTex;
        private Color32[] _inkPx;
        private int _tw;
        private RectTransform _next;

        public override void Begin()
        {
            _shape = LetterBook.Find(D.letter);
            if (_shape == null || _shape.strokes.Count == 0)
            {
                Debug.LogWarning($"[Play] no strokes for letter {D.letter}");
                Done = true;
                return;
            }
            foreach (var st in _shape.strokes)
            {
                var pts = new Vector2[st.Count];
                for (int i = 0; i < pts.Length; i++) pts[i] = st[i];
                if (pts.Length < 2) continue;
                _strokes.Add(pts);
                _rings.Add(st.ring > 2 && st.ring < pts.Length ? st.ring : 0);
            }
            _chose = _rings[0] == 0;
            _lastProgress = Time.time;
            Target.Art.color = GlyphIdle;

            _tw = _shape.size / Scale;
            _guide = Overlay("Guide");
            _ink = Overlay("Ink");
            _guideTex = NewTex();
            _inkTex = NewTex();
            _inkPx = new Color32[_tw * _tw];
            _inkTex.SetPixels32(_inkPx);
            _inkTex.Apply(false);
            _ink.texture = _inkTex;
            DrawGuide();

            if (_ring == null)
            {
                var t = FxTextures.Get("ring");
                _ring = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
            }
            _next = Mark(new Color(0.35f, 0.8f, 0.45f, 1f), 0.11f);
            _next.DOScale(1.25f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetTarget(_next);
            PlaceNext();
        }

        // ─────────────────────────── the finger ───────────────────────────

        private Vector2 ToBox(Vector2 world)
        {
            var body = Target.Body;
            var l = (Vector2)body.InverseTransformPoint(S.Main.TransformPoint(world));
            return new Vector2((l.x / Target.Size.x + 0.5f) * _shape.size, (1f - l.y / Target.Size.y) * _shape.size);
        }

        private Vector2 BoxToLocal(Vector2 box) =>
            new((box.x / _shape.size - 0.5f) * Target.Size.x, (1f - box.y / _shape.size) * Target.Size.y);

        private Vector2 BoxToWorld(Vector2 box) =>
            S.Main.InverseTransformPoint(Target.Body.TransformPoint(BoxToLocal(box)));

        public override void OnDown(Vector2 p) { _down = true; Finger(p); }
        public override void OnMove(Vector2 p) { if (_down) Finger(p); }
        public override void OnUp(Vector2 p) => _down = false;

        private void Finger(Vector2 world)
        {
            if (Done) return;
            var f = ToBox(world);
            bool help = Time.time - _lastProgress > 12f;
            float tol = Tolerance * (help ? 1.5f : 1f);
            if (_dotPhase) { TapDot(f, tol * 1.2f); return; }

            int ahead = help ? LookAhead + 4 : LookAhead;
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
            _lastProgress = Time.time;
            if (_reached - _fxAt >= 5)
            {
                _fxAt = _reached;
                S.Fx("sparkle", BoxToWorld(path[_reached]), 2);
                S.Sfx.Play("tick", 0.5f, 0.05f, 0.05f, 1f + _reached / (float)path.Length * 0.6f);
            }
            if (_reached < path.Length - 2) { PlaceNext(); return; }

            InkAlong(path, _reached, path.Length - 1);
            Target.Kick(0.06f);
            S.Sfx.Play("pop", 0.8f);
            _s++;
            _reached = _fxAt = 0;
            if (_s < _strokes.Count) { _chose = _rings[_s] == 0; PlaceNext(); return; }
            if (_shape.dots is { Count: > 0 }) StartDots();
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

        private void PlaceNext()
        {
            var path = _strokes[_s];
            _next.anchoredPosition = BoxToLocal(path[Mathf.Min(_reached + (_reached == 0 ? 0 : 1), path.Length - 1)]);
        }

        // ─────────────────────────── the dots ───────────────────────────

        private void StartDots()
        {
            _dotPhase = true;
            _lastProgress = Time.time;
            DOTween.Kill(_next);
            _next.gameObject.SetActive(false);
            foreach (var d in _shape.dots)
            {
                var at = new Vector2(d[0], d[1]);
                float rad = d.Length > 2 ? d[2] : 40;
                var mark = Mark(new Color(0.48f, 0.36f, 0.84f, 1f), Mathf.Max(0.09f, rad * 2.6f / _shape.size));
                mark.anchoredPosition = BoxToLocal(at);
                mark.localScale = Vector3.zero;
                var m = mark;
                mark.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetTarget(mark)
                    .OnComplete(() => m.DOScale(1.18f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetTarget(m));
                _dots.Add((mark, at, rad));
            }
            _dotsLeft = _dots.Count;
            S.Say("letter_dot");
        }

        private void TapDot(Vector2 f, float tol)
        {
            for (int i = 0; i < _dots.Count; i++)
            {
                var (mark, at, rad) = _dots[i];
                if (mark == null || !mark.gameObject.activeSelf) continue;
                if ((at - f).magnitude > tol + rad) continue;
                DOTween.Kill(mark);
                mark.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetTarget(mark).OnComplete(() => mark.gameObject.SetActive(false));
                Paint(_inkPx, at, at, rad / Scale + 3f, InkColor);
                _inkTex.SetPixels32(_inkPx);
                _inkTex.Apply(false);
                S.Fx("sparkle", BoxToWorld(at), 6);
                S.Sfx.Play("pop");
                _lastProgress = Time.time;
                if (--_dotsLeft <= 0) Finish();
                return;
            }
        }

        private void Finish()
        {
            Done = true;
            Target.Art.DOColor(GlyphDone, 0.35f).SetTarget(Target);
            _ink.DOFade(0f, 0.5f).SetTarget(_ink);
            _guide.DOFade(0f, 0.3f).SetTarget(_guide);
            Target.Hop(70f, 0.4f);
        }

        // ─────────────────────────── hints ───────────────────────────

        public override Gesture Hint()
        {
            if (Done) return null;
            if (_dotPhase)
            {
                foreach (var (mark, at, _) in _dots)
                    if (mark != null && mark.gameObject.activeSelf) return Gesture.Tap(BoxToWorld(at), 1);
                return null;
            }
            var path = _strokes[_s];
            int a = _reached, b = Mathf.Min(_reached + 16, path.Length - 1);
            var g = new Gesture { speed = 520f, hold = 0.2f };
            for (int i = a; i <= b; i += 2) g.points.Add(BoxToWorld(path[i]));
            if (g.points.Count < 2) g.points.Add(BoxToWorld(path[b]));
            return g;
        }

        public override string HintSay => _dotPhase ? "letter_dot" : D.say;

        // ─────────────────────────── drawing ───────────────────────────

        private RawImage Overlay(string name)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            var rt = img.rectTransform;
            rt.SetParent(Target.Body, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A pulsing ring on the letter (where to go next, where a dot goes); size in letter heights.</summary>
        private RectTransform Mark(Color c, float size)
        {
            var img = new GameObject("Mark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            img.sprite = _ring;
            img.color = c;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.SetParent(Target.Body, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            float side = Mathf.Max(70f, size * Target.Size.y);
            rt.sizeDelta = new Vector2(side, side);
            return rt;
        }

        private Texture2D NewTex() =>
            new(_tw, _tw, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        private void DrawGuide()
        {
            var px = new Color32[_tw * _tw];
            foreach (var path in _strokes)
                for (int i = 0; i < path.Length; i += 3) Paint(px, path[i], path[i], 8f, GuideColor);
            foreach (var path in _strokes) Paint(px, path[0], path[0], 12f, GuideColor);
            _guideTex.SetPixels32(px);
            _guideTex.Apply(false);
            _guide.texture = _guideTex;
        }

        private void InkAlong(Vector2[] path, int from, int to)
        {
            for (int i = from; i < to; i++) Paint(_inkPx, path[i], path[i + 1], 22f, InkColor);
            _inkTex.SetPixels32(_inkPx);
            _inkTex.Apply(false);
        }

        /// <summary>A round-capped soft line between two box points into a half-size buffer (y up).</summary>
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
                int k = y * _tw + x;
                byte al = (byte)Mathf.Max(px[k].a, c.a * cover);
                px[k] = new Color32(c.r, c.g, c.b, al);
            }
        }

        public override void Dispose()
        {
            if (_next != null) DOTween.Kill(_next);
            foreach (var (m, _, _) in _dots) if (m != null) { DOTween.Kill(m); m.gameObject.SetActive(false); }
            if (_guideTex != null) Object.Destroy(_guideTex);
            if (_inkTex != null) Object.Destroy(_inkTex);
        }
    }
}
