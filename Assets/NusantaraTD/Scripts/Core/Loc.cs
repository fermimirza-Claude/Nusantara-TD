using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Bahasa game: Inggris (bawaan) atau Indonesia. Teks sumber tetap ditulis dalam Bahasa Indonesia;
    /// <see cref="Tr"/> menerjemahkan saat ditampilkan (dipanggil di UI.Label/EngravedLabel/TextWidth).
    /// 1) cocok persis dengan tabel <c>Pairs</c> (LocData.cs, dibuat Tools/loc/build_loc.py);
    /// 2) bila tidak, setiap potongan yang dikenal di dalam teks gabungan diganti (terpanjang dulu, batas kata),
    ///    jadi "Gel. " + n + "/" + m tetap terjemah. Hasil disimpan di cache.
    /// Data (nama/deskripsi menara, musuh, hero, bab, stage, pusaka, misi) diterjemahkan langsung di objeknya
    /// lewat <see cref="BindData"/> agar ToUpper()/string.Format ikut benar; teks asli disimpan untuk ganti bahasa.
    /// Pilihan disimpan di PlayerPrefs (bukan SaveData) supaya tidak ikut sinkron cloud.
    /// </summary>
    public static partial class Loc
    {
        const string PrefKey = "NTD_Lang";   // 1 = English, 0 = Indonesia
        const int CacheMax = 3000;

        public static bool En { get; private set; } = true;
        static bool inited, bound;
        static Dictionary<string, string> map;
        static Regex frag;
        static readonly Dictionary<string, string> cache = new Dictionary<string, string>(512, StringComparer.Ordinal);
        static readonly List<KeyValuePair<Action<string>, string>> slots = new List<KeyValuePair<Action<string>, string>>(1024);

        public static void Init()
        {
            if (inited) return;
            inited = true;
            map = new Dictionary<string, string>(Pairs.Length / 2, StringComparer.Ordinal);
            for (int i = 0; i + 1 < Pairs.Length; i += 2) map[Pairs[i]] = Pairs[i + 1];
            // belum pernah memilih: ikuti bahasa HP (Indonesia -> Indonesia, selain itu Inggris)
            En = PlayerPrefs.HasKey(PrefKey) ? PlayerPrefs.GetInt(PrefKey, 1) == 1 : Application.systemLanguage != SystemLanguage.Indonesian;
        }

        /// <summary>Ganti bahasa saat game berjalan (dari menu Setelan).</summary>
        public static void Set(bool english)
        {
            Init();
            if (english == En) return;
            En = english;
            PlayerPrefs.SetInt(PrefKey, english ? 1 : 0);
            PlayerPrefs.Save();
            cache.Clear();
            ApplyData();
        }

        /// <summary>Terjemahan teks tampilan (aman dipanggil tiap frame).</summary>
        public static string Tr(string s)
        {
            if (!En || string.IsNullOrEmpty(s)) return s;
            if (!inited) Init();
            if (cache.TryGetValue(s, out var r)) return r;
            if (!map.TryGetValue(s, out r))
            {
                r = HasLetters(s) ? Fragment(s) : s;
            }
            if (cache.Count >= CacheMax) cache.Clear();
            cache[s] = r;
            return r;
        }

        static bool HasLetters(string s)
        {
            for (int i = 0; i < s.Length; i++) if (char.IsLetter(s[i])) return true;
            return false;
        }

        static string Fragment(string s)
        {
            if (frag == null)
            {
                // Pairs sudah urut dari kunci terpanjang -> alternatif terpanjang dicoba dulu.
                var sb = new StringBuilder(Pairs.Length * 12);
                for (int i = 0; i + 1 < Pairs.Length; i += 2)
                {
                    string k = Pairs[i];
                    if (k.Length < 2) continue;
                    if (sb.Length > 0) sb.Append('|');
                    if (char.IsLetterOrDigit(k[0])) sb.Append(@"(?<![\p{L}\p{Nd}])");
                    sb.Append(Regex.Escape(k));
                    if (char.IsLetterOrDigit(k[k.Length - 1])) sb.Append(@"(?![\p{L}\p{Nd}])");
                }
                frag = new Regex(sb.ToString(), RegexOptions.CultureInvariant);
            }
            return frag.Replace(s, m => map.TryGetValue(m.Value, out var v) ? v : m.Value);
        }

        // ------------------------------------------------------------------ DATA
        static void Reg(string orig, Action<string> set)
        {
            if (!string.IsNullOrEmpty(orig)) slots.Add(new KeyValuePair<Action<string>, string>(set, orig));
        }

        static void RegLevels(TowerLevel[] ls)
        {
            if (ls == null) return;
            foreach (var l in ls) { var L = l; Reg(L.name, v => L.name = v); Reg(L.desc, v => L.desc = v); }
        }

        /// <summary>Dipanggil sekali setelah DB.Init dan Meta.Init.</summary>
        public static void BindData()
        {
            Init();
            if (bound) return;
            bound = true;
            foreach (var t in DB.Towers.Values)
            {
                var T = t;
                Reg(T.name, v => T.name = v); Reg(T.desc, v => T.desc = v);
                RegLevels(T.baseLevels); RegLevels(T.branchA); RegLevels(T.branchB);
            }
            foreach (var e in DB.Enemies.Values)
            {
                var E = e;
                Reg(E.name, v => E.name = v); Reg(E.lore, v => E.lore = v);
            }
            foreach (var h in DB.Heroes)
            {
                var H = h;
                Reg(H.name, v => H.name = v); Reg(H.title, v => H.title = v); Reg(H.lore, v => H.lore = v);
                Reg(H.skillName, v => H.skillName = v); Reg(H.skillDesc, v => H.skillDesc = v); Reg(H.region, v => H.region = v);
            }
            foreach (var c in DB.Chapters)
            {
                var C = c;
                Reg(C.name, v => C.name = v); Reg(C.region, v => C.region = v); Reg(C.intro, v => C.intro = v);
            }
            foreach (var s in DB.Stages)
            {
                var S = s;
                Reg(S.name, v => S.name = v); Reg(S.desc, v => S.desc = v); Reg(S.chapter, v => S.chapter = v);
            }
            foreach (var u in Meta.Upgrades)
            {
                var U = u;
                Reg(U.name, v => U.name = v); Reg(U.desc, v => U.desc = v);
            }
            foreach (var q in Meta.QuestPool) { var Q = q; Reg(Q.desc, v => Q.desc = v); }
            ApplyData();
        }

        static void ApplyData()
        {
            foreach (var s in slots) s.Key(En ? Tr(s.Value) : s.Value);
        }

        /// <summary>Pemisah desimal untuk angka di deskripsi.</summary>
        public static char Dec => En ? '.' : ',';
    }
}
