using System;
using UnityEditor;
using UnityEngine;

namespace DaoTriThuc.EditorTools.Audio
{
    public sealed class ProjectAudioPostprocessor : AssetPostprocessor
    {
        public const string SfxFolder = "Assets/_Project/Audio/Sfx/";
        public const string BgmFolder = "Assets/_Project/Audio/Bgm/";

        public override uint GetVersion() => 1;

        private void OnPreprocessAudio()
        {
            bool sfx = assetPath.StartsWith(SfxFolder, StringComparison.Ordinal);
            if (!sfx && !assetPath.StartsWith(BgmFolder, StringComparison.Ordinal))
                return;

            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = sfx;
            importer.defaultSampleSettings = Settings(importer.defaultSampleSettings, sfx);

            // Match existing platform overrides to the folder policy as well.
            foreach (var platform in new[] { "Standalone", "Android", "iOS", "WebGL", "WSA" })
            {
                if (importer.ContainsSampleSettingsOverride(platform))
                    importer.SetOverrideSampleSettings(platform, Settings(importer.GetOverrideSampleSettings(platform), sfx));
            }
        }

        private static AudioImporterSampleSettings Settings(AudioImporterSampleSettings settings, bool sfx)
        {
            settings.loadType = sfx ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = sfx ? 0.5f : 0.6f;
            settings.preloadAudioData = sfx;
            return settings;
        }
    }
}
