using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Catatan galat lokal. Tidak ada yang dikirim ke mana pun: pemain sendiri yang menyalin laporan dari
    /// Setelan > Uji Performa bila ingin melaporkan masalah.
    /// </summary>
    public static class Diag
    {
        const string Key = "NTD_Errors";
        const int MaxChars = 2400;
        static bool ready;
        static int saved;

        public static void Init()
        {
            if (ready) return;
            ready = true;
            Application.logMessageReceived += OnLog;
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Assert) return;
            if (++saved > 10) return;   // galat berulang tiap frame tidak boleh membanjiri simpanan
            string first = string.IsNullOrEmpty(stack) ? "" : stack.Split('\n')[0];
            string line = Application.version + " | " + msg + " | " + first;
            string all = line + "\n" + PlayerPrefs.GetString(Key, "");
            PlayerPrefs.SetString(Key, all.Length > MaxChars ? all.Substring(0, MaxChars) : all);
        }

        public static string Errors => PlayerPrefs.GetString(Key, "");
        public static void Clear() { PlayerPrefs.DeleteKey(Key); saved = 0; }

        public static string Device =>
            SystemInfo.deviceModel + " | " + SystemInfo.operatingSystem + " | " + SystemInfo.graphicsDeviceName + " | " + SystemInfo.graphicsDeviceType +
            " | RAM " + SystemInfo.systemMemorySize + " MB | " + SystemInfo.processorCount + " inti | " + Screen.width + "x" + Screen.height;
    }
}
