using UnityEditor;
using UnityEngine;

namespace NusantaraTD.EditorTools
{
    /// <summary>
    /// Setelan impor gambar UI (Assets/NusantaraTD/Resources/UI): tanpa mipmap, filter bilinear, clamp,
    /// alpha transparan, kompresi Android ASTC 6x6 (latar layar utama) / ASTC 4x4 (ornamen tajam).
    /// UI game memakai IMGUI (bukan Canvas), jadi tipe tekstur Default sudah cukup; tidak perlu Sprite.
    /// </summary>
    public class UiTextureImporter : AssetPostprocessor
    {
        const string Dir = "Assets/NusantaraTD/Resources/UI/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Dir)) return;
            var ti = (TextureImporter)assetImporter;
            bool bg = assetPath.Contains("/bg_") || assetPath.Contains("/map_");
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = assetPath.Contains("/sk_ic_") || assetPath.Contains("/sk_ring") || assetPath.Contains("/sk_orb");   // digambar jauh lebih kecil dari sumbernya
            ti.alphaIsTransparency = !bg;
            ti.alphaSource = bg ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            ti.wrapMode = assetPath.Contains("/sk_kawung") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.sRGBTexture = true;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 2048;
            android.format = bg ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
            android.compressionQuality = 100;
            ti.SetPlatformTextureSettings(android);
        }
    }
}
