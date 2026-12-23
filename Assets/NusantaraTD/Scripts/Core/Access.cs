using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Pilihan aksesibilitas per perangkat (PlayerPrefs, tidak ikut cloud): warna ramah buta warna dan teks besar.
    /// </summary>
    public static class Access
    {
        const string ColorKey = "NTD_ColorSafe", TextKey = "NTD_TextSize";
        static int color = -1, text = -1;

        /// <summary>Ganti pasangan merah-hijau menjadi jingga-biru (aman untuk protanopia & deuteranopia).</summary>
        public static bool ColorSafe
        {
            get { if (color < 0) color = PlayerPrefs.GetInt(ColorKey, 0); return color == 1; }
            set { color = value ? 1 : 0; PlayerPrefs.SetInt(ColorKey, color); PlayerPrefs.Save(); }
        }

        /// <summary>0 = normal, 1 = besar, 2 = sangat besar.</summary>
        public static int TextSize
        {
            get { if (text < 0) text = Mathf.Clamp(PlayerPrefs.GetInt(TextKey, 0), 0, 2); return text; }
            set { text = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt(TextKey, text); PlayerPrefs.Save(); }
        }

        /// <summary>Ukuran huruf setelah pilihan pemain; teks kecil dibesarkan lebih banyak daripada judul.</summary>
        public static int Scale(int size)
        {
            if (TextSize == 0) return size;
            float k = TextSize == 1 ? 1.15f : 1.3f;
            if (size > 26) k = 1f + (k - 1f) * 0.4f;
            return Mathf.RoundToInt(size * k);
        }

        public static Color Ally => ColorSafe ? new Color(0.3f, 0.68f, 1f) : new Color(0.35f, 0.9f, 0.35f);
        public static Color Foe => ColorSafe ? new Color(1f, 0.58f, 0.12f) : new Color(0.9f, 0.2f, 0.15f);
        public static Color Poison => ColorSafe ? new Color(1f, 0.95f, 0.45f) : new Color(0.5f, 0.95f, 0.3f);
        public static Color Heal => ColorSafe ? new Color(0.5f, 0.8f, 1f) : new Color(0.4f, 1f, 0.4f);
    }
}
