using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DaoTriThuc.EditorTools.Art;
using DaoTriThuc.Presentation.Fx;
using DaoTriThuc.Sandbox.Perf;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DaoTriThuc.EditorTools.Beauty
{
    public static partial class BeautySceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Dev/Beauty.unity";
        public const string V2ScenePath = "Assets/_Project/Scenes/Dev/BeautyV2.unity";
        public const string IslandV2ScenePath = "Assets/_Project/Scenes/Dev/BeautyIslandV2.unity";
        internal const string IslandV2Shot = "island-v2";
        internal const string HighPost = "Assets/_Project/Sandbox/Perf/PerfPostHigh.asset";
        internal const string LowPost = "Assets/_Project/Sandbox/Perf/PerfPost.asset";
        internal const string EditorFolder = "Assets/_Project/Editor/Beauty";
        internal const string Water = "Assets/_Project/Art/Materials/M_Water_Sea.mat";
        internal const string FxCatalogPath = "Assets/_Project/Art/VFX/FxCatalog.asset";
        internal const float SeaLevel = -3f;
        internal const float Aspect = 16f / 9f;
        private const float ShotHeight = 1.2f;
        internal const float MinimumProjectilePixels = 12f;
        private const float DockOverlap = 1.15f;
        internal const float DryBeachHeight = 0.35f;
        // Midpoint inside the landward stone step of SM_Bld_Dock, in prefab coordinates.
        internal static readonly Vector3 DockStep = new Vector3(-0.85f, 0.135f, 0.9f);

        [MenuItem("DaoTriThuc/Art/Build Beauty Scene")]
        private static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            BuildAll();
            if (SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        public static void BuildAll() => BuildScene(ScenePath);

        [MenuItem("DaoTriThuc/Art/Build Beauty V2 Scene")]
        private static void BuildV2FromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            BuildV2();
            if (SceneManager.GetActiveScene().path != V2ScenePath)
                EditorSceneManager.OpenScene(V2ScenePath, OpenSceneMode.Single);
        }

        public static void BuildV2() => BuildScene(V2ScenePath);

        public static void BuildIslandV2() => BuildScene(IslandV2ScenePath);

        private static void BuildScene(string path)
        {
            ArtPrefabBuilder.BuildModelPrefabs();
            bool v2 = path == V2ScenePath;
            string inputs = InputHash();
            if (File.Exists(path) && File.Exists(path + ".meta") && HasCurrentStamp(path, inputs)
                && (!v2 || HasV2TerrainMeshes()))
            {
                Debug.Log($"Beauty scene ready (current): {path}");
                return;
            }

            var layout = new BeautyLayout();
            var previous = SceneManager.GetActiveScene();
            var loaded = SceneManager.GetSceneByPath(path);
            // Unity refuses an additive scene next to an untitled one (the batchmode default), so replace it instead.
            bool replace = !previous.IsValid() || previous == loaded || string.IsNullOrEmpty(previous.path);
            if (!replace && loaded.isLoaded)
                EditorSceneManager.CloseScene(loaded, true);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                replace ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var set = new GameObject("Island Set").transform;
                var terrain = Spawn(set, "Environment/Env_IslandBase", Vector3.zero);
                var road = Spawn(set, "Environment/Env_Path_Standard", Vector3.zero);
                float roadHeight = BoundsOf(road).max.y;
                var entry = layout.Road.AtDistance(0f, out var direction);
                var gate = Spawn(set, "Environment/Env_Gate", entry, Yaw(-direction));
                AddSea(set, layout);
                AddLighting();
                if (v2)
                {
                    var preview = new GameObject("v2").transform;
                    var fx = Load<FxCatalog>(FxCatalogPath);
                    WithTerrainCollider(terrain, collider => BuildV2Preview(preview, layout, collider, fx));
                    ApplyV2WallBreach(terrain);
                }
                else if (path == IslandV2ScenePath)
                {
                    var island = new GameObject(IslandV2Shot).transform;
                    WithTerrainCollider(terrain, collider => BuildIslandV2Preview(island, layout, collider, entry));
                }
                else
                {
                    var fx = Load<FxCatalog>(FxCatalogPath);
                    var island = new GameObject("island").transform;
                    var battle = new GameObject("battle").transform;
                    WithTerrainCollider(terrain, collider =>
                    {
                        AddCoastalPlanting(set, collider, layout);
                        BuildSettlement(set, layout, collider);
                    });
                    MoveIslandOnlyDressing(set, island, layout);
                    BuildIsland(island, layout, roadHeight, fx);
                    BuildBattle(battle, layout, gate, roadHeight, fx);
                    battle.gameObject.SetActive(false);
                }

                if (!EditorSceneManager.SaveScene(scene, path))
                    throw new IOException($"Could not save {path}.");
            }
            finally
            {
                if (!replace)
                {
                    SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            var importer = AssetImporter.GetAtPath(path);
            importer.userData = Stamp(path, inputs);
            AssetDatabase.WriteImportSettingsIfDirty(path);
            Debug.Log($"Beauty scene ready: {path}");
        }

        private static void BuildSettlement(Transform set, BeautyLayout layout, MeshCollider terrain)
        {
            var buildings = Child(set, "Buildings");
            Place("town_hall", "TownHall_L4", 21, 10, 0);
            Place("barracks", "Barracks_L3", 2, 8);
            Place("workshop", "Workshop_L3", 14, 12);
            Place("storage", "Storage_L3", 11, 2);
            Place("house", "House", 3, 6);
            Place("house", "House", 10, 6, 90);
            Place("house", "House", 16, 1);
            Place("watchtower", "Watchtower", 1, 1);
            Place("watchtower", "Watchtower", 22, 1);

            var dockCell = Child(buildings, "Dock Cell");
            dockCell.position = layout.Reserve("dock", 3, 0, 180);
            Spawn(dockCell, "Buildings/Bld_Dock", DockLanding(dockCell.position, terrain, DockStep));

            Place("crystal", "Crystal", 2, 5);
            Place("crystal", "Crystal", 12, 6);
            Place("crystal", "Crystal", 20, 10);
            Place("tree", "Tree", 1, 12);
            Place("tree", "Tree", 5, 6);
            Place("tree", "Tree", 19, 12);
            Place("tree", "Tree", 22, 12);
            Place("crate", "Crate", 10, 2);
            Place("crate", "Crate", 10, 3, 90);
            Place("crate", "Crate", 11, 3);
            Place("crate", "Crate", 12, 3, 90);
            Place("crate", "Crate", 14, 2);
            Place("crate", "Crate", 14, 3, 90);

            AddCourtyards(Child(set, "Courtyard Props"), layout);

            void Place(string type, string prefab, int x, int z, int yaw = 180) =>
                Spawn(buildings, $"Buildings/Bld_{prefab}", layout.Reserve(type, x, z, yaw), yaw);
        }

        private static void AddCourtyards(Transform decor, BeautyLayout layout)
        {
            var gardens = Child(decor, "Gardens");
            (int X, int Z)[] gardenCorners = { (6, 0), (3, 11), (8, 0), (0, 10), (13, 5), (17, 12), (19, 1), (20, 12) };
            foreach (var (x, z) in gardenCorners)
            {
                var center = layout.ReserveGarden(x, z);
                Spawn(gardens, "Props/Prop_VeggiePlot", center + Vector3.forward * 0.35f, 180f);
                var edge = center - Vector3.forward * 1.15f;
                Spawn(gardens, "Props/Prop_Fence", edge);
                Spawn(gardens, "Props/Prop_FencePost", edge - Vector3.right * 1.05f);
                Spawn(gardens, "Props/Prop_FencePost", edge + Vector3.right * 1.05f);
            }

            var frontage = Child(decor, "Roadside");
            Spawn(frontage, "Props/Prop_Trophy_Gold", new Vector3(47f, 0f, 23.5f), 175f);
            Spawn(frontage, "Props/Prop_BookBanner", new Vector3(41f, 0f, 22.4f), 180f);
            Spawn(frontage, "Props/Prop_BookBanner", new Vector3(4f, 0f, 14f), 170f);
            Spawn(frontage, "Props/Prop_BookBanner", new Vector3(29f, 0f, 23.6f), 180f);

            float[] lampDistances = { 4f, 8f, 12f, 16.5f, 21f, 26f, 31f, 36.5f, 41f, 46f, 50f, 54f };
            for (int i = 0; i < lampDistances.Length; i++)
            {
                var road = layout.Road.AtDistance(lampDistances[i], out var forward);
                var side = Vector3.Cross(Vector3.up, forward) * (i % 2 == 0 ? 2.2f : -2.2f);
                var point = road + side;
                if (!layout.TryReserveLamp(point))
                {
                    point = road - side;
                    if (!layout.TryReserveLamp(point))
                        continue;
                }
                Spawn(frontage, "Props/Prop_Lamp", point, Yaw(road - point));
            }

            var planting = Child(decor, "Planting");
            string[] plants = { "Bush", "FlowerBush_Pink", "Fern_Cyan", "FlowerBush_Yellow", "Rock_A", "Fern_Cyan" };
            // Cover each free 2 x 2 patch with a shrub/rock and two nearby accents.
            // Alternate corners so the planting follows the yards rather than forming rows.
            for (int z = 0; z < layout.Rows; z += 2)
            for (int x = 0; x < layout.Columns; x += 2)
            {
                int patch = x / 2 + z / 2 * (layout.Columns / 2);
                for (int i = 0; i < 4; i++)
                {
                    int corner = (patch + i) % 4;
                    int column = x + corner % 2;
                    int row = z + corner / 2;
                    if (!layout.CanDressCell(column, row))
                        continue;
                    var center = PerfMath.CellCenter(column, row, layout.CellSize);
                    float yaw = patch * 137.5f;
                    Spawn(planting, "Environment/Env_" + plants[(patch + z / 2) % plants.Length],
                        center, yaw, 1.2f + (patch % 3) * 0.1f);
                    Spawn(planting, "Environment/Env_GrassTuft", center + new Vector3(-0.58f, 0f, 0.48f), yaw + 50f, 1.25f);
                    Spawn(planting, "Environment/Env_Rock_B", center + new Vector3(0.6f, 0f, -0.48f), yaw + 90f, 0.55f);
                    break;
                }
            }
        }

        private static void MoveIslandOnlyDressing(Transform set, Transform island, BeautyLayout layout)
        {
            var dressing = Child(island, "Dressing");
            Move("Buildings", Child(dressing, "Buildings"));
            Move("Corner Palms", Child(dressing, "Corner Palms"));
            Move("Wall Foot Planting", Child(dressing, "Wall Foot Planting"));
            var courtyards = Child(dressing, "Courtyard Props");
            Move("Courtyard Props/Gardens", Child(courtyards, "Gardens"));
            Move("Courtyard Props/Planting", Child(courtyards, "Planting"));
            Move("Courtyard Props/Roadside", Child(courtyards, "Roadside"));

            void Move(string path, Transform destination)
            {
                foreach (Transform prop in set.Find(path).Cast<Transform>().ToArray())
                {
                    if (prop.name == "PF_Bld_TownHall_L4")
                        continue;
                    if (prop.name != "Dock Cell" && prop.name != "PF_Prop_Lamp" && prop.name != "PF_Prop_Trophy_Gold" &&
                        prop.GetComponentsInChildren<Renderer>(true).All(renderer => layout.ClearOfBattleDressing(renderer.bounds)))
                        continue;

                    prop.SetParent(destination, true);
                    if (PrefabUtility.IsPartOfPrefabInstance(prop))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(prop);
                }
            }
        }

        private static void BuildIsland(Transform shot, BeautyLayout layout, float roadHeight, FxCatalog fx)
        {
            var camera = AddCamera(shot, new Vector3(0.65f, 46.9f, -64.55f), Quaternion.Euler(35f, 17f, 0f), 30f);
            var trophy = shot.Find("Dressing/Courtyard Props/Roadside/PF_Prop_Trophy_Gold").gameObject;
            var trophyBounds = BoundsOf(trophy);
            var star = new Vector3(trophyBounds.center.x, trophyBounds.max.y + 0.25f, trophyBounds.center.z);
            AddFx(Child(shot, "Effects"), fx, "FX-STAR", star, 0.4f);
            var patrol = Child(shot, "Patrol");
            string[] robots =
            {
                "Archer_Lv1", "Frost_Lv1", "Cannon_Lv1", "Archer_Lv1", "Frost_Lv2",
                "Cannon_Lv1", "Frost_Lv1", "Archer_Lv2", "Cannon_Lv1", "Archer_Lv1"
            };
            float[] distances = { 6f, 8.6f, 11.4f, 16f, 19f, 46f, 49f };
            var plaza = new[]
            {
                new Vector3(42f, 0f, 18.4f), new Vector3(44.1f, 0f, 17.2f), new Vector3(46.2f, 0f, 18.1f)
            };
            for (int i = 0; i < distances.Length; i++)
            {
                var position = layout.Road.AtDistance(distances[i], out var forward);
                position += Vector3.Cross(Vector3.up, forward) * (i % 2 == 0 ? 0.43f : -0.43f);
                position.y = roadHeight;
                var robot = Spawn(patrol, "Characters/Robot_" + robots[i], position, PatrolYaw(position, i));
                Pose(robot, "A_Robot_Walk", 0.08f + i * 0.13f, "A_Robot_Idle");
            }
            for (int i = 0; i < plaza.Length; i++)
            {
                var position = plaza[i] + Vector3.up * roadHeight;
                var robot = Spawn(patrol, "Characters/Robot_" + robots[distances.Length + i],
                    position, PatrolYaw(position, i));
                Pose(robot, "A_Robot_Idle", 0.21f + i * 0.26f);
            }

            var backdrop = Child(shot, "Backdrop");
            AddBackdrop("Env_Cloud_A", 0.16f, 0.94f, 5f, 0.70f);
            AddBackdrop("Env_Cloud_B", 0.84f, 0.95f, 7f, 0.60f);

            float PatrolYaw(Vector3 position, int index) =>
                Yaw(camera.transform.position - position) + (index % 3 - 1) * 25f;

            void AddBackdrop(string prefab, float x, float y, float height, float scale)
            {
                var ray = camera.ViewportPointToRay(new Vector3(x, y, 0f));
                var plane = new Plane(Vector3.up, new Vector3(0f, height, 0f));
                if (!plane.Raycast(ray, out float distance))
                    throw new InvalidOperationException($"Backdrop lies outside camera {camera.name}.");
                Spawn(backdrop, "Environment/" + prefab, ray.GetPoint(distance), 0f, scale);
            }
        }

        private static void BuildBattle(Transform shot, BeautyLayout layout, GameObject gate, float roadHeight, FxCatalog fx)
        {
            var camera = AddCamera(shot, new Vector3(63.64f, 36.22f, -5.25f), Quaternion.Euler(38f, 300f, -12f), 27f);
            var portal = Spawn(shot, "Props/Prop_MonsterPortal", gate.transform.position, gate.transform.eulerAngles.y);
            var wave = Child(shot, "Wave");
            // On the entry leg, on the ridge, and at the descent toward the hall.
            (string Kind, float Distance)[] enemies =
            {
                ("Normal", 5.9f), ("Fast", 7.25f), ("Normal", 8.6f), ("Fast", 9.95f),
                ("Normal", 25f), ("Fast", 26.3f), ("Tank", 27.9f), ("Normal", 29.5f), ("Normal", 30.9f),
                ("Normal", 46.4f), ("Tank", 47.9f), ("Fast", 49.4f), ("Normal", 50.8f)
            };
            var monsters = new List<Transform>(enemies.Length);
            for (int i = 0; i < enemies.Length; i++)
            {
                var position = layout.Road.AtDistance(enemies[i].Distance, out var forward);
                position += Vector3.Cross(Vector3.up, forward) * (i % 2 == 0 ? 0.32f : -0.36f);
                position.y = roadHeight;
                var monster = Spawn(wave, $"Characters/Monster_{enemies[i].Kind}", position, Yaw(forward));
                Pose(monster, "A_Monster_Walk", 0.05f + i * 0.071f);
                monsters.Add(monster.transform);
            }

            var positions = Child(shot, "Slots");
            var volley = Child(shot, "Volley");
            var effects = Child(shot, "Effects");
            string[] robots = { "Archer_Lv1", "Cannon_Lv2", "Frost_Lv3", "Archer_Lv3", "Cannon_Lv1" };
            string[] projectiles = { "Arrow", "Cannonball", "IceShard", "Arrow", "Cannonball" };
            if (layout.Slots.Length != robots.Length)
                throw new InvalidOperationException("Beauty battle requires the five standard slots.");

            for (int i = 0; i < layout.Slots.Length; i++)
            {
                var slot = layout.Slots[i];
                var pedestal = Spawn(positions, "Environment/Env_Pedestal", slot.Position);
                var target = monsters.OrderBy(monster => (monster.position - slot.Position).sqrMagnitude).First();
                var feet = new Vector3(slot.Position.x, BoundsOf(pedestal).max.y, slot.Position.z);
                var aim = target.position - feet;
                aim.y = 0f;
                var robot = Spawn(pedestal.transform, $"Characters/Robot_{robots[i]}", feet, Yaw(aim));
                Pose(robot, ArtImportRules.RobotAttack, 0f);

                // Aim at the target's torso on the same horizontal line as the weapon.
                var start = new Vector3(feet.x, roadHeight + ShotHeight, feet.z);
                var impact = new Vector3(target.position.x, start.y, target.position.z);
                float fraction = 0.44f + (i % 3) * 0.06f;
                var projectile = Spawn(volley, $"Projectiles/Proj_{projectiles[i]}", Vector3.Lerp(start, impact, fraction), Yaw(aim));
                if (ProjectedLength(camera, projectile, 1920, 1080) < MinimumProjectilePixels)
                {
                    projectile.transform.localScale *= 1.5f;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(projectile.transform);
                }

                switch (i)
                {
                    case 0:
                        AddMuzzle("FX-MUZZLE-ARROW", robot, aim, 0.85f);
                        AddFx(effects, fx, "FX-HIT-ARROW", impact, 0.5f);
                        break;
                    case 2:
                        AddFx(effects, fx, "FX-HIT-FROST", impact, 0.55f);
                        AddFx(effects, fx, "FX-SLOW", target.position + Vector3.up * 0.15f, 0.75f);
                        break;
                    case 4:
                        AddMuzzle("FX-MUZZLE-CANNON", robot, aim, 0.85f);
                        AddFx(effects, fx, "FX-EXPLODE", target.position + Vector3.up * 0.35f, 0.45f);
                        break;
                }
            }

            AddFx(effects, fx, "FX-MONSTER-DIE", monsters[5].position + Vector3.up * 0.55f, 0.5f);
            var rift = portal.transform.TransformPoint(new Vector3(0f, roadHeight + 0.22f, -1.65f));
            AddFx(effects, fx, "FX-PORTAL-SPAWN", rift, 0.75f);

            void AddMuzzle(string id, GameObject robot, Vector3 aim, float scale)
            {
                var muzzle = robot.GetComponentsInChildren<Transform>(true).Single(bone => bone.name == "muzzle");
                AddFx(effects, fx, id, muzzle.position, scale, Yaw(aim));
            }
        }

        private static void AddFx(Transform parent, FxCatalog catalog, string id, Vector3 position, float scale, float yaw = 0f)
        {
            if (!catalog.TryGet(id, out var entry) || entry.Prefab == null)
                throw new InvalidOperationException($"Beauty requires a VFX prefab for {id}.");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(entry.Prefab, parent);
            instance.name = id;
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            instance.transform.localScale *= scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            foreach (var system in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.playOnAwake = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(system);
            }
        }

        internal static float ProjectedLength(Camera camera, GameObject projectile, int width, int height)
        {
            var filter = projectile.GetComponentInChildren<MeshFilter>(true);
            var bounds = filter.sharedMesh.bounds;
            var tail = filter.transform.TransformPoint(new Vector3(bounds.center.x, bounds.center.y, bounds.min.z));
            var tip = filter.transform.TransformPoint(new Vector3(bounds.center.x, bounds.center.y, bounds.max.z));
            var span = camera.WorldToViewportPoint(tip) - camera.WorldToViewportPoint(tail);
            return new Vector2(span.x * width, span.y * height).magnitude;
        }

        private static void Pose(GameObject actor, string name, float phase, string fallback = null,
            bool playInGame = false)
        {
            var animator = actor.GetComponentInChildren<Animator>(true);
            if (animator == null || animator.runtimeAnimatorController == null)
                throw new InvalidOperationException($"{actor.name} requires the T-131 Animator controller.");
            var clips = animator.runtimeAnimatorController.animationClips;
            var clip = clips.SingleOrDefault(item => ArtImportRules.ClipName(item.name) == name)
                ?? clips.SingleOrDefault(item => ArtImportRules.ClipName(item.name) == fallback)
                ?? throw new InvalidOperationException($"Animation {name} is missing on {actor.name}.");
            string hitEvent = name == ArtImportRules.RobotAttack ? ArtImportRules.HitEvent : ArtImportRules.ContactEvent;
            float time = ArtImportRules.HitFrame(name).HasValue
                ? AnimationUtility.GetAnimationEvents(clip).Single(item => item.functionName == hitEvent).time
                : clip.length * phase;

            // AnimationMode restores preview values on exit. Direct sampling lets us save the
            // generic rig's local transforms as instance overrides. Preserve the FBX root's facing correction.
            var model = animator.transform;
            var position = model.localPosition;
            var rotation = model.localRotation;
            var scale = model.localScale;
            animator.enabled = false;
            clip.SampleAnimation(animator.gameObject, time);
            model.SetLocalPositionAndRotation(position, rotation);
            model.localScale = scale;
            animator.enabled = playInGame;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            foreach (var bone in model.GetComponentsInChildren<Transform>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(bone);
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.updateWhenOffscreen = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
            }
        }

        internal static void WithTerrainCollider(GameObject terrain, Action<MeshCollider> sample)
        {
            var islandLod = terrain.GetComponentInChildren<LODGroup>().GetLODs()[0].renderers.Single();
            var collider = islandLod.gameObject.AddComponent<MeshCollider>();
            bool previous = Physics.queriesHitBackfaces;
            try
            {
                collider.sharedMesh = islandLod.GetComponent<MeshFilter>().sharedMesh;
                Physics.queriesHitBackfaces = true;
                Physics.SyncTransforms();
                sample(collider);
            }
            finally
            {
                Physics.queriesHitBackfaces = previous;
                Object.DestroyImmediate(collider);
            }
        }

        private static void AddCoastalPlanting(Transform set, MeshCollider collider, BeautyLayout layout)
        {
            var coast = Child(set, "Corner Palms");
            var wallFoot = Child(set, "Wall Foot Planting");
            var entries = JArray.Parse(File.ReadAllText(BeautyLayout.RepoPath(BeautyLayout.ScatterConfig)))
                .Where(entry => (string)entry["model"] == "SM_Env_Palm");
            foreach (var entry in entries)
            {
                var point = BeautyLayout.Position(entry["posM"], 1f);
                bool nearXEdge = point.x < 8f || point.x > layout.Columns * layout.CellSize - 4f;
                bool nearZEdge = point.z < 4f || point.z > layout.Rows * layout.CellSize - 1f;
                if (!nearXEdge || !nearZEdge)
                    continue;
                Plant(coast, "Env_Palm", point, -(float)entry["rotDeg"], (float)entry["scale"]);
            }

            for (int x = 3; x < layout.Columns * layout.CellSize; x += 4)
            {
                var point = new Vector3(x, 0f, -3.1f);
                Plant(wallFoot, "Env_Bush", point, x * 19f, 1.05f);
                Plant(wallFoot, "Env_Fern_Cyan", point + new Vector3(0.75f, 0f, -0.4f), x * 38f, 0.9f);
            }
            for (int z = 12; z < layout.Rows * layout.CellSize; z += 4)
                Plant(wallFoot, "Env_FlowerBush_Yellow", new Vector3(-3.1f, 0f, z), z * 23f, 1.05f);

            void Plant(Transform parent, string prefab, Vector3 point, float yaw, float scale)
            {
                var ray = new Ray(point + Vector3.up * 1.5f, Vector3.down);
                if (collider.Raycast(ray, out var hit, 1.5f - SeaLevel - 0.1f))
                    Spawn(parent, "Environment/" + prefab, hit.point, yaw, scale);
            }
        }

        private static Camera AddCamera(Transform shot, Vector3 position, Quaternion rotation, float fov)
        {
            var camera = Child(shot, "Camera").gameObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = fov;
            camera.aspect = Aspect;
            camera.farClipPlane = 230f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(79, 214, 210, 255);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.transform.SetPositionAndRotation(position, rotation);
            return camera;
        }

        private static void AddLighting()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color32(255, 247, 232, 255);
            sun.useColorTemperature = true;
            sun.colorTemperature = 5300f;
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(44f, -37f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(184, 212, 248, 255);
            RenderSettings.ambientEquatorColor = new Color32(198, 196, 232, 255);
            RenderSettings.ambientGroundColor = new Color32(122, 128, 168, 255);
            var volume = new GameObject("Beauty Post").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = Load<VolumeProfile>(HighPost);
        }

        private static void AddSea(Transform set, BeautyLayout layout)
        {
            // T-133's shader samples a shoreline map in world space. Keep the island at the origin.
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Sea";
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.SetParent(set, false);
            sea.transform.localPosition = new Vector3(layout.Columns * layout.CellSize * 0.5f, SeaLevel,
                layout.Rows * layout.CellSize * 0.5f);
            sea.transform.localScale = new Vector3(60f, 1f, 60f);
            var renderer = sea.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Load<Material>(Water);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Vector3 DockLanding(Vector3 cell, MeshCollider terrain, Vector3 landing,
            float bankClearance = DryBeachHeight)
        {
            // The dock, boat and mooring are one mesh. Land the stone step on the dry slope
            // and keep the rest of the dock projecting seaward along -Z.
            var origin = new Vector3(cell.x + landing.x, SeaLevel + 0.035f, terrain.bounds.min.z - 1f);
            if (!terrain.Raycast(new Ray(origin, Vector3.forward), out var shore, cell.z - origin.z))
                throw new InvalidOperationException("The front dock has no exposed beach on the island mesh.");
            // The beach meets the sea at a very shallow angle, so the waterline reads as open water
            // under the shallow-water shader. Walk inland until the sand is visibly dry.
            for (float step = DockOverlap; step < cell.z - shore.point.z; step += 0.25f)
            {
                var probe = shore.point + Vector3.forward * step + Vector3.up * 20f;
                if (terrain.Raycast(new Ray(probe, Vector3.down), out var sand, 40f) && sand.point.y >= SeaLevel + bankClearance)
                    return sand.point - landing - Vector3.up * 0.02f;
            }
            throw new InvalidOperationException("The front dock has no dry sand beneath its landing.");
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static GameObject Spawn(Transform parent, string id, Vector3 position, float yaw = 0f, float scale = 1f)
        {
            int slash = id.IndexOf('/');
            var path = $"{ArtPrefabBuilder.PrefabFolder}/{id.Substring(0, slash)}/PF_{id.Substring(slash + 1)}.prefab";
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(path), parent);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            instance.transform.localScale *= scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            return instance;
        }

        internal static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException($"Missing Beauty asset: {path}");

        private static Bounds BoundsOf(GameObject obj)
        {
            var renderers = obj.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static float Yaw(Vector3 forward) => Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;

        private static string InputHash()
        {
            var artFolder = Path.GetDirectoryName(ArtPrefabBuilder.PrefabFolder);
            // Hash source files and import settings so an import during SaveScene cannot change the key.
            var files = Directory.EnumerateFiles(artFolder, "*", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(EditorFolder, "*.cs"))
                .Concat(new[]
                {
                    HighPost,
                    HighPost + ".meta",
                    "Assets/_Project/Editor/Art/ArtImportRules.cs",
                    "Assets/_Project/Editor/Art/ArtImportPostprocessor.cs",
                    "Assets/_Project/Sandbox/Perf/PerfMath.cs",
                    "Assets/_Project/Sandbox/Perf/PerfPath.cs",
                    "Packages/packages-lock.json",
                    "../" + BeautyLayout.IslandConfig,
                    "../" + BeautyLayout.CombatConfig,
                    "../" + BeautyLayout.ScatterConfig
                })
                .Select(path => path.Replace('\\', '/'))
                .OrderBy(path => path, StringComparer.Ordinal);
            using var sha = SHA256.Create();
            var inputs = files.Select(path => $"{path}:{FileHash(sha, path)}").Prepend(Application.unityVersion);
            return Hash128.Compute(string.Join("\n", inputs)).ToString();
        }

        private static bool HasCurrentStamp(string path, string inputs)
        {
            string expected = $"userData: {Stamp(path, inputs)}";
            // The SceneImporter instance can be recreated during SaveScene/import.
            return File.ReadLines(path + ".meta").Any(line => line.Trim() == expected);
        }

        private static string Stamp(string path, string inputs)
        {
            using var sha = SHA256.Create();
            return $"T-108:{inputs}:{FileHash(sha, path)}";
        }

        private static string FileHash(SHA256 sha, string path)
        {
            using var stream = File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(stream));
        }
    }
}
