using UnityEditor;
using UnityEngine;

namespace TF
{
    /// <summary>Import settings for the radio's songs (Resources/Music): streamed from disk, so eleven minutes of music don't
    /// sit in memory; the short jingles stay compressed in memory and start at once. And the voices (Resources/Talk).</summary>
    public class TFMusicImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            var ai = (AudioImporter)assetImporter;
            if (path.Contains("/Resources/Talk/")) Talk(ai);
            if (!path.Contains("/Resources/Music/")) return;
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

        /// <summary>The voices of the townspeople: small in memory, read the first time somebody opens their mouth, without holding up the game.</summary>
        static void Talk(AudioImporter ai)
        {
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = false;
            ai.defaultSampleSettings = s;
            ai.forceToMono = true;
            ai.loadInBackground = true;
            ai.ambisonic = false;
        }
    }
}
