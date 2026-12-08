using System;

namespace NusantaraTD
{
    /// <summary>
    /// Musik latar per bab yang disintesis dari kode (tanpa file audio), tempo santai (~80–110 ketukan/menit).
    /// Murni C# tanpa API Unity sehingga aman dijalankan di thread latar (Sfx memanggilnya lewat Task).
    ///
    /// Setiap gaya = tangga nada + alat melodi + lapisan kedua + pola perkusi + gong/drone:
    ///  0 Aceh       — seurune kalee (tiup buluh) bertangga nada hijaz, rapa'i (rebana besar)
    ///  1 Minang     — talempong (gong kecil terang) bersahutan + saluang (suling tiup) berdesah
    ///  2 Sumsel     — gambus (petik) bernuansa Melayu + marwas (gendang kecil)
    ///  3 Sunda      — kacapi suling: petikan kecapi arpeggio + suling degung
    ///  4 Jawa Tengah— gamelan slendro irama lambat: saron, bonang imbal, kenong, gong ageng
    ///  5 Jawa Timur — gamelan pelog jula-juli: saron + kendang lebih bersemangat, bonang
    ///  6 Bali       — gamelan berombak (dua nada sedikit sumbang -> berdenyut) + kotekan saling isi
    ///  7 Kalimantan — sape Dayak (petik) dengan drone bas
    ///  8 Sulawesi   — kecapi Bugis + suling + gendang
    ///  9 Maluku-Papua — totobuang (deret gong) + tifa + suling bambu
    /// 10 Malam Satu Suro / mode tanpa akhir — gong & dengung gelap, melodi slendro jarang
    /// 11 Menu      — gamelan slendro sangat lambat & lembut
    /// </summary>
    public static class MusicSynth
    {
        public const int SR = 22050;
        const float TwoPi = (float)(Math.PI * 2.0);

        enum Lead { Gamelan, Shimmer, Pluck, Flute, Reed, Talempong }
        enum Drum { None, Kendang, Rapai, Tifa, Marwas }

        sealed class Style
        {
            public float root;        // Hz nada dasar melodi
            public float[] cents;     // tangga nada (sen dari nada dasar)
            public float beat;        // detik per ketukan (makin besar makin lambat)
            public int beats;         // panjang loop (ketukan)
            public Lead lead;
            public Lead second;       // lapisan kedua (imbal/arpeggio/kotekan)
            public float secondVol;
            public Drum drum;
            public float drumVol;
            public int gongEvery;     // ketukan per siklus gong (0 = tanpa gong)
            public float drone;       // volume dengung nada dasar (oktaf bawah)
            public float rest;        // peluang ketukan melodi kosong
            public float leadVol = 0.2f;
        }

