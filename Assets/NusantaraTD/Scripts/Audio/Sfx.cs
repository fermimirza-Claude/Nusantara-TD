using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Efek suara & musik. Rekaman di Resources/Audio/<nama>.ogg dipakai bila ada; selain itu disintesis dari kode.
    /// Musik tiap bab tetap dari MusicSynth; musik menu & boss dari berkas (dialirkan, hemat RAM).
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
            sources = new AudioSource[12];
            for (int i = 0; i < sources.Length; i++) { sources[i] = gameObject.AddComponent<AudioSource>(); sources[i].playOnAwake = false; }
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true; music.volume = MusicVol; music.playOnAwake = false;
            ApplyMaster();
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
            float now = Time.unscaledTime;
            if (lastPlay.TryGetValue(name, out var t) && now - t < 0.06f) return;
            var c = Pick(name);
            if (c == null) return;
            lastPlay[name] = now;
            var s = sources[next];
            next = (next + 1) % sources.Length;
            s.pitch = pitch * Random.Range(0.94f, 1.06f);
            s.PlayOneShot(c, vol);
        }

        // ------------------------------------------------------------------ variasi rekaman
        readonly Dictionary<string, AudioClip[]> takes = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, int> lastTake = new Dictionary<string, int>();

        /// <summary>
        /// Rekaman untuk satu nama: klip dasar + variasi "nama_2", "nama_3" (dipilih acak, tidak pernah sama dua kali berturut-turut).
        /// Nama yang tidak disintesis (raung_*, seru_*) dimuat dari Resources saat pertama kali dibutuhkan.
        /// </summary>
        AudioClip Pick(string name)
        {
            if (!takes.TryGetValue(name, out var set))
            {
                var list = new List<AudioClip>();
                if (clips.TryGetValue(name, out var b) && b != null) list.Add(b);
                else
                {
                    var rec = Resources.Load<AudioClip>("Audio/" + Alias(name));
                    if (rec != null) list.Add(rec);
                }
                for (int i = 2; list.Count > 0 && i <= 5; i++)
                {
                    var v = Resources.Load<AudioClip>("Audio/" + name + "_" + i);
                    if (v == null) break;
                    list.Add(v);
                }
                takes[name] = set = list.ToArray();
            }
            if (set.Length == 0) return null;
            if (set.Length == 1) return set[0];
            lastTake.TryGetValue(name, out int prev);
            int k = (prev + 1 + Random.Range(0, set.Length - 1)) % set.Length;
            lastTake[name] = k;
            return set[k];
        }

        /// <summary>Seruan hero: beberapa hero berbagi rekaman yang sama; Barong memakai raungan topeng.</summary>
        static string Alias(string name)
        {
            switch (name)
            {
                case "seru_barong": case "seru_lembuswana": return "raung_singa_barong";
                case "seru_srikandi": case "seru_mandalika": case "seru_candrakirana": return "seru_f1";
                case "seru_cutnyak": case "seru_timunmas": return "seru_f2";
                case "seru_bundo": return "seru_f3";
                case "seru_gatotkaca": case "seru_hanoman": case "seru_gajahmada": case "seru_tambunbungai": return "seru_m5";
                case "seru_pitung": case "seru_sakera": case "seru_sawerigading": return "seru_m1";
                case "seru_hangtuah": case "seru_pattimura": case "seru_kabayan": return "seru_m2";
                case "seru_diponegoro": case "seru_panglimaburung": return "seru_m3";
                case "seru_siliwangi": case "seru_biwar": case "seru_pahitlidah": return "seru_m4";
                default: return name;
            }
        }

        // ------------------------------------------------------------------ suasana alam per bab
        AudioSource ambience;
        const float AmbVol = 0.16f;
        static readonly string[] AmbOf = { "hutan", "gunung", "pantai", "hutan", "gunung", "gunung", "pantai", "hutan", "pantai", "pantai" };

        /// <summary>Suara alam pelan di bawah musik (hutan, pantai, pegunungan). chapterIndex &lt; 0 = berhenti.</summary>
        public void SetAmbience(int chapterIndex)
        {
            if (ambience == null)
            {
                ambience = gameObject.AddComponent<AudioSource>();
                ambience.loop = true; ambience.playOnAwake = false; ambience.volume = 0f;
            }
            if (!Enabled || chapterIndex < 0) { ambience.Stop(); return; }
            var c = Resources.Load<AudioClip>("Audio/amb_" + AmbOf[Mathf.Clamp(chapterIndex, 0, AmbOf.Length - 1)]);
            if (c == null) { ambience.Stop(); return; }
            if (ambience.clip == c && ambience.isPlaying) return;
            ambience.clip = c; ambience.volume = 0f;
            ambience.Play();
        }

        // ------------------------------------------------------------------ musik per bab
        // Klip musik dirender MusicSynth di thread latar (tidak membekukan layar), lalu dibuat AudioClip di thread utama.
        // Cache: musik menu + musik bab terakhir saja (hemat RAM).
        const float MusicBase = 0.32f;
        const string MasterKey = "NTD_VolMaster", MusicVolKey = "NTD_VolMusic";
        static float musicLevel = -1f;

        /// <summary>Volume semua suara, 0..1 (setelan perangkat).</summary>
        public static float Master
        {
            get => PlayerPrefs.GetFloat(MasterKey, 1f);
            set { PlayerPrefs.SetFloat(MasterKey, Mathf.Clamp01(value)); ApplyMaster(); }
        }
        public static void ApplyMaster() { AudioListener.volume = Master; }

        /// <summary>Volume musik terhadap efek suara, 0..1 (setelan perangkat).</summary>
        public static float MusicLevel
        {
            get { if (musicLevel < 0f) musicLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolKey, 1f)); return musicLevel; }
            set
            {
                musicLevel = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicVolKey, musicLevel);
                if (I != null && I.music.isPlaying) I.music.volume = MusicVol;
            }
        }
        static float MusicVol => MusicBase * MusicLevel;
        const int MenuStyle = 11, BossStyle = 99;
        const string MusicKey = "NTD_Music";
        static int musicOn = -1;

        /// <summary>Musik terpisah dari efek suara (setelan perangkat).</summary>
        public static bool MusicEnabled
        {
            get { if (musicOn < 0) musicOn = PlayerPrefs.GetInt(MusicKey, 1); return musicOn == 1; }
            set { musicOn = value ? 1 : 0; PlayerPrefs.SetInt(MusicKey, musicOn); PlayerPrefs.Save(); }
        }

        /// <summary>Musik boss saat boss di peta; kembali ke musik bab setelah semua boss tumbang.</summary>
        public static void BossMusic(bool on)
        {
            if (I == null || !Enabled || !MusicEnabled) return;
            I.RequestMusic(on && I.HasFileMusic(BossStyle) ? BossStyle : I.battleStyle);
        }

        bool HasFileMusic(int style)
        {
            string f = style == MenuStyle ? "Audio/music_menu" : style == BossStyle ? "Audio/music_boss" : null;
            if (f == null) return false;
            if (musicClips.TryGetValue(style, out var c) && c != null) return true;
            c = Resources.Load<AudioClip>(f);
            if (c == null) return false;
            musicClips[style] = c;
            return true;
        }
        readonly Dictionary<int, AudioClip> musicClips = new Dictionary<int, AudioClip>();
        System.Threading.Tasks.Task<float[]> pending;
        int pendingStyle = -1, wantStyle = -1, battleStyle = 4;

        /// <summary>Musik khas bab (dipanggil saat stage dimulai).</summary>
        public void PlayChapterMusic(int chapterIndex, bool endless)
        {
            battleStyle = MusicSynth.StyleFor(chapterIndex, endless);
            SetMusic(true);
        }

        public void SetMusic(bool battle)
        {
            if (!Enabled || !MusicEnabled) { music.Stop(); wantStyle = -1; return; }
            RequestMusic(battle ? battleStyle : MenuStyle);
        }

        public void StopMusic() { music.Stop(); SetAmbience(-1); }

        void RequestMusic(int style)
        {
            wantStyle = style;
            HasFileMusic(style);
            if (musicClips.TryGetValue(style, out var c) && c != null) { SwitchTo(c); return; }
            if (pending == null) StartRender(style);
        }

        void StartRender(int style)
        {
            pendingStyle = style;
            pending = System.Threading.Tasks.Task.Run(() => MusicSynth.Render(style, 1));
        }

        void SwitchTo(AudioClip c)
        {
            if (music.clip == c && music.isPlaying) return;
            music.clip = c;
            music.volume = 0f;          // masuk pelan (fade-in di Update)
            music.Play();
        }

        void Update()
        {
            if (pending != null && pending.IsCompleted)
            {
                float[] data = pending.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? pending.Result : null;
                int st = pendingStyle;
                pending = null;
                if (data != null)
                {
                    var c = AudioClip.Create("music_" + st, data.Length, 1, MusicSynth.SR, false);
                    c.SetData(data, 0);
                    // buang klip lama selain menu & yang sedang diminta
                    var drop = new List<int>();
                    foreach (var kv in musicClips) if (kv.Key != MenuStyle && kv.Key != BossStyle && kv.Key != st && kv.Key != wantStyle) drop.Add(kv.Key);
                    foreach (var k in drop) { if (music.clip == musicClips[k]) music.Stop(); Destroy(musicClips[k]); musicClips.Remove(k); }
                    musicClips[st] = c;
                }
                if (wantStyle >= 0 && Enabled && MusicEnabled)
                {
                    if (musicClips.TryGetValue(wantStyle, out var w) && w != null) SwitchTo(w);
                    else if (wantStyle != st) StartRender(wantStyle);
                }
            }
            if (ambience != null && ambience.isPlaying && ambience.volume < AmbVol)
                ambience.volume = Mathf.MoveTowards(ambience.volume, AmbVol, Time.unscaledDeltaTime * AmbVol / 2f);
            float mv = MusicVol;
            if (music.isPlaying && music.volume < mv)
                music.volume = Mathf.MoveTowards(music.volume, mv, Time.unscaledDeltaTime * MusicBase / 1.5f);
        }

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

            // rekaman menggantikan sintesis bila tersedia
            foreach (var n in new List<string>(clips.Keys))
            {
                var rec = Resources.Load<AudioClip>("Audio/" + n);
                if (rec != null) clips[n] = rec;
            }

            SetMusic(false);   // musik menu disiapkan sejak awal
        }
    }
}
