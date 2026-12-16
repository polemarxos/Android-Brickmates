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
            src = new AudioSource[10];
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
            ApplySettings();
        }

        public void ApplySettings() => AudioListener.volume = Save.Sound ? 1f : 0f;

        public void Play(string name, float vol = 1f, float pitch = 1f)
        {
            if (!Save.Sound || !clips.TryGetValue(name, out var c)) return;
            var s = src[next++ % src.Length];
            s.pitch = pitch;
            s.PlayOneShot(c, vol);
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
