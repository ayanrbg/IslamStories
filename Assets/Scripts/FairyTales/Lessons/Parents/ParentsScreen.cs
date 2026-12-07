using System;
using System.Linq;
using FairyTales.Lessons.Learn;
using FairyTales.UI.Core;
using FairyTales.UI.Onboarding;
using FairyTales.UI.Payment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons
{
    /// <summary>
    /// «Для родителей» (plan §2.2, design 19_Parents), behind the parental gate: the child's
    /// progress on the left (stars, days in a row, leaves, words learned, each game), settings on
    /// the right (name and language, the hero, reminders, music, subscription, the family gift,
    /// the onboarding again, delete photos). Several are placeholders that open what exists.
    /// Built by ParentsScreenBuilder.
    /// </summary>
    public class ParentsScreen : BaseScreen
    {
        public static readonly string[] GameIds = { "animals", "letters", "dastarkhan", "tahara", "aswat" };

        public Button back;
        public TMP_Text title;
        public TMP_Text stars, streak, leaves, words;
        public RectTransform gameRows;
        public RectTransform gameRowTemplate;

        [Header("Settings")]
        public Button profile;
        public TMP_Text profileValue;
        public Button hero;
        public Button reminders;
        public TMP_Text remindersValue;
        public Button music;
        public Image musicToggle;
        public RectTransform musicKnob;
        public Button subscription;
        public TMP_Text subscriptionValue;
        public Button gift;
        public Button report;
        public Button again;
        public Button photos;
        public TMP_Text photosValue;

        public Color toggleOn = new(0.247f, 0.714f, 0.451f);
        public Color toggleOff = new(0.8f, 0.78f, 0.88f);

        private bool _bound;
        private bool _confirmPhotos;

        private void BindOnce()
        {
            if (_bound) return;
            _bound = true;
            back.onClick.AddListener(() => Screens.ShowHome());
            profile.onClick.AddListener(() => OnboardingFlowScreen.BeginProfile(typeof(ParentsScreen)));
            hero.onClick.AddListener(() => AvatarScreen.Open(AvatarPerson.Child));
            reminders.onClick.AddListener(() => OnboardingFlowScreen.Begin(false, "reminders", single: true, returnTo: typeof(ParentsScreen)));
            music.onClick.AddListener(ToggleMusic);
            subscription.onClick.AddListener(() => PaymentScreen.Open(Screens, typeof(ParentsScreen), source: "parents"));
            gift.onClick.AddListener(() =>
            {
                Diagnostics.Analytics.Log("parents_gift_tap");
                OnboardingFlowScreen.Begin(false, "gift", returnTo: typeof(ParentsScreen));
            });
            report.onClick.AddListener(() => OnboardingFlowScreen.Begin(false, "report", returnTo: typeof(ParentsScreen)));
            again.onClick.AddListener(() => OnboardingFlowScreen.Begin(false));
            photos.onClick.AddListener(DeletePhotos);
            gameRowTemplate.gameObject.SetActive(false);
        }

        private ScreenManager Screens => FindAnyObjectByType<ScreenManager>();

        protected override void OnPrepare()
        {
            BindOnce();
            foreach (var label in GetComponentsInChildren<LessonLabel>(true)) label.Apply();
            _confirmPhotos = false;
            Paint();
        }

        /// <summary>The family gift comes once, here in the parents' zone, after two refusals or from the third day.</summary>
        protected override void OnShown()
        {
            if (FamilyGift.DueNow()) OnboardingFlowScreen.Begin(false, "gift", returnTo: typeof(ParentsScreen));
        }

        private void Paint()
        {
            title.text = LessonStrings.T("parents_title");
            var lessons = LessonProgressStore.Data;
            stars.text = lessons.stars.ToString();
            streak.text = LessonProgressStore.StreakDays.ToString();
            leaves.text = lessons.LeafCount.ToString();
            words.text = GameIds.Sum(g => LearnStore.Data.LearnedCount(g)).ToString();

            for (int i = gameRows.childCount - 1; i >= 0; i--)
            {
                var c = gameRows.GetChild(i);
                if (c != gameRowTemplate) Destroy(c.gameObject);
            }
            var lang = LessonStrings.Lang;
            float y = 0, h = gameRowTemplate.sizeDelta.y + 14f;
            foreach (var id in GameIds)
            {
                var game = GameDef.Load(id);
                if (game == null) continue;
                var row = Instantiate(gameRowTemplate, gameRows);
                row.gameObject.SetActive(true);
                row.anchoredPosition = gameRowTemplate.anchoredPosition - new Vector2(0, y);
                y += h;
                int total = game.items.Count, learned = LearnStore.Data.LearnedCount(id);
                int met = game.items.Count(item => LearnStore.Data.Get(LearnProgress.Key(id, item.id)) != null);
                row.Find("Name").GetComponent<TMP_Text>().text = game.Title(lang);
                row.Find("Count").GetComponent<TMP_Text>().text = LessonStrings.T("parents_learned", learned, total);
                // The bar: met words pale, learned ones full.
                ((RectTransform)row.Find("Bar/Met")).anchorMax = new Vector2(total > 0 ? (float)met / total : 0, 1);
                ((RectTransform)row.Find("Bar/Fill")).anchorMax = new Vector2(total > 0 ? (float)learned / total : 0, 1);
            }

            var name = TaleText.ChildName;
            profileValue.text = (string.IsNullOrWhiteSpace(name) ? "" : name + " · ") + Loc.Lang.ToUpperInvariant();
            bool remind = PlayerPrefs.GetInt("nooria_onb_reminders_on", 0) == 1;
            remindersValue.text = remind ? PlayerPrefs.GetString("nooria_onb_remind_time", "19:00") : LessonStrings.T("parents_off");
            bool subscribed = IAP.IAPManager.Instance != null && IAP.IAPManager.Instance.IsSubscribed;
            subscriptionValue.text = LessonStrings.T(subscribed ? "parents_sub_on" : "parents_sub_off");
            photosValue.text = "";
            PaintMusic();
        }

        private void ToggleMusic()
        {
            var m = Audio.BackgroundMusicManager.Instance;
            if (m == null) return;
            m.SetMuted(!m.IsMuted);
            PaintMusic();
        }

        private void PaintMusic()
        {
            var m = Audio.BackgroundMusicManager.Instance;
            bool on = m == null || !m.IsMuted;
            musicToggle.color = on ? toggleOn : toggleOff;
            float x = Mathf.Abs(musicKnob.anchoredPosition.x);
            musicKnob.anchoredPosition = new Vector2(on ? x : -x, musicKnob.anchoredPosition.y);
        }

        /// <summary>Two taps: the first asks, the second deletes the child's and mum's photos.</summary>
        private void DeletePhotos()
        {
            if (!_confirmPhotos)
            {
                _confirmPhotos = true;
                photosValue.text = LessonStrings.T("parents_photos_confirm");
                return;
            }
            _confirmPhotos = false;
            foreach (AvatarPerson p in Enum.GetValues(typeof(AvatarPerson))) AvatarStore.Reset(p);
            Diagnostics.Analytics.Log("parents_photos_deleted");
            photosValue.text = LessonStrings.T("parents_photos_done");
        }
    }
}
