using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Penyimpanan lokal yang tahan gangguan, menggantikan PlayerPrefs:
    ///   persistentDataPath/nusantaratd_save.json      — simpanan utama (header checksum + JSON)
    ///   persistentDataPath/nusantaratd_save.json.bak  — simpanan sebelumnya (cadangan)
    /// Tulis atomik: tulis .tmp -> salin utama ke .bak -> ganti utama. Saat dibaca, semua kandidat yang lolos
    /// checksum dibandingkan dan yang saveCounter-nya terbesar dipakai. Simpanan lama di PlayerPrefs dimigrasikan sekali.
    /// Bila menulis file gagal (penyimpanan penuh), simpanan darurat ditaruh di PlayerPrefs.
    /// </summary>
    public static class SaveStore
    {
        public const string FileName = "nusantaratd_save.json";
        public const string LegacyPrefsKey = "NusantaraTD_Save_v1";
        const string EmergencyPrefsKey = "NusantaraTD_Save_emergency";

        static string MainPath => Path.Combine(Application.persistentDataPath, FileName);
        static string BackupPath => MainPath + ".bak";
        static string TmpPath => MainPath + ".tmp";

        public static string LastSource { get; private set; } = "baru";

        public static SaveData Read()
        {
            SaveData best = null; string src = "baru";
            void Try(SaveData d, string name)
            {
                if (d == null) return;
                if (best == null || d.saveCounter > best.saveCounter) { best = d; src = name; }
            }
            Try(FromText(ReadFile(MainPath)), "file");
            Try(FromText(ReadFile(TmpPath)), "file sementara");
            Try(FromText(ReadFile(BackupPath)), "cadangan");
            Try(FromText(PlayerPrefs.GetString(EmergencyPrefsKey, "")), "darurat");
            if (best == null) Try(FromText(PlayerPrefs.GetString(LegacyPrefsKey, "")), "PlayerPrefs lama");
            LastSource = src;
            if (src != "file" && src != "baru") Debug.Log("[NusantaraTD] Simpanan dimuat dari " + src + ".");
            return best;
        }

        public static bool Write(SaveData d)
        {
            string text = SaveCodec.Encode(JsonUtility.ToJson(d));
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(MainPath));
                File.WriteAllText(TmpPath, text, new UTF8Encoding(false));
                if (File.Exists(MainPath)) File.Copy(MainPath, BackupPath, true);
                if (File.Exists(MainPath)) File.Delete(MainPath);
                File.Move(TmpPath, MainPath);
                if (PlayerPrefs.HasKey(EmergencyPrefsKey) || PlayerPrefs.HasKey(LegacyPrefsKey))
                {
                    PlayerPrefs.DeleteKey(EmergencyPrefsKey);
                    PlayerPrefs.DeleteKey(LegacyPrefsKey);   // migrasi selesai
                    PlayerPrefs.Save();
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NusantaraTD] Gagal menulis file simpanan (" + e.Message + "), memakai simpanan darurat.");
                PlayerPrefs.SetString(EmergencyPrefsKey, text);
                PlayerPrefs.Save();
                return false;
            }
        }

        public static void DeleteAll()
        {
            foreach (var p in new[] { MainPath, BackupPath, TmpPath })
                try { if (File.Exists(p)) File.Delete(p); } catch (Exception e) { Debug.LogWarning(e.Message); }
            PlayerPrefs.DeleteKey(EmergencyPrefsKey);
            PlayerPrefs.DeleteKey(LegacyPrefsKey);
            PlayerPrefs.Save();
        }

        // --------------------------------------------------- bentuk biner untuk cloud (format sama dengan file)
        public static byte[] ToBytes(SaveData d) => Encoding.UTF8.GetBytes(SaveCodec.Encode(JsonUtility.ToJson(d)));

        public static SaveData FromBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return null;
            try { return FromText(Encoding.UTF8.GetString(bytes)); }
            catch (Exception) { return null; }
        }

        static string ReadFile(string path)
        {
            try { return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null; }
            catch (Exception e) { Debug.LogWarning("[NusantaraTD] Gagal membaca " + Path.GetFileName(path) + ": " + e.Message); return null; }
        }

        static SaveData FromText(string text)
        {
            if (!SaveCodec.TryDecode(text, out string json)) return null;
            try { return JsonUtility.FromJson<SaveData>(json); }
            catch (Exception) { return null; }
        }
    }
}
