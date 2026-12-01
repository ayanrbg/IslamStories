using DG.Tweening;
using UnityEngine;

namespace FairyTales.Lessons
{
    /// <summary>
    /// A soft pop whenever its object is switched on: it fades in and grows from a little
    /// smaller with a small overshoot, around its pivot (a panel pinned to a corner grows
    /// out of that corner). For panels the shared screens show with a bare SetActive —
    /// the reading screen's settings, text size and volume panels — so they don't snap in.
    /// Added in the scene by TaleButtonsRestyle; Islam Stories only.
    /// </summary>
    [DisallowMultipleComponent]
    public class PopIn : MonoBehaviour
    {
        public float duration = 0.26f;
        [Range(0.5f, 1f)] public float from = 0.9f;

        private CanvasGroup _group;

        private void OnEnable()
        {
            if (_group == null)
            {
                _group = GetComponent<CanvasGroup>();
                if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            }
            transform.DOKill();
            _group.DOKill();
            transform.localScale = Vector3.one * from;
            _group.alpha = 0f;
            transform.DOScale(1f, duration).SetEase(Ease.OutBack, 1.3f).SetUpdate(true);
            _group.DOFade(1f, duration * 0.7f).SetEase(Ease.OutQuad).SetUpdate(true);
        }

        private void OnDisable()
        {
            transform.DOKill();
            transform.localScale = Vector3.one;
            if (_group == null) return;
            _group.DOKill();
            _group.alpha = 1f;
        }
    }
}
