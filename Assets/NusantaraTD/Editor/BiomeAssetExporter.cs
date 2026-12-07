using UnityEditor;
using UnityEngine;

namespace NusantaraTD.EditorTools
{
    /// <summary>
    /// Menu NusantaraTD/Ekspor Aset Bioma: tulis konfigurasi bioma bawaan (ChapterBiomeManager) sebagai aset
    /// ChapterBiome di Resources/Biomes agar bisa disetel lewat Inspector. Aset yang ada menimpa nilai bawaan saat
    /// runtime; hapus asetnya untuk kembali ke bawaan kode.
    /// </summary>
    public static class BiomeAssetExporter
    {
        const string Dir = "Assets/NusantaraTD/Resources/Biomes";

        [MenuItem("NusantaraTD/Ekspor Aset Bioma")]
        public static void Export()
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/NusantaraTD/Resources", "Biomes");
            int n = 0;
            foreach (var b in ChapterBiomeManager.DefaultList())
            {
                string path = Dir + "/biome_" + b.chapterId + (b.fromStage > 0 ? "_" + b.fromStage : "") + ".asset";
                if (AssetDatabase.LoadAssetAtPath<ChapterBiome>(path) != null) continue;   // jangan timpa hasil setelan
                AssetDatabase.CreateAsset(b, path);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[NusantaraTD] Aset bioma diekspor: " + n);
        }
    }
}
