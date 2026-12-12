using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FairyTales.Lessons.Play
{
    /// <summary>
    /// Plays one level of a simple game (plan §2.16, stage 1): builds the little world from JSON, cuts the
    /// camera between shots, runs the steps one by one, answers every touch, shows the hint hand after a few
    /// idle seconds, celebrates each step and the end. With <see cref="autoplay"/> the hand plays the level
    /// itself (for the play-through videos the user reviews).
    ///
    /// Put it on a full-screen RectTransform under a canvas; everything else is made at run time.
    /// </summary>
    public partial class PlayStage : MonoBehaviour
    {
        /// <summary>The level JSON in Resources (without .json).</summary>
        public string level = "Play/levels/lab_kitchen";
        public Sprite handSprite;
        [NonSerialized] public bool autoplay;

        /// <summary>The hint hand waits this long for the child before showing the gesture.</summary>
        public float idleHint = 3.5f;

        public PlayLevel Level { get; private set; }
        public PlaySfx Sfx { get; private set; }
        public bool Finished { get; private set; }
        public RectTransform Main => _main;
        public event Action Completed;

        private RectTransform _view, _back, _main, _front, _overlay, _hand, _guide;
        private Image _backdrop, _handImg, _guideFill, _ripple, _dip;
        private readonly Dictionary<string, FxLayer> _fx = new();
        private FxLayer _under;
        private readonly Dictionary<string, PropView> _props = new();
        private readonly List<PropView> _order = new();
        private readonly Dictionary<string, Sprite> _sprites = new();
        private Sprite _shadowSprite;

        // Camera: the world point in the middle of the screen, how many units the screen is tall, the least width.
        private Vector2 _cam;
        private float _camH = 1600f, _camW;
        private float _punch, _punchV;
        private string _shot;

        private AudioSource _voice;
        private int _hints;
        /// <summary>The voice language (ru | kz | en): the app's lesson language unless set.</summary>
        public string lang;

        private PlayStep _step;
        private float _idle;
        private Coroutine _hint;
        private bool _finger; // the demo finger presses right now
        private int _pointer = int.MinValue;

        // ─────────────────────────── setup ───────────────────────────

        private void Start()
        {
#if UNITY_EDITOR
            // The play-through video (PlayLab.Record): the hand plays, frames are written.
            if (!string.IsNullOrEmpty(PlayerPrefs.GetString(PlayRecorder.Key, ""))) { autoplay = true; PlayRecorder.Begin(this); }
            else if (PlayerPrefs.GetInt("playlab.autoplay", 0) == 1) autoplay = true;
            if (string.IsNullOrEmpty(phraseStage)) phraseStage = PlayerPrefs.GetString("playlab.phrase", "");
#endif
            var json = Resources.Load<TextAsset>(level);
            if (json == null) { Debug.LogError($"[Play] no level {level}"); return; }
            Load(JsonConvert.DeserializeObject<PlayLevel>(json.text));
        }

        public void Load(PlayLevel lvl)
        {
            Level = lvl;
            Build();
            StartCoroutine(Run());
        }

        private void Build()
        {
            _view = (RectTransform)transform;
            Sfx = gameObject.GetComponent<PlaySfx>();
            if (Sfx == null) Sfx = gameObject.AddComponent<PlaySfx>();
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            if (string.IsNullOrEmpty(lang)) lang = LessonStrings.Lang;

            _backdrop = NewImage("Backdrop", _view, stretch: true);
            _backdrop.color = ColorUtility.TryParseHtmlString(Level.backdrop, out var bc) ? bc : new Color(0.95f, 0.9f, 0.82f);
            _backdrop.raycastTarget = false;
            if (!string.IsNullOrEmpty(Level.backdropSprite) && Sprite(Level.backdropSprite) is { } wall)
            {
                var pic = NewImage("Wall", _view, stretch: true);
                pic.sprite = wall;
                pic.raycastTarget = false;
                var fit = pic.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = wall.rect.width / wall.rect.height;
            }

            _back = NewLayer("Back");
            _main = NewLayer("Main");
            _front = NewLayer("Front");

            if (Level.light)
            {
                var tex = FxTextures.Get("light");
                var lightImg = NewImage("Light", _view, stretch: true);
                lightImg.sprite = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                lightImg.raycastTarget = false;
            }

            var shadowTex = FxTextures.Get("shadow");
            _shadowSprite = UnityEngine.Sprite.Create(shadowTex, new Rect(0, 0, shadowTex.width, shadowTex.height), new Vector2(0.5f, 0.5f));

            foreach (var d in Level.props) MakeProp(d);
            foreach (var p in _order)
                if (!string.IsNullOrEmpty(p.Data.on) && Prop(p.Data.on) is { } parent && parent != p) p.AttachTo(parent);

            foreach (var kind in new[] { "dot", "ring", "drop", "star" })
            {
                var go = new GameObject("Fx_" + kind, typeof(RectTransform), typeof(CanvasRenderer), typeof(FxLayer));
                var rt = (RectTransform)go.transform;
                rt.SetParent(_main, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = Vector2.zero;
                var fx = go.GetComponent<FxLayer>();
                fx.tex = FxTextures.Get(kind);
                fx.raycastTarget = false;
                _fx[kind] = fx;
            }

            // Dust under the props: right above the table (the props without shadows come first).
            {
                var go = new GameObject("Fx_dot_under", typeof(RectTransform), typeof(CanvasRenderer), typeof(FxLayer));
                var rt = (RectTransform)go.transform;
                rt.SetParent(_main, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = Vector2.zero;
                int at = 0;
                foreach (var p in _order) if (p.Root.parent == _main && !p.Data.shadow) at = Mathf.Max(at, p.Root.GetSiblingIndex() + 1);
                rt.SetSiblingIndex(at);
                var fx = go.GetComponent<FxLayer>();
                fx.tex = FxTextures.Get("dot");
                fx.raycastTarget = false;
                _under = fx;
            }

            // The dashed guide for swipes.
            _guide = new GameObject("Guide", typeof(RectTransform)).GetComponent<RectTransform>();
            _guide.SetParent(_main, false);
            _guide.anchorMin = _guide.anchorMax = new Vector2(0.5f, 0.5f);
            _guide.pivot = new Vector2(0f, 0.5f);
            _guideFill = NewImage("Fill", _guide, stretch: false);
            _guideFill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _guideFill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _guideFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _guideFill.color = new Color(1f, 1f, 1f, 0.95f);
            _guide.gameObject.SetActive(false);

            _dip = NewImage("Dip", _view, stretch: true);
            _dip.raycastTarget = false;
            var wallColor = _backdrop.color;
            _dip.color = new Color(wallColor.r, wallColor.g, wallColor.b, 0f);
            _dip.gameObject.SetActive(false);

            _overlay = NewRect("Overlay", _view, stretch: true);
            var pad = new GameObject("Pad", typeof(RectTransform), typeof(CanvasRenderer), typeof(PlayPad)).GetComponent<PlayPad>();
            pad.rectTransform.SetParent(_view, false);
            Stretch(pad.rectTransform);
            pad.stage = this;

            BuildUi();

            _handImg = NewImage("Hand", _overlay, stretch: false);
            _handImg.raycastTarget = false;
            _hand = _handImg.rectTransform;
            _hand.anchorMin = _hand.anchorMax = new Vector2(0.5f, 0.5f);
            if (handSprite != null)
            {
                // A drawn hand: its fingertip is at the pivot.
                _handImg.sprite = handSprite;
                _hand.pivot = new Vector2(0.2f, 0.92f);
                _hand.sizeDelta = new Vector2(240f, 240f);
            }
            else
            {
                // Until the hand is drawn (the old one was rejected): a clean touch point, a soft white disc
                // with a ring that ripples out at every press.
                var tex = FxTextures.Get("touch");
                _handImg.sprite = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                _hand.pivot = new Vector2(0.5f, 0.5f);
                _hand.sizeDelta = new Vector2(180f, 180f);
                var ring = FxTextures.Get("ring");
                _ripple = NewImage("Ripple", _hand, stretch: true);
                _ripple.sprite = UnityEngine.Sprite.Create(ring, new Rect(0, 0, ring.width, ring.height), new Vector2(0.5f, 0.5f));
                _ripple.raycastTarget = false;
                _ripple.color = new Color(1f, 1f, 1f, 0f);
            }
            _hand.gameObject.SetActive(false);
            _overlay.SetAsLastSibling();
        }

        private PropView MakeProp(PlayPropData d)
        {
            var layer = d.layer == "back" ? _back : d.layer == "front" ? _front : _main;
            var root = NewRect("Prop_" + d.id, layer, stretch: false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;
            var pv = root.gameObject.AddComponent<PropView>();
            pv.Root = root;

            var sprite = string.IsNullOrEmpty(d.sprite) ? null : Sprite(d.sprite);
            float w = d.w;
            float h = d.h > 0f ? d.h : sprite != null ? w * sprite.rect.height / sprite.rect.width * d.flat : w;
            pv.Size = new Vector2(w, h);

            var sh = NewImage("Shadow", root, stretch: false);
            sh.sprite = _shadowSprite;
            sh.raycastTarget = false;
            sh.rectTransform.anchorMin = sh.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sh.rectTransform.sizeDelta = new Vector2(w * 0.86f, Mathf.Max(24f, w * 0.17f));
            sh.rectTransform.anchoredPosition = new Vector2(0f, w * 0.02f);
            pv.Shadow = sh;

            var body = NewRect("Body", root, stretch: false);
            body.anchorMin = body.anchorMax = new Vector2(0.5f, 0.5f);
            body.pivot = new Vector2(0.5f, 0f);
            body.sizeDelta = pv.Size;
            pv.Body = body;

            pv.Art = MakeArt("Art", body, sprite, d);
            if (d.states != null && d.states.Count > 0)
            {
                pv.Over = MakeArt("Over", body, null, d);
                if (pv.Over is SoftSprite os && pv.Art is SoftSprite bs) os.follow = bs;
                pv.Over.gameObject.SetActive(false);
            }
            pv.Init(d);
            _props[d.id] = pv;
            _order.Add(pv);
            return pv;
        }

        private Graphic MakeArt(string name, RectTransform body, Sprite sprite, PlayPropData d)
        {
            Graphic g;
            if (d.soft)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(SoftSprite));
                var s = go.GetComponent<SoftSprite>();
                s.sprite = sprite;
                g = s;
            }
            else
            {
                var img = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                img.sprite = sprite;
                if (sprite == null && !string.IsNullOrEmpty(d.color) && ColorUtility.TryParseHtmlString(d.color, out var c)) img.color = c;
                g = img;
            }
            g.raycastTarget = false;
            g.rectTransform.SetParent(body, false);
            Stretch(g.rectTransform);
            return g;
        }

        // ─────────────────────────── the level ───────────────────────────

        private IEnumerator Run()
        {
            var first = Level.startShot ?? Level.steps.Find(s => s.shot != null)?.shot;
            SetShot(first, 0f);

            // The props of the first shot drop in one by one (hidden from the very first frame).
            float delay = 0.3f;
            foreach (var p in _order)
            {
                if (!p.Alive || p.Data.layer == "back" || p.Data.shadow == false || p.Data.still) continue;
                var at = p.Pos;
                p.DropIn(delay, 420f, () => { Fx("dust", at, 8); Sfx.Play("plop", 0.6f); });
                delay += 0.12f;
            }
            yield return Wait(delay + 0.5f);

            // «Bismillah» before the work (plan §2.15): every level, every day.
            if (!string.IsNullOrEmpty(Level.begin)) yield return Phrase(Level.begin);

            for (int i = 0; i < Level.steps.Count; i++)
            {
                var d = Level.steps[i];
                if (d.shot != null && d.shot != _shot) yield return Cut(d.shot);
                if (d.show is { Count: > 0 })
                {
                    float k = 0f;
                    foreach (var id in d.show)
                    {
                        if (Prop(id) is not { } p) continue;
                        var at = p.Pos;
                        p.DropIn(k, 380f, () => { Fx("dust", at, 8); Sfx.Play("plop", 0.6f); });
                        k += 0.12f;
                    }
                    yield return Wait(k + 0.45f);
                }

                var step = PlayStep.Create(d, this);
                if (step == null) continue;
                // In the video the first step shows the idle hint once, then the finger plays.
                yield return Drive(step, d.say, showHint: autoplay && i == 0);
                Celebrate(step.Focus, big: false);
                Praise();
                yield return Wait(0.6f);

                if (d.hideAfter is { Count: > 0 })
                    foreach (var id in d.hideAfter)
                        if (Prop(id) is { Alive: true } p) { Fx("dust", p.Center, 8); p.Puff(); }
                if (d.showAfter is { Count: > 0 })
                {
                    float k = 0.1f;
                    foreach (var id in d.showAfter)
                        if (Prop(id) is { } p) { p.Pop(k); Fx("sparkle", p.Center, 5); k += 0.1f; }
                    Sfx.Play("pop");
                    yield return Wait(k + 0.5f);
                }
                _step = null;
                if (!string.IsNullOrEmpty(d.phrase)) { yield return WaitVoice(2.5f); yield return Phrase(d.phrase); }
            }

            // The end: back to the wide shot, everything hops in a wave, stars rain.
            if ((Level.endShot ?? first) != _shot) yield return Cut(Level.endShot ?? first, 0.7f);
            yield return Wait(0.2f);
            Celebrate(_cam + new Vector2(0f, _camH * 0.1f), big: true);
            float wave = 0f;
            foreach (var p in _order)
            {
                if (!p.Alive || p.Data.layer == "back" || !p.Data.shadow || p.Data.still) continue;
                var pp = p;
                DOVirtual.DelayedCall(wave, () => pp.Hop(90f, 0.4f)).SetTarget(this);
                wave += 0.08f;
            }
            Say("all_done");
            yield return Wait(1.2f);
            yield return WaitVoice(3f);
            // «Alhamdulillah» when it is done, then the sticker for the album.
            if (!string.IsNullOrEmpty(Level.end)) yield return Phrase(Level.end);
            if (Level.sticker != null && !string.IsNullOrEmpty(Level.sticker.sprite)) yield return StickerMoment(Level.sticker);
            yield return Wait(0.6f);
            Finished = true;
            Completed?.Invoke();
        }

        /// <summary>
        /// Plays one step to the end: answers touches, shows the hint after the step's idle time (with the voice
        /// prompt again every second time), and in autoplay lets the demo finger do it.
        /// </summary>
        private IEnumerator Drive(PlayStep step, string say, bool showHint)
        {
            _step = step;
            step.Begin();
            _idle = 0f;
            _hints = 0;
            Say(say);
            float after = step.HintAfter > 0f ? step.HintAfter : idleHint;
            while (!step.Done)
            {
                float dt = Time.deltaTime;
                step.Tick(dt);
                if (!_finger && !step.Busy) _idle += dt;
                if (_hint == null && !step.Done)
                {
                    if (!autoplay && _idle >= after) _hint = StartCoroutine(Finger(step.Hint(), press: step.HintPresses));
                    else if (showHint && _idle >= after) { showHint = false; _hint = StartCoroutine(Finger(step.Hint(), press: false)); }
                    else if (autoplay && !showHint && _idle >= step.DemoAfter) _hint = StartCoroutine(Finger(step.Hint(), press: true));
                }
                yield return null;
            }
            StopHint();
            yield return step.Finish();
            step.Dispose();
        }

        /// <summary>Waits for the voice to finish (at most <paramref name="max"/> seconds).</summary>
        public IEnumerator WaitVoice(float max)
        {
            float t = 0f;
            while (Speaking && t < max) { t += Time.deltaTime; yield return null; }
        }

        public bool Speaking => _voice != null && _voice.isPlaying;

        private static IEnumerator Wait(float s)
        {
            float t = 0f;
            while (t < s) { t += Time.deltaTime; yield return null; }
        }

        // ─────────────────────────── camera ───────────────────────────

        private void SetShot(string id, float time)
        {
            if (id == null || Level.shots == null || !Level.shots.TryGetValue(id, out var s)) return;
            _shot = id;
            if (time <= 0f) { _cam = new Vector2(s.x, s.y); _camH = s.h; _camW = s.minW; return; }
        }

        /// <summary>Moves the camera to a shot: a smooth dolly with a whoosh; a tiny settle at the end.</summary>
        public IEnumerator Cut(string id, float time = 0.6f)
        {
            if (id == null || !Level.shots.TryGetValue(id, out var s)) yield break;
            _shot = id;
            if (s.cut == "fade")
            {
                // A quick dip to the wall colour and back: a new angle, no camera travel.
                Sfx.Play("whoosh", 0.5f);
                _dip.gameObject.SetActive(true);
                _dip.transform.SetSiblingIndex(_overlay.GetSiblingIndex());
                yield return DipTo(1f, 0.2f);
                _cam = new Vector2(s.x, s.y);
                _camH = s.h;
                _camW = s.minW;
                yield return null;
                yield return DipTo(0f, 0.3f);
                _dip.gameObject.SetActive(false);
                yield break;
            }
            Vector2 c0 = _cam;
            float h0 = _camH, w0 = _camW;
            var c1 = new Vector2(s.x, s.y);
            Sfx.Play("whoosh", 0.5f);
            float t = 0f;
            while (t < time)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / time);
                k = k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(-2f * k + 2f, 3f) / 2f; // in-out cubic
                _cam = Vector2.LerpUnclamped(c0, c1, k);
                // Zoom in screen terms (log), so wide → close feels even.
                _camH = Mathf.Exp(Mathf.Lerp(Mathf.Log(h0), Mathf.Log(s.h), k));
                _camW = Mathf.Lerp(w0, s.minW, k);
                yield return null;
            }
            _cam = c1;
            _camH = s.h;
            _camW = s.minW;
            Punch(0.012f);
        }

        private IEnumerator DipTo(float alpha, float time)
        {
            float a0 = _dip.color.a, t = 0f;
            while (t < time)
            {
                t += Time.deltaTime;
                var c = _dip.color;
                c.a = Mathf.Lerp(a0, alpha, Mathf.SmoothStep(0f, 1f, t / time));
                _dip.color = c;
                yield return null;
            }
        }

        /// <summary>A little zoom bump that rings out (a landing, a success).</summary>
        public void Punch(float amount) => _punchV += amount * 16f;

        private float Zoom()
        {
            var r = _view.rect;
            float z = r.height / Mathf.Max(100f, _camH);
            if (_camW > 0f) z = Mathf.Min(z, r.width / _camW);
            // Room for a phrase bubble: the camera backs off a little.
            return z * (1f + _punch) * (1f - 0.14f * _room);
        }

        /// <summary>0..1: how far the camera has made room at the top of the screen for a phrase bubble.</summary>
        private float _room, _roomV;
        internal int RoomWanted;

        private void LateUpdate()
        {
            if (_view == null) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            _punchV += (-260f * _punch - 16f * _punchV) * dt;
            _punch += _punchV * dt;
            _room = Mathf.SmoothDamp(_room, RoomWanted > 0 ? 1f : 0f, ref _roomV, 0.22f, Mathf.Infinity, dt);
            float z = Zoom();
            Ambient();
            Place(_back, z, 0.85f);
            Place(_main, z, 1f);
            Place(_front, z, 1.12f);
        }

        private float _ambientAt;

        /// <summary>The scene lives on its own: steam over the pot, bubbles in the basin.</summary>
        private void Ambient()
        {
            if (Time.time < _ambientAt) return;
            _ambientAt = Time.time + 0.3f;
            foreach (var p in _order)
                if (p.Alive && !string.IsNullOrEmpty(p.Data.ambient))
                    Fx(p.Data.ambient, p.Top - new Vector2(0f, p.Size.y * 0.2f), 1);
        }

        private void Place(RectTransform layer, float z, float depth)
        {
            layer.localScale = new Vector3(z, z, 1f);
            // Making room: the scene slides down under the bubble.
            var cam = _cam + new Vector2(0f, _camH * 0.15f * _room);
            layer.anchoredPosition = -cam * z * depth;
        }

        // ─────────────────────────── services for steps ───────────────────────────

        public PropView Prop(string id) => id != null && _props.TryGetValue(id, out var p) ? p : null;

        public Sprite Sprite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_sprites.TryGetValue(name, out var s)) return s;
            foreach (var folder in Level.art)
            {
                s = Resources.Load<Sprite>(folder + "/" + name);
                if (s != null) break;
            }
            if (s == null) s = Resources.Load<Sprite>(name);
            if (s == null) Debug.LogWarning($"[Play] no sprite {name}");
            _sprites[name] = s;
            return s;
        }

        public void Fx(string preset, Vector2 at, int count = -1, Vector2 push = default)
        {
            if (preset == null || !FxPreset.All.TryGetValue(preset, out var p)) return;
            var layer = p.under && _under != null ? _under : _fx.TryGetValue(p.kind, out var l) ? l : null;
            // Presets are in screen units: divide by the zoom so a burst is as big on screen in every shot.
            float k = 1f / Mathf.Max(0.05f, Zoom() / (1f + _punch));
            if (layer != null) layer.Emit(at, p, count < 0 ? p.count : count, push, k);
        }

        /// <summary>A pale see-through copy of <paramref name="like"/> standing at <paramref name="at"/> (its contact point): where it goes.
        /// It breathes, so the eye finds it. Destroy it with <see cref="DropGhost"/>.</summary>
        public Image Ghost(PropView like, Vector2 at)
        {
            var img = NewImage("Ghost_" + like.Id, _main, stretch: false);
            img.raycastTarget = false;
            img.sprite = like.Picture;
            img.color = new Color(1f, 1f, 1f, 0f);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = like.Size;
            rt.anchoredPosition = at;
            BringToFront(rt);
            img.DOFade(0.45f, 0.3f).SetTarget(img);
            rt.DOScale(1.05f, 0.55f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetTarget(img);
            return img;
        }

        public void DropGhost(Image g)
        {
            if (g == null) return;
            DOTween.Kill(g);
            Destroy(g.gameObject);
        }

        /// <summary>Puts the prop over the others (what the finger holds is on top), effects stay over all.</summary>
        public void BringToFront(PropView p)
        {
            p.Root.SetAsLastSibling();
            foreach (var f in _fx.Values) f.transform.SetAsLastSibling();
        }

        public void Celebrate(Vector2 at, bool big)
        {
            Fx("flash", at);
            Fx("stars", at, big ? 10 : 6);
            Fx("sparkle", at, big ? 30 : 14);
            Sfx.Play(big ? "fanfare" : "chime", 0.8f);
            Sfx.Play("sparkle", 0.5f);
            Punch(big ? 0.05f : 0.022f);
            if (!big) return;
            // Stars rain from the top of the screen.
            float top = _cam.y + _camH * 0.55f, half = _view.rect.width / Mathf.Max(0.01f, Zoom()) * 0.5f;
            for (int i = 0; i < 18; i++)
            {
                var p = new Vector2(_cam.x + UnityEngine.Random.Range(-half, half), top);
                DOVirtual.DelayedCall(i * 0.05f, () => Fx("sparkle", p, 2)).SetTarget(this);
            }
        }

        public void ShowGuide(Vector2 a, Vector2 b)
        {
            var ab = b - a;
            _guide.gameObject.SetActive(true);
            _guide.anchoredPosition = a;
            _guide.sizeDelta = new Vector2(ab.magnitude, 16f);
            _guide.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(ab.y, ab.x) * Mathf.Rad2Deg);
            // Dashes: small white rounded marks along the line.
            foreach (Transform c in _guide) if (c.name == "Dash") Destroy(c.gameObject);
            int n = Mathf.Max(2, Mathf.RoundToInt(ab.magnitude / 46f));
            for (int i = 0; i < n; i++)
            {
                var dash = NewImage("Dash", _guide, stretch: false);
                dash.sprite = _shadowSprite;
                dash.color = new Color(0.45f, 0.3f, 0.85f, 0.85f);
                var r = dash.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
                r.sizeDelta = new Vector2(26f, 14f);
                r.anchoredPosition = new Vector2((i + 0.5f) * ab.magnitude / n, 0f);
            }
            _guideFill.transform.SetAsLastSibling();
            _guideFill.sprite = _shadowSprite;
            _guideFill.rectTransform.sizeDelta = new Vector2(0f, 12f);
            BringToFront(_guide);
        }

        private void BringToFront(RectTransform rt)
        {
            rt.SetAsLastSibling();
            foreach (var f in _fx.Values) f.transform.SetAsLastSibling();
        }

        public void SetGuideFill(float t) => _guideFill.rectTransform.sizeDelta = new Vector2(_guide.sizeDelta.x * t, 12f);
        public void HideGuide() => _guide.gameObject.SetActive(false);

        // ─────────────────────────── voice ───────────────────────────

        /// <summary>
        /// Says a prompt: Resources/Play/voice/&lt;lang&gt;/&lt;key&gt;, else the word games' Games/common/voice/&lt;lang&gt;/&lt;key&gt;.
        /// Stand-ins are Edge TTS (Tools/games/playvoice.js); the real voice (ElevenLabs, stage 6) keeps the names.
        /// While the voice speaks, the sounds of actions step back.
        /// </summary>
        public void Say(string key)
        {
            if (string.IsNullOrEmpty(key) || _voice == null) return;
            var clip = Resources.Load<AudioClip>($"Play/voice/{lang}/{key}");
            if (clip == null) clip = Resources.Load<AudioClip>($"Games/common/voice/{lang}/{key}");
            if (clip == null) { Debug.LogWarning($"[Play] no voice {lang}/{key}"); return; }
            _voice.Stop();
            _voice.clip = clip;
            _voice.Play();
        }

        private int _lastPraise = -1;

        /// <summary>A different «well done» each time (5 of them, never the same twice in a row).</summary>
        private void Praise()
        {
            int n;
            do n = UnityEngine.Random.Range(1, 6); while (n == _lastPraise);
            _lastPraise = n;
            Say("praise_" + n);
        }

        /// <summary>An open tap (the faucet step): drops stream from <see cref="WaterFrom"/> and splash at <see cref="WaterTo"/>
        /// until a step turns it off.</summary>
        public bool WaterOn;
        public Vector2 WaterFrom, WaterTo;
        private float _waterFx, _waterSnd;

        private void Update()
        {
            if (Sfx != null && _voice != null) Sfx.duck = Mathf.MoveTowards(Sfx.duck, _voice.isPlaying ? 0.55f : 1f, Time.deltaTime * 3f);
            if (!WaterOn) return;
            _waterFx += Time.deltaTime;
            _waterSnd += Time.deltaTime;
            if (_waterFx > 0.04f) { _waterFx = 0f; Fx("stream", WaterFrom + new Vector2(UnityEngine.Random.Range(-8f, 8f), 0f), 1, new Vector2(0f, -260f)); }
            if (_waterSnd > 0.24f) { _waterSnd = 0f; Fx("splash", WaterTo, 3); Sfx.Play("pour", 0.55f); }
        }

        // ─────────────────────────── input ───────────────────────────

        internal void Pointer(int phase, int id, Vector2 screen, Camera cam)
        {
            if (autoplay) return; // the video's finger plays
            if (phase == 0) { if (_pointer != int.MinValue) return; _pointer = id; }
            else if (id != _pointer) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_main, screen, cam, out var p);
            Dispatch(phase, p);
            if (phase == 2) _pointer = int.MinValue;
        }

        private void Dispatch(int phase, Vector2 world)
        {
            _idle = 0f;
            if (!_finger) StopHint();
            if (_step == null || _step.Done) return;
            switch (phase)
            {
                case 0: _step.OnDown(world); break;
                case 1: _step.OnMove(world); break;
                default: _step.OnUp(world); break;
            }
        }

        // ─────────────────────────── the hint hand / the demo finger ───────────────────────────

        private void StopHint()
        {
            if (_hint == null) return;
            StopCoroutine(_hint);
            _hint = null;
            _finger = false;
            DOTween.Kill(_hand);
            _handImg.DOFade(0f, 0.15f).SetTarget(_hand).OnComplete(() => _hand.gameObject.SetActive(false));
        }

        /// <summary>The touch point presses: a ring ripples out of it.</summary>
        private void Ripple()
        {
            if (_ripple == null) return;
            var rt = _ripple.rectTransform;
            DOTween.Kill(rt);
            rt.localScale = Vector3.one * 0.8f;
            _ripple.color = new Color(1f, 1f, 1f, 0.9f);
            rt.DOScale(2.3f, 0.45f).SetEase(Ease.OutCubic).SetTarget(rt);
            _ripple.DOFade(0f, 0.45f).SetEase(Ease.OutCubic).SetTarget(rt);
        }

        public Vector2 ToOverlay(Vector2 world) => _overlay.InverseTransformPoint(_main.TransformPoint(world));
        public Vector2 ToWorld(Vector2 overlay) => _main.InverseTransformPoint(_overlay.TransformPoint(overlay));

        /// <summary>
        /// The hand shows <paramref name="g"/>. With <paramref name="press"/> it really presses (the demo finger);
        /// without, it only shows the way and the child repeats.
        /// </summary>
        private IEnumerator Finger(Gesture g, bool press)
        {
            if (g == null || g.points.Count == 0) { yield return null; _hint = null; yield break; }
            if (!press && ++_hints % 2 == 0) Say(_step?.HintSay);
            _finger = press;
            DOTween.Kill(_hand);
            _hand.gameObject.SetActive(true);
            _hand.anchoredPosition = ToOverlay(g.points[0]) + (_ripple != null ? Vector2.zero : new Vector2(40f, -60f));
            _hand.localScale = Vector3.one * 1.15f;
            var c = _handImg.color;
            _handImg.color = new Color(c.r, c.g, c.b, 0f);
            _handImg.DOFade(press ? 1f : 0.92f, 0.2f).SetTarget(_hand);
            _hand.DOAnchorPos(ToOverlay(g.points[0]), 0.3f).SetEase(Ease.OutCubic).SetTarget(_hand);
            yield return Wait(0.32f);

            if (g.taps > 0)
            {
                for (int i = 0; i < g.taps; i++)
                {
                    _hand.DOScale(0.86f, 0.08f).SetTarget(_hand);
                    yield return Wait(0.08f);
                    Ripple();
                    if (press) { Dispatch(0, g.points[0]); Dispatch(2, g.points[0]); }
                    _hand.DOScale(1f, 0.12f).SetTarget(_hand);
                    yield return Wait(0.32f);
                }
            }
            else
            {
                _hand.DOScale(0.88f, 0.1f).SetTarget(_hand);
                yield return Wait(0.1f);
                Ripple();
                if (press) Dispatch(0, g.points[0]);
                yield return Wait(g.hold);
                var at = g.points[0];
                for (int i = 1; i < g.points.Count; i++)
                {
                    var a = g.points[i - 1];
                    var b = g.points[i];
                    float len = (b - a).magnitude, t = 0f;
                    float time = Mathf.Max(0.05f, len / g.speed);
                    while (t < time)
                    {
                        t += Time.deltaTime;
                        // Eased along the whole path's segments: a finger speeds up and slows down.
                        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / time));
                        at = Vector2.Lerp(a, b, g.points.Count > 3 ? Mathf.Clamp01(t / time) : k);
                        _hand.anchoredPosition = ToOverlay(at);
                        if (press) Dispatch(1, at);
                        yield return null;
                    }
                }
                float held = 0f;
                while (held < 0.12f + g.holdEnd)
                {
                    held += Time.deltaTime;
                    _hand.anchoredPosition = ToOverlay(at);
                    yield return null;
                }
                if (press) Dispatch(2, at);
                _hand.DOScale(1f, 0.12f).SetTarget(_hand);
            }
            yield return Wait(0.15f);
            _handImg.DOFade(0f, 0.25f).SetTarget(_hand);
            yield return Wait(0.3f);
            _hand.gameObject.SetActive(false);
            _finger = false;
            _idle = 0f;
            _hint = null;
        }

        // ─────────────────────────── helpers ───────────────────────────

        private RectTransform NewLayer(string name)
        {
            var rt = NewRect(name, _view, stretch: false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        internal static RectTransform NewRect(string name, Transform parent, bool stretch)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            if (stretch) Stretch(rt);
            return rt;
        }

        internal static Image NewImage(string name, Transform parent, bool stretch)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            img.rectTransform.SetParent(parent, false);
            if (stretch) Stretch(img.rectTransform);
            return img;
        }

        internal static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        private void OnDestroy() => DOTween.Kill(this);
    }

    /// <summary>Takes every touch on the stage and hands it to <see cref="PlayStage"/> (draws nothing).</summary>
    public class PlayPad : Graphic, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public PlayStage stage;

        protected override void Awake()
        {
            base.Awake();
            color = new Color(0, 0, 0, 0);
        }

        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();

        public void OnPointerDown(PointerEventData e) => stage.Pointer(0, e.pointerId, e.position, e.pressEventCamera);
        public void OnDrag(PointerEventData e) => stage.Pointer(1, e.pointerId, e.position, e.pressEventCamera);
        public void OnPointerUp(PointerEventData e) => stage.Pointer(2, e.pointerId, e.position, e.pressEventCamera);
    }
}
