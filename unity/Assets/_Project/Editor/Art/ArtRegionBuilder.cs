using System;
using System.IO;
using System.Linq;
using DaoTriThuc.Sandbox.Region;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Shape = DaoTriThuc.Sandbox.Region.RegionLayout.IslandShape;
using Slot = DaoTriThuc.Sandbox.Region.RegionLayout.Slot;

namespace DaoTriThuc.EditorTools.Art
{
    internal static class ArtRegionBuilder
    {
        private const string LayoutPath = "Assets/_Project/Data/RegionLayout.asset";
        private const string Folder = "Assets/_Project/Sandbox/Region";
        private const string ScenePath = Folder + "/RegionPreview.unity";
        private const string WaterPath = "Assets/_Project/Art/Materials/M_Water_Sea.mat";
        private const string PreviewWaterPath = Folder + "/M_Region_Sea.mat";
        private const string SceneVersion = "1";
        private const float GrassHeight = 1.65f;
        private const int PlayerIndex = 10;

        // T-130 table. Array index + 1 is the slot number.
        private static readonly Slot[] Slots =
        {
            new Slot(-18f, 22.5f, -22f, Shape.A, 1.12f, 4),
            new Slot(4.5f, 25.5f, 28f, Shape.B, 1.14f, 4),
            new Slot(21.5f, 19.5f, -54f, Shape.C, 0.94f, 2),
            new Slot(-27.5f, 11f, -112f, Shape.D, 0.86f, 1),
            new Slot(-23f, -2.5f, 15f, Shape.B, 0.98f, 2),
            new Slot(-15.5f, -14.5f, -148f, Shape.C, 1.02f, 3),
            new Slot(-26f, -24.5f, 36f, Shape.A, 0.88f, 1),
            new Slot(-8.5f, 5f, -38f, Shape.D, 1f, 3),
            new Slot(12f, 9.5f, 52f, Shape.A, 1.04f, 3),
            new Slot(23f, 1.5f, -86f, Shape.B, 0.90f, 2),
            new Slot(2f, -11f, -6f, Shape.D, 1.12f, 4),
            new Slot(18.5f, -12f, 72f, Shape.C, 0.96f, 2),
            new Slot(-11f, -27.5f, -64f, Shape.B, 0.85f, 1),
            new Slot(4.5f, -27.5f, -134f, Shape.A, 0.87f, 1),
            new Slot(19.5f, -25f, 95f, Shape.D, 0.86f, 1),
            new Slot(-5.5f, 18f, -165f, Shape.C, 0.86f, 1)
        };

        internal static void Build()
        {
            var layout = EnsureLayout();
            var material = EnsureWater();
            var dependencies = AssetDatabase.FindAssets("t:Prefab", new[] { ArtPrefabBuilder.PrefabFolder + "/Region" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal)
                .Concat(new[] { LayoutPath, PreviewWaterPath }).ToArray();
            string inputs = ArtPrefabBuilder.InputHash(SceneVersion, dependencies);
            if (ArtPrefabBuilder.IsCurrent(ScenePath, inputs))
                return;

            var previous = SceneManager.GetActiveScene();
            // Unity refuses an additive scene next to an untitled one (the batchmode default), so replace it instead.
            bool replaceUntitled = string.IsNullOrEmpty(previous.path);
            if (replaceUntitled)
                previous = default;
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, replaceUntitled ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                AddSea(material);
                AddCameraAndLighting();
                for (int i = 0; i < layout.Slots.Count; i++)
                    PlaceSlot(layout.Slots[i], i);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException($"Could not save {ScenePath}.");
                ArtPrefabBuilder.Stamp(ScenePath, inputs);
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
                if (!replaceUntitled)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static RegionLayout EnsureLayout()
        {
            var layout = AssetDatabase.LoadAssetAtPath<RegionLayout>(LayoutPath);
            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<RegionLayout>();
                layout.SetSlots(Slots);
                AssetDatabase.CreateAsset(layout, LayoutPath);
            }
            else if (!layout.Slots.SequenceEqual(Slots))
            {
                layout.SetSlots(Slots);
                EditorUtility.SetDirty(layout);
                AssetDatabase.SaveAssetIfDirty(layout);
            }
            return layout;
        }

        private static Material EnsureWater()
        {
            var source = ArtPrefabBuilder.Load<Material>(WaterPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(PreviewWaterPath);
            bool created = material == null;
            if (created)
                material = new Material(source);
            if (created || material.parent != source || material.GetTexture("_ShoreDistance") != null)
            {
                // The parent keeps the T-133 water look. Its shoreline map is in battle coordinates.
                material.parent = source;
                material.SetTexture("_ShoreDistance", null);
                if (created)
                    AssetDatabase.CreateAsset(material, PreviewWaterPath);
                else
                {
                    EditorUtility.SetDirty(material);
                    AssetDatabase.SaveAssetIfDirty(material);
                }
            }
            return material;
        }

        private static void AddSea(Material material)
        {
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Sea";
            sea.transform.position = new Vector3(10f, 0f, 0f);
            sea.transform.localScale = new Vector3(28f, 1f, 24f);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            var renderer = sea.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void AddCameraAndLighting()
        {
            var camera = new GameObject("Region Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 32f;
            camera.farClipPlane = 320f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(30, 140, 200, 255);
            camera.transform.position = new Vector3(10f, 98f, -118f);
            camera.transform.LookAt(new Vector3(10f, 1.5f, -2f));

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color32(255, 232, 188, 255);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(184, 212, 248, 255);
            RenderSettings.ambientEquatorColor = new Color32(198, 196, 232, 255);
            RenderSettings.ambientGroundColor = new Color32(122, 128, 168, 255);
        }

        private static void PlaceSlot(Slot slot, int index)
        {
            var root = new GameObject($"Slot {index + 1:00}").transform;
            root.position = new Vector3(slot.Position.x, 0f, slot.Position.y);
            root.localScale = Vector3.one * slot.Scale;
            var grass = Vector3.up * GrassHeight;
            float tierYaw = Mathf.Clamp(slot.Yaw, -17f, 17f);
            Place($"Isle_{slot.Shape}", root, Vector3.zero, slot.Yaw);
            Place($"Tier_{slot.PreviewTier}", root, grass, tierYaw);
            if (index == PlayerIndex)
            {
                Place("PlayerRing", root, Vector3.zero, slot.Yaw);
                Place("PlayerFlag", root, grass + Vector3.forward * 0.12f, tierYaw);
            }
        }

        private static void Place(string name, Transform root, Vector3 position, float yaw)
        {
            var prefab = ArtPrefabBuilder.Load<GameObject>($"{ArtPrefabBuilder.PrefabFolder}/Region/PF_Region_{name}.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            instance.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            instance.transform.localScale = Vector3.one;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        }
    }
}
