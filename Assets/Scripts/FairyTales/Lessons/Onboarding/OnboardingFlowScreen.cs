using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using FairyTales.Api;
using FairyTales.Cache;
using FairyTales.Diagnostics;
using FairyTales.Lessons.Learn;
using FairyTales.Lessons.Play;
using FairyTales.UI.Core;
using FairyTales.UI.Library;
using FairyTales.UI.Payment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace FairyTales.Lessons
{
    /// <summary>
    /// The new horizontal onboarding (plan §2.10), Speech Blubs style: one centred column — the
    /// question and big buttons, no scene pictures. One screen runs every page of <see cref="OnboardingPages"/>; chips,
    /// picture tiles, rows and price cards are cloned from templates per page. The first launch
    /// opens straight on it (<see cref="ScreenManager.FirstRun"/>): the language, the name and
    /// gender, … the paywall, then the lessons home; the old tale app's screens are not shown.
    /// Built by OnboardingFlowBuilder.
    /// </summary>
    public class OnboardingFlowScreen : BaseScreen
    {
        public const string DoneKey = "nooria_onboarding_done";
        private const string AnswerKey = "nooria_onb_";

        public Button back;

        [Header("Question")]
        public CanvasGroup content;
        public RectTransform progressFill;
        public TMP_Text kicker;
        public TMP_Text title;
        public TMP_Text text;
        public RectTransform area;
        public Button primary;
        public TMP_Text primaryLabel;
        public Button secondary;
        public TMP_Text secondaryLabel;

        [Header("Templates")]
        public Button chipTemplate;
        public Button tileTemplate;
        public RectTransform rowTemplate;
        public Button priceTemplate;
        public TMP_InputField nameTemplate;
        public TMP_Text groupLabelTemplate;
        public RectTransform barTemplate;
        public Sprite checkIcon;
        public Sprite starIcon;

        public Color chipOn = new(0.878f, 0.341f, 0.482f);
        public Color chipOff = Color.white;
        public Color chipTextOn = Color.white;
        public Color chipTextOff = new(0.176f, 0.137f, 0.322f);

        private List<OnboardingPage> _pages;
        private int _index;
        private bool _firstRun;
        private bool _bound;
        private bool _busy;
        private bool _heroOpened;
        private bool _single;
        /// <summary>Only the name and language pages, from «Для родителей».</summary>
        private bool _partial;
        private bool _profileChanged;
        private TMP_InputField _nameField;
        private string _gender;
        private readonly List<(Button button, string id)> _genderTiles = new();
        private Type _returnTo;
        private string _price = "yearly";
        private readonly List<GameObject> _spawned = new();
        private readonly Dictionary<string, List<string>> _answers = new();
        private readonly Dictionary<string, List<(Button button, string id)>> _chips = new();

        public string PageId => _pages != null && _index < _pages.Count ? _pages[_index].id : null;

        // ─────────────────────────── opening ───────────────────────────

        /// <summary>
        /// Opens the onboarding at its first page (or at <paramref name="page"/>, for the demo).
        /// On the first run it ends at the tale formats intro, otherwise at the home.
        /// </summary>
        /// <param name="single">Only that page (a setting from «Для родителей»), then back to <paramref name="returnTo"/>.</param>
        public static bool Begin(bool firstRun, string page = null, bool single = false, Type returnTo = null)
        {
            var sm = FindAnyObjectByType<ScreenManager>();
            var screen = sm != null ? sm.Get<OnboardingFlowScreen>() : null;
            if (screen == null) return false;
            screen.Setup(firstRun, page, single, returnTo);
            // Already on screen (the demo jumping between pages): showing it again does nothing.
            if (sm.Current == screen && screen.IsVisible) screen.Render();
            else sm.Show<OnboardingFlowScreen>();
            return true;
        }

        /// <summary>The name and the language (from «Для родителей»), then back to <paramref name="returnTo"/>.</summary>
        public static bool BeginProfile(Type returnTo)
        {
            if (!Begin(false, OnboardingPages.ProfilePages[0], returnTo: returnTo)) return false;
            var screen = FindAnyObjectByType<ScreenManager>().Get<OnboardingFlowScreen>();
            screen._pages = OnboardingPages.All().FindAll(p => Array.IndexOf(OnboardingPages.ProfilePages, p.id) >= 0);
            screen._index = 0;
            screen._partial = true;
            screen.LoadAnswers();
            screen.Render();
            return true;
        }

        private void Awake()
        {
            // The first launch opens here, before ScreenManager picks its first screen.
            ScreenManager.FirstRun = () =>
            {
                // The device language when it has lessons, English otherwise; the first page lets the parent change it.
                if (!PlayerPrefs.HasKey("ft_lang"))
                {
                    var device = Loc.DetectSystemLang();
                    PlayerPrefs.SetString("ft_lang", LessonLang.ContentLang(device) != null ? device : "en-US");
                }
                Setup(true, null, false, null);
                return this;
            };
        }

        private void Setup(bool firstRun, string page, bool single, Type returnTo)
        {
            var screen = this;
            screen._firstRun = firstRun;
            screen._partial = false;
            screen._profileChanged = false;
            screen._pages = OnboardingPages.All();
            // The gift and the report live outside the onboarding: they open on their own.
            var extra = OnboardingPages.Extra().Find(p => p.id == page);
            if (extra != null)
            {
                screen._pages = new List<OnboardingPage> { extra };
                single = true;
            }
            screen._index = Mathf.Max(0, screen._pages.FindIndex(p => p.id == page));
            screen._heroOpened = false;
            screen._single = single;
            screen._returnTo = returnTo;
            screen.LoadAnswers();
        }

        private void BindOnce()
        {
            if (_bound) return;
            _bound = true;
            back.onClick.AddListener(Back);
            primary.onClick.AddListener(OnPrimary);
            secondary.onClick.AddListener(OnSecondary);
            foreach (var t in new Component[] { chipTemplate, tileTemplate, rowTemplate, priceTemplate, groupLabelTemplate, barTemplate, nameTemplate })
                t.gameObject.SetActive(false);
        }

        protected override void OnPrepare()
        {
            BindOnce();
            if (_pages == null)
            {
                _pages = OnboardingPages.All();
                LoadAnswers();
            }
            // Back from the hero or the paywall: the same page, its buttons brought up to date.
            Render();
        }

        protected override void OnShown()
        {
            if ((PageId == "paywall" || PageId == "gift") && IAP.IAPManager.Instance != null && IAP.IAPManager.Instance.IsSubscribed) Finish();
        }

        protected override void OnHidden()
        {
            DOTween.Kill(this);
            if (_voice != null) _voice.Stop();
        }

        // ─────────────────────────── pages ───────────────────────────

        private OnboardingPage Page => _pages[_index];

        private void Render()
        {
            StopAllCoroutines();
            DOTween.Kill(this);
            if (_voice != null) _voice.Stop();
            _busy = false;
            _shift = 0f;
            foreach (var go in _spawned) if (go != null) Destroy(go);
            _spawned.Clear();
            _chips.Clear();
            _genderTiles.Clear();
            _nameField = null;

            var p = Page;
            Analytics.Log("onboarding_step", ("step_index", 2 + _index), ("step_name", p.id));

            progressFill.parent.gameObject.SetActive(!_single);
            progressFill.anchorMax = new Vector2((_index + 1f) / _pages.Count, 1f);
            back.transform.parent.gameObject.SetActive(_index > 0 || _single || _partial);

            kicker.gameObject.SetActive(!p.kicker.Empty);
            kicker.text = p.kicker.ToString();
            title.text = p.title.ToString();
            text.text = p.text.ToString();
            text.gameObject.SetActive(!p.text.Empty);

            SetButton(primary, primaryLabel, p.primary);
            SetButton(secondary, secondaryLabel, p.secondary);
            // The hero was offered here: the home does not ask «Сделаем тебя героем!» again right after.
            if (p.kind == OnboardingKind.Hero) PlayerPrefs.SetInt(LessonHomeScreen.AvatarOfferKey, 1);
            if (p.kind == OnboardingKind.Hero && _heroOpened)
            {
                SetButton(primary, primaryLabel, OnboardingPages.HeroDone);
                secondary.transform.parent.gameObject.SetActive(false);
            }
            // One button in the middle; two side by side around it.
            bool two = secondary.transform.parent.gameObject.activeSelf;
            Shift(primary, two ? -200f : 0f);
            Shift(secondary, 230f);

            // Title, text, then the page's own part, stacked from the top of the column.
            // Below the progress bar (and the kicker, when there is one).
            float y = kicker.gameObject.activeSelf ? Top + 62f : Top;
            y = Stack(title, y) + 14f;
            if (text.gameObject.activeSelf) y = Stack(text, y) + 10f;
            float top = y + 26f;

            switch (p.kind)
            {
                case OnboardingKind.Choice:
                case OnboardingKind.Reminders:
                    BuildGroups(p, top);
                    break;
                case OnboardingKind.Check:
                    BuildTiles(p, top);
                    break;
                case OnboardingKind.Planning:
                    StartCoroutine(Planning(top));
                    break;
                case OnboardingKind.Plan:
                    BuildPlan(top);
                    break;
                case OnboardingKind.Paywall:
                    BuildPaywall(top);
                    break;
                case OnboardingKind.Gift:
                    BuildGift(top);
                    break;
                case OnboardingKind.Report:
                    BuildReport(top);
                    break;
                case OnboardingKind.Child:
                    BuildChild(top);
                    break;
            }
            Centre(p, y);

            content.alpha = 0f;
            content.DOFade(1f, 0.25f).SetId(this);
            var crt = (RectTransform)content.transform;
            crt.anchoredPosition = new Vector2(0f, crt.anchoredPosition.y - 30f);
            crt.DOAnchorPosY(crt.anchoredPosition.y + 30f, 0.3f).SetEase(Ease.OutCubic).SetId(this);
        }

        private static void Shift(Button b, float x)
        {
            var holder = (RectTransform)b.transform.parent;
            holder.anchoredPosition = new Vector2(x, holder.anchoredPosition.y);
        }

        private static void SetButton(Button b, TMP_Text label, Tr t)
        {
            // The raised button lives in a holder with its shadow and base.
            b.transform.parent.gameObject.SetActive(!t.Empty);
            label.text = t.ToString();
        }

        /// <summary>Puts a wrapping text at <paramref name="y"/> (from the column's top) at its own height; returns its bottom.</summary>
        private float Stack(TMP_Text t, float y)
        {
            var rt = t.rectTransform;
            float h = t.GetPreferredValues(t.text, rt.rect.width, 0).y;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -y);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
            return y + h;
        }

        /// <summary>Where the title starts, under the progress bar.</summary>
        private const float Top = 64f;

        /// <summary>How far the page's block was moved down to sit in the middle (later rows follow it).</summary>
        private float _shift;
        private float _kickerY = float.NaN;

        /// <summary>
        /// Moves the page — kicker, title, text and what the page built — down to the middle of the
        /// space between the progress bar and the buttons, like Speech Blubs' centred questions.
        /// </summary>
        private void Centre(OnboardingPage p, float textBottom)
        {
            float bottom = textBottom;
            foreach (var go in _spawned)
            {
                var rt = (RectTransform)go.transform;
                float top = -rt.anchoredPosition.y - rt.sizeDelta.y * (1 - rt.pivot.y);
                bottom = Mathf.Max(bottom, top + rt.sizeDelta.y);
            }
            // The planning rows come in one by one: count them in from the start.
            if (p.kind == OnboardingKind.Planning) bottom = Mathf.Max(bottom, textBottom + 26f + 70f + 4 * 96f);

            float limit = area.rect.height - 30f;
            foreach (var b in new[] { primary, secondary })
            {
                var holder = (RectTransform)b.transform.parent;
                if (holder.gameObject.activeSelf)
                    limit = Mathf.Min(limit, area.rect.height / 2 - holder.anchoredPosition.y - holder.sizeDelta.y / 2);
            }
            float start = Top + 6f;
            _shift = Mathf.Max(0f, (limit - start - (bottom - start)) / 2f);

            if (float.IsNaN(_kickerY)) _kickerY = kicker.rectTransform.anchoredPosition.y;
            kicker.rectTransform.anchoredPosition = new Vector2(kicker.rectTransform.anchoredPosition.x, _kickerY - _shift);
            foreach (var t in new[] { title.rectTransform, text.rectTransform })
                t.anchoredPosition -= new Vector2(0, _shift);
            foreach (var go in _spawned)
                ((RectTransform)go.transform).anchoredPosition -= new Vector2(0, _shift);
        }

        private T Spawn<T>(T template, float x, float y) where T : Component
        {
            var c = Instantiate(template, area);
            c.gameObject.SetActive(true);
            Put((RectTransform)c.transform, x, y + _shift);
            _spawned.Add(c.gameObject);
            return c;
        }

        /// <summary>Places by the top-left corner, in design units from the area's top-left, whatever the pivot.</summary>
        private static void Put(RectTransform rt, float x, float y)
        {
            var s = rt.sizeDelta;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x + s.x * rt.pivot.x, -(y + s.y * (1 - rt.pivot.y)));
        }

        // ─────────────────────────── chips ───────────────────────────

        private void BuildGroups(OnboardingPage p, float y)
        {
            float width = area.rect.width;
            foreach (var g in p.groups)
            {
                if (!g.label.Empty)
                {
                    var label = Spawn(groupLabelTemplate, (width - groupLabelTemplate.rectTransform.sizeDelta.x) / 2, y);
                    label.text = g.label.ToString();
                    y += 56f;
                }
                if (!_answers.ContainsKey(g.id)) _answers[g.id] = g.defaults.ToList();
                // The language page shows the language the app is in now.
                if (g.id == OnboardingPages.LangGroup) _answers[g.id] = new List<string> { LessonStrings.Lang };
                var list = new List<(Button, string)>();
                _chips[g.id] = list;
                float x = 0, h = ((RectTransform)chipTemplate.transform).sizeDelta.y, gap = 18f;
                var line = new List<RectTransform>();
                // Each full line moves to the middle of the column.
                void Centre()
                {
                    float used = x - gap, shift = (width - used) / 2;
                    foreach (var r in line) r.anchoredPosition += new Vector2(shift, 0);
                    line.Clear();
                }
                foreach (var o in g.options)
                {
                    var chip = Spawn(chipTemplate, 0, y);
                    var label = chip.GetComponentInChildren<TMP_Text>();
                    label.text = o.text.ToString();
                    float w = Mathf.Max(h * 1.25f, label.GetPreferredValues(label.text).x + 64f);
                    if (x > 0 && x + w > width) { Centre(); x = 0; y += h + gap; }
                    var rt = (RectTransform)chip.transform;
                    rt.sizeDelta = new Vector2(w, h);
                    Put(rt, x, y);
                    line.Add(rt);
                    x += w + gap;
                    var group = g;
                    var option = o;
                    chip.onClick.AddListener(() => OnChip(group, option.id, chip));
                    list.Add((chip, o.id));
                }
                Centre();
                y += h + 40f;
                PaintChips(g.id);
            }
        }

        private void OnChip(OnboardingGroup g, string id, Button chip)
        {
            if (_busy) return;
            var picked = _answers[g.id];
            if (g.multi)
            {
                if (picked.Contains(id)) picked.Remove(id);
                else if (picked.Count < g.max) picked.Add(id);
                else { chip.transform.DOShakePosition(0.3f, new Vector3(10, 0, 0), 20).SetId(this); return; }
            }
            else
            {
                picked.Clear();
                picked.Add(id);
            }
            PaintChips(g.id);
            if (g.id == OnboardingPages.LangGroup) SetLanguage(id);
            chip.transform.DOKill();
            chip.transform.localScale = Vector3.one;
            chip.transform.DOPunchScale(Vector3.one * 0.08f, 0.25f, 6).SetId(this);
            if (Page.auto)
            {
                _busy = true;
                DOVirtual.DelayedCall(0.45f, Next).SetId(this);
            }
        }

        private void PaintChips(string group)
        {
            var picked = _answers[group];
            foreach (var (b, id) in _chips[group])
            {
                bool on = picked.Contains(id);
                ((Image)b.targetGraphic).color = on ? chipOn : chipOff;
                b.GetComponentInChildren<TMP_Text>().color = on ? chipTextOn : chipTextOff;
            }
        }

        // ─────────────────────────── language, name and gender ───────────────────────────

        /// <summary>Switches the app to a lesson language («en» keeps a British English the app was already in).</summary>
        private void SetLanguage(string content)
        {
            string app = content == "en" ? (Loc.Lang == "en-GB" ? "en-GB" : "en-US") : content;
            if (app == Loc.Lang) return;
            Loc.Lang = app;
            _profileChanged = true;
            // This page's own words follow at once.
            title.text = Page.title.ToString();
        }

        private void BuildChild(float y)
        {
            float width = area.rect.width;
            var fieldSize = ((RectTransform)nameTemplate.transform).sizeDelta;
            _nameField = Spawn(nameTemplate, (width - fieldSize.x) / 2, y);
            _nameField.text = UserProfile.ChildName;
            if (_nameField.placeholder is TMP_Text hint) hint.text = OnboardingPages.NameHint.ToString();
            _gender = string.IsNullOrEmpty(UserProfile.ChildName) ? null : UserProfile.ChildGender;

            // A boy and a girl: the default drawn heroes' busts (the pictures say it, no words).
            var art = AvatarArt.Instance;
            AvatarArt.Head boy = null, girl = null;
            if (art != null)
                foreach (var h in art.kidHeads)
                {
                    if (boy == null && h.boy) boy = h;
                    if (girl == null && h.hijab && !h.boy) girl = h;
                }
            float size = ((RectTransform)tileTemplate.transform).sizeDelta.x * 0.8f, gap = 60f;
            float x0 = (width - (2 * size + gap)) / 2;
            float ty = y + fieldSize.y + 40f;
            int i = 0;
            foreach (var (id, head) in new[] { ("male", boy), ("female", girl) })
            {
                var tile = Spawn(tileTemplate, x0 + i * (size + gap), ty);
                var rt = (RectTransform)tile.transform;
                rt.localScale = Vector3.one * 0.8f;
                Put(rt, x0 + i * (size + gap) - size * 0.125f, ty - size * 0.125f + _shift);
                var img = tile.transform.Find("Face/Picture").GetComponent<Image>();
                img.sprite = head?.sprite;
                img.preserveAspect = true;
                string gid = id;
                tile.onClick.AddListener(() =>
                {
                    _gender = gid;
                    PaintGender();
                    tile.transform.DOKill();
                    tile.transform.localScale = Vector3.one * 0.8f;
                    tile.transform.DOPunchScale(Vector3.one * 0.08f, 0.25f, 6).SetId(this);
                });
                _genderTiles.Add((tile, id));
                i++;
            }
            PaintGender();
        }

        private void PaintGender()
        {
            foreach (var (b, id) in _genderTiles)
                ((Image)b.targetGraphic).color = id == _gender ? new Color(0.98f, 0.8f, 0.86f) : Color.white;
        }

        /// <summary>Saves the name and gender; false (and a shake) while one is missing.</summary>
        private bool CommitChild()
        {
            var name = _nameField != null ? _nameField.text.Trim() : "";
            if (name.Length == 0)
            {
                if (_nameField != null) _nameField.transform.DOShakePosition(0.35f, new Vector3(14, 0, 0), 20).SetId(this);
                return false;
            }
            if (_gender == null)
            {
                foreach (var (b, _) in _genderTiles) b.transform.DOShakePosition(0.35f, new Vector3(12, 0, 0), 20).SetId(this);
                return false;
            }
            if (name != UserProfile.ChildName || _gender != UserProfile.ChildGender) _profileChanged = true;
            PlayerPrefs.SetString("ft_childName", name);
            PlayerPrefs.SetString("ft_gender", _gender);
            PlayerPrefs.Save();
            Analytics.RefreshUserProps();
            Analytics.Log("profile_set", ("child_gender", Analytics.Gender()));
            if (PlayerPrefs.GetInt("ft_onboarded", 0) == 0)
            {
                PlayerPrefs.SetInt("ft_onboarded", 1);
                PlayerPrefs.Save();
                Analytics.Log("onboarding_complete", ("child_gender", Analytics.Gender()), ("app_language", Loc.Lang));
                PreloadTales(name);
                _profileChanged = false;
            }
            return true;
        }

        /// <summary>First launch: registers the child and loads the tales in the background for the library.</summary>
        private void PreloadTales(string name)
        {
            var sm = FindAnyObjectByType<ScreenManager>();
            if (sm == null) return;
            var preload = new TalesPreloader(FindAnyObjectByType<ApiClient>());
            sm.StartCoroutine(preload.Run(AuthService.GetOrCreateUserId(), name, _gender, Loc.Lang));
            sm.StartCoroutine(HandOver(sm, preload));
        }

        private static IEnumerator HandOver(ScreenManager sm, TalesPreloader preload)
        {
            yield return null;
            while (preload.IsRunning) yield return null;
            var library = sm.Get<LibraryScreen>();
            if (library == null) yield break;
            if (preload.Tales != null) library.SetCatalog(preload.Tales, preload.FromServer);
            else library.MarkNeedsRefresh();
        }

        /// <summary>A changed name, gender or language: the server learns it, the tales come again personalized.</summary>
        private static void Reregister()
        {
            var sm = FindAnyObjectByType<ScreenManager>();
            if (sm == null) return;
            var auth = new AuthService(FindAnyObjectByType<ApiClient>());
            sm.StartCoroutine(auth.Register(AuthService.GetOrCreateUserId(), UserProfile.ChildName, UserProfile.ChildGender, Loc.Lang,
                onSuccess: _ => { }, onError: _ => { }));
            sm.Get<LibraryScreen>()?.MarkNeedsRefresh();
        }

        // ─────────────────────────── the check ───────────────────────────

        private AudioSource _voice;

        private void BuildTiles(OnboardingPage p, float y)
        {
            int n = p.phrases?.Length ?? p.tiles.Length;
            float size = ((RectTransform)tileTemplate.transform).sizeDelta.x, gap = 36f;
            float x0 = (area.rect.width - (size * n + gap * (n - 1))) / 2;
            var tiles = new List<Button>();
            for (int i = 0; i < n; i++)
            {
                var tile = Spawn(tileTemplate, x0 + i * (size + gap), y + 10f);
                var img = tile.transform.Find("Face/Picture").GetComponent<Image>();
                var arabic = tile.transform.Find("Face/Arabic")?.GetComponent<TMP_Text>();
                if (p.phrases != null)
                {
                    img.gameObject.SetActive(false);
                    if (arabic != null) { arabic.gameObject.SetActive(true); arabic.text = PhraseBook.Find(p.phrases[i])?.ar ?? p.phrases[i]; }
                }
                else
                {
                    img.sprite = Resources.Load<Sprite>(p.tiles[i]);
                    if (arabic != null) arabic.gameObject.SetActive(false);
                }
                int index = i;
                tile.onClick.AddListener(() => OnTile(p, index, tile));
                tile.transform.localScale = Vector3.zero;
                tile.transform.DOScale(1f, 0.35f).SetDelay(0.1f + i * 0.08f).SetEase(Ease.OutBack).SetId(this);
                tiles.Add(tile);
            }
            if (p.phrases != null) StartCoroutine(SayPhrases(p, tiles));
        }

        /// <summary>
        /// A child can't read the phrases, so the voice says them one by one while each tile bounces;
        /// the tiles take a tap at any moment. The stand-in voice is the games' own (Play/voice, ph_&lt;id&gt;).
        /// </summary>
        private IEnumerator SayPhrases(OnboardingPage p, List<Button> tiles)
        {
            if (_voice == null)
            {
                _voice = gameObject.AddComponent<AudioSource>();
                _voice.playOnAwake = false;
            }
            yield return new WaitForSeconds(0.9f);
            for (int i = 0; i < tiles.Count && !_busy; i++)
            {
                var clip = Resources.Load<AudioClip>($"Play/voice/{LessonStrings.Lang}/{PhraseBook.Voice(p.phrases[i])}");
                var t = tiles[i].transform;
                t.DOKill(true);
                t.DOPunchScale(Vector3.one * 0.12f, 0.5f, 5).SetId(this);
                if (clip != null) { _voice.clip = clip; _voice.Play(); }
                yield return new WaitForSeconds((clip != null ? clip.length : 1.2f) + 0.35f);
            }
        }

        private void OnTile(OnboardingPage p, int index, Button tile)
        {
            if (_busy) return;
            _busy = true;
            bool right = index == p.correct;
            _answers[p.id] = new List<string> { right ? "right" : "wrong" };
            if (_voice != null) _voice.Stop();
            // A child who already knows the phrase skips its introduction: the games start it at «together».
            if (right && p.phrases != null) LearnStore.Meet(PhraseBook.Key(p.phrases[index]));
            var t = tile.transform;
            if (right) t.DOPunchScale(Vector3.one * 0.15f, 0.4f, 6).SetId(this);
            else t.DOShakePosition(0.4f, new Vector3(16, 0, 0), 20).SetId(this);
            // No «wrong» for the child: either way it moves on; the answer sets the start.
            DOVirtual.DelayedCall(0.8f, Next).SetId(this);
        }

        // ─────────────────────────── planning and the plan ───────────────────────────

        private IEnumerator Planning(float y)
        {
            _busy = true;
            var bar = Spawn(barTemplate, (area.rect.width - barTemplate.sizeDelta.x) / 2, y);
            var fill = (RectTransform)bar.Find("Fill");
            fill.anchorMax = new Vector2(0, 1);
            fill.DOAnchorMax(new Vector2(1, 1), 2.4f).SetEase(Ease.InOutSine).SetId(this);
            var lines = new[] { OnboardingPages.Planning1, OnboardingPages.Planning2, OnboardingPages.Planning3, OnboardingPages.Planning4 };
            for (int i = 0; i < lines.Length; i++)
            {
                yield return new WaitForSeconds(0.55f);
                var row = Row(y + 70f + i * 96f, "check", lines[i].ToString(), "");
                row.localScale = Vector3.zero;
                row.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetId(this);
            }
            yield return new WaitForSeconds(0.7f);
            _busy = false;
            Next();
        }

        private RectTransform Row(float y, string mark, string head, string body, Color? markColor = null)
        {
            var row = Spawn(rowTemplate, (area.rect.width - rowTemplate.sizeDelta.x) / 2, y);
            // "check" and "star" are icons (the rounded font has no ✓ or ∞); anything else is text.
            var icon = row.Find("Mark/Icon").GetComponent<Image>();
            icon.sprite = mark == "check" ? checkIcon : mark == "star" ? starIcon : null;
            icon.gameObject.SetActive(icon.sprite != null);
            row.Find("Mark/Text").GetComponent<TMP_Text>().text = icon.sprite != null ? "" : mark;
            if (markColor != null) row.Find("Mark").GetComponent<Image>().color = markColor.Value;
            row.Find("Head").GetComponent<TMP_Text>().text = head;
            var b = row.Find("Body").GetComponent<TMP_Text>();
            b.text = body;
            b.gameObject.SetActive(!string.IsNullOrEmpty(body));
            if (string.IsNullOrEmpty(body))
            {
                var hr = (RectTransform)row.Find("Head");
                hr.anchoredPosition = new Vector2(hr.anchoredPosition.x, 0); // anchored to the row's middle
            }
            return row;
        }

        private void BuildPlan(float y)
        {
            var minutes = Option("minutes", Answer("minutes", "10"));
            var time = Option("time", Answer("time", "evening"));
            text.gameObject.SetActive(true);
            text.text = string.Format(OnboardingPages.PlanFor.ToString(), minutes, time.ToLower());
            y = Stack(text, Stack(title, Top) + 14f) + 36f;

            // Cooking opens (Bismillah, the right hand); then the games of the chosen goals, in the order chosen,
            // then the usual order. Four weeks.
            var goals = _answers.TryGetValue("goals", out var g) ? g : new List<string>();
            var weeks = PlanWeeks(goals);
            var tint = new[] { new Color(1f, 0.83f, 0.35f), new Color(0.47f, 0.83f, 0.73f), new Color(0.81f, 0.75f, 0.96f), new Color(0.98f, 0.83f, 0.87f) };
            for (int i = 0; i < weeks.Count; i++)
            {
                var row = Row(y + i * 104f, (i + 1).ToString(), string.Format(OnboardingPages.Week.ToString(), i + 1), weeks[i].ToString(), tint[i]);
                row.localScale = Vector3.zero;
                row.DOScale(1f, 0.3f).SetDelay(0.1f + i * 0.12f).SetEase(Ease.OutBack).SetId(this);
            }
            Row(y + weeks.Count * 104f, "star", OnboardingPages.EveryDay.ToString(), OnboardingPages.EveryDayText.ToString(), new Color(1f, 0.89f, 0.81f));
        }

        public static List<Tr> PlanWeeks(IEnumerable<string> goals)
        {
            var weeks = new List<Tr> { OnboardingPages.WeekCook };
            foreach (var goal in goals)
            {
                Tr? w = goal switch
                {
                    "letters" => OnboardingPages.WeekLetters,
                    "quran" => OnboardingPages.WeekGarden,
                    "adab" => OnboardingPages.WeekTidy,
                    "habits" => OnboardingPages.WeekWash,
                    "phrases" => OnboardingPages.WeekMosque,
                    _ => null,
                };
                if (w != null && !weeks.Any(x => x.en == w.Value.en)) weeks.Add(w.Value);
            }
            foreach (var w in new[] { OnboardingPages.WeekWash, OnboardingPages.WeekGarden, OnboardingPages.WeekMosque, OnboardingPages.WeekLetters })
                if (!weeks.Any(x => x.en == w.en)) weeks.Add(w);
            return weeks.GetRange(0, 4);
        }

        private string Answer(string group, string fallback) =>
            _answers.TryGetValue(group, out var a) && a.Count > 0 ? a[0] : fallback;

        private string Option(string group, string id)
        {
            foreach (var p in _pages)
            foreach (var g in p.groups)
                if (g.id == group)
                    foreach (var o in g.options)
                        if (o.id == id) return o.text.ToString();
            return id;
        }

        // ─────────────────────────── paywall ───────────────────────────

        private void BuildPaywall(float y)
        {
            Row(y, "check", OnboardingPages.TrialToday.ToString(), OnboardingPages.TrialTodayText.ToString(), new Color(0.47f, 0.83f, 0.73f));
            Row(y + 88f, "5", OnboardingPages.TrialDay5.ToString(), OnboardingPages.TrialDay5Text.ToString(), new Color(1f, 0.83f, 0.35f));
            Row(y + 176f, "7", OnboardingPages.TrialDay7.ToString(), OnboardingPages.TrialDay7Text.ToString(), new Color(0.98f, 0.83f, 0.87f));

            var iap = IAP.IAPManager.Instance;
            string yearly = iap != null ? iap.GetLocalizedPrice(IAP.IAPManager.ProductYearly) : null;
            string monthly = iap != null ? iap.GetLocalizedPrice(IAP.IAPManager.ProductMonthly) : null;
            string week = "";
            if (iap != null)
            {
                var d = iap.GetDecimalPrice(IAP.IAPManager.ProductYearly);
                var code = iap.GetIsoCurrencyCode(IAP.IAPManager.ProductYearly);
                if (d > 0) week = string.Format(OnboardingPages.PerWeek.ToString(), $"{Math.Round(d / 52m, d / 52m < 10 ? 2 : 0)} {code}");
            }

            float w = ((RectTransform)priceTemplate.transform).sizeDelta.x, gap = 30f;
            float x0 = (area.rect.width - (2 * w + gap)) / 2;
            Price("yearly", x0, y + 296f, OnboardingPages.Yearly, yearly ?? "—", week == "" ? OnboardingPages.PerYear.ToString() : week, true);
            Price("monthly", x0 + w + gap, y + 296f, OnboardingPages.Monthly, monthly ?? "—", OnboardingPages.PerMonth.ToString(), false);
            PaintPrices();
        }

        // ─────────────────────────── the family gift ───────────────────────────

        private void BuildGift(float y)
        {
            FamilyGift.MarkShown();
            Analytics.Log("gift_offer_view");
            Row(y, "check", OnboardingPages.GiftRow1.ToString(), OnboardingPages.GiftRow1Text.ToString(), new Color(0.47f, 0.83f, 0.73f));
            Row(y + 88f, "24", OnboardingPages.GiftRow2.ToString(), OnboardingPages.GiftRow2Text.ToString(), new Color(1f, 0.83f, 0.35f));

            // The usual year crossed out and the gift price under it (computed until the store has the product).
            var iap = IAP.IAPManager.Instance;
            string full = iap != null ? iap.GetLocalizedPrice(IAP.IAPManager.ProductYearly) : null;
            string gift = "−50%", note = OnboardingPages.PerYear.ToString();
            if (iap != null)
            {
                var d = iap.GetDecimalPrice(IAP.IAPManager.ProductYearly);
                if (d > 0) gift = $"{Math.Round(d * (1 - FamilyGift.Discount), d < 100 ? 2 : 0)} {iap.GetIsoCurrencyCode(IAP.IAPManager.ProductYearly)}";
            }
            if (!string.IsNullOrEmpty(full)) note = $"<s>{full}</s>  −50%";
            float w = ((RectTransform)priceTemplate.transform).sizeDelta.x;
            _price = "gift";
            Price("gift", (area.rect.width - w) / 2, y + 240f, OnboardingPages.Yearly, gift, note, true);
            foreach (var go in _spawned)
                if (go != null && go.name == "Price gift")
                    go.transform.Find("Badge").GetComponentInChildren<TMP_Text>().text = OnboardingPages.GiftBadge.ToString();
            PaintPrices();
        }

        // ─────────────────────────── the weekly report ───────────────────────────

        private void BuildReport(float y)
        {
            Analytics.Log("report_view");
            var today = DateTime.Now;
            var r = WeeklyReport.Make(LearnStore.Data, today);
            string none = OnboardingPages.ReportNone.ToString();
            Row(y, r.met.Count.ToString(), OnboardingPages.ReportNew.ToString(), r.met.Count > 0 ? Words(r.met) : none, new Color(1f, 0.83f, 0.35f));
            Row(y + 104f, r.learned.Count.ToString(), OnboardingPages.ReportLearned.ToString(),
                r.learned.Count > 0 ? Words(r.learned) : OnboardingPages.ReportLearnedText.ToString(), new Color(0.47f, 0.83f, 0.73f));
            if (r.due.Count > 0)
                Row(y + 208f, r.due.Count.ToString(), OnboardingPages.ReportDue.ToString(), Words(r.due), new Color(0.81f, 0.75f, 0.96f));
            else
                Row(y + 208f, LessonProgressStore.StreakDays.ToString(), OnboardingPages.ReportStreak.ToString(), OnboardingPages.ReportStreakText.ToString(), new Color(0.81f, 0.75f, 0.96f));
            var tasks = OnboardingPages.ReportTasks;
            Row(y + 312f, "star", OnboardingPages.ReportTask.ToString(), tasks[WeeklyReport.TaskIndex(today, tasks.Length)].ToString(), new Color(0.98f, 0.83f, 0.87f));
        }

        /// <summary>Up to three words as the parent reads them: «корова (бақара), пчела (нахль)…».</summary>
        private static string Words(List<string> keys)
        {
            var lang = LessonStrings.Lang;
            var games = new Dictionary<string, GameDef>();
            var names = new List<string>();
            foreach (var key in keys)
            {
                if (names.Count == 3) break;
                int slash = key.IndexOf('/');
                if (slash < 0) continue;
                string game = key.Substring(0, slash), id = key.Substring(slash + 1);
                if (!games.TryGetValue(game, out var def)) games[game] = def = GameDef.Load(game);
                var item = def?.items.Find(i => i.id == id);
                if (item == null) continue;
                string word = GameItem.Pick(item.word, lang), read = GameItem.Pick(item.translit, lang);
                names.Add(string.IsNullOrEmpty(word) ? read : string.IsNullOrEmpty(read) ? word : $"{word.ToLower()} ({read})");
            }
            return string.Join(", ", names) + (keys.Count > names.Count ? "…" : "");
        }

        private void Price(string id, float x, float y, Tr name, string price, string note, bool best)
        {
            var card = Spawn(priceTemplate, x, y);
            card.name = "Price " + id;
            card.transform.Find("Face/Name").GetComponent<TMP_Text>().text = name.ToString();
            card.transform.Find("Face/Price").GetComponent<TMP_Text>().text = price;
            card.transform.Find("Face/Note").GetComponent<TMP_Text>().text = note;
            var badge = card.transform.Find("Badge");
            badge.gameObject.SetActive(best);
            badge.GetComponentInChildren<TMP_Text>().text = OnboardingPages.Best.ToString();
            card.onClick.AddListener(() => { _price = id; PaintPrices(); });
        }

        private void PaintPrices()
        {
            foreach (var go in _spawned)
                if (go != null && go.name.StartsWith("Price "))
                    go.transform.Find("Selected").gameObject.SetActive(go.name == "Price " + _price);
        }

        // ─────────────────────────── buttons ───────────────────────────

        private void OnPrimary()
        {
            if (_busy) return;
            switch (Page.kind)
            {
                case OnboardingKind.Hero when !_heroOpened:
                    _heroOpened = true;
                    Analytics.Log("onboarding_hero_open");
                    if (!AvatarScreen.Open(AvatarPerson.Child)) Next();
                    return;
                case OnboardingKind.Permissions:
                    RequestPermissions();
                    break;
                case OnboardingKind.Child:
                    if (!CommitChild()) return;
                    break;
                case OnboardingKind.Reminders:
                    PlayerPrefs.SetInt(AnswerKey + "reminders_on", 1);
                    break;
                case OnboardingKind.Paywall:
                    Analytics.Log("paywall_tap", ("source", "onboarding"), ("plan", _price));
                    var sm = FindAnyObjectByType<ScreenManager>();
                    ChildGatePopup.Show(() => PaymentScreen.Open(sm, typeof(OnboardingFlowScreen), source: "onboarding"));
                    return;
                case OnboardingKind.Gift:
                    // Already behind the parental gate (it opens from «Для родителей»).
                    Analytics.Log("gift_offer_tap");
                    PaymentScreen.Open(FindAnyObjectByType<ScreenManager>(), _returnTo ?? typeof(ParentsScreen), source: "family_gift");
                    return;
            }
            Next();
        }

        private void OnSecondary()
        {
            if (_busy) return;
            if (Page.kind == OnboardingKind.Reminders) PlayerPrefs.SetInt(AnswerKey + "reminders_on", 0);
            if (Page.kind == OnboardingKind.Paywall)
            {
                Analytics.Log("paywall_close", ("source", "onboarding"));
                FamilyGift.CountRefusal();
            }
            if (Page.kind == OnboardingKind.Gift) Analytics.Log("gift_offer_close");
            Next();
        }

        private void RequestPermissions()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Permission.RequestUserPermissions(new[] { Permission.Camera, Permission.Microphone });
