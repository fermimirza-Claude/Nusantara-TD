using UnityEditor;
using UnityEngine;

namespace NusantaraTD.EditorTools
{
    /// <summary>
    /// Setelan impor untuk model HD dari Blender (Tools/blender) di Assets/NusantaraTD/Resources/HD:
    /// animasi Legacy (komponen Animation, tanpa Animator Controller), konversi sumbu dipanggang,
    /// klip "Rig|walk" dinamai ulang jadi "walk", idle/walk berulang, attack/die sekali.
    /// </summary>
    public class HdModelImporter : AssetPostprocessor
    {
        const string Dir = "Assets/NusantaraTD/Resources/HD/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Dir)) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            // prop lingkungan digabung StaticBatchingUtility saat runtime -> mesh harus bisa dibaca
            mi.isReadable = assetPath.Contains("/prop_");
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; // nama material = warna (dibaca HdAssets)
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
            mi.importAnimation = true;
            mi.resampleCurves = true;
            mi.animationCompression = ModelImporterAnimationCompression.KeyframeReductionAndCompression;
            mi.skinWeights = ModelImporterSkinWeights.Custom;
            mi.maxBonesPerVertex = 2; // tubuh metaball: sendi melentur halus antar 2 tulang
#if UNITY_6000_2_OR_NEWER
            // Mesh LOD: versi ringan dibuat saat impor & dipilih menurut ukuran di layar (Game.ApplyGraphics mengatur ambangnya).
            // Properti lingkungan digabung static batching yang selalu memakai LOD0, jadi tidak perlu.
            bool character = assetPath.Contains("/hero_") || assetPath.Contains("/unit_") || assetPath.Contains("/enemy_") || assetPath.Contains("/tower_");
            mi.generateMeshLods = character;
            if (character) mi.maximumMeshLod = 3;
#endif
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Dir)) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                string n = c.name;
                int bar = n.LastIndexOf('|');
                if (bar >= 0) n = n.Substring(bar + 1);
                c.name = n;
                bool loop = n == "walk" || n == "idle" || n == "fly" || n == "run";
                c.loopTime = loop;
                c.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            }
            mi.clipAnimations = clips;
        }

        /// <summary>Tekstur hasil bake (*_tex.png): mipmap trilinear + anisotropik; ASTC 6x6 (1024 px) / 4x4 (512 px) di Android.</summary>
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Dir)) return;
            var ti = (TextureImporter)assetImporter;
            ti.mipmapEnabled = true;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;   // alfa = id detail bahan (NTD_StaticLit)
            ti.alphaIsTransparency = false;
            PngSize(assetPath, out int w, out int h);
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            // 1024 px: ASTC 6x6 (tajam & hemat); 512 px: 4x4 agar tidak kehilangan detail
            android.format = Mathf.Max(w, h) >= 1024 ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
            android.compressionQuality = 100;
            ti.SetPlatformTextureSettings(android);
        }

        /// <summary>Ukuran PNG dari header IHDR (tanpa bergantung API importer versi tertentu).</summary>
        static void PngSize(string path, out int w, out int h)
        {
            w = h = 0;
            try
            {
                using (var f = System.IO.File.OpenRead(path))
                {
                    var b = new byte[24];
                    if (f.Read(b, 0, 24) < 24) return;
                    w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
                    h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
                }
            }
            catch (System.Exception) { }
        }
    }
}
