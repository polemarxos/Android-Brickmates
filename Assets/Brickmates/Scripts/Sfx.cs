using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    /// <summary>Little synthesised sounds, made once at start (no audio files).</summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] src;
        int next;
        const int Rate = 44100;

        void Awake()
        {
            I = this;
            src = new AudioSource[16];
            for (int i = 0; i < src.Length; i++) { src[i] = gameObject.AddComponent<AudioSource>(); src[i].playOnAwake = false; }
            Make("paddle", 0.09f, (t, k) => Sq(t, 330f + 140f * (1f - k)) * Env(k, 0.01f) * 0.45f);
            Make("brick", 0.07f, (t, k) => Tri(t, 720f) * Env(k, 0.005f) * 0.5f);
            Make("break", 0.16f, (t, k) => (Tri(t, 880f - 300f * k) * 0.6f + Noise() * 0.25f * (1f - k)) * Env(k, 0.005f) * 0.55f);
            Make("steel", 0.18f, (t, k) => (Sin(t, 1250f) + Sin(t, 1870f) * 0.6f) * Env(k, 0.002f) * 0.3f);
            Make("twin", 0.14f, (t, k) => Sin(t, k < 0.5f ? 990f : 1320f) * Env(k, 0.01f) * 0.45f);
            Make("twinbreak", 0.35f, (t, k) => (Tri(t, k < 0.3f ? 660f : k < 0.6f ? 880f : 1320f) * 0.6f + Noise() * 0.15f * (1f - k)) * Env(k, 0.005f) * 0.55f);
            Make("gift", 0.22f, (t, k) => Sin(t, 520f + 520f * k) * Env(k, 0.02f) * 0.35f);
            Make("catch", 0.3f, (t, k) => Tri(t, k < 0.33f ? 784f : k < 0.66f ? 988f : 1319f) * Env(k, 0.01f) * 0.5f);
            Make("lose", 0.6f, (t, k) => Sq(t, 300f - 180f * k) * Env(k, 0.01f) * 0.35f);
            Make("super", 0.5f, (t, k) => (Sq(t, 300f + 900f * k) * 0.5f + Sin(t, 600f + 1800f * k) * 0.5f) * Env(k, 0.01f) * 0.4f);
            Make("clear", 0.8f, (t, k) => Tri(t, k < 0.2f ? 523f : k < 0.4f ? 659f : k < 0.6f ? 784f : 1047f) * Env(k, 0.01f) * 0.5f);
            Make("over", 0.9f, (t, k) => Tri(t, k < 0.25f ? 392f : k < 0.5f ? 330f : k < 0.75f ? 262f : 196f) * Env(k, 0.01f) * 0.5f);
            Make("boss", 0.2f, (t, k) => (Sin(t, 110f - 40f * k) + Noise() * 0.3f) * Env(k, 0.003f) * 0.6f);
            Make("wall", 0.04f, (t, k) => Tri(t, 520f) * Env(k, 0.003f) * 0.18f);
            Make("click", 0.05f, (t, k) => Sin(t, 900f) * Env(k, 0.003f) * 0.3f);
            // sounds for the animations
            Make("chip", 0.07f, (t, k) => (Noise() * Mathf.Pow(1f - k, 3f) * 0.7f + Tri(t, 1500f - 500f * k) * 0.3f) * Env(k, 0.002f) * 0.5f);
            Make("shards", 0.32f, (t, k) =>
                (Sin(t, 2637f) * Mathf.Pow(1f - Mathf.Clamp01(k * 2.2f), 2f) + Sin(t, 3322f) * Mathf.Pow(1f - Mathf.Clamp01((k - 0.15f) * 2.5f), 2f) * (k > 0.15f ? 1f : 0f)
                 + Sin(t, 4186f) * Mathf.Pow(1f - Mathf.Clamp01((k - 0.3f) * 3f), 2f) * (k > 0.3f ? 1f : 0f)) * 0.22f + Noise() * 0.08f * Mathf.Pow(1f - k, 4f));
            Make("clang", 0.5f, (t, k) => (Sin(t, 523f) * 0.5f + Sin(t, 1410f) * 0.4f + Sin(t, 2180f) * 0.3f + Sin(t, 3020f) * 0.2f) * Mathf.Pow(1f - k, 2.2f) * Mathf.Min(1f, k * 400f) * 0.32f
                + Noise() * Mathf.Pow(1f - k, 30f) * 0.4f);
            Make("boing", 0.13f, (t, k) => Sin(t, 180f + 160f * k + Mathf.Sin(t * 90f) * 12f) * Env(k, 0.005f) * 0.5f);
            Make("land", 0.1f, (t, k) => (Sin(t, 150f - 70f * k) * 0.8f + Noise() * 0.25f * Mathf.Pow(1f - k, 4f)) * Env(k, 0.003f) * 0.6f);
            {
                float lp = 0f;
                Make("whoosh", 0.6f, (t, k) => { float c = 0.02f + 0.25f * Mathf.Sin(k * Mathf.PI); lp += (Noise() - lp) * c; return lp * Mathf.Sin(k * Mathf.PI) * 1.4f; });
            }
            {
                float lp = 0f;
                Make("boom", 0.8f, (t, k) => { lp += (Noise() - lp) * 0.06f; return (Sin(t, 75f - 40f * k) * 0.8f + lp * 1.6f) * Env(k, 0.002f) * 0.75f; });
            }
            Make("slowmo", 0.55f, (t, k) => Sin(t, 520f - 380f * k + Mathf.Sin(t * 30f) * 15f) * Mathf.Sin(k * Mathf.PI) * 0.3f);
            Make("shatter", 0.4f, (t, k) => (Noise() * Mathf.Pow(1f - k, 5f) * 0.5f + Sin(t, 3500f + 800f * Mathf.Sin(k * 40f)) * Mathf.Pow(1f - k, 3f) * 0.2f
                + Sin(t, 2200f) * Mathf.Pow(1f - Mathf.Clamp01((k - 0.2f) * 2f), 2f) * (k > 0.2f ? 0.15f : 0f)) * 0.8f);
            Make("zap", 0.09f, (t, k) => Sq(t, 1900f - 1300f * k) * Env(k, 0.002f) * 0.3f);
            Make("pop", 0.08f, (t, k) => Sin(t, 800f + 900f * k) * Env(k, 0.004f) * 0.45f);
            ApplySettings();
        }

        public void ApplySettings() => AudioListener.volume = Save.Sound ? 1f : 0f;

        public void Play(string name, float vol = 1f, float pitch = 1f)
        {
            if (!Save.Sound || !clips.TryGetValue(name, out var c)) return;
            if (Game.VideoSfxLog != null)   // trailer recording (build server only): note the sound and its frame
                Game.VideoSfxLog.WriteLine(Game.VideoFrame + " sfx " + name + " " + vol.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                    + " " + pitch.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " 0");
            var s = src[next++ % src.Length];
            s.pitch = pitch;
            s.PlayOneShot(c, vol);
        }

        /// <summary>Trailer recording only: every sound saved once as a 16-bit mono WAV.</summary>
        public void DumpClips(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            foreach (var kv in clips)
            {
                var c = kv.Value;
                var d = new float[c.samples * c.channels];
                c.GetData(d, 0);
                using (var w = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(dir, kv.Key + ".wav"))))
                {
                    int bytes = d.Length * 2;
                    w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                    w.Write(16); w.Write((short)1); w.Write((short)c.channels); w.Write(c.frequency); w.Write(c.frequency * c.channels * 2);
                    w.Write((short)(c.channels * 2)); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                    foreach (var v in d) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
                }
            }
        }

        static System.Random rnd = new System.Random(7);
        static float Noise() => (float)(rnd.NextDouble() * 2.0 - 1.0);
        static float Sin(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
        static float Sq(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t) > 0f ? 0.6f : -0.6f;
        static float Tri(float t, float f) { float x = Mathf.Repeat(t * f, 1f); return 4f * Mathf.Abs(x - 0.5f) - 1f; }
        static float Env(float k, float attack) => Mathf.Min(1f, k / Mathf.Max(attack * 10f, 1e-3f)) * Mathf.Pow(1f - k, 1.6f);

        void Make(string name, float len, System.Func<float, float, float> f)
        {
            int n = Mathf.CeilToInt(len * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)Rate, i / (float)n), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            clips[name] = c;
        }
    }
}
