using System.IO;
using FairyTales.UI.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static FairyTales.Lessons.EditorTools.UI;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Builds «Для родителей» (design 19_Parents) in the sticker look: progress on the left,
    /// settings on the right, one fixed-size content that shrinks to fit (iPad).
    ///   ParentsScreenBuilder.Build() → InstallInScene() → save the scene.
    /// </summary>
    public static class ParentsScreenBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/Lessons/ParentsScreen.prefab";
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const float CW = 1800, CH = 860;

        public static string Build()
        {
            Shapes.Ensure();
            LoadFonts();
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath)!);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var holder = new GameObject("Holder", typeof(RectTransform));
                SceneManager.MoveGameObjectToScene(holder, scene);
                var root = Root("ParentsScreen", holder.transform);
                root.Go.AddComponent<Canvas>();
                root.Go.AddComponent<CanvasGroup>();
                root.Go.AddComponent<GraphicRaycaster>();
                var s = root.Go.AddComponent<ParentsScreen>();
                var so = new SerializedObject(s);
                so.FindProperty("slideFromBottom").boolValue = false;
                so.FindProperty("animDuration").floatValue = 0.3f;
                so.ApplyModifiedPropertiesWithoutUndo();

                var bg = Fill(root, "Background");
                AddImage(bg, Shapes.Gradient("sky_mint", Pal.Sky, Pal.Mint), Color.white).raycastTarget = true;
                var safe = Fill(root, "Safe");
                safe.Go.AddComponent<SafeAreaFitter>();

                s.back = LessonPlayerBuilder.Icon(safe, "Back", Shapes.Arrow, Color.white, Pal.Sub, 96, 86, 96, A.TL, 0.42f);
                s.title = Txt(safe, "Для родителей", FontXB, 60, Pal.Ink, 200 + 500, 86, 1000, 90, TextAlignmentOptions.Left, A.TL);
                Img(safe, "Lock", Shapes.Lock, 1830, 86, 56, 56, A.TR, Pal.Sub);

                // Content under the title bar, shrunk to fit on an iPad or a short phone.
                var area = Node(safe, "Area", 960, 610, 1920, 920);
                area.Rt.anchorMin = Vector2.zero;
                area.Rt.anchorMax = Vector2.one;
                area.Rt.offsetMin = new Vector2(40, 20);
                area.Rt.offsetMax = new Vector2(-40, -150);
                var c = Node(area, "Content", 920, 460, CW, CH);
                c.Go.AddComponent<ScaleToFit>().size = new Vector2(CW + 20, CH + 10);
                // Hangs from the top: on an iPad the spare height goes below, not above and below.
                c.Rt.anchorMin = c.Rt.anchorMax = new Vector2(0.5f, 1);
                c.Rt.pivot = new Vector2(0.5f, 1);
                c.Rt.anchoredPosition = new Vector2(-40, 0);

                BuildProgress(c, s);
                BuildSettings(c, s);
                foreach (var l in root.Go.GetComponentsInChildren<LessonLabel>(true)) l.Apply();
                PrefabUtility.SaveAsPrefabAsset(root.Go, PrefabPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            AssetDatabase.SaveAssets();
            return $"[Parents] built {PrefabPath}";
        }

        private static TMP_Text L(TMP_Text t, string key) => LessonPlayerBuilder.Label(t, key);

        private static void BuildProgress(Box c, ParentsScreen s)
        {
            const float w = 960;
            var left = Node(c, "Progress", w / 2, CH / 2, w, CH, A.L);
            var stats = new (string key, Color tint)[]
            {
                ("parents_stars", Pal.Hex("FFE9A8")), ("parents_streak", Pal.Hex("FAD3DE")),
                ("parents_leaves", Pal.Hex("DDF3E6")), ("parents_words", Pal.Hex("E6DEFF")),
            };
            var numbers = new TMP_Text[4];
            for (int i = 0; i < 4; i++)
            {
                var card = Sticker(left, "Stat " + i, 112 + i * 245, 100, 220, 190, 40, stats[i].tint, 8);
                numbers[i] = Txt(card, "0", FontXB, 74, Pal.Ink, 110, 76, 200, 90);
                AutoSize(L(Txt(card, "", FontB, 28, Pal.Sub, 110, 148, 200, 44), stats[i].key), 18);
            }
            s.stars = numbers[0]; s.streak = numbers[1]; s.leaves = numbers[2]; s.words = numbers[3];

            L(Txt(left, "", FontXB, 42, Pal.Ink, w / 2, 262, w, 60, TextAlignmentOptions.Left), "parents_games");
            // «Отчёт за неделю» on the right of the games heading.
            var report = Sticker(left, "Report", w - 170, 254, 340, 62, 31, Pal.Hex("FFE9A8"), 6);
            AutoSize(L(Txt(report, "", FontXB, 28, Pal.Ink, 170, 31, 300, 50), "parents_report"), 18);
            s.report = report.Go.AddComponent<Button>();
            s.report.targetGraphic = report.Go.GetComponent<Image>();
            var rows = Node(left, "Games", w / 2, 560, w, 520);
            s.gameRows = rows.Rt;
            // A phrase row: its picture, the phrase and when we say it, its rung as a bar and in words.
            const float rh = 80;
            var row = Node(rows, "PhraseRow", w / 2, rh / 2, w, rh, A.T);
            Sticker(row, "Card", w / 2, rh / 2, w, rh, 28, Color.white, 0, A.Fill, 0.08f, null, 0.1f);
            Img(row, "Picture", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Lessons/Art/topic_food.png"), 50, rh / 2, 60, 60);
            AutoSize(Txt(row, "Бисмиллях", FontXB, 30, Pal.Ink, 100 + 165, 28, 330, 40, TextAlignmentOptions.Left), 20).gameObject.name = "Name";
            AutoSize(Txt(row, "перед едой и любым делом", FontB, 21, Pal.Sub, 100 + 165, 58, 330, 30, TextAlignmentOptions.Left), 15).gameObject.name = "When";
            var bar = Rect(row, "Bar", Pal.LavSoft, 560, rh / 2, 240, 22, 11);
            Anchor(Rect(bar, "Met", Pal.Hex("BFE9D2"), 120, 11, 240, 22, 11).Rt, 0.5f);
            Anchor(Rect(bar, "Fill", Pal.Green, 120, 11, 240, 22, 11).Rt, 0.3f);
            var count = Txt(row, "говорит вместе", FontB, 26, Pal.Sub, 815, rh / 2, 250, 60, TextAlignmentOptions.Right);
            count.gameObject.name = "Count";
            AutoSize(count, 18);
            s.gameRowTemplate = row.Rt;
        }

        private static void Anchor(RectTransform rt, float part)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(part, 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static void BuildSettings(Box c, ParentsScreen s)
        {
            const float w = 780, h = CH;
            var card = Sticker(c, "Settings", CW - w / 2, h / 2, w, h, 48, Color.white, 12);
            L(Txt(card, "", FontXB, 40, Pal.Ink, w / 2, 60, w - 80, 60, TextAlignmentOptions.Left), "parents_settings");
            float y = 140, step = 88;
            s.profile = Row(card, "Profile", "parents_profile", y, w, out s.profileValue); y += step;
            s.hero = Row(card, "Hero", "parents_hero", y, w, out _); y += step;
            s.reminders = Row(card, "Reminders", "parents_reminders", y, w, out s.remindersValue); y += step;
            s.music = Row(card, "Music", "parents_music", y, w, out var musicValue);
            Object.DestroyImmediate(musicValue.gameObject);
            var toggle = Rect(new Box { Rt = (RectTransform)s.music.transform, W = w - 60, H = 80 }, "Toggle", Pal.Green, w - 60 - 70, 40, 100, 56, 28);
            s.musicToggle = toggle.Go.GetComponent<Image>();
            s.musicKnob = Circle(toggle, "Knob", Color.white, 72, 28, 46).Rt;
            y += step;
            s.subscription = Row(card, "Subscription", "parents_sub", y, w, out s.subscriptionValue); y += step;
            s.gift = Row(card, "Gift", "parents_gift", y, w, out var giftValue); y += step;
            L(giftValue, "parents_gift_value");
            giftValue.color = Pal.Hex("D9486E");
            s.again = Row(card, "Again", "parents_again", y, w, out _); y += step;
            s.photos = Row(card, "Photos", "parents_photos", y, w, out s.photosValue, Pal.Rose, last: true);
        }

        /// <summary>A settings line: a label on the left, a value on the right, a thin line under it.</summary>
        private static Button Row(Box card, string name, string key, float y, float w, out TMP_Text value, Color? color = null, bool last = false)
        {
            var row = Node(card, name, w / 2, y, w - 60, 80);
            var hit = row.Go.AddComponent<Image>();
            hit.color = new Color(1, 1, 1, 0);
            hit.raycastTarget = true;
            var b = row.Go.AddComponent<Button>();
            b.targetGraphic = hit;
            AutoSize(L(Txt(row, "", FontB, 32, color ?? Pal.Ink, 250, 40, 480, 60, TextAlignmentOptions.Left), key), 22);
            value = AutoSize(Txt(row, "", FontB, 30, Pal.Sub, w - 60 - 130, 40, 240, 60, TextAlignmentOptions.Right), 20);
            if (!last) Rect(row, "Line", Pal.LavSoft, (w - 60) / 2, 84, w - 60, 3, 0);
            return b;
        }

        private static TMP_Text AutoSize(TMP_Text t, float min)
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = min;
            return t;
        }

        // ─────────────────────────── scene ───────────────────────────

        public static string InstallInScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) return "no prefab";
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var sm = Object.FindAnyObjectByType<ScreenManager>(FindObjectsInactive.Include);
            if (sm == null) return "no ScreenManager";
            var canvas = sm.transform;
            foreach (var old in canvas.GetComponentsInChildren<ParentsScreen>(true)) Object.DestroyImmediate(old.gameObject);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
            inst.name = "ParentsScreen";
            var avatar = canvas.GetComponentInChildren<AvatarScreen>(true);
            inst.transform.SetSiblingIndex(avatar != null ? avatar.transform.GetSiblingIndex() : canvas.childCount - 1);
            var rt = (RectTransform)inst.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            inst.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"[Parents] installed at sibling {inst.transform.GetSiblingIndex()}";
        }
    }
}
