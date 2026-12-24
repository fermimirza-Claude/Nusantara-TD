using UnityEditor;
using UnityEngine;

namespace NusantaraTD.EditorTools
{
    /// <summary>
    /// Tekstur tanah bioma (Resources/GroundTiles): Default, Repeat, mipmap, aniso 8, ASTC 4x4 maks 1024 (Android).
    /// Normal map (*_n) bertipe NormalMap, ASTC 5x5 maks 1024. Lihat Tools/ground/make_ground.py.
    /// </summary>
    public class GroundTextureImporter : AssetPostprocessor
    {
        const string Dir = "Assets/NusantaraTD/Resources/GroundTiles/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Dir)) return;
            var ti = (TextureImporter)assetImporter;
            bool nrm = assetPath.EndsWith("_n.png");
            bool detail = assetPath.Contains("/detail_");   // tekstur detail bersama: data linear, 4 kanal
            ti.textureType = nrm ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.isReadable = false;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = nrm ? 4 : 8;   // kamera miring: anisotropik menjaga tanah tetap tajam di kejauhan
            ti.sRGBTexture = !nrm && !detail;
            bool height = assetPath.Contains("/tex_path_") && !nrm;   // alfa = tinggi permukaan jalur
            ti.alphaSource = detail || height ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = nrm ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_4x4;   // 4x4 = blok terkecil, paling tajam
            android.compressionQuality = 100;
            ti.SetPlatformTextureSettings(android);
        }
    }
}
