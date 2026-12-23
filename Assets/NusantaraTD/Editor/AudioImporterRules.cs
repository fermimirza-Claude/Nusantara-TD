using UnityEditor;
using UnityEngine;

namespace NusantaraTD.EditorTools
{
    /// <summary>Aturan impor Resources/Audio: musik dialirkan (hemat RAM), efek pendek dimuat penuh agar tanpa jeda.</summary>
    public class AudioImporterRules : AssetPostprocessor
    {
        const string Dir = "Assets/NusantaraTD/Resources/Audio/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Dir)) return;
            var ai = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/music_") || assetPath.Contains("/amb_");   // rekaman panjang: dialirkan
            ai.forceToMono = !music;
            ai.loadInBackground = music;
            var s = ai.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = 0.6f;
            ai.defaultSampleSettings = s;
        }
    }
}
