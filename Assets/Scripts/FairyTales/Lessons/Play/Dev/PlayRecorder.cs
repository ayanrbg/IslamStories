#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace FairyTales.Lessons.Play
{
    /// <summary>
    /// Writes a play-through as JPEG frames at a fixed frame rate (Time.captureFramerate: game time advances
    /// exactly 1/fps per frame however slow the capture is, so the video is smooth). The scene camera renders
    /// into a texture of the asked size; the canvas (Screen Space - Camera) follows that size. Started by
    /// <see cref="PlayStage"/> when PlayerPrefs[<see cref="Key"/>] = "dir|w|h|fps|maxSeconds" (PlayLab.Record);
    /// writes dir/done.txt at the end. Frames → mp4: Tools/games/video.js.
    /// </summary>
    public class PlayRecorder : MonoBehaviour
    {
        public const string Key = "playlab.record";

        private string _dir;
        private int _w, _h, _fps;
        private float _max;
        private PlayStage _stage;

        public static void Begin(PlayStage stage)
        {
            var spec = PlayerPrefs.GetString(Key, "").Split('|');
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
            if (spec.Length < 5) return;
            var r = stage.gameObject.AddComponent<PlayRecorder>();
            r._dir = spec[0];
            r._w = int.Parse(spec[1]);
            r._h = int.Parse(spec[2]);
            r._fps = int.Parse(spec[3]);
            r._max = float.Parse(spec[4], System.Globalization.CultureInfo.InvariantCulture);
            r._stage = stage;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Directory.CreateDirectory(_dir);
            foreach (var f in Directory.GetFiles(_dir, "f*.jpg")) File.Delete(f);
            var done = Path.Combine(_dir, "done.txt");
            if (File.Exists(done)) File.Delete(done);

            var cam = Camera.main;
            var rt = new RenderTexture(_w, _h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var tex = new Texture2D(_w, _h, TextureFormat.RGB24, false);
            Time.captureFramerate = _fps;
            var end = new WaitForEndOfFrame();
            // The canvas takes the texture's size on the next frame: skip the first two.
            yield return end;
            yield return end;
            // Sound too: the audio renderer mixes exactly one frame of sound per captured frame.
            var sound = new List<float>();
            int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            AudioRenderer.Start();
            // The editor's «Mute Audio» silences the renderer too; while it renders, the speakers get nothing anyway.
            bool muted = UnityEditor.EditorUtility.audioMasterMute;
            UnityEditor.EditorUtility.audioMasterMute = false;
            int frame = 0, maxFrames = Mathf.RoundToInt(_max * _fps), tail = -1;
            while (frame < maxFrames)
            {
                yield return end;
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, _w, _h), 0, 0, false);
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(_dir, $"f{frame:00000}.jpg"), tex.EncodeToJPG(92));
                int n = AudioRenderer.GetSampleCountForCaptureFrame();
                if (n > 0)
                {
                    var buf = new NativeArray<float>(n * channels, Allocator.Temp);
                    AudioRenderer.Render(buf);
                    sound.AddRange(buf);
                    buf.Dispose();
                }
                frame++;
                if (_stage.Finished && tail < 0) tail = Mathf.RoundToInt(0.5f * _fps);
                if (tail >= 0 && tail-- == 0) break;
            }
            AudioRenderer.Stop();
            UnityEditor.EditorUtility.audioMasterMute = muted;
            WriteWav(Path.Combine(_dir, "sound.wav"), sound, channels, AudioSettings.outputSampleRate);
            Time.captureFramerate = 0;
            cam.targetTexture = null;
            rt.Release();
            File.WriteAllText(done, frame + " frames, " + _fps + " fps, " + _w + "x" + _h);
        }

        private static void WriteWav(string path, List<float> data, int channels, int rate)
        {
            using var w = new BinaryWriter(File.Create(path));
            int bytes = data.Count * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + bytes);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)channels);
            w.Write(rate);
            w.Write(rate * channels * 2);
            w.Write((short)(channels * 2));
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(bytes);
            foreach (var f in data) w.Write((short)(Mathf.Clamp(f, -1f, 1f) * 32767f));
        }
    }
}
#endif
