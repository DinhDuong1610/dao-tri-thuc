using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DaoTriThuc.EditorTools.Art;
using DaoTriThuc.Presentation;
using DaoTriThuc.Sandbox.Region;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DaoTriThuc.Tests.EditMode.Art
{
    public sealed class ArtPrefabBuilderTests
    {
        private const string LayoutPath = "Assets/_Project/Data/RegionLayout.asset";
        private const string PreviewPath = "Assets/_Project/Sandbox/Region/RegionPreview.unity";
        private const string PaletteFolder = "Assets/_Project/Art/Materials/";
        private string[] models;

        [OneTimeSetUp]
        public void BuildAssets()
        {
            models = Directory.GetFiles(Absolute(ArtImportRules.ModelFolder), "*.fbx", SearchOption.AllDirectories)
                .Select(path => "Assets" + path.Substring(UnityEngine.Application.dataPath.Length).Replace(Path.DirectorySeparatorChar, '/')).ToArray();
            Assert.That(models, Is.Not.Empty);
            ArtPrefabBuilder.BuildAll();
        }

        [Test]
        public void EveryFbxHasOnePrefabWithExpectedComponentsAndFacing()
        {
            var outputs = AssetDatabase.FindAssets("t:Prefab", new[] { ArtPrefabBuilder.PrefabFolder })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(outputs, Is.EquivalentTo(models.Select(ArtPrefabBuilder.PrefabPathFor)));
            Assert.That(outputs, Has.Length.EqualTo(110));
            Assert.That(outputs, Does.Contain(ArtPrefabBuilder.PrefabFolder + "/Characters/PF_Robot_Archer_Lv1.prefab"));

            foreach (string model in models)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPrefabBuilder.PrefabPathFor(model));
                Assert.That(asset, Is.Not.Null, model);
                bool character = model.Contains("/Characters/");
                bool projectile = model.Contains("/Projectiles/");
                Assert.That(PrefabUtility.GetPrefabAssetType(asset),
                    Is.EqualTo(character ? PrefabAssetType.Regular : PrefabAssetType.Variant), model);
                var linkedModel = asset;
                if (character)
                {
                    Assert.That(asset.transform.childCount, Is.EqualTo(1), model);
                    var anchor = asset.transform.GetChild(0);
                    bool flyer = asset.name == "PF_Monster_Flyer";
                    linkedModel = (flyer ? anchor.Find("Rig") : anchor).gameObject;
                    Assert.That(anchor.name, Is.EqualTo("Model"), model);
                    Assert.That(anchor.localPosition.y, Is.EqualTo(flyer ? 2.35f : 0f).Within(0.001f), model);
                    Assert.That(Quaternion.Angle(anchor.localRotation, Quaternion.Euler(0f, 180f, 0f)),
                        Is.LessThan(0.01f), model);
                    AssertCharacterFacing(asset);
                }
                else if (projectile)
                {
                    AssertProjectileFacing(asset);
                }

                Assert.That(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(linkedModel)),
                    Is.EqualTo(model), model);
                AssertLods(model, asset);
                AssertColliders(model, asset);

                bool dynamic = character || projectile || model.Contains("/Turrets/") ||
                    model.EndsWith("/SM_Prop_LandingBoat.fbx", StringComparison.Ordinal);
                var transforms = asset.GetComponentsInChildren<Transform>(true);
                var pivot = model switch
                {
                    var path when path.EndsWith("/SM_Bld_Windmill.fbx", StringComparison.Ordinal) =>
                        transforms.Single(transform => transform.name == "blades"),
                    var path when path.EndsWith("/SM_Prop_ClassFlag.fbx", StringComparison.Ordinal) =>
                        transforms.Single(transform => transform.name == "cloth"),
                    _ => null
                };
                foreach (var transform in transforms)
                {
                    var flags = GameObjectUtility.GetStaticEditorFlags(transform.gameObject);
                    bool movingPart = pivot != null && (transform == pivot || transform.IsChildOf(pivot));
                    Assert.That(flags, Is.EqualTo(dynamic || movingPart ? (StaticEditorFlags)0 : StaticEditorFlags.BatchingStatic),
                        $"{model}: {transform.name}");
                }

                var source = AssetDatabase.LoadAssetAtPath<GameObject>(model);
                var sourceRenderers = source.GetComponentsInChildren<Renderer>(true);
                var prefabRenderers = asset.GetComponentsInChildren<Renderer>(true);
                Assert.That(prefabRenderers.Length, Is.EqualTo(sourceRenderers.Length), model);
                for (int i = 0; i < sourceRenderers.Length; i++)
                {
                    var slots = sourceRenderers[i].sharedMaterials.Select(material => PaletteFolder +
                        (material != null && material.name == "M_Palette_Main_Emissive"
                            ? "M_Palette_Main_Emissive.mat" : "M_Palette_Main.mat"));
                    Assert.That(prefabRenderers[i].sharedMaterials.Select(item => AssetDatabase.GetAssetPath(item)),
                        Is.EqualTo(slots), model);
                }
            }
        }

        [Test]
        public void GroupBUsesAllAuthoredModelsWithGridSizedBuildingsAndMovableParts()
        {
            var buildings = new[] { "Library_Lv1", "Library_Lv2", "Library_Lv3", "Forge_Lv1", "Forge_Lv2", "Forge_Lv3",
                "Fountain", "Windmill", "DockGrand" };
            foreach (string name in buildings)
            {
                var prefab = GroupBPrefab("Buildings", $"SM_Bld_{name}");
                var box = prefab.GetComponent<BoxCollider>();
                var size = Vector3.Scale(box.size, prefab.transform.localScale);
                float width = name == "DockGrand" ? 6f : 4f;
                Assert.That(size.x, Is.EqualTo(width).Within(0.1f), name);
                Assert.That(size.z, Is.EqualTo(4f).Within(0.1f), name);

                var lod = prefab.GetComponentInChildren<LODGroup>();
                var renderers = lod != null ? lod.GetLODs()[0].renderers : prefab.GetComponentsInChildren<Renderer>(true);
                var blades = name == "Windmill" ? prefab.GetComponentsInChildren<Transform>(true)
                    .Single(transform => transform.name == "blades") : null;
                var geometry = renderers
                    .Where(renderer => blades == null || (renderer.transform != blades && !renderer.transform.IsChildOf(blades)))
                    .Select(renderer => renderer.GetComponent<MeshFilter>())
                    .SelectMany(filter => RootSpaceVertices(prefab.transform, filter.transform, filter.sharedMesh))
                    .Select(point => Vector3.Scale(point, prefab.transform.localScale)).ToArray();
                Assert.That(geometry.Max(point => point.x) - geometry.Min(point => point.x),
                    Is.EqualTo(width).Within(0.1f), name);
                Assert.That(geometry.Max(point => point.z) - geometry.Min(point => point.z),
                    Is.EqualTo(4f).Within(0.1f), name);
            }

            foreach (string name in new[] { "FenceLong", "ClassFlag", "StudentStatue", "Torch", "Cart" })
                GroupBPrefab("Props", $"SM_Prop_{name}");
            GroupBPrefab("Characters", "SK_Monster_Flyer");
            GroupBPrefab("Characters", "SK_Monster_Boss");

            var windmill = GroupBPrefab("Buildings", "SM_Bld_Windmill");
            var flag = GroupBPrefab("Props", "SM_Prop_ClassFlag");
            Assert.That(windmill.GetComponentsInChildren<ArtDisplayMotion>().Single().name, Is.EqualTo("blades"));
            Assert.That(flag.GetComponentsInChildren<ArtDisplayMotion>().Single().name, Is.EqualTo("cloth"));

            GameObject GroupBPrefab(string folder, string name)
            {
                string source = $"{ArtImportRules.ModelFolder}/{folder}/{name}.fbx";
                Assert.That(models, Does.Contain(source));
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPrefabBuilder.PrefabPathFor(source));
                Assert.That(prefab, Is.Not.Null, source);
                var importer = (ModelImporter)AssetImporter.GetAtPath(source);
                bool character = folder == "Characters";
                Assert.That(importer.animationType, Is.EqualTo(character
                    ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None), source);
                Assert.That(importer.importAnimation, Is.EqualTo(character), source);
                return prefab;
            }
        }

        [Test]
        public void GroupAPrefabsHaveTheAuthoredSocketsAndImportSettings()
        {
            var turrets = from kind in new[] { "Bolt", "Cannon", "Frost" }
                          from level in Enumerable.Range(1, 3)
                          select $"Turrets/SM_Turret_{kind}_Lv{level}";
            string[] other =
            {
                "Characters/SK_Robot_Guard", "Characters/SK_Monster_Breaker", "Props/SM_Prop_LandingBoat",
                "Props/SM_Ruin_Overlay_Debris", "Props/SM_Ruin_Overlay_Crack", "Props/SM_Ruin_Overlay_Smoke",
                "Buildings/SM_Bld_House_Ruined", "Environment/SM_Env_Wall_Ruined"
            };
            foreach (string relative in turrets.Concat(other))
            {
                string path = $"{ArtImportRules.ModelFolder}/{relative}.fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                Assert.That(importer, Is.Not.Null, path);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPrefabBuilder.PrefabPathFor(path));
                Assert.That(prefab, Is.Not.Null, path);
                if (relative.StartsWith("Turrets/", StringComparison.Ordinal))
                {
                    Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.None), path);
                    Assert.That(importer.importAnimation, Is.False, path);
                    Assert.That(importer.bakeAxisConversion, Is.True, path);
                    var nodes = prefab.GetComponentsInChildren<Transform>(true);
                    var yaw = nodes.Single(node => node.name == "turret_yaw");
                    var muzzle = nodes.Single(node => node.name == "muzzle");
                    Assert.That(muzzle.parent, Is.EqualTo(yaw), path);
                    Assert.That(yaw.Find("Head"), Is.Not.Null, path);
                    Assert.That(nodes.Single(node => node.name == "Base").IsChildOf(yaw), Is.False, path);
                    Assert.That(Vector3.Dot(yaw.up, prefab.transform.up), Is.GreaterThan(0.99f), path);
                    Assert.That(Vector3.Dot(muzzle.forward, prefab.transform.forward), Is.GreaterThan(0.99f), path);
                    Assert.That(prefab.transform.InverseTransformPoint(muzzle.position).z, Is.Positive, path);
                    var box = prefab.GetComponent<BoxCollider>();
                    foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>())
                    {
                        var points = RootSpaceVertices(prefab.transform, filter.transform, filter.sharedMesh);
                        var bounds = new Bounds(box.center, box.size + Vector3.one * 0.001f);
                        Assert.That(points.All(point => bounds.Contains(point)), Is.True, path);
                    }
                }
                else if (relative == "Props/SM_Prop_LandingBoat")
                {
                    var ramp = prefab.GetComponentsInChildren<Transform>(true).Single(node => node.name == "ramp");
                    Assert.That(ramp.parent.name == "Hull" || ramp.parent == prefab.transform, Is.True, path);
                    Assert.That(prefab.transform.InverseTransformPoint(ramp.position).z, Is.EqualTo(1.78f).Within(0.01f), path);
                }
                else if (relative == "Characters/SK_Robot_Guard")
                {
                    Assert.That(prefab.GetComponentInChildren<LODGroup>().lodCount, Is.EqualTo(2), path);
                }
            }
        }

        [Test]
        public void CharactersUseTheirOwnClipsAndTheFamilyStateMachine()
        {
            var characters = models.Where(path => path.Contains("/Characters/")).ToArray();
            Assert.That(characters, Has.Length.EqualTo(17));
            foreach (string model in characters)
            {
                string modelName = Path.GetFileNameWithoutExtension(model);
                bool robot = modelName.StartsWith("SK_Robot_", StringComparison.Ordinal);
                bool flyer = modelName == "SK_Monster_Flyer";
                var instance = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPrefabBuilder.PrefabPathFor(model));
                var animator = instance.GetComponentsInChildren<Animator>(true).Single();
                Assert.That(animator.transform, Is.EqualTo(instance.transform.Find(flyer ? "Model/Rig" : "Model")), model);
                Assert.That(animator.applyRootMotion, Is.False, model);
                var runtime = animator.runtimeAnimatorController;
                Assert.That(runtime, Is.Not.Null, model);

                var family = runtime is AnimatorOverrideController overrides
                    ? (AnimatorController)overrides.runtimeAnimatorController : (AnimatorController)runtime;
                var (controllerName, expectedStates, triggers) = modelName switch
                {
                    "SK_Robot_Guard" => ("AC_Robot_Guard", new[] { "Idle", "Attack_Melee", "Block", "Hit", "Die" },
                        new[] { "Attack_Melee", "Block", "Hit", "Die" }),
                    "SK_Monster_Breaker" => ("AC_Monster_Breaker", new[] { "Walk", "Idle", "Attack_Smash", "Hit", "Die" },
                        new[] { "Attack_Smash", "Hit", "Die" }),
                    "SK_Monster_Flyer" => ("AC_Monster_Flyer", new[] { "Idle_Fly", "Attack", "Hit", "Die" },
                        new[] { "Attack", "Hit", "Die" }),
                    "SK_Monster_Boss" => ("AC_Monster_Boss", new[] { "Idle", "Walk", "Attack_Smash", "Hit", "Die" },
                        new[] { "Attack_Smash", "Hit", "Die" }),
                    _ when robot => ("AC_Robot", new[] { "Idle", "Attack", "Hit", "Die" }, new[] { "Attack", "Hit", "Die" }),
                    _ => ("AC_Monster", new[] { "Walk", "Idle", "Hit", "Die" }, new[] { "Hit", "Die" })
                };
                Assert.That(family.name, Is.EqualTo(controllerName), model);
                var machine = family.layers.Single().stateMachine;
                Assert.That(machine.defaultState.name, Is.EqualTo(expectedStates[0]), model);
                var states = machine.states.Select(child => child.state).ToDictionary(state => state.name);
                Assert.That(states.Keys, Is.EquivalentTo(expectedStates), model);
                foreach (string action in triggers.Where(trigger => trigger != "Die"))
                {
                    var finish = states[action].transitions.Single(transition => transition.hasExitTime);
                    Assert.That(finish.destinationState, Is.SameAs(machine.defaultState), model);
                    Assert.That(finish.exitTime, Is.EqualTo(1f), model);
                }
                Assert.That(states["Die"].transitions, Is.Empty, model);
                Assert.That(machine.anyStateTransitions, Is.Empty, model);
                Assert.That(family.parameters.Where(item => item.type == AnimatorControllerParameterType.Trigger)
                    .Select(item => item.name), Is.EquivalentTo(triggers), model);
                string clipFamily = flyer ? "Flyer" : robot ? "Robot" : "Monster";
                var expectedClips = expectedStates.Select(state => $"A_{clipFamily}_{state}");
                Assert.That(runtime.animationClips.All(clip => AssetDatabase.GetAssetPath(clip) == model), Is.True, model);
                Assert.That(runtime.animationClips.Select(clip => ArtImportRules.ClipName(clip.name)), Is.EquivalentTo(expectedClips), model);

                if (!robot && !flyer)
                {
                    var defaults = animator.GetComponent<CharacterAnimDefaults>();
                    Assert.That(defaults, Is.Not.Null, model);
                    float speed = modelName switch
                    {
                        "SK_Monster_Normal" => 1.04f,
                        "SK_Monster_Fast" => 1.39f,
                        "SK_Monster_Tank" => 0.65f,
                        "SK_Monster_Breaker" or "SK_Monster_Boss" => 1f,
                        _ => throw new AssertionException(model)
                    };
                    Assert.That(defaults.WalkSpeed, Is.EqualTo(speed), model);
                    Assert.That(states["Walk"].speedParameterActive, Is.True, model);
                    Assert.That(states["Walk"].speedParameter, Is.EqualTo("WalkSpeed"), model);
                    Assert.That(family.parameters.Single(item => item.name == "WalkSpeed").type,
                        Is.EqualTo(AnimatorControllerParameterType.Float), model);
                }
                if (modelName == "SK_Monster_Boss")
                {
                    Assert.That(family.parameters.Single(item => item.name == "IsWalking").type,
                        Is.EqualTo(AnimatorControllerParameterType.Bool), model);
                    AssertMovement("Idle", "Walk", AnimatorConditionMode.If);
                    AssertMovement("Walk", "Idle", AnimatorConditionMode.IfNot);
                }

                void AssertMovement(string from, string to, AnimatorConditionMode mode)
                {
                    var transition = states[from].transitions.Single(item => item.destinationState == states[to]);
                    Assert.That(transition.hasExitTime, Is.False, model);
                    var condition = transition.conditions.Single();
                    Assert.That(condition.parameter, Is.EqualTo("IsWalking"), model);
                    Assert.That(condition.mode, Is.EqualTo(mode), model);
                }
            }
        }

        [Test]
        public void ImportedClipsFollowLoopAndHitFrameContract()
        {
            Assert.That(ArtImportRules.HitFrame("ARM_Robot|A_Robot_Attack"), Is.EqualTo(12));
            int attacks = 0;
            foreach (string model in models.Where(path => path.Contains("/Characters/")))
            {
                bool robot = model.Contains("/SK_Robot_");
                bool flyer = model.Contains("/SK_Monster_Flyer");
                string family = flyer ? "Flyer" : robot ? "Robot" : "Monster";
                var clips = AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>()
                    .Where(clip => ArtImportRules.ClipName(clip.name).StartsWith($"A_{family}_", StringComparison.Ordinal))
                    .ToDictionary(clip => ArtImportRules.ClipName(clip.name));
                var suffixes = Path.GetFileNameWithoutExtension(model) switch
                {
                    "SK_Robot_Guard" => new[] { "Idle", "Attack", "Attack_Melee", "Block", "Hit", "Die" },
                    "SK_Monster_Breaker" or "SK_Monster_Boss" => new[] { "Idle", "Walk", "Attack_Smash", "Hit", "Die" },
                    "SK_Monster_Flyer" => new[] { "Idle_Fly", "Attack", "Hit", "Die" },
                    _ when robot => new[] { "Idle", "Attack", "Hit", "Die" },
                    _ => new[] { "Idle", "Walk", "Hit", "Die" }
                };
                Assert.That(clips.Keys, Is.EquivalentTo(suffixes.Select(suffix => $"A_{family}_{suffix}")), model);

                foreach (string suffix in suffixes)
                {
                    var clip = clips[$"A_{family}_{suffix}"];
                    Assert.That(clip.isLooping, Is.EqualTo(suffix is "Idle" or "Idle_Fly" or "Walk"), $"{model} {suffix}");
                    var events = AnimationUtility.GetAnimationEvents(clip)
                        .Where(item => item.functionName == "OnHitFrame" || item.functionName == "OnHit").ToArray();
                    switch (suffix)
                    {
                        case "Attack":
                            AssertHit(flyer ? "OnHit" : "OnHitFrame", flyer ? 14 : 12);
                            break;
                        case "Attack_Melee":
                            AssertHit("OnHit", 12);
                            break;
                        case "Attack_Smash":
                            AssertHit("OnHit", 18);
                            break;
                        default:
                            Assert.That(events, Is.Empty, model);
                            break;
                    }

                    void AssertHit(string functionName, int frame)
                    {
                        Assert.That(events, Has.Length.EqualTo(1), model);
                        Assert.That(events[0].functionName, Is.EqualTo(functionName), model);
                        Assert.That(events[0].time * clip.frameRate, Is.EqualTo(frame).Within(0.01f), model);
                        attacks++;
                    }
                }
            }
            Assert.That(attacks, Is.EqualTo(15));
        }

        [Test]
        public void BuildAllDoesNotChangeGeneratedFileHashes()
        {
            var paths = models.Select(ArtPrefabBuilder.PrefabPathFor)
                .Concat(Directory.GetFiles(Absolute("Assets/_Project/Art/Animation"))
                    .Where(path => !path.EndsWith(".meta", StringComparison.Ordinal)))
                .Concat(new[] { LayoutPath, PreviewPath, "Assets/_Project/Sandbox/Region/M_Region_Sea.mat" })
                .Select(path => Path.IsPathRooted(path) ? path : Absolute(path))
                .SelectMany(path => new[] { path, path + ".meta" }).ToArray();

            ArtPrefabBuilder.BuildAll();
            var hashes = paths.ToDictionary(path => path, Hash);
            ArtPrefabBuilder.BuildAll();
            foreach (string path in paths)
                Assert.That(Hash(path), Is.EqualTo(hashes[path]), path);
        }

        [Test]
        public void EnsureRepairsAndPersistsEmissiveMaterial()
        {
            const string keyword = "_EMISSION";
            const string path = PaletteFolder + "M_Palette_Main_Emissive.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);

            // Simulate the state left by the broken headless run.
            material.DisableKeyword(keyword);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            material.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            try
            {
                ArtMaterials.Ensure();
                var first = Hash(Absolute(path));
                ArtMaterials.Ensure();
                Assert.That(Hash(Absolute(path)), Is.EqualTo(first));

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.That(material.globalIlluminationFlags, Is.EqualTo(MaterialGlobalIlluminationFlags.BakedEmissive));
                Assert.That(material.GetColor("_EmissionColor"), Is.EqualTo(Color.white));
                if (material.shader.keywordSpace.FindKeyword(keyword).isValid)
                    Assert.That(material.IsKeywordEnabled(keyword), Is.True);
                using var serialized = new SerializedObject(material);
                var settings = serialized.FindProperty("m_ValidKeywords");
                Assert.That(Enumerable.Range(0, settings.arraySize).Select(i => settings.GetArrayElementAtIndex(i).stringValue),
                    Does.Contain(keyword));
                Assert.That(serialized.FindProperty("m_LightmapFlags").intValue,
                    Is.EqualTo((int)MaterialGlobalIlluminationFlags.BakedEmissive));
            }
            finally
            {
                ArtMaterials.Ensure();
            }
        }

        [Test]
        public void RegionLayoutHas16SlotsWithClearanceAndPreviewInstances()
        {
            var layout = AssetDatabase.LoadAssetAtPath<RegionLayout>(LayoutPath);
            Assert.That(layout, Is.Not.Null);
            Assert.That(layout.Slots.Count, Is.EqualTo(16));
            Assert.That(layout.Slots.Select(slot => slot.Position).Distinct().Count(), Is.EqualTo(16));
            float[] diameters = { 11.76f, 12.57f, 11.14f, 12.02f }; // Largest horizontal dimension per T-130 shape.
            for (int i = 0; i < layout.Slots.Count; i++)
            for (int j = i + 1; j < layout.Slots.Count; j++)
            {
                var first = layout.Slots[i];
                var second = layout.Slots[j];
                float combinedRadius = (diameters[(int)first.Shape] * first.Scale +
                    diameters[(int)second.Shape] * second.Scale) * 0.5f;
                Assert.That(Vector2.Distance(first.Position, second.Position), Is.GreaterThanOrEqualTo(combinedRadius),
                    $"Slots {i + 1} and {j + 1}");
            }

            var scene = SceneManager.GetSceneByPath(PreviewPath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened)
                scene = EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var slots = roots.Where(root => root.name.StartsWith("Slot ", StringComparison.Ordinal))
                    .OrderBy(root => root.name, StringComparer.Ordinal).ToArray();
                Assert.That(slots, Has.Length.EqualTo(16));
                for (int i = 0; i < slots.Length; i++)
                {
                    var slot = layout.Slots[i];
                    var instance = slots[i].transform;
                    Assert.That(instance.position, Is.EqualTo(new Vector3(slot.Position.x, 0, slot.Position.y)));
                    Assert.That(instance.localScale, Is.EqualTo(Vector3.one * slot.Scale));
                    Assert.That(instance.GetChild(0).name, Is.EqualTo($"PF_Region_Isle_{slot.Shape}"));
                    Assert.That(instance.GetChild(1).name, Is.EqualTo($"PF_Region_Tier_{slot.PreviewTier}"));
                    Assert.That(instance.childCount, Is.EqualTo(i == 10 ? 4 : 2));
                }
                Assert.That(slots[10].transform.GetChild(2).name, Is.EqualTo("PF_Region_PlayerRing"));
                Assert.That(slots[10].transform.GetChild(3).name, Is.EqualTo("PF_Region_PlayerFlag"));
                var sea = roots.Single(root => root.name == "Sea").GetComponent<MeshRenderer>();
                Assert.That(sea.bounds.size.x, Is.GreaterThanOrEqualTo(280f));
                Assert.That(sea.bounds.size.z, Is.GreaterThanOrEqualTo(240f));
                Assert.That(sea.sharedMaterial.parent.name, Is.EqualTo("M_Water_Sea"));
            }
            finally
            {
                if (opened)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void AssertCharacterFacing(GameObject prefab)
        {
            var bones = prefab.GetComponentsInChildren<Transform>(true);
            if (prefab.name is "PF_Monster_Flyer" or "PF_Monster_Boss")
            {
                bool flyer = prefab.name == "PF_Monster_Flyer";
                var torso = prefab.transform.InverseTransformPoint(bones.Single(bone => bone.name == (flyer ? "body" : "hips")).position);
                foreach (string socket in new[] { "head_socket", "hit_socket" })
                {
                    var front = prefab.transform.InverseTransformPoint(bones.Single(bone => bone.name == socket).position);
                    Assert.That(front.z, Is.GreaterThan(torso.z), $"{prefab.name} {socket}");
                }
                if (flyer)
                    Assert.That(torso.y, Is.EqualTo(2.35f).Within(0.1f), prefab.name);
                return;
            }
            var hips = bones.Single(bone => bone.name == "hips");
            float torsoZ = prefab.transform.InverseTransformPoint(hips.position).z;
            var muzzle = bones.SingleOrDefault(bone => bone.name == "muzzle");
            if (muzzle != null)
            {
                Assert.That(prefab.transform.InverseTransformPoint(muzzle.position).z, Is.GreaterThan(torsoZ), prefab.name);
                return;
            }

            // The emissive head contains the eyes. Ignore emissive details lower on the body.
            var head = prefab.transform.InverseTransformPoint(bones.Single(bone => bone.name == "head").position);
            var skin = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
            int emissiveSlot = Array.FindIndex(skin.sharedMaterials, material => material.name == "M_Palette_Main_Emissive");
            Assert.That(emissiveSlot, Is.GreaterThanOrEqualTo(0), prefab.name);
            var eyes = RootSpaceVertices(prefab.transform, skin.transform, skin.sharedMesh, emissiveSlot)
                .Where(point => point.y >= head.y).ToArray();
            Assert.That(eyes, Is.Not.Empty, prefab.name);
            float faceZ = 0.5f * (eyes.Min(point => point.z) + eyes.Max(point => point.z));
            Assert.That(faceZ, Is.GreaterThan(torsoZ), prefab.name);
        }

        private static void AssertProjectileFacing(GameObject prefab)
        {
            var filter = prefab.GetComponentsInChildren<MeshFilter>(true).Single();
            var points = RootSpaceVertices(prefab.transform, filter.transform, filter.sharedMesh);
            float minZ = points.Min(point => point.z);
            float maxZ = points.Max(point => point.z);
            float endDepth = (maxZ - minZ) * 0.1f;
            float forwardWidth = Width(points.Where(point => point.z > maxZ - endDepth).ToArray());
            float rearWidth = Width(points.Where(point => point.z < minZ + endDepth).ToArray());

            Assert.That(maxZ, Is.Positive, prefab.name);
            if (prefab.name == "PF_Proj_Cannonball")
            {
                Assert.That(maxZ, Is.EqualTo(-minZ).Within(0.001f), prefab.name);
                Assert.That(forwardWidth, Is.EqualTo(rearWidth).Within(0.001f), prefab.name);
                return;
            }

            Assert.That(maxZ - minZ, Is.GreaterThan(Width(points)), prefab.name);
            Assert.That(forwardWidth, Is.LessThan(rearWidth * 0.5f), prefab.name);

            static float Width(Vector3[] vertices) => Mathf.Max(
                vertices.Max(point => point.x) - vertices.Min(point => point.x),
                vertices.Max(point => point.y) - vertices.Min(point => point.y));
        }

        private static Vector3[] RootSpaceVertices(Transform root, Transform model, Mesh mesh, int subMesh = -1)
        {
            using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            var source = data[0];
            using var positions = new NativeArray<Vector3>(source.vertexCount, Allocator.Temp);
            source.GetVertices(positions);
            var toRoot = root.worldToLocalMatrix * model.localToWorldMatrix;
            if (subMesh < 0)
                return positions.ToArray().Select(toRoot.MultiplyPoint3x4).ToArray();

            using var indices = new NativeArray<int>(source.GetSubMesh(subMesh).indexCount, Allocator.Temp);
            source.GetIndices(indices, subMesh, true);
            var points = new Vector3[indices.Length];
            for (int i = 0; i < indices.Length; i++)
                points[i] = toRoot.MultiplyPoint3x4(positions[indices[i]]);
            return points;
        }

        private static void AssertLods(string model, GameObject prefab)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            bool hasLow = source.GetComponentsInChildren<Transform>(true)
                .Any(child => child.name.EndsWith("_LOD1", StringComparison.OrdinalIgnoreCase))
                || source.GetComponentsInChildren<LODGroup>(true).Any(group => group.lodCount >= 2);
            var groups = prefab.GetComponentsInChildren<LODGroup>(true);
            Assert.That(groups.Length, Is.EqualTo(hasLow ? 1 : 0), model);
            if (!hasLow)
                return;

            var lods = groups[0].GetLODs();
            Assert.That(lods, Has.Length.EqualTo(2), model);
            Assert.That(lods[0].screenRelativeTransitionHeight, Is.EqualTo(0.35f), model);
            Assert.That(lods[1].screenRelativeTransitionHeight, Is.EqualTo(0.08f), model);
            Assert.That(lods[0].renderers, Is.Not.Empty, model);
            Assert.That(lods[1].renderers, Is.Not.Empty, model);
            var shared = lods[0].renderers.Intersect(lods[1].renderers);
            if (prefab.name == "PF_Bld_Windmill")
                Assert.That(shared, Is.EquivalentTo(prefab.GetComponentInChildren<ArtDisplayMotion>()
                    .GetComponentsInChildren<Renderer>(true)), model);
            else
                Assert.That(shared, Is.Empty, model);
        }

        private static void AssertColliders(string model, GameObject prefab)
        {
            var colliders = prefab.GetComponentsInChildren<Collider>(true);
            if (model.Contains("/Buildings/") || model.Contains("/Turrets/"))
            {
                Assert.That(colliders.Single(), Is.TypeOf<BoxCollider>(), model);
                var box = prefab.GetComponent<BoxCollider>();
                Assert.That(Mathf.Min(box.size.x, box.size.y, box.size.z), Is.GreaterThan(0f), model);
                Assert.That(box.isTrigger, Is.False, model);
            }
            else if (model.Contains("/Characters/"))
            {
                Assert.That(colliders.Single(), Is.TypeOf<CapsuleCollider>(), model);
                Assert.That(colliders[0].gameObject, Is.EqualTo(prefab), model);
                Assert.That(colliders[0].isTrigger, Is.True, model);
            }
            else if (model.Contains("/Region/SM_Region_Isle_"))
            {
                Assert.That(colliders.Single(), Is.TypeOf<MeshCollider>(), model);
                Assert.That(((MeshCollider)colliders[0]).convex, Is.True, model);
                Assert.That(((MeshCollider)colliders[0]).sharedMesh, Is.Not.Null, model);
            }
            else
                Assert.That(colliders, Is.Empty, model);
        }

        private static string Absolute(string path) => Path.Combine(UnityEngine.Application.dataPath, path.Substring("Assets/".Length));

        private static string Hash(string path)
        {
            using var sha = SHA256.Create();
            using var file = File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(file));
        }
    }
}
