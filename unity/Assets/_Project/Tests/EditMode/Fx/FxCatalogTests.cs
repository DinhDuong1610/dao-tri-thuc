using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using DaoTriThuc.EditorTools.Audio;
using DaoTriThuc.EditorTools.Vfx;
using DaoTriThuc.Presentation.Fx;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DaoTriThuc.Tests.EditMode.Fx
{
    public sealed class FxCatalogTests
    {
        private const string ThirdParty = "Assets/ThirdParty";
        private static readonly string[] VisualIds =
        {
            "FX-MUZZLE-ARROW", "FX-HIT-ARROW", "FX-MUZZLE-CANNON", "FX-EXPLODE",
            "FX-HIT-FROST", "FX-SLOW", "FX-MONSTER-DIE", "FX-PORTAL-SPAWN",
            "FX-BASE-HIT", "FX-BUILD-DONE", "FX-REWARD", "FX-STAR",
        };
        private static readonly string[] SoundIds =
        {
            "SFX-ARROW", "SFX-CANNON", "SFX-FROST", "SFX-HIT", "SFX-MONSTER-DIE", "SFX-GATE",
            "SFX-BASE-HIT", "SFX-BUILD", "SFX-REWARD", "SFX-STAR", "SFX-WIN", "SFX-LOSE",
            "SFX-UI-CLICK", "SFX-UI-CONFIRM", "SFX-UI-BACK", "SFX-UI-ERROR", "BGM-ISLAND", "BGM-BATTLE",
        };
        private static readonly string[] BattleSounds =
        {
            "SFX-ARROW", "SFX-CANNON", "SFX-FROST", "SFX-HIT", "SFX-MONSTER-DIE", "SFX-GATE", "SFX-BASE-HIT",
        };

        private FxCatalog catalog;
        private Dictionary<string, string> thirdPartyBefore;
        private Dictionary<string, string> thirdPartyAfter;
        private Dictionary<string, string> firstBuild;
        private Dictionary<string, string> secondBuild;

        [OneTimeSetUp]
        public void BuildTwice()
        {
            thirdPartyBefore = HashTree(ThirdParty);
            FxCatalogBuilder.BuildAll();
            firstBuild = HashTree(FxCatalogBuilder.Folder);
            FxCatalogBuilder.BuildAll();
            secondBuild = HashTree(FxCatalogBuilder.Folder);
            thirdPartyAfter = HashTree(ThirdParty);
            catalog = AssetDatabase.LoadAssetAtPath<FxCatalog>(FxCatalogBuilder.CatalogPath);
            Assert.That(catalog, Is.Not.Null);
        }

        [Test]
        public void BuilderPreservesThirdPartyAndProducesIdenticalFiles()
        {
            CollectionAssert.AreEquivalent(thirdPartyBefore, thirdPartyAfter, "ThirdParty assets and metadata changed.");
            CollectionAssert.AreEquivalent(firstBuild, secondBuild, "VFX assets or metadata changed on the second build.");
            Assert.That(firstBuild.Keys, Does.Contain(FxCatalogBuilder.CatalogPath.Replace('\\', '/')));
        }

        [Test]
        public void CatalogHasEveryIdAndValidReferences()
        {
            CollectionAssert.AreEquivalent(VisualIds.Concat(SoundIds), catalog.Entries.Select(entry => entry.Id));
            Assert.That(catalog.TryGet("fx-slow", out _), Is.False);
            Assert.That(catalog.TryGet("FX-MISSING", out _), Is.False);
            Assert.That(catalog.TryGet(null, out _), Is.False);

            foreach (var entry in catalog.Entries)
            {
                bool visual = entry.Id.StartsWith("FX-", StringComparison.Ordinal);
                bool music = entry.Id.StartsWith("BGM-", StringComparison.Ordinal);
                Assert.That(entry.Loop, Is.EqualTo(music || entry.Id == "FX-SLOW"), entry.Id);
                Assert.That(entry.Volume, Is.InRange(0f, 1f), entry.Id);
                Assert.That(entry.Clips.Length, Is.GreaterThan(0), entry.Id);
                Assert.That(entry.Clips.All(clip => clip != null), Is.True, entry.Id);
                if (visual)
                    Assert.That(entry.Prefab, Is.Not.Null, entry.Id);
            }
        }

        [TestCaseSource(nameof(VisualIds))]
        public void VariantUsesThirdPartySourceAndRespectsBudget(string id)
        {
            Assert.That(catalog.TryGet(id, out var entry), Is.True);
            var prefab = entry.Prefab;
            Assert.That(PrefabUtility.GetPrefabAssetType(prefab), Is.EqualTo(PrefabAssetType.Variant), id);
            // Read the variant's direct link. A prefab asset root does not always expose
            // its source through the object-level PrefabUtility lookup.
            string yaml = File.ReadAllText(AssetDatabase.GetAssetPath(prefab));
            var source = Regex.Match(yaml, @"(?m)^  m_SourcePrefab: \{fileID: 100100000, guid: ([0-9a-f]{32}), type: 3\}");
            Assert.That(source.Success, Is.True, id);
            string sourcePath = AssetDatabase.GUIDToAssetPath(source.Groups[1].Value);
            Assert.That(sourcePath, Does.StartWith(ThirdParty + "/"), id);
            Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath), Is.Not.Null, id);

            var systems = prefab.GetComponentsInChildren<ParticleSystem>(true);
            Assert.That(systems, Is.Not.Empty, id);
            Assert.That(systems.Sum(system => system.main.maxParticles), Is.LessThanOrEqualTo(80), id);
            Assert.That(prefab.GetComponentsInChildren<Light>(true).Any(light => light.enabled), Is.False, id);
            var materials = new HashSet<Material>();
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off), renderer.name);
                Assert.That(renderer.receiveShadows, Is.False, renderer.name);
                if (!renderer.enabled)
                    continue;
                var slots = renderer.sharedMaterials;
                Assert.That(slots, Is.Not.Empty, renderer.name);
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    var material = slots[slot];
                    if (slot == 1 && material == null && renderer.TryGetComponent(out ParticleSystem particles) &&
                        !particles.trails.enabled)
                        continue;
                    Assert.That(material, Is.Not.Null, renderer.name);
                    Assert.That(material.shader, Is.Not.Null, material.name);
                    Assert.That(material.shader.name, Is.Not.EqualTo("Hidden/InternalErrorShader"), material.name);
                    materials.Add(material);
                }
            }
            Assert.That(materials.Count, Is.InRange(1, 3), id);

            foreach (var system in systems)
            {
                var main = system.main;
                Assert.That(main.stopAction, Is.EqualTo(ParticleSystemStopAction.Callback).Or.EqualTo(ParticleSystemStopAction.Disable));
                Assert.That(system.lights.enabled, Is.False, system.name);
                Assert.That(system.trails.enabled, Is.False, system.name);
                Assert.That(system.subEmitters.enabled, Is.False, system.name);
                Assert.That(main.loop, Is.EqualTo(entry.Loop), system.name);
                if (entry.Loop)
                    Assert.That(main.simulationSpace, Is.EqualTo(ParticleSystemSimulationSpace.Local), system.name);
                else
                {
                    float end = (main.duration + main.startDelay.constantMax + main.startLifetime.constantMax)
                        / main.simulationSpeed;
                    Assert.That(end, Is.LessThanOrEqualTo(2.5f), system.name);
                }
            }

            foreach (var behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                Assert.That(behaviour, Is.Not.Null, id);
                if (behaviour.GetType().Name != "CFXR_Effect")
                    continue;
                using var serialized = new SerializedObject(behaviour);
                Assert.That(serialized.FindProperty("cameraShake.enabled").boolValue, Is.False, id);
                Assert.That(serialized.FindProperty("clearBehavior").enumValueIndex, Is.Zero, id);
                Assert.That(serialized.FindProperty("animatedLights").arraySize, Is.Zero, id);
            }
        }

        [TestCaseSource(nameof(SoundIds))]
        public void AudioUsesFolderImportSettings(string id)
        {
            Assert.That(catalog.TryGet(id, out var entry), Is.True);
            bool sfx = id.StartsWith("SFX-", StringComparison.Ordinal);
            bool variants = id == "SFX-ARROW" || id == "SFX-CANNON" || id == "SFX-HIT";
            Assert.That(entry.Clips.Distinct().Count(), Is.EqualTo(variants ? 2 : 1), id);
            foreach (var clip in entry.Clips)
            {
                Assert.That(clip, Is.Not.Null, id);
                string path = AssetDatabase.GetAssetPath(clip);
                Assert.That(path, Does.StartWith(sfx ? ProjectAudioPostprocessor.SfxFolder : ProjectAudioPostprocessor.BgmFolder), id);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.forceToMono, Is.EqualTo(sfx), id);
                var settings = importer.defaultSampleSettings;
                Assert.That(settings.loadType, Is.EqualTo(sfx ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming), id);
                Assert.That(settings.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis), id);
                Assert.That(settings.quality, Is.EqualTo(sfx ? 0.5f : 0.6f).Within(0.01f), id);
                Assert.That(settings.preloadAudioData, Is.EqualTo(sfx), id);
                Assert.That(clip.channels, Is.EqualTo(sfx ? 1 : 2), id);
                if (BattleSounds.Contains(id))
                    Assert.That(clip.length, Is.LessThanOrEqualTo(1.2f), id);
            }
        }

        private static Dictionary<string, string> HashTree(string folder)
        {
            using var sha = SHA256.Create();
            return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(path => path.Replace('\\', '/'), path =>
            {
                using var file = File.OpenRead(path);
                return Convert.ToBase64String(sha.ComputeHash(file));
            }, StringComparer.Ordinal);
        }
    }
}