        static Style Get(int id)
        {
            switch (id)
            {
                case 0: return new Style { root = 247f, cents = new float[] { 0, 100, 400, 500, 700, 800, 1000, 1200 }, beat = 0.6f, beats = 48,
                    lead = Lead.Reed, second = Lead.Pluck, secondVol = 0.07f, drum = Drum.Rapai, drumVol = 0.24f, gongEvery = 0, drone = 0.05f, rest = 0.2f, leadVol = 0.13f };
                case 1: return new Style { root = 392f, cents = new float[] { 0, 200, 400, 700, 900, 1200, 1400 }, beat = 0.55f, beats = 48,
                    lead = Lead.Talempong, second = Lead.Flute, secondVol = 0.09f, drum = Drum.Kendang, drumVol = 0.12f, gongEvery = 16, drone = 0f, rest = 0.12f };
                case 2: return new Style { root = 220f, cents = new float[] { 0, 200, 300, 500, 700, 800, 1000, 1200 }, beat = 0.6f, beats = 48,
                    lead = Lead.Pluck, second = Lead.Pluck, secondVol = 0.07f, drum = Drum.Marwas, drumVol = 0.2f, gongEvery = 0, drone = 0.04f, rest = 0.18f, leadVol = 0.22f };
                case 3: return new Style { root = 293f, cents = new float[] { 0, 115, 385, 700, 815, 1200, 1315 }, beat = 0.7f, beats = 40,
                    lead = Lead.Flute, second = Lead.Pluck, secondVol = 0.11f, drum = Drum.None, drumVol = 0f, gongEvery = 20, drone = 0f, rest = 0.25f, leadVol = 0.14f };
                case 4: return new Style { root = 293f, cents = new float[] { 0, 240, 480, 720, 960, 1200, 1440 }, beat = 0.7f, beats = 48,
                    lead = Lead.Gamelan, second = Lead.Gamelan, secondVol = 0.06f, drum = Drum.Kendang, drumVol = 0.1f, gongEvery = 16, drone = 0f, rest = 0.08f };
                case 5: return new Style { root = 293f, cents = new float[] { 0, 120, 270, 540, 670, 785, 950, 1200 }, beat = 0.5f, beats = 64,
                    lead = Lead.Gamelan, second = Lead.Gamelan, secondVol = 0.07f, drum = Drum.Kendang, drumVol = 0.17f, gongEvery = 16, drone = 0f, rest = 0.06f };
                case 6: return new Style { root = 330f, cents = new float[] { 0, 120, 260, 560, 680, 1200, 1320 }, beat = 0.5f, beats = 64,
                    lead = Lead.Shimmer, second = Lead.Shimmer, secondVol = 0.07f, drum = Drum.Kendang, drumVol = 0.11f, gongEvery = 16, drone = 0f, rest = 0.08f };
                case 7: return new Style { root = 262f, cents = new float[] { 0, 200, 500, 700, 900, 1200, 1400 }, beat = 0.65f, beats = 48,
                    lead = Lead.Pluck, second = Lead.Pluck, secondVol = 0.08f, drum = Drum.None, drumVol = 0f, gongEvery = 24, drone = 0.08f, rest = 0.2f, leadVol = 0.22f };
                case 8: return new Style { root = 277f, cents = new float[] { 0, 200, 400, 500, 700, 900, 1000, 1200 }, beat = 0.6f, beats = 48,
                    lead = Lead.Pluck, second = Lead.Flute, secondVol = 0.08f, drum = Drum.Kendang, drumVol = 0.14f, gongEvery = 0, drone = 0.03f, rest = 0.16f, leadVol = 0.2f };
                case 9: return new Style { root = 349f, cents = new float[] { 0, 200, 400, 700, 900, 1200, 1400 }, beat = 0.55f, beats = 48,
                    lead = Lead.Talempong, second = Lead.Flute, secondVol = 0.08f, drum = Drum.Tifa, drumVol = 0.22f, gongEvery = 16, drone = 0f, rest = 0.12f };
                case 10: return new Style { root = 196f, cents = new float[] { 0, 240, 480, 720, 960, 1200 }, beat = 0.9f, beats = 32,
                    lead = Lead.Gamelan, second = Lead.Flute, secondVol = 0.05f, drum = Drum.Kendang, drumVol = 0.08f, gongEvery = 8, drone = 0.1f, rest = 0.4f, leadVol = 0.16f };
                default: return new Style { root = 293f, cents = new float[] { 0, 240, 480, 720, 960, 1200, 1440 }, beat = 0.85f, beats = 32,
                    lead = Lead.Gamelan, second = Lead.Flute, secondVol = 0.05f, drum = Drum.None, drumVol = 0f, gongEvery = 16, drone = 0f, rest = 0.15f, leadVol = 0.17f };
            }
        }

        /// <summary>Gaya musik untuk bab (indeks 0–9), mode tanpa akhir (10) atau menu (11).</summary>
        public static int StyleFor(int chapterIndex, bool endless)
        {
            if (endless || chapterIndex >= 10) return 10;
            return chapterIndex < 0 ? 11 : chapterIndex;
        }

        // ------------------------------------------------------------ alat musik
        static float S(float f, float t) => (float)Math.Sin(TwoPi * f * t);
        static float E(float x) => (float)Math.Exp(x);

        static float Metal(float f, float t, float decay)
        {
            return (S(f, t) + 0.5f * S(f * 2.76f, t) * E(-t * 6f) + 0.25f * S(f * 5.4f, t) * E(-t * 12f)) * E(-t / decay);
        }

