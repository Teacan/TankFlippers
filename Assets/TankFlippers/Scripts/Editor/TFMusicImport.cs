using UnityEditor;
using UnityEngine;

namespace TF
{
    /// <summary>Import settings for the radio's songs (Resources/Music): streamed from disk, so eleven minutes of music don't
    /// sit in memory; the short jingles stay compressed in memory and start at once.</summary>
    public class TFMusicImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Music/")) return;
            var ai = (AudioImporter)assetImporter;
            bool jingle = assetPath.Contains("jingle_");
            var s = ai.defaultSampleSettings;
            s.loadType = jingle ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = jingle;
            ai.defaultSampleSettings = s;
            ai.forceToMono = false;
            ai.loadInBackground = !jingle;
            ai.ambisonic = false;
        }
    }
}
