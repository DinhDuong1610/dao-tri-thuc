using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using DaoTriThuc.EditorTools.Art;
using DaoTriThuc.Presentation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[assembly: InternalsVisibleTo("DaoTriThuc.Tests.EditMode")]

namespace DaoTriThuc.EditorTools.Portrait
{
    public static class PortraitCapture
    {
        public const int Size = 256;
        private const int Samples = 8;
        private const string PrefabFolder = "Assets/_Project/Art/Prefabs";
        private const string SpriteFolder = "Assets/_Project/UI/Sprites";
        private const string StylePath = "Assets/_Project/UI/USS/components.uss";
        private const string StyleStart = "/* T-116 portrait classes: begin */";
        private const string StyleEnd = "/* T-116 portrait classes: end */";

        private enum Framing { Robot, Monster, Tower, Avatar, Building }

        private sealed class Shot
        {
            public readonly string Prefab;
            public readonly string Path;
            public readonly string CssClass;
            public readonly Framing Frame;
            public readonly string Pose;

            public Shot(string prefab, Framing frame, string outputName = null, string pose = "Idle")
            {
                string folder = frame == Framing.Building ? BuildingModels.Folder("PF_" + prefab)
                    : frame == Framing.Tower ? "Turrets" : "Characters";
                Prefab = $"{PrefabFolder}/{folder}/PF_{prefab}.prefab";
                Pose = pose;
                Frame = frame;
                Path = frame == Framing.Avatar
                    ? $"{SpriteFolder}/Avatars/AV_{outputName}.png"
                    : $"{SpriteFolder}/Portraits/PT_{outputName ?? prefab}.png";
                CssClass = System.IO.Path.GetFileNameWithoutExtension(Path).ToLowerInvariant().Replace('_', '-');
            }
        }

        private static readonly Shot[] _shots = BuildShots();
        public static IEnumerable<string> OutputPaths => _shots.Select(shot => shot.Path);

        private static Shot[] BuildShots()
        {
            var shots = new List<Shot>();
            string[] roles = { "Archer", "Cannon", "Frost" };
            foreach (string role in roles)
                for (int level = 1; level <= 3; level++)
                    shots.Add(new Shot($"Robot_{role}_Lv{level}", Framing.Robot));

            shots.Add(new Shot("Robot_Guard", Framing.Robot, "Robot_Guard_Lv1"));

            foreach (string type in new[] { "Bolt", "Cannon", "Frost" })
                for (int level = 1; level <= 3; level++)
                    shots.Add(new Shot($"Turret_{type}_Lv{level}", Framing.Tower, $"Tower_{type}_Lv{level}"));

            foreach (string type in new[] { "Normal", "Fast", "Tank", "Breaker", "Boss" })
                shots.Add(new Shot($"Monster_{type}", Framing.Monster));
            shots.Add(new Shot("Monster_Flyer", Framing.Monster, pose: "Idle_Fly"));

            foreach (string role in roles)
                shots.Add(new Shot($"Robot_{role}_Lv1", Framing.Avatar, $"Robot_{role}"));

            foreach (string type in BuildingModels.PortraitTypes)
                shots.Add(new Shot(BuildingModels.Name(type, 1).Substring(3), Framing.Building, "Building_" + type));

            return shots.ToArray();
        }

        [MenuItem("DaoTriThuc/Art/Capture Portraits")]
        public static void CaptureAll()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Portrait capture requires a graphics device. Remove -nographics.");

            string styles = File.ReadAllText(StylePath);
            int styleStart = styles.IndexOf(StyleStart, StringComparison.Ordinal);
            int styleEnd = styles.IndexOf(StyleEnd, StringComparison.Ordinal);
            if (styleStart < 0 || styleEnd <= styleStart)
                throw new InvalidOperationException($"Portrait class markers are missing in {StylePath}.");

            var source = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                "Assets/_Project/Settings/URP_High.asset");
            if (source == null)
                throw new InvalidOperationException("Missing URP_High asset.");

            var scene = EditorSceneManager.NewPreviewScene();
            var previousPipeline = QualitySettings.renderPipeline;
            int previousAntiAliasing = QualitySettings.antiAliasing;
            var pipeline = Object.Instantiate(source);
            pipeline.hideFlags = HideFlags.HideAndDontSave;
            // Anti-aliasing comes from supersampling; an MSAA pipeline also rewrites QualitySettings.antiAliasing.
            pipeline.msaaSampleCount = 1;
            pipeline.renderScale = 1f;
            pipeline.shadowDistance = 20f;
            pipeline.shadowCascadeCount = 1;