        static float Voice(Lead k, float f, float t, float len, Random r)
        {
            switch (k)
            {
                case Lead.Gamelan: return Metal(f, t, 0.55f);
                case Lead.Talempong: return (S(f, t) + 0.35f * S(f * 3.0f, t) * E(-t * 9f)) * E(-t / 0.35f) * Math.Min(1f, t * 400f);
                case Lead.Shimmer:   // ombak Bali: pasangan nada pengumbang-pengisep
                    return (Metal(f, t, 0.6f) + Metal(f * 1.012f, t, 0.6f)) * 0.55f;
                case Lead.Pluck:
                {
                    float a = Math.Min(1f, t * 600f);
                    return a * E(-t / 0.7f) * (S(f, t) + 0.5f * S(2f * f, t) * E(-t * 3f) + 0.3f * S(3f * f, t) * E(-t * 6f) + 0.12f * S(5f * f, t) * E(-t * 10f));
                }
                case Lead.Flute:
                {
                    float env = Math.Min(1f, t / 0.09f) * Math.Min(1f, Math.Max(0f, (len - t) / 0.15f));
                    float vib = 1f + 0.006f * S(5.2f, t) * Math.Min(1f, t / 0.4f);
                    float breath = (float)(r.NextDouble() * 2 - 1) * 0.06f;
                    return env * (S(f * vib, t) + 0.18f * S(2f * f * vib, t) + breath);
                }
                case Lead.Reed:
                {
                    float env = Math.Min(1f, t / 0.05f) * Math.Min(1f, Math.Max(0f, (len - t) / 0.1f));
                    float vib = 1f + 0.008f * S(6f, t);
                    float x = S(f * vib, t) * 2.2f;
                    return env * ((float)Math.Tanh(x) * 0.8f + 0.2f * S(3f * f * vib, t));
                }
            }
            return 0f;
        }

        static float DrumHit(Drum d, float t, bool accent, Random r)
        {
            float n = (float)(r.NextDouble() * 2 - 1);
            switch (d)
            {
                case Drum.Kendang: return accent ? S(85f - t * 120f, t) * E(-t * 14f) : S(170f - t * 200f, t) * E(-t * 22f) * 0.6f + n * 0.1f * E(-t * 40f);
                case Drum.Rapai: return accent ? (S(70f - t * 60f, t) * E(-t * 10f) + n * 0.25f * E(-t * 30f)) : n * 0.35f * E(-t * 45f) + S(220f, t) * 0.15f * E(-t * 30f);
                case Drum.Tifa: return accent ? S(140f - t * 160f, t) * E(-t * 12f) + n * 0.2f * E(-t * 35f) : S(210f - t * 150f, t) * 0.7f * E(-t * 18f);
                case Drum.Marwas: return accent ? S(160f - t * 180f, t) * E(-t * 16f) : n * 0.3f * E(-t * 55f);
            }
            return 0f;
        }

        static void Add(float[] buf, int start, float seconds, Func<float, float> f, float vol)
        {
            int len = Math.Min(buf.Length - start, (int)(seconds * SR));
            for (int i = 0; i < len; i++) buf[start + i] += f(i / (float)SR) * vol;
        }

