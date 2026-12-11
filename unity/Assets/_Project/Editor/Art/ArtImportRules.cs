using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DaoTriThuc.EditorTools.Art
{
    public sealed class ArtImportRules
    {
        public const string ModelFolder = "Assets/_Project/Art/Models";
        public const string PalettePrefix = "Assets/_Project/Art/Textures/T_Palette_";
        private const string ModelPrefix = ModelFolder + "/";
        private static readonly ArtImportRules Character = new ArtImportRules(ModelImporterAnimationType.Generic);
        private static readonly ArtImportRules Static = new ArtImportRules(ModelImporterAnimationType.None);

        public const string HitEvent = "OnHitFrame";
        public const string RobotAttack = "A_Robot_Attack";
        public const string GuardAttack = "A_Robot_Attack_Melee";
        public const string FlyerAttack = "A_Flyer_Attack";
        public const string BreakerAttack = "A_Monster_Attack_Smash";
        public const string ContactEvent = "OnHit";
        private static readonly IReadOnlyDictionary<string, int> HitFrames = new Dictionary<string, int>
        {
            [RobotAttack] = 12,
            [GuardAttack] = 12,
            [FlyerAttack] = 14,
            [BreakerAttack] = 18
        };

        public ModelImporterAnimationType AnimationType { get; }
        public bool ImportAnimation => AnimationType == ModelImporterAnimationType.Generic;

        private ArtImportRules(ModelImporterAnimationType animationType)
        {
            AnimationType = animationType;
        }

        public static ArtImportRules ForPath(string path)
        {
            if (path == null || !path.StartsWith(ModelPrefix, StringComparison.Ordinal))
                return null;

            return path.StartsWith(ModelPrefix + "Characters/", StringComparison.Ordinal) ? Character : Static;
        }

        public static string ClipName(string name) => name.Substring(name.LastIndexOf('|') + 1);

        public static bool Loops(string name)
        {
            string clip = ClipName(name);
            return clip.EndsWith("_Idle", StringComparison.Ordinal)
                || clip.EndsWith("_Idle_Fly", StringComparison.Ordinal)
                || clip.EndsWith("_Walk", StringComparison.Ordinal);
        }

        public static int? HitFrame(string name) => HitFrames.TryGetValue(ClipName(name), out int frame) ? frame : (int?)null;

        internal static void ApplyClips(ModelImporter importer)
        {
            var clips = importer.clipAnimations;
            if (clips.Length == 0)
                clips = importer.defaultClipAnimations;

            foreach (var clip in clips)
            {
                clip.loopTime = Loops(clip.takeName);
                clip.loopPose = clip.loopTime;
                string name = ClipName(clip.takeName);
                bool usesContactEvent = name == GuardAttack || name == BreakerAttack || name == FlyerAttack;
                var events = (clip.events ?? Array.Empty<AnimationEvent>())
                    .Where(item => item.functionName != HitEvent && (!usesContactEvent || item.functionName != ContactEvent))
                    .ToList();
                if (HitFrame(name) is int frame)
                {
                    float durationInFrames = clip.lastFrame - clip.firstFrame;
                    if (durationInFrames < frame)
                        throw new InvalidOperationException($"{clip.name} does not contain frame {frame}.");
                    events.Add(new AnimationEvent
                    {
                        functionName = usesContactEvent ? ContactEvent : HitEvent,
                        // ModelImporter events use normalized clip time; the contract is the frame, not seconds.
                        time = frame / durationInFrames,
                        messageOptions = SendMessageOptions.DontRequireReceiver
                    });
                }
                clip.events = events.ToArray();
            }
            importer.clipAnimations = clips;
        }

        internal void Apply(ModelImporter importer)
        {
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.generateSecondaryUV = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importBlendShapes = false;
            importer.addCollider = false;
            importer.animationType = AnimationType;
            importer.importAnimation = ImportAnimation;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }
    }
}
