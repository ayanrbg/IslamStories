using UnityEditor;
using UnityEngine;
using static FairyTales.Lessons.EditorTools.UI;
using TA = TMPro.TextAlignmentOptions;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// The tale screens (library, tale card, reading) redrawn in the lessons' sticker look,
    /// so going from a lesson to a tale is no jump in style. The tales and their pictures
    /// stay exactly as they are: only the frames, buttons and backgrounds change. Real
    /// covers and a real komar page (copied into Art/TalesMock) stand in for server content.
    /// </summary>
    public static partial class LessonDesignScreens
    {
        private const string TalesMockDir = ArtDir + "/TalesMock";

        private static Sprite TArt(string name)
        {
            var key = "tales/" + name;
            if (ArtCache.TryGetValue(key, out var s) && s != null) return s;
            var path = $"{TalesMockDir}/{name}.jpg";
            if (AssetImporter.GetAtPath(path) is TextureImporter ti
                && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
                Shapes.Import(path, 0, 2048, compress: true);
            s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning($"[LessonDesign] no tale art '{name}'");
            ArtCache[key] = s;
            return s;
        }

        /// <summary>Dusk: the evening of the lessons' day palette, still light and crayon-papered.</summary>
        private static void Dusk(Box r)
        {
            Painted(r, "dusk_lav_rose", Pal.Hex("CBC8FF"), Pal.Hex("FFE0EA"), 0.14f);
            var rnd = new System.Random(5);
            var stars = Fill(r, "Stars");
            for (int i = 0; i < 14; i++)
                Sparkle(stars, 80 + (float)rnd.NextDouble() * 1760, 40 + (float)rnd.NextDouble() * 260,
                    12 + rnd.Next(16), A.C, new Color(1, 0.97f, 0.85f, 0.55f + (float)rnd.NextDouble() * 0.4f));
        }

        /// <summary>A tale cover as a sticker tile, its title under it (titles are long, so not in the tile).</summary>
        private static void TaleTile(Box r, string cover, string title, float cx, float cy, bool locked = false,
            bool play = false, bool gift = false)
        {
            const float w = 360, h = 390;
            Tile(r, title, cx, cy, w, h, Pal.Hex("D3C6FA"), TArt(cover), true, A.C, 46, null, 30, locked, play);
            var t = Txt(r, title, FontXB, 30, Pal.Ink, cx - 30, cy + h / 2 + 78, w - 40, 84);
            t.lineSpacing = -12;
            if (!gift) return;
            var ribbon = Rect(r, "Gift", Pal.Rose, cx - 40, cy - h / 2 + 10, 240, 60, 30);
            Txt(ribbon, "В подарок!", FontXB, 28, Color.white, 120, 29, 240, 60);
            Img(r, "GiftBox", AppSprite("Assets/UI/gift-box 1.png"), cx + 118, cy - h / 2 - 2, 120, 120);
        }

        /// <summary>«Сказки»: covers as sticker tiles in rows, on the dusk background. Scrolls down.</summary>
        private static void S_TalesLibrary(Box r)
        {
            Dusk(r);
            IconButton(r, "Home", Shapes.Home, Color.white, Pal.MintDark, 96, 92, 112, A.TL, 0.5f);
            BandTitle(r, "Сказки для Айши", 196, 92, 56);
            Button(r, "Открыть все сказки", Pal.LavDeep, 1540, 92, 520, 86, A.TR, null, 32, Shapes.Lock);

            TaleTile(r, "tcover_komar", "Комар — творение Аллаха", 330, 395, play: true);
            TaleTile(r, "tcover_noah_ark", "Ковчег Нуха", 750, 395, gift: true);
            TaleTile(r, "tcover_ramadan_moon", "Луна Рамадана", 1170, 395, locked: true);
            TaleTile(r, "tcover_firefly_nur", "Светлячок Нур", 1590, 395, locked: true);

            TaleTile(r, "tcover_warm_bread", "Тёплый хлеб", 330, 935, locked: true);
            TaleTile(r, "tcover_camel_tear", "Слеза верблюда", 750, 935, locked: true);
            TaleTile(r, "tcover_prayer_lamp", "Лампа молитвы", 1170, 935, locked: true);
            TaleTile(r, "tcover_dua_garden", "Сад дуа", 1590, 935, locked: true);
        }

        /// <summary>Round choice with a caption under it; the chosen one gets a rose ring and a tick.</summary>
        private static void VoiceChoice(Box r, float cx, float cy, string caption, bool chosen, System.Func<Box, Box> face)
        {
            if (chosen) Circle(r, "Chosen", Pal.Rose, cx, cy, 178);
            Circle(r, "Rim", Color.white, cx, cy, 160);
            var f = face(r);
            OutlineRound(f);
            Txt(r, caption, FontXB, 30, chosen ? Pal.RoseDark : Pal.Ink, cx, cy + 122, 260, 60);
            if (chosen) Check(r, cx + 58, cy - 58, 56, Pal.Rose);
        }

        /// <summary>The tale card: the cover big on the left, «Слушать» first, who reads it below.</summary>
        private static void S_TaleDetail(Box r)
        {
            Dusk(r);
            IconButton(r, "Back", Shapes.Arrow, Color.white, Pal.Sub, 96, 92, 112, A.TL, 0.42f);

            Tile(r, "Cover", 560, 585, 600, 650, Pal.Hex("D3C6FA"), TArt("tcover_komar"), true, A.C, 60);
            Sparkle(r, 230, 250, 44, A.C, Pal.Hex("FFC94A"));
            Sparkle(r, 890, 940, 36, A.C, Pal.Hex("FFC94A"));

            Txt(r, "Комар — творение Аллаха", FontXB, 66, Pal.Ink, 1400, 270, 840, 170, TA.Left);
            Txt(r, "Сказка с именем Айши · 7 минут", FontM, 34, Pal.Sub, 1400, 380, 840, 60, TA.Left);

            Button(r, "Слушать", Pal.Rose, 1180, 530, 400, 124, A.C, null, 48, Shapes.Speaker);
            Button(r, "Читать", Color.white, 1610, 530, 360, 124, A.C, Pal.Ink, 46);

            Txt(r, "Кто читает", FontXB, 34, Pal.Sub, 1400, 690, 840, 60, TA.Left);
            VoiceChoice(r, 1090, 830, "Диктор", true,
                p => { var c = Circle(p, "Narrator", Pal.Hex("A9DCF6"), 1090, 830, 148); Img(c, "Icon", Shapes.Speaker, 74, 74, 70, 70, A.C, Pal.Ink); return c; });
            VoiceChoice(r, 1340, 830, "Дикторша", false,
                p => { var c = Circle(p, "Narratress", Pal.Hex("FFC2D3"), 1340, 830, 148); Img(c, "Icon", Shapes.Speaker, 74, 74, 70, 70, A.C, Pal.Ink); return c; });
            VoiceChoice(r, 1590, 830, "Мама", false,
                p => Bust(p, "Mom", Art("char_mom"), 1590, 830, 148, Pal.Hex("FFE3CF"), 0.17f, 1.5f));
        }

        /// <summary>A round button with a «list» glyph drawn from three bars (the table of contents).</summary>
        private static void ListButton(Box r, float cx, float cy)
        {
            var b = IconButton(r, "Contents", null, Color.white, Pal.Sub, cx, cy, 112, A.TR, 0.4f);
            var icon = b.Rt.Find("Icon");
            if (icon != null) Object.DestroyImmediate(icon.gameObject);
            for (int i = 0; i < 3; i++) Rect(b, "Bar", Pal.Sub, 56, 36 + i * 20, 52, 11, 5.5f);
        }

        /// <summary>Reading: the page picture full screen as now; the frame, text card and arrows in the sticker look.</summary>
        private static void S_TaleReading(Box r)
        {
            Cover(r, "Page", TArt("tpage_komar"), 960, 540, 1920, 1080, 0);

            IconButton(r, "Home", Shapes.Home, Color.white, Pal.MintDark, 96, 92, 112, A.TL, 0.5f);
            Pill(r, null, "2 / 44", 286, 92, 200, A.TL);
            IconButton(r, "Volume", Shapes.Speaker, Color.white, Pal.LavDeep, 1824, 92, 112, A.TR, 0.48f);
            ListButton(r, 1680, 92);

            var card = Sticker(r, "TextCard", 960, 942, 1400, 210, 50, Color.white, 8, A.C, 0.06f);
            Txt(card, "<color=#E0577B>Адиль</color> замечал почти всех, но однажды чуть не наступил на муравьиную дорожку.",
                FontB, 46, Pal.Ink, 700, 105, 1300, 190);

            IconButton(r, "Prev", Shapes.Arrow, Color.white, Pal.Sub, 112, 942, 124, A.BL, 0.42f);
            var next = IconButton(r, "Next", Shapes.Arrow, Pal.Rose, Color.white, 1808, 942, 124, A.BR, 0.42f);
            next.Rt.Find("Icon").localRotation = Quaternion.Euler(0, 0, 180);
        }

        /// <summary>The end of a tale: a star, «Машаллах!», another tale or home.</summary>
        private static void S_TaleEnd(Box r)
        {
            Dusk(r);
            Confetti(r, 9, 40, 200, 80, 1720, 420);
            var card = Sticker(r, "EndCard", 960, 580, 980, 640, 64, Color.white, 12, A.C, 0.06f);
            Img(r, "Star", Art("reward_star"), 960, 270, 230, 230);
            Txt(card, "Машаллах! Сказка прочитана", FontXB, 56, Pal.Ink, 490, 190, 860, 90);
            Txt(card, "Завтра — новая сказка для Айши", FontM, 36, Pal.Sub, 490, 262, 860, 60);
            Tile(card, "Next", 300, 450, 220, 220, Pal.Hex("D3C6FA"), TArt("tcover_noah_ark"), true, A.C, 34);
            Button(card, "Ещё сказку", Pal.Rose, 640, 400, 400, 110, A.C, null, 40);
            Button(card, "На главную", Pal.LavSoft, 640, 530, 400, 96, A.C, Pal.Ink, 36);
        }
    }
}
