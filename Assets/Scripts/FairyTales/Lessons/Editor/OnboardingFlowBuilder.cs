using System.IO;
using FairyTales.Lessons.Learn;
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
    /// Builds the new onboarding screen (plan §2.10) in the lessons look, Speech Blubs style: one
    /// centred column with the question and big buttons (it shrinks to fit), and the templates the
    /// pages clone. Then installs it in the main scene.
    ///   OnboardingFlowBuilder.Build() → InstallInScene() → save the scene.
    /// </summary>
    public static class OnboardingFlowBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/Lessons/OnboardingFlowScreen.prefab";
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        /// <summary>The question column's design size; it scales down when the column is smaller.</summary>
        private const float CW = 1100, CH = 940;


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
                var root = Root("OnboardingFlowScreen", holder.transform);
                root.Go.AddComponent<Canvas>();
                root.Go.AddComponent<CanvasGroup>();
                root.Go.AddComponent<GraphicRaycaster>();
                var s = root.Go.AddComponent<OnboardingFlowScreen>();
                var so = new SerializedObject(s);
                so.FindProperty("slideFromBottom").boolValue = false;
                so.FindProperty("animDuration").floatValue = 0.3f;
                so.ApplyModifiedPropertiesWithoutUndo();

                var bg = Fill(root, "Background");
                AddImage(bg, Shapes.Gradient("sky_mint", Pal.Sky, Pal.Mint), Color.white).raycastTarget = true;
                var safe = Fill(root, "Safe");
                safe.Go.AddComponent<SafeAreaFitter>();

                s.back = LessonPlayerBuilder.Icon(safe, "Back", Shapes.Arrow, Color.white, Pal.Sub, 96, 92, 96, A.TL, 0.42f, holder: true);
                BuildQuestion(safe, s);
                // Lessons' labels re-read their key on show; these get their text per page.
                foreach (var l in root.Go.GetComponentsInChildren<LessonLabel>(true)) Object.DestroyImmediate(l);
                PrefabUtility.SaveAsPrefabAsset(root.Go, PrefabPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            AssetDatabase.SaveAssets();
            return $"[Onboarding] built {PrefabPath}";
        }

        /// <summary>A column stretched between two horizontal fractions of the safe area.</summary>
        private static Box Column(Box p, string name, float from, float to, float left, float right, float w, float h)
        {
            var b = Node(p, name, w / 2, h / 2, w, h);
            b.Rt.anchorMin = new Vector2(from, 0);
            b.Rt.anchorMax = new Vector2(to, 1);
            b.Rt.offsetMin = new Vector2(left, 40);
            b.Rt.offsetMax = new Vector2(-right, -40);
            return b;
        }

        private static void BuildQuestion(Box safe, OnboardingFlowScreen s)
        {
            var col = Column(safe, "QuestionColumn", 0, 1, 170, 170, 1580, 1000);
            var c = Node(col, "Content", 790, 500, CW, CH);
            c.Go.AddComponent<ScaleToFit>().size = new Vector2(CW + 20, CH + 20);
            s.content = c.Go.AddComponent<CanvasGroup>();

            // Progress along the pages.
            var track = Rect(c, "Progress", new Color(1, 1, 1, 0.85f), CW / 2, 14, CW, 16, 8);
            var fill = Rect(track, "Fill", Pal.Rose, CW / 4, 8, CW / 2, 16, 8);
            fill.Rt.anchorMin = Vector2.zero;
            fill.Rt.anchorMax = new Vector2(0.5f, 1);
            fill.Rt.offsetMin = fill.Rt.offsetMax = Vector2.zero;
            s.progressFill = fill.Rt;

            s.kicker = Txt(c, "Для родителей", FontXB, 30, Pal.Rose, CW / 2, 86, CW, 44, TextAlignmentOptions.Center, A.T);
            s.title = TopText(Txt(c, "Сколько лет Айше?", FontXB, 72, Pal.Ink, CW / 2, 100, CW, 90, TextAlignmentOptions.Top, A.T));
            s.text = TopText(Txt(c, "Подберём игры и задания по возрасту", FontM, 38, Pal.Sub, CW / 2, 190, CW, 50, TextAlignmentOptions.Top, A.T));
            s.text.lineSpacing = 4;

            var area = Fill(c, "Area");
            s.area = area.Rt;

            s.primary = LessonPlayerBuilder.Raised(c, "Primary", "next", Pal.Rose, 230, CH - 70, 460, 112, A.C, null, 42);
            s.primaryLabel = s.primary.GetComponentInChildren<TMP_Text>();
            AutoSize(s.primaryLabel, 26).enableWordWrapping = false;
            s.secondary = LessonPlayerBuilder.Raised(c, "Secondary", "back", Pal.LavSoft, 680, CH - 70, 330, 112, A.C, Pal.Ink, 40);
            s.secondaryLabel = s.secondary.GetComponentInChildren<TMP_Text>();
            AutoSize(s.secondaryLabel, 24).enableWordWrapping = false;

            BuildTemplates(area, s);
        }

        /// <summary>Wrapping text that grows down from its top edge (the screen sets its height).</summary>
        private static TextMeshProUGUI TopText(TextMeshProUGUI t)
        {
            var rt = t.rectTransform;
            var top = rt.anchoredPosition.y + rt.sizeDelta.y / 2;
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, top);
            return t;
        }

        private static TMP_Text AutoSize(TMP_Text t, float min)
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = min;
            return t;
        }

        private static void BuildTemplates(Box area, OnboardingFlowScreen s)
        {
            var t = Node(area, "Templates", CW / 2, 500, CW, 100);

            // Chip: an answer; white, rose when picked. The screen sizes it to its text.
            var chipFace = Sticker(t, "Chip", 80, 52, 160, 104, 52, Color.white, 0, A.TL, 0.08f, null, 0.12f);
            var chip = chipFace.Rt.parent.gameObject;
            var chipButton = chip.AddComponent<Button>();
            var chipImage = chipFace.Go.GetComponent<Image>();
            chipImage.raycastTarget = true;
            chipButton.targetGraphic = chipImage;
            chipButton.transition = Selectable.Transition.None;
            var label = Txt(chipFace, "10 минут", FontXB, 42, Pal.Ink, 80, 50, 160, 98);
            Stretch(label.rectTransform, 0, 0);
            s.chipTemplate = chipButton;

            // Tile: a picture to tap in the check.
            const float ts = 270;
            var tileFace = Sticker(t, "Tile", ts / 2, ts / 2, ts, ts, 44, Color.white, 10, A.TL);
            var tile = tileFace.Rt.parent.gameObject;
            var tileButton = tile.AddComponent<Button>();
            var tileImage = tileFace.Go.GetComponent<Image>();
            tileImage.raycastTarget = true;
            tileButton.targetGraphic = tileImage;
            tileButton.transition = Selectable.Transition.None;
            Img(tileFace, "Picture", Art("char_girl"), ts / 2, ts / 2, ts - 50, ts - 50);
            // Or an Arabic phrase (the phrase check): the voice says it, the child taps.
            var arabic = AutoSize(Txt(tileFace, "بِسْمِ اللَّهِ", FontAr, 76, Pal.Ink, ts / 2, ts / 2 + 6, ts - 44, ts - 60), 40);
            arabic.gameObject.name = "Arabic";
            arabic.enableWordWrapping = true;
            arabic.gameObject.SetActive(false);
            s.tileTemplate = tileButton;

            // Row: a round mark, a heading and a line under it (planning, the plan, the trial).
            const float RW = 820;
            var row = Node(t, "Row", RW / 2, 46, RW, 92, A.TL);
            var mark = Circle(row, "Mark", Pal.Hex("79D3B9"), 40, 46, 80);
            OutlineRound(mark);
            Txt(mark, "1", FontXB, 40, Pal.Ink, 40, 38, 80, 80).gameObject.name = "Text";
            Img(mark, "Icon", Shapes.Check, 40, 40, 44, 44, A.C, Pal.Ink);
            s.checkIcon = Shapes.Check;
            s.starIcon = Shapes.Sparkle;
            var head = Txt(row, "Неделя 1", FontXB, 36, Pal.Ink, 110 + (RW - 110) / 2, 24, RW - 110, 48, TextAlignmentOptions.Left);
            head.gameObject.name = "Head";
            AutoSize(head, 26);
            var body = Txt(row, "«Животные Корана», буквы алиф и ба", FontM, 28, Pal.Sub, 110 + (RW - 110) / 2, 66, RW - 110, 40, TextAlignmentOptions.Left);
            body.gameObject.name = "Body";
            AutoSize(body, 20);
            body.enableWordWrapping = false;
            s.rowTemplate = row.Rt;

            // Price card: name, price, note; a rose ring when chosen, «best value» on the corner.
            const float pw = 430, ph = 180;
            var priceFace = Sticker(t, "Price", pw / 2, ph / 2, pw, ph, 40, Color.white, 10, A.TL);
            var price = new Box { Rt = (RectTransform)priceFace.Rt.parent, W = pw, H = ph };
            var ring = Rect(price, "Selected", Pal.Rose, pw / 2, ph / 2 + 4, pw + 22, ph + 30, 50);
            ring.Rt.SetAsFirstSibling();
            var priceButton = price.Go.AddComponent<Button>();
            var priceImage = priceFace.Go.GetComponent<Image>();
            priceImage.raycastTarget = true;
            priceButton.targetGraphic = priceImage;
            priceButton.transition = Selectable.Transition.None;
            Txt(priceFace, "Год", FontXB, 32, Pal.Sub, pw / 2, 36, pw - 40, 44).gameObject.name = "Name";
            AutoSize(Txt(priceFace, "19 990 ₸", FontXB, 52, Pal.Ink, pw / 2, 90, pw - 40, 62), 30).gameObject.name = "Price";
            AutoSize(Txt(priceFace, "≈ 384 ₸ в неделю", FontM, 28, Pal.Sub, pw / 2, 142, pw - 40, 38), 18).gameObject.name = "Note";
            var badge = Rect(price, "Badge", Pal.Yellow, pw - 90, -6, 190, 50, 25);
            AutoSize(Txt(badge, "Выгоднее", FontXB, 26, Pal.Hex("7A5200"), 95, 24, 170, 44), 16);
            s.priceTemplate = priceButton;

            var g = Txt(t, "Когда удобнее?", FontXB, 32, Pal.Sub, CW / 2, 24, CW, 48, TextAlignmentOptions.Center, A.TL);
            g.gameObject.name = "GroupLabel";
            s.groupLabelTemplate = g;

            // Name field: a white rounded sticker with the text in the middle.
            const float nw = 640, nh = 116;
            var nameFace = Sticker(t, "NameField", nw / 2, nh / 2, nw, nh, 58, Color.white, 0, A.TL, 0.08f, null, 0.12f);
            var nameRoot = nameFace.Rt.parent.gameObject;
            var textArea = Node(nameFace, "TextArea", nw / 2, nh / 2, nw - 80, nh - 20);
            textArea.Go.AddComponent<RectMask2D>();
            var placeholder = Txt(textArea, "Имя", FontXB, 50, new Color(Pal.Sub.r, Pal.Sub.g, Pal.Sub.b, 0.55f), (nw - 80) / 2, (nh - 20) / 2, nw - 80, nh - 20);
            placeholder.gameObject.name = "Placeholder";
            Stretch(placeholder.rectTransform, 0, 0);
            var nameText = Txt(textArea, "", FontXB, 50, Pal.Ink, (nw - 80) / 2, (nh - 20) / 2, nw - 80, nh - 20);
            nameText.gameObject.name = "Text";
            Stretch(nameText.rectTransform, 0, 0);
            nameText.enableWordWrapping = false;
            var input = nameRoot.AddComponent<TMP_InputField>();
            var nameImage = nameFace.Go.GetComponent<Image>();
            nameImage.raycastTarget = true;
            input.targetGraphic = nameImage;
            input.transition = Selectable.Transition.None;
            input.textViewport = textArea.Rt;
            input.textComponent = nameText;
            input.placeholder = placeholder;
            input.characterLimit = 24;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Name;
            input.caretColor = Pal.Rose;
            input.customCaretColor = true;
            input.caretWidth = 4;
            input.selectionColor = new Color(Pal.Rose.r, Pal.Rose.g, Pal.Rose.b, 0.3f);
            input.fontAsset = nameText.font;
            input.pointSize = 50;
            s.nameTemplate = input;

            // Planning bar.
            var bar = Rect(t, "Bar", new Color(1, 1, 1, 0.9f), 410, 15, 820, 30, 15, A.TL);
            var barFill = Rect(bar, "Fill", Pal.Green, 205, 15, 410, 30, 15);
            Stretch(barFill.Rt, 0, 0);
            barFill.Rt.anchorMax = new Vector2(0.5f, 1);
            s.barTemplate = bar.Rt;
        }

        private static void Stretch(RectTransform rt, float x, float y)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(x, y);
            rt.offsetMax = new Vector2(-x, -y);
        }

        private static Sprite Art(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/UI/Lessons/Art/{name}.png");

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
            foreach (var old in canvas.GetComponentsInChildren<OnboardingFlowScreen>(true)) Object.DestroyImmediate(old.gameObject);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
            inst.name = "OnboardingFlowScreen";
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
            return $"[Onboarding] installed at sibling {inst.transform.GetSiblingIndex()}";
        }
    }
}
