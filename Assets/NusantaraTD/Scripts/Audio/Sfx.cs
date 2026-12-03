using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Efek suara & musik gamelan yang disintesis langsung dari kode (tanpa file audio).
    /// Ganti dengan AudioClip asli kapan saja lewat Sfx.Override(nama, clip).
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        public static bool Enabled = true;
        const int SR = 22050;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlay = new Dictionary<string, float>();
        AudioSource[] sources;
        AudioSource music;
        int next;

        void Awake()
        {
            I = this;
            sources = new AudioSource[8];
            for (int i = 0; i < sources.Length; i++) { sources[i] = gameObject.AddComponent<AudioSource>(); sources[i].playOnAwake = false; }
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true; music.volume = 0.32f; music.playOnAwake = false;
            Build();
        }

        public void Override(string name, AudioClip clip) { clips[name] = clip; }

        public static void Play(string name, float vol = 1f, float pitch = 1f)
        {
            if (I == null || !Enabled) return;
            I.PlayInternal(name, vol, pitch);
        }

        void PlayInternal(string name, float vol, float pitch)
        {
            if (!clips.TryGetValue(name, out var c)) return;
            float now = Time.unscaledTime;
            if (lastPlay.TryGetValue(name, out var t) && now - t < 0.06f) return;
            lastPlay[name] = now;
            var s = sources[next];
            next = (next + 1) % sources.Length;
            s.pitch = pitch * Random.Range(0.94f, 1.06f);
            s.PlayOneShot(c, vol);
        }

        public void SetMusic(bool battle)
        {
            if (!Enabled) { music.Stop(); return; }
            var c = clips[battle ? "music_battle" : "music_menu"];
            if (music.clip == c && music.isPlaying) return;
            music.clip = c;
            music.Play();
        }

        public void StopMusic() { music.Stop(); }

        // ------------------------------------------------------------------ sintesis
        delegate float Gen(float t, float dur);

        AudioClip Make(string name, float dur, Gen g)
        {
            int n = Mathf.CeilToInt(dur * SR);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(g(i / (float)SR, dur), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(data, 0);
            clips[name] = c;
            return c;
        }

        static readonly System.Random noiseRng = new System.Random(7);
        static float Noise() => (float)noiseRng.NextDouble() * 2f - 1f;
        static float Sin(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);
        static float Env(float t, float a, float d) => t < a ? t / a : Mathf.Exp(-(t - a) / d);

        // nada gamelan: logam dengan harmonik tidak harmonis
        static float Metal(float f, float t, float decay)
        {
            return (Sin(f, t) + 0.5f * Sin(f * 2.76f, t) * Mathf.Exp(-t * 6f) + 0.25f * Sin(f * 5.4f, t) * Mathf.Exp(-t * 12f)) * Mathf.Exp(-t / decay);
        }

        void Build()
        {
            Make("panah", 0.18f, (t, d) => (Noise() * 0.4f * Mathf.Exp(-t * 40f) + Sin(900 - t * 2500, t) * 0.3f) * Env(t, 0.002f, 0.05f));
            Make("meriam", 0.6f, (t, d) => (Noise() * Mathf.Exp(-t * 7f) * 0.8f + Sin(60 - t * 40, t) * Mathf.Exp(-t * 5f)) * 0.9f);
            Make("ledak", 0.5f, (t, d) => Noise() * Mathf.Exp(-t * 8f) * 0.7f + Sin(45, t) * Mathf.Exp(-t * 6f) * 0.6f);
            Make("sihir", 0.35f, (t, d) => Sin(500 + t * 1400, t) * 0.35f * Env(t, 0.02f, 0.1f) + Sin(1000 + t * 2800, t) * 0.12f * Env(t, 0.02f, 0.08f));
            Make("petir", 0.35f, (t, d) => (Mathf.Sign(Sin(120 + Noise() * 60, t)) * 0.3f + Noise() * 0.5f) * Mathf.Exp(-t * 9f));
            Make("es", 0.4f, (t, d) => (Sin(1800, t) * 0.2f + Sin(2400, t) * 0.15f + Noise() * 0.1f) * Mathf.Exp(-t * 8f));
            Make("hit", 0.1f, (t, d) => Noise() * 0.4f * Mathf.Exp(-t * 50f) + Sin(200, t) * 0.3f * Mathf.Exp(-t * 30f));
            Make("tebas", 0.15f, (t, d) => Noise() * 0.35f * Env(t, 0.01f, 0.03f) * Sin(3000, t));
            Make("koin", 0.25f, (t, d) => (t < 0.08f ? Sin(1318, t) : Sin(1760, t)) * 0.3f * Mathf.Exp(-t * 10f));
            Make("bangun", 0.4f, (t, d) => Sin(110 - t * 60, t) * 0.6f * Mathf.Exp(-t * 9f) + Noise() * 0.25f * Mathf.Exp(-t * 20f));
            Make("jual", 0.35f, (t, d) => (Sin(1100, t) * 0.25f + Sin(660, t) * 0.2f) * Mathf.Exp(-t * 9f));
            Make("klik", 0.06f, (t, d) => Sin(1400, t) * 0.25f * Mathf.Exp(-t * 60f));
            Make("mati", 0.3f, (t, d) => Sin(300 - t * 600, t) * 0.25f * Mathf.Exp(-t * 8f) + Noise() * 0.1f * Mathf.Exp(-t * 15f));
            Make("bocor", 0.5f, (t, d) => Sin(220 - t * 120, t) * 0.4f * Mathf.Exp(-t * 4f));
            Make("gong", 2.5f, (t, d) => Metal(98f, t, 1.2f) * 0.6f + Sin(49f, t) * 0.25f * Mathf.Exp(-t * 1.2f));
            Make("bonang", 0.6f, (t, d) => Metal(587f, t, 0.25f) * 0.4f);
            Make("hero", 0.8f, (t, d) => (Sin(196, t) + Sin(294, t) * 0.6f) * 0.3f * Env(t, 0.01f, 0.25f) + Noise() * 0.3f * Mathf.Exp(-t * 12f));
            Make("boss", 2.2f, (t, d) => (Sin(41, t) * 0.7f + Noise() * 0.2f) * Mathf.Abs(Sin(1.6f, t)) * Mathf.Exp(-t * 0.8f));
            Make("levelup", 0.6f, (t, d) => { float[] n = { 523, 659, 784, 1046 }; int k = Mathf.Min(3, (int)(t / 0.12f)); return Sin(n[k], t) * 0.25f * Mathf.Exp(-(t - k * 0.12f) * 6f); });
            // pentatonik slendro (perkiraan)
            float[] sl = { 293f, 336f, 387f, 444f, 510f, 586f, 672f, 774f };
            Make("menang", 2.2f, (t, d) => { int k = Mathf.Min(7, (int)(t / 0.16f)); return Metal(sl[k], t - k * 0.16f, 0.5f) * 0.3f + (t > 1.2f ? Metal(98f, t - 1.2f, 1f) * 0.4f : 0f); });
            Make("kalah", 2.0f, (t, d) => { float[] n = { 444f, 387f, 336f, 293f }; int k = Mathf.Min(3, (int)(t / 0.35f)); return Metal(n[k], t - k * 0.35f, 0.6f) * 0.35f; });

            BuildMusic("music_menu", 9.6f, 0.4f, sl, 1);
            BuildMusic("music_battle", 6.4f, 0.2f, sl, 2);
        }

        /// <summary>Pola gamelan sederhana: saron (melodi), bonang (imbal), kenong & gong.</summary>
        void BuildMusic(string name, float dur, float beat, float[] scale, int seed)
        {
            int n = Mathf.CeilToInt(dur * SR);
            var data = new float[n];
            var rng = new System.Random(seed);
            int beats = Mathf.RoundToInt(dur / beat);
            int[] melody = new int[beats];
            int cur = 2;
            for (int i = 0; i < beats; i++) { cur = Mathf.Clamp(cur + rng.Next(-2, 3), 0, 5); melody[i] = cur; }
            for (int b = 0; b < beats; b++)
            {
                int start = Mathf.RoundToInt(b * beat * SR);
                float f = scale[melody[b]];
                bool strong = b % 4 == 0;
                int len = Mathf.Min(n - start, Mathf.RoundToInt(1.2f * SR));
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)SR;
                    float v = Metal(f, t, strong ? 0.5f : 0.3f) * (strong ? 0.22f : 0.15f);
                    if (b % 2 == 1) v += Metal(f * 2f, t, 0.12f) * 0.06f;
                    data[start + i] += v;
                }
                if (b % 8 == 4)
                {
                    int l2 = Mathf.Min(n - start, Mathf.RoundToInt(1.5f * SR));
                    for (int i = 0; i < l2; i++) { float t = i / (float)SR; data[start + i] += Metal(196f, t, 0.6f) * 0.12f; }
                }
            }
            // gong di awal (juga terdengar menyambung saat loop)
            int gl = Mathf.Min(n, Mathf.RoundToInt(3f * SR));
            for (int i = 0; i < gl; i++) { float t = i / (float)SR; data[i] += (Metal(98f, t, 1.4f) * 0.25f + Sin(49f, t) * 0.12f * Mathf.Exp(-t)); }
            // kendang ringan
            for (int b = 0; b < beats; b++)
            {
                if (b % 2 != 0 && rng.NextDouble() < 0.6) continue;
                int start = Mathf.RoundToInt(b * beat * SR);
                int len = Mathf.Min(n - start, Mathf.RoundToInt(0.15f * SR));
                for (int i = 0; i < len; i++) { float t = i / (float)SR; data[start + i] += Sin(90 - t * 200, t) * 0.18f * Mathf.Exp(-t * 25f); }
            }
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(data, 0);
            clips[name] = c;
        }
    }
}
