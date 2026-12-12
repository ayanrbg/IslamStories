using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.Play
{
    /// <summary>
    /// A prop on the stage, alive (plan §2.16): it never just appears, moves in a straight line or stops dead.
    /// Its look is composed every frame from independent parts, so effects never fight over the transform:
    /// a squash spring (jelly), a rotation spring (wobble), a hop/arc height, a lift while held, a tilt
    /// from the finger's speed, an appear scale and an idle breath. The root sits on the contact point
    /// (where the prop touches the table); the body's pivot is its bottom centre, so squashes look like weight.
    /// </summary>
    public class PropView : MonoBehaviour
    {
        public string Id;
        public PlayPropData Data;
        public RectTransform Root, Body;
        public Graphic Art, Over;
        public Image Shadow;
        public Vector2 Size;
        public Vector2 Home;
        public bool Alive;

        public SoftSprite Soft => Art as SoftSprite;
        /// <summary>The picture shown now.</summary>
        public Sprite Picture => GetSprite(Art);
        /// <summary>The prop this one sits on (see <see cref="PlayPropData.on"/>), or null.</summary>
        public PropView Parent { get; private set; }
        public Vector2 Pos
        {
            get => Parent == null ? Root.anchoredPosition : Parent.Pos + new Vector2(0f, Parent.Height) + Root.anchoredPosition;
            set => Root.anchoredPosition = Parent == null ? value : value - Parent.Pos - new Vector2(0f, Parent.Height);
        }

        /// <summary>Puts this prop inside <paramref name="parent"/>'s body: it moves, squashes and hops with it.</summary>
        public void AttachTo(PropView parent)
        {
            var at = Pos;
            Root.SetParent(parent.Body, false);
            Root.anchorMin = Root.anchorMax = new Vector2(0.5f, 0f);
            Parent = parent;
            Pos = at;
            Home = at;
        }

        /// <summary>Takes this prop out of the one it sits in, back onto the stage's layer, where it is now.</summary>
        public void Detach()
        {
            if (Parent == null) return;
            var at = Pos;
            var top = Parent;
            while (top.Parent != null) top = top.Parent;
            Root.SetParent(top.Root.parent, false);
            Root.anchorMin = Root.anchorMax = new Vector2(0.5f, 0.5f);
            Parent = null;
            Pos = at;
        }
        public float Height => _hop + _arc + _lift * LiftHeight;
        /// <summary>The middle of the picture, in world units (where sparkles burst, where a hand points).</summary>
        public Vector2 Center => Pos + new Vector2(0f, Size.y * 0.5f + Height);
        public Vector2 Top => Pos + new Vector2(0f, Size.y + Height);

        private const float LiftHeight = 40f;
        private float _jelly, _jellyV, _wob, _wobV;
        private float _hop, _arc, _lift, _liftTarget, _tilt, _appear = 1f;
        private Vector2 _follow, _vel;
        private bool _following;
        private float _phase, _nextWiggle;
        private float _shadowAlpha = 0.22f;
        private Tween _hopTween, _arcTween, _appearTween, _blendTween;

        public bool Held => _following;
        /// <summary>A held tilt (a jug pouring), eased in and out.</summary>
        public float Tilt => _pourTilt;
        public void SetTilt(float deg) => _pourTiltTarget = deg;
        private float _pourTilt, _pourTiltTarget;
        private Vector2 _morph = Vector2.one;
        private Tween _morphTween;

        /// <summary>Slowly changes shape (dough flattens as it is kneaded): a lasting scale under all the juice.</summary>
        public Tween Morph(Vector2 to, float time = 0.35f)
        {
            _morphTween?.Kill();
            _morphTween = DOTween.To(() => _morph, v => _morph = v, to, time).SetEase(Ease.OutBack, 1.6f).SetTarget(this);
            return _morphTween;
        }

        /// <summary>The lasting size right now (see <see cref="Morph"/>).</summary>
        public Vector2 MorphNow => _morph;

        /// <summary>Sets the lasting size at once (a step that grows a thing with the finger's progress).</summary>
        public void SetMorph(Vector2 v)
        {
            _morphTween?.Kill();
            _morph = v;
        }

        /// <summary>How much of the picture shows (1 — all, 0 — gone): mud that comes off under the soap.</summary>
        public void SetFade(float a)
        {
            if (Art != null) { var c = Art.color; c.a = Mathf.Clamp01(a); Art.color = c; }
        }

        public void Init(PlayPropData d)
        {
            Data = d;
            Id = d.id;
            Home = new Vector2(d.x, d.y);
            Pos = Home;
            _phase = UnityEngine.Random.Range(0f, 6.28f);
            _nextWiggle = Time.time + UnityEngine.Random.Range(1.5f, 4f);
            _shadowAlpha = d.shadow ? 0.22f : 0f;
            _morph = Vector2.one * (d.scale > 0f ? d.scale : 1f);
            Alive = !d.hidden;
            gameObject.SetActive(Alive);
            Apply();
        }

        // ─────────────────────────── juice ───────────────────────────

        /// <summary>
        /// A springy impulse: <paramref name="squash"/> &gt; 0 flattens (landing, a tap), &lt; 0 stretches (a take-off);
        /// <paramref name="rot"/> — a wobble in degrees. Both ring out on their own.
        /// </summary>
        public void Kick(float squash, float rot = 0f)
        {
            if (Data != null && Data.still) return;
            _jellyV += squash * 18f;
            _wobV += rot * 14f;
            if (Soft != null && Mathf.Abs(squash) > 0.01f) Soft.Squish(squash * 0.35f);
        }

        /// <summary>A jump on the spot: stretches up, squashes on landing.</summary>
        public Tween Hop(float height = 110f, float time = 0.42f, Action landed = null)
        {
            _hopTween?.Kill();
            Kick(-0.12f);
            var s = DOTween.Sequence().SetTarget(this);
            s.Append(DOTween.To(() => _hop, v => _hop = v, height, time * 0.5f).SetEase(Ease.OutQuad));
            s.Append(DOTween.To(() => _hop, v => _hop = v, 0f, time * 0.5f).SetEase(Ease.InQuad));
            s.OnComplete(() => { Kick(0.2f); landed?.Invoke(); });
            _hopTween = s;
            return s;
        }

        /// <summary>Pops in: grows out of nothing past its size and settles with a wobble.</summary>
        public Tween Pop(float delay = 0f)
        {
            Show();
            _appearTween?.Kill();
            _appear = 0f;
            Apply();
            _appearTween = DOTween.To(() => _appear, v => _appear = v, 1f, 0.5f).SetEase(Ease.OutBack, 2.4f).SetDelay(delay)
                .OnStart(() => Kick(-0.1f, UnityEngine.Random.Range(-6f, 6f))).SetTarget(this);
            return _appearTween;
        }

        /// <summary>Drops in from above and lands with a squash (the props of a new shot).</summary>
        public Tween DropIn(float delay, float from = 420f, Action landed = null)
        {
            Show();
            _hopTween?.Kill();
            _hop = from;
            _appear = 1f;
            Body.gameObject.SetActive(false);
            Shadow.enabled = false;
            Apply();
            var t = DOTween.To(() => _hop, v => _hop = v, 0f, 0.38f).SetEase(Ease.InQuad).SetDelay(delay)
                .OnStart(() => { Body.gameObject.SetActive(true); Shadow.enabled = true; Kick(-0.15f); })
                .OnComplete(() => { Kick(0.24f, UnityEngine.Random.Range(-4f, 4f)); landed?.Invoke(); }).SetTarget(this);
            _hopTween = t;
            return t;
        }

        /// <summary>Squashes and shrinks away (a puff of dust is the stage's part).</summary>
        public Tween Puff(float delay = 0f)
        {
            _appearTween?.Kill();
            _appearTween = DOTween.To(() => _appear, v => _appear = v, 0f, 0.28f).SetEase(Ease.InBack, 2f).SetDelay(delay)
                .OnStart(() => Kick(0.18f)).OnComplete(Hide).SetTarget(this);
            return _appearTween;
        }

        public void Show()
        {
            Alive = true;
            gameObject.SetActive(true);
            Body.gameObject.SetActive(true);
            Shadow.enabled = true;
        }

        public void Hide()
        {
            Alive = false;
            gameObject.SetActive(false);
        }

        // ─────────────────────────── finger ───────────────────────────

        /// <summary>Picked up: lifts, grows a little, its shadow spreads; then follows <see cref="MoveTo"/>.</summary>
        public void Grab()
        {
            _following = true;
            _follow = Pos;
            _vel = Vector2.zero;
            _liftTarget = 1f;
            _arcTween?.Kill();
            _arc = 0f;
            Kick(-0.1f);
        }

        public void MoveTo(Vector2 p) => _follow = p;

        public void Release()
        {
            _following = false;
            _liftTarget = 0f;
        }

        /// <summary>Flies to <paramref name="to"/> along an arc and lands with a squash.</summary>
        public Tween FlyTo(Vector2 to, float arc = 120f, float time = 0.4f, Action landed = null, float landSquash = 0.22f)
        {
            _following = false;
            _liftTarget = 0f;
            _arcTween?.Kill();
            var from = Pos;
            float t0 = 0f;
            _arcTween = DOTween.To(() => t0, v =>
                {
                    t0 = v;
                    Pos = Vector2.LerpUnclamped(from, to, v);
                    _arc = arc * 4f * v * (1f - v);
                }, 1f, time).SetEase(Ease.InOutSine)
                .OnComplete(() => { _arc = 0f; Kick(landSquash, UnityEngine.Random.Range(-5f, 5f)); landed?.Invoke(); }).SetTarget(this);
            return _arcTween;
        }

        /// <summary>Back home, a bit sad but bouncy (a drop that missed).</summary>
        public Tween ReturnHome(Action landed = null) => FlyTo(Home, 90f, 0.38f, landed, 0.15f);

        /// <summary>The finger point is on this prop (generous: little fingers miss).</summary>
        public bool Contains(Vector2 world, float pad = 1.25f)
        {
            if (!Alive) return false;
            var l = world - Pos;
            float hw = Size.x * 0.5f * pad;
            float bottom = -Size.y * (pad - 1f) * 0.5f - 20f, top = Size.y * (1f + (pad - 1f) * 0.5f) + Height;
            return l.x >= -hw && l.x <= hw && l.y >= bottom && l.y <= top;
        }

        // ─────────────────────────── states ───────────────────────────

        /// <summary>Puts <paramref name="next"/> on top, invisible; <see cref="Blend"/> shows it, <see cref="Commit"/> keeps it.</summary>
        public void Prepare(Sprite next)
        {
            if (next == null || Over == null) return;
            SetSprite(Over, next);
            Over.color = new Color(1f, 1f, 1f, 0f);
            Over.gameObject.SetActive(true);
        }

        public void Blend(float t)
        {
            if (Over == null || !Over.gameObject.activeSelf) return;
            Over.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t));
        }

        public void Commit()
        {
            if (Over == null || !Over.gameObject.activeSelf) return;
            SetSprite(Art, GetSprite(Over));
            Over.color = new Color(1f, 1f, 1f, 0f);
            Over.gameObject.SetActive(false);
        }

        /// <summary>Turns into another look over <paramref name="time"/> seconds.</summary>
        public Tween CrossFade(Sprite next, float time = 0.35f)
        {
            if (next == null) return null;
            Prepare(next);
            float t = 0f;
            _blendTween?.Kill();
            _blendTween = DOTween.To(() => t, v => { t = v; Blend(v); }, 1f, time).SetEase(Ease.InOutSine).OnComplete(Commit).SetTarget(this);
            return _blendTween;
        }

        public static void SetSprite(Graphic g, Sprite s)
        {
            if (g is Image img) img.sprite = s;
            else if (g is SoftSprite soft) { soft.sprite = s; soft.SetAllDirty(); }
        }

        private static Sprite GetSprite(Graphic g) => g is Image img ? img.sprite : g is SoftSprite s ? s.sprite : null;

        // ─────────────────────────── every frame ───────────────────────────

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);

            // Springs: squash ~2.8 wobbles a second, rotation a bit slower; both lightly damped (bouncy).
            _jellyV += (-320f * _jelly - 11f * _jellyV) * dt;
            _jelly += _jellyV * dt;
            _wobV += (-200f * _wob - 8f * _wobV) * dt;
            _wob += _wobV * dt;
            _jelly = Mathf.Clamp(_jelly, -0.4f, 0.4f);

            if (_following)
            {
                Pos = Vector2.SmoothDamp(Pos, _follow, ref _vel, 0.05f, Mathf.Infinity, dt);
                float tiltTo = Mathf.Clamp(-_vel.x * 0.008f, -16f, 16f);
                _tilt = Mathf.Lerp(_tilt, tiltTo, 1f - Mathf.Exp(-14f * dt));
            }
            else _tilt = Mathf.Lerp(_tilt, 0f, 1f - Mathf.Exp(-10f * dt));
            _lift = Mathf.Lerp(_lift, _liftTarget, 1f - Mathf.Exp(-16f * dt));
            _pourTilt = Mathf.Lerp(_pourTilt, _pourTiltTarget, 1f - Mathf.Exp(-7f * dt));

            // A living tool wiggles now and then, as if it wanted to be picked.
            if (Data?.idle == "alive" && !_following && Time.time > _nextWiggle)
            {
                _nextWiggle = Time.time + UnityEngine.Random.Range(2.5f, 4.5f);
                Kick(-0.06f, UnityEngine.Random.value < 0.5f ? -5f : 5f);
            }
            Apply();
        }

        private void Apply()
        {
            if (Body == null) return;
            float breath = 0f;
            if (Data != null && (Data.idle == "breathe" || Data.idle == "alive") && !_following)
                breath = Mathf.Sin(Time.time * 2.6f + _phase) * 0.016f;
            // Running water trembles: fast, thin, never still.
            if (Data?.idle == "flow") breath = -(Mathf.Sin(Time.time * 37f + _phase) * 0.5f + Mathf.Sin(Time.time * 23f) * 0.5f) * 0.05f;
            float grow = _lift * 0.07f;
            float sx = _appear * (1f + _jelly + grow - breath * 0.5f);
            float sy = _appear * (1f - _jelly + grow + breath);
            Body.localScale = new Vector3(sx * _morph.x, sy * _morph.y, 1f);
            float lift = Data != null && Data.centred ? Size.y * (1f - _morph.y) * 0.5f : 0f;
            // A soap bubble drifts: bobs up and down and sways a little.
            var drift = Data?.idle == "float" ? new Vector2(Mathf.Cos(Time.time * 1.1f + _phase) * 14f, Mathf.Sin(Time.time * 1.7f + _phase) * 22f) : Vector2.zero;
            Body.anchoredPosition = new Vector2(drift.x, Height + lift + drift.y);
            Body.localEulerAngles = new Vector3(0f, 0f, _wob + _tilt + _pourTilt);

            if (Shadow != null)
            {
                float up = Mathf.Clamp01(Height / 420f);
                float k = _appear * (1f - 0.45f * up) * (1f + _jelly * 0.5f);
                Shadow.rectTransform.localScale = new Vector3(k, k, 1f);
                Shadow.color = new Color(1f, 1f, 1f, _shadowAlpha * (1f - 0.6f * up));
            }
        }

        private void OnDestroy() => DOTween.Kill(this);
    }
}
