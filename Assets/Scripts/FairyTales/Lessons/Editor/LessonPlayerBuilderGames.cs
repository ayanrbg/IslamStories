using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static FairyTales.Lessons.EditorTools.UI;
using TA = TMPro.TextAlignmentOptions;

namespace FairyTales.Lessons.EditorTools
{
    // The word game steps of the lesson player (plan §2.4). Same design grid as the lesson
    // steps (1920×1080), but everything stays within ±800 of the centre horizontally and
    // ±470 vertically: the canvas matches width and height halfway, so an iPad (4:3) shows
    // ~1660×1250 and a long phone ~2120×980 of it.
    //
    // No words for the child (plan §2.14): the task is said by the voice, buttons are icons,
    // the only text is the Arabic word itself (and, small, how to read it for the parent).
    public static partial class LessonPlayerBuilder
    {
        private static void BuildGameSteps(Box steps, LessonPlayerScreen s)
        {
            BuildPick(steps, s.pick);
            BuildFind(steps, s.find);
            BuildFact(steps, s.fact);
            BuildListenPick(steps, s.listenPick);
            BuildRecall(steps, s.recall);
            BuildReveal(steps, s.reveal);
            BuildLetter(steps, s.letter);
            BuildMeal(steps, s.meal);
            BuildWash(steps, s.wash);
            BuildSounds(steps, s.sounds);
            GameModeRepeat(s.repeat);
            GameModeReward(s.reward);
        }

        /// <summary>Stars that burst over any step, and the pointing hand above them.</summary>
        private static void BuildEffects(Box root, LessonPlayerScreen s)
        {
            var fx = Fill(root, "Effects");
            s.fxLayer = fx.Rt;
            s.fxStar = Img(fx, "Star", Art("reward_star"), 960, 540, 110, 110).Go.GetComponent<Image>();
            s.fxStar.gameObject.SetActive(false);
            var hand = Img(root, "Hand", Art("icon_tap"), 960, 540, 100, 100);
            hand.Rt.pivot = new Vector2(0.5f, 0.5f); // a white tap dot (the drawn finger looked bad), centred on the spot
            s.hand = hand.Rt;
            hand.Go.SetActive(false);
        }

        /// <summary>Shows <paramref name="go"/> only in games (true) or only in lessons (false).</summary>
        internal static void Mode(GameObject go, bool games) => go.AddComponent<ShowInMode>().games = games;

        private static Button MakeTappable(Box b)
        {
            var button = Clickable(b);
            button.transition = Selectable.Transition.None;
            return button;
        }

        /// <summary>A big round icon button that pops in and out with its holder.</summary>
        private static Button RoundIcon(Box p, string name, Sprite icon, Color bg, Color fg, float cx, float cy, float d,
            float scale = 0.5f, A a = A.C)
            => Icon(p, name, icon, bg, fg, cx, cy, d, a, scale, holder: true);

        // ─────────────────────────── «Кого будем учить?» ───────────────────────────

        private static void BuildPick(Box steps, PickStepView v)
        {
            var r = View(steps, "Pick");
            v.root = r.Go;
            Painted(r, "pick_sky", Pal.Hex("D7EEFF"), Pal.Hex("FFF1D2"), 0.16f);
            var safe = Safe(r);
            Img(safe, "Glow", Shapes.Radial("pickglow", new Color(1, 1, 1, 0.8f), new Color(1, 1, 1, 0)), 960, 580, 1500, 900);
            v.listen = Icon(safe, "Listen", Shapes.Speaker, Color.white, Pal.LavDeep, 1640, 200, 110, A.T, 0.5f);

            var row = Node(safe, "Row", 960, 600, 1920, 620);
            var cards = new List<ItemCard>();
            for (int i = 0; i < 3; i++)
            {
                var holder = Node(row, "Card" + (i + 1), 960 + (i - 1) * 500, 310, 440, 470);
                var c = new ItemCard { rect = holder.Rt, group = holder.Go.AddComponent<CanvasGroup>() };
                var face = Sticker(holder, "Face", 220, 235, 420, 440, 46, Color.white, 12);
                c.button = MakeTappable(face);
                c.picture = Img(face, "Picture", null, 210, 220, 370, 370).Go.GetComponent<Image>();
                var check = Circle(holder, "Check", Pal.Green, 400, 30, 100);
                Img(check, "Mark", Shapes.Check, 50, 52, 62, 62, A.C, Color.white);
                OutlineRound(check);
                c.check = check.Rt;
                check.Go.SetActive(false);
                cards.Add(c);
            }
            v.cards = cards.ToArray();
            v.spacing = 500;
        }

        // ─────────────────────────── «Найди корову!» ───────────────────────────