#elif UNITY_IOS && !UNITY_EDITOR
            Application.RequestUserAuthorization(UserAuthorization.WebCam | UserAuthorization.Microphone);
#endif
            Analytics.Log("onboarding_permissions");
        }

        private void Next()
        {
            _busy = false;
            SaveAnswers();
            if (_single || _index + 1 >= _pages.Count) { Finish(); return; }
            _index++;
            _heroOpened = false;
            Render();
        }

        private void Back()
        {
            if (_single || (_partial && _index == 0)) { Finish(); return; }
            if (_busy || _index == 0) return;
            _index--;
            while (_index > 0 && Page.kind == OnboardingKind.Planning) _index--;
            Render();
        }

        private void Finish()
        {
            SaveAnswers();
            var sm = FindAnyObjectByType<ScreenManager>();
            _pages = null;
            if (_profileChanged && !_firstRun) Reregister();
            _profileChanged = false;
            if (_single || _partial)
            {
                _partial = false;
                if (sm != null) sm.Show(_returnTo ?? ScreenManager.HomeScreen);
                return;
            }
            PlayerPrefs.SetInt(DoneKey, 1);
            PlayerPrefs.Save();
            Analytics.Log("onboarding_new_complete", ("first_run", _firstRun ? 1 : 0));
            if (sm == null) return;
            sm.ShowHome();
        }

        // ─────────────────────────── answers ───────────────────────────

        private void LoadAnswers()
        {
            _answers.Clear();
            foreach (var p in _pages)
            {
                foreach (var g in p.groups)
                {
                    var saved = PlayerPrefs.GetString(AnswerKey + g.id, null);
                    if (!string.IsNullOrEmpty(saved)) _answers[g.id] = saved.Split(',').ToList();
                }
            }
        }

        /// <summary>Every group id is unique across the pages (yes/no groups carry their page's id).</summary>
        private void SaveAnswers()
        {
            foreach (var (key, value) in _answers) PlayerPrefs.SetString(AnswerKey + key, string.Join(",", value));
            if (_answers.TryGetValue("age", out var age) && age.Count > 0 && int.TryParse(age[0], out var years)) LearnStore.ChildAge = years;
            PlayerPrefs.Save();
        }
    }
}
