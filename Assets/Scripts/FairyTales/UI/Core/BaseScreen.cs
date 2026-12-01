using System;
using DG.Tweening;
using UnityEngine;

namespace FairyTales.UI.Core
{
    [RequireComponent(typeof(CanvasGroup), typeof(Canvas))]
    public abstract class BaseScreen : MonoBehaviour
    {
        [SerializeField] private float animDuration = 0.4f;
        [SerializeField] protected bool slideFromBottom = true;

        private CanvasGroup _canvasGroup;
        private Canvas _canvas;
        private RectTransform _rect;

        protected CanvasGroup CanvasGroup =>
            _canvasGroup ??= GetComponent<CanvasGroup>();

        private Canvas Canvas =>
            _canvas ??= GetComponent<Canvas>();

        public RectTransform Rect =>
            _rect ??= GetComponent<RectTransform>();

        public bool SlideEnabled => slideFromBottom;
        public float AnimDuration => animDuration;

        private Sequence _seq;

        /// <summary>True while this screen is actually drawn.</summary>
        public bool IsVisible => Canvas.enabled;

        /// <summary>
        /// Gate clicks without touching visibility. Held off for every screen while a
        /// transition plays, so a tap on a screen that is still sliding can't kick off
        /// a second transition on top of the first.
        /// </summary>
        public void SetInputEnabled(bool enabled) => CanvasGroup.blocksRaycasts = enabled;

        /// <summary>
        /// Run any in-flight show/hide animation straight to its end, callbacks included.
        /// A screen is only hidden inside its tween's OnComplete, so an interrupted tween
        /// would otherwise leave this screen visible on top of the next one forever.
        /// </summary>
        public void CompleteAnimation()
        {
            var seq = _seq;
            _seq = null;
            if (seq != null && seq.IsActive()) seq.Complete(true);
        }

        /// <summary>
        /// Drop an in-flight animation without running its callbacks — for the
        /// immediate/finalize paths that set the end state themselves.
        /// </summary>
        private void KillAnimation()
        {
            var seq = _seq;
            _seq = null;
            if (seq != null && seq.IsActive()) seq.Kill();
        }

        /// <summary>
        /// Activate the GameObject once so coroutines work.
        /// All further show/hide toggles Canvas.enabled (cheap, no rebuild).
        /// </summary>
        public void WarmUp()
        {
            gameObject.SetActive(true);
            Canvas.enabled = false;
            CanvasGroup.alpha = 0f;
            CanvasGroup.interactable = true;
            CanvasGroup.blocksRaycasts = false;
        }

        /// <summary>Fade-in (+ slide up if enabled). Used for standalone transitions.</summary>
        public virtual void Show(Action onComplete = null)
        {
            CompleteAnimation();
            Canvas.enabled = true;
            OnPrepare();
            CanvasGroup.alpha = 0f;
            CanvasGroup.blocksRaycasts = false;

            if (slideFromBottom)
                Rect.anchoredPosition = new Vector2(0f, -Rect.rect.height);

            var seq = DOTween.Sequence();
            seq.Append(CanvasGroup.DOFade(1f, animDuration).SetEase(Ease.OutQuad));

            if (slideFromBottom)
                seq.Join(Rect.DOAnchorPosY(0f, animDuration).SetEase(Ease.OutCubic));

            seq.OnComplete(() =>
            {
                _seq = null;
                CanvasGroup.blocksRaycasts = true;
                OnShown();
                onComplete?.Invoke();
            });
            _seq = seq;
        }

        /// <summary>Fade-out (+ slide up if enabled). Used for standalone transitions.</summary>
        public virtual void Hide(Action onComplete = null)
        {
            CompleteAnimation();
            CanvasGroup.blocksRaycasts = false;

            var seq = DOTween.Sequence();
            seq.Append(CanvasGroup.DOFade(0f, animDuration).SetEase(Ease.InQuad));

            if (slideFromBottom)
                seq.Join(Rect.DOAnchorPosY(Rect.rect.height, animDuration).SetEase(Ease.InCubic));

            seq.OnComplete(() =>
            {
                _seq = null;
                StopAllCoroutines();
                Canvas.enabled = false;
                Rect.anchoredPosition = Vector2.zero;
                Rect.localScale = Vector3.one;
                OnHidden();
                onComplete?.Invoke();
            });
            _seq = seq;
        }

        /// <summary>Fades the whole screen; ScreenManager animates it during a transition.</summary>
        public CanvasGroup Fader => CanvasGroup;

        /// <summary>
        /// Prepare the screen for a transition: drawn, populated (OnPrepare), not taking taps,
        /// shifted by <paramref name="offset"/> at <paramref name="alpha"/>, unscaled.
        /// </summary>
        public void PrepareAt(Vector2 offset, float alpha)
        {
            KillAnimation();
            Canvas.enabled = true;
            OnPrepare();
            CanvasGroup.alpha = alpha;
            CanvasGroup.blocksRaycasts = false;
            Rect.anchoredPosition = offset;
            Rect.localScale = Vector3.one;
        }

        /// <summary>Prepare screen before coordinated slide (activate, set alpha, position).</summary>
        public void PrepareBelow()
        {
            KillAnimation();
            Canvas.enabled = true;
            OnPrepare();
            CanvasGroup.alpha = 1f;
            CanvasGroup.blocksRaycasts = false;
            Rect.anchoredPosition = new Vector2(0f, -Rect.rect.height);
        }

        /// <summary>Finalize after coordinated slide-in completed.</summary>
        public void FinalizeShown()
        {
            KillAnimation();
            Rect.anchoredPosition = Vector2.zero;
            Rect.localScale = Vector3.one;
            CanvasGroup.blocksRaycasts = true;
            OnShown();
        }

        /// <summary>Finalize after coordinated slide-out completed.</summary>
        public void FinalizeHidden()
        {
            KillAnimation();
            StopAllCoroutines();
            CanvasGroup.alpha = 0f;
            CanvasGroup.blocksRaycasts = false;
            Canvas.enabled = false;
            Rect.anchoredPosition = Vector2.zero;
            Rect.localScale = Vector3.one;
            OnHidden();
        }

        public void ShowImmediate()
        {
            KillAnimation();
            gameObject.SetActive(true);
            Canvas.enabled = true;
            OnPrepare();
            Rect.anchoredPosition = Vector2.zero;
            Rect.localScale = Vector3.one;
            CanvasGroup.alpha = 1f;
            CanvasGroup.interactable = true;
            CanvasGroup.blocksRaycasts = true;
            OnShown();
        }

        public void HideImmediate()
        {
            KillAnimation();
            StopAllCoroutines();
            CanvasGroup.alpha = 0f;
            CanvasGroup.blocksRaycasts = false;
            Canvas.enabled = false;
            Rect.anchoredPosition = Vector2.zero;
            Rect.localScale = Vector3.one;
            OnHidden();
        }

        /// <summary>
        /// A coordinated swipe is about to carry this screen off the top. Returns how far
        /// (canvas units) its content may hang below its bottom edge while it travels —
        /// ScreenManager widens the gap to the incoming screen by that much. Undo any
        /// change in OnHidden, which runs when the slide ends.
        /// </summary>
        public virtual float BeginSlideOut() => 0f;

        /// <summary>Called before animation starts. Populate UI here so it's visible during transition.</summary>
        protected virtual void OnPrepare() { }
        protected virtual void OnShown() { }
        protected virtual void OnHidden() { }
    }
}
