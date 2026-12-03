using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.Stage
{
    /// <summary>
    /// Stage-1 pilot (NOORIA_PRODUCT_PLAN.md): the hero hops in and greets, stars hide in the
    /// scene, a tap pops the star and sends it along an arc to the counter, the counter bumps
    /// and the hero jumps; the last star brings a shower of stars. Scene: Nooria/Dev/Live Hero Scene.
    /// </summary>
    public class StarHuntDemo : MonoBehaviour
    {
        public CharacterRig hero;
        public List<Button> targets = new();
        public RectTransform counterIcon;
        public TMP_Text counterText;
        public RectTransform fxLayer;
        public Sprite star, sparkle;

        private int _found;

        private void Start()
        {
            foreach (var b in targets)
            {
                var t = b.transform;
                t.DOScale(1.12f, 0.7f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetDelay(Random.Range(0f, 0.7f));
                t.DOLocalRotate(new Vector3(0, 0, 8f), 1.1f).From(new Vector3(0, 0, -8f))
                    .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
                b.onClick.AddListener(() => Collect(b));
            }
            UpdateCounter();
            if (hero == null) return;
            // Hop in, wave hello while talking, then point at the scene: "find the stars!"
            hero.Enter(new Vector2(-900f, 0f)).OnComplete(() =>
            {
                hero.Say(1.8f);
                if (hero.HasArms) hero.Wave().OnComplete(() => { hero.Say(1.2f); hero.Point(0.9f); });
                else hero.Jump(0.08f, 0.5f);
            });
        }

        private void Collect(Button b)
        {
            b.interactable = false;
            var from = (RectTransform)b.transform;
            from.DOKill();
            Burst(from.position, 8);

            var s = NewImage("FlyingStar", star, from.rect.size);
            s.position = from.position;
            from.gameObject.SetActive(false);

            Vector3 a = s.position, c = counterIcon.position;
            Vector3 mid = Vector3.Lerp(a, c, 0.5f) + Vector3.up * Mathf.Max(160f, Vector3.Distance(a, c) * 0.35f) * Scale;
            DOTween.Sequence()
                .Append(s.DOScale(1.45f, 0.16f).SetEase(Ease.OutBack))
                .Append(s.DOPath(new[] { mid, c }, 0.62f, PathType.CatmullRom).SetEase(Ease.InOutQuad))
                .Join(s.DOScale(counterIcon.rect.width / Mathf.Max(1f, from.rect.width), 0.62f).SetEase(Ease.InQuad))
                .Join(s.DORotate(new Vector3(0, 0, 360f), 0.62f, RotateMode.FastBeyond360))
                .OnComplete(() =>
                {
                    Destroy(s.gameObject);
                    _found++;
                    UpdateCounter();
                    counterIcon.DOKill(true);
                    counterIcon.DOPunchScale(Vector3.one * 0.45f, 0.35f, 6, 0.6f);
                    Burst(counterIcon.position, 6);
                    if (hero != null) hero.Jump();
                    if (_found == targets.Count) Finale();
                });
        }

        private void Finale()
        {
            if (hero != null)
            {
                hero.Say(2.2f);
                DOVirtual.DelayedCall(0.75f, () => hero.Jump(0.22f, 0.7f));
                if (hero.HasArms) DOVirtual.DelayedCall(1.7f, () => hero.Wave(2));
            }
            var area = fxLayer.rect;
            for (int i = 0; i < 28; i++)
            {
                float size = Random.Range(60f, 120f);
                var s = NewImage("RainStar", star, new Vector2(size, size));
                s.anchoredPosition = new Vector2(Random.Range(area.xMin, area.xMax), area.yMax + size);
                float delay = Random.Range(0f, 0.9f), fall = Random.Range(1.4f, 2.2f);
                s.DOAnchorPosY(area.yMin - size, fall).SetDelay(delay).SetEase(Ease.InQuad);
                s.DOAnchorPosX(s.anchoredPosition.x + Random.Range(-120f, 120f), fall).SetDelay(delay).SetEase(Ease.InOutSine);
                s.DORotate(new Vector3(0, 0, Random.Range(-540f, 540f)), fall, RotateMode.FastBeyond360).SetDelay(delay)
                    .OnComplete(() => Destroy(s.gameObject));
            }
        }

        private void Burst(Vector3 at, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = NewImage("Sparkle", sparkle != null ? sparkle : star, Vector2.one * Random.Range(26f, 44f));
                p.position = at;
                float ang = (i + Random.value * 0.5f) / n * Mathf.PI * 2f, dist = Random.Range(90f, 170f) * Scale;
                p.localScale = Vector3.zero;
                DOTween.Sequence()
                    .Append(p.DOScale(1f, 0.12f))
                    .Join(p.DOMove(at + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang)) * dist, 0.45f).SetEase(Ease.OutQuad))
                    .Insert(0.25f, p.DOScale(0f, 0.2f))
                    .OnComplete(() => Destroy(p.gameObject));
            }
        }

        private RectTransform NewImage(string n, Sprite s, Vector2 size)
        {
            var rt = new GameObject(n, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(fxLayer, false);
            rt.sizeDelta = size;
            var img = rt.GetComponent<Image>();
            img.sprite = s;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>Canvas scale factor: world (screen) distances per stage unit.</summary>
        private float Scale => fxLayer.lossyScale.x;

        private void UpdateCounter() => counterText.text = $"{_found}/{targets.Count}";
    }
}
