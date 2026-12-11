using System;
using System.IO;
using System.Linq;
using DaoTriThuc.EditorTools.Art;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DaoTriThuc.Sandbox.Perf.Editor
{
    public static class CrowdSceneBuilder
    {
        internal const string ScenePath = PerfSceneBuilder.Folder + "/PerfCrowd.unity";
        internal const string Generated = PerfSceneBuilder.Folder + "/CrowdGenerated";
        private const string CharacterFolder = ArtImportRules.ModelFolder + "/Characters/";
        private static readonly string[] Names =
        {
            "SK_Monster_Normal", "SK_Monster_Fast", "SK_Monster_Tank",
            "SK_Robot_Archer", "SK_Robot_Cannon_Lv1", "SK_Robot_Frost_Lv1"
        };
        private static readonly float[] WalkRates = { 1.04f, 1.39f, 0.65f, 1f, 1f, 1f };
        private static readonly float[] Speeds = { 2.2f, 3.4f, 1.35f, 2.5f, 2.3f, 2.4f };

        [MenuItem("Tools/Dao Tri Thuc/Build Perf Crowd")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string repo = Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
            string islandJson = File.ReadAllText(Path.Combine(repo, "content/config/island.json"));
            string[] paths = Names.Select(name => ArtPrefabBuilder.PrefabPathFor(CharacterFolder + name + ".fbx")).ToArray();
            string dependencies = string.Join("|", paths.Append(PerfSceneBuilder.ScenePath)
                .Select(path => AssetDatabase.GetAssetDependencyHash(path).ToString()));
            string builderFolder = Path.Combine(Application.dataPath, "_Project/Editor/Perf");
            string builderSource = File.ReadAllText(Path.Combine(builderFolder, "CrowdSceneBuilder.cs")) +
                File.ReadAllText(Path.Combine(builderFolder, "CrowdVatBaker.cs"));
            string fingerprint = Hash128.Compute(dependencies + islandJson + builderSource).ToString();
            var importer = AssetImporter.GetAtPath(ScenePath);
            // The generated scene and VAT assets are reused on an identical second build.
            if (importer != null && importer.userData.StartsWith(fingerprint + "|", StringComparison.Ordinal) &&
                importer.userData == fingerprint + "|" + GeneratedFingerprint())
            {
                EditorSceneManager.OpenScene(ScenePath);
                Debug.Log($"PERF_CROWD_SCENE reused {fingerprint}");
                return;
            }

            if (!AssetDatabase.IsValidFolder(Generated))
                AssetDatabase.CreateFolder(PerfSceneBuilder.Folder, "CrowdGenerated");
            var scene = EditorSceneManager.OpenScene(PerfSceneBuilder.ScenePath);
            var stage = scene.GetRootGameObjects().SelectMany(root => root.GetComponents<PerfStage>()).Single();
            var grid = JObject.Parse(islandJson)["grid"];
            int columns = (int)grid["cols"], rows = (int)grid["rows"];
            float cellSize = (float)grid["cellMm"] * 0.001f;
            if (columns != 24 || rows != 14)
                throw new InvalidOperationException("S-07 requires the 24 by 14 battle grid.");
            var (heights, walkable) = SampleGround(stage, columns, rows, cellSize);
            Vector3 last = stage.PathEnd;
            Vector3 goalPosition = last + Vector3.left * (cellSize * 0.5f);
            int goal = Enumerable.Range(0, walkable.Length).Where(cell => walkable[cell]).OrderBy(cell =>
                (PerfMath.CellCenter(cell % columns, cell / columns, cellSize) - new Vector3(goalPosition.x, 0f, goalPosition.z))
                .sqrMagnitude).First();
            var flow = new CrowdFlowField(columns, rows, cellSize, heights, walkable, goal);
            int gate = flow.ClosestReachable(stage.PathStart, goal);
            int beach = flow.ClosestReachable(new Vector3(columns * cellSize * 0.43f, 0f, (rows - 0.5f) * cellSize), gate);
            if (flow.Distance(gate) < 3 || flow.Distance(beach) < 3)
                throw new InvalidOperationException("Both crowd entry points need a route to the town hall.");

            var vatShader = AssetDatabase.LoadAssetAtPath<Shader>(PerfSceneBuilder.Folder + "/CrowdVat.shader");
            var barsShader = AssetDatabase.LoadAssetAtPath<Shader>(PerfSceneBuilder.Folder + "/CrowdBars.shader");
            if (vatShader == null || barsShader == null)
                throw new InvalidOperationException("Missing PerfCrowd shaders.");

            var models = new CrowdModel[Names.Length];
            for (int i = 0; i < models.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                if (prefab == null)
                    throw new FileNotFoundException("Missing prepared Art character prefab.", paths[i]);
                models[i] = CrowdVatBaker.Bake(prefab, CharacterFolder + Names[i] + ".fbx",
                    i < 3, WalkRates[i], Speeds[i], vatShader);
            }
            var barMaterial = SaveAsset(new Material(barsShader) { name = "CrowdBars" }, Generated + "/CrowdBars.mat");

            var crowd = stage.gameObject.AddComponent<CrowdBattle>();
            crowd.Configure(columns, rows, cellSize, heights, walkable, goal, gate, beach, models, barMaterial);

            // A scene renderer references the instancing variant so the Windows build retains it.
            // It is outside the playable frame and has no shadows, probes or motion vectors.
            var variantKeeper = PerfSceneBuilder.Child(stage.transform, "Crowd instancing variant");
            variantKeeper.transform.position = Vector3.down * 2000f;
            var surface = models[0].Surfaces[0];
            variantKeeper.AddComponent<MeshFilter>().sharedMesh = surface.Mesh;
            var renderer = variantKeeper.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = surface.Materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException($"Could not save {ScenePath}.");
            importer = AssetImporter.GetAtPath(ScenePath);
            importer.userData = fingerprint + "|" + GeneratedFingerprint();
            AssetDatabase.WriteImportSettingsIfDirty(ScenePath);
            Debug.Log($"PERF_CROWD_SCENE built {fingerprint}; models={models.Length}, walkable={walkable.Count(x => x)}, " +
                $"gate={flow.Center(gate)} ({flow.Distance(gate)} cells), beach={flow.Center(beach)} " +
                $"({flow.Distance(beach)} cells), goal={flow.Center(goal)}");
        }

        private static string GeneratedFingerprint()
        {
            var assets = AssetDatabase.GetDependencies(ScenePath).Where(path => path.StartsWith(Generated + "/", StringComparison.Ordinal))
                .OrderBy(path => path, StringComparer.Ordinal);
            string sceneFile = Path.Combine(Application.dataPath, "../" + ScenePath);
            return Hash128.Compute(File.ReadAllText(sceneFile) + string.Join("|", assets.Select(path =>
                path + AssetDatabase.GetAssetDependencyHash(path)))).ToString();
        }

        private static (float[] heights, bool[] walkable) SampleGround(PerfStage stage, int columns, int rows, float cellSize)
        {
            var meshes = stage.IslandLods.GetLODs()[0].renderers.Select(renderer => renderer.GetComponent<MeshFilter>())
                .Concat(stage.GetComponentsInChildren<MeshFilter>().Where(filter =>
                    IsWithin(filter.transform, "PF_Env_Path_Standard")))
                .Where(filter => filter != null && filter.sharedMesh != null).Distinct().ToArray();
            var obstacles = stage.GetComponentsInChildren<Collider>().Where(collider =>
                IsWithin(collider.transform, "PF_Bld_") || IsWithin(collider.transform, "PF_Env_Pedestal"))
                .Select(collider => collider.bounds).ToArray();
            var temporary = new GameObject("Crowd ground sampling");
            var heights = new float[columns * rows];
            var walkable = new bool[heights.Length];
            bool previousBackfaces = Physics.queriesHitBackfaces;
            try
            {
                Physics.queriesHitBackfaces = true;
                var colliders = meshes.Select(filter =>
                {
                    var sample = PerfSceneBuilder.Child(temporary.transform, filter.name);
                    sample.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                    sample.transform.localScale = filter.transform.lossyScale;
                    var collider = sample.AddComponent<MeshCollider>();
                    collider.sharedMesh = filter.sharedMesh;
                    return collider;
                }).ToArray();
                Physics.SyncTransforms();
                for (int cell = 0; cell < heights.Length; cell++)
                {
                    Vector3 point = PerfMath.CellCenter(cell % columns, cell / columns, cellSize);
                    var ray = new Ray(point + Vector3.up * 1.5f, Vector3.down);
                    float height = float.NegativeInfinity;
                    foreach (var collider in colliders)
                        if (collider.Raycast(ray, out RaycastHit hit, 2.4f))
                            height = Mathf.Max(height, hit.point.y);
                    if (float.IsNegativeInfinity(height) || obstacles.Any(bounds =>
                        point.x > bounds.min.x && point.x < bounds.max.x &&
                        point.z > bounds.min.z && point.z < bounds.max.z))
                        continue;
                    heights[cell] = height;
                    walkable[cell] = true;
                }
                return (heights, walkable);
            }
            finally
            {
                Physics.queriesHitBackfaces = previousBackfaces;
                Object.DestroyImmediate(temporary);
            }
        }

        private static bool IsWithin(Transform node, string prefix)
        {
            for (; node != null; node = node.parent)
                if (node.name.StartsWith(prefix, StringComparison.Ordinal))
                    return true;
            return false;
        }

        internal static T SaveAsset<T>(T asset, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
            EditorUtility.CopySerialized(asset, existing);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            Object.DestroyImmediate(asset);
            return existing;
        }
    }
}
