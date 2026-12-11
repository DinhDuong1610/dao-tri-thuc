using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using DaoTriThuc.EditorTools.Art;
using DaoTriThuc.EditorTools.Audio;
using DaoTriThuc.Presentation.Fx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DaoTriThuc.EditorTools.Vfx
{
    public static class FxCatalogBuilder
    {
        public const string Folder = "Assets/_Project/Art/VFX";
        public const string CatalogPath = Folder + "/FxCatalog.asset";
        private const string Cfxr = "Assets/ThirdParty/CartoonFXRemaster/CFXR Prefabs/";
        private const string Qfx = "Assets/ThirdParty/FreeQuickEffectsVol1/Prefabs/";
        private const string QfxMaterials = "Assets/ThirdParty/FreeQuickEffectsVol1/Materials/";
        private const string CfxrMaterials = "Assets/ThirdParty/CartoonFXRemaster/CFXR Assets/Graphics/";

        internal sealed class Layer
        {
            internal readonly string Name;
            internal readonly int MaxParticles;
            internal readonly string Accent;

            internal Layer(string name, int maxParticles, string accent = null)
            {
                Name = name;
                MaxParticles = maxParticles;
                Accent = accent;
            }
        }

        internal sealed class Effect
        {
            internal readonly string Id;
            internal readonly string Source;
            internal readonly string Palette;
            internal readonly float Scale;
            internal readonly float Seconds;
            internal readonly string Sound;
            internal readonly Layer[] Layers;
            internal readonly bool Loop;
            internal readonly string Path;

            internal Effect(string id, string name, string source, string palette, float scale, float seconds,
                string sound, Layer[] layers, bool loop = false)
            {
                Id = id;
                Source = source;
                Palette = palette;
                Scale = scale;
                Seconds = seconds;
                Sound = sound;
                Layers = layers;
                Loop = loop;
                Path = $"{Folder}/PF_FX_{name}.prefab";
            }
        }

        private sealed class Sound
        {
            internal readonly string Id;
            internal readonly float Volume;
            internal readonly string[] Files;

            internal Sound(string id, float volume, params string[] files)
            {
                Id = id;
                Volume = volume;
                Files = files;
            }

            internal bool IsMusic => Id.StartsWith("BGM-", StringComparison.Ordinal);
        }

        private const string Cyan = "#3FE0FF";
        private const string Orange = "#F08A24";
        private const string Frost = "#EBF3FA";
        private const string Lavender = "#C8B2F7";
        private const string Purple = "#8C4FD6";
        private const string DeepPurple = "#552A97";
        private const string Gold = "#E8B84A";
        private const string WarmWhite = "#FFF4D4";

        internal static readonly Effect[] Effects =
        {
            new("FX-MUZZLE-ARROW", "MuzzleArrow", Qfx + "vfx_Sparks_01", Cyan, 1.35f, 0.32f, "ARROW",
                new[] { new Layer(null, 12) }),
            new("FX-HIT-ARROW", "HitArrow", Cfxr + "Impacts/CFXR Impact Glowing HDR (Blue)", Cyan, 0.85f, 0.75f, "HIT",
                new[] { new Layer(null, 1), new Layer("Glow", 1, "#2085C3"), new Layer("Ring", 1, "#0088AF") }),
            new("FX-MUZZLE-CANNON", "MuzzleCannon", Cfxr + "Fire/CFXR3 Hit Fire B (Air)", Orange, 1.20f, 0.58f, "CANNON",
                new[] { new Layer(null, 8), new Layer("Ember", 12, "#FFCE65") }),
            new("FX-EXPLODE", "Explode", Cfxr + "Explosions/CFXR Explosion 1", Orange, 1.05f, 1.80f, "CANNON",
                new[] { new Layer(null, 1), new Layer("Lines", 10, "#FFA432"), new Layer("Smoke", 30, "#81736B"),
                    new Layer("Sparks", 30, "#FFCE65") }),
            new("FX-HIT-FROST", "HitFrost", Cfxr + "Ice/CFXR3 Hit Ice B (Air)", Frost, 0.80f, 0.90f, "FROST",
                new[] { new Layer(null, 1), new Layer("Ring", 1, "#795AB8"), new Layer("Spikes", 22, "#A28ADE") }),
            new("FX-SLOW", "Slow", Qfx + "vfx_Shockwave_01", "#795AB8", 1.20f, 0.72f, "FROST",
                new[] { new Layer(null, 2), new Layer("Flash", 2, Frost) }, loop: true),
            new("FX-MONSTER-DIE", "MonsterDie", Cfxr + "Misc/CFXR Magic Poof", Purple, 0.90f, 1.65f, "MONSTER-DIE",
                new[] { new Layer(null, 24), new Layer("Stars", 12, Lavender), new Layer("Lines", 12, DeepPurple) }),
            new("FX-PORTAL-SPAWN", "PortalSpawn", Cfxr + "Magic Misc/CFXR3 Magic Aura A (Runic)", Purple, 1.35f, 2.15f, "GATE",
                new[] { new Layer(null, 12), new Layer("Runes", 5, DeepPurple), new Layer("Runes small", 5, Lavender),
                    new Layer("Rays", 30, Purple) }),
            new("FX-BASE-HIT", "BaseHit", Cfxr + "Impacts/CFXR Hit A (Red)", "#DD422C", 1.20f, 1.00f, "BASE-HIT",
                new[] { new Layer(null, 3), new Layer("Impact 90-180", 3), new Layer("Impact 180-270", 3),
                    new Layer("Impact 270-360", 3), new Layer("Impact spikes", 1, Orange), new Layer("Lines", 20, Orange) }),
            new("FX-BUILD-DONE", "BuildDone", Cfxr + "Light/CFXR3 Hit Light B (Air)", Gold, 1.30f, 1.55f, "BUILD",
                new[] { new Layer(null, 12), new Layer("Rings", 5, "#B97520"), new Layer("Ring outer", 5, WarmWhite),
                    new Layer("Stars remains", 8) }),
            new("FX-REWARD", "Reward", Qfx + "vfx_LootDrop_02", Gold, 1.30f, 1.80f, "REWARD",
                new[] { new Layer(null, 9), new Layer("Vertical", 2, "#D99027"), new Layer("Shockwaves", 2, "#B97520"),
                    new Layer("Flare", 2, WarmWhite) }),
            new("FX-STAR", "Star", Cfxr + "Light/CFXR3 Hit Light B (Air)", Gold, 1.30f, 0.85f, "STAR",
                new[] { new Layer(null, 1) }),
        };

        private static readonly Sound[] Sounds =
        {
            new("SFX-ARROW", 0.34f, "SFX_ARROW_1.wav", "SFX_ARROW_2.wav"),
            new("SFX-CANNON", 0.45f, "SFX_CANNON_1.ogg", "SFX_CANNON_2.ogg"),
            new("SFX-FROST", 0.38f, "SFX_FROST.ogg"),
            new("SFX-HIT", 0.38f, "SFX_HIT_1.ogg", "SFX_HIT_2.ogg"),
            new("SFX-MONSTER-DIE", 0.38f, "SFX_MONSTER-DIE.ogg"),
            new("SFX-GATE", 0.42f, "SFX_GATE.ogg"),
            new("SFX-BASE-HIT", 0.44f, "SFX_BASE-HIT.ogg"),
            new("SFX-BUILD", 0.48f, "SFX_BUILD.ogg"),
            new("SFX-REWARD", 0.50f, "SFX_REWARD.ogg"),
            new("SFX-STAR", 0.46f, "SFX_STAR.ogg"),
            new("SFX-WIN", 0.50f, "SFX_WIN.ogg"),
            new("SFX-LOSE", 0.50f, "SFX_LOSE.ogg"),
            new("SFX-UI-CLICK", 0.30f, "SFX_UI-CLICK.ogg"),
            new("SFX-UI-CONFIRM", 0.36f, "SFX_UI-CONFIRM.ogg"),
            new("SFX-UI-BACK", 0.30f, "SFX_UI-BACK.ogg"),
            new("SFX-UI-ERROR", 0.34f, "SFX_UI-ERROR.ogg"),
            new("BGM-ISLAND", 0.30f, "BGM_ISLAND.mp3"),
            new("BGM-BATTLE", 0.30f, "BGM_BATTLE.mp3"),
        };

        [MenuItem("Dao Tri Thuc/Art/Build FX Catalog")]
        public static void BuildAll()
        {
            var audio = Sounds.Select(sound => new FxEntry
            {
                Id = sound.Id,
                Volume = sound.Volume,
                Loop = sound.IsMusic,
                Clips = sound.Files.Select(file => Load<AudioClip>(
                    (sound.IsMusic ? ProjectAudioPostprocessor.BgmFolder : ProjectAudioPostprocessor.SfxFolder) + file)).ToArray(),
            }).ToDictionary(entry => entry.Id, StringComparer.Ordinal);

            var sources = Effects.Select(effect => Load<GameObject>(effect.Source + ".prefab")).ToArray();
            var star = Load<Material>(CfxrMaterials + "cfxr star ab.mat");
            var ring = Load<Material>(QfxMaterials + "Swirl01_AB.mat");
            var particleShader = Load<Shader>(
                "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesUnlit.shader");
            ArtMaterials.EnsureFolder(Folder + "/Materials");

            var entries = new List<FxEntry>(Effects.Length + Sounds.Length);
            var materials = new Dictionary<Material, Material>();
            star = ForUrp(star, particleShader, materials);
            ring = ForUrp(ring, particleShader, materials);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                for (int index = 0; index < Effects.Length; index++)
                {
                    var effect = Effects[index];
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(sources[index], scene);
                    try
                    {
                        Configure(effect, instance, star, ring, particleShader, materials);
                        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, effect.Path, out bool saved);
                        if (!saved || prefab == null)
                            throw new InvalidOperationException($"Could not save {effect.Path}.");

                        var sound = audio["SFX-" + effect.Sound];
                        entries.Add(new FxEntry
                        {
                            Id = effect.Id, Prefab = prefab, Clips = sound.Clips, Volume = sound.Volume, Loop = effect.Loop,
                        });
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(instance);
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }

            entries.AddRange(Sounds.Select(sound => audio[sound.Id]));
            SaveCatalog(entries);
            Debug.Log($"FX catalog built with {entries.Count} entries at {CatalogPath}");
        }

        private static void Configure(Effect effect, GameObject root, Material star, Material ring, Shader shader,
            Dictionary<Material, Material> materials)
        {
            root.name = Path.GetFileNameWithoutExtension(effect.Path);
            root.transform.localScale *= effect.Scale;

            var systems = root.GetComponentsInChildren<ParticleSystem>(true);
            var layers = effect.Layers.ToDictionary(layer => layer.Name ?? root.name, StringComparer.Ordinal);
            var setup = new List<ParticleSystem>();
            float sourceEnd = 0f;
            foreach (var system in systems)
            {
                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = system.main;
                main.prewarm = false;
                main.loop = effect.Loop;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.stopAction = ParticleSystemStopAction.Callback;
                var subEmitters = system.subEmitters;
                subEmitters.enabled = false;
                var particleLights = system.lights;
                particleLights.enabled = false;
                var trails = system.trails;
                trails.enabled = false;
                system.useAutoRandomSeed = false;
                system.randomSeed = (uint)(51 + setup.Count);

                var renderer = system.GetComponent<ParticleSystemRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (!layers.Remove(system.name, out var layer))
                {
                    var emission = system.emission;
                    emission.enabled = false;
                    main.playOnAwake = false;
                    main.duration = 0.1f;
                    main.startDelay = 0f;
                    main.startLifetime = 0.1f;
                    main.maxParticles = 1;
                    renderer.enabled = false;
                    renderer.sharedMaterials = Array.Empty<Material>();
                    continue;
                }

                main.playOnAwake = true;
                main.maxParticles = layer.MaxParticles;
                renderer.enabled = true;
                renderer.maxParticleSize = Mathf.Max(1f, renderer.maxParticleSize);
                bool isRoot = system.gameObject == root;
                main.startColor = ReadColor(layer.Accent ?? effect.Palette);
                Fade(system);

                if (effect.Id == "FX-STAR" || (effect.Id == "FX-REWARD" && isRoot) ||
                    (effect.Id == "FX-BUILD-DONE" && (isRoot || layer.Name == "Stars remains")))
                {
                    float riseSpeed = effect.Id == "FX-REWARD" ? 1.6f : 1.05f;
                    ConfigureStars(system, renderer, star, (short)layer.MaxParticles, riseSpeed, !isRoot);
                }
                else if (effect.Id == "FX-SLOW")
                {
                    ConfigureIceRing(system, renderer, ring, isRoot, effect.Seconds);
                }
                else
                {
                    // Unity reserves slot 1 for trails, even when the module is disabled.
                    renderer.sharedMaterials = renderer.sharedMaterials.Select((material, slot) =>
                        slot == 1 && material == null && !system.trails.enabled
                            ? null
                            : ForUrp(material, shader, materials)).ToArray();
                    ConfigureSourceLayer(effect.Id, layer.Name, isRoot, system, renderer);
                }

                if (effect.Loop)
                    main.duration = effect.Seconds;
                sourceEnd = Mathf.Max(sourceEnd, EndTime(main));
                setup.Add(system);
            }

            if (layers.Count != 0)
                throw new InvalidOperationException($"Missing emitters for {effect.Id}: {string.Join(", ", layers.Keys)}.");

            // Keep each burst's relative timing. Use the same clocks for all layers and cap the
            // final visible tail (emission duration + start delay + longest possible lifetime).
            float speed = effect.Loop ? 1f : Mathf.Max(1f, sourceEnd / effect.Seconds);
            foreach (var system in setup)
            {
                var main = system.main;
                main.simulationSpeed = speed;
            }

            PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
            foreach (var system in systems)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(system);
                PrefabUtility.RecordPrefabInstancePropertyModifications(system.GetComponent<ParticleSystemRenderer>());
            }

            foreach (var light in root.GetComponentsInChildren<Light>(true))
            {
                light.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(light);
            }
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null || behaviour.GetType().Name != "CFXR_Effect")
                    continue;
                using var serialized = new SerializedObject(behaviour);
                serialized.FindProperty("cameraShake.enabled").boolValue = false;
                serialized.FindProperty("clearBehavior").enumValueIndex = 0; // CFXR ClearBehavior.None
                serialized.FindProperty("animatedLights").arraySize = 0;
                serialized.FindProperty("fadeOutReference").objectReferenceValue = null;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ConfigureSourceLayer(string id, string layer, bool isRoot, ParticleSystem system,
            ParticleSystemRenderer renderer)
        {
            var main = system.main;
            if (id == "FX-MUZZLE-ARROW")
            {
                ConfigureArrowSparks(system, renderer);
            }
            else if (id == "FX-MUZZLE-CANNON" && isRoot)
            {
                main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.38f);
            }
            else if (id == "FX-EXPLODE" && isRoot)
            {
                // Keep the source's spiked flash mesh. The yellow-to-orange core stays ahead of the smoke.
                main.startColor = Color.white;
                main.startLifetime = 0.52f;
                renderer.sortingOrder = 1;
                Fade(system, new GradientColorKey(ReadColor("#FFD265"), 0f),
                    new GradientColorKey(ReadColor(Orange), 0.58f),
                    new GradientColorKey(ReadColor("#CC511F"), 1f));
            }
            else if (id == "FX-REWARD")
            {
                if (layer == "Vertical")
                    main.startSize = 1.8f;
                SetBurst(system, 1);
            }
        }

        private static void ConfigureArrowSparks(ParticleSystem system, ParticleSystemRenderer renderer)
        {
            var main = system.main;
            main.duration = 0.08f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSize3D = false;
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.46f);
            main.gravityModifier = 0f;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.12f;
            renderer.lengthScale = 1.6f;
            var size = system.sizeOverLifetime;
            size.enabled = false;
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 24f;
            shape.radius = 0.04f;
            shape.scale = Vector3.one;
            SetBurst(system, 12);
        }

        private static void ConfigureStars(ParticleSystem system, ParticleSystemRenderer renderer,
            Material star, short count, float riseSpeed, bool delayed)
        {
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            UseBillboardMaterial(renderer, star);
            var main = system.main;
            main.duration = 0.1f;
            main.startDelay = delayed ? 0.16f : 0f;
            main.startLifetime = count == 1 ? 0.68f : new ParticleSystem.MinMaxCurve(0.60f, 0.95f);
            main.startSpeed = 0f;
            main.startSize3D = false;
            main.startSize = count == 1 ? 2.05f : new ParticleSystem.MinMaxCurve(0.38f, 0.70f);
            main.startRotation3D = false;
            main.startRotation = count == 1 ? 0f : new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
            main.gravityModifier = 0f;
            var shape = system.shape;
            shape.enabled = count > 1;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = delayed ? 0.64f : 0.94f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            var inherit = system.inheritVelocity;
            inherit.enabled = false;
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = 0f;
            velocity.z = 0f;
            velocity.y = count == 1 ? 0.6f : riseSpeed;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = false;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.7f), new Keyframe(0.22f, 1f), new Keyframe(1f, 0.5f)));
            SetBurst(system, count);
        }

        private static void ConfigureIceRing(ParticleSystem system, ParticleSystemRenderer renderer,
            Material ring, bool outer, float period)
        {
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.sortingOrder = outer ? 0 : 1;
            UseBillboardMaterial(renderer, ring);
            var main = system.main;
            main.startDelay = 0f;
            main.startLifetime = period;
            main.startSpeed = 0f;
            main.startSize3D = false;
            main.startSize = outer ? 2.42f : 1.94f;
            main.startRotation3D = true;
            main.startRotationX = Mathf.PI * 0.5f;
            main.startRotationY = 0f;
            main.startRotationZ = 0f;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = false;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.83f, 1f, 1f));
            var color = system.colorOverLifetime;
            var pulse = new Gradient();
            pulse.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(1f, 0.45f), new GradientAlphaKey(0.92f, 1f) });
            color.color = pulse;
            SetBurst(system, 1);
        }

        private static void UseBillboardMaterial(ParticleSystemRenderer renderer, Material material)
        {
            renderer.sharedMaterials = new[] { material };
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal,
                ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
            });
        }

        private static void SetBurst(ParticleSystem system, short count)
        {
            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
        }

        private static Color ReadColor(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out var color))
                throw new ArgumentException($"Invalid FX color: {hex}.", nameof(hex));
            return color;
        }

        private static void Fade(ParticleSystem system, params GradientColorKey[] colors)
        {
            var module = system.colorOverLifetime;
            module.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(colors.Length == 0
                    ? new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }
                    : colors,
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.42f), new GradientAlphaKey(0f, 1f) });
            module.color = fade;
        }

        internal static float EndTime(ParticleSystem.MainModule main)
        {
            // The selected sources use constants or ranges for delay and lifetime.
            float Max(ParticleSystem.MinMaxCurve curve) => curve.mode switch
            {
                ParticleSystemCurveMode.Constant => curve.constant,
                ParticleSystemCurveMode.TwoConstants => Mathf.Max(curve.constantMin, curve.constantMax),
                _ => throw new InvalidOperationException("FX timing needs a constant or a constant range."),
            };

            return main.duration + Max(main.startDelay) + Max(main.startLifetime);
        }

        private static Material ForUrp(Material source, Shader shader, Dictionary<Material, Material> materials)
        {
            if (source == null)
                throw new InvalidOperationException("An enabled FX renderer has a missing material.");
            if (materials.TryGetValue(source, out var existing))
                return existing;

            string sourcePath = AssetDatabase.GetAssetPath(source);
            bool quickEffects = sourcePath.StartsWith(QfxMaterials, StringComparison.Ordinal);
            string name = $"M_FX_{(quickEffects ? "QFX" : "CFXR")}_{source.name}";
            string path = $"{Folder}/Materials/{name}.mat";
            var converted = quickEffects ? new Material(shader) : new Material(source);
            converted.name = name;
            if (quickEffects)
            {
                // QFX stores its textures against the Built-in particle shader.
                string textureProperty = source.HasProperty("_BaseMap") && source.GetTexture("_BaseMap") != null
                    ? "_BaseMap"
                    : "_MainTex";
                var baseMap = source.GetTexture(textureProperty);
                if (baseMap == null)
                    throw new InvalidOperationException($"Missing particle texture on {source.name}.");
                converted.SetTexture("_BaseMap", baseMap);
                converted.SetTextureScale("_BaseMap", source.GetTextureScale(textureProperty));
                converted.SetTextureOffset("_BaseMap", source.GetTextureOffset(textureProperty));
                converted.SetFloat("_Surface", 1f);
                converted.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                converted.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                converted.SetFloat("_ZWrite", 0f);
                converted.SetFloat("_Cull", (float)CullMode.Off);
                converted.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else
            {
                // Preserve CFXR's mesh/texture masks, including its single-channel star.
                // Alpha blending gives the colored silhouette contrast against the bright terrain.
                if (converted.HasProperty("_BlendingType"))
                    converted.SetFloat("_BlendingType", 0f);
                converted.EnableKeyword("_ALPHABLEND_ON");
                converted.DisableKeyword("_CFXR_ADDITIVE");
                converted.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                converted.DisableKeyword("_ALPHAMODULATE_ON");
                converted.DisableKeyword("_FADING_ON");
                converted.DisableKeyword("_CFXR_DITHERED_SHADOWS_ON");
                converted.SetFloat("_UseSP", 0f);
                converted.SetFloat("_HdrMultiply", 0f);
                converted.SetShaderPassEnabled("ShadowCaster", false);
            }
            converted.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            converted.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            converted.SetOverrideTag("RenderType", "Transparent");
            converted.renderQueue = (int)RenderQueue.Transparent;

            var asset = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(converted, path);
                asset = converted;
            }
            else
            {
                EditorUtility.CopySerializedIfDifferent(converted, asset);
                UnityEngine.Object.DestroyImmediate(converted);
                AssetDatabase.SaveAssetIfDirty(asset);
            }

            materials.Add(source, asset);
            return asset;
        }

        private static void SaveCatalog(List<FxEntry> entries)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FxCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<FxCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            using var serialized = new SerializedObject(catalog);
            var array = serialized.FindProperty("entries");
            array.arraySize = entries.Count;
            for (int index = 0; index < entries.Count; index++)
            {
                var entry = entries[index];
                var item = array.GetArrayElementAtIndex(index);
                item.FindPropertyRelative("Id").stringValue = entry.Id;
                item.FindPropertyRelative("Prefab").objectReferenceValue = entry.Prefab;
                item.FindPropertyRelative("Volume").floatValue = entry.Volume;
                item.FindPropertyRelative("Loop").boolValue = entry.Loop;
                var clips = item.FindPropertyRelative("Clips");
                clips.arraySize = entry.Clips.Length;
                for (int clip = 0; clip < entry.Clips.Length; clip++)
                    clips.GetArrayElementAtIndex(clip).objectReferenceValue = entry.Clips[clip];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Missing {typeof(T).Name}: {path}.");
    }
}
