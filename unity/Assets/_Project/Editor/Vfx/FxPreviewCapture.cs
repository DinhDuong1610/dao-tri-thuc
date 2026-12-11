using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DaoTriThuc.Presentation.Fx;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DaoTriThuc.EditorTools.Vfx
{
    public static class FxPreviewCapture
    {
        private const string PerfFolder = "Assets/_Project/Sandbox/Perf/";
        private const int Size = 512;
        private const int SampleRate = 20;
        private const float FollowUp = 0.30f;
        private const float FrameWidth = 4.4f;
        private const int ColorThreshold = 24;
        // Grass just off the standard lane, with the stone road in the same crop.
        private static readonly Vector3 Ground = new Vector3(9f, 0f, 8.35f);

        public static void Run()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("FX capture requires a graphics device.");

            var args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-vfxOut");
            if (option < 0 || option + 1 >= args.Length)
                throw new ArgumentException("Supply -vfxOut <directory>.");
            string output = Path.GetFullPath(args[option + 1]);
            Directory.CreateDirectory(output);

            FxCatalogBuilder.BuildAll();
            var catalog = AssetDatabase.LoadAssetAtPath<FxCatalog>(FxCatalogBuilder.CatalogPath);
            var scene = EditorSceneManager.OpenScene(PerfFolder + "PerfIsland.unity", OpenSceneMode.Single);
            var camera = PrepareScene(scene);
            var target = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            bool previousAsyncCompilation = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                camera.targetTexture = target;
                var background = Render(camera, image);
                var frames = new List<string> { "Id\tPhase\tSeconds\tParticles\tChangedPixels\tSpanMeters\tClipped" };
                foreach (var effect in FxCatalogBuilder.Effects)
                {
                    if (!catalog.TryGet(effect.Id, out var entry))
                        throw new InvalidOperationException($"Catalog is missing {effect.Id}.");
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(entry.Prefab, scene);
                    try
                    {
                        Capture(effect, instance, camera, image, background, output, frames);
                    }
                    finally
                    {
                        try
                        {
                            LogMaterialSupport(effect.Id, instance);
                        }
                        finally
                        {
                            UnityEngine.Object.DestroyImmediate(instance);
                        }
                    }
                }
                File.WriteAllLines(Path.Combine(output, "frames.tsv"), frames);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = previousAsyncCompilation;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(image);
            }
            Debug.Log("FX preview capture complete");
        }

        private static Camera PrepareScene(UnityEngine.SceneManagement.Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var objects = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var island = objects.Single(obj => obj.name == "PF_Env_IslandBase");
            var road = objects.Single(obj => obj.name == "PF_Env_Path_Standard");
            foreach (var renderer in roots.SelectMany(root => root.GetComponentsInChildren<Renderer>()))
            {
                if (!renderer.transform.IsChildOf(island) && !renderer.transform.IsChildOf(road))
                    renderer.enabled = false;
            }
            island.GetComponentInChildren<LODGroup>().ForceLOD(0);

            var volume = objects.Single(obj => obj.name == "Perf Global Volume").GetComponent<Volume>();
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PerfFolder + "PerfPostHigh.asset");
            if (volume.sharedProfile == null)
                throw new InvalidOperationException("Missing PerfPostHigh profile.");

            var camera = objects.Single(obj => obj.name == "Perf Camera").GetComponent<Camera>();
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.None;
            camera.allowHDR = true;
            camera.orthographic = true;
            camera.orthographicSize = FrameWidth * 0.5f;
            camera.aspect = 1f;
            var rotation = Quaternion.Euler(52f, 315f, 0f);
            camera.transform.SetPositionAndRotation(Ground + Vector3.up * 0.55f - rotation * Vector3.forward * 10f, rotation);
            return camera;
        }

        private static void Capture(FxCatalogBuilder.Effect effect, GameObject instance, Camera camera,
            Texture2D image, Color32[] background, string output, List<string> frames)
        {
            float height = effect.Id switch
            {
                "FX-SLOW" => 0.15f,
                "FX-REWARD" or "FX-BUILD-DONE" or "FX-PORTAL-SPAWN" => 0.22f,
                _ => 0.85f,
            };
            instance.transform.position = Ground + Vector3.up * height;
            var systems = instance.GetComponentsInChildren<ParticleSystem>()
                .Where(system => system.GetComponent<ParticleSystemRenderer>().enabled).ToArray();

            float end = effect.Loop ? effect.Seconds : systems.Max(system =>
            {
                var main = system.main;
                return FxCatalogBuilder.EndTime(main) / main.simulationSpeed;
            });
            int samples = Mathf.CeilToInt(end * SampleRate);
            float peakTime = 0f;
            int peakCoverage = 0;
            for (int i = 1; i <= samples; i++)
            {
                float time = Mathf.Min((float)i / SampleRate, end);
                if (Simulate(systems, time) == 0)
                    continue;
                var coverage = Measure(Render(camera, image), background);
                if (coverage.Pixels <= peakCoverage)
                    continue;
                peakCoverage = coverage.Pixels;
                peakTime = time;
            }
            if (peakCoverage == 0)
                throw new InvalidOperationException($"No visible pixels for {effect.Id}.");

            SaveFrame("Peak", peakTime);
            SaveFrame("Later", peakTime + FollowUp);

            void SaveFrame(string phase, float time)
            {
                int particles = Simulate(systems, time);
                var coverage = Measure(Render(camera, image), background);
                string suffix = phase == "Peak" ? "" : "-later";
                File.WriteAllBytes(Path.Combine(output, effect.Id + suffix + ".png"), image.EncodeToPNG());
                frames.Add(FormattableString.Invariant(
                    $"{effect.Id}\t{phase}\t{time:0.00}\t{particles}\t{coverage.Pixels}\t{coverage.Span:0.00}\t{coverage.Clipped}"));

                float minimumSpan = effect.Id.StartsWith("FX-MUZZLE-", StringComparison.Ordinal) ? 0.8f : 2f;
                if (phase == "Peak" && (coverage.Span < minimumSpan || coverage.Clipped))
                    Debug.LogWarning($"FX coverage {effect.Id}: {coverage.Span:F2} m, minimum {minimumSpan:F2} m, clipped={coverage.Clipped}");
            }
        }

        private static int Simulate(ParticleSystem[] systems, float time)
        {
            int particles = 0;
            foreach (var system in systems)
            {
                system.Simulate(time, withChildren: false, restart: true, fixedTimeStep: true);
                particles += system.particleCount;
            }
            return particles;
        }

        private static Color32[] Render(Camera camera, Texture2D image)
        {
            camera.Render();
            RenderTexture.active = camera.targetTexture;
            image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            image.Apply();
            return image.GetPixels32();
        }

        private static (int Pixels, float Span, bool Clipped) Measure(Color32[] pixels, Color32[] background)
        {
            int count = 0, left = Size, bottom = Size, right = -1, top = -1;
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                var b = background[i];
                if (Math.Abs(p.r - b.r) < ColorThreshold && Math.Abs(p.g - b.g) < ColorThreshold &&
                    Math.Abs(p.b - b.b) < ColorThreshold)
                    continue;

                int x = i % Size, y = i / Size;
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                bottom = Math.Min(bottom, y);
                top = Math.Max(top, y);
                count++;
            }
            float span = count == 0 ? 0f : Math.Max(right - left + 1, top - bottom + 1) * FrameWidth / Size;
            return (count, span, left == 0 || bottom == 0 || right == Size - 1 || top == Size - 1);
        }

        private static void LogMaterialSupport(string id, GameObject instance)
        {
            var materials = instance.GetComponentsInChildren<Renderer>()
                .Where(renderer => renderer.enabled)
                .SelectMany(renderer => renderer.sharedMaterials)
                .Where(material => material != null)
                .Distinct();
            var failures = new List<string>();
            foreach (var material in materials)
            {
                var shader = material.shader;
                bool supported = shader != null && shader.isSupported && shader.name != "Hidden/InternalErrorShader";
                var errors = shader == null ? Array.Empty<ShaderMessage>() : ShaderUtil.GetShaderMessages(shader)
                    .Where(message => message.severity == ShaderCompilerMessageSeverity.Error).ToArray();
                Debug.Log($"FX shader {id}: material={material.name}, shader={shader?.name}, " +
                    $"isSupported={shader != null && shader.isSupported}, compilerErrors={errors.Length}");
                if (!supported || errors.Length != 0)
                    failures.Add($"{material.name}: " + string.Join(" | ", errors.Select(message => message.message)));
            }
            if (failures.Count != 0)
                throw new InvalidOperationException($"Unsupported FX shader for {id}. " + string.Join("; ", failures));
        }
    }
}
