using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using DG.Tweening;
using FairyTales.Lessons.Learn;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.Play
{
    // ─────────────────────────── Islam inside the games (plan §2.15) ───────────────────────────
    //
    // Not a lesson on top of a game: the same words open and close every level («Bismillah» … «Alhamdulillah»),
    // one phrase comes at its moment (built something beautiful — «MashaAllah»), and a level gives a sticker
    // with one fact for the album. A phrase is a moment to LISTEN: the bubble with a speaker comes up, the voice
    // says it, a tap says it again. No microphone in the games (user, 2026-12-11: «even as an adult and the
    // developer I don't understand what to say into the microphone»): the child hears the same words every day
    // and says them with the family; the parent marks «says it at home» (the shell). Phrases are items of the
    // learning engine ("phrase/bismillah" in learn.json): each moment counts as one more meeting.

    /// <summary>The phrases of the games: Resources/Play/phrases.json (id → Arabic). Voice keys follow the id.</summary>
    public static class PhraseBook
    {
        public class Entry
        {
            /// <summary>The phrase in Arabic with harakat (for the parent's screens; the bubble shows it only when
            /// there is no picture).</summary>
            public string ar;
            /// <summary>What the bubble shows (a sprite in Resources): a child of five can't read Arabic, so the
            /// phrase is a picture and the voice (user, 2026-12-11). Stand-ins from the home's icons until drawn.</summary>
            public string picture;
            /// <summary>For the parent (ru | kz | en): the phrase as it is said, and when we say it, in plain words.</summary>
            public Dictionary<string, string> name, when;

            public string Name(string lang) => Pick(name, lang);
            public string When(string lang) => Pick(when, lang);

            private static string Pick(Dictionary<string, string> d, string lang) =>
                d == null ? "" : d.TryGetValue(lang, out var t) && !string.IsNullOrEmpty(t) ? t : d.TryGetValue("en", out var en) ? en : "";
        }

        private static Dictionary<string, Entry> _all;

        public static Dictionary<string, Entry> All => _all ??= Load();

        private static Dictionary<string, Entry> Load()
        {
            var t = Resources.Load<TextAsset>("Play/phrases");
            return t == null ? new() : JsonConvert.DeserializeObject<Dictionary<string, Entry>>(t.text) ?? new();
        }

        public static Entry Find(string id) => id != null && All.TryGetValue(id, out var e) ? e : null;

        /// <summary>The learning engine's key of a phrase.</summary>
        public static string Key(string id) => LearnProgress.Key("phrase", id);
        /// <summary>The voice saying the phrase itself («Bismillah!»): again, on a tap.</summary>
        public static string Voice(string id) => "ph_" + id;
        /// <summary>The voice bringing it in, 1–3 words and the phrase («Let's start! Bismillah!»).</summary>
        public static string Intro(string id) => "ph_" + id + "_meet";
    }

    /// <summary>
    /// The stickers the child has collected (persistentDataPath/album.json: id → the day it was first got).
    /// The album screen itself comes with the shell (stage 4); the games only add to it.
    /// </summary>
    public static class PlayAlbum
    {
        private const string FileName = "album.json";

        private class Data
        {
            public Dictionary<string, string> stickers = new();
        }

        private static Data _data;

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private static Data D => _data ??= Load();

        public static bool Has(string id) => id != null && D.stickers.ContainsKey(id);
        public static int Count => D.stickers.Count;

        /// <summary>Adds the sticker; true the first time.</summary>
        public static bool Add(string id)
        {
            if (string.IsNullOrEmpty(id) || Has(id)) return false;
            D.stickers[id] = LearnProgress.Day(DateTime.Now);
            try { LessonFiles.WriteAtomic(FilePath, JsonConvert.SerializeObject(D), keepBackup: true); }
            catch (Exception e) { Debug.LogWarning($"[Album] save failed: {e.Message}"); }
            Diagnostics.Analytics.Log("sticker_got", ("sticker", id), ("count", D.stickers.Count));
            return true;
        }

        private static Data Load()
        {
            foreach (var path in new[] { FilePath, FilePath + ".bak" })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    var d = JsonConvert.DeserializeObject<Data>(File.ReadAllText(path));
                    if (d != null) { d.stickers ??= new(); return d; }
                }
                catch (Exception e) { Debug.LogWarning($"[Album] {path}: {e.Message}"); }
            }
            return new Data();
        }
    }

    // ─────────────────────────── the phrase moment ───────────────────────────

    /// <summary>
    /// One phrase moment, played like a step: a big toy sound button comes up (like the buttons of a children's
    /// sound book) and says the phrase by itself, sound waves running from it. The first few times the touch dot
    /// presses it once, so the child sees what a press does: the button goes down and says it again. It wiggles
    /// while it waits (in the games what wiggles can be touched); every press answers, the third with stars.
    /// After a moment of quiet it flies off by itself — nothing to do, nothing to get wrong.
    /// </summary>
    public class PhraseStep : PlayStep
    {
        public readonly string Id;
        private PhraseCard _card;
        private float _t, _quiet;
        private int _presses;
        private bool _demo, _demoed;

        /// <summary>How many phrase moments show the dot pressing the button (then the child knows).</summary>
        private const int Demos = 3;
        private const string DemoKey = "play_phrase_demos";
        /// <summary>Quiet this long after the voice: the button goes.</summary>
        private const float Linger = 1.6f;

        public PhraseStep(PlayStage s, string id)
        {
            S = s;
            D = new PlayStepData { type = "phrase" };
            Id = id;
        }

        // The demo: once the voice is quiet, the dot presses the button (really — it says the phrase again).
        public override float HintAfter => 0.5f;
        public override float DemoAfter => 0.5f;
        public override bool HintPresses => true;
        public override bool Busy => S.Speaking;
        public override string HintSay => null;
        public override Vector2 Focus => S.ToWorld(_card.Center);

        public override void Begin()
        {
            _card = S.ShowPhrase(Id);
            S.Say(PhraseBook.Intro(Id));
            S.RecordPhrase(Id);
            // The lab (videos) always shows it; a child — the first few moments of all.
            _demo = !string.IsNullOrEmpty(S.phraseStage) || PlayerPrefs.GetInt(DemoKey, 0) < Demos;
        }

        public override void Tick(float dt)
        {
            _t += dt;
            bool speaking = S.Speaking;
            _card.Waves(speaking, dt);
            _quiet = speaking ? 0f : _quiet + dt;
            if (_t > 1.2f && _quiet >= Linger && (!_demo || _demoed)) Done = true;
        }

        public override void OnDown(Vector2 p)
        {
            if (Done || !_card.Contains(S.ToOverlay(p))) return;
            if (_demo && !_demoed)
            {
                _demoed = true;
                if (string.IsNullOrEmpty(S.phraseStage)) { PlayerPrefs.SetInt(DemoKey, PlayerPrefs.GetInt(DemoKey, 0) + 1); PlayerPrefs.Save(); }
            }
            _presses++;
            _card.Press();
            S.Sfx.Play("pop", 0.7f, 0.04f, 0.04f, 1f + _presses * 0.08f);
            S.FxUi("sparkle", _card.Center, 8);
            if (_presses % 3 == 0)
            {
                // A reward for listening again: stars.
                S.FxUi("stars", _card.Center, 6);
                S.Sfx.Play("chime", 0.6f);
            }
            if (_presses > 6) return;
            S.Say(PhraseBook.Voice(Id));
            _quiet = 0f;
        }

        public override IEnumerator Finish()
        {
            _card.Done();
            S.FxUi("flash", _card.Center);
            S.FxUi("sparkle", _card.Center, 18);
            S.Sfx.Play("chime", 0.7f);
            float t = 0f;
            while (t < 0.35f) { t += Time.deltaTime; yield return null; }
            yield return _card.Away();
        }

        public override Gesture Hint() => _demo && !_demoed ? Gesture.Tap(S.ToWorld(_card.Center), 1) : null;
    }

    /// <summary>
    /// The sound button over the scene: a round toy button (a lilac base, a white cap with a speaker) that goes
    /// down when pressed; sound waves run from it while the voice speaks. Lives in the stage's UI layer.
    /// </summary>
    public class PhraseCard
    {
        public RectTransform Root, Cap;
        public Image Veil, Glow, Icon;
        /// <summary>Rings that grow out of the button one after another while the voice speaks.</summary>
        public Image[] Wave;
        public CanvasGroup Group;
        public Vector2 Size;
        public PlayStage Stage;
        private float _wave, _waveOn;

        public Vector2 Center => Root.anchoredPosition;

        public bool Contains(Vector2 overlay) => (overlay - Center).magnitude < Size.x * 0.5f + 70f;

        /// <summary>Sound waves: rings run out of the button while <paramref name="on"/>, fade when quiet.</summary>
        public void Waves(bool on, float dt)
        {
            _waveOn = Mathf.MoveTowards(_waveOn, on ? 1f : 0f, dt * 4f);
            _wave += dt * 0.85f;
            for (int i = 0; i < Wave.Length; i++)
            {
                float k = Mathf.Repeat(_wave + i / (float)Wave.Length, 1f);
                Wave[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.9f, k);
                var c = Wave[i].color;
                c.a = (1f - k) * 0.8f * _waveOn;
                Wave[i].color = c;
            }
            Icon.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(_wave * 18f) * 0.05f * _waveOn);
        }

        /// <summary>Pressed: the cap goes down onto the base and springs back up.</summary>
        public void Press()
        {
            DOTween.Complete(Cap);
            var s = DOTween.Sequence().SetTarget(Cap);
            s.Append(Cap.DOAnchorPosY(-20f, 0.07f).SetEase(Ease.OutQuad));
            s.Append(Cap.DOAnchorPosY(0f, 0.32f).SetEase(Ease.OutBack, 3f));
            Glow.DOFade(0.95f, 0.08f).SetTarget(Glow).OnComplete(() => Glow.DOFade(0.6f, 0.4f).SetTarget(Glow));
        }

        public void Done()
        {
            DOTween.Kill(Root);
            DOTween.Kill(Glow);
            Root.DOScale(1f, 0.1f).SetTarget(Root);
            Root.DORotate(Vector3.zero, 0.1f).SetTarget(Root);
            Press();
            foreach (var w in Wave) w.DOFade(0f, 0.2f).SetTarget(Root);
            Glow.DOFade(0.95f, 0.15f).SetTarget(Glow);
        }

        public IEnumerator Away()
        {
            Stage.RoomWanted--;
            DOTween.Kill(Root);
            DOTween.Kill(Glow);
            Root.DOAnchorPosY(Root.anchoredPosition.y + 140f, 0.4f).SetEase(Ease.InBack).SetTarget(Root);
            Root.DOScale(0.7f, 0.4f).SetEase(Ease.InBack).SetTarget(Root);
            Group.DOFade(0f, 0.35f).SetDelay(0.08f).SetTarget(Root);
            Veil.DOFade(0f, 0.4f).SetTarget(Root);
            float t = 0f;
            while (t < 0.45f) { t += Time.deltaTime; yield return null; }
            DOTween.Kill(Cap);
            UnityEngine.Object.Destroy(Veil.gameObject);
            UnityEngine.Object.Destroy(Root.gameObject);
        }
    }

    public partial class PlayStage
    {
        /// <summary>The Arabic face for phrases (Noto Naskh Arabic; RTLTMPro joins the letters via ShapedText).</summary>
        public TMP_FontAsset arabicFont;
        /// <summary>Set by the lab (PlayLab.Record / Play): the run leaves the child's progress alone.</summary>
        [NonSerialized] public string phraseStage;

        private RectTransform _ui, _album;
        private Image _albumPic;
        private readonly Dictionary<string, FxLayer> _fxUi = new();
        private Sprite _round, _rays, _dotSprite;

        /// <summary>The bubble sits in the upper part of the screen (walls), the scene's things stay in view under it.</summary>
        private const float PhraseY = 315f;
        private static readonly Color Lav = new(0.95f, 0.93f, 1f);
        private static readonly Color LavDeep = new(0.36f, 0.24f, 0.72f);
        private static readonly Color RingLav = new(0.48f, 0.36f, 0.84f);

        /// <summary>The UI layer over the scene (phrase bubbles, sticker cards) and its own particles, under the hand.</summary>
        private void BuildUi()
        {
            _ui = NewRect("Ui", _overlay, stretch: true);
            foreach (var kind in new[] { "dot", "ring", "star" })
            {
                var go = new GameObject("FxUi_" + kind, typeof(RectTransform), typeof(CanvasRenderer), typeof(FxLayer));
                var rt = (RectTransform)go.transform;
                rt.SetParent(_overlay, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = Vector2.zero;
                var fx = go.GetComponent<FxLayer>();
                fx.tex = FxTextures.Get(kind);
                fx.raycastTarget = false;
                _fxUi[kind] = fx;
            }
            var round = FxTextures.Get("round");
            // 9-sliced: a pill or a rounded card of any size from one disc.
            _round = UnityEngine.Sprite.Create(round, new Rect(0, 0, round.width, round.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(63, 63, 63, 63));
            var rays = FxTextures.Get("rays");
            _rays = UnityEngine.Sprite.Create(rays, new Rect(0, 0, rays.width, rays.height), new Vector2(0.5f, 0.5f));
            var dot = FxTextures.Get("dot");
            _dotSprite = UnityEngine.Sprite.Create(dot, new Rect(0, 0, dot.width, dot.height), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Particles over the UI (overlay units, the same on every screen).</summary>
        public void FxUi(string preset, Vector2 at, int count = -1)
        {
            if (preset == null || !FxPreset.All.TryGetValue(preset, out var p)) return;
            if (_fxUi.TryGetValue(p.kind, out var layer)) layer.Emit(at, p, count < 0 ? p.count : count, default, 1f);
        }

        /// <summary>How far the voice is through its clip (1 when quiet).</summary>
        public float VoiceProgress => _voice != null && _voice.isPlaying && _voice.clip != null && _voice.clip.length > 0f
            ? _voice.time / _voice.clip.length : 1f;

        /// <summary>One more meeting with the phrase (the learning engine brings it back on its schedule).</summary>
        public void RecordPhrase(string id)
        {
            if (!string.IsNullOrEmpty(phraseStage)) return;
            LearnStore.Meet(PhraseBook.Key(id));
        }

        /// <summary>A phrase moment: the bubble, the voice, the bubble flies off.</summary>
        private IEnumerator Phrase(string id)
        {
            if (PhraseBook.Find(id) == null) { Debug.LogWarning($"[Play] no phrase {id}"); yield break; }
            yield return Drive(new PhraseStep(this, id), null, showHint: false);
            _step = null;
        }

        private Image Veil(float alpha)
        {
            var veil = NewImage("Veil", _ui, stretch: true);
            veil.raycastTarget = false;
            veil.color = new Color(0.16f, 0.1f, 0.26f, 0f);
            veil.DOFade(alpha, 0.3f).SetTarget(veil);
            return veil;
        }

        private Image Rounded(string name, Transform parent, Vector2 size, float radius, Color color)
        {
            var img = NewImage(name, parent, stretch: false);
            img.sprite = _round;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 63f / Mathf.Max(1f, radius);
            img.color = color;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = size;
            return img;
        }

        /// <summary>Builds the sound button and brings it in. No picture: the button itself says «listen»
        /// (a picture per phrase fits no game — a bowl for «Bismillah» told of food while washing, user 2026-12-11).</summary>
        public PhraseCard ShowPhrase(string id)
        {
            const float D = 270f;
            var c = new PhraseCard { Size = new Vector2(D, D), Stage = this };
            RoomWanted++;
            c.Veil = Veil(0.3f);

            var root = NewRect("Phrase", _ui, stretch: false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = c.Size;
            c.Root = root;
            c.Group = root.gameObject.AddComponent<CanvasGroup>();
            c.Group.blocksRaycasts = false;

            c.Glow = NewImage("Glow", root, stretch: false);
            c.Glow.sprite = _dotSprite;
            c.Glow.raycastTarget = false;
            c.Glow.color = new Color(1f, 0.97f, 0.85f, 0.6f);
            c.Glow.rectTransform.sizeDelta = new Vector2(D + 520f, D + 520f);

            var ringTex = FxTextures.Get("ring");
            var ringSprite = UnityEngine.Sprite.Create(ringTex, new Rect(0, 0, ringTex.width, ringTex.height), new Vector2(0.5f, 0.5f));
            c.Wave = new Image[3];
            for (int i = 0; i < c.Wave.Length; i++)
            {
                var w = NewImage("Wave", root, stretch: false);
                w.sprite = ringSprite;
                w.raycastTarget = false;
                w.color = new Color(RingLav.r, RingLav.g, RingLav.b, 0f);
                w.rectTransform.sizeDelta = new Vector2(D + 20f, D + 20f);
                c.Wave[i] = w;
            }

            var shadow = NewImage("Shadow", root, stretch: false);
            shadow.sprite = _shadowSprite;
            shadow.raycastTarget = false;
            shadow.color = new Color(1f, 1f, 1f, 0.6f);
            shadow.rectTransform.sizeDelta = new Vector2(D + 40f, 80f);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, -D * 0.5f - 22f);

            // The base: the button's side, seen under the cap (a deep lilac disc, a little lower).
            var side = Rounded("Base", root, new Vector2(D, D), D * 0.5f, LavDeep);
            side.rectTransform.anchoredPosition = new Vector2(0f, -22f);

            // The cap goes down when pressed: a lilac rim, a white face, a soft shine, the speaker.
            c.Cap = NewRect("Cap", root, stretch: false);
            c.Cap.sizeDelta = new Vector2(D, D);
            Rounded("Rim", c.Cap, new Vector2(D, D), D * 0.5f, RingLav);
            Rounded("Face", c.Cap, new Vector2(D - 30f, D - 30f), (D - 30f) * 0.5f, Lav);
            var shine = Rounded("Shine", c.Cap, new Vector2(D * 0.5f, D * 0.2f), D * 0.1f, new Color(1f, 1f, 1f, 0.75f));
            shine.rectTransform.anchoredPosition = new Vector2(-D * 0.08f, D * 0.3f);
            c.Icon = NewImage("Speaker", c.Cap, stretch: false);
            c.Icon.raycastTarget = false;
            c.Icon.sprite = Resources.Load<Sprite>("Play/art/ui_speaker");
            c.Icon.preserveAspect = true;
            c.Icon.rectTransform.sizeDelta = new Vector2(D * 0.62f, D * 0.62f);
            if (c.Icon.sprite == null) { c.Icon.sprite = UnityEngine.Sprite.Create(FxTextures.Get("star"), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f)); c.Icon.color = RingLav; }

            // In: from a little low, overshooting.
            root.anchoredPosition = new Vector2(0f, PhraseY - 90f);
            root.localScale = Vector3.one * 0.35f;
            c.Group.alpha = 0f;
            c.Group.DOFade(1f, 0.18f).SetTarget(root);
            root.DOAnchorPosY(PhraseY, 0.5f).SetEase(Ease.OutBack).SetTarget(root);
            root.DOScale(1f, 0.5f).SetEase(Ease.OutBack, 1.9f).SetTarget(root);
            Sfx.Play("pop", 0.8f);
            Sfx.Play("sparkle", 0.4f);
            DOVirtual.DelayedCall(0.2f, () => FxUi("sparkle", new Vector2(0f, PhraseY), 10)).SetTarget(this);

            // Waiting: it breathes and wiggles now and then — like the things in the games that can be touched.
            root.DOScale(1.04f, 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetDelay(0.6f).SetTarget(root);
            DOTween.Sequence().AppendInterval(2.2f)
                .Append(root.DOPunchRotation(new Vector3(0f, 0f, 9f), 0.55f, 6, 0.5f))
                .SetLoops(-1).SetTarget(root);
            c.Glow.DOFade(0.8f, 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetDelay(0.5f).SetTarget(c.Glow);
            return c;
        }

        // ─────────────────────────── the sticker for the album ───────────────────────────

        /// <summary>The album button in the corner (the album screen itself comes with the shell).</summary>
        private RectTransform Album()
        {
            if (_album != null) return _album;
            _album = NewRect("Album", _overlay, stretch: false);
            _album.anchorMin = _album.anchorMax = new Vector2(1f, 1f);
            _album.sizeDelta = new Vector2(170f, 170f);
            // Clear of the notch on a landscape iPhone.
            _album.anchoredPosition = new Vector2(-175f, -130f);
            _album.SetSiblingIndex(_ui.GetSiblingIndex() + 1);
            var shadow = NewImage("Shadow", _album, stretch: false);
            shadow.sprite = _shadowSprite;
            shadow.raycastTarget = false;
            shadow.color = new Color(1f, 1f, 1f, 0.45f);
            shadow.rectTransform.sizeDelta = new Vector2(170f, 40f);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, -92f);
            Rounded("Rim", _album, new Vector2(186f, 186f), 93f, RingLav);
            Rounded("Face", _album, new Vector2(164f, 164f), 82f, Color.white);
            _albumPic = NewImage("Pic", _album, stretch: false);
            _albumPic.raycastTarget = false;
            _albumPic.preserveAspect = true;
            _albumPic.rectTransform.sizeDelta = new Vector2(118f, 118f);
            _albumPic.enabled = false;
            _album.localScale = Vector3.zero;
            _album.DOScale(1f, 0.45f).SetEase(Ease.OutBack, 2f).SetTarget(_album);
            return _album;
        }

        private IEnumerator StickerMoment(PlaySticker st)
        {
            var sprite = Sprite(st.sprite);
            if (sprite == null) yield break;
            bool fresh = string.IsNullOrEmpty(phraseStage) ? PlayAlbum.Add(st.id) : !PlayAlbum.Has(st.id);

            var veil = Veil(0.36f);
            var root = NewRect("Sticker", _ui, stretch: false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(0f, 40f);

            var rays = NewImage("Rays", root, stretch: false);
            rays.sprite = _rays;
            rays.raycastTarget = false;
            var glow = NewImage("Glow", root, stretch: false);
            glow.sprite = _dotSprite;
            glow.raycastTarget = false;
            glow.color = new Color(1f, 0.95f, 0.75f, 0f);
            glow.rectTransform.sizeDelta = new Vector2(1100f, 1100f);
            glow.DOFade(0.9f, 0.4f).SetTarget(root);
            rays.transform.SetAsLastSibling();
            rays.color = new Color(1f, 0.84f, 0.32f, 0f);
            rays.rectTransform.sizeDelta = new Vector2(1400f, 1400f);
            rays.DOFade(1f, 0.4f).SetTarget(root);
            rays.rectTransform.DORotate(new Vector3(0, 0, -360f), 16f, RotateMode.FastBeyond360).SetLoops(-1).SetEase(Ease.Linear).SetTarget(root);

            var card = NewRect("Card", root, stretch: false);
            card.sizeDelta = new Vector2(560f, 560f);
            var shadow = NewImage("Shadow", card, stretch: false);
            shadow.sprite = _shadowSprite;
            shadow.raycastTarget = false;
            shadow.color = new Color(1f, 1f, 1f, 0.5f);
            shadow.rectTransform.sizeDelta = new Vector2(540f, 90f);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, -300f);
            Rounded("Rim", card, new Vector2(580f, 580f), 90f, RingLav);
            Rounded("Face", card, new Vector2(556f, 556f), 80f, Color.white);
            var pic = NewImage("Pic", card, stretch: false);
            pic.sprite = sprite;
            pic.preserveAspect = true;
            pic.raycastTarget = false;
            pic.rectTransform.sizeDelta = new Vector2(430f, 430f);

            // In: spins up out of nothing, a burst of stars; a new sticker gets the fanfare.
            card.localScale = Vector3.zero;
            card.localEulerAngles = new Vector3(0, 0, -14f);
            card.DOScale(1f, 0.55f).SetEase(Ease.OutBack, 1.8f).SetTarget(root);
            card.DORotate(Vector3.zero, 0.7f).SetEase(Ease.OutElastic, 1f, 0.5f).SetTarget(root);
            Sfx.Play("pop");
            Sfx.Play(fresh ? "fanfare" : "chime", 0.7f);
            yield return Wait(0.25f);
            FxUi("flash", root.anchoredPosition);
            FxUi("stars", root.anchoredPosition, fresh ? 9 : 5);
            FxUi("sparkle", root.anchoredPosition, 24);
            card.DOScale(1.03f, 1f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetDelay(0.6f).SetTarget(root);

            // The fact, by the voice.
            yield return Wait(0.35f);
            Say(st.say);
            yield return Wait(0.5f);
            yield return WaitVoice(7f);
            yield return Wait(0.35f);

            // Into the album: a curve up to the corner, shrinking; the album bounces and shows it.
            var album = Album();
            yield return Wait(0.15f);
            DOTween.Kill(root);
            var from = root.anchoredPosition;
            Vector2 to = _overlay.InverseTransformPoint(album.position);
            var ctrl = new Vector2(Mathf.Lerp(from.x, to.x, 0.25f), Mathf.Max(from.y, to.y) + 260f);
            rays.DOFade(0f, 0.3f).SetTarget(root);
            glow.DOFade(0f, 0.3f).SetTarget(root);
            veil.DOFade(0f, 0.5f).SetTarget(veil);
            Sfx.Play("whoosh", 0.6f);
            float t = 0f, time = 0.6f;
            float s0 = card.localScale.x, s1 = 118f / 430f * 0.95f;
            while (t < time)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / time);
                float e = k * k * (3f - 2f * k);
                var a = Vector2.Lerp(from, ctrl, e);
                var b = Vector2.Lerp(ctrl, to, e);
                root.anchoredPosition = Vector2.Lerp(a, b, e);
                card.localScale = Vector3.one * Mathf.Lerp(s0, s1, e);
                card.localEulerAngles = new Vector3(0, 0, Mathf.Sin(e * Mathf.PI) * 18f);
                yield return null;
            }
            _albumPic.sprite = sprite;
            _albumPic.enabled = true;
            DOTween.Complete(album);
            album.DOPunchScale(Vector3.one * 0.3f, 0.5f, 6, 0.5f).SetTarget(album);
            FxUi("sparkle", to, 14);
            Sfx.Play("plop");
            Sfx.Play("sparkle", 0.5f);
            Destroy(root.gameObject);
            yield return Wait(0.5f);
            Destroy(veil.gameObject);
        }
    }
}
