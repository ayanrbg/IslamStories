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
        public const string PhraseKey = "playlab.phrase";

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
            // No hand until it is drawn again (the old icon_hand was rejected): the stage shows a touch point.
            stage.handSprite = null;
            stage.lang = "ru"; // the editor app language is ar (no lessons)
            stage.arabicFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/NotoNaskhArabic-Bold Dynamic.asset");
            stage.micSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Lessons/Art/icon_mic.png");

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            return "built " + ScenePath + " with " + level;
        }

        /// <summary>Opens the lab and enters Play Mode with the recorder on.</summary>
        /// <param name="phrase">The rung the phrases show at (meet | together | alone); empty — the child's real
        /// progress (and the run then writes to it).</param>
        public static string Record(string dir, int w = 1920, int h = 886, int fps = 30, float maxSeconds = 120f, string level = null, string phrase = "together")
        {
            if (EditorApplication.isPlaying) return "already playing";
            var r = Open();
            if (r != null) return r;
            if (level != null) SetLevel(level);
            PlayerPrefs.SetString(PhraseKey, phrase ?? "");
            PlayerPrefs.SetString(PlayRecorder.Key, string.Join("|", dir, w, h, fps, maxSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            PlayerPrefs.Save();
            EditorApplication.isPlaying = true;
            return "recording to " + dir;
        }

        /// <summary>Opens the lab and plays it by hand (or with the demo finger).</summary>
        public static string Play(bool autoplay = false, string level = null, string phrase = "together")
        {
            if (EditorApplication.isPlaying) return "already playing";
            var r = Open();
            if (r != null) return r;
            if (level != null) SetLevel(level);
            PlayerPrefs.SetString(PhraseKey, phrase ?? "");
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
            PlayerPrefs.DeleteKey(PhraseKey);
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

        /// <summary>
        /// How big each picture of a level gets on the biggest screens (long iPhone 2532×1170, iPad 2048×1536) in
        /// any shot that shows it, against the picture's own pixels. A picture shown bigger than it is drawn goes
        /// soft and pixelated — the list says how big to draw each one (the art spec for Higgsfield). Squashed
        /// pictures (flat ≠ 1) are flagged too: they must be drawn at the right angle, not squashed.
        /// </summary>
        public static string ArtBudget(string level = "Play/levels/lab_kitchen")
        {
            var json = Resources.Load<TextAsset>(level);
            if (json == null) return "no level " + level;
            var lvl = Newtonsoft.Json.JsonConvert.DeserializeObject<PlayLevel>(json.text);
            var screens = new[] { (name: "phone", w: 2532f, h: 1170f), (name: "iPad", w: 2048f, h: 1536f) };
            var sb = new System.Text.StringBuilder();
            foreach (var p in lvl.props)
            {
                if (string.IsNullOrEmpty(p.sprite)) continue;
                Sprite sprite = null;
                foreach (var folder in lvl.art) if ((sprite = Resources.Load<Sprite>(folder + "/" + p.sprite)) != null) break;
                if (sprite == null) sprite = Resources.Load<Sprite>(p.sprite);
                if (sprite == null) { sb.AppendLine($"{p.id}: no picture {p.sprite}"); continue; }
                float need = 0f;
                string where = "";
                foreach (var (name, sw, sh) in screens)
                {
                    float viewW = 1080f * sw / sh; // canvas units (height matched to 1080)
                    foreach (var kv in lvl.shots)
                    {
                        var shot = kv.Value;
                        float z = 1080f / shot.h;
                        if (shot.minW > 0f) z = Mathf.Min(z, viewW / shot.minW);
                        float depth = p.layer == "back" ? 0.85f : p.layer == "front" ? 1.12f : 1f;
                        float halfW = viewW / z / 2f;
                        // Seen in this shot when any part of it is inside the view.
                        if (Mathf.Abs(p.x - shot.x * depth) > halfW + p.w / 2f) continue;
                        float px = p.w * z * sh / 1080f;
                        if (px > need) { need = px; where = $"{name}, {kv.Key}"; }
                    }
                }
                if (need <= 0f) continue;
                float have = sprite.rect.width, ratio = need / have;
                string mark = ratio > 1.15f ? "  ← TOO SMALL" : "";
                string squash = p.flat != 1f ? $"  ← squashed ×{p.flat}: draw it at the right angle" : "";
                sb.AppendLine($"{p.id} ({p.sprite}): drawn {have:0} px, shown up to {need:0} px ({where}) ×{ratio:0.00}{mark}{squash}");
            }
            return sb.ToString();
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
