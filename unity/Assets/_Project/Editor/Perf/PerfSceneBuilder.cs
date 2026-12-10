using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DaoTriThuc.Sandbox.Perf.Editor
{
    public static class PerfSceneBuilder
    {
        internal const string Folder = "Assets/_Project/Sandbox/Perf";
        internal const string ScenePath = Folder + "/PerfIsland.unity";
        private const string ModelFolder = "Assets/_Project/Art/Models";
        private const string Characters = ModelFolder + "/Characters/";
        internal const float SeaLevel = -3f;
        private const float CoastMargin = 6f;
        private const int MonsterCount = 13;

        [MenuItem("Tools/Dao Tri Thuc/Build Perf Island")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string repo = Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
            var island = JObject.Parse(File.ReadAllText(Path.Combine(repo, "content/config/island.json")));
            var combat = JObject.Parse(File.ReadAllText(Path.Combine(repo, "content/config/combat.json")));
            var scatter = JsonConvert.DeserializeObject<Scatter[]>(File.ReadAllText(
                Path.Combine(repo, "art/blender/environment/scatter_standard.json")));
            var layout = combat["layouts"].Single(item => (string)item["id"] == "standard");
            var normal = combat["enemies"].Single(item => (string)item["id"] == "normal");
            float monsterSpeed = (float)normal["speedMmPerS"] * 0.001f;
            var waypoints = layout["pathWaypointsMm"].Select(point => ReadPosition(point, 0.001f)).ToArray();
            var path = new PerfPath(waypoints);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Perf Island");
            var stage = root.AddComponent<PerfStage>();
            root.AddComponent<PerfProbe>();

            var terrain = EnvironmentModel("SM_Env_IslandBase", root.transform, Vector3.zero);
            var lodGroup = terrain.GetComponentInChildren<LODGroup>();
            if (lodGroup == null || lodGroup.lodCount < 2)
                throw new InvalidOperationException("SM_Env_IslandBase must import with LOD0 and LOD1.");
            var lowRenderers = lodGroup.GetLODs()[1].renderers;
            if (lowRenderers.Length != 1 || !lowRenderers[0].TryGetComponent(out MeshFilter lowIslandFilter) ||
                lowIslandFilter.sharedMesh == null)
                throw new InvalidOperationException("PerfIsland expects one island LOD1 mesh.");
            var lowIslandMesh = PerfSettings.BakeLowIslandMesh(lowIslandFilter.sharedMesh, repo);
            var road = EnvironmentModel("SM_Env_Path_Standard", root.transform, Vector3.zero);
            // Match the authored Blender pose. The horned face of this FBX is on local -Z in Unity.
            path.AtDistance(0, out Vector3 tangent);
            var gate = EnvironmentModel("SM_Env_Gate", root.transform, waypoints[0],
                Quaternion.LookRotation(-tangent).eulerAngles.y);
            var gateBounds = BoundsOf(gate);
            Debug.Log($"PerfIsland gate: {AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(gate))}, " +
                $"pivot {gate.transform.position}, yaw {gate.transform.eulerAngles.y:F1}, " +
                $"scale {gate.transform.localScale}, height {gateBounds.size.y:F3} m.");

            var robotController = LoopController("SK_Robot_Archer", "A_Robot_Idle", 1f);
            var monsterController = LoopController("SK_Monster_Normal", "A_Monster_Walk", monsterSpeed * 0.8f / 1.15f);
            var reserved = new List<Bounds> { gateBounds };
            // The gate is left out on purpose: framing it pushes the camera back to ~68 m and robots below 3% of the frame.
            var battleBounds = new List<Bounds>();
            var robots = new List<Renderer>();
            var battleArea = new Bounds(waypoints[0], Vector3.zero);
            foreach (var waypoint in waypoints)
                battleArea.Encapsulate(waypoint);
            foreach (var slot in layout["slots"])
            {
                Vector3 position = ReadPosition(slot["posMm"], 0.001f);
                var pedestal = EnvironmentModel("SM_Env_Pedestal", root.transform, position);
                pedestal.name += $" {slot["id"]}";
                var bounds = BoundsOf(pedestal);
                reserved.Add(bounds);
                var robotPosition = new Vector3(position.x, bounds.max.y, position.z);
                var robot = PlaceActor(root.transform, "SK_Robot_Archer", (int)slot["id"], robotPosition,
                    path.Nearest(position) - position, robotController);
                bounds.Encapsulate(BoundsOf(robot.gameObject));
                robots.Add(robot.GetComponentInChildren<SkinnedMeshRenderer>());
                battleBounds.Add(bounds);
                battleArea.Encapsulate(position);
            }

            var placement = new PerfPlacement(terrain, road, lodGroup, reserved, SeaLevel, path,
                (float)layout["pathCorridorMm"] * 0.0005f);
            GameObject extraScatter;
            try
            {
                battleBounds.Add(placement.AddBuildings(root.transform, island));
                extraScatter = placement.AddScatter(root.transform, scatter);
            }
            finally
            {
                placement.Dispose();
            }

            float roadHeight = BoundsOf(road).max.y;
            for (int i = 0; i < waypoints.Length; i++)
                waypoints[i].y = roadHeight;
            var monsters = new Transform[MonsterCount];
            for (int i = 0; i < monsters.Length; i++)
            {
                Vector3 position = path.AtDistance(path.Length * i / monsters.Length, out Vector3 forward);
                position.y = roadHeight;
                monsters[i] = PlaceActor(root.transform, "SK_Monster_Normal", i + 1, position, forward,
                    monsterController);
            }

            CheckInstancing(root);
            var camera = AddCamera(root.transform);
            var sun = AddSun(root.transform);
            var post = PerfSettings.AddVolume(root.transform, out var highPost, out var lowPost);
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.volumeLayerMask = 1 << post.gameObject.layer;

            var grid = island["grid"];
            float cellSize = (float)grid["cellMm"] * 0.001f;
            float width = (int)grid["cols"] * cellSize;
            float depth = (int)grid["rows"] * cellSize;
            var focus = new Vector3(width * 0.5f, 0f, depth * 0.5f);
            var corners = new[]
            {
                new Vector3(-CoastMargin, 0f, -CoastMargin),
                new Vector3(width + CoastMargin, 0f, -CoastMargin),
                new Vector3(width + CoastMargin, 0f, depth + CoastMargin),
                new Vector3(-CoastMargin, 0f, depth + CoastMargin)
            };

            var battleFocus = battleArea.center;
            var battleRotation = Quaternion.Euler(PerfStage.Pitch, PerfStage.InitialYaw, 0f);
            var battleOffset = PerfMath.FitBattleFrame(battleBounds, battleFocus, battleRotation);
            var battlePosition = battleFocus + battleRotation * battleOffset;
            float battleShadows = PerfMath.GroundShadowDistance(battlePosition, battleRotation, SeaLevel);
            var orbitOffsets = FitOrbit(corners, focus, out float farthestCorner);
            float shadowDistance = farthestCorner * 1.1f;
            PerfSettings.GeneratePipelines(shadowDistance);
            camera.farClipPlane = Mathf.Max(200f, shadowDistance * 4f);
            var sea = AddSea(root.transform, focus, camera.farClipPlane);
            PerfShoreDistance.Bake(lodGroup, SeaLevel, sea.sharedMaterial);
            stage.Configure(camera, sun, post, highPost, lowPost, lodGroup, extraScatter, monsters, waypoints,
                focus, corners, orbitOffsets, monsterSpeed, battleFocus, battleOffset, battleShadows, shadowDistance, robots.ToArray(),
                lowIslandFilter, lowIslandMesh);
            Debug.Log($"PerfIsland shadow distance: battle {battleShadows:F2} m; overview {shadowDistance:F2} m. " +
                $"Battle focus-plane width: {PerfMath.FrameWidth(-battleOffset.z):F2} m.");
            Debug.Log($"PERF_SCENE_COUNTS roots={scene.rootCount} " +
                $"transforms={root.GetComponentsInChildren<Transform>(true).Length} " +
                $"renderers={root.GetComponentsInChildren<Renderer>(true).Length} " +
                $"animators={root.GetComponentsInChildren<Animator>(true).Length} " +
                $"extraScatter={extraScatter.transform.childCount}");

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException($"Could not save {ScenePath}.");
            AssetDatabase.SaveAssets();
            Debug.Log($"PerfIsland scene ready: {ScenePath}");
        }

        internal static Vector3 ReadPosition(JToken point, float toMeters)
        {
            return new Vector3((float)point[0] * toMeters, 0f, (float)point[1] * toMeters);
        }

        internal static GameObject EnvironmentModel(string name, Transform parent, Vector3 position, float yaw = 0f)
        {
            return Spawn($"{ModelFolder}/Environment/{name}.fbx", parent, position, yaw);
        }

        internal static GameObject Building(string name, Transform parent, Vector3 position, float yaw)
        {
            return Spawn($"{ModelFolder}/Buildings/{name}.fbx", parent, position, yaw);
        }

        private static GameObject Spawn(string path, Transform parent, Vector3 position, float yaw = 0f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new FileNotFoundException($"Model failed to import: {path}");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            // Script edits on prefab instances are lost on save unless recorded as overrides.
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            return instance;
        }

        internal static Bounds BoundsOf(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                throw new InvalidOperationException($"No renderers on {instance.name}.");

            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static void CheckInstancing(GameObject root)
        {
            var materials = root.GetComponentsInChildren<Renderer>(true)
                .SelectMany(renderer => renderer.sharedMaterials).Distinct();
            foreach (var material in materials)
            {
                if (material == null || !material.enableInstancing)
                    Debug.LogWarning($"Check instancing on PerfIsland material: {(material == null ? "<missing>" : material.name)}.");
            }
        }

        private static RuntimeAnimatorController LoopController(string model, string clipName, float speed)
        {
            string fbx = Characters + model + ".fbx";
            var source = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().SingleOrDefault(
                clip => clip.name == clipName || clip.name.EndsWith("|" + clipName, StringComparison.Ordinal));
            if (source == null)
                throw new InvalidOperationException($"Animation {clipName} not found in {fbx}.");

            string clipPath = $"{Folder}/{clipName}_Perf.anim";
            var loop = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (loop == null)
            {
                loop = Object.Instantiate(source);
                AssetDatabase.CreateAsset(loop, clipPath);
            }
            else
                EditorUtility.CopySerialized(source, loop);

            loop.hideFlags = HideFlags.None;
            loop.name = clipName + "_Perf";
            var settings = AnimationUtility.GetAnimationClipSettings(loop);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(loop, settings);
            EditorUtility.SetDirty(loop);

            string controllerPath = $"{Folder}/{clipName}_Perf.controller";
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(controllerPath);
            if (controller == null)
                controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            var state = machine.states.Length == 0 ? machine.AddState(clipName) : machine.states[0].state;
            state.motion = loop;
            state.speed = speed;
            machine.defaultState = state;
            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(machine);
            return controller;
        }

        private static Transform PlaceActor(Transform parent, string model, int index, Vector3 position,
            Vector3 forward, RuntimeAnimatorController controller)
        {
            var anchor = Child(parent, $"{model} {index}").transform;
            Quaternion rotation = Quaternion.LookRotation(forward);
            anchor.SetPositionAndRotation(position, rotation);
            var instance = Spawn($"{Characters}{model}.fbx", anchor, position, rotation.eulerAngles.y);
            if (instance.GetComponentInChildren<SkinnedMeshRenderer>() == null)
                throw new InvalidOperationException($"{instance.name} has no skinned mesh.");

            // Generic clips can bind to transforms directly when the importer supplies no Avatar.
            // TryGetComponent handles missing Unity objects.
            if (!instance.TryGetComponent(out Animator animator))
                animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;
            return anchor;
        }

        private static Camera AddCamera(Transform parent)
        {
            var camera = Child(parent, "Perf Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = PerfStage.Fov;
            camera.allowMSAA = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(79, 214, 210, 255);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return camera;
        }

        private static Light AddSun(Transform parent)
        {
            var sun = Child(parent, "Sun").AddComponent<Light>();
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
            return sun;
        }

        private static Vector3[] FitOrbit(Vector3[] corners, Vector3 focus, out float farthestCorner)
        {
            const float frameFill = 0.90f;
            const float aspect = PerfStage.FrameAspect;
            const int samples = 360;
            var offsets = new Vector3[samples];
            farthestCorner = 0f;
            for (int i = 0; i < samples; i++)
            {
                var rotation = Quaternion.Euler(PerfStage.Pitch, PerfStage.InitialYaw + i, 0f);
                var offset = PerfMath.FitFrame(corners, focus, rotation, PerfStage.Fov, aspect, frameFill);
                offsets[i] = offset;
                Vector3 cameraPosition = focus + rotation * offset;
                foreach (var corner in corners)
                    farthestCorner = Mathf.Max(farthestCorner, Vector3.Distance(cameraPosition, corner));
            }

            return offsets;
        }

        public static MeshRenderer AddSea(Transform parent, Vector3 center, float farClip)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/M_Water_Sea.mat");
            if (material == null)
                throw new InvalidOperationException("PerfIsland sea material is missing.");

            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Sea";
            sea.transform.SetParent(parent);
            sea.transform.position = new Vector3(center.x, SeaLevel, center.z);
            // Half extent covers the far clip plus the orbit camera's offset from center.
            sea.transform.localScale = new Vector3(farClip / 2.5f, 1f, farClip / 2.5f);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            var renderer = sea.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        internal static GameObject Child(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        internal sealed class Scatter
        {
            [JsonProperty("model")] public string Model { get; set; }
            [JsonProperty("posM")] public float[] Position { get; set; }
            [JsonProperty("rotDeg")] public float Rotation { get; set; }
            [JsonProperty("scale")] public float Scale { get; set; }
        }
    }
}
