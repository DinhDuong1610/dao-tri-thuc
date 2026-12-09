using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DaoTriThuc.EditorTools.Art
{
    public static class ArtCheckSceneBuilder
    {
        private const string Folder = "Assets/_Project/Scenes/Dev";
        internal const string ScenePath = Folder + "/ArtCheck.unity";
        internal const string CameraName = "ArtCheck Camera";
        internal const string GridName = "Two Meter Grid";
        internal const string SeaName = "Sea";
        internal const float CellSize = 2f;
        internal static readonly Color SeaColor = new Color32(79, 214, 210, 255);

        [MenuItem("Dao Tri Thuc/Art/Build ArtCheck")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            ArtMaterials.Ensure();
            ArtMaterials.EnsureFolder(Folder);

            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var roots = scene.GetRootGameObjects().ToDictionary(obj => obj.name);

            var camera = GetComponent<Camera>(roots, CameraName);
            camera.orthographic = false;
            camera.fieldOfView = 32f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = SeaColor;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            Frame(camera, new Bounds(new Vector3(0f, 2f, 0f), new Vector3(16f, 4f, 16f)), 45f);

            var sun = GetComponent<Light>(roots, "ArtCheck Sun");
            sun.type = LightType.Directional;
            sun.color = new Color32(255, 241, 214, 255);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(191, 230, 255, 255);
            RenderSettings.ambientEquatorColor = new Color32(217, 238, 208, 255);
            RenderSettings.ambientGroundColor = new Color32(122, 138, 112, 255);

            var volume = GetComponent<Volume>(roots, "ArtCheck Volume");
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = EnsureVolumeProfile();

            var grid = GetPlane(roots, GridName);
            grid.sharedMaterial = EnsureSurface("M_ArtCheck_Grid", ArtMaterials.LitShader, Color.white, EnsureChecker());
            SetPlaneSize(grid.transform, new Vector3(0f, -0.01f, 0f), new Vector2(16f, 16f));

            var sea = GetPlane(roots, SeaName);
            sea.sharedMaterial = EnsureSurface("M_ArtCheck_Sea", "Universal Render Pipeline/Unlit", SeaColor);
            SetPlaneSize(sea.transform, new Vector3(0f, -0.1f, 0f), new Vector2(500f, 500f));

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException($"Could not save {ScenePath}.");
            Debug.Log($"ArtCheck scene ready: {ScenePath}");
        }

        internal static void Frame(Camera camera, Bounds bounds, float yaw)
        {
            Quaternion rotation = Quaternion.Euler(52f, yaw, 0f);
            Quaternion inverse = Quaternion.Inverse(rotation);
            float vertical = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            const float aspect = 16f / 9f;
            const float padding = 1.18f;
            float distance = 1f;
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var corner = inverse * Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                float required = Mathf.Max(Mathf.Abs(corner.y) / vertical, Mathf.Abs(corner.x) / (vertical * aspect));
                distance = Mathf.Max(distance, required * padding - corner.z + 0.1f);
            }

            camera.transform.SetPositionAndRotation(bounds.center - rotation * Vector3.forward * distance, rotation);
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = Mathf.Max(100f, (distance + bounds.extents.magnitude) * 4f);
        }

        internal static void SetPlaneSize(Transform plane, Vector3 center, Vector2 size)
        {
            // Unity's built-in Plane is 10 m wide and deep at unit scale.
            plane.position = center;
            plane.localScale = new Vector3(size.x / 10f, 1f, size.y / 10f);
        }

        private static T GetComponent<T>(System.Collections.Generic.Dictionary<string, GameObject> roots, string name)
            where T : Component
        {
            var obj = roots.TryGetValue(name, out var existing) ? existing : new GameObject(name);
            return obj.TryGetComponent<T>(out var component) ? component : obj.AddComponent<T>();
        }

        private static MeshRenderer GetPlane(System.Collections.Generic.Dictionary<string, GameObject> roots, string name)
        {
            if (!roots.TryGetValue(name, out var plane))
            {
                plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
                plane.name = name;
                UnityEngine.Object.DestroyImmediate(plane.GetComponent<Collider>());
            }

            var renderer = plane.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static Texture2D EnsureChecker()
        {
            const string path = Folder + "/T_ArtCheck_Grid.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null)
                return texture;

            var light = new Color32(226, 218, 197, 255);
            var dark = new Color32(182, 175, 158, 255);
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = "T_ArtCheck_Grid",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            texture.SetPixels32(new[] { light, dark, dark, light });
            texture.Apply();
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        private static Material EnsureSurface(string name, string shaderName, Color color, Texture2D texture = null)
        {
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(ArtMaterials.RequireShader(shaderName)) { name = name };
            material.SetColor("_BaseColor", color);
            if (texture != null)
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", Vector2.one * (16f / (2f * CellSize)));
                material.SetFloat("_Smoothness", 0f);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static VolumeProfile EnsureVolumeProfile()
        {
            const string path = Folder + "/ArtCheckVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null)
                return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tonemapping = profile.Add<Tonemapping>();
            tonemapping.mode.Override(TonemappingMode.Neutral);
            var color = profile.Add<ColorAdjustments>();
            color.saturation.Override(12f);
            color.contrast.Override(5f);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.3f);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.15f);

            AssetDatabase.CreateAsset(profile, path);
            foreach (VolumeComponent component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            return profile;
        }
    }
}
