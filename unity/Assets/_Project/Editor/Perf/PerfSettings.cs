using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DaoTriThuc.Sandbox.Perf.Editor
{
    internal static class PerfSettings
    {
        private const string SettingsFolder = "Assets/_Project/Settings";

        public static void GeneratePipelines(float shadowDistance)
        {
            var template = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                SettingsFolder + "/UniversalRenderPipeline.asset");
            if (template == null)
                throw new InvalidOperationException("Missing baseline UniversalRenderPipeline asset.");

            var renderer = PerfRenderer(template);
            var high = Pipeline(template, renderer, "URP_High", true, shadowDistance);
            var low = Pipeline(template, renderer, "URP_Low", false, shadowDistance);
            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(
                "ProjectSettings/QualitySettings.asset")[0]);
            var levels = quality.FindProperty("m_QualitySettings");
            if (levels.arraySize != 2)
                throw new InvalidOperationException("PerfIsland needs exactly High and Low quality levels.");

            for (int i = 0; i < levels.arraySize; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                string name = level.FindPropertyRelative("name").stringValue;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = name switch
                {
                    "High" => high,
                    "Low" => low,
                    _ => throw new InvalidOperationException($"Unexpected quality level: {name}.")
                };
            }
            quality.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static UniversalRendererData PerfRenderer(UniversalRenderPipelineAsset pipeline)
        {
            var serialized = new SerializedObject(pipeline);
            int defaultIndex = serialized.FindProperty("m_DefaultRendererIndex").intValue;
            if (!(pipeline.rendererDataList[defaultIndex] is UniversalRendererData template) || template == null)
                throw new InvalidOperationException("Missing baseline UniversalRenderer data.");

            var renderer = CopyAsset(template, SettingsFolder + "/PerfRenderer.asset");
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
            if (renderer.postProcessData == null)
                throw new InvalidOperationException("Missing URP PostProcessData.");
            EditorUtility.SetDirty(renderer);
            return renderer;
        }

        private static UniversalRenderPipelineAsset Pipeline(UniversalRenderPipelineAsset template,
            UniversalRendererData renderer, string name, bool high, float shadowDistance)
        {
            var pipeline = CopyAsset(template, $"{SettingsFolder}/{name}.asset");

            pipeline.name = name;
            pipeline.renderScale = high ? 1f : 0.8f;
            pipeline.shadowCascadeCount = high ? 2 : 1;
            pipeline.shadowDistance = shadowDistance;
            // Place the High split through the island. A near-camera split would be over open water.
            pipeline.cascade2Split = 0.65f;
            pipeline.cascadeBorder = 0.08f;
            pipeline.colorGradingMode = ColorGradingMode.HighDynamicRange;
            pipeline.msaaSampleCount = high ? 2 : 1;
            pipeline.useSRPBatcher = true;
            var serialized = new SerializedObject(pipeline);
            var renderers = serialized.FindProperty("m_RendererDataList");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            serialized.FindProperty("m_DefaultRendererIndex").intValue = 0;
            serialized.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            serialized.FindProperty("m_SoftShadowsSupported").boolValue = high;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            return pipeline;
        }

        private static T CopyAsset<T>(T source, string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = Object.Instantiate(source);
                AssetDatabase.CreateAsset(asset, path);
            }
            else
                EditorUtility.CopySerialized(source, asset);

            asset.name = System.IO.Path.GetFileNameWithoutExtension(path);
            return asset;
        }

        public static Mesh BakeLowIslandMesh(Mesh source, string repo)
        {
            var palette = JObject.Parse(File.ReadAllText(Path.Combine(repo, "tools/blender/palette/palette.json")));
            int cols = (int)palette["grid"]["cols"];
            int rows = (int)palette["grid"]["rows"];
            var grassCells = new HashSet<Vector2Int>();
            Vector2Int? lawnCell = null;
            foreach (var entry in palette["entries"])
            {
                string token = (string)entry["token"];
                if (!token.StartsWith("grass-", StringComparison.Ordinal))
                    continue;

                var cell = new Vector2Int((int)entry["cell"][0], (int)entry["cell"][1]);
                grassCells.Add(cell);
                if (token == "grass-light")
                    lawnCell = cell;
            }
            if (!lawnCell.HasValue)
                throw new InvalidOperationException("PerfIsland needs grass-light in the project palette.");

            // Decimated lawn triangles carry long, straight palette seams. Only the benchmark
            // LOD1 copy uses uniform grass UVs. Its topology, materials and shadows stay the same.
            var lawnUv = new Vector2((lawnCell.Value.x + 0.5f) / cols, 1f - (lawnCell.Value.y + 0.5f) / rows);
            var uv = source.uv;
            int changed = 0;
            for (int i = 0; i < uv.Length; i++)
            {
                var cell = new Vector2Int(Mathf.FloorToInt(uv[i].x * cols), Mathf.FloorToInt((1f - uv[i].y) * rows));
                if (grassCells.Contains(cell) && uv[i] != lawnUv)
                {
                    uv[i] = lawnUv;
                    changed++;
                }
            }
            var mesh = CopyAsset(source, SettingsFolder + "/PerfIslandLowMesh.asset");
            mesh.uv = uv;
            EditorUtility.SetDirty(mesh);
            Debug.Log($"PerfIsland Low: normalized {changed} grass UVs on {mesh.vertexCount} vertices.");
            return mesh;
        }

        public static Volume AddVolume(Transform parent, out VolumeProfile high, out VolumeProfile low)
        {
            low = Profile("PerfPost");
            high = Profile("PerfPostHigh");
            foreach (var profile in new[] { low, high })
            {
                Component<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
                var color = Component<ColorAdjustments>(profile);
                color.saturation.Override(profile == high ? 2f : 10f);
                color.contrast.Override(profile == high ? 2f : 4f);
            }

            var bloom = Component<Bloom>(high);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.28f);
            Component<Vignette>(high).intensity.Override(0.12f);

            var volume = PerfSceneBuilder.Child(parent, "Perf Global Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = high;
            return volume;
        }

        private static VolumeProfile Profile(string name)
        {
            string path = $"{PerfSceneBuilder.Folder}/{name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null)
                return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = name;
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        private static T Component<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>(false);
                AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(profile);
            }

            component.active = true;
            EditorUtility.SetDirty(component);
            return component;
        }
    }
}
