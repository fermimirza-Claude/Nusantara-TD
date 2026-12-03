using UnityEngine;
using UnityEngine.Rendering;

namespace NusantaraTD
{
    /// <summary>
    /// Pemilih aset Universal Render Pipeline saat game berjalan.
    /// Aset dibuat oleh menu editor "Nusantara TD > 1. Siapkan Proyek Android" (juga otomatis saat build/CI):
    ///   Resources/NTD_URP_High.asset  — default proyek: bayangan keras 1024, tanpa HDR/MSAA, skala render 1.0
    ///   Resources/NTD_URP_Low.asset   — grafis Rendah: tanpa bayangan, skala render 0.8
    /// Kalau proyek belum memakai URP (mis. dibuka sebelum setup), semua fungsi di sini tidak melakukan apa-apa.
    /// </summary>
    public static class Gfx
    {
        public const string HighAsset = "NTD_URP_High";
        public const string LowAsset = "NTD_URP_Low";

        static RenderPipelineAsset high, low;
        static bool loaded;

        /// <summary>True bila proyek memakai Scriptable Render Pipeline (URP).</summary>
        public static bool Srp => GraphicsSettings.defaultRenderPipeline != null;

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            high = Resources.Load<RenderPipelineAsset>(HighAsset);
            low = Resources.Load<RenderPipelineAsset>(LowAsset);
            if (Srp && (high == null || low == null))
                Debug.LogWarning("[NusantaraTD] Aset URP High/Low tidak ditemukan di Resources. Jalankan menu Nusantara TD > 1. Siapkan Proyek Android.");
        }

        /// <summary>Pakai aset grafis Tinggi atau Rendah. Pergantian aset membangun ulang pipeline (sekali, ringan).</summary>
        public static void Use(bool lowGfx)
        {
            if (!Srp) return;
            Load();
            var target = lowGfx ? low : high;
            if (target == null) target = GraphicsSettings.defaultRenderPipeline;
            if (QualitySettings.renderPipeline != target) QualitySettings.renderPipeline = target;
        }

        /// <summary>Paksa aset Tinggi sementara (render ikon resolusi penuh). Kembalikan dengan Restore().</summary>
        public static RenderPipelineAsset PushHigh()
        {
            if (!Srp) return null;
            Load();
            var prev = QualitySettings.renderPipeline;
            if (high != null && prev != high) QualitySettings.renderPipeline = high;
            return prev;
        }

        public static void Restore(RenderPipelineAsset prev)
        {
            if (!Srp) return;
            if (QualitySettings.renderPipeline != prev) QualitySettings.renderPipeline = prev;
        }

        /// <summary>Shader material cocok dengan pipeline aktif? (shader URP bertag RenderPipeline=UniversalPipeline)</summary>
        public static bool Matches(Material m)
        {
            if (m == null || m.shader == null || !m.shader.isSupported) return false;
            string tag = m.GetTag("RenderPipeline", false, "");
            return Srp ? tag == "UniversalPipeline" : string.IsNullOrEmpty(tag);
        }
    }
}
