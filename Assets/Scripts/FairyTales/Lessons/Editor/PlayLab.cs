using System.IO;
using FairyTales.Lessons.Play;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// The lab for simple games (plan stage 1): a scene with only the play stage, and recording a
    /// play-through to frames (the hand plays the level itself). From the CLI:
    ///   PlayLab.Build("Play/levels/lab_kitchen");
    ///   PlayLab.Record("C:/tmp/rec_phone", 1280, 590);   // enters Play Mode; dir/done.txt when finished
    ///   PlayLab.Stop(); PlayLab.Back();                   // leave Play Mode, reopen SampleScene
    /// Then: node Tools/games/video.js C:/tmp/rec_phone out.mp4
    /// </summary>
    public static class PlayLab
    {
        public const string ScenePath = "Assets/Scenes/Dev/PlayLab.unity";
        private const string MainScene = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Nooria/Play Lab/Build scene")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build(string level = "Play/levels/lab_kitchen")
        {
            if (EditorApplication.isPlaying) return "stop Play Mode first";
            if (SceneManager.GetActiveScene().isDirty) return "the open scene has unsaved changes";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.96f, 0.91f, 0.84f);
            cam.transform.position = new Vector3(0, 0, -10);

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var stageGo = new GameObject("Stage", typeof(RectTransform), typeof(PlayStage));
            var rt = (RectTransform)stageGo.transform;
            rt.SetParent(canvasGo.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var stage = stageGo.GetComponent<PlayStage>();
            stage.level = level;
            stage.handSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Lessons/Art/icon_hand.png");
            stage.lang = "ru"; // the editor app language is ar (no lessons)

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            return "built " + ScenePath + " with " + level + (stage.handSprite == null ? " (no hand sprite!)" : "");
        }

        /// <summary>Opens the lab and enters Play Mode with the recorder on.</summary>
        public static string Record(string dir, int w = 1280, int h = 590, int fps = 30, float maxSeconds = 120f, string level = null)
        {
            if (EditorApplication.isPlaying) return "already playing";
            var r = Open();
            if (r != null) return r;
            if (level != null) SetLevel(level);
            PlayerPrefs.SetString(PlayRecorder.Key, string.Join("|", dir, w, h, fps, maxSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            PlayerPrefs.Save();
            EditorApplication.isPlaying = true;
            return "recording to " + dir;
        }

        /// <summary>Opens the lab and plays it by hand (or with the demo finger).</summary>
        public static string Play(bool autoplay = false, string level = null)
        {
            if (EditorApplication.isPlaying) return "already playing";
            var r = Open();
            if (r != null) return r;
            if (level != null) SetLevel(level);
            PlayerPrefs.SetInt("playlab.autoplay", autoplay ? 1 : 0);
            PlayerPrefs.Save();
            EditorApplication.isPlaying = true;
            return "playing";
        }

        public static string Stop()
        {
            EditorApplication.isPlaying = false;
            PlayerPrefs.DeleteKey(PlayRecorder.Key);
            PlayerPrefs.DeleteKey("playlab.autoplay");
            return "stopped";
        }

        /// <summary>Back to the app's scene.</summary>
        public static string Back()
        {
            if (EditorApplication.isPlaying) return "stop Play Mode first";
            if (SceneManager.GetActiveScene().path == MainScene) return "already in " + MainScene;
            EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
            return "opened " + MainScene;
        }

        private static string Open()
        {
            if (!File.Exists(ScenePath)) return "build the lab first";
            var active = SceneManager.GetActiveScene();
            if (active.path == ScenePath) return null;
            if (active.isDirty) return "the open scene has unsaved changes";
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return null;
        }

        private static void SetLevel(string level)
        {
            var stage = Object.FindFirstObjectByType<PlayStage>();
            if (stage == null || stage.level == level) return;
            stage.level = level;
            EditorSceneManager.MarkSceneDirty(stage.gameObject.scene);
            EditorSceneManager.SaveScene(stage.gameObject.scene);
        }
    }
}