        private static void BuildFind(Box steps, FindStepView v)
        {
            var r = View(steps, "Find");
            v.root = r.Go;
            var scene = Fill(r, "Scene");
            v.background = AddImage(scene, null, Color.white);
            v.backgroundFit = scene.Go.AddComponent<AspectRatioFitter>();
            v.backgroundFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            v.backgroundFit.aspectRatio = 16f / 9f;

            var safe = Safe(r);
            var field = Fill(safe, "Field");
            v.field = field.Rt;
            var template = Node(field, "StickerTemplate", 200, 900, 300, 260);
            AddImage(template, null, Color.white, true).raycastTarget = true;
            v.stickerTemplate = MakeTappable(template);

            // The task without words: speaker, the animal to find, its Arabic word.
            var task = Sticker(safe, "Task", 960, 205, 560, 140, 70, Color.white, 8, A.T, 0.1f);
            v.listen = Icon(task, "Listen", Shapes.Speaker, Pal.LavSoft, Pal.LavDeep, 80, 70, 104, A.C, 0.5f);
            v.targetIcon = Img(task, "Target", null, 220, 70, 150, 120).Go.GetComponent<Image>();
            v.promptAr = Txt(task, "", FontAr, 72, Pal.LavDeep, 420, 62, 240, 120);

            var counter = Sticker(safe, "Counter", 1700, 78, 220, 92, 46, Color.white, 6, A.TR, 0.1f);
            v.counter = (RectTransform)counter.Rt.parent;
            v.counterStar = Img(counter, "Star", Art("reward_star"), 52, 46, 76, 76).Rt;
            v.counterText = Txt(counter, "0/3", FontXB, 46, Pal.Ink, 145, 46, 130, 70);

            var fx = Fill(r, "Effects");
            v.effects = fx.Rt;
            v.starTemplate = Img(fx, "Star", Art("reward_star"), 960, 540, 120, 120).Go.GetComponent<Image>();
        }

        // ─────────────────────────── «Знаешь ли ты?» ───────────────────────────

        private static void BuildFact(Box steps, FactStepView v)
        {
            var r = View(steps, "Fact");
            v.root = r.Go;
            Painted(r, "fact_bg", Pal.Hex("FFF0D9"), Pal.Hex("FFDCE6"), 0.16f);
            var safe = Safe(r);

            // Where the explainer video goes (plan §2.7.1): striped plate, camera, «ВИДЕО», its id.
            var plate = Node(safe, "VideoPlate", 560, 500, 720, 500);
            Shadow(plate, 360, 262, 720, 500, 0.16f, 14);
            // The rounded card clips the tiled stripes.
            var clip = Rect(plate, "Clip", Color.white, 360, 250, 720, 500, 56);
            clip.Go.AddComponent<Mask>().showMaskGraphic = true;
            var stripesImg = AddImage(Fill(clip, "Stripes"), Art("video_stripes"), Color.white);
            stripesImg.type = Image.Type.Tiled;
            stripesImg.pixelsPerUnitMultiplier = 1.4f;
            var inner = Rect(plate, "Inner", new Color(1, 1, 1, 0.94f), 360, 250, 620, 400, 40);
            Img(inner, "Camera", Art("icon_camera"), 310, 100, 110, 110);
            var tag = Rect(inner, "Tag", Pal.Night, 310, 200, 250, 70, 35);
            Label(Txt(tag, "", FontXB, 40, Color.white, 125, 35, 230, 60), "video");
            v.videoId = AutoSize(Txt(inner, "", FontXB, 40, Pal.Ink, 310, 280, 560, 56), 26);
            v.videoNote = AutoSize(Txt(inner, "", FontM, 26, Pal.Sub, 310, 335, 560, 44), 18);
            SketchFrame(plate, 360, 250, 720, 500, 56);
            v.sticker = Img(safe, "Sticker", null, 470, 850, 380, 320).Go.GetComponent<Image>();

            // The word card: a glowing bulb for «did you know», the Arabic word, the sura.
            var card = Sticker(safe, "FactCard", 1360, 540, 700, 560, 56, Color.white, 14);
            // In the safe area, not the card: the card's face clips its children.
            var bulb = Circle(safe, "Bulb", Pal.Yellow, 1360, 262, 120);
            Img(bulb, "Glyph", Art("glyph_bulb"), 60, 58, 70, 70, A.C, Color.white);
            OutlineRound(bulb);
            v.bulb = bulb.Rt;
            v.listen = Icon(card, "Listen", Shapes.Speaker, Pal.LavSoft, Pal.LavDeep, 610, 80, 96, A.C, 0.5f);
            v.wordAr = Txt(card, "", FontAr, 120, Pal.LavDeep, 350, 200, 620, 170);
            v.wordTranslit = AutoSize(Txt(card, "", FontB, 32, Pal.Sub, 350, 315, 600, 50), 22);
            v.sura = Txt(card, "", FontAr, 52, Pal.Ink, 350, 420, 620, 90);
            // The parent's corner: the fact in writing.
            v.parentText = Icon(card, "ParentText", Art("icon_book"), Pal.LavSoft, Color.white, 610, 485, 88, A.C, 0.66f);

            // Tapping anywhere on the written fact closes it (the ✕ is only a sign).
            var panel = Sticker(safe, "TextPanel", 1360, 540, 700, 560, 56, Pal.Hex("FFFDF6"), 14);
            v.textPanel = panel.Rt.parent.gameObject;
            v.text = AutoSize(Txt(panel, "", FontB, 36, Pal.Ink, 350, 290, 600, 420), 22);
            var cross = Circle(panel, "Close", Color.white, 640, 60, 76);
            Img(cross, "Glyph", Shapes.Cross, 38, 38, 30, 30, A.C, Pal.Sub);
            OutlineRound(cross);
            panel.Go.GetComponent<Image>().raycastTarget = true;
            v.closeText = MakeTappable(panel);
            v.textPanel.SetActive(false);

            v.next = NextArrow(safe, 1800, 975, 150, A.BR);
            PlayerHolderOff(v.next);
        }

