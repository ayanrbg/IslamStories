using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using FairyTales.UI.Library;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace FairyTales.UI.Core
{
    public class ScreenManager : MonoBehaviour
    {
        [SerializeField] private BaseScreen initialScreen;
        [SerializeField] private BaseScreen onboardedScreen;
        [SerializeField] private Image sharedBackground;

        /// <summary>
        /// A home screen that an app feature puts in front of the library (Islam Stories:
        /// the lessons home, while lessons exist in the app language). Null when there is
        /// none — always in Bala, which never sets it.
        /// </summary>
        public static System.Func<System.Type> Home;

        public static System.Type HomeScreen => Home?.Invoke();

        /// <summary>
        /// The screen a first launch opens on instead of <see cref="initialScreen"/> (Islam Stories:
        /// the new onboarding, which asks the language and the name itself). Null in Bala.
        /// </summary>
        public static System.Func<BaseScreen> FirstRun;

        /// <summary>Goes to the app's home: <see cref="Home"/> when there is one, else the tales library.</summary>
        public void ShowHome()
        {
            var home = HomeScreen;
            if (home != null && _screens.ContainsKey(home)) Show(home);
            else Show<LibraryScreen>();
        }

        private AspectRatioFitter _bgArf;
        private readonly Dictionary<System.Type, BaseScreen> _screens = new();
        private BaseScreen _current;
        private bool _transitioning;
        private Sequence _slideSeq;

        // Latest navigation asked for while a transition was in flight. Replayed once
        // that transition finishes on its own, so no animation is ever cut short.
        private System.Type _pendingType;
        private bool _pendingOver;

        // Wall-clock guard: a tween killed from outside never fires its OnComplete, which
        // would leave _transitioning stuck and dead-end every later navigation.
        private float _transitionDeadline;

        private void Awake()
        {
            Cache.AssetCache.MigrateIfNeeded();

            // Activate all screens once (WarmUp keeps GameObject active,
            // disables Canvas.enabled) — avoids expensive SetActive rebuild later.
            var all = GetComponentsInChildren<BaseScreen>(true);
            foreach (var screen in all)
            {
                _screens[screen.GetType()] = screen;
                screen.WarmUp();
            }

            if (sharedBackground != null)
            {
                sharedBackground.gameObject.SetActive(true);
                _bgArf = sharedBackground.GetComponent<AspectRatioFitter>();
            }
        }

        private void Start()
        {
            var start = initialScreen;

            // The app's own first-run screen decides itself whom it greets (Islam Stories: everyone who hasn't
            // been through the new onboarding, the old app's users too); none — the old start below.
            var first = FirstRun?.Invoke();
            if (first != null) start = first;
            else if (!string.IsNullOrEmpty(PlayerPrefs.GetString("ft_childName", "")))
            {
                // Skip loading screen — LibraryScreen handles register + tales fetch
                var home = HomeScreen;
                if (home != null && _screens.TryGetValue(home, out var homeScreen))
                    start = homeScreen;
                else if (_screens.TryGetValue(typeof(LibraryScreen), out var lib))
                    start = lib;
                else if (onboardedScreen != null)
                    start = onboardedScreen;
            }

            if (start != null) start.ShowImmediate();
            _current = start;

            StartCoroutine(StartupRoutine());
        }

        private IEnumerator StartupRoutine()
        {
            // Build resource index after first frame so it doesn't block startup
            yield return Cache.AssetCache.InitResourceIndexAsync();
            yield return ApplyLocaleOnReady();
        }

        private IEnumerator ApplyLocaleOnReady()
        {
            yield return LocalizationSettings.InitializationOperation;
            Loc.ApplyLocale(Loc.Lang);
        }

        public void Show<T>() where T : BaseScreen => Show(typeof(T));

        public void Show(System.Type screenType)
        {
            if (IsBusy())
            {
                _pendingType = screenType;
                _pendingOver = false;
                return;
            }

            if (!_screens.TryGetValue(screenType, out var next))
            {
                // RELEASE: Debug.LogError($"[ScreenManager] Screen not found: {screenType.Name}");
                return;
            }

            if (next == _current) return;

            var prev = _current;
            _current = next;
            BeginTransition(prev, next, Route(screenType, over: false));
        }

        /// <summary>
        /// True while a transition is still playing and should be left alone. Past its
        /// deadline the transition is force-settled instead, so a tween that was killed
        /// without running its callbacks can't freeze navigation for good.
        /// </summary>
        private bool IsBusy()
        {
            if (!_transitioning) return false;
            if (Time.unscaledTime < _transitionDeadline) return true;

            SettleTransition();
            return false;
        }

        /// <summary>Marks a transition as started and blocks input on every screen for its duration.</summary>
        private void MarkTransitionStarted(float duration)
        {
            _transitioning = true;
            _transitionDeadline = Time.unscaledTime + duration + 0.5f;
            foreach (var screen in _screens.Values) screen.SetInputEnabled(false);
        }

        /// <summary>Runs the navigation that was requested mid-transition, now that the screens are settled.</summary>
        private void FlushPending()
        {
            var type = _pendingType;
            if (type == null) return;

            _pendingType = null;
            if (_pendingOver) ShowOver(type);
            else Show(type);
        }

        // ───────────────────────────── where we are going ─────────────────────────────

        /// <summary>How a transition moves, from the way the user is going.</summary>
        private enum Move
        {
            /// <summary>Deeper (library → tale): in from the right, the old one drifts left.</summary>
            Forward,
            /// <summary>Back to a screen on the way here, or home: the mirror of Forward.</summary>
            Back,
            /// <summary>A screen opened on top (reading, a lesson, the avatar): grows in from the middle.</summary>
            Over,
            /// <summary>Closing a screen opened on top: it shrinks away, the one under it comes back.</summary>
            Under,
        }

        /// <summary>
        /// The screens behind the current one, oldest first; covered = the next screen was
        /// opened on top of it (ShowOver). Lets a «back» look like going back.
        /// </summary>
        private readonly List<(System.Type type, bool covered)> _trail = new();

        private Move Route(System.Type target, bool over)
        {
            int i = _trail.FindLastIndex(e => e.type == target);
            if (i >= 0)
            {
                // Back to a screen on the way here: the trail ends at it again.
                bool under = _trail[i].covered && i == _trail.Count - 1;
                _trail.RemoveRange(i, _trail.Count - i);
                return under ? Move.Under : Move.Back;
            }
            if (!over && IsHome(target))
            {
                _trail.Clear();
                return Move.Back;
            }
            return over ? Move.Over : Move.Forward;
        }

        private static bool IsHome(System.Type t) =>
            t == HomeScreen || (HomeScreen == null && t == typeof(LibraryScreen));

        // Transition timing: long enough to read as one gesture, short enough not to wait for.
        private const float MoveTime = 0.42f;
        private const float ZoomTime = 0.36f;
        // How far the screens travel, as a share of the screen width: a drift, not a full
        // slide. The shared background stays still, so only the content glides.
        private const float InShift = 0.22f, OutShift = 0.1f;
        private const float ZoomFrom = 0.94f;

        /// <summary>
        /// Single entry point for a screen swap. Every path marks the manager as
        /// transitioning and ends by asserting that only the incoming screen is drawn.
        /// </summary>
        private void BeginTransition(BaseScreen prev, BaseScreen next, Move move)
        {
            if (prev == null)
            {
                next.ShowImmediate();
                return;
            }
            // Remember where we came from for a later «back».
            if (move == Move.Forward || move == Move.Over) _trail.Add((prev.GetType(), move == Move.Over));

            float w = Mathf.Max(next.Rect.rect.width, 1f);
            var seq = DOTween.Sequence().SetUpdate(true);
            float time;
            switch (move)
            {
                case Move.Forward:
                case Move.Back:
                {
                    float dir = move == Move.Forward ? 1f : -1f;
                    time = MoveTime;
                    next.PrepareAt(new Vector2(dir * w * InShift, 0f), 0f);
                    seq.Append(next.Rect.DOAnchorPosX(0f, time).SetEase(Ease.OutCubic));
                    seq.Join(next.Fader.DOFade(1f, time * 0.8f).SetEase(Ease.OutQuad));
                    seq.Join(prev.Rect.DOAnchorPosX(-dir * w * OutShift, time * 0.75f).SetEase(Ease.InOutQuad));
                    seq.Join(prev.Fader.DOFade(0f, time * 0.6f).SetEase(Ease.InQuad));
                    break;
                }
                case Move.Over:
                    time = ZoomTime;
                    next.PrepareAt(Vector2.zero, 0f);
                    next.Rect.localScale = Vector3.one * ZoomFrom;
                    seq.Append(next.Rect.DOScale(1f, time).SetEase(Ease.OutCubic));
                    seq.Join(next.Fader.DOFade(1f, time * 0.7f).SetEase(Ease.OutQuad));
                    break;
                default: // Under
                    time = ZoomTime;
                    next.PrepareAt(Vector2.zero, 0f);
                    seq.Append(prev.Rect.DOScale(ZoomFrom, time).SetEase(Ease.InCubic));
                    seq.Join(prev.Fader.DOFade(0f, time).SetEase(Ease.InQuad));
                    seq.Join(next.Fader.DOFade(1f, time * 0.8f).SetEase(Ease.OutQuad));
                    break;
            }
            MarkTransitionStarted(time);
            seq.OnComplete(() =>
            {
                _slideSeq = null;
                prev.FinalizeHidden();
                next.FinalizeShown();
                next.Fader.alpha = 1f;
                _transitioning = false;
                HideAllExcept(next);
                FlushPending();
            });
            _slideSeq = seq;
        }

        /// <summary>
        /// Run any transition still in flight straight to its end, callbacks included, so
        /// the screens are in a settled state before a new one starts. Dropping the request
        /// instead (the old behaviour) lost the navigation and could strand the outgoing
        /// screen visible on top of the incoming one, since screens are only hidden inside
        /// a tween's OnComplete.
        ///
        /// This snaps the animation, so it is only for paths that are immediate by contract
        /// or for the stuck-transition guard — never for ordinary navigation, which queues
        /// itself and waits instead.
        /// </summary>
        private void SettleTransition()
        {
            if (!_transitioning) return;

            // Drop the queued navigation before snapping: Complete(true) runs the tween's
            // OnComplete synchronously, and a FlushPending() from in there would start a new
            // transition that the rest of this method then tears down. Every caller of this
            // has a newer destination in hand anyway.
            _pendingType = null;

            var seq = _slideSeq;
            _slideSeq = null;
            if (seq != null && seq.IsActive()) seq.Complete(true);

            // Independent-animation path: no shared sequence, finish each screen's own.
            foreach (var screen in _screens.Values) screen.CompleteAnimation();

            _transitioning = false;

            // A tween killed from outside never runs its OnComplete, so the input block it
            // was meant to lift can outlive it. Restore the visible screen by hand.
            if (_current != null)
            {
                _current.SetInputEnabled(true);
                HideAllExcept(_current);
            }
        }

        /// <summary>
        /// Last-resort invariant: exactly one screen is drawn. Guards against a screen left
        /// visible by a path that never completed.
        /// </summary>
        private void HideAllExcept(BaseScreen keep)
        {
            foreach (var screen in _screens.Values)
                if (screen != keep && screen.IsVisible) screen.HideImmediate();
        }

        /// <summary>
        /// Opens a screen on top of the current one (reading, a lesson): it grows in from
        /// the middle over the current screen, which goes once it is covered; closing it
        /// later shrinks it away.
        /// </summary>
        public void ShowOver<T>() where T : BaseScreen => ShowOver(typeof(T));

        public void ShowOver(System.Type screenType)
        {
            if (IsBusy())
            {
                _pendingType = screenType;
                _pendingOver = true;
                return;
            }

            if (!_screens.TryGetValue(screenType, out var next)) return;
            if (next == _current) return;

            var prev = _current;
            _current = next;
            BeginTransition(prev, next, Route(screenType, over: true));
        }

        public void ShowImmediate<T>() where T : BaseScreen
        {
            // Immediate by contract: snaps whatever is in flight instead of waiting for it.
            SettleTransition();
            if (!_screens.TryGetValue(typeof(T), out var next)) return;
            if (next == _current) return;

            _current?.HideImmediate();
            _current = next;
            _trail.Clear();
            next.ShowImmediate();
            HideAllExcept(next);
        }

        public T Get<T>() where T : BaseScreen
        {
            _screens.TryGetValue(typeof(T), out var screen);
            return screen as T;
        }

        public BaseScreen Current => _current;

        /// <summary>
        /// Sets shared background sprite with proper aspect ratio scaling.
        /// Pass null to clear (reverts to solid color).
        /// </summary>
        public void SetBackground(Sprite sprite)
        {
            if (sharedBackground == null) return;

            sharedBackground.sprite = sprite;
            sharedBackground.color = sprite != null ? Color.white : new Color(0.12f, 0.08f, 0.18f);

            if (_bgArf && sprite != null)
                _bgArf.aspectRatio = (float)sprite.texture.width / sprite.texture.height;
        }
    }
}
