using DG.Tweening;
using UnityEngine;

namespace FairyTales.Lessons
{
    /// <summary>
    /// Draws the eye to a button without nagging: every few seconds a soft light streak
    /// sweeps across its face (the «shine» child, clipped by the face's mask) while the
    /// button breathes up a little. Used on «Открыть все истории».
    /// Added in the scene by TaleButtonsRestyle; Islam Stories only.
    /// </summary>
    [DisallowMultipleComponent]
    public class Shimmer : MonoBehaviour
    {
        public RectTransform shine;
        public RectTransform pulse;
        public float period = 3.2f;
        public float sweep = 0.9f;
        [Range(1f, 1.1f)] public float grow = 1.04f;

        private Sequence _seq;

        private void OnEnable()
        {
            Stop();
            if (shine == null) return;
            var face = (RectTransform)shine.parent;
            float half = face.rect.width / 2 + shine.rect.width;
            shine.anchoredPosition = new Vector2(-half, 0);
            _seq = DOTween.Sequence().SetUpdate(true).SetLoops(-1);
            _seq.AppendInterval(period - sweep);
            _seq.Append(shine.DOAnchorPosX(half, sweep).From(new Vector2(-half, 0)).SetEase(Ease.InOutSine));
            if (pulse != null)
            {
                _seq.Join(pulse.DOScale(grow, sweep / 2).SetEase(Ease.OutQuad));
                _seq.Insert(period - sweep / 2, pulse.DOScale(1f, sweep / 2).SetEase(Ease.InOutQuad));
            }
        }

        private void OnDisable() => Stop();

        private void Stop()
        {
            _seq?.Kill();
            _seq = null;
            if (pulse != null) pulse.localScale = Vector3.one;
        }
    }
}
