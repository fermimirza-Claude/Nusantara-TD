using UnityEditor;
using UnityEngine;

namespace NusantaraTD.EditorTools
{
    /// <summary>
    /// Tekstur tanah bioma (Resources/GroundTiles): Default, Repeat, mipmap, ASTC 6x6 maks 1024 (Android).
    /// Normal map (*_n) bertipe NormalMap, maks 512 agar APK tetap ringan. Lihat Tools/ground/make_ground.py.
    /// </summary>
    public class GroundTextureImporter : AssetPostprocessor
    {
        const string Dir = "Assets/NusantaraTD/Resources/GroundTiles/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Dir)) return;
            var ti = (TextureImporter)assetImporter;
            bool nrm = assetPath.EndsWith("_n.png");
            ti.textureType = nrm ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.isReadable = false;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 2;
            ti.sRGBTexture = !nrm;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.maxTextureSize = nrm ? 512 : 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = nrm ? 512 : 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            android.compressionQuality = 100;
            ti.SetPlatformTextureSettings(android);
        }
    }
}
