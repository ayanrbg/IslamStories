using System;
using System.Linq;
using FairyTales.Lessons.Learn;
using FairyTales.Lessons.Play;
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
    /// progress on the left (stars, days in a row, leaves, phrases learned, and each of the six phrases on its
    /// rung — the parent marks «said it at home», the 4th rung of §2.15), settings on
    /// the right (name and language, the hero, reminders, music, subscription, the family gift,
    /// the onboarding again, delete photos). Several are placeholders that open what exists.
    /// Built by ParentsScreenBuilder.
    /// </summary>
    public class ParentsScreen : BaseScreen
    {
        public Button back;
        public TMP_Text title;
        public TMP_Text stars, streak, leaves, words;
        /// <summary>The phrases' rows (one per phrase of Resources/Play/phrases.json), cloned from the template.</summary>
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
            words.text = LearnStore.Data.LearnedCount("phrase").ToString();
            PaintPhrases();

            var name = TaleText.ChildName;
            profileValue.text = (string.IsNullOrWhiteSpace(name) ? "" : name + " · ") + Loc.Lang.ToUpperInvariant();
            bool remind = PlayerPrefs.GetInt("nooria_onb_reminders_on", 0) == 1;
            remindersValue.text = remind ? PlayerPrefs.GetString("nooria_onb_remind_time", "19:00") : LessonStrings.T("parents_off");
            bool subscribed = IAP.IAPManager.Instance != null && IAP.IAPManager.Instance.IsSubscribed;
            subscriptionValue.text = LessonStrings.T(subscribed ? "parents_sub_on" : "parents_sub_off");
            photosValue.text = "";
            PaintMusic();
        }

        /// <summary>
        /// A row per phrase: its picture, name and when we say it, and how far it is: ahead → heard in the games →
        /// says it at home. The games only let the child hear it (no microphone); once heard, the row asks «said it
        /// at home?» and the parent's tap marks it learned — the phrase lives outside the screen.
        /// </summary>
        private void PaintPhrases()
        {
            for (int i = gameRows.childCount - 1; i >= 0; i--)
            {
                var c = gameRows.GetChild(i);
                if (c != gameRowTemplate) Destroy(c.gameObject);
            }
            var lang = LessonStrings.Lang;
            float y = 0, h = gameRowTemplate.sizeDelta.y + 8f;
            foreach (var (id, entry) in PhraseBook.All)
            {
                var row = Instantiate(gameRowTemplate, gameRows);
                row.name = "Phrase " + id;
                row.gameObject.SetActive(true);
                row.anchoredPosition = gameRowTemplate.anchoredPosition - new Vector2(0, y);
                y += h;
                var key = PhraseBook.Key(id);
                int level = Mathf.Clamp(LearnStore.Data.Level(key), 0, 4);
                // Older progress may hold the rungs of the old microphone ladder (2, 3): they count as heard.
                int shown = level >= 4 ? 4 : level > 0 ? 1 : 0;
                var pic = row.Find("Picture")?.GetComponent<Image>();
                if (pic != null)
                {
                    pic.sprite = string.IsNullOrEmpty(entry.picture) ? null : Resources.Load<Sprite>(entry.picture);
                    pic.enabled = pic.sprite != null;
                    // Not met yet: pale, like a sticker still to collect.
                    pic.color = level > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                }
                row.Find("Name").GetComponent<TMP_Text>().text = entry.Name(lang);
                var when = row.Find("When")?.GetComponent<TMP_Text>();
                if (when != null) when.text = entry.When(lang);
                var count = row.Find("Count").GetComponent<TMP_Text>();
                count.text = LessonStrings.T("parents_ph_" + shown);
                count.color = shown == 1 ? new Color(0.88f, 0.34f, 0.48f) : shown == 4 ? new Color(0.25f, 0.6f, 0.4f) : new Color(0.45f, 0.42f, 0.58f);
                // The bar: heard — half, pale; said at home — full.
                ((RectTransform)row.Find("Bar/Met")).anchorMax = new Vector2(shown == 0 ? 0f : shown == 1 ? 0.5f : 1f, 1);
                ((RectTransform)row.Find("Bar/Fill")).anchorMax = new Vector2(shown == 4 ? 1f : 0f, 1);
                if (shown == 1)
                {
                    var b = row.gameObject.AddComponent<Button>();
                    b.targetGraphic = row.GetComponentInChildren<Image>();
                    b.onClick.AddListener(() => SaidAtHome(id));
                }
            }
        }

        private void SaidAtHome(string id)
        {
            LearnStore.Answer(PhraseBook.Key(id), LearnCheck.Apply, true);
            Diagnostics.Analytics.Log("phrase_home", ("phrase", id));
            words.text = LearnStore.Data.LearnedCount("phrase").ToString();
            PaintPhrases();
            var row = gameRows.Find("Phrase " + id);
            if (row != null) DG.Tweening.ShortcutExtensions.DOPunchScale(row, Vector3.one * 0.06f, 0.4f, 6);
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
