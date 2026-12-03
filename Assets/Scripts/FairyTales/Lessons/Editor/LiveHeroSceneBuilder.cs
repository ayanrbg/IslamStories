using FairyTales.Lessons.Stage;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Stage-1 pilot scene (NOORIA_PRODUCT_PLAN.md): the steppe, Aisha alive (breathing,
    /// blinking, talking, jumping), the cow, four stars to find. Not in the build; open it and
    /// press Play. Rebuilt from scratch each time.
    /// </summary>
    internal static class LiveHeroSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Dev/LiveHero.unity";
        private const string Art = "Assets/UI/Lessons/Art";
        private static readonly Vector2 Ref = new(2532, 1170);

        [MenuItem("Nooria/Dev/Live Hero Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var aisha = CharacterArtImporter.Import("Aisha");
            var bg = CharacterArtImporter.Sprite($"{Art}/Scenes/steppe.jpg", 4096);
            var cow = CharacterArtImporter.Sprite($"{Art}/Scenes/steppe_cow.png", 2048);
            var star = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/reward_star.png");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TTRoundsNeue-ExtraBold SDF.asset");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Ref;
            scaler.matchWidthOrHeight = 1f; // stage units follow the height: heroes keep their size on any phone or iPad
            var root = (RectTransform)canvas.transform;

            // Background: fills the screen ("cover"), cropped top/bottom on wide phones, at the sides on iPad.
            var bgImg = Img("Background", root, bg);
            var bgRt = bgImg.rectTransform;
            bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            var fit = bgImg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = bg.rect.width / bg.rect.height;

            var stage = Stretch("Stage", root);

            // The cow: a still layer that breathes, further back (higher, smaller).
            var cowImg = Img("Cow", stage, cow);
            var cowRt = cowImg.rectTransform;
            cowRt.anchorMin = cowRt.anchorMax = new Vector2(0.64f, 0f);
            cowRt.pivot = new Vector2(0.5f, 0f);
            float cowH = 560f;
            cowRt.sizeDelta = new Vector2(cowH * cow.rect.width / cow.rect.height, cowH);
            cowRt.anchoredPosition = new Vector2(0f, 150f);
            cowImg.gameObject.AddComponent<Breathe>();

            // Aisha: left half (the right half is for the interface), feet in the grass.
            var hero = CharacterRig.Create(stage, aisha, 820f, "Aisha");
            var heroRt = (RectTransform)hero.transform;
            heroRt.anchorMin = heroRt.anchorMax = new Vector2(0f, 0f);
            heroRt.anchoredPosition = new Vector2(430f, 70f);

            // Stars to find, spread over the scene (normalized positions keep them on screen on any aspect).
            var demo = canvas.gameObject.AddComponent<StarHuntDemo>();
            demo.hero = hero;
            demo.star = star;
            demo.sparkle = Shapes.Sparkle;
            Vector2[] spots = { new(0.47f, 0.13f), new(0.50f, 0.40f), new(0.88f, 0.17f), new(0.80f, 0.58f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var s = Img($"Star{i + 1}", stage, star);
                s.raycastTarget = true;
                s.preserveAspect = true;
                var rt = s.rectTransform;
                rt.anchorMin = rt.anchorMax = spots[i];
                rt.sizeDelta = new Vector2(130f, 130f);
                var b = s.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                demo.targets.Add(b);
            }

            // Counter: top right.
            var pill = Img("Counter", root, Shapes.Rounded);
            pill.type = Image.Type.Sliced;
            pill.color = Color.white;
            var pillRt = pill.rectTransform;
            pillRt.anchorMin = pillRt.anchorMax = pillRt.pivot = new Vector2(1f, 1f);
            pillRt.sizeDelta = new Vector2(270f, 116f);
            pillRt.anchoredPosition = new Vector2(-56f, -44f);
            var icon = Img("Icon", pillRt, star);
            icon.preserveAspect = true;
            var iconRt = icon.rectTransform;
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.sizeDelta = new Vector2(92f, 92f);
            iconRt.anchoredPosition = new Vector2(66f, 2f);
            var txt = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            txt.rectTransform.SetParent(pillRt, false);
            txt.rectTransform.anchorMin = new Vector2(0.42f, 0f);
            txt.rectTransform.anchorMax = new Vector2(1f, 1f);
            txt.rectTransform.offsetMin = txt.rectTransform.offsetMax = Vector2.zero;
            txt.font = font;
            txt.fontSize = 62;
            txt.color = Pal.Hex("2B1F5C");
            txt.alignment = TextAlignmentOptions.Center;
            txt.raycastTarget = false;
            txt.text = "0/4";
            demo.counterIcon = iconRt;
            demo.counterText = txt;

            var fx = Stretch("Fx", root);
            demo.fxLayer = fx;

            System.IO.Directory.CreateDirectory("Assets/Scenes/Dev");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[LiveHero] built {ScenePath}");
        }

        private static RectTransform Stretch(string n, Transform parent)
        {
            var rt = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static Image Img(string n, Transform parent, Sprite s)
        {
            var img = new GameObject(n, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.rectTransform.SetParent(parent, false);
            img.sprite = s;
            img.raycastTarget = false;
            return img;
        }
    }
}
