using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace FairyTales.Lessons.Play
{
    /// <summary>A gesture of the hint hand (or of the demo finger, which really presses).</summary>
    public class Gesture
    {
        public List<Vector2> points = new();
        /// <summary>&gt; 0: taps at the first point instead of a path.</summary>
        public int taps;
        /// <summary>World units a second along the path.</summary>
        public float speed = 900f;
        /// <summary>Hold the finger still at the start before moving (a grab).</summary>
        public float hold = 0.15f;
        /// <summary>Keep the finger down at the end (pouring takes a while).</summary>
        public float holdEnd;

        public static Gesture Tap(Vector2 at, int taps = 2) => new() { points = { at }, taps = taps };
        public static Gesture Path(float speed, params Vector2[] pts) => new() { points = new List<Vector2>(pts), speed = speed };
    }

    /// <summary>
    /// One simple gesture of a level (plan §2.16). No wrong moves: a miss gently undoes itself, a tap where a
    /// drag is expected still works (the thing flies by itself). Every touch answers at once.
    /// </summary>
    public abstract class PlayStep
    {
        protected PlayStage S;
        protected PlayStepData D;
        public bool Done { get; protected set; }

        public static PlayStep Create(PlayStepData d, PlayStage s)
        {
            PlayStep step = d.type switch
            {
                "drag" => new DragStep(),
                "tap" => new TapStep(),
                "rub" => new RubStep(),
                "shake" => new ShakeStep(),
                "pour" => new PourStep(),
                "swipe" => new SwipeStep(),
                "trace" => new TraceStep(),
                "cook" => new CookStep(),
                "scrub" => new ScrubStep(),
                "faucet" => new FaucetStep(),
                _ => null,
            };
            if (step == null) { Debug.LogWarning($"[Play] unknown step type {d.type}"); return null; }
            step.S = s;
            step.D = d;
            return step;
        }

        public virtual void Begin() { }
        public virtual void OnDown(Vector2 p) { }
        public virtual void OnMove(Vector2 p) { }
        public virtual void OnUp(Vector2 p) { }
        public virtual void Tick(float dt) { }
        /// <summary>Wrap-up after <see cref="Done"/> (things still flying land first).</summary>
        public virtual IEnumerator Finish() { yield break; }
        public abstract Gesture Hint();
        /// <summary>Where the «well done» sparkles burst.</summary>
        public virtual Vector2 Focus => Target != null ? Target.Center : Vector2.zero;
        public virtual bool Busy => false;
        /// <summary>Idle seconds before the hint (the stage's default if ≤ 0).</summary>
        public virtual float HintAfter => -1f;
        /// <summary>Autoplay: idle seconds before the demo finger plays (a child thinks a moment first).</summary>
        public virtual float DemoAfter => 0.8f;
        /// <summary>The hint really presses (the phrase button's one-time demo: the child sees what a press does).</summary>
        public virtual bool HintPresses => false;
        /// <summary>What the voice says again with a hint (the dots of a letter have their own prompt).</summary>
        public virtual string HintSay => D.say;
        /// <summary>Frees what the step made (textures, endless tweens).</summary>
        public virtual void Dispose() { }

        protected PropView Target => S.Prop(D.target);
        protected PropView Tool => S.Prop(D.tool);
        protected Sprite StateSprite(PropView p) =>
            p?.Data?.states != null && D.state != null && p.Data.states.TryGetValue(D.state, out var s) ? S.Sprite(s) : null;
    }

    // ─────────────────────────── drag: bring things to a target ───────────────────────────

    public class DragStep : PlayStep
    {
        private readonly List<PropView> _left = new();
        private readonly List<Vector2> _slots = new();
        private int _placed, _flying;
        private PropView _held;
        private Vector2 _grabOffset, _downAt;
        private bool _moved, _over;
        private UnityEngine.UI.Image _ghost;

        public override bool Busy => _flying > 0 || _held != null;

        /// <summary>A stack: a pale copy of the next item at its place.</summary>
        private void NextGhost()
        {
            S.DropGhost(_ghost);
            _ghost = null;
            if (D.stack && _left.Count > 0) _ghost = S.Ghost(_left[0], _slots[Mathf.Min(_placed, _slots.Count - 1)]);
        }

        public override void Dispose() => S.DropGhost(_ghost);

        public override void Begin()
        {
            foreach (var id in D.items ?? new List<string>())
            {
                var p = S.Prop(id);
                if (p != null) { _left.Add(p); p.Home = p.Pos; }
            }
            var t = Target;
            int n = _left.Count;
            for (int i = 0; i < n; i++)
            {
                if (D.slots != null && i < D.slots.Count && D.slots[i].Length >= 2)
                    _slots.Add(t.Pos + new Vector2(D.slots[i][0], D.slots[i][1]));
                else
                {
                    // Spread along the target's top: a plate holds them side by side.
                    float span = t.Size.x * 0.42f;
                    float x = n == 1 ? 0f : Mathf.Lerp(-span, span, i / (float)(n - 1));
                    _slots.Add(t.Pos + new Vector2(x, D.land == "into" ? t.Size.y * 0.6f : t.Size.y * 0.25f));
                }
            }
            NextGhost();
        }

        private bool InZone(PropView item)
        {
            var t = Target;
            var c = item.Center;
            var tc = t.Pos + new Vector2(0f, t.Size.y * 0.5f);
            var half = new Vector2(t.Size.x * 0.65f + item.Size.x * 0.25f, t.Size.y * 0.75f + item.Size.y * 0.35f);
            return Mathf.Abs(c.x - tc.x) < half.x && Mathf.Abs(c.y - tc.y) < half.y;
        }

        public override void OnDown(Vector2 p)
        {
            if (_held != null) return;
            // The topmost under the finger; in a stack, where things overlap (dishes in the sink), the one that goes next.
            int hit = D.stack && _left.Count > 0 && _left[0].Contains(p) ? 0 : _left.FindLastIndex(it => it.Contains(p));
            if (hit >= 0)
            {
                _held = _left[hit];
                // The item jumps a little above the finger, so the finger does not hide it.
                _grabOffset = _held.Pos - p + new Vector2(0f, -_held.Size.y * 0.15f);
                _downAt = p;
                _moved = false;
                // Lifted out of what it sat in (a colander): it is on the stage again.
                _held.Detach();
                _held.Grab();
                S.BringToFront(_held);
                S.Sfx.Play("pick");
                return;
            }
            // A touch on the target or on empty table: the target answers anyway.
            if (Target.Contains(p)) { Target.Kick(0.1f, 3f); S.Sfx.Play("tick", 0.6f); }
        }

        public override void OnMove(Vector2 p)
        {
            if (_held == null) return;
            if ((p - _downAt).sqrMagnitude > 30f * 30f) _moved = true;
            _held.MoveTo(p + _grabOffset);
            bool over = InZone(_held);
            if (over && !_over) { Target.Kick(0.06f, 2f); S.Sfx.Play("tick", 0.5f); }
            _over = over;
        }

        public override void OnUp(Vector2 p)
        {
            if (_held == null) return;
            var item = _held;
            _held = null;
            item.Release();
            _over = false;
            if (D.stack && item != _left[0])
            {
                // Not this one yet: it goes back, the one that goes next hops, its outline breathes.
                S.Sfx.Play("back", 0.7f);
                item.ReturnHome();
                _left[0].Hop(80f);
                if (_ghost != null) _ghost.rectTransform.DOPunchScale(Vector3.one * 0.12f, 0.35f).SetTarget(_ghost);
            }
            else if (!_moved || InZone(item) || (D.stack && (item.Pos - _slots[Mathf.Min(_placed, _slots.Count - 1)]).magnitude < item.Size.x * 0.8f))
                Place(item, _moved ? 70f : 220f, _moved ? 0.3f : 0.55f);
            else
            {
                S.Sfx.Play("back", 0.7f);
                item.ReturnHome();
            }
        }

        private void Place(PropView item, float arc, float time)
        {
            _left.Remove(item);
            var slot = _slots[Mathf.Min(_placed, _slots.Count - 1)];
            _placed++;
            _flying++;
            if (D.stack)
            {
                // The next outline shows once this one has landed (not under it in flight).
                S.DropGhost(_ghost);
                _ghost = null;
                DOVirtual.DelayedCall(time + 0.05f, NextGhost).SetTarget(S);
            }
            if (time > 0.4f) S.Sfx.Play("whoosh", 0.5f);
            if (D.land == "give")
            {
                // Handed over: it flies to the person's hands and is gone with a sparkle; the person stays still.
                item.FlyTo(slot, arc + 40f, time + 0.1f, () =>
                {
                    item.Puff();
                    S.Fx(D.fx ?? "sparkle", slot, 10);
                    S.Sfx.Play("chime", 0.8f);
                    S.Punch(0.01f);
                    _flying--;
                }, 0.12f);
            }
            else if (D.land == "into")
            {
                item.FlyTo(slot, arc + 80f, time, () =>
                {
                    // Sinks into the pot: a splash, the pot jumps, bubbles.
                    item.Puff();
                    S.Fx(D.fx ?? "splash", slot + new Vector2(0f, 10f));
                    S.Fx("bubbles", slot);
                    S.Sfx.Play("splash");
                    Target.Kick(0.16f, Random.Range(-4f, 4f));
                    _flying--;
                }, 0.1f);
            }
            else
            {
                item.FlyTo(slot, arc, time, () =>
                {
                    S.Fx(D.fx ?? "dust", slot);
                    S.Sfx.Play("plop");
                    Target.Kick(0.1f, Random.Range(-3f, 3f));
                    item.Home = slot;
                    if (D.stick) item.AttachTo(Target);
                    _flying--;
                });
            }
            if (_left.Count == 0) Done = true;
        }

        public override IEnumerator Finish()
        {
            while (_flying > 0) yield return null;
        }

        public override Gesture Hint()
        {
            if (_left.Count == 0) return null;
            var item = _left[0];
            var from = item.Center;
            var to = D.stack ? _slots[Mathf.Min(_placed, _slots.Count - 1)] + new Vector2(0f, item.Size.y * 0.5f) : Target.Pos + new Vector2(0f, Target.Size.y * 0.6f);
            var mid = (from + to) * 0.5f + new Vector2(0f, 160f);
            return Gesture.Path(1000f, from, mid, to);
        }

        public override Vector2 Focus => Target.Center;
    }

    // ─────────────────────────── tap: knock, light, ring ───────────────────────────

    public class TapStep : PlayStep
    {
        private int _taps;
        private Sprite _next;
        /// <summary>Things to pop, one tap each (soap bubbles); they pop in when the step starts.</summary>
        private readonly List<PropView> _pops = new();
        private Vector2 _last;

        public override void Begin()
        {
            float k = 0f;
            foreach (var id in D.items ?? new List<string>())
            {
                if (S.Prop(id) is not { } p) continue;
                _pops.Add(p);
                if (!p.Alive) { p.Pop(k); k += 0.15f; }
            }
            if (_pops.Count > 0) { S.Sfx.Play("pop", 0.6f); return; }
            _next = StateSprite(Target);
            if (_next != null) Target.Prepare(_next);
        }

        public override void OnDown(Vector2 p)
        {
            if (Done) return;
            if (_pops.Count > 0) { PopAt(p); return; }
            if (!Target.Contains(p)) return;
            _taps++;
            Target.Kick(0.2f, Random.Range(-6f, 6f));
            S.Fx(D.fx ?? "sparkle", p, 6);
            S.Sfx.Play("pop", 1f, 0.05f, 0.04f, 1f + _taps * 0.08f);
            if (_next != null) Target.Blend(_taps / (float)Mathf.Max(1, D.count));
            if (_taps >= Mathf.Max(1, D.count))
            {
                Target.Commit();
                Done = true;
            }
        }

        private void PopAt(Vector2 p)
        {
            PropView hit = null;
            float best = float.MaxValue;
            foreach (var b in _pops)
            {
                float d = (b.Center - p).sqrMagnitude;
                if (b.Contains(p, 1.3f) && d < best) { best = d; hit = b; }
            }
            if (hit == null) return;
            _pops.Remove(hit);
            _taps++;
            _last = hit.Center;
            S.Fx(D.fx ?? "foam", hit.Center, 6);
            S.Fx("splash", hit.Center, 5);
            S.Sfx.Play("pop", 1f, 0.05f, 0.04f, 1f + _taps * 0.1f);
            hit.Puff();
            if (_pops.Count == 0) Done = true;
        }

        public override Vector2 Focus => _taps > 0 && D.items is { Count: > 0 } ? _last : base.Focus;

        public override Gesture Hint() => _pops.Count > 0 ? Gesture.Tap(_pops[0].Center, 1) : Gesture.Tap(Target.Center, 2);
    }

    // ─────────────────────────── rub: knead, scrub, polish ───────────────────────────

    public class RubStep : PlayStep
    {
        private bool _rubbing;
        private Vector2 _last;
        private float _travel, _fxAt, _sndAt;
        private Sprite _next;
        private int _milestone;
        private float Need => D.amount > 0f ? D.amount : 3000f;

        public override void Begin()
        {
            _next = StateSprite(Target);
            if (_next != null) Target.Prepare(_next);
        }

        public override void OnDown(Vector2 p)
        {
            if (!Target.Contains(p, 1.15f)) return;
            _rubbing = true;
            _last = p;
            Target.Kick(0.1f);
            S.Sfx.Play("squish", 0.7f);
        }

        public override void OnMove(Vector2 p)
        {
            if (!_rubbing || Done) return;
            var delta = p - _last;
            _last = p;
            if (!Target.Contains(p, 1.25f)) return;
            float d = Mathf.Min(delta.magnitude, 120f);
            _travel += d;

            var soft = Target.Soft;
            if (soft != null)
            {
                var local = (Vector2)soft.rectTransform.InverseTransformPoint(S.Main.TransformPoint(p));
                var localDelta = (Vector2)soft.rectTransform.InverseTransformVector(S.Main.TransformVector(delta));
                soft.Poke(local, localDelta);
            }
            else Target.Kick(0f, Mathf.Clamp(delta.x * 0.05f, -3f, 3f));

            if (_travel - _fxAt > 90f) { _fxAt = _travel; S.Fx(D.fx ?? "flour", p + new Vector2(0f, 30f), -1, delta * 2f); }
            if (_travel - _sndAt > 380f) { _sndAt = _travel; S.Sfx.Play("squish", 0.6f); Target.Kick(0.07f); }

            float t = Mathf.Clamp01(_travel / Need);
            if (_next != null) Target.Blend(t);
            int m = Mathf.FloorToInt(t * 3f);
            if (m > _milestone && m < 3)
            {
                _milestone = m;
                // Progress shows in the thing itself: kneaded dough spreads and settles lower.
                // Grows a little, evenly: never squashed (a squashed picture looks stretched).
                if (Target.Soft != null) Target.Morph(Vector2.one * (Target.Data.scale > 0f ? Target.Data.scale : 1f) * (1f + 0.03f * m));
                Target.Kick(0.12f, Random.Range(-4f, 4f));
                S.Fx("sparkle", Target.Center, 5);
                S.Sfx.Play("pop", 0.6f, 0.04f, 0.04f, 1f + m * 0.12f);
            }
            if (t >= 1f)
            {
                Target.Commit();
                Done = true;
            }
        }

        public override void OnUp(Vector2 p) => _rubbing = false;

        public override Gesture Hint()
        {
            var c = Target.Pos + new Vector2(0f, Target.Size.y * 0.5f);
            float rx = Target.Size.x * 0.3f, ry = Target.Size.y * 0.22f;
            var g = new Gesture { speed = 1100f, hold = 0.1f };
            for (int i = 0; i <= 40; i++)
            {
                float a = i / 20f * Mathf.PI * 2f;
                g.points.Add(c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry));
            }
            return g;
        }
    }

    // ─────────────────────────── shake: a sieve, a salt shaker, a watering can over things ───────────────────────────

    public class ShakeStep : PlayStep
    {
        private PropView _tool;
        private readonly List<PropView> _items = new();
        private readonly List<float> _size0 = new();
        private bool _held;
        private Vector2 _grabOffset, _last;
        private float _travel, _fxAt, _sndAt;
        private float Need => D.amount > 0f ? D.amount : 2400f;

        public override void Begin()
        {
            _tool = Tool;
            _tool.Home = _tool.Pos;
            foreach (var id in D.items ?? new List<string>())
            {
                var p = S.Prop(id);
                if (p == null) continue;
                _items.Add(p);
                _size0.Add(p.MorphNow.x);
                var s = StateSprite(p);
                if (s != null) p.Prepare(s);
            }
        }

        private Rect Zone()
        {
            var r = new Rect();
            bool first = true;
            foreach (var p in _items.Count > 0 ? _items : new List<PropView> { Target })
            {
                if (p == null) continue;
                var pr = new Rect(p.Pos.x - p.Size.x / 2f, p.Pos.y, p.Size.x, p.Size.y);
                if (first) { r = pr; first = false; }
                else r = Rect.MinMaxRect(Mathf.Min(r.xMin, pr.xMin), Mathf.Min(r.yMin, pr.yMin), Mathf.Max(r.xMax, pr.xMax), Mathf.Max(r.yMax, pr.yMax));
            }
            return r;
        }

        /// <summary>Where things fall from: the bottom middle of the tool's picture.</summary>
        private Vector2 Spout => _tool.Pos + new Vector2(0f, _tool.Height + _tool.Size.y * 0.25f);

        public override void OnDown(Vector2 p)
        {
            if (!_tool.Contains(p, 1.3f)) return;
            _held = true;
            _grabOffset = _tool.Pos - p;
            _last = p;
            _tool.Grab();
            S.BringToFront(_tool);
            S.Sfx.Play("pick");
        }

        public override void OnMove(Vector2 p)
        {
            if (!_held || Done) return;
            var delta = p - _last;
            _last = p;
            _tool.MoveTo(p + _grabOffset);
            var z = Zone();
            var sp = Spout;
            bool over = sp.x > z.xMin - 40f && sp.x < z.xMax + 40f && sp.y > z.yMin;
            if (!over) return;
            _travel += Mathf.Min(delta.magnitude, 120f);
            if (_travel - _fxAt > 26f) { _fxAt = _travel; S.Fx(D.fx ?? "sugar", sp); }
            if (_travel - _sndAt > 160f) { _sndAt = _travel; S.Sfx.Play("shake", 0.6f); }
            float t = Mathf.Clamp01(_travel / Need);
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].Blend(t);
                // Rolled out: the dough spreads under the pin as it turns into the sheet.
                if (D.grow > 0f) _items[i].SetMorph(Vector2.one * Mathf.Lerp(_size0[i], D.grow, t));
            }
            if (t >= 1f)
            {
                foreach (var it in _items) { it.Commit(); it.Kick(0.12f); }
                Done = true;
                Release();
            }
        }

        public override void OnUp(Vector2 p) { if (_held) Release(); }

        private void Release()
        {
            _held = false;
            _tool.Release();
            _tool.ReturnHome();
        }

        public override Gesture Hint()
        {
            // A rolling pin goes back and forth across the middle (from/to: the line, from the first item's contact point).
            if (D.from is { Length: 2 } && D.to is { Length: 2 } && _items.Count > 0)
            {
                var a = _items[0].Pos + D.From;
                var b = _items[0].Pos + D.To;
                return Gesture.Path(800f, _tool.Center, a, b, a, b);
            }
            var z = Zone();
            var from = _tool.Center;
            float y = z.yMax + _tool.Size.y * 0.1f;
            return Gesture.Path(900f, from,
                new Vector2(z.xMin + z.width * 0.2f, y), new Vector2(z.xMax - z.width * 0.2f, y),
                new Vector2(z.xMin + z.width * 0.2f, y), new Vector2(z.xMax - z.width * 0.2f, y));
        }

        public override Vector2 Focus => Zone().center;
    }

    // ─────────────────────────── pour: a jug or a kumgan over a glass, a basin, a plant ───────────────────────────

    public class PourStep : PlayStep
    {
        private PropView _tool;
        private bool _held;
        private Vector2 _grabOffset;
        private float _poured, _fxAt, _sndAt;
        private Sprite _next;
        /// <summary>What the water washes away (foam on the hands): fades as it pours.</summary>
        private readonly List<PropView> _wash = new();
        private float Need => D.amount > 0f ? D.amount : 2.2f;

        public override void Begin()
        {
            _tool = Tool;
            _tool.Home = _tool.Pos;
            _next = StateSprite(Target);
            if (_next != null) Target.Prepare(_next);
            foreach (var id in D.items ?? new List<string>())
                if (S.Prop(id) is { Alive: true } p) _wash.Add(p);
        }

        public override void OnDown(Vector2 p)
        {
            if (!_tool.Contains(p, 1.3f)) return;
            _held = true;
            _grabOffset = _tool.Pos - p;
            _tool.Grab();
            S.BringToFront(_tool);
            S.Sfx.Play("pick");
        }

        public override void OnMove(Vector2 p)
        {
            if (_held) _tool.MoveTo(p + _grabOffset);
        }

        public override void OnUp(Vector2 p)
        {
            if (!_held) return;
            _held = false;
            _tool.Release();
            _tool.SetTilt(0f);
            if (!Done) _tool.ReturnHome();
        }

        /// <summary>The vessel is above the target: pouring.</summary>
        private bool Over(out float side)
        {
            var t = Target;
            side = Mathf.Sign(t.Pos.x - _tool.Pos.x);
            float dx = Mathf.Abs(_tool.Pos.x - t.Pos.x);
            float above = _tool.Pos.y + _tool.Height - (t.Pos.y + t.Size.y * 0.6f);
            return dx < t.Size.x * 0.5f + _tool.Size.x * 0.6f && above > 0f && above < 900f;
        }

        public override void Tick(float dt)
        {
            if (!_held || Done) return;
            if (!Over(out var side)) { _tool.SetTilt(0f); return; }
            // Tilts towards the target, the stream starts once it is tilted enough.
            _tool.SetTilt(-side * 62f);
            if (Mathf.Abs(_tool.Tilt) < 40f) return;
            _poured += dt;
            // The spout turns with the vessel (the body tilts around its foot), so the water leaves the spout, not the lid.
            var off = (Vector2)(Quaternion.Euler(0f, 0f, _tool.Tilt) * new Vector3(side * _tool.Size.x * 0.45f, _tool.Size.y * 0.62f, 0f));
            var spout = _tool.Pos + new Vector2(0f, _tool.Height) + off;
            if (_poured - _fxAt > 0.03f)
            {
                _fxAt = _poured;
                S.Fx(D.fx ?? "stream", spout, 2, new Vector2(side * 120f, 0f));
            }
            if (_poured - _sndAt > 0.22f)
            {
                _sndAt = _poured;
                S.Sfx.Play("pour", 0.7f);
                // Where the stream lands: water splashes, milk and flour puff white.
                string land = D.fx switch { "flourfall" => "flour", "milk" => "dust", _ => "splash" };
                S.Fx(land, new Vector2(Mathf.Clamp(spout.x, Target.Pos.x - Target.Size.x * 0.45f, Target.Pos.x + Target.Size.x * 0.45f), Target.Pos.y + Target.Size.y * 0.7f), 3);
            }
            float t = Mathf.Clamp01(_poured / Need);
            if (_next != null) Target.Blend(t);
            foreach (var w in _wash) w.SetFade(1f - t);
            if (Random.value < dt * 4f) Target.Kick(0.04f);
            if (t >= 1f)
            {
                foreach (var w in _wash) { w.Hide(); w.SetFade(1f); }
                Target.Commit();
                Done = true;
                _held = false;
                _tool.Release();
                _tool.SetTilt(0f);
                _tool.ReturnHome();
            }
        }

        public override Gesture Hint()
        {
            var t = Target;
            var over = t.Pos + new Vector2(-t.Size.x * 0.6f, t.Size.y + _tool.Size.y * 0.4f);
            var g = Gesture.Path(800f, _tool.Center, over);
            g.holdEnd = Need + 0.6f;
            return g;
        }
    }

    // ─────────────────────────── scrub: soap or a towel follows the finger, mud and drops come off under it ───────────────────────────

    public class ScrubStep : PlayStep
    {
        private PropView _tool;
        private readonly List<PropView> _spots = new(), _become = new();
        private readonly List<float> _dirt = new();
        private bool _held;
        private Vector2 _grabOffset, _last;
        private float _travel, _fxAt, _sndAt;
        private int _left, _cleaned;
        /// <summary>Finger travel over one spot to clean it (or over the target, when there are no spots).</summary>
        private float Need => D.amount > 0f ? D.amount : (D.items is { Count: > 0 } ? 420f : 2000f);
        private float Reach => Mathf.Max(50f, _tool.Size.x * 0.42f);

        public override bool Busy => _held;

        public override void Begin()
        {
            _tool = Tool;
            _tool.Home = _tool.Pos;
            var items = D.items ?? new List<string>();
            for (int i = 0; i < items.Count; i++)
            {
                if (S.Prop(items[i]) is not { } p) continue;
                _spots.Add(p);
                _dirt.Add(1f);
                _become.Add(D.become != null && i < D.become.Count ? S.Prop(D.become[i]) : null);
            }
            _left = _spots.Count;
            if (D.erase)
                foreach (var sp in _spots) _layers.Add(EraseLayer.Make(sp));
        }

        private readonly List<EraseLayer> _layers = new();

        public override void OnDown(Vector2 p)
        {
            if (Done) return;
            // The tool, or the thing to clean: then the tool comes to the finger by itself (little hands miss).
            if (_tool.Contains(p, 1.3f)) _grabOffset = _tool.Pos - p;
            else if ((Target != null && Target.Contains(p, 1.1f)) || _spots.Exists(s => s.Alive && s.Contains(p, 1.4f)))
                _grabOffset = _tool.Pos - _tool.Center;
            else return;
            _held = true;
            _last = p;
            _tool.Grab();
            _tool.MoveTo(p + _grabOffset);
            S.BringToFront(_tool);
            S.Sfx.Play("pick");
        }

        public override void OnMove(Vector2 p)
        {
            if (!_held || Done) return;
            var delta = p - _last;
            _last = p;
            _tool.MoveTo(p + _grabOffset);
            float d = Mathf.Min(delta.magnitude, 120f);
            if (d <= 0f) return;
            var c = _tool.Center;
            bool rubbing = false;

            for (int i = 0; i < _spots.Count; i++)
            {
                if (_dirt[i] <= 0f) continue;
                var sp = _spots[i];
                if (D.erase)
                {
                    // A hole under the brush; the mud is gone when most of it is rubbed off.
                    if (_layers[i] == null || !_layers[i].Rub(S, c, Reach, d)) continue;
                    rubbing = true;
                    // Three quarters rubbed off is enough: the rest goes with the sparkle (a big dusty shelf took too long at 85%).
                    if (_layers[i].Left > 0.25f) continue;
                    _dirt[i] = 0f;
                    sp.Puff();
                    _left--;
                    _cleaned++;
                    if (_become[i] != null) _become[i].Pop();
                    S.Fx("sparkle", sp.Center, 8);
                    S.Sfx.Play("pop", 0.8f, 0.04f, 0.04f, 1f + _cleaned * 0.1f);
                    _tool.Kick(0.12f);
                    continue;
                }
                if ((sp.Center - c).magnitude > Reach + sp.Size.x * 0.4f) continue;
                rubbing = true;
                _dirt[i] -= d / Need;
                // Fades slowly at first, then goes: the mud lets go.
                sp.SetFade(Mathf.Clamp01(_dirt[i]) * 0.85f + (_dirt[i] > 0f ? 0.15f : 0f));
                if (_dirt[i] > 0f) continue;
                sp.Hide();
                sp.SetFade(1f);
                _left--;
                _cleaned++;
                var b = _become[i];
                if (b != null) b.Pop();
                S.Fx(D.fx ?? "foam", b != null ? b.Center : sp.Center, 8);
                S.Fx("sparkle", sp.Center, 4);
                S.Sfx.Play("pop", 0.8f, 0.04f, 0.04f, 1f + _cleaned * 0.1f);
                _tool.Kick(0.12f);
            }
            if (_spots.Count == 0 && Target != null && Target.Contains(c, 1.1f))
            {
                rubbing = true;
                _travel += d;
                if (_travel >= Need) _left = 0;
            }
            if (rubbing)
            {
                _fxAt += d;
                _sndAt += d;
                if (_fxAt > 70f) { _fxAt = 0f; S.Fx(D.fx ?? "foam", c, 2, delta * 2f); }
                if (_sndAt > 320f) { _sndAt = 0f; S.Sfx.Play("squish", 0.6f); }
                _tool.Kick(0f, Mathf.Clamp(delta.x * 0.04f, -3f, 3f));
            }
            if (_left <= 0)
            {
                Done = true;
                Release();
            }
        }

        public override void OnUp(Vector2 p) { if (_held) Release(); }

        private void Release()
        {
            _held = false;
            _tool.Release();
            _tool.ReturnHome();
        }

        public override Gesture Hint()
        {
            var pts = new List<Vector2> { _tool.Center };
            var dirty = new List<Vector2>();
            for (int i = 0; i < _spots.Count; i++)
                if (_dirt[i] > 0f)
                {
                    // A layer: over the blots that are left, not the middle of the picture.
                    if (D.erase && _layers[i] != null) dirty.AddRange(_layers[i].Blots(S, 3));
                    else dirty.Add(_spots[i].Center);
                }
            if (dirty.Count == 0 && Target != null) dirty.Add(Target.Center);
            foreach (var c in dirty)
            {
                // Little circles over each spot.
                for (int k = 0; k <= 12; k++)
                {
                    float a = k / 6f * Mathf.PI * 2f;
                    pts.Add(c + new Vector2(Mathf.Cos(a) * 75f, Mathf.Sin(a) * 45f));
                }
            }
            var g = Gesture.Path(750f, pts.ToArray());
            g.hold = 0.2f;
            return g;
        }

        public override Vector2 Focus => Target != null ? Target.Center : _spots.Count > 0 ? _spots[0].Center : _tool.Center;
    }

    /// <summary>
    /// A picture rubbed off where the tool goes (scrub + erase): a writable copy of the prop's sprite whose alpha
    /// drops in a soft circle under the brush. <see cref="Left"/> — how much of what was there at first is still there.
    /// </summary>
    public class EraseLayer
    {
        private const int MaxSide = 512, Grid = 8;
        private Texture2D _tex;
        private Color32[] _px;
        private bool[] _was;
        private int _w, _h, _total, _gone;
        private PropView _prop;

        public float Left => _total > 0 ? 1f - (float)_gone / _total : 0f;

        public static EraseLayer Make(PropView prop)
        {
            var src = prop.Picture;
            if (src == null) return null;
            // The whole sprite, empty margins too: textureRect is only the opaque part (a tight sprite), but the Image draws rect.
            var r = src.rect;
            float k = Mathf.Min(1f, MaxSide / Mathf.Max(r.width, r.height));
            var e = new EraseLayer { _prop = prop, _w = Mathf.Max(1, Mathf.RoundToInt(r.width * k)), _h = Mathf.Max(1, Mathf.RoundToInt(r.height * k)) };
            // A readable copy through the GPU: the imported texture itself is not readable.
            var rt = RenderTexture.GetTemporary(e._w, e._h, 0, RenderTextureFormat.ARGB32);
            var ts = new Vector2(src.texture.width, src.texture.height);
            Graphics.Blit(src.texture, rt, r.size / ts, r.position / ts);
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            e._tex = new Texture2D(e._w, e._h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            e._tex.ReadPixels(new Rect(0, 0, e._w, e._h), 0, 0);
            e._tex.Apply();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            e._px = e._tex.GetPixels32();
            e._was = new bool[e._px.Length];
            for (int i = 0; i < e._px.Length; i++)
                if (e._px[i].a > 64) { e._was[i] = true; e._total++; }
            PropView.SetSprite(prop.Art, Sprite.Create(e._tex, new Rect(0, 0, e._w, e._h), new Vector2(0.5f, 0.5f), 100f));
            return e;
        }

        private RectTransform Rt => _prop.Art.rectTransform;

        private Vector2 ToPixel(PlayStage s, Vector2 stage)
        {
            var local = (Vector2)Rt.InverseTransformPoint(s.Main.TransformPoint(stage));
            var rect = Rt.rect;
            return new Vector2((local.x - rect.xMin) / rect.width * _w, (local.y - rect.yMin) / rect.height * _h);
        }

        private Vector2 ToStage(PlayStage s, Vector2 px)
        {
            var rect = Rt.rect;
            var local = new Vector2(rect.xMin + px.x / _w * rect.width, rect.yMin + px.y / _h * rect.height);
            return s.Main.InverseTransformPoint(Rt.TransformPoint(local));
        }

        /// <summary>Rubs a soft hole of <paramref name="reach"/> (stage units) at <paramref name="at"/>; false when nothing was under it.</summary>
        public bool Rub(PlayStage s, Vector2 at, float reach, float travel)
        {
            var c = ToPixel(s, at);
            float r = reach / Mathf.Max(1f, Rt.rect.width * Rt.lossyScale.x / s.Main.lossyScale.x) * _w;
            if (c.x < -r || c.y < -r || c.x > _w + r || c.y > _h + r) return false;
            // Two or three passes take the mud off; the edge of the brush only thins it.
            float bite = Mathf.Clamp01(travel / 45f) * 0.55f;
            int x0 = Mathf.Max(0, (int)(c.x - r)), x1 = Mathf.Min(_w - 1, (int)(c.x + r));
            int y0 = Mathf.Max(0, (int)(c.y - r)), y1 = Mathf.Min(_h - 1, (int)(c.y + r));
            bool any = false;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = y * _w + x;
                if (_px[i].a == 0) continue;
                float dist = Mathf.Sqrt((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y)) / r;
                if (dist >= 1f) continue;
                float k = bite * (1f - dist * dist);
                byte before = _px[i].a;
                _px[i].a = (byte)Mathf.Max(0, before - Mathf.CeilToInt(255f * k));
                any = true;
                if (_was[i] && before > 64 && _px[i].a <= 64) _gone++;
            }
            if (any) { _tex.SetPixels32(_px); _tex.Apply(false); }
            return any;
        }

        /// <summary>Where most of the picture is still left: up to <paramref name="n"/> spots, for the hint.</summary>
        public List<Vector2> Blots(PlayStage s, int n)
        {
            var count = new int[Grid * Grid];
            for (int y = 0; y < _h; y += 2)
            for (int x = 0; x < _w; x += 2)
                if (_was[y * _w + x] && _px[y * _w + x].a > 64) count[y * Grid / _h * Grid + x * Grid / _w]++;
            var cells = new List<int>();
            for (int i = 0; i < count.Length; i++) if (count[i] > 12) cells.Add(i);
            cells.Sort((a, b) => count[b].CompareTo(count[a]));
            var res = new List<Vector2>();
            for (int k = 0; k < Mathf.Min(n, cells.Count); k++)
            {
                int cx = cells[k] % Grid, cy = cells[k] / Grid;
                res.Add(ToStage(s, new Vector2((cx + 0.5f) * _w / Grid, (cy + 0.5f) * _h / Grid)));
            }
            return res;
        }
    }

    // ─────────────────────────── swipe: cut, roll, wipe along a line ───────────────────────────

    public class SwipeStep : PlayStep
    {
        private bool _on;
        private float _best;
        private Vector2 A => Target.Pos + D.From;
        private Vector2 B => Target.Pos + D.To;

        public override void Begin() => S.ShowGuide(A, B);

        private float Along(Vector2 p, out float off)
        {
            var ab = B - A;
            float t = Vector2.Dot(p - A, ab) / ab.sqrMagnitude;
            var near = A + ab * Mathf.Clamp01(t);
            off = (p - near).magnitude;
            return t;
        }

        public override void OnDown(Vector2 p)
        {
            Along(p, out var off);
            if (off > 110f) return;
            _on = true;
            S.Sfx.Play("tick");
        }

        public override void OnMove(Vector2 p)
        {
            if (!_on || Done) return;
            float t = Along(p, out var off);
            if (off > 150f) return;
            if (t > _best + 0.04f)
            {
                _best = Mathf.Min(1f, t);
                S.SetGuideFill(_best);
                S.Fx("dust", A + (B - A) * _best, 1);
                S.Sfx.Play("swish", 0.5f, 0.1f, 0.12f);
            }
            if (_best >= 0.97f)
            {
                Done = true;
                S.HideGuide();
                Target.Kick(0.18f, Random.Range(-4f, 4f));
                var next = StateSprite(Target);
                if (next != null) Target.CrossFade(next, 0.2f);
                S.Fx(D.fx ?? "sparkle", (A + B) * 0.5f, 8);
            }
        }

        public override void OnUp(Vector2 p) => _on = false;

        public override Gesture Hint() => Gesture.Path(700f, A, B);

        public override Vector2 Focus => (A + B) * 0.5f;
    }

    // ─────────────────────────── cook: the child watches — it fries, turns golden, hops onto the plate ───────────────────────────

    public class CookStep : PlayStep
    {
        private PropView _pot;
        private readonly List<PropView> _items = new();
        private readonly List<Vector2> _slots = new();
        private float _t, _fxAt, _sndAt, _kickAt;
        private bool _launched;
        private int _flying;
        private float Need => D.amount > 0f ? D.amount : 2.4f;

        public override bool Busy => true;
        public override float HintAfter => 9999f;
        public override float DemoAfter => 9999f;

        public override void Begin()
        {
            _pot = Tool;
            var t = Target;
            foreach (var id in D.items ?? new List<string>())
                if (S.Prop(id) is { } p) _items.Add(p);
            int n = _items.Count;
            for (int i = 0; i < n; i++)
            {
                if (D.slots != null && i < D.slots.Count && D.slots[i].Length >= 2)
                    _slots.Add(t.Pos + new Vector2(D.slots[i][0], D.slots[i][1]));
                else
                {
                    float span = t.Size.x * 0.3f;
                    _slots.Add(t.Pos + new Vector2(n == 1 ? 0f : Mathf.Lerp(-span, span, i / (float)(n - 1)), t.Size.y * 0.3f));
                }
            }
        }

        /// <summary>The oil's surface: where it sizzles and where the pieces jump out.</summary>
        private Vector2 Surface(float dx = 0f) => _pot.Pos + new Vector2(dx, _pot.Size.y * 0.8f);

        public override void Tick(float dt)
        {
            if (_launched) { if (_flying == 0) Done = true; return; }
            _t += dt;
            // Sizzling: oil drops and bubbles, the pot trembles a little, crackles.
            if (_t - _fxAt > 0.12f)
            {
                _fxAt = _t;
                var at = Surface(Random.Range(-0.25f, 0.25f) * _pot.Size.x);
                S.Fx("bubbles", at, 2);
                if (Random.value < 0.5f) S.Fx("oil", at, 3);
            }
            if (_t - _sndAt > 0.45f) { _sndAt = _t; S.Sfx.Play("sizzle", 0.8f); }
            if (_t - _kickAt > 0.6f) { _kickAt = _t; _pot.Kick(0.05f, Random.Range(-2f, 2f)); }
            if (_t < Need) return;

            // Golden! One by one they hop out of the pot onto the plate.
            _launched = true;
            for (int i = 0; i < _items.Count; i++)
            {
                int k = i;
                var item = _items[i];
                var slot = _slots[i];
                float delay = 0.3f * i;
                _flying++;
                DOVirtual.DelayedCall(delay, () =>
                {
                    item.Pos = Surface((k - (_items.Count - 1) * 0.5f) * 60f);
                    S.BringToFront(item);
                    item.Pop();
                    item.Home = slot;
                    S.Fx("oil", item.Pos, 6);
                    S.Sfx.Play("pop", 0.9f, 0.05f, 0.04f, 1f + k * 0.1f);
                    _pot.Kick(0.12f, Random.Range(-4f, 4f));
                    item.FlyTo(slot, 380f, 0.6f, () =>
                    {
                        S.Fx("dust", slot, 6);
                        S.Sfx.Play("plop");
                        Target.Kick(0.1f, Random.Range(-3f, 3f));
                        _flying--;
                    });
                }).SetTarget(S);
            }
        }

        public override Gesture Hint() => null;

        public override Vector2 Focus => Target.Center;
    }

    // ─────────────────────────── faucet: tap the tap — water runs and washes the foam off; tap again — it stops ───────────────────────────

    public class FaucetStep : PlayStep
    {
        private bool _opening, _tapped;
        private float _t;
        private PropView _water;
        private readonly List<PropView> _wash = new();
        private float Need => D.amount > 0f ? D.amount : 2.4f;
        private Vector2 Spout => Target.Pos + D.From;
        private Vector2 Lands => Target.Pos + D.To;

        public override bool Busy => _tapped && !Done;

        public override void Begin()
        {
            _opening = !S.WaterOn;
            _water = Tool;
            foreach (var id in D.items ?? new List<string>())
                if (S.Prop(id) is { Alive: true } p) _wash.Add(p);
        }

        public override void OnDown(Vector2 p)
        {
            if (_tapped || !Target.Contains(p, 1.4f)) return;
            _tapped = true;
            Target.Kick(0.14f, Random.Range(-6f, 6f));
            var next = StateSprite(Target);
            if (next != null) Target.CrossFade(next, 0.15f);
            S.Sfx.Play("tick", 1f);
            S.Fx("sparkle", Target.Center, 5);
            if (_opening)
            {
                S.WaterFrom = Spout;
                S.WaterTo = Lands;
                S.WaterOn = true;
                if (_water != null) { _water.Pop(); _water.SetFade(0.9f); }
                S.Sfx.Play("splash", 0.8f);
                if (_wash.Count == 0) Done = true;
            }
            else
            {
                // Closed: the water stops at once — not a drop wasted.
                S.WaterOn = false;
                if (_water != null) _water.Puff();
                S.Fx("splash", Lands, 4);
                S.Sfx.Play("chime", 0.7f);
                Done = true;
            }
        }

        public override void Tick(float dt)
        {
            if (!_tapped || Done || !_opening) return;
            _t += dt;
            float k = Mathf.Clamp01(_t / Need);
            foreach (var w in _wash) w.SetFade(1f - k);
            if (k < 1f) return;
            foreach (var w in _wash) { S.Fx("sparkle", w.Center, 3); w.Hide(); w.SetFade(1f); }
            Done = true;
        }

        public override Gesture Hint() => _tapped ? null : Gesture.Tap(Target.Center, 1);

        public override Vector2 Focus => _opening ? Lands + new Vector2(0f, 80f) : Target.Center;
    }
}
