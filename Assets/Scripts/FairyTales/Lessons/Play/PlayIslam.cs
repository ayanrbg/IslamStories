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
    /// One phrase moment, played like a step: the bubble with a speaker comes up over the dimmed scene, the voice
    /// says the phrase, sound waves run from the speaker while it speaks; a tap on the bubble says it again. When
    /// it has been quiet a moment the bubble flies off by itself — nothing to do, nothing to get wrong.
    /// </summary>
    public class PhraseStep : PlayStep
    {
        public readonly string Id;
        private PhraseCard _card;
        private float _t, _quiet;
        private int _again;

        /// <summary>Quiet this long after the voice: the bubble goes.</summary>
        private const float Linger = 1.4f;

        public PhraseStep(PlayStage s, string id)
        {
            S = s;
            D = new PlayStepData { type = "phrase" };
            Id = id;
        }

        public override float HintAfter => float.MaxValue;
        public override string HintSay => null;
        public override Vector2 Focus => S.ToWorld(_card.Center);

        public override void Begin()
        {
            _card = S.ShowPhrase(Id);
            S.Say(PhraseBook.Intro(Id));
            S.RecordPhrase(Id);
        }

        public override void Tick(float dt)
        {
            _t += dt;
            bool speaking = S.Speaking;
            _card.Waves(speaking, dt);
            _quiet = speaking ? 0f : _quiet + dt;
            if (_t > 1.2f && _quiet >= Linger) Done = true;
        }

        public override void OnDown(Vector2 p)
        {
            if (Done || !_card.Contains(S.ToOverlay(p))) return;
            // Again: the voice says the phrase itself, the bubble hops (a few times at most, then it rests).
            if (++_again > 4) { _card.Nudge(); return; }
            S.Say(PhraseBook.Voice(Id));
            _quiet = 0f;
            _card.Nudge();
            S.FxUi("sparkle", _card.Center, 8);
            S.Sfx.Play("pop", 0.6f, 0.04f, 0.04f, 1f + _again * 0.08f);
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

        public override Gesture Hint() => null;
    }

    /// <summary>
    /// The phrase bubble over the scene: a white pill with a speaker badge (sound waves run from it while the
    /// voice speaks) and the phrase's picture. Lives in the stage's UI layer.
    /// </summary>
    public class PhraseCard
    {
        public RectTransform Root;
        public Image Veil, Glow, Badge, Pill;
        /// <summary>Rings that grow out of the speaker one after another while the voice speaks.</summary>
        public Image[] Wave;
        public CanvasGroup Group;
        /// <summary>The phrase's picture (or, without one, its Arabic).</summary>
        public Graphic Face;
        public Vector2 Size;
        private float _wave, _waveOn;

        public Vector2 Center => Root.anchoredPosition;

        public bool Contains(Vector2 overlay)
        {
            var d = overlay - Center;
            return Mathf.Abs(d.x) < Size.x * 0.5f + 60f && Mathf.Abs(d.y) < Size.y * 0.5f + 60f;
        }

        /// <summary>Sound waves: rings run out of the speaker while <paramref name="on"/>, fade when quiet.</summary>
        public void Waves(bool on, float dt)
        {
            _waveOn = Mathf.MoveTowards(_waveOn, on ? 1f : 0f, dt * 4f);
            _wave += dt * 0.85f;
            for (int i = 0; i < Wave.Length; i++)
            {
                float k = Mathf.Repeat(_wave + i / (float)Wave.Length, 1f);
                Wave[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.75f, k);
                var c = Wave[i].color;
                c.a = (1f - k) * 0.85f * _waveOn;
                Wave[i].color = c;
            }
            Badge.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(_wave * 18f) * 0.03f * _waveOn);
        }

        public void Nudge()
        {
            DOTween.Complete(Pill.rectTransform);
            Pill.rectTransform.DOPunchScale(Vector3.one * 0.1f, 0.4f, 6, 0.6f).SetTarget(Pill.rectTransform);
        }

        public void Done()
        {
            DOTween.Kill(Root);
            DOTween.Kill(Glow);
            Root.DOScale(1f, 0.1f).SetTarget(Root);
            DOTween.Complete(Pill.rectTransform);
            Pill.rectTransform.DOPunchScale(Vector3.one * 0.16f, 0.5f, 7, 0.5f).SetTarget(Pill.rectTransform);
            foreach (var w in Wave) w.DOFade(0f, 0.2f).SetTarget(Root);
            Glow.DOFade(0.95f, 0.15f).SetTarget(Glow);
        }

        public PlayStage Stage;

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

        /// <summary>Builds the phrase bubble and brings it in.</summary>
        public PhraseCard ShowPhrase(string id)
        {
            var entry = PhraseBook.Find(id);
            var picture = !string.IsNullOrEmpty(entry?.picture) ? Resources.Load<Sprite>(entry.picture) : null;
            // With a picture the bubble is compact: the speaker and the picture. The Arabic needs room.
            var c = new PhraseCard { Size = picture != null ? new Vector2(560f, 250f) : new Vector2(900f, 250f), Stage = this };
            RoomWanted++;
            c.Veil = Veil(0.36f);

            var root = NewRect("Phrase", _ui, stretch: false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = c.Size;
            c.Root = root;
            c.Group = root.gameObject.AddComponent<CanvasGroup>();
            c.Group.blocksRaycasts = false;

            c.Glow = NewImage("Glow", root, stretch: false);
            c.Glow.sprite = _dotSprite;
            c.Glow.raycastTarget = false;
            c.Glow.color = new Color(1f, 0.97f, 0.85f, 0.55f);
            c.Glow.rectTransform.sizeDelta = new Vector2(c.Size.x + 600f, 760f);

            var shadow = NewImage("Shadow", root, stretch: false);
            shadow.sprite = _shadowSprite;
            shadow.raycastTarget = false;
            shadow.color = new Color(1f, 1f, 1f, 0.55f);
            shadow.rectTransform.sizeDelta = new Vector2(c.Size.x - 40f, 90f);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, -140f);

            c.Pill = Rounded("Pill", root, c.Size, 125f, Color.white);
            var pill = c.Pill.rectTransform;

            // The badge: a soft lilac disc with a speaker; sound waves run out of it while the voice speaks.
            float bx = -c.Size.x / 2f + 128f;
            var ringTex = FxTextures.Get("ring");
            var ringSprite = UnityEngine.Sprite.Create(ringTex, new Rect(0, 0, ringTex.width, ringTex.height), new Vector2(0.5f, 0.5f));
            c.Wave = new Image[3];
            for (int i = 0; i < c.Wave.Length; i++)
            {
                var w = NewImage("Wave", pill, stretch: false);
                w.sprite = ringSprite;
                w.raycastTarget = false;
                w.color = new Color(RingLav.r, RingLav.g, RingLav.b, 0f);
                w.rectTransform.sizeDelta = new Vector2(190f, 190f);
                w.rectTransform.anchoredPosition = new Vector2(bx, 0f);
                c.Wave[i] = w;
            }

            c.Badge = Rounded("Badge", pill, new Vector2(170f, 170f), 85f, Lav);
            c.Badge.rectTransform.anchoredPosition = new Vector2(bx, 0f);
            var icon = NewImage("Icon", c.Badge.rectTransform, stretch: false);
            icon.raycastTarget = false;
            icon.sprite = Resources.Load<Sprite>("Play/art/ui_speaker");
            icon.preserveAspect = true;
            icon.rectTransform.sizeDelta = new Vector2(118f, 118f);
            if (icon.sprite == null) { icon.sprite = UnityEngine.Sprite.Create(FxTextures.Get("star"), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f)); icon.color = RingLav; }

            if (picture != null)
            {
                var pic = NewImage("Picture", pill, stretch: false);
                pic.sprite = picture;
                pic.preserveAspect = true;
                pic.raycastTarget = false;
                pic.rectTransform.sizeDelta = new Vector2(220f, 220f);
                pic.rectTransform.anchoredPosition = new Vector2(bx + 300f, 4f);
                c.Face = pic;
            }
            else
            {
                var text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                text.rectTransform.SetParent(pill, false);
                text.rectTransform.sizeDelta = new Vector2(610f, 220f);
                text.rectTransform.anchoredPosition = new Vector2(105f, 6f);
                if (arabicFont != null) text.font = arabicFont;
                text.enableAutoSizing = true;
                text.fontSizeMin = 60f;
                text.fontSizeMax = 118f;
                text.alignment = TextAlignmentOptions.Center;
                text.enableWordWrapping = false;
                text.color = LavDeep;
                text.raycastTarget = false;
                text.text = entry?.ar ?? id;
                c.Face = text;
            }

            // In: from a little low, overshooting, the words a beat later.
            root.anchoredPosition = new Vector2(0f, PhraseY - 90f);
            root.localScale = Vector3.one * 0.35f;
            c.Group.alpha = 0f;
            c.Group.DOFade(1f, 0.18f).SetTarget(root);
            root.DOAnchorPosY(PhraseY, 0.5f).SetEase(Ease.OutBack).SetTarget(root);
            root.DOScale(1f, 0.5f).SetEase(Ease.OutBack, 1.9f).SetTarget(root);
            c.Face.rectTransform.localScale = Vector3.one * 0.7f;
            c.Face.rectTransform.DOScale(1f, 0.4f).SetDelay(0.15f).SetEase(Ease.OutBack, 2.2f).SetTarget(root);
            Sfx.Play("pop", 0.8f);
            Sfx.Play("sparkle", 0.4f);
            DOVirtual.DelayedCall(0.2f, () => FxUi("sparkle", new Vector2(0f, PhraseY), 10)).SetTarget(this);

            // Waiting: it breathes, the glow pulses.
            root.DOScale(1.035f, 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetDelay(0.5f).SetTarget(root);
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