        /// <summary>
        /// Render loop musik gaya <paramref name="id"/> (mono, SR Hz). Melodi berbentuk frasa A A' B A'
        /// (diulang bervariasi supaya enak didengar), lapisan kedua & perkusi mengisi sela, gong menandai siklus.
        /// </summary>
        public static float[] Render(int id, int seed)
        {
            var st = Get(id);
            var r = new Random(seed * 7919 + id * 131);
            int beats = st.beats;
            float dur = beats * st.beat;
            const float Tail = 4f;                       // ekor nada setelah akhir loop dilipat ke awal (sambungan mulus)
            int loopN = (int)(dur * SR);
            var buf = new float[loopN + (int)(Tail * SR)];
            int deg = st.cents.Length;
            Func<int, float> Freq = k =>
            {
                int oct = k >= 0 ? k / deg : (k - deg + 1) / deg;
                int idx = k - oct * deg;
                return st.root * (float)Math.Pow(2.0, (st.cents[idx] + 1200.0 * oct) / 1200.0);
            };

            // frasa 8 ketukan: A, variasi A', B (berbeda), A'
            int phrase = 8;
            int[] A = new int[phrase], B = new int[phrase];
            int cur = deg / 2;
            for (int i = 0; i < phrase; i++) { cur = Math.Max(0, Math.Min(deg - 1, cur + r.Next(-2, 3))); A[i] = cur; }
            cur = deg / 2 + 1;
            for (int i = 0; i < phrase; i++) { cur = Math.Max(0, Math.Min(deg - 1, cur + r.Next(-2, 3))); B[i] = cur; }
            A[phrase - 1] = 0; B[phrase - 1] = Math.Min(deg - 1, 2);      // akhir frasa kembali ke nada "pulang"
            bool[] restMask = new bool[beats];
            for (int b = 0; b < beats; b++) restMask[b] = b % phrase != 0 && r.NextDouble() < st.rest;

            for (int b = 0; b < beats; b++)
            {
                int start = (int)(b * st.beat * SR);
                int blk = (b / phrase) % 4;
                int[] src = blk == 2 ? B : A;
                int note = src[b % phrase];
                if (blk == 1 || blk == 3) { if (b % phrase == 3 || b % phrase == 5) note = Math.Min(deg - 1, note + 1); }   // variasi A'
                bool strong = b % 4 == 0;

                // melodi (suling/buluh ditahan lebih panjang)
                if (!restMask[b])
                {
                    float f = Freq(note);
                    bool sustain = st.lead == Lead.Flute || st.lead == Lead.Reed;
                    float len = sustain ? st.beat * (strong ? 1.9f : 0.95f) : 1.6f;
                    float vol = st.leadVol * (strong ? 1.15f : 0.9f);
                    var lead = st.lead;
                    Add(buf, start, len + 0.2f, t => Voice(lead, f, t, len, r), vol);
                }

                // lapisan kedua: imbal/arpeggio di setengah ketukan, satu oktaf di atas atau akor
                if (st.secondVol > 0f)
                {
                    var sec = st.second;
                    if (sec == Lead.Flute)
                    {
                        // suling lembut panjang tiap 4 ketukan
                        if (b % 4 == 2)
                        {
                            float f2 = Freq(src[(b + 2) % phrase] + deg) * 0.5f * 2f;
                            float l2 = st.beat * 2.6f;
                            Add(buf, start, l2 + 0.2f, t => Voice(Lead.Flute, f2, t, l2, r), st.secondVol);
                        }
                    }
                    else
                    {
                        int half = (int)(st.beat * 0.5f * SR);
                        int n2 = note + (b % 2 == 0 ? 2 : 4);
                        float f2 = Freq(sec == Lead.Pluck ? n2 : n2 + deg);
                        if (r.NextDouble() < 0.8) Add(buf, start + half, 1.2f, t => Voice(sec, f2, t, 0.6f, r), st.secondVol);
                    }
                }

                // perkusi: aksen di ketukan kuat, isian ringan
                if (st.drum != Drum.None)
                {
                    var d = st.drum;
                    if (strong || b % 2 == 0) Add(buf, start, 0.35f, t => DrumHit(d, t, true, r), st.drumVol);
                    if (r.NextDouble() < 0.55) Add(buf, start + (int)(st.beat * 0.5f * SR), 0.25f, t => DrumHit(d, t, false, r), st.drumVol * 0.7f);
                }

                // kenong tiap 4 ketukan (gaya gamelan) & gong penanda siklus
                if ((st.lead == Lead.Gamelan || st.lead == Lead.Shimmer) && b % 4 == 2)
                {
                    float fk = Freq(0) * 0.5f;
                    Add(buf, start, 1.8f, t => Metal(fk, t, 0.7f), 0.08f);
                }
                if (st.gongEvery > 0 && b % st.gongEvery == 0)
                    Add(buf, start, 4f, t => Metal(98f, t, 1.6f) * 0.8f + S(49f, t) * 0.4f * E(-t * 0.9f), 0.22f);
            }

            // dengung nada dasar (oktaf bawah) yang naik-turun pelan
            if (st.drone > 0f)
            {
                float fd = st.root * 0.5f;
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SR;
                    float sw = 0.75f + 0.25f * S(2f / dur, t);   // 2 siklus per loop: tetap mulus saat diulang
                    buf[i] += (S(fd, t) + 0.3f * S(fd * 2f, t) + 0.15f * S(fd * 1.5f, t)) * st.drone * sw;
                }
            }

            // sambung loop mulus: ekor yang melewati akhir loop ditambahkan ke awal
            var outBuf = new float[loopN];
            Array.Copy(buf, outBuf, loopN);
            for (int i = loopN; i < buf.Length; i++) outBuf[(i - loopN) % loopN] += buf[i];
            buf = outBuf;
            // normalisasi lunak
            float peak = 0f;
            for (int i = 0; i < buf.Length; i++) peak = Math.Max(peak, Math.Abs(buf[i]));
            float g = peak > 0.95f ? 0.95f / peak : 1f;
            for (int i = 0; i < buf.Length; i++) buf[i] = (float)Math.Tanh(buf[i] * g * 1.1f) * 0.92f;
            return buf;
        }
    }
}
