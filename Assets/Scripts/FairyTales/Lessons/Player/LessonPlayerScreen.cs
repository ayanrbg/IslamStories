using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using FairyTales.Api;
using FairyTales.Lessons.Learn;
using FairyTales.UI.Core;
using FairyTales.UI.Library;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons
{
    /// <summary>What to open in the lesson player.</summary>
    public class LessonLaunch
    {
        public string Id;
        /// <summary>contentVersion from the catalog (0 = unknown): an up-to-date copy then opens without the network.</summary>
        public int KnownVersion;
        /// <summary>Shown while the lesson downloads.</summary>
        public string Title;
        public Sprite Cover;
        /// <summary>Lesson to prefetch over Wi-Fi after the reward, or null.</summary>
        public LessonSummary Next;
        public bool Subscribed;
        /// <summary>Play the installed copy only, never ask the server (demo, tests).</summary>
        public bool InstalledOnly;
        /// <summary>
        /// A bundled word game (Resources/Games/&lt;id&gt;) instead of a lesson: the session is
        /// built from the child's progress (<see cref="SessionPlanner"/>), nothing is downloaded.
        /// </summary>
        public string Game;
    }

    /// <summary>
    /// Full-screen lesson player (spec §3): downloads the lesson with a progress card,
    /// then shows its steps one at a time under a segmented progress bar. ✕ and the
    /// Android Back key ask before leaving; the step reached is remembered and offered
    /// next time. There is no going back a step.
    ///
    /// A screen of the app's ScreenManager like the others, so the popups that live
    /// above the screens (ChildGatePopup) cover it too. The layout is built in code by
    /// LessonPlayerBuilder (Nooria ▸ Lessons ▸ Build lesson player).
    /// </summary>
    public class LessonPlayerScreen : BaseScreen
    {
        /// <summary>Opens the Tree from the reward screen; null hides that button (the Tree is plan section 7).</summary>
        public static Action OpenTree;

        [Header("Chrome")]
        public GameObject chrome;
        public Button close;
        public RectTransform segments;
        /// <summary>The capsule round the segments; hidden with them (the parent's permission screen).</summary>
        public GameObject segmentsBar;
        public GameObject SegmentsBar => segmentsBar != null ? segmentsBar : segments.gameObject;
        public Image segmentTemplate;
        public Color segmentDone = new(0.878f, 0.341f, 0.482f);
        public Color segmentTodo = new(1f, 1f, 1f, 0.75f);

        [Header("Download")]
        public GameObject prepare;
        public Button prepareClose;
        public Image prepareCover;
        public AspectRatioFitter prepareCoverFit;
        /// <summary>The download card (title, cover, bar), hidden under the resume question.</summary>
        public GameObject prepareCard;
        public TMP_Text prepareTitle;
        public TMP_Text prepareStatus;
        public GameObject prepareBar;
        public RectTransform prepareBarFill;
        public TMP_Text preparePercent;
        public Button prepareRetry;

        [Header("Questions")]
        public GameObject exitPopup;
        public Button exitStay;
        public Button exitLeave;
        public GameObject resumePopup;

        [Header("Soft offer")]
        /// <summary>«Понравились уроки?» over the reward of the second lesson (spec §7), once.</summary>
        public GameObject softOffer;
        public RectTransform softOfferCard;
        public Button softOfferGo;
        public Button softOfferLater;

        [Header("Daily limit")]
        public GameObject limit;
        public RectTransform limitCard;
        public Image limitPicture;
        public TMP_Text limitTimer;
        public TMP_Text limitPrice;
        public Button limitGo;
        public Button limitNo;
        public TMP_Text resumeNote;
        public Button resumeGo;
        public Button resumeRestart;

        [Header("Steps")]
        public StoryStepView story = new();
        public RepeatStepView repeat = new();
        public QuizStepView quiz = new();
        public DeedStepView deed = new();
        public TraceStepView trace = new();
        public RewardStepView reward = new();

        [Header("Effects over every step")]
        /// <summary>Stars burst and fly in here, above the steps and the chrome.</summary>
        public RectTransform fxLayer;
        public Image fxStar;
        /// <summary>The pointing hand: shows a child who can't read where to tap (plan §2.14).</summary>
        public RectTransform hand;

        [Header("Word game steps")]
        public PickStepView pick = new();
        public FindStepView find = new();
        public FactStepView fact = new();
        public ListenPickStepView listenPick = new();
        public RecallStepView recall = new();
        public RevealStepView reveal = new();
        public LetterStepView letter = new();
        public MealStepView meal = new();
        public WashStepView wash = new();
        public SoundsStepView sounds = new();

        // ─────────────────────────── state ───────────────────────────

        public LessonPackage Package { get; private set; }
        public Lesson Lesson => Package?.Lesson;
        /// <summary>The word game being played, or null in a lesson.</summary>
        public GameSession Session { get; private set; }
        public GameDef Game => Session?.Game;
        public LessonVoice Voice { get; private set; }
        /// <summary>The exit question is open: timers and narration wait.</summary>
        public bool Paused { get; private set; }
        /// <summary>A parent marked the deed during this run (a star and a leaf more on the reward).</summary>
        public bool DeedAwarded { get; set; }
        /// <summary>DOTween id of everything a step animates; killed when the step ends.</summary>
        public object TweenId => this;

        private readonly LessonImages _images = new();
        private readonly List<Coroutine> _stepRoutines = new();
        private readonly List<Image> _segments = new();
        private LessonLaunch _launch;
        private Type _returnTo;
        private LessonStepView _view;
        private int _index;
        private bool _bound;
        private bool _rewardShown;
        private bool _closing;
        /// <summary>The server said 403: the retry button turns into «Открыть всё» (the paywall).</summary>
        private bool _lockedFailure;
        /// <summary>Time.realtimeSinceStartup when the first step showed — lesson_complete reports the duration.</summary>
        private float _startedAt;
        private Coroutine _flow;

        // ─────────────────────────── opening ───────────────────────────

        /// <summary>Opens a lesson over the current screen. False when the player isn't in the scene.</summary>
        public static bool Open(LessonLaunch launch)
        {
            if (launch == null || string.IsNullOrEmpty(launch.Id)) return false;
            var sm = FindAnyObjectByType<ScreenManager>();
            var screen = sm != null ? sm.Get<LessonPlayerScreen>() : null;
            if (screen == null) return false;
            screen._launch = launch;
            screen._returnTo = sm.Current != null && sm.Current != screen ? sm.Current.GetType() : typeof(LibraryScreen);
            sm.ShowOver<LessonPlayerScreen>();
            return true;
        }

        private void BindOnce()
        {
            if (_bound) return;
            _bound = true;
            Voice = new LessonVoice(this);
            close.onClick.AddListener(AskExit);
            prepareClose.onClick.AddListener(Close);
            prepareRetry.onClick.AddListener(OnRetry);
            exitStay.onClick.AddListener(() => ShowExit(false));
            exitLeave.onClick.AddListener(Close);
            if (softOffer != null)
            {
                softOfferGo.onClick.AddListener(OnSoftOfferGo);
                softOfferLater.onClick.AddListener(HideSoftOffer);
            }
            if (limit != null)
            {
                limitGo.onClick.AddListener(OnLimitGo);
                limitNo.onClick.AddListener(OnLimitNo);
            }
            foreach (var v in Views) v.Bind(this);
            segmentTemplate.gameObject.SetActive(false);
        }

        private IEnumerable<LessonStepView> Views => new LessonStepView[]
            { story, repeat, quiz, deed, trace, reward, pick, find, fact, listenPick, recall, reveal, letter, meal, wash, sounds };

        protected override void OnPrepare()
        {
            BindOnce();
            foreach (var label in GetComponentsInChildren<LessonLabel>(true)) label.Apply();
            _closing = false;
            StartFlow();
        }

        protected override void OnHidden() => Cleanup();

        private void StartFlow()
        {
            if (_flow != null) StopCoroutine(_flow);
            _flow = StartCoroutine(Flow());
        }

        private IEnumerator Flow()
        {
            Cleanup();
            ShowOnly(prepare: true);
            PrepareCard.SetActive(true);
            exitPopup.SetActive(false);
            resumePopup.SetActive(false);
            prepareTitle.text = _launch?.Title ?? "";
            SetPicture(prepareCover, prepareCoverFit, _launch?.Cover);
            prepareStatus.text = LessonStrings.T("prepare");
            _lockedFailure = false;
            SetRetryLabel("retry");
            SetShown(prepareRetry, false);
            prepareBar.SetActive(true);
            SetProgress(0f);
            if (_launch == null) yield break;
            ApplyMode(!string.IsNullOrEmpty(_launch.Game));
            if (!string.IsNullOrEmpty(_launch.Game)) { StartGame(); yield break; }

            LessonPackage package = null;
            var failure = LessonFailure.None;
            if (_launch.InstalledOnly)
            {
                yield return LessonCache.Open(_launch.Id, Loc.Lang, p => package = p);
                if (package == null) failure = LessonFailure.NotFound;
            }
            else
            {
                var api = FindAnyObjectByType<ApiClient>();
                LessonPrepareResult result = null;
                float t0 = Time.realtimeSinceStartup;
                yield return LessonCache.Prepare(new LessonService(api), _launch.Id, _launch.KnownVersion,
                    Loc.Lang, SetProgress, r => result = r);
                package = result?.Package;
                failure = result?.Failure ?? LessonFailure.Network;
                Diagnostics.Analytics.Log("lesson_download", ("lesson", _launch.Id),
                    ("ok", package != null), ("offline", package?.Offline ?? false),
                    ("failure", package != null ? "none" : failure.ToString().ToLowerInvariant()),
                    ("seconds", Mathf.RoundToInt(Time.realtimeSinceStartup - t0)));
            }

            if (package?.Lesson == null || package.Lesson.steps.Count == 0)
            {
                ShowFailure(package == null ? failure : LessonFailure.Malformed);
                yield break;
            }

            Package = package;
            if (string.IsNullOrEmpty(prepareTitle.text)) prepareTitle.text = Lesson.title;
            SetProgress(1f);
            yield return new WaitForSeconds(0.25f);

            int start = 0;
            int saved = LessonProgressStore.Data.UnfinishedStep(Lesson.id, Lesson.contentVersion);
            if (saved > 0 && saved < Lesson.steps.Count)
            {
                bool? resume = null;
                resumeNote.text = LessonStrings.T("resume_note", saved + 1, Lesson.steps.Count);
                resumeGo.onClick.RemoveAllListeners();
                resumeRestart.onClick.RemoveAllListeners();
                resumeGo.onClick.AddListener(() => resume = true);
                resumeRestart.onClick.AddListener(() => resume = false);
                // The question replaces the download card; the avatars stay around it.
                PrepareCard.SetActive(false);
                resumePopup.SetActive(true);
                while (resume == null) yield return null;
                resumePopup.SetActive(false);
                if (resume == true) start = saved;
                else LessonProgressStore.ClearUnfinished(Lesson.id);
            }

            BuildSegments(Lesson.steps.Count);
            ShowOnly(prepare: false);
            _flow = null;
            _startedAt = Time.realtimeSinceStartup;
            ShowStep(start);
        }

        /// <summary>
        /// A bundled word game: today's session from the child's progress (warm-up, new words,
        /// check, reward). Not resumed mid-way — tomorrow's session is a different one.
        /// </summary>
        private void StartGame()
        {
            var game = GameDef.Load(_launch.Game);
            if (game == null) { ShowFailure(LessonFailure.NotFound); return; }
            Session = SessionPlanner.Plan(game, LearnStore.Data, DateTime.Now, LearnStore.ChildAge, new System.Random());
            _sessionToday = DailyLimit.CountSession(DateTime.Now);
            _limitShown = false;
            var lang = LessonStrings.Lang;
            Package = new LessonPackage
            {
                Lang = lang,
                Lesson = new Lesson
                {
                    id = "game." + game.id, lang = lang, contentVersion = game.contentVersion,
                    topic = "games", title = game.Title(lang), steps = Session.Steps,
                },
            };
            Diagnostics.Analytics.Log("game_session", ("game", game.id), ("warmup", Session.Warmup.Count),
                ("new", Session.Fresh.Count), ("steps", Session.Steps.Count), ("age", LearnStore.ChildAge));
            BuildSegments(Lesson.steps.Count);
            ShowOnly(prepare: false);
            _flow = null;
            _startedAt = Time.realtimeSinceStartup;
            ShowStep(0);
        }

        private void ShowFailure(LessonFailure failure)
        {
            prepareBar.SetActive(false);
            prepareStatus.text = LessonStrings.T(failure switch
            {
                LessonFailure.Network => "fail_network",
                LessonFailure.Locked => "fail_locked",
                _ => "fail_missing",
            });
            // Only a network failure can heal by itself; a locked lesson goes through the paywall (plan section 8):
            // the client thought it open, the server did not (a lapsed subscription, entitlement switched on).
            _lockedFailure = failure == LessonFailure.Locked;
            if (_lockedFailure) SetRetryLabel("offer_go");
            SetShown(prepareRetry, failure == LessonFailure.Network || _lockedFailure);
            Debug.Log($"[Lesson] {_launch?.Id} failed: {failure}");
        }

        private void SetProgress(float p)
        {
            var parent = (RectTransform)prepareBarFill.parent;
            float w = parent.rect.width, h = prepareBarFill.rect.height;
            prepareBarFill.sizeDelta = new Vector2(Mathf.Max(h, w * Mathf.Clamp01(p)), prepareBarFill.sizeDelta.y);
            preparePercent.text = Mathf.RoundToInt(Mathf.Clamp01(p) * 100) + "%";
        }

        private void ShowOnly(bool prepare)
        {
            this.prepare.SetActive(prepare);
            chrome.SetActive(false);
            foreach (var v in Views) v.root.SetActive(false);
        }

        // ─────────────────────────── steps ───────────────────────────

        private void BuildSegments(int count)
        {
            foreach (var s in _segments) if (s != null) Destroy(s.gameObject);
            _segments.Clear();
            // The template's parent is laid out by a HorizontalLayoutGroup.
            for (int i = 0; i < count; i++)
            {
                var seg = Instantiate(segmentTemplate, segments);
                seg.gameObject.SetActive(true);
                seg.name = "Segment" + (i + 1);
                _segments.Add(seg);
            }
        }

        private void PaintSegments()
        {
            for (int i = 0; i < _segments.Count; i++)
                _segments[i].color = i <= _index ? segmentDone : segmentTodo;
        }

        private void ShowStep(int index)
        {
            // The free limit stops the game on its first search, over the scene that was on.
            if (Session != null && !_limitShown && index < Lesson.steps.Count
                && DailyLimit.IsStopStep(Lesson.steps[index]) && LimitReached())
            {
                ShowDailyLimit();
                return;
            }
            EndStep();
            _index = index;
            if (_index >= Lesson.steps.Count) { Finish(); return; }

            var step = Lesson.steps[_index];
            var view = ViewFor(step);
            if (view == null) { Next(); return; }

            // Remembered from the second step on: «Продолжим урок?» next time.
            if (_index > 0 && step is not RewardStep && Session == null)
                LessonProgressStore.SetUnfinished(Lesson.id, _index, Lesson.contentVersion);

            _view = view;
            bool isReward = view == reward;
            chrome.SetActive(!isReward);
            PaintSegments();
            view.root.SetActive(true);
            var group = view.root.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 0f;
                group.DOFade(1f, 0.25f).SetId(TweenId);
            }
            if (isReward) _rewardShown = true;
            Diagnostics.Analytics.Log("lesson_step", ("lesson", Lesson.id), ("step", _index), ("type", step.type ?? ""));
            view.Begin(step);
        }

        private LessonStepView ViewFor(LessonStep step) => step switch
        {
            StoryStep => story,
            RepeatStep => repeat,
            QuizStep => quiz,
            DeedStep => deed,
            TraceStep => trace,
            RewardStep => reward,
            // Word game steps need the game's items.
            PickStep when Session != null => pick,
            FindStep when Game != null => find,
            FactStep when Game != null => fact,
            ListenPickStep when Game != null => listenPick,
            RecallStep when Game != null => recall,
            RevealStep when Game != null => reveal,
            LetterStep when Game != null => letter,
            MealStep when Game != null => meal,
            BodyStep when Game != null => wash,
            WashStep when Game != null => wash,
            HideStep when Game != null => sounds,
            ChorusStep when Game != null => sounds,
            _ => null,
        };

        /// <summary>The current step is done.</summary>
        public void Next()
        {
            if (Lesson == null || _closing) return;
            ShowStep(_index + 1);
        }

        /// <summary>Past the last step. A lesson without a reward step still gets its reward.</summary>
        private void Finish()
        {
            if (_rewardShown) { Close(); return; }
            _index = Lesson.steps.Count;
            _view = reward;
            _rewardShown = true;
            chrome.SetActive(false);
            reward.root.SetActive(true);
            reward.Begin(new RewardStep { type = LessonStepType.Reward, index = -1 });
        }

        public void OnRewardShown()
        {
            if (_launch?.Next != null && !_launch.InstalledOnly)
                LessonCache.PrefetchInBackground(new LessonService(FindAnyObjectByType<ApiClient>()),
                    _launch.Next, Loc.Lang, _launch.Subscribed);
        }

        private void EndStep()
        {
            foreach (var c in _stepRoutines) if (c != null) StopCoroutine(c);
            _stepRoutines.Clear();
            DOTween.Kill(TweenId);
            ClearFx();
            Voice?.Stop();
            if (_view != null)
            {
                _view.End();
                _view.root.SetActive(false);
                _view = null;
            }
            // Pictures of the step just left: a lesson's worth of 2048 px textures would not fit cheap phones.
            _images.Release();
        }

        // ─────────────────────────── leaving ───────────────────────────

        private void Update()
        {
            if (_view == repeat) repeat.Tick();
            if (!IsVisible || !Input.GetKeyDown(KeyCode.Escape)) return;
            // The parental gate answers Back itself.
            var gate = FindAnyObjectByType<ChildGatePopup>();
            if (gate != null && gate.gameObject.activeInHierarchy) return;
            if (softOffer != null && softOffer.activeSelf) HideSoftOffer();
            else if (limit != null && limit.activeSelf) OnLimitNo();
            else if (exitPopup.activeSelf) ShowExit(false);
            else if (prepare.activeSelf || resumePopup.activeSelf || _view == reward) Close();
            else AskExit();
        }

        private void OnApplicationPause(bool pause)
        {
            if (IsVisible) _view?.AppPause(pause);
        }

        private void AskExit() => ShowExit(true);

        private void ShowExit(bool show)
        {
            Paused = show;
            exitPopup.SetActive(show);
            Voice?.Pause(show);
            _view?.Pause(show);
        }

        /// <summary>Leaves the player for the screen it was opened from.</summary>
        public void Close()
        {
            if (_closing) return;
            _closing = true;
            // Left before the reward: where children drop out (step -1 = still downloading).
            if (!_rewardShown && _launch != null)
                Diagnostics.Analytics.Log("lesson_exit", ("lesson", _launch.Id), ("step", Package != null ? _index : -1),
                    ("type", Package != null && _index < Lesson.steps.Count ? Lesson.steps[_index].type ?? "" : "prepare"));
            if (_flow != null) { StopCoroutine(_flow); _flow = null; }
            EndStep();
            var sm = FindAnyObjectByType<ScreenManager>();
            if (sm != null) sm.Show(_returnTo ?? typeof(LibraryScreen));
        }

        private void Cleanup()
        {
            EndStep();
            Paused = false;
            DeedAwarded = false;
            _rewardShown = false;
            _index = 0;
            Package = null;
            Session = null;
            _gameSprites.Clear();
            _praise = -1;
            Voice?.Release();
            _images.Release();
            if (exitPopup != null) exitPopup.SetActive(false);
            if (softOffer != null) softOffer.SetActive(false);
            if (limit != null) limit.SetActive(false);
        }

        // ─────────────────────────── daily limit ───────────────────────────

        private int _sessionToday;
        private bool _limitShown;

        private bool LimitReached()
        {
            bool subscribed = IAP.IAPManager.Instance != null ? IAP.IAPManager.Instance.IsSubscribed : _launch != null && _launch.Subscribed;
            var now = DateTime.Now;
            return DailyLimit.Stops(subscribed, now, DailyLimit.FirstDay(now), _sessionToday, DailyLimit.FreeSessions);
        }

        /// <summary>
        /// «На сегодня бесплатные занятия закончились» over the dimmed scene (plan §2.11): the child
        /// waves from the picture, the parent continues through the gate or leaves for the home.
        /// </summary>
        public void ShowDailyLimit()
        {
            if (limit == null) return;
            _limitShown = true;
            Paused = true;
            Voice?.Pause(true);
            _view?.Pause(true);
            Diagnostics.Analytics.Log("limit_hit", ("game", Game != null ? Game.id : ""), ("step", _index),
                ("session", _sessionToday));

            var kid = Resources.Load<Sprite>("Onboarding/art/kid_" + (TaleText.ChildGender == "female" ? "girl" : "boy"));
            if (kid != null) limitPicture.sprite = kid;
            var left = DailyLimit.UntilTomorrow(DateTime.Now);
            limitTimer.text = LessonStrings.T("limit_timer", left.Hours, left.Minutes);
            var price = IAP.IAPManager.Instance != null ? IAP.IAPManager.Instance.GetLocalizedPrice(IAP.IAPManager.ProductYearly) : null;
            limitPrice.gameObject.SetActive(!string.IsNullOrEmpty(price));
            if (!string.IsNullOrEmpty(price)) limitPrice.text = LessonStrings.T("limit_price", price);

            limit.SetActive(true);
            var group = limit.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 0f;
                group.DOFade(1f, 0.35f).SetId(TweenId);
            }
            limitCard.localScale = Vector3.one * 0.7f;
            limitCard.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetId(TweenId);
        }

        private void OnLimitGo()
        {
            Diagnostics.Analytics.Log("limit_continue");
            ChildGatePopup.Show(() => OpenPaywall("limit"));
        }

        private void OnLimitNo()
        {
            Diagnostics.Analytics.Log("limit_no");
            Close();
        }

        // ─────────────────────────── soft offer ───────────────────────────

        private const string SoftOfferKey = "lessons_soft_offer_shown";

        /// <summary>
        /// The soft subscription offer comes once, on the reward that completes the
        /// second lesson for the first time, and never to a subscriber.
        /// </summary>
        public static bool ShouldOfferSubscription(bool subscribed, bool firstTime, int completedCount, bool shownBefore)
            => !subscribed && firstTime && completedCount >= 2 && !shownBefore;

        /// <summary>Called by the reward: shows the offer after the star has landed, when it is due.</summary>
        public void MaybeOfferSubscription(bool firstTime)
        {
            if (softOffer == null) return;
            bool subscribed = IAP.IAPManager.Instance != null ? IAP.IAPManager.Instance.IsSubscribed : _launch != null && _launch.Subscribed;
            if (!ShouldOfferSubscription(subscribed, firstTime, LessonProgressStore.Data.CompletedCount,
                    PlayerPrefs.GetInt(SoftOfferKey, 0) == 1)) return;
            StepRoutine(SoftOfferRoutine());
        }

        private IEnumerator SoftOfferRoutine()
        {
            float t = 0f;
            while (t < 2.2f) { if (!Paused) t += Time.unscaledDeltaTime; yield return null; }
            PlayerPrefs.SetInt(SoftOfferKey, 1);
            PlayerPrefs.Save();
            Diagnostics.Analytics.Log("lesson_soft_offer_view");
            softOffer.SetActive(true);
            var group = softOffer.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 0f;
                group.DOFade(1f, 0.25f).SetId(TweenId);
            }
            softOfferCard.localScale = Vector3.one * 0.7f;
            softOfferCard.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetId(TweenId);
        }

        private void HideSoftOffer()
        {
            Diagnostics.Analytics.Log("lesson_soft_offer_later");
            softOffer.SetActive(false);
        }

        private void OnSoftOfferGo()
        {
            Diagnostics.Analytics.Log("lesson_soft_offer_tap");
            OpenPaywall("lesson_soft_offer");
        }

        private void OnRetry()
        {
            if (_lockedFailure) OpenPaywall("lesson_locked");
            else StartFlow();
        }

        private void SetRetryLabel(string key)
        {
            var label = prepareRetry.GetComponentInChildren<LessonLabel>(true);
            if (label == null) return;
            label.key = key;
            label.Apply();
        }

        /// <summary>Leaves the lesson for the paywall; closing the paywall returns where the lesson was opened from.</summary>
        private void OpenPaywall(string source)
        {
            var sm = FindAnyObjectByType<ScreenManager>();
            var back = _returnTo;
            Close();
            // The paywall gates purchase and restore behind the parental question itself.
            if (sm != null) UI.Payment.PaymentScreen.Open(sm, back ?? typeof(LibraryScreen), source: source);
        }

        // ─────────────────────────── helpers for the steps ───────────────────────────

        /// <summary>Seconds since the lesson's first step showed.</summary>
        public int SecondsInLesson => Mathf.RoundToInt(Time.realtimeSinceStartup - _startedAt);

        /// <summary>Runs a coroutine that is stopped when the step ends.</summary>
        public Coroutine StepRoutine(IEnumerator routine)
        {
            var c = StartCoroutine(routine);
            _stepRoutines.Add(c);
            return c;
        }

        /// <summary>Lesson text for the screen: name and gender forms resolved, the name optionally coloured.</summary>
        public string Text(string raw, bool highlightName = false)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            if (highlightName && !string.IsNullOrEmpty(TaleText.ChildName))
                raw = raw.Replace("{childName}", "<color=#E0577B>{childName}</color>");
            return TaleText.Resolve(raw);
        }

        public Sprite Picture(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            return Game != null ? GameSprite(key) : _images.Get(Package, key);
        }

        // ─────────────────────────── word games ───────────────────────────

        private readonly Dictionary<string, Sprite> _gameSprites = new();
        private int _praise = -1;
        private Coroutine _saying;

        /// <summary>A sticker or background of the game (Resources/Games/&lt;id&gt;/art/&lt;name&gt;), compressed by the importer.</summary>
        public Sprite GameSprite(string name)
        {
            if (Game == null || string.IsNullOrEmpty(name)) return null;
            if (_gameSprites.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>($"{Game.Folder}/art/{name}");
            if (s == null) Debug.LogWarning($"[Game] no art {Game.Folder}/art/{name}");
            _gameSprites[name] = s;
            return s;
        }

        public GameItem Item(string id) => Game?.Item(id);

        /// <summary>The item's progress key: animals/cow.</summary>
        public string ItemKey(string id) => Game?.Key(id);

        /// <summary>A shared prompt's text in the lesson language.</summary>
        public string Prompt(string key) => GamePrompts.T(key, LessonStrings.Lang);

        /// <summary>A shared prompt, or the game's own wording of it (<see cref="GameDef.prompts"/>).</summary>
        public string PromptClip(string key) => Game != null && Game.HasPrompt(key)
            ? $"{Game.Folder}/voice/{LessonStrings.Lang}/{key}"
            : $"Games/common/voice/{LessonStrings.Lang}/{key}";
        public string ItemClip(string key) => Game == null ? null : $"{Game.Folder}/voice/{LessonStrings.Lang}/{key}";
        /// <summary>The Arabic word itself — one recording for every language.</summary>
        public string ArabicClip(string item) => Game == null ? null : $"{Game.Folder}/voice/ar/{item}";

        /// <summary>The next praise («Машаллах!», «Молодец!»…): never the same twice in a row.</summary>
        public (string text, string clip) NextPraise()
        {
            int n = GameVoice.PraiseCount;
            int next = UnityEngine.Random.Range(0, n);
            if (next == _praise) next = (next + 1) % n;
            _praise = next;
            var key = GameVoice.Praise(next);
            return (Prompt(key), PromptClip(key));
        }

        /// <summary>Plays bundled clips one after another; a new call cuts the previous one.</summary>
        public void Say(params string[] clips)
        {
            if (_saying != null) StopCoroutine(_saying);
            _saying = StepRoutine(SayAndWait(clips));
        }

        /// <summary>Plays bundled clips in turn and waits for the last; a missing clip is skipped.</summary>
        public IEnumerator SayAndWait(params string[] clips)
        {
            foreach (var clip in clips)
            {
                if (string.IsNullOrEmpty(clip)) continue;
                while (Paused) yield return null;
                bool done = false;
                Voice.PlayResource(clip, _ => done = true);
                // Cut off by another clip: the callback never comes, the source stops.
                while (!done && (Voice.IsPlaying || Voice.Paused)) yield return null;
                for (float t = 0; t < 0.12f;) { if (!Paused) t += Time.unscaledDeltaTime; yield return null; }
            }
        }

        /// <summary>Lesson captions or game icons on the shared step screens (<see cref="ShowInMode"/>).</summary>
        private void ApplyMode(bool gameMode)
        {
            foreach (var m in GetComponentsInChildren<ShowInMode>(true)) m.Apply(gameMode);
        }

        /// <summary>A handful of stars bursts out of <paramref name="from"/> and fades: «well done» without a word.</summary>
        public void Burst(RectTransform from, int count = 9, float radius = 260f)
        {
            if (fxLayer == null || fxStar == null || from == null) return;
            var centre = from.TransformPoint(from.rect.center);
            for (int i = 0; i < count; i++)
            {
                var star = Instantiate(fxStar, fxLayer);
                star.gameObject.SetActive(true);
                var rt = (RectTransform)star.transform;
                rt.position = centre;
                var start = rt.anchoredPosition;
                float a = (i + UnityEngine.Random.value * 0.6f) / count * Mathf.PI * 2f;
                var end = start + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * UnityEngine.Random.Range(0.7f, 1.1f);
                rt.localScale = Vector3.one * 0.3f;
                float t = UnityEngine.Random.Range(0.6f, 0.85f);
                var c = star.color; c.a = 1f; star.color = c;
                // Full colour while flying out, a fade only at the very end.
                DOTween.Sequence().SetId(TweenId)
                    .Append(rt.DOAnchorPos(end, t).SetEase(Ease.OutCubic))
                    .Join(rt.DOScale(UnityEngine.Random.Range(0.9f, 1.3f), t * 0.4f).SetEase(Ease.OutBack))
                    .Join(rt.DORotate(new Vector3(0, 0, UnityEngine.Random.Range(-200f, 200f)), t, RotateMode.FastBeyond360))
                    .Insert(t * 0.7f, star.DOFade(0f, t * 0.3f))
                    .OnComplete(() => Destroy(star.gameObject));
            }
        }

        /// <summary>A star pops out of <paramref name="from"/> and flies in an arc to <paramref name="to"/>.</summary>
        public void FlyStar(RectTransform from, RectTransform to, Action arrived = null)
        {
            if (fxLayer == null || fxStar == null || from == null || to == null) { arrived?.Invoke(); return; }
            var star = Instantiate(fxStar, fxLayer);
            star.gameObject.SetActive(true);
            var c = star.color; c.a = 1f; star.color = c;
            var rt = (RectTransform)star.transform;
            rt.position = to.TransformPoint(to.rect.center);
            var end = rt.anchoredPosition;
            rt.position = from.TransformPoint(from.rect.center);
            rt.localScale = Vector3.zero;
            DOTween.Sequence().SetId(TweenId)
                .Append(rt.DOScale(1.2f, 0.2f).SetEase(Ease.OutBack))
                .Append(rt.DOJumpAnchorPos(end, 220f, 1, 0.6f).SetEase(Ease.InSine))
                .Join(rt.DOScale(0.6f, 0.6f))
                .Join(rt.DORotate(new Vector3(0, 0, -360), 0.6f, RotateMode.FastBeyond360))
                .OnComplete(() => { Destroy(star.gameObject); arrived?.Invoke(); });
        }

        /// <summary>The hand slides to <paramref name="target"/> and taps it twice, then fades.</summary>
        public void PointAt(RectTransform target)
        {
            if (hand == null || target == null) return;
            DOTween.Kill(hand);
            var img = hand.GetComponent<Image>();
            hand.gameObject.SetActive(true);
            var aim = target.TransformPoint(target.rect.center);
            hand.position = aim;
            var at = hand.anchoredPosition;
            hand.anchoredPosition = at + new Vector2(220f, -220f);
            hand.localScale = Vector3.one;
            if (img != null) { var c = img.color; c.a = 0f; img.color = c; }
            var seq = DOTween.Sequence().SetId(TweenId).SetTarget(hand);
            if (img != null) seq.Append(img.DOFade(1f, 0.2f));
            seq.Join(hand.DOAnchorPos(at, 0.6f).SetEase(Ease.OutCubic))
               .Append(hand.DOScale(0.82f, 0.15f)).Append(hand.DOScale(1f, 0.15f))
               .Append(hand.DOScale(0.82f, 0.15f)).Append(hand.DOScale(1f, 0.15f))
               .AppendInterval(0.3f);
            if (img != null) seq.Append(img.DOFade(0f, 0.3f));
            seq.OnComplete(() => hand.gameObject.SetActive(false));
        }

        private void ClearFx()
        {
            if (hand != null) { DOTween.Kill(hand); hand.gameObject.SetActive(false); }
            if (fxLayer == null) return;
            for (int i = fxLayer.childCount - 1; i >= 0; i--)
            {
                var c = fxLayer.GetChild(i);
                if (fxStar == null || c != fxStar.transform) Destroy(c.gameObject);
            }
        }

        /// <summary>Waits <paramref name="seconds"/> of unpaused time, then goes to the next step.</summary>
        public IEnumerator NextAfter(float seconds)
        {
            for (float t = 0; t < seconds;) { if (!Paused) t += Time.unscaledDeltaTime; yield return null; }
            Next();
        }

        /// <summary>Waits <paramref name="seconds"/> of unpaused time.</summary>
        public IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds;) { if (!Paused) t += Time.unscaledDeltaTime; yield return null; }
        }

        public void SetPicture(Image image, AspectRatioFitter fit, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
            if (sprite != null && fit != null) fit.aspectRatio = sprite.rect.width / sprite.rect.height;
        }

        /// <summary>Plays a text's narration if it has one (tap to repeat).</summary>
        public void Speak(string key) => Voice.PlayFile(Package?.NarrationPath(key));

        /// <summary>Plays a narration and waits for its end; no narration — no wait.</summary>
        public IEnumerator SpeakAndWait(string key)
        {
            // A new clip would un-pause the voice under the exit question: start once it's closed.
            while (Paused) yield return null;
            var path = Package?.NarrationPath(key);
            if (path == null) yield break;
            bool done = false;
            Voice.PlayFile(path, _ => done = true);
            while (!done) yield return null;
        }

        /// <summary>
        /// Narrates a text, then shows <paramref name="button"/>: after the narration ends,
        /// or after 5 s when there is no narration (spec §8, offline or failed synthesis).
        /// </summary>
        public void NarrateThenShow(string key, Button button)
        {
            SetShown(button, false);
            StepRoutine(NarrateThenShowRoutine(key, button));
        }

        private IEnumerator NarrateThenShowRoutine(string key, Button button)
        {
            float waited = 0f;
            var path = Package?.NarrationPath(key);
            bool played = false, done = path == null;
            if (path != null) Voice.PlayFile(path, ok => { played = ok; done = true; });
            while (!done) { if (!Paused) waited += Time.unscaledDeltaTime; yield return null; }
            if (!played)
                while (waited < 5f) { if (!Paused) waited += Time.unscaledDeltaTime; yield return null; }
            PopIn(button);
        }

        public void ShowAfter(Button button, float seconds)
        {
            SetShown(button, false);
            StepRoutine(ShowAfterRoutine(button, seconds));
        }

        private IEnumerator ShowAfterRoutine(Button button, float seconds)
        {
            float t = 0f;
            while (t < seconds) { if (!Paused) t += Time.unscaledDeltaTime; yield return null; }
            PopIn(button);
        }

        public void PopIn(Button button)
        {
            var holder = Holder(button);
            if (holder.activeSelf) return;
            holder.SetActive(true);
            var t = holder.transform;
            t.localScale = Vector3.one * 0.6f;
            t.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetId(TweenId);
        }

        /// <summary>
        /// A raised button is three siblings — shadow, darker base, face — inside a holder
        /// named "…Holder" (LessonPlayerBuilder). Showing or hiding it means the holder.
        /// </summary>
        private GameObject PrepareCard => prepareCard != null ? prepareCard : prepareTitle.transform.parent.gameObject;

        public static GameObject Holder(Button button)
        {
            var parent = button.transform.parent;
            return parent != null && parent.name.EndsWith("Holder") ? parent.gameObject : button.gameObject;
        }

        public static void SetShown(Button button, bool shown) => Holder(button).SetActive(shown);
    }
}
