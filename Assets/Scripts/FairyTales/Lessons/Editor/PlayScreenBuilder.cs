using System.IO;
using FairyTales.Lessons.Play;
using FairyTales.UI.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static FairyTales.Lessons.EditorTools.UI;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// The screen a simple game plays on inside the app (<see cref="PlayScreen"/>): a wall colour, the host the
    /// stage is made in at run time, and the round «back» button. Then installs it in the main scene.
    ///   PlayScreenBuilder.Build() → InstallInScene().
    /// </summary>
    public static class PlayScreenBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/Lessons/PlayScreen.prefab";
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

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
                var root = Root("PlayScreen", holder.transform);
                root.Go.AddComponent<Canvas>();
                root.Go.AddComponent<CanvasGroup>();
                root.Go.AddComponent<GraphicRaycaster>();
                var s = root.Go.AddComponent<PlayScreen>();
                var so = new SerializedObject(s);
                so.FindProperty("slideFromBottom").boolValue = false;
                so.FindProperty("animDuration").floatValue = 0.3f;
                so.ApplyModifiedPropertiesWithoutUndo();

                // The kitchen wall's colour while the stage builds its first frame.
                var bg = Fill(root, "Background");
                AddImage(bg, null, new Color(0.953f, 0.894f, 0.824f)).raycastTarget = true;

                // 1080 units tall, scaled to the screen by PlayScreen (the stage's lab canvas).
                var host = new GameObject("Host", typeof(RectTransform)).GetComponent<RectTransform>();
                host.SetParent(root.Rt, false);
                host.anchorMin = host.anchorMax = host.pivot = new Vector2(0.5f, 0.5f);
                host.sizeDelta = new Vector2(1920f, PlayScreen.StageHeight);
                s.host = host;

                var safe = Fill(root, "Safe");
                safe.Go.AddComponent<SafeAreaFitter>();
                s.back = LessonPlayerBuilder.Icon(safe, "Back", Shapes.Arrow, Color.white, Pal.Sub, 96, 92, 96, A.TL, 0.42f, holder: true);

                s.arabicFont = FontAr;
                s.micSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Lessons/Art/icon_mic.png");
                PrefabUtility.SaveAsPrefabAsset(root.Go, PrefabPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            AssetDatabase.SaveAssets();
            return $"[Play] built {PrefabPath}";
        }

        public static string InstallInScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) return "no prefab";
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var sm = Object.FindAnyObjectByType<ScreenManager>(FindObjectsInactive.Include);
            if (sm == null) return "no ScreenManager";
            var canvas = sm.transform;
            foreach (var old in canvas.GetComponentsInChildren<PlayScreen>(true)) Object.DestroyImmediate(old.gameObject);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
            inst.name = "PlayScreen";
            // Next to the lesson player: under the popups and the onboarding.
            var player = canvas.GetComponentInChildren<LessonPlayerScreen>(true);
            inst.transform.SetSiblingIndex(player != null ? player.transform.GetSiblingIndex() + 1 : canvas.childCount - 1);
            var rt = (RectTransform)inst.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            inst.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"[Play] installed at sibling {inst.transform.GetSiblingIndex()}";
        }
    }
}
