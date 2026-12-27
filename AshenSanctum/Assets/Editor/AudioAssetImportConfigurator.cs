#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace AshenSanctum.Editor
{
    /// <summary>
    /// Automatically configures optimal iOS & Standalone audio import settings for all real
    /// stereo .wav assets in Assets/Resources/Audio/ (Vorbis CompressedInMemory for seamless
    /// looping orchestral music stems; 0ms-latency DecompressOnLoad ADPCM for combat SFX).
    /// </summary>
    public sealed class AudioAssetImportConfigurator : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return;
            }

            string normalized = assetPath.Replace('\\', '/');
            if (!normalized.StartsWith("Assets/Resources/Audio/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            AudioImporter importer = assetImporter as AudioImporter;
            if (importer == null)
            {
                return;
            }

            bool isMusic = normalized.IndexOf("/Music/", StringComparison.OrdinalIgnoreCase) >= 0;
            importer.forceToMono = false;
            importer.loadInBackground = isMusic;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (isMusic)
            {
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.72f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            }
            else
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            }

            importer.defaultSampleSettings = settings;

            try
            {
                importer.SetOverrideSampleSettings("iOS", settings);
            }
            catch
            {
                try
                {
                    importer.SetOverrideSampleSettings("iPhone", settings);
                }
                catch
                {
                    // Safe fallback to defaultSampleSettings
                }
            }
        }
    }
}
#endif
