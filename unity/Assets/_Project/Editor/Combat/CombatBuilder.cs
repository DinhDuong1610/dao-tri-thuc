using System;
using System.IO;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Presentation.Combat;
using DaoTriThuc.Presentation.Fx;
using DaoTriThuc.Sandbox.Perf;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Model = DaoTriThuc.Presentation.Combat.CrowdModel;

namespace DaoTriThuc.EditorTools.Combat
{
    public static class CombatBuilder
    {
        private const string Root = "Assets/_Project/";
        private const string Perf = Root + "Sandbox/Perf/";
        private const string Scene = Root + "Scenes/Dev/CombatPlayground.unity";
        internal const string Generated = Root + "Scenes/Dev/CombatPlaygroundData";

        [MenuItem("Tools/Dao Tri Thuc/Build Combat Playground")]
        public static void Build()
        {
            if (!UnityEngine.Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder(Generated))
                AssetDatabase.CreateFolder(Root + "Scenes/Dev", "CombatPlaygroundData");
            var scene = EditorSceneManager.OpenScene(Perf + "PerfIsland.unity");
            var stage = scene.GetRootGameObjects().SelectMany(x => x.GetComponents<PerfStage>()).Single();
            var root = stage.gameObject;
            var camera = root.GetComponentInChildren<Camera>();
            var source = new SerializedObject(stage);
            root.GetComponentInChildren<Volume>().sharedProfile =
                (VolumeProfile)source.FindProperty("_highPost").objectReferenceValue;
            var game = new GameObject("Combat Playground").AddComponent<CombatPlayground>();
            game.Focus = source.FindProperty("_battleFocus").vector3Value;
            game.Offset = source.FindProperty("_battleOffset").vector3Value;
            game.ViewCamera = camera;
            camera.gameObject.AddComponent<AudioListener>();
            Object.DestroyImmediate(root.GetComponent<PerfProbe>());
            var island = (LODGroup)source.FindProperty("_islandLods").objectReferenceValue;
            var terrain = island.GetLODs()[0].renderers[0].GetComponent<MeshFilter>();
            Object.DestroyImmediate(stage);
            root.name = "G1";
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
            {
                if (!node) continue;
                string name = node.name;
                if (name.StartsWith("SK_") || name.StartsWith("PF_Robot_") || name.StartsWith("PF_Monster_")
                    || name.StartsWith("PF_Bld_") || name == "PF_Env_Gate" || name == "Extra Scatter")
                    Object.DestroyImmediate(node.gameObject);
            }

            var content = Path.Combine(UnityEngine.Application.dataPath, "../../content");
            game.ConfigJson = File.ReadAllText(Path.Combine(content, "config/combat.json"));
            game.Vectors = File.ReadAllText(Path.Combine(content, "test-vectors/sim-v2.json"));
            var config = CombatConfig.Parse(game.ConfigJson);
            // Clear only the three approach corridors. G1 scatter predates the landings.
            foreach (var plant in root.GetComponentsInChildren<Transform>(true))
            {
                if (!plant || plant.name is not ("PF_Env_Palm" or "PF_Env_Bush")) continue;
                var p = plant.position;
                float clearance = plant.name == "PF_Env_Palm" ? 3f : 1.6f;
                foreach (var spawn in config.StandardLayout.SpawnPoints)
                {
                    var entry = CombatView.Point(config.StandardLayout.Grid.Center(spawn.Cell));
                    bool onPath = spawn.IsLanding
                        ? Mathf.Abs(p.x - entry.x) < clearance && (spawn.Cell.Row == 0 ? p.z <= entry.z : p.z >= entry.z)
                        : Mathf.Abs(p.z - entry.z) < clearance && p.x <= entry.x;
                    if (!onPath) continue;
                    Object.DestroyImmediate(plant.gameObject);
                    break;
                }
            }
            // G1 bakes an offset perimeter into both terrain LODs. Only the battle copy
            // loses the raised masonry. Keep the original shoreline for ramp sampling.
            int lodIndex = 0;
            foreach (var lod in island.GetLODs())
            {
                var filter = lod.renderers.Single().GetComponent<MeshFilter>();
                var ground = Object.Instantiate(filter.sharedMesh);
                var vertices = ground.vertices.Select(filter.transform.TransformPoint).ToArray();
                for (int s = 0; s < ground.subMeshCount; s++)
                {
                    var triangles = ground.GetTriangles(s);
                    int count = 0;
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        if (vertices[triangles[i]].y > .12f || vertices[triangles[i + 1]].y > .12f ||
                            vertices[triangles[i + 2]].y > .12f) continue;
                        Array.Copy(triangles, i, triangles, count, 3);
                        count += 3;
                    }
                    ground.SetTriangles(triangles, 0, count, s);
                }
                filter.sharedMesh = SaveAsset(ground, $"{Generated}/Beach{lodIndex++}.asset");
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            }
            game.WallTile = SaveAsset(Masonry(false), Generated + "/WallTile.asset");
            game.OpenGate = SaveAsset(Masonry(true), Generated + "/OpenGate.asset");
            game.Masonry = Load<Material>(Root + "Art/Materials/M_Palette_Main.mat");
            game.Feet = config.StandardLayout.Slots.Select(slot =>
            {
                var pad = GameObject.Find("PF_Env_Pedestal " + slot.Id);
                var center = CombatView.Point(slot.Position);
                center.y = pad.transform.position.y;
                pad.transform.position = center;
                PrefabUtility.RecordPrefabInstancePropertyModifications(pad.transform);
                return new Vector3(slot.Position.X * .001f,
                    pad.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y), slot.Position.Y * .001f);
            }).ToArray();
            game.Prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "Art/Prefabs" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => new[] { "PF_Proj_Arrow", "PF_Turret_", "PF_Robot_", "PF_Bld_", "PF_Monster_", "PF_Ruin_",
                    "PF_Env_Wall_Ruined", "PF_Env_Gate", "PF_Prop_LandingBoat" }
                    .Any(prefix => Path.GetFileName(path).StartsWith(prefix))
                    || DaoTriThuc.Presentation.BuildingModels.IsBuildingProp(Path.GetFileNameWithoutExtension(path)))
                .OrderBy(path => path).Select(Load<GameObject>).ToArray();
            game.Landings = BuildLandings(terrain, config, game.Prefabs.Single(x => x.name == "PF_Prop_LandingBoat"));
            // Sample only this collider for the walk from the ramp to the grid.
            game.Beach = terrain.gameObject.AddComponent<MeshCollider>();
            game.Beach.sharedMesh = terrain.sharedMesh;
            game.Fx = Load<FxCatalog>(Root + "Art/VFX/FxCatalog.asset");
            game.gameObject.AddComponent<UIDocument>().panelSettings =
                Load<PanelSettings>(Root + "UI/PanelSettings/GamePanelSettings.asset");
            game.Bars = SaveAsset(new Material(Load<Shader>(Perf + "CrowdBars.shader")), Generated + "/Bars.mat");
            var shader = Load<Shader>(Perf + "CrowdVat.shader");
            game.Models = new Model[3];
            string[] names = { "Normal", "Fast", "Tank" };
            float[] rates = { 1.04f, 1.39f, .65f };
            for (int i = 0; i < names.Length; i++)
            {
                var prefab = game.Prefabs.Single(x => x.name == "PF_Monster_" + names[i]);
                game.Models[i] = CrowdVatBaker.Bake(prefab, Root + "Art/Models/Characters/SK_Monster_" +
                    names[i] + ".fbx", true, rates[i], 1f, shader);
            }
            // Keep the instancing shader variant in the Windows player.
            var keeper = new GameObject("VAT variant");
            keeper.transform.position = Vector3.down * 2000;
            var surface = game.Models[0].Surfaces[0];
            keeper.AddComponent<MeshFilter>().sharedMesh = surface.Mesh;
            keeper.AddComponent<MeshRenderer>().sharedMaterials = surface.Materials;
            if (!EditorSceneManager.SaveScene(scene, Scene)) throw new IOException(Scene);
        }

        // A shared two-metre module using the rock row of the project palette.
        private static Mesh Masonry(bool gate)
        {
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var parts = new System.Collections.Generic.List<CombineInstance>();
            var uv = new System.Collections.Generic.List<Vector2>();
            void Brick(float x, float y, float width, float height, float depth, int shade, int paletteRow = 2)
            {
                parts.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(
                    new Vector3(x, y, 0), Quaternion.identity, new Vector3(width, height, depth)) });
                uv.AddRange(Enumerable.Repeat(new Vector2((shade + .5f) / 16, 1 - (paletteRow + .5f) / 16), cube.vertexCount));
            }
            if (gate)
            {
                // The scenery prefab has a solid back. Leave a full cell open under the lintel.
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * 1.46f;
                    Brick(x, 1.45f, .86f, 3, 1.24f, 3);
                    for (int i = 0; i < 8; i++)
                        Brick(x, .19f + i * .38f, .9f, .36f, 1.28f, i % 3);
                    Brick(x, .15f, .92f, .3f, 1.52f, 2);
                    Brick(x, 3.2f, 1.12f, .34f, 1.52f, 1);
                    Brick(x, 3.48f, 1.24f, .22f, 1.64f, 5, 4);
                    Brick(x, 3.72f, .92f, .3f, 1.28f, 3, 4);
                    Brick(x, 3.97f, .58f, .2f, .86f, 4, 4);
                    Brick(x, 4.16f, .22f, .22f, .26f, 3, 7);
                }
                Brick(0, 2.88f, 2.12f, .48f, 1, 5, 3);
                Brick(0, 3.19f, 2.12f, .16f, 1.16f, 4, 3);
                Brick(0, 2.96f, .42f, .62f, 1.2f, 3, 7);
                for (int i = -2; i <= 2; i++) Brick(i * .39f, 2.52f, .08f, .32f, .12f, 3);
            }
            else
            {
                Brick(0, .64f, 2, 1.4f, .86f, 3);
                for (int row = 0; row < 4; row++)
                {
                    float y = .17f + row * .34f;
                    int count = 2 + row % 2;
                    float width = 2f / count;
                    for (int i = 0; i < count; i++)
                        Brick(-1 + width * (i + .5f), y, width - .018f, .324f, .96f, (row + i) % 3);
                }
                Brick(0, 1.44f, 2, .16f, 1.08f, 1);
                Brick(-.5f, 1.7f, .54f, .36f, .94f, 0);
                Brick(.5f, 1.7f, .54f, .36f, .94f, 0);
            }
            var result = new Mesh { name = gate ? "OpenGate" : "WallTile" };
            result.CombineMeshes(parts.ToArray());
            result.SetUVs(0, uv);
            return result;
        }

        private static GameObject[] BuildLandings(MeshFilter terrain, CombatConfig config, GameObject prefab)
        {
            var surface = terrain.gameObject.AddComponent<MeshCollider>();
            try
            {
                surface.sharedMesh = terrain.sharedMesh;
                Physics.SyncTransforms();
                var layout = config.StandardLayout;
                return layout.SpawnPoints.Where(x => x.IsLanding).Select(spawn =>
                {
                    var p = CombatView.Point(layout.Grid.Center(spawn.Cell));
                    bool south = p.z < 14;
                    Vector3 forward = south ? Vector3.forward : Vector3.back;
                    var boat = Object.Instantiate(prefab, new Vector3(p.x, -3, 0), Quaternion.LookRotation(forward));
                    boat.name = spawn.Id;
                    var ramp = boat.GetComponentsInChildren<Transform>().Single(x => x.name == "ramp");
                    var toe = ramp.GetComponent<MeshFilter>().sharedMesh.vertices
                        .OrderByDescending(v => Vector3.Dot(ramp.TransformPoint(v), forward)).First();
                    for (int i = 0; i < 400; i++)
                    {
                        var from = new Vector3(p.x, 10, south ? surface.bounds.min.z : surface.bounds.max.z)
                            + forward * (i * .05f);
                        if (!surface.Raycast(new Ray(from, Vector3.down), out var hit, 20) || hit.point.y < -2.92f)
                            continue;
                        var delta = ramp.TransformPoint(toe) - ramp.position;
                        float slope = Mathf.Asin(Mathf.Clamp((hit.point.y - ramp.position.y) / delta.magnitude, -1, 1));
                        float angle = Mathf.Atan2(delta.y, Vector3.Dot(delta, forward)) - slope;
                        ramp.rotation = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, boat.transform.right) * ramp.rotation;
                        boat.transform.position += Vector3.forward * (hit.point.z - ramp.TransformPoint(toe).z);
                        boat.SetActive(false);
                        return boat;
                    }
                    throw new InvalidOperationException("Missing shoreline for " + spawn.Id);
                }).ToArray();
            }
            finally { Object.DestroyImmediate(surface); }
        }

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

        internal static T SaveAsset<T>(T asset, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!existing)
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

        public static void BuildPlayer()
        {
            Build();
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-combatExe");
            if (index < 0) throw new ArgumentException("Missing -combatExe");
            if (PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone)
                != ScriptingImplementation.Mono2x) throw new InvalidOperationException("Select Mono for Standalone.");
            var report = BuildPipeline.BuildPlayer(new[] { Scene }, args[index + 1],
                BuildTarget.StandaloneWindows64, BuildOptions.Development);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(report.summary.result.ToString());
        }
    }
}
