using System;
using UnityEditor;
using UnityEngine;

namespace Tidebreak.Tools
{
    /// <summary>Keep editable PCM in source. Compress long music for Players without affecting latency of cues.</summary>
    internal sealed class AudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if(!assetPath.StartsWith("Assets/Tidebreak/Resources/Radio/",StringComparison.Ordinal)) return;
            Configure((AudioImporter)assetImporter);
        }

        /// <summary>Start decoding on resource load. Web Audio cannot return metadata synchronously.</summary>
        internal static bool Configure(AudioImporter importer)
        {
            var options=importer.defaultSampleSettings;
            bool station=importer.assetPath.Contains("/Station");
            options.compressionFormat=AudioCompressionFormat.Vorbis;
            options.quality=station && EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android?.51f:station?.72f:.68f;
            options.loadType=station?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;
            options.preloadAudioData=true;
            options.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            if(options.Equals(importer.defaultSampleSettings)) return false;
            importer.defaultSampleSettings=options;
            return true;
        }
    }
}