        // ─────────────────────────── «Покажи, где бақара» ───────────────────────────

        private static void BuildListenPick(Box steps, ListenPickStepView v)
        {
            var r = View(steps, "ListenPick");
            v.root = r.Go;
            Painted(r, "listen_sky", Pal.Hex("DCEFFD"), Pal.Hex("E9E1FF"), 0.16f);
            var safe = Safe(r);

            // One big speaker: the Arabic word is the whole task.
            var ask = Node(safe, "Ask", 960, 235, 260, 260, A.T);
            v.speakerPulse = Circle(ask, "Pulse", new Color(Pal.Rose.r, Pal.Rose.g, Pal.Rose.b, 0.3f), 130, 130, 220).Rt;
            v.speaker = Icon(ask, "Speaker", Shapes.Speaker, Pal.Rose, Color.white, 130, 130, 180, A.C, 0.52f);

            var cards = new List<ItemCard>();
            for (int i = 0; i < 3; i++)
            {
                var holder = Node(safe, "Option" + (i + 1), 960 + (i - 1) * 500, 660, 480, 500);
                var c = new ItemCard { rect = holder.Rt, group = holder.Go.AddComponent<CanvasGroup>() };
                c.hintGlow = Rect(holder, "HintGlow", Pal.Yellow, 240, 256, 460, 484, 60).Go.GetComponent<Image>();
                c.correctGlow = Rect(holder, "CorrectGlow", Pal.Green, 240, 256, 460, 484, 60).Go;
                var face = Sticker(holder, "Card", 240, 250, 420, 440, 46, Color.white, 12);
                c.button = MakeTappable(face);
                c.picture = Img(face, "Picture", null, 210, 190, 360, 300).Go.GetComponent<Image>();
                // The answer's Arabic word appears here once found.
                c.caption = Txt(face, "", FontAr, 64, Pal.LavDeep, 210, 380, 390, 100);
                var check = Circle(holder, "Check", Pal.Green, 420, 30, 96);
                Img(check, "Mark", Shapes.Check, 48, 50, 60, 60, A.C, Color.white);
                OutlineRound(check);
                c.check = check.Rt;
                c.hintGlow.gameObject.SetActive(false);
                c.correctGlow.SetActive(false);
                check.Go.SetActive(false);
                cards.Add(c);
            }
            v.cards = cards.ToArray();
        }

        // ─────────────────────────── «Как это по-арабски?» ───────────────────────────

