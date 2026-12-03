using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Screenshots of overlay canvases at any resolution (the game-view capture misses them):
    /// each Screen Space - Overlay canvas is switched to a temporary camera that renders into a
    /// RenderTexture of the asked size, then switched back. Works in Edit and Play Mode.
    ///
    ///   StageCapture.Shot("C:/tmp/a.png", 2532, 1170);          // 19.5:9 phone
    ///   StageCapture.Shots("C:/tmp/stage");                      // phone, 16:9, iPad 4:3
    ///   StageCapture.Record("C:/tmp/rec", 1266, 585, 3f, 10f);   // Play Mode: a frame sequence
    /// </summary>
    public static class StageCapture
    {
        public static readonly (string name, int w, int h)[] Sizes =
        {
            ("phone_19.5x9", 2532, 1170), ("16x9", 1920, 1080), ("ipad_4x3", 2048, 1536),
        };

        public static void Shots(string pathPrefix, float scale = 1f)
        {
            foreach (var (n, w, h) in Sizes) Shot($"{pathPrefix}_{n}.png", Mathf.RoundToInt(w * scale), Mathf.RoundToInt(h * scale));
        }

        public static void Shot(string path, int w, int h)
        {
            var png = Render(w, h).EncodeToPNG();
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
            File.WriteAllBytes(path, png);
        }

        public static Texture2D Render(int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var camGo = new GameObject("StageCaptureCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.targetTexture = rt;
            cam.cullingMask = ~0;

            var changed = new List<(Canvas c, RenderMode mode, Camera cam, float dist)>();
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                changed.Add((c, c.renderMode, c.worldCamera, c.planeDistance));
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 10f;
            }
            // Let canvas scalers and fitters see the new size.
            Canvas.ForceUpdateCanvases();
            foreach (var (c, _, _, _) in changed)
            {
                foreach (var s in c.GetComponentsInChildren<CanvasScaler>()) s.SendMessage("Handle", SendMessageOptions.DontRequireReceiver);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)c.transform);
                foreach (var f in c.GetComponentsInChildren<AspectRatioFitter>()) { f.SetLayoutHorizontal(); f.SetLayoutVertical(); }
            }
            Canvas.ForceUpdateCanvases();
            cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            foreach (var (c, mode, wc, dist) in changed)
            {
                c.renderMode = mode;
                c.worldCamera = wc;
                c.planeDistance = dist;
            }
            Canvas.ForceUpdateCanvases();
            foreach (var (c, _, _, _) in changed)
            {
                foreach (var s in c.GetComponentsInChildren<CanvasScaler>()) s.SendMessage("Handle", SendMessageOptions.DontRequireReceiver);
                foreach (var f in c.GetComponentsInChildren<AspectRatioFitter>()) { f.SetLayoutHorizontal(); f.SetLayoutVertical(); }
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        // ---------- frame sequence (Play Mode) ----------

        private static string _dir;
        private static int _w, _h, _frame, _frames;
        private static float _step, _next;

        /// <summary>Starts capturing <paramref name="seconds"/> of Play Mode at <paramref name="fps"/>; returns at once.</summary>
        public static void Record(string dir, int w, int h, float seconds, float fps = 10f)
        {
            Directory.CreateDirectory(dir);
            _dir = dir; _w = w; _h = h; _frame = 0;
            _frames = Mathf.Max(1, Mathf.RoundToInt(seconds * fps));
            _step = 1f / fps;
            _next = Time.realtimeSinceStartup;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        public static bool Recording => _frame < _frames && _dir != null;

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || _frame >= _frames) { EditorApplication.update -= Tick; return; }
            if (Time.realtimeSinceStartup < _next) return;
            _next += _step;
            File.WriteAllBytes(Path.Combine(_dir, $"f{_frame:000}.png"), Render(_w, _h).EncodeToPNG());
            _frame++;
        }
    }
}
