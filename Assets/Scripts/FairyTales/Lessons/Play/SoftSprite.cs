using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace FairyTales.Lessons.Play
{
    /// <summary>
    /// A picture drawn on a grid of vertices that can be dented, smeared and squashed, and wobbles back like
    /// dough or jelly (plan §2.16: soft things are not stiff pictures). Every vertex is a damped spring to its
    /// rest place. <see cref="Poke"/> pushes the vertices near the finger, <see cref="Squish"/> squashes the
    /// whole thing. A second SoftSprite can <see cref="follow"/> this one (a cross-faded state on top).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SoftSprite : MaskableGraphic
    {
        public Sprite sprite;
        /// <summary>Use another SoftSprite's dents (an overlay with the next state of the same dough).</summary>
        public SoftSprite follow;

        /// <summary>Spring stiffness and damping: ~2.5 wobbles a second, settles in about a second.</summary>
        public float stiffness = 120f, damping = 7.5f;

        private const int N = 12;
        private readonly Vector2[] _d = new Vector2[(N + 1) * (N + 1)];
        private readonly Vector2[] _v = new Vector2[(N + 1) * (N + 1)];
        private readonly List<SoftSprite> _followers = new();
        private bool _moving;

        public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (follow != null && !follow._followers.Contains(this)) follow._followers.Add(this);
        }

        protected override void OnDisable()
        {
            if (follow != null) follow._followers.Remove(this);
            base.OnDisable();
        }

        private Vector2[] Disp => follow != null ? follow._d : _d;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (sprite == null) return;
            var r = GetPixelAdjustedRect();
            var uv = DataUtility.GetOuterUV(sprite);
            var d = Disp;
            // Displacements are kept in fractions of the size, so a resized prop keeps its dents.
            var c = (Color32)color;
            for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N, v = j / (float)N;
                var k = j * (N + 1) + i;
                var p = new Vector2(r.xMin + (u + d[k].x) * r.width, r.yMin + (v + d[k].y) * r.height);
                vh.AddVert(p, c, new Vector2(Mathf.Lerp(uv.x, uv.z, u), Mathf.Lerp(uv.y, uv.w, v)));
            }
            for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                int a = j * (N + 1) + i, b = a + 1, e = a + N + 1, f = e + 1;
                vh.AddTriangle(a, e, f);
                vh.AddTriangle(a, f, b);
            }
        }

        /// <summary>
        /// The finger at <paramref name="local"/> (this graphic's local units) moved by <paramref name="delta"/>:
        /// the dough under it is dragged along and bulges away from the fingertip.
        /// </summary>
        public void Poke(Vector2 local, Vector2 delta, float radius = 0.4f, float drag = 1.3f, float bulge = 0.45f)
        {
            var r = rectTransform.rect;
            if (r.width < 1f || r.height < 1f) return;
            var p = new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
            var dv = new Vector2(delta.x / r.width, delta.y / r.height);
            float speed = Mathf.Min(dv.magnitude, 0.08f);
            for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++)
            {
                var k = j * (N + 1) + i;
                var at = new Vector2(i / (float)N, j / (float)N) + _d[k];
                var to = at - p;
                float dist = to.magnitude / radius;
                if (dist >= 1f) continue;
                float w = (1f - dist * dist) * (1f - dist * dist);
                // The bottom row sits on the board: it slides less. The outline moves less than the inside,
                // so the drawn edge bends but never thickens into a smear.
                float pin = 0.35f + 0.65f * (j / (float)N);
                float u0 = i / (float)N, v0 = j / (float)N;
                pin *= 0.4f + 0.6f * Mathf.Clamp01(Mathf.Min(Mathf.Min(u0, 1f - u0), Mathf.Min(v0, 1f - v0)) * 5f);
                _v[k] += (dv * drag * 60f + (dist > 0.001f ? to.normalized : Vector2.zero) * bulge * speed * 60f) * w * pin;
            }
            _moving = true;
        }

        /// <summary>A squash of the whole thing (positive: flatter and wider), springing back with a wobble.</summary>
        public void Squish(float amount)
        {
            for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++)
            {
                var k = j * (N + 1) + i;
                float u = i / (float)N - 0.5f, v = j / (float)N;
                _v[k] += new Vector2(u * amount * 2.2f, -v * amount * 1.6f) * 8f;
            }
            _moving = true;
        }

        private void Update()
        {
            if (follow != null || !_moving) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            float energy = 0f;
            for (int k = 0; k < _d.Length; k++)
            {
                var a = -stiffness * _d[k] - damping * _v[k];
                _v[k] += a * dt;
                _d[k] += _v[k] * dt;
                // Never torn apart, however wild the finger.
                if (_d[k].sqrMagnitude > 0.0169f) _d[k] = _d[k].normalized * 0.13f;
                energy += _d[k].sqrMagnitude + _v[k].sqrMagnitude * 0.01f;
            }
            if (energy < 1e-7f)
            {
                for (int k = 0; k < _d.Length; k++) _d[k] = _v[k] = Vector2.zero;
                _moving = false;
            }
            SetVerticesDirty();
            foreach (var f in _followers) if (f != null) f.SetVerticesDirty();
        }
    }
}