        private static void BuildRecall(Box steps, RecallStepView v)
        {
            var r = View(steps, "Recall");
            v.root = r.Go;
            Painted(r, "recall_mint", Pal.Hex("E3F6EA"), Pal.Hex("D9ECFF"), 0.16f);
            var safe = Safe(r);

            var pictureCard = Sticker(safe, "PictureCard", 600, 560, 640, 600, 56, Color.white, 14);
            v.picture = Img(pictureCard, "Picture", null, 320, 300, 560, 500).Go.GetComponent<Image>();
            v.listen = Icon(safe, "Listen", Shapes.Speaker, Pal.LavSoft, Pal.LavDeep, 880, 300, 100, A.C, 0.5f);

            // The first sound, after the bulb.
            var hint = Sticker(safe, "HintBubble", 1330, 420, 300, 220, 60, Color.white, 10);
            v.hintBubble = hint.Rt.parent.gameObject;
            v.hintText = Txt(hint, "", FontAr, 120, Pal.Rose, 150, 100, 280, 190);
            v.hintBubble.SetActive(false);

            // The answer, after the eye: the Arabic word big, how to read it small.
            var answer = Sticker(safe, "Answer", 1330, 420, 640, 280, 50, Color.white, 10);
            v.answer = answer.Rt.parent.gameObject;
            v.answerAr = Txt(answer, "", FontAr, 120, Pal.LavDeep, 300, 115, 520, 170);
            v.answerTranslit = AutoSize(Txt(answer, "", FontB, 32, Pal.Sub, 300, 235, 540, 50), 22);
            v.replay = Icon(answer, "Replay", Shapes.Speaker, Pal.LavSoft, Pal.LavDeep, 580, 60, 84, A.C, 0.5f);
            v.answer.SetActive(false);

            // Icons only: bulb (first sound) and eye (show the word), then ✓ and ↻ in their place.
            v.hint = RoundIcon(safe, "Hint", Art("glyph_bulb"), Pal.Yellow, Color.white, 1200, 760, 170, 0.5f);
            v.show = RoundIcon(safe, "Show", Art("glyph_eye"), Pal.LavDeep, Color.white, 1460, 760, 170, 0.55f);
            v.gotIt = RoundIcon(safe, "GotIt", Shapes.Check, Pal.Green, Color.white, 1200, 760, 170, 0.48f);
            v.notYet = RoundIcon(safe, "NotYet", Art("glyph_retry"), Pal.Hex("A99BE0"), Color.white, 1460, 760, 170, 0.5f);
            PlayerHolderOff(v.hint);
            PlayerHolderOff(v.show);
            PlayerHolderOff(v.gotIt);
            PlayerHolderOff(v.notYet);
        }

        // ─────────────────────────── «Потри пальчиком!» ───────────────────────────

        private const string RevealShader = "Assets/UI/Lessons/Shaders/UIReveal.shader";
        private const string RevealMat = "Assets/UI/Lessons/Shaders/Reveal.mat";

