using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DaoTriThuc.EditorTools.Art
{
    public static class ArtCheckCapture
    {
        private sealed class ModelShot
        {
            public string Path { get; }
            public GameObject Instance { get; }
            public Bounds Bounds { get; }
            public long Triangles { get; }
            public long Vertices { get; }
            public int RendererCount { get; }
            public string[] MaterialNames { get; }
            public bool HasLodGroup { get; }
            public string FileStem { get; }

            public ModelShot(string path, int index, Transform parent)
            {
                Path = path;
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null)
                    throw new InvalidOperationException($"Could not load FBX: {path}");

                Instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
                var renderers = Instance.GetComponentsInChildren<Renderer>(true);
                Bounds = ArtModelMetrics.CombinedBounds(renderers)
                    ?? throw new InvalidOperationException($"No renderers in {path}.");
                RendererCount = renderers.Length;
                HasLodGroup = Instance.GetComponentInChildren<LODGroup>(true) != null;
                var materials = renderers.SelectMany(renderer => renderer.sharedMaterials)
                    .Where(material => material != null).Distinct();
                MaterialNames = materials.Select(material => material.name).OrderBy(name => name, StringComparer.Ordinal).ToArray();

                foreach (Renderer renderer in renderers)
                {
                    Mesh mesh = null;
                    if (renderer is SkinnedMeshRenderer skinned)
                        mesh = skinned.sharedMesh;
                    else if (renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter))
                        mesh = filter.sharedMesh;

                    if (mesh != null)
                    {
                        Triangles += ArtModelMetrics.CountTriangles(mesh);
                        Vertices += mesh.vertexCount;
                    }
                }

                string number = (index + 1).ToString("D4", CultureInfo.InvariantCulture);
                FileStem = $"models/{number}-{System.IO.Path.GetFileNameWithoutExtension(path)}";
            }
        }

        public static void Run()
        {
            int exitCode = 0;
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                string folder = ReadArgument(args, "-artFolder", ArtImportRules.ModelFolder).Replace('\\', '/').TrimEnd('/');
                string defaultOutput = Path.Combine(Application.dataPath, "..", "..", "TestResults", "artcheck");
                string output = Path.GetFullPath(ReadArgument(args, "-out", defaultOutput));
                Capture(folder, output);
                Debug.Log($"ArtCheck capture complete: {output}");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exitCode = 1;
                if (!Application.isBatchMode)
                    throw;
            }

            if (Application.isBatchMode)
                EditorApplication.Exit(exitCode);
        }

        private static string ReadArgument(string[] args, string name, string defaultValue)
        {
            int index = Array.IndexOf(args, name);
            if (index < 0)
                return defaultValue;
            if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]) || args[index + 1].StartsWith("-", StringComparison.Ordinal))
                throw new ArgumentException($"Missing value for {name}.");
            return args[index + 1];
        }

        private static void Capture(string folder, string output)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("ArtCheck requires a graphics device. Remove -nographics.");
            if (!folder.StartsWith("Assets/", StringComparison.Ordinal) || !AssetDatabase.IsValidFolder(folder))
                throw new ArgumentException($"Expected a Unity asset folder under Assets/: {folder}");

            var paths = AssetDatabase.FindAssets("t:GameObject", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)
                    && path.StartsWith(folder + "/", StringComparison.Ordinal))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(path => path, StringComparer.Ordinal).ToArray();

            var scene = EditorSceneManager.OpenScene(ArtCheckSceneBuilder.ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects().ToDictionary(obj => obj.name);
            var camera = roots[ArtCheckSceneBuilder.CameraName].GetComponent<Camera>();
            var grid = roots[ArtCheckSceneBuilder.GridName].GetComponent<MeshRenderer>();
            var sea = roots[ArtCheckSceneBuilder.SeaName].transform;
            var staging = new GameObject("ArtCheck Capture Models");
            var models = paths.Select((path, index) => new ModelShot(path, index, staging.transform)).ToArray();

            // The project pipeline currently has one cascade and soft shadows disabled.
            // Apply the ArtCheck preset to a temporary quality override for the batch process.
            var originalOverride = QualitySettings.renderPipeline;
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset sourcePipeline))
                throw new InvalidOperationException("ArtCheck requires the Universal Render Pipeline.");
            var capturePipeline = UnityEngine.Object.Instantiate(sourcePipeline);
            try
            {
                using (var settings = new SerializedObject(capturePipeline))
                {
                    settings.FindProperty("m_SoftShadowsSupported").boolValue = true;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
                capturePipeline.shadowCascadeCount = 2;
                capturePipeline.shadowDistance = 50f;
                QualitySettings.renderPipeline = capturePipeline;

                Directory.CreateDirectory(output);
                Directory.CreateDirectory(Path.Combine(output, "models"));
                Bounds bounds = Arrange(models);
                SetStage(grid, sea, bounds);
                ArtCheckSceneBuilder.Frame(camera, bounds, 45f);

                var before = ReadRenderStats();
                SaveImage(camera, output, "overview", 1920, 1080);
                var after = ReadRenderStats();
                bool hasFrameStats = before == (0, 0) && after.batches > 0 && after.setPassCalls > 0;
                SaveImage(camera, output, "overview", 1280, 720);

                foreach (var model in models)
                    model.Instance.SetActive(false);
                foreach (var model in models)
                {
                    model.Instance.SetActive(true);
                    model.Instance.transform.position = GroundedPosition(model.Bounds, 0f, 0f);
                    Bounds soloBounds = new Bounds(model.Bounds.center + model.Instance.transform.position, model.Bounds.size);
                    SetStage(grid, sea, soloBounds);
                    // The source convention is +Z forward, so shoot from +Z for a front three-quarter view.
                    ArtCheckSceneBuilder.Frame(camera, soloBounds, 225f);
                    SaveImage(camera, output, model.FileStem, 1920, 1080);
                    SaveImage(camera, output, model.FileStem, 1280, 720);
                    model.Instance.SetActive(false);
                }

                var report = new
                {
                    artFolder = folder,
                    geometryScope = "All mesh renderers in each FBX instance, including all LOD levels; excludes ArtCheck stage.",
                    models = models.Select(model => new
                    {
                        path = model.Path,
                        triangles = model.Triangles,
                        vertices = model.Vertices,
                        rendererCount = model.RendererCount,
                        materialCount = model.MaterialNames.Length,
                        materialNames = model.MaterialNames,
                        boundsMeters = new { x = model.Bounds.size.x, y = model.Bounds.size.y, z = model.Bounds.size.z },
                        hasLODGroup = model.HasLodGroup,
                        images = new[] { ImageName(model.FileStem, 1920, 1080), ImageName(model.FileStem, 1280, 720) }
                    }),
                    totalTriangles = models.Sum(model => model.Triangles),
                    overview = new
                    {
                        images = new[] { ImageName("overview", 1920, 1080), ImageName("overview", 1280, 720) },
                        setPassCalls = hasFrameStats ? (int?)after.setPassCalls : null,
                        batches = hasFrameStats ? (int?)after.batches : null,
                        statsSource = hasFrameStats ? "UnityStats (1920x1080 overview)" : null,
                        statsUnavailableReason = hasFrameStats ? null
                            : "UnityStats did not report fresh, isolated Editor frame counters for the batch RenderTexture."
                    }
                };
                File.WriteAllText(Path.Combine(output, "stats.json"),
                    JsonConvert.SerializeObject(report, Formatting.Indented), new UTF8Encoding(false));
            }
            finally
            {
                QualitySettings.renderPipeline = originalOverride;
                UnityEngine.Object.DestroyImmediate(capturePipeline);
            }
        }

        private static Bounds Arrange(ModelShot[] models)
        {
            if (models.Length == 0)
                return new Bounds(Vector3.zero, new Vector3(12f, 0f, 12f));

            const float gap = ArtCheckSceneBuilder.CellSize;
            int columns = Mathf.CeilToInt(Mathf.Sqrt(models.Length));
            float stepX = models.Max(model => model.Bounds.size.x) + gap;
            float stepZ = models.Max(model => model.Bounds.size.z) + gap;
            var combined = new Bounds();
            for (int index = 0; index < models.Length; index++)
            {
                var model = models[index];
                var offset = GroundedPosition(model.Bounds, index % columns * stepX, index / columns * stepZ);
                model.Instance.transform.position = offset;
                var positioned = new Bounds(model.Bounds.center + offset, model.Bounds.size);
                if (index == 0)
                    combined = positioned;
                else
                    combined.Encapsulate(positioned);
            }
            return combined;
        }

        private static Vector3 GroundedPosition(Bounds bounds, float x, float z) =>
            new Vector3(x - bounds.center.x, -bounds.min.y, z - bounds.center.z);

        private static void SetStage(MeshRenderer grid, Transform sea, Bounds bounds)
        {
            const float cell = ArtCheckSceneBuilder.CellSize;
            var size = new Vector2(
                Mathf.Ceil(bounds.size.x / cell) * cell + 2f * cell,
                Mathf.Ceil(bounds.size.z / cell) * cell + 2f * cell);
            var center = new Vector3(bounds.center.x, -0.01f, bounds.center.z);
            ArtCheckSceneBuilder.SetPlaneSize(grid.transform, center, size);
            var properties = new MaterialPropertyBlock();
            properties.SetVector("_BaseMap_ST", new Vector4(size.x / (2f * cell), size.y / (2f * cell), 0f, 0f));
            grid.SetPropertyBlock(properties);

            center.y = -0.1f;
            float seaWidth = Mathf.Max(500f, (bounds.size.magnitude + 1f) * 12f);
            ArtCheckSceneBuilder.SetPlaneSize(sea, center, Vector2.one * seaWidth);
        }

        private static (int batches, int setPassCalls) ReadRenderStats() => (UnityStats.batches, UnityStats.setPassCalls);

        private static string ImageName(string stem, int width, int height) => $"{stem}-{width}x{height}.png";

        private static void SaveImage(Camera camera, string output, string stem, int width, int height)
        {
            var previousActive = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.aspect = width / (float)height;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                image.Apply(false);
                byte[] png = image.EncodeToPNG();
                if (png == null || png.Length == 0)
                    throw new IOException($"PNG encoding failed for {stem}.");
                File.WriteAllBytes(Path.Combine(output, ImageName(stem, width, height)), png);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                camera.ResetAspect();
                RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(image);
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
