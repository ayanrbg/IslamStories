using System;
using System.Collections.Generic;
using DG.Tweening;
using FairyTales.UI.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.Preview
{
    /// <summary>
    /// A clickable preview of the new Nooria (NOORIA_PRODUCT_PLAN.md, after the 2026-12-03
    /// decisions): heroes have no names — the drawn girl IS the child, her name comes from the
    /// profile; scenes are whole pictures (no limb rigs), the hero moves only as a whole.
    /// Home with game rows → game 1 "Animals of the Quran", word بَقَرَة: pick → listen (video
    /// placeholder V-1.1) → repeat → find → did you know → reward → home.
    /// Everything is built at runtime from the art references the builder fills in
    /// (menu Nooria/Dev/Preview Scene). Not in the build.
    /// </summary>
    public class NooriaPreview : MonoBehaviour
    {
        [Header("Child (from the profile in the real app)")]
        public string childName = "Айша";
        public bool girl = true;

        [Header("Scenes and art")]
        public Sprite bgSteppe;
        public Sprite sceneListen, girlJump, avatar, steppeCow;
        public Sprite cow, bee, elephant;
        public Sprite[] gameCovers = new Sprite[4];
        public Sprite[] taleCovers = new Sprite[0];
        public Sprite stripes, iconCamera, iconMic;

        [Header("Kit")]
        public Sprite rounded, circle, ring, shadow, speaker, check, cross, arrow, lockIcon, sparkle, star, leaf;
        public TMP_FontAsset fontXB, fontB, fontArabic;

        // Palette (STYLE.md §4).
        private static readonly Color Ink = Hex("2B1F5C"), Sub = Hex("6C6391"), Rose = Hex("D94A73"),
            Green = Hex("1F9D7A"), Gold = Hex("F2B84B"), Purple = Hex("5A3FB0"), Cream = Hex("FFF6E0"), Night = Hex("1D1830");

        private static readonly string[] StepNames = { "Выбор", "Слушай", "Повтори", "Найди", "Знаешь?", "Награда" };

        private RectTransform _root, _home, _game, _scene, _content, _chrome, _fx;
        private Image _sceneImg, _fade;
        private TMP_Text _starsText;
        private RectTransform _starsIcon;
        private int _stars = 12, _step;
        private bool _game1Done;
        private readonly List<Tween> _loops = new();

        // ===================================================================== lifecycle

        private void Start()
        {
            _root = (RectTransform)transform;
            BuildHome();
            _fade = Img(_root, null, Cream);
            Stretch(_fade.rectTransform);
            _fade.raycastTarget = false;
            _fade.color = new Color(Cream.r, Cream.g, Cream.b, 0f);
            _fx = Stretch(Rt("Fx", _root));
        }

        private void Transition(Action build)
        {
            _fade.raycastTarget = true;
            _fade.DOKill();
            _fade.DOFade(1f, 0.22f).OnComplete(() =>
            {
                build();
                _fade.DOFade(0f, 0.28f).OnComplete(() => _fade.raycastTarget = false);
            });
        }

        // ===================================================================== home

        private void BuildHome()
        {
            if (_home != null) Destroy(_home.gameObject);
            _home = Stretch(Rt("Home", _root));
            _home.SetAsFirstSibling();

            Cover(_home, bgSteppe);
            var veil = Img(_home, null, new Color(1f, 0.98f, 0.94f, 0.80f));
            Stretch(veil.rectTransform);

            // Header: avatar, greeting with the child's name, stars, parents.
            var av = Img(_home, circle, Color.white);
            Place(av.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -34), new Vector2(132, 132));
            var face = Img(av.rectTransform, avatar, Color.white);
            Place(face.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116, 116));

            var hi = Txt(_home, $"Ассаляму алейкум, {childName}!", fontXB, 58, Ink, TextAlignmentOptions.Left);
            Place(hi.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(222, -40), new Vector2(1200, 72));
            var sub = Txt(_home, girl ? "Сегодня ты занималась 0 из 10 минут" : "Сегодня ты занимался 0 из 10 минут", fontB, 32, Sub, TextAlignmentOptions.Left);
            Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(224, -112), new Vector2(1200, 44));

            StarsPill(_home, new Vector2(-330, -46));
            var parents = Pill(_home, "Для родителей", lockIcon, Sub);
            Place(parents, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, -46), new Vector2(260, 92));

            // Row 1: games for the child.
            var t1 = Txt(_home, $"Для {ChildNameForms.ForDedication(childName, girl ? "female" : "male", "ru")}", fontXB, 46, Ink, TextAlignmentOptions.Left);
            Place(t1.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -200), new Vector2(900, 60));
            string[] titles = { "Животные Корана", "Алиф-Ба", "Дастархан", "Чистота" };
            var row1 = Row(_home, -270, 430);
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var card = GameCard(row1, gameCovers[i], titles[i], i * (540 + 36), i == 0 ? (_game1Done ? "Пройдено" : "Начать") : null, i == 0 && _game1Done);
                Btn(card, () =>
                {
                    if (idx == 0) Transition(StartGame1);
                    else { Wiggle(card); Toast("В превью открыта первая игра"); }
                });
            }
            ((RectTransform)row1.GetChild(0).parent).sizeDelta = new Vector2(4 * 576 + 64, 430);

            // Row 2: bedtime tales (the existing library).
            var t2 = Txt(_home, "Сказки на ночь", fontXB, 46, Ink, TextAlignmentOptions.Left);
            Place(t2.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -730), new Vector2(900, 60));
            var row2 = Row(_home, -800, 330);
            string[] taleNames = { "Алдар Көсе", "Колобок", "Белый верблюд" };
            for (int i = 0; i < taleCovers.Length; i++)
            {
                var c = TaleCard(row2, taleCovers[i], i < taleNames.Length ? taleNames[i] : "", i * (300 + 30));
                Btn(c, () => { Wiggle(c); Toast("Сказки остаются как есть"); });
            }

            // Cards drop in.
            for (int i = 0; i < row1.childCount; i++) DropIn((RectTransform)row1.GetChild(i), i * 0.08f);
            for (int i = 0; i < row2.childCount; i++) DropIn((RectTransform)row2.GetChild(i), 0.3f + i * 0.06f);
        }

        private RectTransform Row(RectTransform parent, float top, float height)
        {
            var view = Rt("Row", parent);
            view.anchorMin = new Vector2(0, 1); view.anchorMax = new Vector2(1, 1); view.pivot = new Vector2(0, 1);
            view.anchoredPosition = new Vector2(0, top); view.sizeDelta = new Vector2(0, height + 40);
            view.gameObject.AddComponent<RectMask2D>();
            var content = Rt("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1); content.pivot = new Vector2(0, 1);
            content.anchoredPosition = new Vector2(64, -10);
            content.sizeDelta = new Vector2(2600, height);
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content; sr.vertical = false; sr.movementType = ScrollRect.MovementType.Elastic;
            var hit = view.gameObject.AddComponent<Image>(); hit.color = Color.clear; // drag area
            return content;
        }

        private RectTransform GameCard(RectTransform row, Sprite cover, string title, float x, string badge, bool done)
        {
            var (card, fill) = Card(row, new Vector2(540, 420), "Game");
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0, 1);
            card.anchoredPosition = new Vector2(x, 0);
            var mask = Img(fill, rounded, Color.white);
            mask.type = Image.Type.Sliced; mask.pixelsPerUnitMultiplier = 1.4f;
            Place(mask.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(512, 312));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var pic = Img(mask.rectTransform, cover, Color.white);
            Stretch(pic.rectTransform);
            var t = Txt(fill, title, fontXB, 40, Ink, TextAlignmentOptions.Center);
            Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(520, 60));
            if (badge != null)
            {
                var b = Pill(fill, badge, done ? check : null, done ? Green : Rose, true);
                Place(b, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(done ? 230 : 170, 70));
            }
            return card;
        }

        private RectTransform TaleCard(RectTransform row, Sprite cover, string title, float x)
        {
            var (card, fill) = Card(row, new Vector2(300, 330), "Tale");
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0, 1);
            card.anchoredPosition = new Vector2(x, 0);
            var mask = Img(fill, rounded, Color.white);
            mask.type = Image.Type.Sliced; mask.pixelsPerUnitMultiplier = 1.6f;
            Place(mask.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(276, 240));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var pic = Img(mask.rectTransform, cover, Color.white);
            pic.preserveAspect = false;
            Stretch(pic.rectTransform);
            var t = Txt(fill, title, fontB, 30, Ink, TextAlignmentOptions.Center);
            Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(290, 50));
            return card;
        }

        // ===================================================================== game 1

        private void StartGame1()
        {
            _home.gameObject.SetActive(false);
            _game = Stretch(Rt("Game", _root));
            _game.SetSiblingIndex(1);
            _scene = Stretch(Rt("Scene", _game));
            _content = Stretch(Rt("Content", _game));
            _chrome = Stretch(Rt("Chrome", _game));
            ShowStep(0);
        }

        private void ShowStep(int step)
        {
            _step = step;
            foreach (var t in _loops) t?.Kill();
            _loops.Clear();
            Clear(_scene); Clear(_content); Clear(_chrome);
            BuildChrome();
            switch (step)
            {
                case 0: StepPick(); break;
                case 1: StepListen(); break;
                case 2: StepRepeat(); break;
                case 3: StepFind(); break;
                case 4: StepFact(); break;
                default: StepReward(); break;
            }
        }

        private void Next() => Transition(() => ShowStep(_step + 1));

        private void ExitGame()
        {
            Transition(() =>
            {
                foreach (var t in _loops) t?.Kill();
                _loops.Clear();
                Destroy(_game.gameObject);
                BuildHome();
                _home.gameObject.SetActive(true);
            });
        }

        private void BuildChrome()
        {
            // Close.
            var close = Img(_chrome, circle, Color.white);
            Place(close.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -40), new Vector2(110, 110));
            var x = Img(close.rectTransform, cross, Hex("4A3A86"));
            Place(x.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52));
            Btn(close.rectTransform, ExitGame);

            // Step pill: done green with a tick, current rose, the rest grey.
            var bar = Img(_chrome, rounded, new Color(1, 1, 1, 0.94f));
            bar.type = Image.Type.Sliced; bar.pixelsPerUnitMultiplier = 0.9f;
            float w = 0; var widths = new float[StepNames.Length];
            for (int i = 0; i < StepNames.Length; i++) { widths[i] = 40 + StepNames[i].Length * 22 + (i < _step ? 34 : 0); w += widths[i] + 10; }
            Place(bar.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(w + 14, 96));
            float px = 12;
            for (int i = 0; i < StepNames.Length; i++)
            {
                bool done = i < _step, on = i == _step;
                var chip = Img(bar.rectTransform, rounded, done ? Green : on ? Rose : Color.clear);
                chip.type = Image.Type.Sliced; chip.pixelsPerUnitMultiplier = 1.1f;
                Place(chip.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(px, 0), new Vector2(widths[i], 72));
                var t = Txt(chip.rectTransform, (done ? "✓ " : "") + StepNames[i], fontB, 30, done || on ? Color.white : Hex("8A7EAE"), TextAlignmentOptions.Center);
                Stretch(t.rectTransform);
                px += widths[i] + 10;
            }

            StarsPill(_chrome, new Vector2(-50, -40));
        }

        // ---------- 1. pick

        private void StepPick()
        {
            SetScene(bgSteppe, 0.0f);
            Veil(new Color(1, 1, 1, 0.25f));
            Cloud("Кого будем учить сегодня?");
            (Sprite s, string name, bool open, float rot)[] cards =
            {
                (cow, "Корова", true, -4f), (bee, "Пчела", false, 2f), (elephant, "Слон", false, 5f),
            };
            var made = new List<RectTransform>();
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                var (card, fill) = Card(_content, new Vector2(460, 560), c.name);
                card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
                card.anchoredPosition = new Vector2((i - 1) * 540f, -70f);
                card.localEulerAngles = new Vector3(0, 0, c.rot);
                var pic = Img(fill, c.s, Color.white);
                pic.preserveAspect = true;
                Place(pic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(400, 400));
                var t = Txt(fill, c.name, fontXB, 52, c.open ? Ink : Hex("A79CC4"), TextAlignmentOptions.Center);
                Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(440, 70));
                if (!c.open)
                {
                    var lk = Img(fill, circle, Hex("EDE8F7"));
                    Place(lk.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(80, 80));
                    var li = Img(lk.rectTransform, lockIcon, Hex("8A7EAE"));
                    Place(li.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44, 44));
                }
                // Cards fall in one after another and bounce.
                var home = card.anchoredPosition;
                card.anchoredPosition = home + new Vector2(0, 1300);
                card.DOAnchorPos(home, 0.85f).SetDelay(0.15f + i * 0.16f).SetEase(Ease.OutBounce);
                made.Add(card);
                bool open = c.open;
                Btn(card, () =>
                {
                    if (!open) { Wiggle(card); Cloud("Сегодня начнём с коровы!"); return; }
                    foreach (var o in made) o.GetComponent<Button>().interactable = false;
                    card.SetAsLastSibling();
                    card.DOScale(1.14f, 0.3f).SetEase(Ease.OutBack);
                    card.DORotate(new Vector3(0, 0, -3f), 0.3f);
                    var ok = Img(card, circle, Green);
                    Place(ok.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-30, -30), new Vector2(110, 110));
                    var tick = Img(ok.rectTransform, check, Color.white);
                    Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
                    ok.rectTransform.localScale = Vector3.zero;
                    ok.rectTransform.DOScale(1f, 0.3f).SetEase(Ease.OutBack);
                    Burst(card.position, 10);
                    foreach (var o in made)
                    {
                        if (o == card) continue;
                        float dir = Mathf.Sign(o.anchoredPosition.x);
                        o.DOAnchorPos(o.anchoredPosition + new Vector2(dir * 1800, -300), 0.55f).SetEase(Ease.InBack);
                        o.DORotate(new Vector3(0, 0, dir * -40), 0.55f);
                    }
                    DOVirtual.DelayedCall(1.2f, Next);
                });
            }
        }

        // ---------- 2. listen

        private void StepListen()
        {
            SetScene(sceneListen, 0.06f);
            // Video placeholder (plan §2.7.1): striped frame, camera, "ВИДЕО", the clip id.
            var frame = Img(_content, rounded, Color.white);
            frame.type = Image.Type.Sliced; frame.pixelsPerUnitMultiplier = 0.75f;
            var fr = frame.rectTransform;
            Place(fr, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-70, 170), new Vector2(640, 470));
            AddShadow(fr);
            var sm = Img(fr, rounded, Color.white);
            sm.type = Image.Type.Sliced; sm.pixelsPerUnitMultiplier = 0.85f;
            Stretch(sm.rectTransform, 12);
            sm.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var st = Img(sm.rectTransform, stripes, Color.white);
            st.type = Image.Type.Tiled; st.pixelsPerUnitMultiplier = 0.55f;
            Stretch(st.rectTransform);
            var inner = Img(fr, rounded, new Color(1, 1, 1, 0.94f));
            inner.type = Image.Type.Sliced; inner.pixelsPerUnitMultiplier = 1.1f;
            Stretch(inner.rectTransform, 46);
            var cam = Img(inner.rectTransform, iconCamera, Color.white);
            Place(cam.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(92, 92));
            var tag = Img(inner.rectTransform, rounded, Ink);
            tag.type = Image.Type.Sliced; tag.pixelsPerUnitMultiplier = 2.2f;
            Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -122), new Vector2(240, 74));
            var tt = Txt(tag.rectTransform, "<cspace=6>ВИДЕО</cspace>", fontXB, 42, Color.white, TextAlignmentOptions.Center);
            Stretch(tt.rectTransform);
            var id = Txt(inner.rectTransform, "V-1.1 · «Бақара»", fontXB, 42, Ink, TextAlignmentOptions.Center);
            Place(id.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -212), new Vector2(540, 56));
            var meta = Txt(inner.rectTransform, "ребёнок говорит слово\nарабский · 3 с", fontB, 30, Hex("5A4A7C"), TextAlignmentOptions.Center);
            Place(meta.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -270), new Vector2(540, 86));
            var note = Txt(inner.rectTransform, "одно на все языки · заглушка", fontB, 24, Hex("8A7EAE"), TextAlignmentOptions.Center);
            Place(note.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(540, 36));
            PopIn(fr, 0.1f);

            // The word: Arabic large, transliteration, translation.
            var (wc, wf) = Card(_content, new Vector2(640, 200), "Word");
            Place(wc, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-70, -215), new Vector2(640, 200));
            var ar = Txt(wf, "بَقَرَة", fontArabic, 110, Purple, TextAlignmentOptions.Center);
            Place(ar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(30, 6), new Vector2(300, 180));
            var tr = Txt(wf, "Бақара\n<size=36><color=#7A6A8C><i>корова</i></color></size>", fontXB, 60, Ink, TextAlignmentOptions.Left);
            Place(tr.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(350, 0), new Vector2(280, 160));
            PopIn(wc, 0.3f);
            NextButton(1.2f);
        }

        // ---------- 3. repeat

        private void StepRepeat()
        {
            SetScene(sceneListen, 0.03f);
            Veil(new Color(Night.r, Night.g, Night.b, 0.45f));
            Cloud("Твоя очередь! Скажи: «Бақара»");
            // Camera window: the child's real face goes here (with AR masks); a placeholder now.
            var win = Img(_content, circle, Color.white);
            Place(win.rectTransform, new Vector2(0.62f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(470, 470));
            var hole = Img(win.rectTransform, circle, Cream);
            Place(hole.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(436, 436));
            var camI = Img(hole.rectTransform, iconCamera, Color.white);
            Place(camI.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(110, 110));
            var ct = Txt(hole.rectTransform, "КАМЕРА\n<size=28>здесь лицо ребёнка</size>", fontXB, 40, Ink, TextAlignmentOptions.Center);
            Place(ct.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(400, 110));
            PopIn(win.rectTransform, 0.1f);

            // Mic with breathing rings.
            var micBtn = Img(_content, circle, Rose);
            var mr = micBtn.rectTransform;
            Place(mr, new Vector2(0.62f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(190, 190));
            var mi = Img(mr, iconMic, Color.white);
            Place(mi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100));
            var rg = Img(_content, ring, new Color(1, 1, 1, 0.8f));
            Place(rg.rectTransform, new Vector2(0.62f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 165), new Vector2(190, 190));
            rg.transform.SetSiblingIndex(mr.GetSiblingIndex());
            Loop(rg.rectTransform.DOScale(1.6f, 1.2f).From(1f).SetLoops(-1));
            Loop(rg.DOFade(0f, 1.2f).From(0.8f).SetLoops(-1));
            PopIn(mr, 0.3f);
            bool used = false;
            Btn(mr, () =>
            {
                if (used) return;
                used = true;
                rg.DOKill(); rg.rectTransform.DOKill();
                Loop(rg.rectTransform.DOScale(1.35f, 0.35f).From(1f).SetLoops(-1));
                Loop(mr.DOScale(1.08f, 0.35f).SetLoops(-1, LoopType.Yoyo));
                DOVirtual.DelayedCall(1.6f, () =>
                {
                    var praise = Txt(_content, "Машаллаһ!", fontXB, 120, Color.white, TextAlignmentOptions.Center);
                    Place(praise.rectTransform, new Vector2(0.62f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 160));
                    praise.outlineWidth = 0.18f; praise.outlineColor = Rose;
                    PopIn(praise.rectTransform, 0f);
                    Burst(praise.rectTransform.position, 14);
                    for (int i = 0; i < 3; i++) { int k = i; DOVirtual.DelayedCall(0.2f + k * 0.15f, () => FlyStar(praise.rectTransform.position)); }
                    DOVirtual.DelayedCall(1.6f, Next);
                });
            });
        }

        // ---------- 4. find

        private void StepFind()
        {
            SetScene(bgSteppe, 0.0f);
            Cloud("Найди 4 коровы!");
            int found = 0;
            SetCounter(0, 4);
            (Vector2 at, float h, bool flip)[] spots =
            {
                (new Vector2(0.16f, 0.07f), 430f, true), (new Vector2(0.46f, 0.25f), 290f, false),
                (new Vector2(0.71f, 0.33f), 210f, true), (new Vector2(0.88f, 0.10f), 360f, false),
            };
            foreach (var s in spots)
            {
                var img = Img(_content, steppeCow, Color.white);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = s.at; rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(s.h * steppeCow.rect.width / steppeCow.rect.height, s.h);
                if (s.flip) rt.localScale = new Vector3(-1, 1, 1);
                float sx = rt.localScale.x;
                Loop(rt.DOScale(new Vector3(sx * 1.012f, 1.02f, 1), 1.6f + UnityEngine.Random.value).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));
                bool got = false;
                Btn(rt, () =>
                {
                    if (got) return;
                    got = true;
                    rt.DOKill();
                    rt.localScale = new Vector3(sx, 1, 1);
                    // Whole-body hop with squash: the only motion a hero or animal gets.
                    DOTween.Sequence()
                        .Append(rt.DOScale(new Vector3(sx * 1.08f, 0.9f, 1), 0.08f))
                        .Append(rt.DOAnchorPosY(rt.anchoredPosition.y + s.h * 0.12f, 0.18f).SetEase(Ease.OutQuad))
                        .Join(rt.DOScale(new Vector3(sx * 0.96f, 1.06f, 1), 0.18f))
                        .Append(rt.DOAnchorPosY(rt.anchoredPosition.y, 0.16f).SetEase(Ease.InQuad))
                        .Append(rt.DOScale(new Vector3(sx * 1.06f, 0.94f, 1), 0.06f))
                        .Append(rt.DOScale(new Vector3(sx, 1, 1), 0.16f).SetEase(Ease.OutBack));
                    var ok = Img(_content, circle, Green);
                    Place(ok.rectTransform, s.at, new Vector2(0.5f, 0.5f), new Vector2(0, s.h + 30), new Vector2(76, 76));
                    var tick = Img(ok.rectTransform, check, Color.white);
                    Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, 46));
                    PopIn(ok.rectTransform, 0.1f);
                    Burst(rt.position + Vector3.up * s.h * 0.5f * _root.lossyScale.y, 8);
                    FlyStar(rt.position + Vector3.up * s.h * 0.5f * _root.lossyScale.y, () =>
                    {
                        found++;
                        SetCounter(found, 4);
                        if (found == 4) { Cloud("Машаллаһ! Все коровы найдены!"); DOVirtual.DelayedCall(1.4f, Next); }
                    });
                });
            }
        }

        // ---------- 5. did you know

        private void StepFact()
        {
            SetScene(sceneListen, 0.05f);
            var (card, fill) = Card(_content, new Vector2(760, 600), "Fact");
            Place(card, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-70, -40), new Vector2(760, 600));
            var lab = Txt(fill, "<cspace=3>ЗНАЕШЬ ЛИ ТЫ?</cspace>", fontB, 34, Rose, TextAlignmentOptions.Left);
            Place(lab.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -50), new Vector2(660, 50));
            var head = Txt(fill, "Самая длинная сура Корана — «Аль-Бакара».", fontXB, 54, Ink, TextAlignmentOptions.Left);
            Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -112), new Vector2(660, 150));
            var body = Txt(fill, "Это значит <color=#D94A73>«Корова»</color>.", fontB, 38, Ink, TextAlignmentOptions.Left);
            Place(body.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -280), new Vector2(660, 60));
            var ar = Txt(fill, "سُورَةُ الْبَقَرَة", fontArabic, 80, Purple, TextAlignmentOptions.Left);
            Place(ar.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(54, 40), new Vector2(660, 150));
            PopIn(card, 0.15f);
            Cloud("Послушай, что интересного!");
            NextButton(1.0f);
        }

        // ---------- 6. reward

        private void StepReward()
        {
            SetScene(bgSteppe, 0.0f);
            // The hero as a whole picture, hopping with joy.
            var g = Img(_content, girlJump, Color.white);
            var gr = g.rectTransform;
            gr.anchorMin = gr.anchorMax = new Vector2(0.24f, 0f); gr.pivot = new Vector2(0.5f, 0f);
            float h = 820f;
            gr.sizeDelta = new Vector2(h * girlJump.rect.width / girlJump.rect.height, h);
            gr.anchoredPosition = new Vector2(0, 60);
            var hop = DOTween.Sequence()
                .Append(gr.DOAnchorPosY(150, 0.32f).SetEase(Ease.OutQuad))
                .Join(gr.DOScale(new Vector3(0.97f, 1.04f, 1), 0.32f))
                .Append(gr.DOAnchorPosY(60, 0.28f).SetEase(Ease.InQuad))
                .Join(gr.DOScale(Vector3.one, 0.28f))
                .Append(gr.DOScale(new Vector3(1.05f, 0.95f, 1), 0.07f))
                .Append(gr.DOScale(Vector3.one, 0.15f))
                .AppendInterval(0.35f)
                .SetLoops(-1);
            Loop(hop);

            var (card, fill) = Card(_content, new Vector2(780, 560), "Reward");
            Place(card, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-80, -40), new Vector2(780, 560));
            var t = Txt(fill, $"Машаллаһ, {childName}!", fontXB, 66, Ink, TextAlignmentOptions.Center);
            Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -46), new Vector2(720, 84));
            var w = Txt(fill, girl ? "Ты выучила новое слово" : "Ты выучил новое слово", fontB, 36, Sub, TextAlignmentOptions.Center);
            Place(w.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -136), new Vector2(720, 50));
            var ar = Txt(fill, "بَقَرَة", fontArabic, 96, Purple, TextAlignmentOptions.Center);
            Place(ar.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-140, -200), new Vector2(300, 150));
            var tr = Txt(fill, "Бақара\n<size=34><color=#7A6A8C><i>корова</i></color></size>", fontXB, 52, Ink, TextAlignmentOptions.Left);
            Place(tr.rectTransform, new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(30, -212), new Vector2(300, 130));
            var leafImg = Img(fill, leaf, Green);
            Place(leafImg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(-170, 160), new Vector2(60, 60));
            var lt = Txt(fill, "+1 листок на Дереве", fontB, 34, Green, TextAlignmentOptions.Left);
            Place(lt.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 0.5f), new Vector2(-126, 160), new Vector2(420, 50));
            var btn = Pill(fill, "Дальше", null, Rose, true);
            Place(btn, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(320, 96));
            Btn(btn, () => { _game1Done = true; ExitGame(); });
            PopIn(card, 0.2f);
            Rain(30);
            for (int i = 0; i < 4; i++) { int k = i; DOVirtual.DelayedCall(0.4f + k * 0.18f, () => FlyStar(card.position)); }
        }

        // ===================================================================== pieces

        private void SetScene(Sprite s, float drift)
        {
            var img = Cover(_scene, s);
            _sceneImg = img;
            // The whole picture breathes a little (slow push-in), heroes in it stay intact.
            if (drift > 0) Loop(img.rectTransform.DOScale(1f + drift, 9f).From(1f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));
        }

        private void Veil(Color c)
        {
            var v = Img(_scene, null, c);
            Stretch(v.rectTransform);
        }

        private RectTransform _cloud;

        private void Cloud(string text)
        {
            if (_cloud != null) Destroy(_cloud.gameObject);
            var (cl, fill) = Card(_chrome, new Vector2(100, 128), "Cloud");
            _cloud = cl;
            var t = Txt(fill, text, fontXB, 46, Ink, TextAlignmentOptions.Left);
            t.enableWordWrapping = false;
            float tw = t.GetPreferredValues(text).x;
            float w = Mathf.Min(150 + tw + 50, 1100);
            Place(cl, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-50, -190), new Vector2(w, 128));
            Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(150, 0), new Vector2(w - 170, 110));
            var sp = Img(fill, circle, Rose);
            Place(sp.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(100, 100));
            var halo = Img(fill, circle, new Color(Rose.r, Rose.g, Rose.b, 0.18f));
            Place(halo.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(68, 0), new Vector2(120, 120));
            halo.transform.SetSiblingIndex(sp.transform.GetSiblingIndex());
            var si = Img(sp.rectTransform, speaker, Color.white);
            Place(si.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56, 56));
            Loop(halo.rectTransform.DOScale(1.15f, 0.6f).SetLoops(-1, LoopType.Yoyo));
            PopIn(cl, 0.05f);
        }

        private void NextButton(float delay)
        {
            var b = Img(_content, circle, Rose);
            Place(b.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-70, 60), new Vector2(150, 150));
            var a = Img(b.rectTransform, arrow, Color.white);
            Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
            AddShadow(b.rectTransform);
            PopIn(b.rectTransform, delay);
            Loop(b.rectTransform.DOScale(1.06f, 0.7f).SetDelay(delay + 0.4f).SetLoops(-1, LoopType.Yoyo));
            Btn(b.rectTransform, Next);
        }

        private void StarsPill(RectTransform parent, Vector2 pos)
        {
            var p = Img(parent, rounded, new Color(1, 1, 1, 0.94f));
            p.type = Image.Type.Sliced; p.pixelsPerUnitMultiplier = 0.9f;
            Place(p.rectTransform, new Vector2(1, 1), new Vector2(1, 1), pos, new Vector2(240, 96));
            var i = Img(p.rectTransform, star, Color.white);
            i.preserveAspect = true;
            Place(i.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 2), new Vector2(76, 76));
            _starsIcon = i.rectTransform;
            _starsText = Txt(p.rectTransform, _stars.ToString(), fontXB, 50, Ink, TextAlignmentOptions.Center);
            Place(_starsText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(96, 0), new Vector2(130, 80));
        }

        private int _counterMax = -1, _counterVal;

        private void SetCounter(int v, int max)
        {
            _counterVal = v; _counterMax = max;
            _starsText.text = $"{v}/{max}";
        }

        private void FlyStar(Vector3 from, Action done = null)
        {
            var s = NewFx(star, new Vector2(110, 110));
            s.position = from;
            Vector3 to = _starsIcon.position;
            Vector3 mid = Vector3.Lerp(from, to, 0.5f) + Vector3.up * 260f * _root.lossyScale.y;
            DOTween.Sequence()
                .Append(s.DOScale(1.4f, 0.14f).SetEase(Ease.OutBack))
                .Append(s.DOPath(new[] { mid, to }, 0.6f, PathType.CatmullRom).SetEase(Ease.InOutQuad))
                .Join(s.DOScale(0.7f, 0.6f))
                .Join(s.DORotate(new Vector3(0, 0, 360), 0.6f, RotateMode.FastBeyond360))
                .OnComplete(() =>
                {
                    Destroy(s.gameObject);
                    if (_counterMax < 0 || _step != 3) { _stars++; _starsText.text = _stars.ToString(); }
                    _starsIcon.DOKill(true);
                    _starsIcon.DOPunchScale(Vector3.one * 0.45f, 0.35f, 6, 0.6f);
                    done?.Invoke();
                });
        }

        private void Burst(Vector3 at, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = NewFx(sparkle != null ? sparkle : star, Vector2.one * UnityEngine.Random.Range(28f, 48f));
                p.GetComponent<Image>().color = i % 2 == 0 ? Gold : Color.white;
                p.position = at;
                float ang = (i + UnityEngine.Random.value * 0.5f) / n * Mathf.PI * 2f;
                float dist = UnityEngine.Random.Range(110f, 200f) * _root.lossyScale.x;
                p.localScale = Vector3.zero;
                DOTween.Sequence().Append(p.DOScale(1f, 0.12f))
                    .Join(p.DOMove(at + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang)) * dist, 0.5f).SetEase(Ease.OutQuad))
                    .Insert(0.3f, p.DOScale(0f, 0.2f)).OnComplete(() => Destroy(p.gameObject));
            }
        }

        private void Rain(int n)
        {
            var area = _fx.rect;
            for (int i = 0; i < n; i++)
            {
                float size = UnityEngine.Random.Range(60f, 120f);
                var s = NewFx(star, new Vector2(size, size));
                s.anchoredPosition = new Vector2(UnityEngine.Random.Range(area.xMin, area.xMax), area.yMax + size);
                float delay = UnityEngine.Random.Range(0f, 1.2f), fall = UnityEngine.Random.Range(1.6f, 2.4f);
                s.DOAnchorPosY(area.yMin - size, fall).SetDelay(delay).SetEase(Ease.InQuad);
                s.DORotate(new Vector3(0, 0, UnityEngine.Random.Range(-540f, 540f)), fall, RotateMode.FastBeyond360)
                    .SetDelay(delay).OnComplete(() => Destroy(s.gameObject));
            }
        }

        private void Toast(string text)
        {
            var bg = Img(_fx, rounded, new Color(Ink.r, Ink.g, Ink.b, 0.92f));
            bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 0.9f;
            var t = Txt(bg.rectTransform, text, fontB, 36, Color.white, TextAlignmentOptions.Center);
            float w = t.GetPreferredValues(text).x + 80;
            Place(bg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(w, 90));
            Stretch(t.rectTransform);
            var cg = bg.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;
            DOTween.Sequence().Append(cg.DOFade(1, 0.2f)).AppendInterval(1.4f).Append(cg.DOFade(0, 0.3f))
                .OnComplete(() => Destroy(bg.gameObject));
        }

        private void Wiggle(RectTransform rt)
        {
            rt.DOKill(true);
            rt.DOPunchRotation(new Vector3(0, 0, 6), 0.4f, 10, 0.6f);
        }

        private void DropIn(RectTransform rt, float delay)
        {
            var home = rt.anchoredPosition;
            rt.anchoredPosition = home + new Vector2(0, 160);
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;
            rt.DOAnchorPos(home, 0.5f).SetDelay(delay).SetEase(Ease.OutBack);
            cg.DOFade(1, 0.3f).SetDelay(delay);
        }

        private static void PopIn(RectTransform rt, float delay)
        {
            rt.localScale = Vector3.zero;
            rt.DOScale(1f, 0.38f).SetDelay(delay).SetEase(Ease.OutBack, 1.6f);
        }

        private void Loop(Tween t) => _loops.Add(t);

        // ===================================================================== tiny UI kit

        private (RectTransform card, RectTransform fill) Card(RectTransform parent, Vector2 size, string name)
        {
            var card = Rt(name, parent);
            card.sizeDelta = size;
            AddShadow(card);
            var f = Img(card, rounded, Color.white);
            f.type = Image.Type.Sliced; f.pixelsPerUnitMultiplier = 0.85f;
            Stretch(f.rectTransform);
            return (card, f.rectTransform);
        }

        private void AddShadow(RectTransform rt)
        {
            var s = Img(rt, shadow, new Color(0.17f, 0.12f, 0.36f, 0.22f));
            s.type = Image.Type.Sliced;
            Stretch(s.rectTransform, -22);
            s.rectTransform.anchoredPosition = new Vector2(0, -12);
            s.transform.SetAsFirstSibling();
        }

        private RectTransform Pill(RectTransform parent, string text, Sprite icon, Color color, bool filled = false)
        {
            var p = Img(parent, rounded, filled ? color : new Color(1, 1, 1, 0.94f));
            p.type = Image.Type.Sliced; p.pixelsPerUnitMultiplier = 1.0f;
            var t = Txt(p.rectTransform, text, fontB, 32, filled ? Color.white : color, TextAlignmentOptions.Center);
            Stretch(t.rectTransform);
            if (icon != null)
            {
                var i = Img(p.rectTransform, icon, filled ? Color.white : color);
                Place(i.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(38, 38));
                t.rectTransform.offsetMin = new Vector2(54, 0);
            }
            return p.rectTransform;
        }

        private Image Cover(RectTransform parent, Sprite s)
        {
            var img = Img(parent, s, Color.white);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = s != null ? s.rect.width / s.rect.height : 16f / 9f;
            return img;
        }

        private RectTransform NewFx(Sprite s, Vector2 size)
        {
            var img = Img(_fx, s, Color.white);
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = size;
            return img.rectTransform;
        }

        private static void Btn(RectTransform rt, Action onClick)
        {
            var g = rt.GetComponent<Graphic>();
            if (g == null) { g = rt.gameObject.AddComponent<Image>(); g.color = Color.clear; }
            g.raycastTarget = true;
            var b = rt.gameObject.GetComponent<Button>() ?? rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                if (!b.interactable) return;
                onClick();
            });
        }

        private static RectTransform Rt(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        private static RectTransform Stretch(RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static Image Img(Transform parent, Sprite s, Color c)
        {
            var img = new GameObject(s != null ? s.name : "Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.rectTransform.SetParent(parent, false);
            img.sprite = s;
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        private TextMeshProUGUI Txt(Transform parent, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            var t = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(parent, false);
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        private static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
        }

        private static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }
    }
}
