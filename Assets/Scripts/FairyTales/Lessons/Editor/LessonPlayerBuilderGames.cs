using System.Collections.Generic;
using TMPro;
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
    public static partial class LessonPlayerBuilder
    {
        private static void BuildGameSteps(Box steps, LessonPlayerScreen s)
        {
            BuildPick(steps, s.pick);
            BuildFind(steps, s.find);
            BuildFact(steps, s.fact);
            BuildListenPick(steps, s.listenPick);
            BuildRecall(steps, s.recall);
        }

        private static Button MakeTappable(Box b)
        {
            var button = Clickable(b);
            button.transition = Selectable.Transition.None;
            return button;
        }

        // ─────────────────────────── «Кого будем учить?» ───────────────────────────

        private static void BuildPick(Box steps, PickStepView v)
        {
            var r = View(steps, "Pick");
            v.root = r.Go;
            Painted(r, "pick_sky", Pal.Hex("D7EEFF"), Pal.Hex("FFF1D2"), 0.16f);
            var safe = Safe(r);
            Img(safe, "Glow", Shapes.Radial("pickglow", new Color(1, 1, 1, 0.8f), new Color(1, 1, 1, 0)), 960, 620, 1500, 900);
            v.title = AutoSize(Txt(safe, "", FontXB, 60, Pal.Ink, 960, 200, 1200, 100, TA.Center, A.T), 40);
            v.listen = Icon(safe, "Listen", Shapes.Speaker, Color.white, Pal.LavDeep, 1640, 200, 96, A.T, 0.5f);

            var row = Node(safe, "Row", 960, 620, 1920, 620);
            var cards = new List<ItemCard>();
            for (int i = 0; i < 3; i++)
            {
                var holder = Node(row, "Card" + (i + 1), 960 + (i - 1) * 500, 310, 440, 520);
                var c = new ItemCard { rect = holder.Rt, group = holder.Go.AddComponent<CanvasGroup>() };
                var face = Sticker(holder, "Face", 220, 250, 420, 480, 46, Color.white, 12);
                c.button = MakeTappable(face);
                c.picture = Img(face, "Picture", null, 210, 205, 360, 330).Go.GetComponent<Image>();
                c.caption = AutoSize(Txt(face, "", FontXB, 42, Pal.Ink, 210, 418, 380, 70), 28);
                var check = Circle(holder, "Check", Pal.Green, 400, 40, 100);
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

            // The task under the step capsule: speaker, «Найди корову!», the Arabic word, how to read it.
            var task = Sticker(safe, "Task", 960, 200, 1000, 128, 64, Color.white, 8, A.T, 0.1f);
            v.listen = Icon(task, "Listen", Shapes.Speaker, Pal.LavSoft, Pal.LavDeep, 72, 64, 96, A.C, 0.5f);
            v.prompt = AutoSize(Txt(task, "", FontXB, 46, Pal.Ink, 360, 62, 420, 100, TA.Left), 28);
            v.promptAr = Txt(task, "", FontAr, 66, Pal.LavDeep, 690, 56, 200, 110);
            v.promptTranslit = AutoSize(Txt(task, "", FontXB, 42, Pal.Rose, 880, 62, 190, 80, TA.Left), 26);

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

            var card = Sticker(safe, "FactCard", 1360, 540, 740, 640, 56, Color.white, 14);
            v.title = AutoSize(Txt(card, "", FontXB, 44, Pal.Rose, 330, 66, 540, 60), 30);
            v.listen = Icon(card, "Listen", Shapes.Speaker, Pal.LavSoft, Pal.LavDeep, 662, 66, 90, A.C, 0.5f);
            v.wordAr = Txt(card, "", FontAr, 84, Pal.LavDeep, 370, 172, 660, 120);
            v.wordTranslit = AutoSize(Txt(card, "", FontXB, 38, Pal.Ink, 370, 254, 660, 56), 26);
            v.text = AutoSize(Txt(card, "", FontB, 36, Pal.Ink, 370, 405, 640, 210), 24);
            v.sura = Txt(card, "", FontAr, 46, Pal.Sub, 370, 560, 640, 80);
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

            var ask = Node(safe, "Ask", 960, 225, 820, 170, A.T);
            v.speakerPulse = Circle(ask, "Pulse", new Color(Pal.Rose.r, Pal.Rose.g, Pal.Rose.b, 0.3f), 110, 85, 170).Rt;
            v.speaker = Icon(ask, "Speaker", Shapes.Speaker, Pal.Rose, Color.white, 110, 85, 140, A.C, 0.5f);
            v.prompt = AutoSize(Txt(ask, "", FontXB, 50, Pal.Ink, 500, 52, 580, 70, TA.Left), 32);
            v.translit = AutoSize(Txt(ask, "", FontXB, 64, Pal.LavDeep, 500, 122, 580, 80, TA.Left), 40);

            var cards = new List<ItemCard>();
            for (int i = 0; i < 3; i++)
            {
                var holder = Node(safe, "Option" + (i + 1), 960 + (i - 1) * 500, 640, 480, 520);
                var c = new ItemCard { rect = holder.Rt, group = holder.Go.AddComponent<CanvasGroup>() };
                c.hintGlow = Rect(holder, "HintGlow", Pal.Yellow, 240, 266, 460, 504, 60).Go.GetComponent<Image>();
                c.correctGlow = Rect(holder, "CorrectGlow", Pal.Green, 240, 266, 460, 504, 60).Go;
                var face = Sticker(holder, "Card", 240, 260, 420, 460, 46, Color.white, 12);
                c.button = MakeTappable(face);
                c.picture = Img(face, "Picture", null, 210, 200, 360, 320).Go.GetComponent<Image>();
                c.caption = AutoSize(Txt(face, "", FontXB, 36, Pal.Ink, 210, 405, 390, 70), 24);
                var check = Circle(holder, "Check", Pal.Green, 420, 40, 96);
                Img(check, "Mark", Shapes.Check, 48, 50, 60, 60, A.C, Color.white);
                OutlineRound(check);
                c.check = check.Rt;
                c.hintGlow.gameObject.SetActive(false);
                c.correctGlow.SetActive(false);
                check.Go.SetActive(false);
                cards.Add(c);
            }
            v.cards = cards.ToArray();

            var toast = Rect(safe, "Toast", Pal.Green, 960, 985, 620, 100, 50, A.B);
            v.toast = toast.Rt;
            v.toastBg = toast.Go.GetComponent<Image>();
            v.toastText = AutoSize(Txt(toast, "", FontXB, 44, Color.white, 310, 48, 580, 86), 28);
            Outline(toast, 50);
            v.toastCorrect = Pal.Green;
            v.toastTry = Pal.LavDeep;
            toast.Go.SetActive(false);
        }

        // ─────────────────────────── «Как это по-арабски?» ───────────────────────────

        private static void BuildRecall(Box steps, RecallStepView v)
        {
            var r = View(steps, "Recall");
            v.root = r.Go;
            Painted(r, "recall_mint", Pal.Hex("E3F6EA"), Pal.Hex("D9ECFF"), 0.16f);
            var safe = Safe(r);

            var pictureCard = Sticker(safe, "PictureCard", 600, 580, 640, 600, 56, Color.white, 14);
            v.picture = Img(pictureCard, "Picture", null, 320, 300, 560, 500).Go.GetComponent<Image>();

            v.prompt = AutoSize(Txt(safe, "", FontXB, 54, Pal.Ink, 1320, 300, 640, 130), 34);
            v.listen = Icon(safe, "Listen", Shapes.Speaker, Color.white, Pal.LavDeep, 1720, 300, 92, A.C, 0.5f);
            v.hintText = Txt(safe, "", FontXB, 130, Pal.Rose, 1320, 470, 400, 160);
            v.check = Raised(safe, "Show", "recall_show", Pal.Rose, 1320, 640, 420, 110, A.C, null, 44);
            v.hint = Raised(safe, "Hint", "recall_hint", Color.white, 1320, 790, 360, 96, A.C, Pal.Ink, 38);

            var answer = Sticker(safe, "Answer", 1340, 490, 660, 250, 50, Color.white, 10);
            v.answer = answer.Rt.parent.gameObject;
            v.answerAr = Txt(answer, "", FontAr, 100, Pal.LavDeep, 300, 98, 520, 140);
            v.answerTranslit = AutoSize(Txt(answer, "", FontXB, 42, Pal.Ink, 300, 200, 540, 60), 28);
            v.replay = Icon(answer, "Replay", Shapes.Speaker, Pal.LavSoft, Pal.LavDeep, 590, 70, 84, A.C, 0.5f);

            v.question = AutoSize(Txt(safe, "", FontXB, 46, Pal.Ink, 1340, 680, 640, 70), 30);
            v.gotIt = Raised(safe, "GotIt", "recall_got", Pal.Green, 1180, 820, 340, 110, A.C, null, 40);
            v.notYet = Raised(safe, "NotYet", "recall_not", Color.white, 1520, 820, 300, 110, A.C, Pal.Ink, 38);

            v.answer.SetActive(false);
            v.question.gameObject.SetActive(false);
            PlayerHolderOff(v.check);
            PlayerHolderOff(v.hint);
            PlayerHolderOff(v.gotIt);
            PlayerHolderOff(v.notYet);
        }
    }
}