            try
            {
                QualitySettings.renderPipeline = pipeline;
                var camera = CreateCamera(scene);
                var images = _shots.Select(shot => Capture(scene, camera, shot)).ToArray();

                for (int i = 0; i < _shots.Length; i++)
                    SaveSprite(_shots[i].Path, images[i]);

                BindStyles(styles);
                Debug.Log($"Portrait capture complete ({_shots.Length} sprites).");
            }
            finally
            {
                QualitySettings.renderPipeline = previousPipeline;
                // Swapping pipelines writes the active quality level's MSAA; keep ProjectSettings unchanged.
                QualitySettings.antiAliasing = previousAntiAliasing;
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(pipeline);
            }
        }

        internal static Camera CreateCamera(Scene scene)
        {
            var camera = CreateObject(scene, "Portrait Camera").AddComponent<Camera>();
            camera.scene = scene;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
            camera.enabled = false;
            camera.fieldOfView = 20f;
            camera.aspect = 1f;
            camera.nearClipPlane = 0.02f;
            camera.farClipPlane = 50f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.useOcclusionCulling = false;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;

            Vector3 offset = Quaternion.AngleAxis(30f, Vector3.up) * Vector3.forward;
            offset = offset * Mathf.Cos(10f * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(10f * Mathf.Deg2Rad);
            camera.transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
            Quaternion view = camera.transform.rotation;
            AddLight(scene, "Warm Key", view * new Vector3(0.65f, -1.2f, 1f),
                new Color32(255, 232, 188, 255), 1.35f, LightShadows.Soft);
            AddLight(scene, "Cool Rim", view * new Vector3(-0.8f, -0.55f, -1f),
                new Color32(184, 212, 248, 255), 0.75f, LightShadows.None);
            AddLight(scene, "Cool Fill", view * new Vector3(-1f, -0.12f, 1f),
                new Color32(198, 196, 232, 255), 0.4f, LightShadows.None);
            return camera;
        }

        private static GameObject CreateObject(Scene scene, string name)
        {
            var gameObject = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(gameObject, scene);
            return gameObject;
        }

        private static void AddLight(Scene scene, string name, Vector3 direction, Color color, float intensity,
            LightShadows shadows)
        {
            var light = CreateObject(scene, name).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.LookRotation(direction);
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
        }

        private static Color32[] Capture(Scene scene, Camera camera, Shot shot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(shot.Prefab);
            if (prefab == null)
                throw new InvalidOperationException($"Missing portrait prefab: {shot.Prefab}");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            try
            {
                if (shot.Frame != Framing.Tower && shot.Frame != Framing.Building)
                    SampleIdle(instance, shot.Pose);
                foreach (var group in instance.GetComponentsInChildren<LODGroup>())
                    group.ForceLOD(0);

                FrameCamera(camera, instance, shot.Frame);
                return Render(camera, shot.Frame == Framing.Avatar, shot.Path);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static void SampleIdle(GameObject instance, string pose)
        {
            var animator = instance.GetComponentInChildren<Animator>();
            var runtime = animator != null ? animator.runtimeAnimatorController : null;
            var overrides = runtime as AnimatorOverrideController;
            var controller = (overrides != null ? overrides.runtimeAnimatorController : runtime) as AnimatorController;
            var idle = controller?.layers[0].stateMachine.states
                .FirstOrDefault(child => child.state.name == pose).state?.motion as AnimationClip;
            if (idle == null)
                throw new InvalidOperationException($"Missing {pose} clip on {instance.name}.");

            if (overrides != null)
            {
                var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                overrides.GetOverrides(clips);
                idle = clips.Find(pair => pair.Key == idle).Value ?? idle;
            }

            var model = animator.transform;
            var position = model.localPosition;
            var rotation = model.localRotation;
            var scale = model.localScale;
            animator.enabled = false;
            idle.SampleAnimation(animator.gameObject, Mathf.Min(idle.length, 8f / idle.frameRate));
            model.SetLocalPositionAndRotation(position, rotation);
            model.localScale = scale;
        }

        private static void FrameCamera(Camera camera, GameObject instance, Framing frame)
        {
            var rotation = camera.transform.rotation;
            var toView = Quaternion.Inverse(rotation);
            Vector3[] points = PosedVertices(instance);
            float cutoff = float.NegativeInfinity;
            if (frame == Framing.Robot || frame == Framing.Avatar)
            {
                string boneName = frame == Framing.Avatar ? "head" : "hips";
                var bone = instance.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == boneName);
                if (bone == null)
                    throw new InvalidOperationException($"Missing {boneName} bone on {instance.name}.");
                cutoff = bone.position.y;
            }

            var crop = points.Where(point => point.y >= cutoff).Select(point => toView * point).ToArray();
            if (crop.Length == 0)
                throw new InvalidOperationException($"Empty portrait frame for {instance.name}.");

            var bounds = new Bounds(crop[0], Vector3.zero);
            foreach (var point in crop)
                bounds.Encapsulate(point);

            Vector3 focus = bounds.center;
            float halfWidth = 0.44f;
            float halfHeightTop = 0.44f;
            float halfHeightBottom = 0.44f;
            if (frame == Framing.Robot)
            {
                focus.y += bounds.size.y * 0.07f;
                halfHeightBottom = 0.53f;
                halfHeightTop = 0.42f;
            }
            else if (frame == Framing.Avatar)
            {
                halfWidth = 0.35f;
                halfHeightTop = halfHeightBottom = 0.35f;
            }

            float tan = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float distance = 0f;
            foreach (var point in crop)
            {
                Vector3 delta = point - focus;
                float vertical = delta.y >= 0f ? halfHeightTop : halfHeightBottom;
                float fit = Mathf.Max(Mathf.Abs(delta.x) / halfWidth, Mathf.Abs(delta.y) / vertical);
                distance = Mathf.Max(distance, fit / (2f * tan) - delta.z);
            }

            camera.transform.position = rotation * (focus - Vector3.forward * distance);
        }

        private static Vector3[] PosedVertices(GameObject instance)
        {
            var vertices = new List<Vector3>();
            var mesh = new Mesh();
            try
            {
                var lowerLods = new HashSet<Renderer>();
                foreach (var group in instance.GetComponentsInChildren<LODGroup>())
                {
                    var lods = group.GetLODs();
                    // Moving parts can be shared by LOD0 and LOD1.
                    if (lods.Length > 1)
                        lowerLods.UnionWith(lods.Skip(1).SelectMany(lod => lod.renderers).Except(lods[0].renderers));
                }
                foreach (var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled || lowerLods.Contains(skin))
                        continue;
                    skin.BakeMesh(mesh);
                    vertices.AddRange(mesh.vertices.Select(skin.transform.TransformPoint));
                }
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!renderer.enabled || lowerLods.Contains(renderer))
                        continue;
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter != null && filter.sharedMesh != null)
                        vertices.AddRange(filter.sharedMesh.vertices.Select(filter.transform.TransformPoint));
                }
                return vertices.ToArray();
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        private static Color32[] Render(Camera camera, bool avatar, string path)
        {
            var descriptor = new RenderTextureDescriptor(Size, Size, RenderTextureFormat.ARGB32, 24)
            {
                msaaSamples = Samples
            };
            // Resolving an MSAA target after camera.Render() returns an empty image in batchmode,
            // so always use the supersampled path.
            bool multisampled = false;
            if (!multisampled)
            {
                // Eight area samples per pixel on devices without an 8x MSAA target.
                descriptor.msaaSamples = 1;
                descriptor.width *= 4;
                descriptor.height *= 2;
            }

            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var target = RenderTexture.GetTemporary(descriptor);
            RenderTexture resolved = null;
            Texture2D readback = null;
            try
            {
                // A render request on a preview-scene camera returns an empty target in batchmode;
                // rendering the camera into its target directly works.
                camera.targetTexture = target;
                camera.Render();
                camera.targetTexture = previousTarget;
                if (multisampled)
                {
                    descriptor.msaaSamples = 1;
                    descriptor.depthBufferBits = 0;
                    resolved = RenderTexture.GetTemporary(descriptor);
                    target.ResolveAntiAliasedSurface(resolved);
                }

                RenderTexture.active = resolved != null ? resolved : target;
                readback = new Texture2D(descriptor.width, descriptor.height, TextureFormat.RGBA32, false);
                readback.ReadPixels(new Rect(0, 0, readback.width, readback.height), 0, 0, false);
                Color32[] pixels = StraightAlpha(readback.GetPixels32(), multisampled, avatar);
                // Open structures such as fences can have a transparent center.
                bool empty = path.Contains("PT_Building_") ? pixels.Count(pixel => pixel.a > 128) <= Size
                    : pixels[Size * (Size / 2) + Size / 2].a == 0;
                if (pixels[0].a != 0 || pixels[Size - 1].a != 0 ||
                    pixels[Size * (Size - 1)].a != 0 || pixels[pixels.Length - 1].a != 0 || empty)
                    throw new InvalidOperationException($"Unexpected portrait coverage in {path}. Check the frame and graphics device.");

                return pixels;
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = previousTarget;
                if (readback != null)
                    Object.DestroyImmediate(readback);
                if (resolved != null)
                    RenderTexture.ReleaseTemporary(resolved);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static Color32[] StraightAlpha(Color32[] input, bool multisampled, bool avatar)
        {
            var output = new Color32[Size * Size];
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int columns = multisampled ? 1 : 4;
            int rows = multisampled ? 1 : 2;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Color sum = Color.clear;
                for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                {
                    Color sample = input[(y * rows + row) * (Size * columns) + x * columns + column];
                    sum += linear ? sample.linear : sample;
                }

                if (sum.a <= 0f)
                    continue;

                // Resolve against transparent black yields premultiplied RGB. PNG stores straight alpha.
                float alpha = sum.a / (columns * rows);
                Color straight = sum / sum.a;
                if (avatar)
                {
                    var fromCenter = new Vector2(x + 0.5f - Size / 2f, y + 0.5f - Size / 2f);
                    alpha *= Mathf.Clamp01(Size * 0.49f + 0.5f - fromCenter.magnitude);
                }
                straight = linear ? straight.gamma : straight;
                straight.a = alpha;
                output[y * Size + x] = straight;
                if (output[y * Size + x].a == 0)
                    output[y * Size + x] = new Color32(0, 0, 0, 0);
            }
            return output;
        }

        private static void SaveSprite(string path, Color32[] pixels)
        {
            var image = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            try
            {
                using var sha = SHA256.Create();
                byte[] newHash = HashPixels(sha, pixels);
                bool unchanged = File.Exists(path) && image.LoadImage(File.ReadAllBytes(path)) &&
                    image.width == Size && image.height == Size &&
                    newHash.SequenceEqual(HashPixels(sha, image.GetPixels32()));
                if (!unchanged)
                {
                    image.Reinitialize(Size, Size, TextureFormat.RGBA32, false);
                    image.SetPixels32(pixels);
                    image.Apply(false);
                    ArtMaterials.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
                    File.WriteAllBytes(path, image.EncodeToPNG());
                }

                if (!unchanged || AssetImporter.GetAtPath(path) == null)
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.textureType == TextureImporterType.Sprite &&
                    importer.spriteImportMode == SpriteImportMode.Single && !importer.mipmapEnabled &&
                    importer.filterMode == FilterMode.Bilinear && importer.alphaIsTransparency &&
                    importer.alphaSource == TextureImporterAlphaSource.FromInput &&
                    importer.textureCompression == TextureImporterCompression.Compressed &&
                    importer.maxTextureSize == Size)
                    return;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.maxTextureSize = Size;
                importer.SaveAndReimport();
            }
            finally
            {
                Object.DestroyImmediate(image);
            }
        }

        private static byte[] HashPixels(HashAlgorithm sha, Color32[] pixels)
        {
            var bytes = new byte[pixels.Length * 4];
            for (int i = 0; i < pixels.Length; i++)
            {
                bytes[i * 4] = pixels[i].r;
                bytes[i * 4 + 1] = pixels[i].g;
                bytes[i * 4 + 2] = pixels[i].b;
                bytes[i * 4 + 3] = pixels[i].a;
            }
            return sha.ComputeHash(bytes);
        }

        private static void BindStyles(string styles)
        {
            int start = styles.IndexOf(StyleStart, StringComparison.Ordinal) + StyleStart.Length;
            int end = styles.IndexOf(StyleEnd, start, StringComparison.Ordinal);
            string newline = styles.Contains("\r\n") ? "\r\n" : "\n";
            var rules = new StringBuilder(newline);
            foreach (var shot in _shots)
            {
                rules.Append('.').Append(shot.CssClass)
                    .Append(" { -unity-background-scale-mode: scale-to-fit; background-image: url(\"project://database/")
                    .Append(shot.Path).Append("\"); }").Append(newline);
            }

            string updated = styles.Substring(0, start) + rules + styles.Substring(end);
            if (updated == styles)
                return;

            File.WriteAllText(StylePath, updated);
            AssetDatabase.ImportAsset(StylePath, ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
