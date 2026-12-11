using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DaoTriThuc.EditorTools.Beauty
{
    public static class BeautyCapture
    {
        // Peak frames from the T-111 contact sheet, in seconds.
        private static readonly IReadOnlyDictionary<string, float> FxFrames = new Dictionary<string, float>(StringComparer.Ordinal)
        {
            ["FX-MUZZLE-ARROW"] = 0.05f,
            ["FX-HIT-ARROW"] = 0.10f,
            ["FX-MUZZLE-CANNON"] = 0.05f,
            ["FX-EXPLODE"] = 0.40f,
            ["FX-HIT-FROST"] = 0.15f,
            ["FX-SLOW"] = 0.70f,
            ["FX-MONSTER-DIE"] = 0.25f,
            ["FX-PORTAL-SPAWN"] = 0.20f,
            ["FX-STAR"] = 0.15f
        };

        public static void Run()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Beauty requires a graphics device. Remove -nographics.");

            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-beautyOut");
            if (index < 0 || index + 1 == args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
                throw new ArgumentException("Expected -beautyOut <directory>.");

            string output = Path.GetFullPath(args[index + 1]);
            Directory.CreateDirectory(output);
            int variantIndex = Array.IndexOf(args, "-beautyVariant");
            string variant = variantIndex < 0 ? "g1" : args.ElementAtOrDefault(variantIndex + 1);
            var (path, build, shotNames) = variant?.ToLowerInvariant() switch
            {
                "g1" => (BeautySceneBuilder.ScenePath, (Action)BeautySceneBuilder.BuildAll, new[] { "island", "battle" }),
                "v2" => (BeautySceneBuilder.V2ScenePath, (Action)BeautySceneBuilder.BuildV2, new[] { "v2" }),
                BeautySceneBuilder.IslandV2Shot => (BeautySceneBuilder.IslandV2ScenePath,
                    (Action)BeautySceneBuilder.BuildIslandV2, new[] { BeautySceneBuilder.IslandV2Shot }),
                _ => throw new ArgumentException("Expected -beautyVariant g1, v2 or island-v2.")
            };
            build();
            bool v2 = path == BeautySceneBuilder.V2ScenePath;
            bool g1 = path == BeautySceneBuilder.ScenePath;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects().ToDictionary(obj => obj.name);
            var shots = shotNames.Select(name => roots[name]).ToArray();
            var originallyActive = shots.Select(shot => shot.activeSelf).ToArray();
            var sun = roots["Sun"].GetComponent<Light>();
            var volume = roots["Beauty Post"].GetComponent<Volume>();
            var lowMesh = g1 ? BeautySceneBuilder.Load<Mesh>("Assets/_Project/Settings/PerfIslandLowMesh.asset") : null;
            var terrain = roots["Island Set"].transform.Find("PF_Env_IslandBase").GetComponentInChildren<LODGroup>();
            var terrainFilters = terrain.GetLODs().Select(lod => lod.renderers.Single().GetComponent<MeshFilter>()).ToArray();
            var lowFilter = terrainFilters[1];
            var originalMesh = lowFilter.sharedMesh;
            int originalQuality = QualitySettings.GetQualityLevel();
            bool originalAsyncCompilation = ShaderUtil.allowAsyncCompilation;
            var layout = new BeautyLayout();
            var groups = roots.Values.SelectMany(root => root.GetComponentsInChildren<LODGroup>(true)).ToArray();
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                CaptureQuality("High", BeautySceneBuilder.HighPost, LightShadows.Soft, 1920, 1080, 0);
                if (g1)
                    lowFilter.sharedMesh = lowMesh;
                CaptureQuality("Low", BeautySceneBuilder.LowPost, LightShadows.Hard, 1280, 720, 1);
            }
            finally
            {
                lowFilter.sharedMesh = originalMesh;
                ShaderUtil.allowAsyncCompilation = originalAsyncCompilation;
                foreach (var group in groups)
                    group.ForceLOD(-1);
                QualitySettings.SetQualityLevel(originalQuality, true);
                volume.sharedProfile = BeautySceneBuilder.Load<VolumeProfile>(BeautySceneBuilder.HighPost);
                sun.shadows = LightShadows.Soft;
                for (int i = 0; i < shots.Length; i++)
                    shots[i].SetActive(originallyActive[i]);
            }
            Debug.Log($"Beauty capture complete: {output}");

            void CaptureQuality(string quality, string profile, LightShadows shadows, int width, int height, int lod)
            {
                int level = Array.IndexOf(QualitySettings.names, quality);
                if (level < 0)
                    throw new InvalidOperationException($"Missing quality preset {quality}.");
                QualitySettings.SetQualityLevel(level, true);
                if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
                    throw new InvalidOperationException($"Beauty requires URP at quality {quality}.");
                volume.sharedProfile = BeautySceneBuilder.Load<VolumeProfile>(profile);
                sun.shadows = shadows;

                foreach (var shot in shots)
                {
                    foreach (var candidate in shots)
                        candidate.SetActive(candidate == shot);
                    foreach (var group in groups.Where(group => group.gameObject.activeInHierarchy))
                        group.ForceLOD(Mathf.Min(lod, group.lodCount - 1));
                    var camera = shot.GetComponentInChildren<Camera>();
                    string file = $"{shot.name}-{quality.ToLowerInvariant()}-{width}x{height}.png";
                    var filter = terrainFilters[lod];
                    var source = filter.sharedMesh;
                    Mesh cutaway = null;
                    try
                    {
                        if (shot.name == "battle")
                            filter.sharedMesh = cutaway = CutBattleForeground(filter, layout);
                        if (shot.name != BeautySceneBuilder.IslandV2Shot)
                            SimulateEffects(shot);
                        SavePng(camera, Path.Combine(output, file), width, height);
                        if (v2)
                        {
                            var overview = shot.transform.Find("Overview Camera").GetComponent<Camera>();
                            SavePng(overview, Path.Combine(output, $"v2-overview-{quality.ToLowerInvariant()}-{width}x{height}.png"),
                                width, height);
                        }
                        else if (shot.name == BeautySceneBuilder.IslandV2Shot)
                        {
                            var close = shot.transform.Find(BeautySceneBuilder.IslandV2CloseCamera).GetComponent<Camera>();
                            string closeFile = $"{BeautySceneBuilder.IslandV2CloseShot}-{quality.ToLowerInvariant()}-{width}x{height}.png";
                            SavePng(close, Path.Combine(output, closeFile), width, height);
                        }
                    }
                    finally
                    {
                        if (cutaway != null)
                        {
                            filter.sharedMesh = source;
                            Object.DestroyImmediate(cutaway);
                        }
                    }
                }
            }
        }

        internal static void SimulateEffects(GameObject shot)
        {
            foreach (Transform effect in shot.transform.Find("Effects"))
            {
                float time = FxFrames[effect.name];
                foreach (var system in effect.GetComponentsInChildren<ParticleSystem>())
                {
                    if (system.GetComponent<ParticleSystemRenderer>().enabled)
                        system.Simulate(time, withChildren: false, restart: true, fixedTimeStep: true);
                }
            }
        }

        internal static Mesh CutBattleForeground(MeshFilter filter, BeautyLayout layout)
        {
            // Walls and coast share a mesh. Keep the cliff and grass and cut the south
            // and east masonry above the playable plane from a temporary render mesh.
            float east = layout.Columns * layout.CellSize;
            float north = layout.Rows * layout.CellSize;
            var source = filter.sharedMesh;
            var vertices = source.vertices.Select(filter.transform.TransformPoint).ToArray();
            var result = Object.Instantiate(source);
            try
            {
                for (int submesh = 0; submesh < source.subMeshCount; submesh++)
                {
                    var indices = source.GetTriangles(submesh);
                    var visible = new List<int>(indices.Length);
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        var a = vertices[indices[i]];
                        var b = vertices[indices[i + 1]];
                        var c = vertices[indices[i + 2]];
                        var center = (a + b + c) / 3f;
                        bool aboveGround = Mathf.Min(a.y, b.y, c.y) >= -0.001f && center.y > 0.001f;
                        bool south = center.z < 0.2f || (center.z < 0.7f && center.x < 0.7f);
                        bool nearEast = center.x > east - 0.2f ||
                            (center.x > east - 0.7f && (center.z < 0.7f || center.z > north - 0.7f));
                        if (aboveGround && (south || nearEast))
                            continue;
                        visible.Add(indices[i]);
                        visible.Add(indices[i + 1]);
                        visible.Add(indices[i + 2]);
                    }
                    result.SetTriangles(visible, submesh, calculateBounds: false);
                }
                return result;
            }
            catch
            {
                Object.DestroyImmediate(result);
                throw;
            }
        }

        private static void SavePng(Camera camera, string file, int width, int height)
        {
            var previousActive = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                image.Apply(false);
                var png = image.EncodeToPNG();
                if (png == null || png.Length == 0)
                    throw new IOException($"Could not encode {file}.");
                File.WriteAllBytes(file, png);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                Object.DestroyImmediate(image);
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
