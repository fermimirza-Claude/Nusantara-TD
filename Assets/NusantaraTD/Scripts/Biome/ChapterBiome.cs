using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Konfigurasi bioma satu bab (atau sebagian stage bab): tekstur tanah & jalur, rona, skala ulang,
    /// smoothness, emisi magma, cahaya/kabut/langit, partikel suasana, dan prop lingkungan.
    /// Nilai bawaan dibuat ChapterBiomeManager; aset .asset di Resources/Biomes (menu
    /// NusantaraTD/Ekspor Aset Bioma) menimpanya bila ada — bisa diatur desainer tanpa mengubah kode.
    /// </summary>
    [CreateAssetMenu(menuName = "NusantaraTD/Chapter Biome", fileName = "biome_")]
    public class ChapterBiome : ScriptableObject
    {
        [Header("Identitas")]
        public string chapterId = "mataram";          // DB.Chapters[].id, atau "endless"
        public string displayName = "Jawa – Pedalaman & Candi";
        [Tooltip("Berlaku mulai stage ke- (0..9) dalam bab; bioma dengan nilai lebih tinggi menimpa untuk stage sesudahnya")]
        public int fromStage = 0;

        [Header("Permukaan (Resources/GroundTiles)")]
        public string groundTex = "tex_ground_grass_lush";
        public string pathTex = "tex_path_cobble";
        public Color groundTint = Color.white;
        public Color pathTint = Color.white;
        [Tooltip("Rona tanah terbuka di bibir jalur & bercak")] public Color patchTint = Color.white;
        public Color shoreTint = new Color(0.86f, 0.78f, 0.6f);
        [Tooltip("Rona boleh > 1 untuk mencerahkan (mis. batu kapur pucat)")]
        [Range(0, 1)] public float groundDesaturate = 0f;
        [Range(0, 1)] public float pathDesaturate = 0f;
        [Tooltip("Pengulangan per meter (peta 22 petak -> ~10x pengulangan pada 0.45)")]
        public float groundScale = 0.45f;
        public float pathScale = 0.6f;
        public float normalStrength = 1f;
        [Range(0, 1)] public float smoothness = 0.2f;
        [Range(0, 1)] public float pathSmoothness = 0.2f;
        [Tooltip("Emisi celah magma (0 = mati)")]
        public float emission = 0f;
        [ColorUsage(false, true)] public Color emissionColor = new Color(3f, 0.9f, 0.2f);

        [Header("Cahaya & atmosfer (null alpha = pakai tema bioma lama)")]
        public Color sunColor = Color.clear;
        public float sunIntensity = 0f;
        public Color fogColor = Color.clear;
        public Color skyColor = Color.clear;
        public Color waterColor = Color.clear;
        public float fogMul = 0f;
        [Tooltip("daun | debu | abu | kabut")]
        public string ambient = "daun";

        [Header("Prop lingkungan")]
        [Tooltip("Ganti bobot prop umum, mis. \"pohon:3 batu:1\" (kosong = tetap)")]
        public string props = "";
        [Tooltip("Prop ikonik tambahan, dipisah spasi (lihat Landmarks)")]
        public string iconicExtra = "";
    }
}