        /// <summary>The silhouette material (the view works on a copy); rerun-safe.</summary>
        private static Material RevealMaterial()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(RevealShader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(RevealMat);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, RevealMat);
            }
            m.shader = shader;
            m.SetColor("_Shadow", Pal.Hex("4E4180"));
            m.SetFloat("_Reveal", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void BuildReveal(Box steps, RevealStepView v)
        {
            var r = View(steps, "Reveal");
            v.root = r.Go;
            // The game's scene, like the find step: the animal hides where it lives.
            var scene = Fill(r, "Scene");
            v.background = AddImage(scene, null, Color.white);
            v.backgroundFit = scene.Go.AddComponent<AspectRatioFitter>();
            v.backgroundFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            v.backgroundFit.aspectRatio = 16f / 9f;

            var safe = Safe(r);
            // A soft light behind the silhouette, so it reads against any scene.
            Img(safe, "Glow", Shapes.Radial("pickglow", new Color(1, 1, 1, 0.8f), new Color(1, 1, 1, 0)), 960, 590, 1500, 1000);
            var sticker = Img(safe, "Sticker", null, 960, 590, 900, 640, A.C, Color.white, false);
            v.sticker = sticker.Go.GetComponent<Image>();
            v.sticker.material = RevealMaterial();
            v.shadow = Pal.Hex("4E4180");
            // One band across the middle shows about half: the child rubs on a bit longer.
            v.enough = 0.65f;

            var pad = Node(safe, "Pad", 960, 590, 1500, 940);
            AddImage(pad, null, new Color(1, 1, 1, 0)).raycastTarget = true;
            v.pad = pad.Go.AddComponent<TracePad>();

            var hand = Img(safe, "Hand", Art("icon_tap"), 960, 590, 100, 100);
            hand.Rt.pivot = new Vector2(0.5f, 0.5f); // a white tap dot (the drawn finger looked bad), centred on the spot
            v.hand = hand.Rt;
            hand.Go.SetActive(false);
            v.listen = Icon(safe, "Listen", Shapes.Speaker, Color.white, Pal.LavDeep, 1640, 200, 110, A.T, 0.5f);
        }

        // ─────────────────────────── «Дастархан»: трапеза ───────────────────────────

        private static void BuildMeal(Box steps, MealStepView v)
        {
            var r = View(steps, "Meal");
            v.root = r.Go;
            // The game's room; the dastarkhan cloth fills its bottom quarter.
            var scene = Fill(r, "Scene");
            v.background = AddImage(scene, null, Color.white);
            v.backgroundFit = scene.Go.AddComponent<AspectRatioFitter>();
            v.backgroundFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            v.backgroundFit.aspectRatio = 16f / 9f;

            // The kitchen of the cooking, over the room and behind the child.
            var kitchen = Fill(r, "Kitchen");
            v.cook.kitchen = kitchen.Go.AddComponent<CanvasGroup>();
            v.cook.kitchen.blocksRaycasts = false;
            var kitchenBg = Fill(kitchen, "Background");
            v.cook.background = AddImage(kitchenBg, null, Color.white);
            v.cook.backgroundFit = kitchenBg.Go.AddComponent<AspectRatioFitter>();
            v.cook.backgroundFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            v.cook.backgroundFit.aspectRatio = 16f / 9f;

            var safe = Safe(r);
            // The child, with their own face, at the cloth on the left.
            v.child = (RectTransform)AvatarScreenBuilder.Avatar(safe, "Child", AvatarPerson.Child, 300, 640, 420, 700, A.BL).transform;

            // «I'm hungry»: a thought cloud with an empty plate, little puffs down to the head.
            var thought = Node(safe, "Thought", 690, 320, 300, 230);
            v.thought = thought.Rt;
            Img(thought, "Puff1", Shapes.Circle, 40, 200, 34, 34, A.C, Color.white);
            Img(thought, "Puff2", Shapes.Circle, 80, 165, 52, 52, A.C, Color.white);
            Img(thought, "Cloud", Shapes.Circle, 175, 95, 250, 180, A.C, Color.white, false);
            Img(thought, "CloudL", Shapes.Circle, 95, 105, 120, 110, A.C, Color.white, false);
            Img(thought, "CloudR", Shapes.Circle, 255, 105, 120, 110, A.C, Color.white, false);
            v.thoughtPlate = Img(thought, "Plate", null, 175, 100, 150, 140).Go.GetComponent<Image>();

            // Plates and food: one group, hidden while the child cooks.
            var room = Fill(safe, "Room");
            v.room = room.Go.AddComponent<CanvasGroup>();
            Img(room, "Glow", Shapes.Radial("pickglow", new Color(1, 1, 1, 0.6f), new Color(1, 1, 1, 0)), 1080, 870, 700, 360);
            // The plate lies on the dastarkhan cloth, the food around it; the baursaks' plate beside it.
            v.plate = Img(room, "Plate", null, 1080, 870, 330, 300).Go.GetComponent<Image>();
            v.plate2 = Img(room, "Plate2", null, 1460, 870, 330, 300).Go.GetComponent<Image>();

            // Food on the cloth; a dragged food moves above everything here.
            var table = Fill(room, "Table");
            v.table = table.Rt;
            var template = Node(table, "FoodTemplate", 960, 540, 210, 210);
            AddImage(template, null, Color.white, true).raycastTarget = true;
            template.Go.AddComponent<TracePad>();
            v.foodTemplate = template.Go.GetComponent<Image>();
            v.foodSize = 170;
            v.spacing = 180;
            v.rowY = 10;

            BuildCook(safe, v.cook);

            // The two phrases, the only words on screen, in Arabic; the ring fills as the child says it.
            v.bismillah = Phrase(safe, "Bismillah", "بِسْمِ اللَّهِ", out v.bismillahRing);
            v.alhamdu = Phrase(safe, "Alhamdu", "الْحَمْدُ لِلَّهِ", out v.alhamduRing);
            v.listen = Icon(safe, "Listen", Shapes.Speaker, Color.white, Pal.LavDeep, 1640, 200, 110, A.T, 0.5f);
        }

        /// <summary>The cooking things over the kitchen; MealCook sizes and places them for the screen.</summary>
        private static void BuildCook(Box safe, MealCook c)
        {
            var stage = Fill(safe, "Cook");
            c.stage = stage.Rt;
            c.stageGroup = stage.Go.AddComponent<CanvasGroup>();
            c.front = Img(stage, "TableFront", null, 960, 900, 1920, 300, A.C, Color.white, false).Go.GetComponent<Image>();
            Image Thing(string name) => Img(stage, name, null, 960, 540, 300, 300).Go.GetComponent<Image>();
            c.board = Thing("Board");
            c.sheet = Thing("Sheet");
            c.dough = Thing("Dough");
            c.kazan = Thing("Kazan");
            c.serve = Thing("Plate");

            // The dashed lines to cut along and the cuts.
            RectTransform Guide(string name, bool vertical)
            {
                var g = Node(stage, name, 960, 540, vertical ? 18 : 460, vertical ? 270 : 18);
                int n = vertical ? 4 : 10;
                for (int i = 0; i < n; i++)
                {
                    var dash = Img(g, "Dash", Shapes.Rounded, 0, 0, vertical ? 14 : 28, vertical ? 26 : 14, A.C, Pal.LavDeep, false);
                    var rt = dash.Rt;
                    float t = (i + 0.5f) / n;
                    rt.anchorMin = rt.anchorMax = vertical ? new Vector2(0.5f, t) : new Vector2(t, 0.5f);
                    rt.anchoredPosition = Vector2.zero;
                    var img = dash.Go.GetComponent<Image>();
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = Shapes.RoundedRadius / 7f;
                }
                return g.Rt;
            }
            c.guideV = Guide("GuideV", true);
            c.guideH = Guide("GuideH", false);
            Image Cut(string name) => Img(stage, name, null, 960, 540, 12, 12, A.C, Pal.Hex("B48A55"), false).Go.GetComponent<Image>();
            c.cutV = Cut("CutV");
            c.cutH = Cut("CutH");

            var piece = Img(stage, "PieceTemplate", null, 960, 540, 150, 150);
            Img(piece, "Sugar", null, 75, 75, 150, 150, A.Fill);
            c.pieceTemplate = piece.Go.GetComponent<Image>();
            c.pin = Thing("Pin");
            c.sieve = Thing("Sieve");
            var fx = Fill(stage, "Fx");
            c.fx = fx.Rt;
            c.dotTemplate = Img(fx, "Dot", Shapes.Circle, 960, 540, 20, 20, A.C, Color.white, false).Go.GetComponent<Image>();

            // Every touch on the stage; the things under it don't catch the pointer.
            var pad = Fill(stage, "Pad");
            AddImage(pad, null, new Color(1, 1, 1, 0)).raycastTarget = true;
            c.pad = pad.Go.AddComponent<TracePad>();
        }

        // ─────────────────────────── «Чистота»: покажи у себя, умывание ───────────────────────────

        private static void BuildWash(Box steps, WashStepView v)
        {
            var r = View(steps, "Wash");
            v.root = r.Go;
            // The game's bathroom.
            var scene = Fill(r, "Scene");
            v.background = AddImage(scene, null, Color.white);
            v.backgroundFit = scene.Go.AddComponent<AspectRatioFitter>();
            v.backgroundFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            v.backgroundFit.aspectRatio = 16f / 9f;

            var safe = Safe(r);
            // WashStepView sizes and places everything on the stage for the screen.
            var stage = Fill(safe, "Stage");
            v.stage = stage.Rt;
            v.child = (RectTransform)AvatarScreenBuilder.Avatar(stage, "Child", AvatarPerson.Child, 600, 560, 520, 900).transform;
            Image Thing(string name) => Img(stage, name, null, 960, 540, 300, 300).Go.GetComponent<Image>();
            // The kumgan stands in its basin: the basin's front rim over its foot.
            v.kumgan = Thing("Kumgan");
            v.basin = Thing("Basin");
            v.dish = Thing("Dish");
            v.soap = Thing("Soap");
            v.towel = Thing("Towel");
            // The word's card: a white disc with a drawn rim, the sticker in it.
            var card = Circle(stage, "StickerCard", Color.white, 960, 540, 300);
            OutlineRound(card);
            v.stickerCard = card.Rt;
            v.sticker = Img(card, "Sticker", null, 150, 150, 220, 220).Go.GetComponent<Image>();
            // Rounded ends: the stream of water from the spout.
            var stream = Img(stage, "Stream", Shapes.Rounded, 960, 540, 20, 10, A.C, Color.white, false).Go.GetComponent<Image>();
            stream.type = Image.Type.Sliced;
            stream.pixelsPerUnitMultiplier = Shapes.RoundedRadius / 10f;
            v.stream = stream;

            var fx = Fill(stage, "Fx");
            v.fx = fx.Rt;
            v.dotTemplate = Img(fx, "Dot", Shapes.Circle, 960, 540, 20, 20, A.C, Color.white, false).Go.GetComponent<Image>();
            v.sparkleTemplate = Img(fx, "Sparkle", Shapes.Sparkle, 960, 540, 40, 40, A.C, Color.white, false).Go.GetComponent<Image>();
            // A soap bubble: a milky disc with a soft lilac rim and a highlight.
            var bubble = Img(fx, "Bubble", Shapes.Circle, 960, 540, 60, 60, A.C, new Color(1f, 1f, 1f, 0.78f), false);
            Place(Img(bubble, "Rim", Shapes.Ring, 30, 30, 60, 60, A.C, new Color(0.72f, 0.66f, 0.95f, 0.9f), false).Rt, bubble, A.Fill, 30, 30, 60, 60);
            var shine = Img(bubble, "Shine", Shapes.Circle, 20, 20, 16, 16, A.C, Color.white, false);
            // Stretches with the bubble, whatever size it is given.
            shine.Rt.anchorMin = new Vector2(0.22f, 0.56f);
            shine.Rt.anchorMax = new Vector2(0.42f, 0.76f);
            shine.Rt.offsetMin = shine.Rt.offsetMax = Vector2.zero;
            v.bubbleTemplate = bubble.Go.GetComponent<Image>();
            v.marker = Node(stage, "Marker", 960, 540, 10, 10).Rt;

            // Every touch on the stage; the things under it don't catch the pointer.
            var pad = Fill(stage, "Pad");
            AddImage(pad, null, new Color(1, 1, 1, 0)).raycastTarget = true;
            v.pad = pad.Go.AddComponent<TracePad>();

            v.bismillah = Phrase(safe, "Bismillah", "بِسْمِ اللَّهِ", out v.bismillahRing);
            v.listen = Icon(safe, "Listen", Shapes.Speaker, Color.white, Pal.LavDeep, 1640, 200, 110, A.T, 0.5f);
        }

        // ─────────────────────────── «Звуки животных» ───────────────────────────

        private static void BuildSounds(Box steps, SoundsStepView v)
        {
            var r = View(steps, "Sounds");
            v.root = r.Go;
            // The steppe, its ground kept in view on any screen.
            var scene = Fill(r, "Scene");
            v.background = AddImage(scene, null, Color.white);
            v.backgroundFit = scene.Go.AddComponent<AspectRatioFitter>();
            v.backgroundFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            v.backgroundFit.aspectRatio = 16f / 9f;
            scene.Rt.pivot = new Vector2(0.5f, 0f);

            var safe = Safe(r);
            // SoundsStepView places the stacks and the animals on the stage for the screen.
            var stage = Fill(safe, "Stage");
            v.stage = stage.Rt;
            Button Template(string name)
            {
                var b = Node(stage, name, 960, 540, 300, 300);
                var img = AddImage(b, null, Color.white, true);
                img.raycastTarget = true;
                return MakeTappable(b);
            }
            v.animalTemplate = Template("AnimalTemplate");
            v.hayTemplate = Template("HayTemplate");
            // Sparkles over everything on the stage, on the same centre-anchored grid.
            var fx = Node(stage, "Fx", 960, 540, 10, 10);
            v.fx = fx.Rt;
            v.sparkleTemplate = Img(fx, "Sparkle", Shapes.Sparkle, 5, 5, 40, 40, A.C, Color.white, false).Go.GetComponent<Image>();
            v.listen = Icon(safe, "Listen", Shapes.Speaker, Color.white, Pal.LavDeep, 1640, 200, 110, A.T, 0.5f);
        }

        /// <summary>A tappable Arabic phrase bubble with a microphone ring (its holder pops in and out).</summary>
        private static Button Phrase(Box safe, string name, string arabic, out Image ring)
        {
            var face = Sticker(safe, name + "Holder", 960, 330, 720, 190, 95, Color.white, 10);
            var mic = Circle(face, "Mic", Pal.LavSoft, 95, 95, 130);
            var r = Img(mic, "Ring", Shapes.Ring, 65, 65, 150, 150, A.C, Pal.Green, false);
            ring = r.Go.GetComponent<Image>();
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillAmount = 0f;
            Img(mic, "Icon", Art("icon_mic"), 65, 65, 80, 80);
            Txt(face, arabic, FontAr, 96, Pal.LavDeep, 430, 88, 540, 170);
            return MakeTappable(face);
        }

        // ─────────────────────────── «Обведи первую букву» ───────────────────────────

        private static void BuildLetter(Box steps, LetterStepView v)
        {
            var r = View(steps, "Letter");
            v.root = r.Go;
            Painted(r, "letter_bg", Pal.Hex("FFF3DC"), Pal.Hex("E6E0FF"), 0.16f);
            var safe = Safe(r);

            // The animal and its word on the left: the letter is where the word starts.
            Img(safe, "Glow", Shapes.Radial("pickglow", new Color(1, 1, 1, 0.8f), new Color(1, 1, 1, 0)), 480, 560, 900, 800);
            v.picture = Img(safe, "Picture", null, 480, 500, 560, 480).Go.GetComponent<Image>();
            var wordCard = Sticker(safe, "Word", 480, 850, 440, 150, 60, Color.white, 8);
            v.word = Txt(wordCard, "", FontAr, 90, Pal.LavDeep, 220, 68, 400, 140);

            // The letter card, and the letter box over it (not inside: the card's face clips).
            const float cx = 1250, cy = 565, box = 640;
            var card = Sticker(safe, "LetterCard", cx, cy, 740, 740, 60, Color.white, 12);
            v.card = (RectTransform)card.Rt.parent;

            var pad = Node(safe, "Pad", cx, cy, 1000, 960);
            AddImage(pad, null, new Color(1, 1, 1, 0)).raycastTarget = true;
            v.pad = pad.Go.AddComponent<TracePad>();

            var letterBox = Img(safe, "Glyph", null, cx, cy, box, box, A.C, Color.white, false);
            v.glyph = letterBox.Go.GetComponent<Image>();
            RawImage Layer(string name)
            {
                var b = Fill(letterBox, name);
                var img = b.Go.AddComponent<RawImage>();
                img.raycastTarget = false;
                return img;
            }
            v.guide = Layer("Guide");
            v.ink = Layer("Ink");

            // Where a dot goes: a lavender ring with a yellow middle to tap. Stretches with its holder.
            var mark = Circle(letterBox, "DotMark", Pal.LavDeep, box / 2, box / 2, 100);
            var hole = Circle(mark, "Hole", Color.white, 50, 50, 76);
            Place(hole.Rt, mark, A.Fill, 50, 50, 76, 76);
            var core = Circle(mark, "Core", Pal.Yellow, 50, 50, 44);
            Place(core.Rt, mark, A.Fill, 50, 50, 44, 44);
            v.dotMarkTemplate = mark.Rt;

            var dot = Circle(letterBox, "Dot", Pal.Green, box / 2, box / 2, 62);
            Circle(dot, "Core", Color.white, 31, 31, 24);
            OutlineRound(dot);
            v.dot = dot.Rt;
            var hand = Img(letterBox, "Hand", Art("icon_tap"), box / 2, box / 2, 100, 100);
            hand.Rt.pivot = new Vector2(0.5f, 0.5f); // a white tap dot (the drawn finger looked bad), centred on the spot
            v.hand = hand.Rt;
            hand.Go.SetActive(false);

            v.listen = Icon(safe, "Listen", Shapes.Speaker, Pal.LavSoft, Pal.LavDeep, cx + 330, cy - 330, 100, A.C, 0.5f);
            v.glyphIdle = Pal.Hex("E9E2FF");
            v.glyphDone = Pal.Rose;
            v.guideColor = new Color(Pal.LavDeep.r, Pal.LavDeep.g, Pal.LavDeep.b, 0.8f);
            v.inkColor = Pal.Rose;
        }

        // ─────────────────────────── shared steps in game mode ───────────────────────────

        /// <summary>«Повтори» in a game: captions off, icon twins on.</summary>
        private static void GameModeRepeat(RepeatStepView v)
        {
            Mode(v.introBubble.gameObject, false);
            Mode(v.introChildName.gameObject, false);
            Mode(LessonPlayerScreen.Holder(v.watch), false);
            Mode(v.hint.gameObject, false);
            Mode(v.meHint.gameObject, false);
            Mode(v.meLabel.transform.parent.gameObject, false);
            Mode(v.praise.gameObject, false);
            foreach (var l in v.listenBar.GetComponentsInChildren<LessonLabel>(true))
                if (l.key == "repeat_listen") Mode(l.gameObject, false);
            Mode(LessonPlayerScreen.Holder(v.said), false);

            var introSafe = new Box { Rt = (RectTransform)v.intro.transform.Find("Safe"), W = 1920, H = 1080 };
            v.watchIcon = RoundIcon(introSafe, "WatchIcon", Shapes.Triangle, Pal.Rose, Color.white, 960, 960, 150, 0.42f, A.B);
            Mode(LessonPlayerScreen.Holder(v.watchIcon), true);
            PlayerHolderOff(v.watchIcon);

            var saidHolder = (RectTransform)LessonPlayerScreen.Holder(v.said).transform;
            var bottom = new Box { Rt = (RectTransform)saidHolder.parent, W = 1920, H = 300 };
            v.saidIcon = RoundIcon(bottom, "SaidIcon", Shapes.Check, Pal.Green, Color.white, 1460, 160, 150, 0.48f);
            Mode(LessonPlayerScreen.Holder(v.saidIcon), true);
            PlayerHolderOff(v.saidIcon);
        }

        /// <summary>The reward in a game: no title, icon buttons for the Tree and home.</summary>
        private static void GameModeReward(RewardStepView v)
        {
            Mode(v.title.gameObject, false);
            Mode(v.again.gameObject, false);
            var buttons = (RectTransform)LessonPlayerScreen.Holder(v.home).transform.parent;
            Mode(buttons.gameObject, false);
            var parent = new Box { Rt = (RectTransform)buttons.parent, W = 1920, H = 1080 };
            var icons = Node(parent, "IconButtons", 960, 975, 600, 200, A.B);
            Mode(icons.Go, true);
            v.treeIcon = RoundIcon(icons, "TreeIcon", Art("tree_full"), Color.white, Color.white, 170, 100, 170, 0.8f);
            v.homeIcon = RoundIcon(icons, "HomeIcon", Shapes.Home, Pal.Rose, Color.white, 430, 100, 170, 0.5f);

            // Where the title was: a disc per word of the session, each sends its star to the chip.
            var words = Node(parent, "Words", 960, 572, 1300, 150);
            Mode(words.Go, true);
            v.words = words.Rt;
            const float d = 140;
            var disc = Node(words, "WordTemplate", 650, 75, d, d);
            Shadow(disc, d / 2, d / 2, d * 0.8f, d * 0.8f, 0.18f, 8);
            var face = Circle(disc, "Face", Color.white, d / 2, d / 2, d);
            OutlineRound(face);
            Img(disc, "Picture", null, d / 2, d / 2, d * 0.78f, d * 0.78f);
            v.wordTemplate = disc.Rt;
            disc.Go.SetActive(false);
        }
    }
}
