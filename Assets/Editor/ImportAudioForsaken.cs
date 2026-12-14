#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Mengatur import audio otomatis berdasarkan folder (GDD 7.6):
// musik dan ambience panjang di-stream, SFX pendek dimuat ke memori.
// Hanya berlaku untuk file baru. File yang sudah pernah diimpor tidak diubah.
public class ImportAudioForsaken : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Audio/")) return;
        if (!assetImporter.importSettingsMissing) return;

        var imp = (AudioImporter)assetImporter;
        var s = imp.defaultSampleSettings;
        s.compressionFormat = AudioCompressionFormat.Vorbis;

        bool panjang = assetPath.StartsWith("Assets/Audio/Music/")
                    || assetPath.StartsWith("Assets/Audio/SFX/Ambience/");
        if (panjang)
        {
            s.loadType = AudioClipLoadType.Streaming;
            s.quality = 0.7f;
            s.preloadAudioData = false;
            imp.loadInBackground = true;
        }
        else
        {
            s.loadType = AudioClipLoadType.DecompressOnLoad;   // SFX pendek: latensi rendah
            s.quality = 0.6f;
            s.preloadAudioData = true;
            imp.loadInBackground = false;
        }
        imp.defaultSampleSettings = s;
    }
}
#endif