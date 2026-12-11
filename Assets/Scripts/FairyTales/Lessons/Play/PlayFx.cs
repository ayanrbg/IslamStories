using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.Play
{
    /// <summary>
    /// Particles inside the UI, one mesh per texture (one draw call): dust, sparkles, flour, splashes, sugar,
    /// bubbles, steam. Lives in the world layer, so the camera zooms them with the props. The textures are
    /// drawn in code until the style sheet of effects is drawn (Resources/Play/fx/&lt;kind&gt; replaces them).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class FxLayer : MaskableGraphic
    {
        public Texture2D tex;

        private struct P
        {
            public Vector2 pos, vel;
            public float age, life, size0, size1, rot, spin, grav, drag, sway, phase;
            public bool alongVel;
            public Color c;
        }

        private readonly List<P> _ps = new();

        public override Texture mainTexture => tex != null ? tex : s_WhiteTexture;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public int Count => _ps.Count;

        /// <summary><paramref name="scale"/>: world units per screen unit, so a burst looks the same size in a wide shot and a close-up.</summary>
        public void Emit(Vector2 at, FxPreset p, int count, Vector2 push = default, float scale = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                float ang = Random.Range(p.angle.x, p.angle.y) * Mathf.Deg2Rad;
                float spd = Random.Range(p.speed.x, p.speed.y) * scale;
                var q = new P
                {
                    pos = at + Random.insideUnitCircle * p.spread * scale,
                    vel = new Vector2(Mathf.Cos(ang) * (p.mirror && Random.value < 0.5f ? -1f : 1f), Mathf.Sin(ang)) * spd + push,
                    life = Random.Range(p.life.x, p.life.y),
                    size0 = Random.Range(p.size0.x, p.size0.y) * scale,
                    rot = Random.Range(0f, 360f),
                    spin = Random.Range(-p.spin, p.spin),
                    grav = p.gravity * scale,
                    drag = p.drag,
                    sway = p.sway * scale,
                    phase = Random.Range(0f, 6.28f),
                    alongVel = p.alongVelocity,
                    c = p.colors[Random.Range(0, p.colors.Length)],
                };
                q.size1 = q.size0 * p.grow;
                _ps.Add(q);
            }
        }

        private void Update()
        {
            if (_ps.Count == 0) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);
            for (int i = _ps.Count - 1; i >= 0; i--)
            {
                var q = _ps[i];
                q.age += dt;
                if (q.age >= q.life) { _ps.RemoveAt(i); continue; }
                q.vel.y += q.grav * dt;
                q.vel *= 1f / (1f + q.drag * dt);
                q.pos += (q.vel + new Vector2(Mathf.Sin(q.age * 5f + q.phase) * q.sway, 0f)) * dt;
                q.rot += q.spin * dt;
                _ps[i] = q;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var q in _ps)
            {
                float t = q.age / q.life;
                // Quick fade in, long fade out; size eases between the two ends.
                float a = Mathf.Min(1f, t / 0.1f) * (t < 0.55f ? 1f : 1f - (t - 0.55f) / 0.45f);
                float s = Mathf.Lerp(q.size0, q.size1, 1f - (1f - t) * (1f - t)) * 0.5f;
                if (s <= 0.2f) continue;
                var col = q.c;
                col.a *= a;
                float rot = q.alongVel && q.vel.sqrMagnitude > 1f ? Mathf.Atan2(q.vel.y, q.vel.x) * Mathf.Rad2Deg - 90f : q.rot;
                float cs = Mathf.Cos(rot * Mathf.Deg2Rad), sn = Mathf.Sin(rot * Mathf.Deg2Rad);
                var ax = new Vector2(cs, sn) * s;
                var ay = new Vector2(-sn, cs) * s;
                int b = vh.currentVertCount;
                var c32 = (Color32)col;
                vh.AddVert(q.pos - ax - ay, c32, new Vector2(0, 0));
                vh.AddVert(q.pos - ax + ay, c32, new Vector2(0, 1));
                vh.AddVert(q.pos + ax + ay, c32, new Vector2(1, 1));
                vh.AddVert(q.pos + ax - ay, c32, new Vector2(1, 0));
                vh.AddTriangle(b, b + 1, b + 2);
                vh.AddTriangle(b, b + 2, b + 3);
            }
        }
    }

    /// <summary>How a kind of particle flies. Angles in degrees (0 = right, 90 = up); sizes and speeds in screen
    /// units (the canvas is 1080 tall), turned into world units by the camera zoom when emitted.</summary>
    public class FxPreset
    {
        public string kind = "dot";
        public int count = 10;
        public Vector2 angle = new(0, 360), speed = new(100, 300), life = new(0.5f, 0.8f), size0 = new(30, 50);
        public float grow = 1f, gravity, drag = 2f, spin, sway, spread = 10f;
        public bool alongVelocity;
        /// <summary>Half of the particles fly the other way (left and right puffs from one point).</summary>
        public bool mirror;
        /// <summary>Drawn behind the props (dust raised around a landing thing, not over it).</summary>
        public bool under;
        public Color[] colors = { Color.white };

        private static Color C(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;

        public static readonly Dictionary<string, FxPreset> All = new()
        {
            // A soft puff of dust where something lands.
            ["dust"] = new FxPreset { kind = "dot", count = 12, angle = new(2, 28), speed = new(260, 560), life = new(0.45f, 0.7f), size0 = new(48, 76), grow = 2.2f, gravity = 40f, drag = 4.5f, spread = 8f, mirror = true, under = true, colors = new[] { C("#FFFAF2B0"), C("#F6EADAB0") } },
            // The flash of a success: one ring that grows fast and fades (under the stars).
            ["flash"] = new FxPreset { kind = "ring", count = 1, angle = new(90, 90), speed = new(0, 0), life = new(0.4f, 0.45f), size0 = new(140, 140), grow = 5.5f, drag = 0f, spread = 0f, colors = new[] { C("#FFFFFFD8") } },
            // A few big stars that spin out: the main «well done».
            ["stars"] = new FxPreset { kind = "star", count = 7, angle = new(0, 360), speed = new(700, 1200), life = new(0.7f, 1f), size0 = new(170, 240), grow = 0.2f, gravity = -900f, drag = 2.2f, spin = 260f, spread = 10f, colors = new[] { C("#FFD54A"), C("#FFC23A"), C("#FFE58A") } },
            // A burst of little stars: «well done».
            ["sparkle"] = new FxPreset { kind = "star", count = 16, angle = new(0, 360), speed = new(520, 1100), life = new(0.6f, 0.95f), size0 = new(80, 135), grow = 0.15f, gravity = -700f, drag = 2.6f, spin = 300f, spread = 20f, colors = new[] { C("#FFD54A"), C("#FFFFFF"), C("#FF9EC4"), C("#9EE3FF") } },
            // Flour from kneading: rises and spreads slowly.
            ["flour"] = new FxPreset { kind = "dot", count = 5, angle = new(40, 140), speed = new(160, 380), life = new(0.7f, 1.1f), size0 = new(34, 56), grow = 2.4f, gravity = 30f, drag = 2.2f, sway = 20f, spread = 25f, colors = new[] { C("#FFFFFFE8"), C("#FFFDF5E0") } },
            // Water drops, pointing where they fly.
            ["splash"] = new FxPreset { kind = "drop", count = 12, angle = new(45, 135), speed = new(560, 1100), life = new(0.5f, 0.75f), size0 = new(50, 78), grow = 0.6f, gravity = -1900f, drag = 0.6f, spread = 20f, alongVelocity = true, colors = new[] { C("#8FD3FF"), C("#BDE7FF"), C("#FFFFFF") } },
            // A stream from a jug: drops falling in a line.
            ["stream"] = new FxPreset { kind = "drop", count = 2, angle = new(265, 275), speed = new(80, 180), life = new(0.45f, 0.6f), size0 = new(48, 64), grow = 0.85f, gravity = -1700f, drag = 0.3f, spread = 8f, alongVelocity = true, colors = new[] { C("#7CC8FF"), C("#A8DBFF") } },
            // Hot oil drops (smaller, golden).
            // Milk from a jug: a white stream.
            ["milk"] = new FxPreset { kind = "drop", count = 2, angle = new(265, 275), speed = new(80, 180), life = new(0.45f, 0.6f), size0 = new(50, 66), grow = 0.85f, gravity = -1700f, drag = 0.3f, spread = 8f, alongVelocity = true, colors = new[] { C("#FFFFFF"), C("#FFF8EC") } },
            // Flour poured from a sack: soft white lumps that fall and puff.
            ["flourfall"] = new FxPreset { kind = "dot", count = 3, angle = new(255, 285), speed = new(60, 160), life = new(0.5f, 0.7f), size0 = new(34, 54), grow = 1.6f, gravity = -1500f, drag = 0.6f, sway = 15f, spread = 18f, colors = new[] { C("#FFFFFF"), C("#FFFDF5") } },
            ["oil"] = new FxPreset { kind = "drop", count = 10, angle = new(55, 125), speed = new(420, 820), life = new(0.4f, 0.6f), size0 = new(36, 54), grow = 0.6f, gravity = -1800f, drag = 0.5f, spread = 30f, alongVelocity = true, colors = new[] { C("#FFC94A"), C("#FFE08A") } },
            // Sugar or snow from a sieve: falls slowly and sways.
            ["sugar"] = new FxPreset { kind = "dot", count = 4, angle = new(250, 290), speed = new(50, 150), life = new(0.8f, 1.1f), size0 = new(22, 34), grow = 0.9f, gravity = -520f, drag = 1.5f, sway = 40f, spread = 55f, colors = new[] { C("#FFFFFF"), C("#FFFDF6") } },
            // Bubbles in a pot or in foam: rise and grow.
            ["bubbles"] = new FxPreset { kind = "ring", count = 5, angle = new(70, 110), speed = new(90, 220), life = new(0.5f, 0.9f), size0 = new(36, 62), grow = 1.6f, gravity = 80f, drag = 1.5f, sway = 25f, spread = 60f, colors = new[] { C("#FFFFFFD0"), C("#FFF4C8D0") } },
            // Steam: slow, big, faint.
            ["steam"] = new FxPreset { kind = "dot", count = 2, angle = new(80, 100), speed = new(70, 150), life = new(1.4f, 2f), size0 = new(90, 140), grow = 3f, gravity = 15f, drag = 0.8f, sway = 30f, spread = 40f, colors = new[] { C("#FFFFFF60") } },
            // Soap foam: white-pink bubbles that stay a moment.
            ["foam"] = new FxPreset { kind = "ring", count = 7, angle = new(0, 360), speed = new(60, 200), life = new(0.7f, 1.2f), size0 = new(60, 110), grow = 1.4f, gravity = 0f, drag = 3f, spread = 40f, colors = new[] { C("#FFFFFFE0"), C("#F8D8FFE0"), C("#D8EEFFE0") } },
        };
    }

    /// <summary>Particle and shadow textures drawn in code: soft dot, four-point sparkle, drop, ring, soft ellipse.</summary>
    public static class FxTextures
    {
        private static readonly Dictionary<string, Texture2D> Cache = new();

        public static Texture2D Get(string kind)
        {
            if (Cache.TryGetValue(kind, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("Play/fx/" + kind);
            if (t == null) t = Draw(kind);
            Cache[kind] = t;
            return t;
        }

        private static Texture2D Draw(string kind)
        {
            int w = 64, h = 64;
            if (kind == "shadow") { w = 128; h = 48; }
            if (kind == "light") return Light();
            if (kind == "touch") { w = 128; h = 128; }
            if (kind == "round" || kind == "band") { w = 128; h = 128; }
            if (kind == "rays") { w = 256; h = 256; }
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                float a = kind switch
                {
                    "star" => Star(u, v),
                    "drop" => Drop(u, v),
                    "ring" => Ring(u, v),
                    "shadow" => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)), 1.6f),
                    "touch" => Touch(u, v),
                    // A crisp disc (9-sliced into pills and rounded cards), a ring band, soft sun rays.
                    "round" => Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) * w * 0.5f),
                    "band" => Band(u, v, w),
                    "rays" => Rays(u, v),
                    _ => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)), 1.3f),
                };
                byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f);
                px[y * w + x] = kind == "shadow" ? new Color32(60, 40, 30, b)
                    : kind == "touch" ? TouchColor(u, v, b) : new Color32(255, 255, 255, b);
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "fx_" + kind };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        /// <summary>
        /// The light over a scene: a warm glow from the upper left (where windows are) and gently darker
        /// corners, so a flat background gets depth and the eye goes to the middle.
        /// </summary>
        private static Texture2D Light()
        {
            const int w = 256, h = 144;
            var px = new Color32[w * h];
            var warm = new Color(1f, 0.97f, 0.86f);
            var dark = new Color(0.36f, 0.24f, 0.16f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                float dx = (u - 0.5f) * 1.6f, dy = v - 0.5f;
                float vig = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1.0f, Mathf.Sqrt(dx * dx + dy * dy) * 1.25f)) * 0.2f;
                float gx = (u - 0.18f) * 1.6f, gy = v - 0.9f;
                float g = Mathf.Clamp01(1f - Mathf.Sqrt(gx * gx + gy * gy) / 0.75f);
                float glow = g * g * 0.16f;
                float a = vig + glow * (1f - vig);
                var c = a > 0.0001f ? (dark * vig + warm * glow * (1f - vig)) / a : Color.clear;
                px[y * w + x] = new Color(c.r, c.g, c.b, a);
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "fx_light" };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        private static float Band(float u, float v, int w)
        {
            float d = Mathf.Sqrt(u * u + v * v), px = w * 0.5f;
            return Mathf.Clamp01((1f - d) * px) * Mathf.Clamp01((d - 0.8f) * px);
        }

        private static float Rays(float u, float v)
        {
            float d = Mathf.Sqrt(u * u + v * v);
            float ang = Mathf.Atan2(v, u);
            float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 6f)), 4f);
            float fall = Mathf.Clamp01(1f - d);
            return ray * Mathf.Pow(fall, 1.2f) * 0.9f + Mathf.Clamp01(1f - d * 2f) * 0.25f;
        }

        // The touch point: a white disc, a thin lilac rim, a soft shadow around.
        private static float Touch(float u, float v)
        {
            float d = Mathf.Sqrt(u * u + v * v);
            float disc = Mathf.Clamp01((0.62f - d) * 40f);
            float shadow = Mathf.Clamp01(1f - (d - 0.6f) / 0.38f) * 0.3f;
            return Mathf.Max(disc * 0.92f, d > 0.6f ? shadow : 0f);
        }

        private static Color32 TouchColor(float u, float v, byte a)
        {
            float d = Mathf.Sqrt(u * u + v * v);
            if (d > 0.63f) return new Color32(70, 50, 110, a);          // shadow
            if (d > 0.52f) return new Color32(196, 176, 246, a);        // rim
            return new Color32(255, 255, 255, a);
        }

        // Four rounded points (an astroid) with a soft glow around.
        private static float Star(float u, float v)
        {
            float s = Mathf.Pow(Mathf.Abs(u), 0.5f) + Mathf.Pow(Mathf.Abs(v), 0.5f);
            float core = Mathf.Clamp01((1f - s) * 6f);
            float glow = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)) * 0.35f;
            return Mathf.Max(core, glow * glow);
        }

        // A round bottom and a point on top (the texture is turned along the flight).
        private static float Drop(float u, float v)
        {
            float cy = -0.35f, r = 0.55f;
            float d = Mathf.Sqrt(u * u + (v - cy) * (v - cy));
            float body = Mathf.Clamp01((r - d) * 12f);
            float tip = v > cy ? Mathf.Clamp01((r * (1f - (v - cy) / (1f - cy)) - Mathf.Abs(u)) * 12f) : 0f;
            float a = Mathf.Max(body, tip);
            // A white highlight inside is left to the colour; the edge is a bit darker via alpha.
            return a;
        }

        private static float Ring(float u, float v)
        {
            float d = Mathf.Sqrt(u * u + v * v);
            float edge = Mathf.Clamp01(1f - Mathf.Abs(d - 0.78f) / 0.16f);
            float fill = d < 0.78f ? 0.18f : 0f;
            float shine = Mathf.Clamp01(1f - Mathf.Sqrt((u + 0.35f) * (u + 0.35f) + (v - 0.35f) * (v - 0.35f)) / 0.2f);
            return Mathf.Max(edge, Mathf.Max(fill, shine)) * (d < 0.96f ? 1f : 0f);
        }
    }
}
