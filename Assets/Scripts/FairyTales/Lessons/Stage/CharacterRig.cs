using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.Stage
{
    /// <summary>
    /// A live hero on a uGUI stage: breathes, blinks every few seconds, moves the mouth while
    /// talking (by the loudness of <see cref="voice"/> when it plays, otherwise by a timer) and
    /// jumps with squash and stretch. The body is one picture, so the hero never changes
    /// between frames; only small face overlays switch on and off.
    ///
    /// Hierarchy (Create builds it): root (layout; pivot at the feet) → Hop (jumps, squash) →
    /// Breath (breathing) → Body (Image) → EyesClosed / MouthClosed / MouthMid; then, for a hero
    /// cut into parts, the arms (turn around the shoulder) and Front (the hijab over the shoulders).
    /// Arm angles are "raise" degrees: 0 = hanging as painted, 90 = straight out to the side.
    /// </summary>
    public class CharacterRig : MonoBehaviour
    {
        public enum Mouth { Open, Mid, Closed }

        public CharacterArt art;
        [Tooltip("Optional. While it plays, the mouth follows its loudness.")]
        public AudioSource voice;
        [Tooltip("Mouth when not talking. Open is the picture as painted (a wide smile).")]
        public Mouth idleMouth = Mouth.Closed;

        [Header("Breathing")]
        public float breathPeriod = 3.2f;
        [Range(0f, 0.04f)] public float breathAmount = 0.012f;

        [Header("Blinking")]
        public Vector2 blinkEvery = new(2.5f, 5f);
        public float blinkTime = 0.11f;

        [SerializeField] private RectTransform hop, breath;
        [SerializeField] private Image body, eyesClosed, mouthClosed, mouthMid, mouthOpen;
        [SerializeField] private RectTransform armR, armL;

        private float _raiseR, _raiseL;
        private Sequence _arms;

        private float _talkUntil, _nextMouth, _happyUntil;
        private Mouth _mouth;
        private Sequence _jump;
        private readonly float[] _samples = new float[256];

        public bool Talking => Time.time < _talkUntil || (voice != null && voice.isPlaying);
        public RectTransform Body => body.rectTransform;

        // ---------- building ----------

        /// <summary>Builds the rig under <paramref name="parent"/>, <paramref name="height"/> units tall, feet at the pivot.</summary>
        public static CharacterRig Create(RectTransform parent, CharacterArt art, float height, string name = null)
        {
            var root = new GameObject(name ?? art.name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(height * art.Aspect, height);

            var rig = root.gameObject.AddComponent<CharacterRig>();
            rig.art = art;
            rig.hop = Stretch("Hop", root);
            rig.breath = Stretch("Breath", rig.hop);
            rig.body = Img("Body", rig.breath, art.body);
            rig.body.raycastTarget = true; // tap the hero
            rig.eyesClosed = Overlay(rig.body.rectTransform, "EyesClosed", art.eyesClosed, art.Anchors(art.eyesClosedRect));
            rig.mouthClosed = Overlay(rig.body.rectTransform, "MouthClosed", art.mouthClosed, art.Anchors(art.mouthClosedRect));
            rig.mouthMid = Overlay(rig.body.rectTransform, "MouthMid", art.mouthMid, art.Anchors(art.mouthMidRect));
            rig.mouthOpen = Overlay(rig.body.rectTransform, "MouthOpen", art.mouthOpen, art.Anchors(art.mouthOpenRect));
            foreach (var l in art.limbs)
            {
                var img = Overlay(rig.breath, l.name, l.sprite, art.Anchors(l.rect), CharacterArt.PivotIn(l));
                if (l.name == "arm_r") rig.armR = img.rectTransform;
                else if (l.name == "arm_l") rig.armL = img.rectTransform;
            }
            if (art.front != null) Overlay(rig.breath, "Front", art.front, art.Anchors(art.frontRect));
            rig.ApplyFace(false, rig.idleMouth);
            return rig;
        }

        private static RectTransform Stretch(string n, Transform parent)
        {
            var rt = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            return rt;
        }

        private static Image Img(string n, Transform parent, Sprite s)
        {
            var rt = Stretch(n, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s;
            img.raycastTarget = false;
            return img;
        }

        private static Image Overlay(RectTransform parent, string n, Sprite s, (Vector2 min, Vector2 max) a, Vector2? pivot = null)
        {
            if (s == null) return null;
            var img = Img(n, parent, s);
            var rt = img.rectTransform;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchorMin = a.min;
            rt.anchorMax = a.max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return img;
        }

        // ---------- life ----------

        private void OnEnable()
        {
            breath.localScale = Vector3.one;
            breath.DOKill();
            breath.DOScale(new Vector3(1f - breathAmount * 0.35f, 1f + breathAmount, 1f), breathPeriod * 0.5f)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
                .SetDelay(Random.Range(0f, 0.6f));
            StartCoroutine(BlinkLoop());
        }

        private void OnDisable()
        {
            breath.DOKill();
            _jump?.Kill();
            _arms?.Kill();
            _raiseR = _raiseL = 0f;
            hop.anchoredPosition = Vector2.zero;
            hop.localScale = Vector3.one;
        }

        private IEnumerator BlinkLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(blinkEvery.x, blinkEvery.y));
                yield return BlinkOnce();
                if (Random.value < 0.2f) { yield return new WaitForSeconds(0.12f); yield return BlinkOnce(); }
            }
        }

        private IEnumerator BlinkOnce()
        {
            if (eyesClosed == null) yield break;
            eyesClosed.enabled = true;
            yield return new WaitForSeconds(blinkTime);
            eyesClosed.enabled = false;
        }

        /// <summary>Blink now (on top of the regular blinking).</summary>
        public void Blink() { if (isActiveAndEnabled) StartCoroutine(BlinkOnce()); }

        /// <summary>Move the mouth for <paramref name="seconds"/> (no sound needed).</summary>
        public void Say(float seconds) => _talkUntil = Mathf.Max(_talkUntil, Time.time + seconds);

        /// <summary>Play a voice clip through <see cref="voice"/>; the mouth follows it.</summary>
        public void Say(AudioClip clip)
        {
            if (clip == null) return;
            if (voice == null) voice = gameObject.AddComponent<AudioSource>();
            voice.clip = clip;
            voice.Play();
        }

        private void Update()
        {
            Mouth m;
            if (Talking) m = voice != null && voice.isPlaying ? MouthByLoudness() : MouthByTimer();
            else m = Time.time < _happyUntil ? Mouth.Open : idleMouth;
            if (m != _mouth) ApplyFace(eyesClosed != null && eyesClosed.enabled, m);

            // Arms: the pose angle plus a slow sway with the breath while they hang.
            float sway = Mathf.Sin(Time.time * Mathf.PI * 2f / breathPeriod) * 2f;
            if (armR != null) armR.localEulerAngles = new Vector3(0, 0, -(_raiseR + (_raiseR < 5f ? sway : 0f)));
            if (armL != null) armL.localEulerAngles = new Vector3(0, 0, _raiseL + (_raiseL < 5f ? sway : 0f));
        }

        public bool HasArms => armR != null || armL != null;

        private Tween RaiseTo(bool right, float deg, float time, Ease ease = Ease.OutBack) =>
            DOTween.To(() => right ? _raiseR : _raiseL, v => { if (right) _raiseR = v; else _raiseL = v; }, deg, time).SetEase(ease);

        /// <summary>Move both arms to these raise angles (degrees).</summary>
        public Sequence Arms(float right, float left, float time = 0.25f)
        {
            _arms?.Kill();
            _arms = DOTween.Sequence().Append(RaiseTo(true, right, time)).Join(RaiseTo(false, left, time)).SetLink(gameObject);
            return _arms;
        }

        /// <summary>Wave hello with the right arm (screen left), talking.</summary>
        public Sequence Wave(int times = 3)
        {
            _arms?.Kill();
            _arms = DOTween.Sequence().Append(RaiseTo(true, 122f, 0.28f));
            for (int i = 0; i < times; i++)
                _arms.Append(RaiseTo(true, 102f, 0.16f, Ease.InOutSine)).Append(RaiseTo(true, 128f, 0.16f, Ease.InOutSine));
            _arms.Append(RaiseTo(true, 0f, 0.35f, Ease.OutQuad)).SetLink(gameObject);
            return _arms;
        }

        /// <summary>Point to the right (towards the scene and the interface) with the left arm.</summary>
        public Sequence Point(float hold = 1f)
        {
            _arms?.Kill();
            _arms = DOTween.Sequence().Append(RaiseTo(false, 72f, 0.25f)).AppendInterval(hold)
                .Append(RaiseTo(false, 0f, 0.3f, Ease.OutQuad)).SetLink(gameObject);
            return _arms;
        }

        private Mouth MouthByTimer()
        {
            if (Time.time < _nextMouth) return _mouth;
            _nextMouth = Time.time + Random.Range(0.07f, 0.15f);
            // Never the same shape twice in a row, a little more often open.
            var r = Random.value;
            var next = r < 0.42f ? Mouth.Open : r < 0.78f ? Mouth.Mid : Mouth.Closed;
            return next == _mouth ? (next == Mouth.Open ? Mouth.Mid : Mouth.Open) : next;
        }

        private Mouth MouthByLoudness()
        {
            if (Time.time < _nextMouth) return _mouth;
            _nextMouth = Time.time + 0.06f;
            voice.GetOutputData(_samples, 0);
            float sum = 0f;
            foreach (var s in _samples) sum += s * s;
            float rms = Mathf.Sqrt(sum / _samples.Length) * voice.volume;
            return rms > 0.11f ? Mouth.Open : rms > 0.035f ? Mouth.Mid : Mouth.Closed;
        }

        private void ApplyFace(bool eyesShut, Mouth m)
        {
            _mouth = m;
            if (eyesClosed != null) eyesClosed.enabled = eyesShut;
            if (mouthClosed != null) mouthClosed.enabled = m == Mouth.Closed;
            if (mouthMid != null) mouthMid.enabled = m == Mouth.Mid;
            if (mouthOpen != null) mouthOpen.enabled = m == Mouth.Open;
        }

        /// <summary>A happy jump: crouch, fly up stretched, land squashed, settle. Mouth open throughout.</summary>
        public Sequence Jump(float heightOfBody = 0.16f, float duration = 0.62f)
        {
            _jump?.Kill(true);
            float h = ((RectTransform)transform).rect.height * heightOfBody;
            float t = duration;
            _happyUntil = Time.time + t + 0.35f;
            hop.anchoredPosition = Vector2.zero;
            hop.localScale = Vector3.one;
            _jump = DOTween.Sequence()
                .Append(hop.DOScale(new Vector3(1.07f, 0.9f, 1f), t * 0.14f).SetEase(Ease.OutQuad))
                .Append(hop.DOAnchorPosY(h, t * 0.36f).SetEase(Ease.OutQuad))
                .Join(hop.DOScale(new Vector3(0.95f, 1.07f, 1f), t * 0.2f).SetEase(Ease.OutQuad))
                .Insert(t * 0.34f, hop.DOScale(Vector3.one, t * 0.16f))
                .Append(hop.DOAnchorPosY(0f, t * 0.3f).SetEase(Ease.InQuad))
                .Append(hop.DOScale(new Vector3(1.08f, 0.92f, 1f), t * 0.08f).SetEase(Ease.OutQuad))
                .Append(hop.DOScale(Vector3.one, t * 0.2f).SetEase(Ease.OutBack, 2f))
                .SetLink(gameObject);
            if (HasArms)
            {
                _arms?.Kill();
                _arms = DOTween.Sequence().AppendInterval(t * 0.1f)
                    .Append(RaiseTo(true, 112f, t * 0.25f, Ease.OutQuad)).Join(RaiseTo(false, 112f, t * 0.25f, Ease.OutQuad))
                    .AppendInterval(t * 0.3f)
                    .Append(RaiseTo(true, 0f, t * 0.35f, Ease.OutBack)).Join(RaiseTo(false, 0f, t * 0.35f, Ease.OutBack))
                    .SetLink(gameObject);
            }
            return _jump;
        }

        /// <summary>Hop in from <paramref name="offset"/> (stage units) in small bounces.</summary>
        public Sequence Enter(Vector2 offset, int hops = 3, float duration = 1.1f)
        {
            var rt = (RectTransform)transform;
            var home = rt.anchoredPosition;
            rt.anchoredPosition = home + offset;
            var seq = DOTween.Sequence().Append(rt.DOAnchorPos(home, duration).SetEase(Ease.OutQuad));
            float h = rt.rect.height * 0.06f, step = duration / hops;
            for (int i = 0; i < hops; i++)
                seq.Insert(i * step, hop.DOAnchorPosY(h, step * 0.5f).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo));
            seq.Append(hop.DOScale(new Vector3(1.06f, 0.94f, 1f), 0.08f)).Append(hop.DOScale(Vector3.one, 0.18f).SetEase(Ease.OutBack, 2f));
            return seq.SetLink(gameObject);
        }
    }
}
