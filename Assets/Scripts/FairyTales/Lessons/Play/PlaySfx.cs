using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FairyTales.Lessons.Play
{
    /// <summary>
    /// Sounds of actions. Until the real sounds are made (plan stage 6), every sound is synthesised in code,
    /// so a play-through is never silent; a clip in Resources/Play/sfx/&lt;name&gt; replaces the stand-in.
    /// Each play gets a slightly different pitch, so repeats don't drill the ear.
    /// </summary>
    public class PlaySfx : MonoBehaviour
    {
        private const int Rate = 44100;
        private readonly Dictionary<string, AudioClip> _clips = new();
        private readonly List<AudioSource> _sources = new();
        private readonly Dictionary<string, float> _last = new();
        public float volume = 0.8f;
        /// <summary>Lowered while the voice speaks (PlayStage).</summary>
        [System.NonSerialized] public float duck = 1f;

        private void Awake()
        {
            for (int i = 0; i < 10; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                _sources.Add(s);
            }
        }

        /// <summary>Plays <paramref name="name"/>; the same sound again within <paramref name="gap"/> s is skipped.</summary>
        public void Play(string name, float vol = 1f, float jitter = 0.08f, float gap = 0.04f, float pitch = 1f)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (_last.TryGetValue(name, out var t) && Time.unscaledTime - t < gap) return;
            _last[name] = Time.unscaledTime;
            var clip = Clip(name);
            if (clip == null) return;
            AudioSource free = null;
            foreach (var s in _sources) if (!s.isPlaying) { free = s; break; }
            free ??= _sources[Random.Range(0, _sources.Count)];
            free.clip = clip;
            free.pitch = pitch * (1f + Random.Range(-jitter, jitter));
            free.volume = volume * vol * duck;
            free.Play();
        }

        private AudioClip Clip(string name)
        {
            if (_clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Play/sfx/" + name);
            if (c == null) c = Synth(name);
            _clips[name] = c;
            return c;
        }

        // ─────────────────────────── stand-in synthesis ───────────────────────────

        private static AudioClip Synth(string name)
        {
            var rnd = new System.Random(name.GetHashCode());
            float Noise() => (float)(rnd.NextDouble() * 2.0 - 1.0);
            float[] d;
            switch (name)
            {
                case "pop": // a bright bubble pop: quick upward sweep
                    d = Tone(0.09f, t => Mathf.Lerp(520f, 1250f, Mathf.Sqrt(t / 0.09f)), t => Mathf.Exp(-t / 0.028f) * 0.55f);
                    break;
                case "pick": // lifting something: a soft short blip
                    d = Tone(0.06f, t => Mathf.Lerp(620f, 880f, t / 0.06f), t => Mathf.Sin(Mathf.PI * t / 0.06f) * 0.3f);
                    break;
                case "plop": // something soft lands: low thud, a little noise
                {
                    d = Tone(0.16f, t => Mathf.Lerp(300f, 105f, Mathf.Sqrt(t / 0.16f)), t => Mathf.Exp(-t / 0.05f) * 0.65f);
                    float lp = 0f;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        lp += (Noise() - lp) * 0.15f;
                        d[i] += lp * Mathf.Exp(-t / 0.012f) * 0.5f;
                    }
                    break;
                }
                case "back": // missed: a soft descending «boing»
                    d = Tone(0.22f, t => 380f - 140f * t / 0.22f + 25f * Mathf.Sin(t * 60f), t => Mathf.Exp(-t / 0.08f) * 0.35f);
                    break;
                case "whoosh": // the camera moves, something flies
                {
                    float len = 0.32f;
                    d = new float[(int)(len * Rate)];
                    float lp = 0f;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate, x = t / len;
                        float cut = 0.02f + 0.12f * Mathf.Sin(Mathf.PI * x);
                        lp += (Noise() - lp) * cut;
                        d[i] = lp * Mathf.Sin(Mathf.PI * x) * Mathf.Sin(Mathf.PI * x) * 0.9f;
                    }
                    break;
                }
                case "chime": // a step done: two bell notes
                {
                    float len = 0.9f;
                    d = new float[(int)(len * Rate)];
                    Bell(d, 0f, 1568f, 0.35f, 0.28f);
                    Bell(d, 0.09f, 2093f, 0.4f, 0.24f);
                    break;
                }
                case "fanfare": // the level done: a little rising arpeggio
                {
                    float len = 1.6f;
                    d = new float[(int)(len * Rate)];
                    float[] notes = { 1047f, 1319f, 1568f, 2093f };
                    for (int k = 0; k < notes.Length; k++) Bell(d, k * 0.11f, notes[k], 0.45f, 0.22f);
                    Bell(d, 0.5f, 2637f, 0.6f, 0.16f);
                    break;
                }
                case "sparkle": // magic glitter: a few random high pings
                {
                    float len = 0.6f;
                    d = new float[(int)(len * Rate)];
                    for (int k = 0; k < 6; k++) Bell(d, k * 0.06f + (float)rnd.NextDouble() * 0.03f, 2400f + (float)rnd.NextDouble() * 2200f, 0.12f, 0.09f);
                    break;
                }
                case "squish": // kneading, soft things: a wet low wobble
                {
                    float len = 0.2f;
                    d = new float[(int)(len * Rate)];
                    float lp = 0f;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate, x = t / len;
                        lp += (Noise() - lp) * 0.06f;
                        float f = 140f + 60f * Mathf.Sin(t * 90f);
                        d[i] = (lp * 1.6f + Mathf.Sin(2f * Mathf.PI * f * t) * 0.25f) * Mathf.Sin(Mathf.PI * x) * 0.55f;
                    }
                    break;
                }
                case "splash": // into water or oil
                {
                    float len = 0.35f;
                    d = new float[(int)(len * Rate)];
                    float lp = 0f;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        lp += (Noise() - lp) * 0.35f;
                        d[i] = lp * Mathf.Exp(-t / 0.09f) * 0.7f;
                    }
                    break;
                }
                case "sizzle": // frying: crackles
                {
                    float len = 0.7f;
                    d = new float[(int)(len * Rate)];
                    float hp = 0f, prev = 0f;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate, x = t / len;
                        float n = Noise();
                        hp = 0.9f * (hp + n - prev);
                        prev = n;
                        float crackle = rnd.NextDouble() < 0.0015 ? 1f : 0f;
                        d[i] = (hp * 0.12f + crackle * Noise() * 0.6f) * Mathf.Sin(Mathf.PI * x);
                    }
                    break;
                }
                case "shake": // a sieve or a rattle
                {
                    float len = 0.12f;
                    d = new float[(int)(len * Rate)];
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        d[i] = Noise() * Mathf.Exp(-t / 0.03f) * 0.25f;
                    }
                    break;
                }
                case "pour": // a short gurgle of pouring water
                {
                    float len = 0.25f;
                    d = new float[(int)(len * Rate)];
                    float lp = 0f;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate, x = t / len;
                        lp += (Noise() - lp) * 0.08f;
                        float f = 420f + 160f * Mathf.Sin(t * 37f);
                        d[i] = (lp * 0.9f + Mathf.Sin(2f * Mathf.PI * f * t) * 0.12f) * Mathf.Sin(Mathf.PI * x) * 0.6f;
                    }
                    break;
                }
                case "tick": // a guide is touched, a cut line
                    d = Tone(0.03f, _ => 2100f, t => Mathf.Exp(-t / 0.008f) * 0.3f);
                    break;
                case "swish": // a knife or a rolling pin along a line
                {
                    float len = 0.18f;
                    d = new float[(int)(len * Rate)];
                    float hp = 0f, prev = 0f;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate, x = t / len;
                        float n = Noise();
                        hp = 0.7f * (hp + n - prev);
                        prev = n;
                        d[i] = hp * Mathf.Sin(Mathf.PI * x) * 0.35f;
                    }
                    break;
                }
                default:
                    return null;
            }
            var clip = AudioClip.Create("sfx_" + name, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        private static float[] Tone(float len, Func<float, float> freq, Func<float, float> env)
        {
            var d = new float[(int)(len * Rate)];
            double phase = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                phase += 2.0 * Math.PI * freq(t) / Rate;
                d[i] = (float)Math.Sin(phase) * env(t) * Mathf.Min(1f, i / 40f);
            }
            return d;
        }

        private static void Bell(float[] d, float start, float f, float decay, float amp)
        {
            int s = (int)(start * Rate);
            for (int i = s; i < d.Length; i++)
            {
                float t = (i - s) / (float)Rate;
                float e = Mathf.Exp(-t / decay) * Mathf.Min(1f, (i - s) / 60f);
                d[i] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t) * Mathf.Exp(-t / (decay * 0.3f))) * e * amp;
            }
        }
    }
}
