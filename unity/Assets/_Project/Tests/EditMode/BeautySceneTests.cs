using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DaoTriThuc.EditorTools.Art;
using DaoTriThuc.EditorTools.Beauty;
using DaoTriThuc.Presentation.Fx;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class BeautySceneTests
    {
        private static void WithSavedScene(Action<Dictionary<string, GameObject>> verify)
        {
            EnsureMainScene();
            BeautySceneBuilder.BuildAll();
            var preview = EditorSceneManager.OpenPreviewScene(BeautySceneBuilder.ScenePath);
            try
            {
                verify(preview.GetRootGameObjects().ToDictionary(root => root.name));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static void EnsureMainScene()
        {
            if (!SceneManager.GetActiveScene().isLoaded)
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TestCase("g1")]
        [TestCase("v2")]
        [TestCase("island-v2")]
        public void BuildWithSameInputsPreservesSceneAndMetaHashes(string variant)
        {
            EnsureMainScene();
            var (scene, build) = variant switch
            {
                "v2" => (BeautySceneBuilder.V2ScenePath, (Action)BeautySceneBuilder.BuildV2),
                "island-v2" => (BeautySceneBuilder.IslandV2ScenePath, (Action)BeautySceneBuilder.BuildIslandV2),
                _ => (BeautySceneBuilder.ScenePath, (Action)BeautySceneBuilder.BuildAll)
            };
            var importer = AssetImporter.GetAtPath(scene);
            if (importer != null)
            {
                // Exercise saving and immediately reusing a newly written scene even on a warm checkout.
                importer.userData = string.Empty;
                AssetDatabase.WriteImportSettingsIfDirty(scene);
            }

            build();
            string firstScene = Hash(scene);
            string firstMeta = Hash(scene + ".meta");
            var terrainFiles = variant == "v2"
                ? Enumerable.Range(0, 2).SelectMany(lod =>
                {
                    string asset = $"{BeautySceneBuilder.EditorFolder}/BeautyV2Terrain_LOD{lod}.asset";
                    return new[] { asset, asset + ".meta" };
                }).ToDictionary(path => path, Hash)
                : new Dictionary<string, string>();
            LogAssert.Expect(LogType.Log, $"Beauty scene ready (current): {scene}");
            build();
            Assert.That(Hash(scene), Is.EqualTo(firstScene));
            Assert.That(Hash(scene + ".meta"), Is.EqualTo(firstMeta));
            foreach (var terrain in terrainFiles)
                Assert.That(Hash(terrain.Key), Is.EqualTo(terrain.Value), terrain.Key);
        }

        [Test]
        public void IslandV2StagesGroupBOnTheG1IslandAndAlongTheShore()
        {
            EnsureMainScene();
            BeautySceneBuilder.BuildIslandV2();
            var scene = EditorSceneManager.OpenPreviewScene(BeautySceneBuilder.IslandV2ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects().ToDictionary(root => root.name);
                Assert.That(roots.Keys, Is.EquivalentTo(new[] { "Island Set", "Sun", "Beauty Post", "island-v2" }));
                var set = roots["Island Set"].transform;
                var terrain = set.Find("PF_Env_IslandBase").gameObject;
                var gate = set.Find("PF_Env_Gate").position;
                var shot = roots["island-v2"].transform;
                var camera = shot.Find("Camera").GetComponent<Camera>();
                var close = shot.Find(BeautySceneBuilder.IslandV2CloseCamera).GetComponent<Camera>();
                camera.aspect = BeautySceneBuilder.Aspect;
                close.aspect = BeautySceneBuilder.Aspect;
                Assert.That(close.fieldOfView, Is.InRange(27f, 30f));
                Assert.That(close.enabled, Is.False);
                float cell = new BeautyLayout().CellSize;

                var buildings = shot.Find("Buildings");
                Assert.That(buildings.Cast<Transform>().Select(item => item.name), Is.EquivalentTo(new[]
                {
                    "PF_Bld_TownHall_L4", "PF_Bld_Library_Lv1", "PF_Bld_Library_Lv2", "PF_Bld_Library_Lv3",
                    "PF_Bld_Forge_Lv1", "PF_Bld_Forge_Lv2", "PF_Bld_Forge_Lv3",
                    "PF_Bld_Fountain", "PF_Bld_Windmill", "PF_Bld_DockGrand"
                }));
                var dock = buildings.Find("PF_Bld_DockGrand");
                foreach (Transform building in buildings)
                {
                    if (building != dock)
                    {
                        AssertOnGrid(building, 0f);
                    }
                    var center = building.TransformPoint(building.GetComponent<BoxCollider>().center);
                    AssertVisible(camera, building.position, building.name);
                    AssertVisible(camera, center, building.name);
                    if (building != dock && building.name != "PF_Bld_TownHall_L4")
                        AssertVisible(close, center, building.name);
                }
                Assert.That(dock.position.x, Is.EqualTo(21f).Within(0.001f));
                Assert.That(dock.position.z, Is.Negative);
                BeautySceneBuilder.WithTerrainCollider(terrain, collider =>
                {
                    var landing = dock.TransformPoint(BeautySceneBuilder.DockGrandLanding);
                    Assert.That(collider.Raycast(new Ray(landing + Vector3.up, Vector3.down), out var bank, 2f), Is.True);
                    Assert.That(landing.y, Is.EqualTo(bank.point.y - 0.02f).Within(0.01f));
                    Assert.That(bank.point.y,
                        Is.GreaterThanOrEqualTo(BeautySceneBuilder.SeaLevel - 0.001f + BeautySceneBuilder.DockGrandBankClearance));
                    var box = dock.GetComponent<BoxCollider>();
                    var edge = dock.TransformPoint(new Vector3(box.center.x, 0f, box.center.z - box.size.z / 2f));
                    bool hitSeabed = collider.Raycast(new Ray(edge + Vector3.up, Vector3.down), out var seabed, 10f);
                    Assert.That(!hitSeabed || seabed.point.y < BeautySceneBuilder.SeaLevel, Is.True,
                        "The seaward end should extend over water.");
                });

                var props = shot.Find("Plaza Props").Cast<Transform>().ToArray();
                Assert.That(props.Select(item => item.name).Distinct(), Is.EquivalentTo(new[]
                {
                    "PF_Prop_FenceLong", "PF_Prop_ClassFlag",
                    "PF_Prop_StudentStatue", "PF_Prop_Torch", "PF_Prop_Cart"
                }));
                Assert.That(props.Count(item => item.name == "PF_Prop_FenceLong"), Is.GreaterThan(2));
                Assert.That(props.Count(item => item.name == "PF_Prop_Torch"), Is.GreaterThan(1));
                var layout = new BeautyLayout();
                foreach (var prop in props)
                {
                    AssertOnGrid(prop, cell / 2f);
                    Assert.That(layout.CanDressCell(Mathf.FloorToInt(prop.position.x / cell),
                        Mathf.FloorToInt(prop.position.z / cell)), Is.True, prop.name);
                    AssertVisible(camera, prop.position + Vector3.up, prop.name);
                }
                var settlement = shot.Find("Settlement").Cast<Transform>().ToArray();
                Assert.That(settlement.Count(item => item.name == "PF_Bld_House"), Is.GreaterThan(1));
                Assert.That(settlement.Count(item => item.name == "PF_Bld_Tree"), Is.GreaterThan(1));
                foreach (var resident in settlement)
                    AssertOnGrid(resident, cell / 2f);

                var monsters = shot.Find("Gate Monsters").Cast<Transform>().ToArray();
                Assert.That(monsters.Select(item => item.name),
                    Is.EquivalentTo(new[] { "PF_Monster_Flyer", "PF_Monster_Boss" }));
                foreach (var monster in monsters)
                {
                    Assert.That(monster.GetComponentInChildren<Animator>().enabled, Is.True, monster.name);
                    Assert.That(monster.position.y, Is.EqualTo(0f).Within(0.001f), monster.name);
                    Assert.That(Vector3.Distance(monster.position, gate), Is.LessThan(7f), monster.name);
                    var towardCamera = camera.transform.position - monster.position;
                    towardCamera.y = 0f;
                    Assert.That(Vector3.Dot(towardCamera.normalized, monster.forward), Is.GreaterThan(0.99f), monster.name);
                    AssertVisible(camera, monster.position + Vector3.up * 2.35f, monster.name);
                }

                void AssertOnGrid(Transform item, float offset)
                {
                    var position = item.position;
                    Assert.That(position.x, Is.EqualTo(Mathf.Round((position.x - offset) / cell) * cell + offset)
                        .Within(0.001f), item.name);
                    Assert.That(position.z, Is.EqualTo(Mathf.Round((position.z - offset) / cell) * cell + offset)
                        .Within(0.001f), item.name);
                }

                void AssertVisible(Camera view, Vector3 point, string name)
                {
                    var viewport = view.WorldToViewportPoint(point);
                    Assert.That(viewport.z, Is.Positive, name);
                    Assert.That(viewport.x, Is.InRange(0.03f, 0.97f), name);
                    Assert.That(viewport.y, Is.InRange(0.03f, 0.97f), name);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void V2PreviewStagesGroupAWithinTheBattleCamera()
        {
            EnsureMainScene();
            string g1 = BeautySceneBuilder.ScenePath;
            string g1Before = File.Exists(g1) ? Hash(g1) : null;
            BeautySceneBuilder.BuildV2();
            Assert.That(File.Exists(g1) ? Hash(g1) : null, Is.EqualTo(g1Before));
            var scene = EditorSceneManager.OpenPreviewScene(BeautySceneBuilder.V2ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects().ToDictionary(root => root.name);
                var shot = roots["v2"].transform;
                var camera = shot.Find("Camera").GetComponent<Camera>();
                var overview = shot.Find("Overview Camera").GetComponent<Camera>();
                camera.aspect = BeautySceneBuilder.Aspect;
                overview.aspect = BeautySceneBuilder.Aspect;
                Assert.That(camera.fieldOfView, Is.EqualTo(27f));
                var layout = new BeautyLayout();
                var targets = shot.GetComponentsInChildren<Animator>()
                    .Select(animator => animator.transform.parent)
                    .Where(actor => actor.name.StartsWith("PF_Monster_", StringComparison.Ordinal)).ToArray();

                var slots = shot.Find("Slots").Cast<Transform>().ToArray();
                Assert.That(slots, Has.Length.EqualTo(5));
                var expectedSlots = layout.Slots;
                for (int i = 0; i < slots.Length; i++)
                {
                    var pedestal = slots[i];
                    Assert.That(pedestal.name, Is.EqualTo("PF_Env_Pedestal"));
                    Assert.That(pedestal.position, Is.EqualTo(expectedSlots[i].Position));
                    var turret = pedestal.Cast<Transform>().Single(child => child.name.StartsWith("PF_Turret_", StringComparison.Ordinal));
                    Assert.That(turret.position.y, Is.GreaterThan(pedestal.position.y));
                    AssertInFrame(overview, turret.position + Vector3.up);
                    var target = targets.OrderBy(actor =>
                        BeautySceneBuilder.FlatDistanceSquared(actor.position, turret.position)).First();
                    var aim = target.position - turret.position;
                    aim.y = 0f;
                    var muzzle = turret.GetComponentsInChildren<Transform>().Single(node => node.name == "muzzle");
                    Assert.That(Vector3.Dot(muzzle.forward, aim.normalized), Is.GreaterThan(0.99f));
                }

                var squads = shot.Find("Squads").Cast<Transform>().ToArray();
                Assert.That(squads, Has.Length.EqualTo(2));
                foreach (var squad in squads)
                {
                    var actors = squad.Cast<Transform>().ToArray();
                    Assert.That(actors.Count(actor => actor.name == "PF_Robot_Guard"), Is.EqualTo(2));
                    Assert.That(actors.Count(actor => actor.name == "PF_Robot_Archer_Lv1"), Is.EqualTo(2));
                    Assert.That(actors.Count(actor => actor.name == "PF_Monster_Normal"), Is.EqualTo(2));
                    foreach (var actor in actors.Where(actor => actor.GetComponentInChildren<Animator>() != null))
                    {
                        Assert.That(actor.GetComponentInChildren<Animator>().enabled, Is.False, actor.name);
                        AssertInFrame(camera, actor.position + Vector3.up);
                        if (actor.name.StartsWith("PF_Robot_", StringComparison.Ordinal))
                        {
                            float height = camera.WorldToViewportPoint(actor.position + 1.8f * Vector3.up).y
                                - camera.WorldToViewportPoint(actor.position).y;
                            Assert.That(height, Is.GreaterThanOrEqualTo(0.04f), actor.name);
                        }
                    }
                }
                Assert.That(squads.Any(squad => squad.Cast<Transform>().Where(actor => actor.GetComponentInChildren<Animator>() != null)
                    .All(actor => (actor.position - layout.Road.Nearest(actor.position)).magnitude > 1.55f)), Is.True);

                var siege = shot.Find("Siege");
                foreach (string name in new[]
                {
                    "PF_Bld_House", "PF_Monster_Breaker",
                    "PF_Ruin_Overlay_Debris", "PF_Ruin_Overlay_Crack", "PF_Ruin_Overlay_Smoke"
                })
                    AssertInFrame(camera, siege.Find(name).position);

                var house = siege.Find("PF_Bld_House");
                var breaker = siege.Find("PF_Monster_Breaker");
                Assert.That(Vector3.Dot(breaker.forward, (house.position - breaker.position).normalized), Is.GreaterThan(0.99f));

                var terrain = roots["Island Set"].transform.Find("PF_Env_IslandBase").gameObject;
                AssertV2Breach(shot, terrain);

                var shore = shot.Find("Shore");
                var boat = shore.Find("PF_Prop_LandingBoat");
                var ramp = boat.GetComponentsInChildren<MeshFilter>().Single(filter => filter.name == "ramp");
                var toe = ramp.sharedMesh.vertices.Select(ramp.transform.TransformPoint).OrderByDescending(p => p.z).First();
                Assert.That(toe.z, Is.GreaterThan(boat.position.z + 3f));
                Assert.That(boat.position.y, Is.EqualTo(BeautySceneBuilder.SeaLevel).Within(0.01f));
                Assert.That(shore.Cast<Transform>().Count(child => child.name == "PF_Monster_Normal"), Is.EqualTo(3));
                AssertInFrame(overview, boat.position + Vector3.up);
                AssertInFrame(overview, boat.TransformPoint(new Vector3(0f, 0f, -3.1f)));
                AssertInFrame(overview, toe);
                BeautySceneBuilder.WithTerrainCollider(terrain, collider =>
                {
                    var waterline = new Vector3(boat.position.x, boat.position.y, collider.bounds.min.z - 1f);
                    Assert.That(collider.Raycast(new Ray(waterline, Vector3.forward), out var coast, 45f), Is.True);
                    Assert.That(boat.position.z, Is.InRange(coast.point.z - 3f, coast.point.z));
                    Assert.That(collider.Raycast(new Ray(toe + Vector3.up, Vector3.down), out var sand, 2f), Is.True);
                    Assert.That(sand.point.y, Is.EqualTo(toe.y).Within(0.12f));
                    Assert.That(sand.point.y, Is.GreaterThan(BeautySceneBuilder.SeaLevel));
                });

                void AssertInFrame(Camera view, Vector3 position)
                {
                    var point = view.WorldToViewportPoint(position);
                    Assert.That(point.z, Is.Positive, position.ToString());
                    Assert.That(point.x, Is.InRange(0.02f, 0.98f), position.ToString());
                    Assert.That(point.y, Is.InRange(0.02f, 0.98f), position.ToString());
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void AssertV2Breach(Transform shot, GameObject terrain)
        {
            var ruins = shot.GetComponentsInChildren<Transform>()
                .Single(node => node.name == "PF_Env_Wall_Ruined");
            Assert.That(ruins.position, Is.EqualTo(BeautySceneBuilder.V2BreachCenter));
            Assert.That(ruins.parent.Find("PF_Monster_Normal").position.x, Is.EqualTo(ruins.position.x));
            foreach (var lod in terrain.GetComponentInChildren<LODGroup>().GetLODs())
            {
                var filter = lod.renderers.Single().GetComponent<MeshFilter>();
                var original = PrefabUtility.GetCorrespondingObjectFromSource(filter).sharedMesh;
                var preview = filter.sharedMesh;
                Assert.That(preview, Is.Not.SameAs(original));
                var originalPoints = original.vertices.Select(filter.transform.TransformPoint).ToArray();
                var previewPoints = preview.vertices.Select(filter.transform.TransformPoint).ToArray();
                Assert.That(previewPoints.Take(originalPoints.Length), Is.EqualTo(originalPoints));
                for (int submesh = 0; submesh < original.subMeshCount; submesh++)
                {
                    var sourceFaces = Faces(original, submesh).ToArray();
                    var intact = sourceFaces.Where(face => !InBay(face, originalPoints)).ToArray();
                    Assert.That(intact.Length, Is.LessThan(sourceFaces.Length));
                    var previewFaces = Faces(preview, submesh).ToArray();
                    var intactPreview = previewFaces.Where(face => face.a < original.vertexCount
                        && face.b < original.vertexCount && face.c < original.vertexCount).ToArray();
                    Assert.That(intactPreview, Is.EqualTo(intact), "Terrain and every wall bay outside the breach are retained.");
                    Assert.That(previewFaces.Any(face => InBay(face, previewPoints)), Is.False, "The former wall must clear the opening.");
                }
            }

            static IEnumerable<(int a, int b, int c)> Faces(Mesh mesh, int submesh)
            {
                var triangles = mesh.GetTriangles(submesh);
                for (int i = 0; i < triangles.Length; i += 3)
                    yield return (triangles[i], triangles[i + 1], triangles[i + 2]);
            }

            static bool InBay((int a, int b, int c) face, Vector3[] points) =>
                BeautySceneBuilder.InV2WallBay(points[face.a], points[face.b], points[face.c]);
        }

        [Test]
        public void IslandBuildingsOccupyLegalDisjointCells()
        {
            WithSavedScene(roots =>
            {
                var expected = new Dictionary<string, (string Type, int Width, int Depth, int Count)>
                {
                    ["PF_Bld_TownHall_L4"] = ("town_hall", 2, 2, 1),
                    ["PF_Bld_Barracks_L3"] = ("barracks", 2, 2, 1),
                    ["PF_Bld_Workshop_L3"] = ("workshop", 2, 2, 1),
                    ["PF_Bld_Storage_L3"] = ("storage", 2, 1, 1),
                    ["PF_Bld_House"] = ("house", 1, 1, 3),
                    ["PF_Bld_Watchtower"] = ("watchtower", 1, 1, 2),
                    ["PF_Bld_Dock"] = ("dock", 2, 1, 1),
                    ["PF_Bld_Crystal"] = ("crystal", 1, 1, 3),
                    ["PF_Bld_Tree"] = ("tree", 1, 1, 4),
                    ["PF_Bld_Crate"] = ("crate", 1, 1, 6)
                };
                var buildings = IslandDressing(roots, "Buildings").ToArray();
                var dockCell = buildings.Single(item => item.name == "Dock Cell");
                Assert.That(dockCell.childCount, Is.EqualTo(1));
                var dock = dockCell.GetChild(0);
                Assert.That(dock.position.x, Is.EqualTo(dockCell.position.x).Within(0.001f));
                Assert.That(dock.position.z, Is.LessThan(dockCell.position.z));
                Assert.That(buildings.Select(item => PrefabName(item == dockCell ? dock : item)), Is.EquivalentTo(expected.SelectMany(pair =>
                    Enumerable.Repeat(pair.Key, pair.Value.Count))));
                var layout = new BeautyLayout();
                foreach (var item in buildings)
                {
                    var spec = expected[PrefabName(item == dockCell ? dock : item)];
                    int yaw = Mathf.RoundToInt(item.eulerAngles.y / 90f) * 90;
                    bool turned = yaw % 180 != 0;
                    int x = Mathf.RoundToInt(item.position.x / layout.CellSize - (turned ? spec.Depth : spec.Width) * 0.5f);
                    int z = Mathf.RoundToInt(item.position.z / layout.CellSize - (turned ? spec.Width : spec.Depth) * 0.5f);
                    var center = layout.Reserve(spec.Type, x, z, yaw);
                    Assert.That(Vector3.Distance(item.position, center), Is.LessThan(0.001f), item.name);
                }
                var patrol = Children(roots["island"], "Patrol");
                Assert.That(patrol.Length, Is.InRange(8, 12));
                Assert.That(patrol.Select(PrefabName).Distinct(), Does.Contain("PF_Robot_Archer_Lv1")
                    .And.Contain("PF_Robot_Cannon_Lv1").And.Contain("PF_Robot_Frost_Lv1"));
                Assert.That(patrol.Count(item => PrefabName(item).EndsWith("_Lv1", StringComparison.Ordinal)),
                    Is.GreaterThan(patrol.Length / 2));
                Assert.That(patrol.All(item => !item.GetComponentInChildren<Animator>().enabled), Is.True);

                var gardens = IslandDressing(roots, "Courtyard Props/Gardens").Select(PrefabName).ToArray();
                Assert.That(gardens.Count(item => item == "PF_Prop_VeggiePlot"), Is.EqualTo(8));
                Assert.That(gardens.Count(item => item == "PF_Prop_Fence"), Is.EqualTo(8));
                Assert.That(gardens.Count(item => item == "PF_Prop_FencePost"), Is.EqualTo(16));
                var frontage = IslandDressing(roots, "Courtyard Props/Roadside").Select(PrefabName).ToArray();
                Assert.That(frontage.Count(item => item == "PF_Prop_BookBanner"), Is.GreaterThanOrEqualTo(3));
                Assert.That(frontage.Count(item => item == "PF_Prop_Lamp"), Is.GreaterThanOrEqualTo(8));
                var planting = IslandDressing(roots, "Courtyard Props/Planting").ToArray();
                Assert.That(planting.Length, Is.GreaterThanOrEqualTo(120));
                Assert.That(planting.Select(PrefabName).Distinct(), Does.Contain("PF_Env_Fern_Cyan")
                    .And.Contain("PF_Env_GrassTuft").And.Contain("PF_Env_FlowerBush_Pink").And.Contain("PF_Env_Rock_B"));

                var islandCamera = roots["island"].GetComponentInChildren<Camera>();
                islandCamera.aspect = BeautySceneBuilder.Aspect;
                foreach (var robot in patrol)
                {
                    var toCamera = islandCamera.transform.position - robot.position;
                    toCamera.y = 0f;
                    Assert.That(Vector3.Angle(robot.forward, toCamera), Is.LessThanOrEqualTo(45f));
                }
                var dockView = islandCamera.WorldToViewportPoint(dock.position);
                Assert.That(dockView.x, Is.InRange(0.05f, 0.5f));
                Assert.That(dockView.y, Is.InRange(0.02f, 0.45f));
                var beach = roots["Island Set"].transform.Find("PF_Env_IslandBase").GetComponentInChildren<LODGroup>()
                    .GetLODs()[0].renderers.Single().GetComponent<MeshFilter>();
                var coast = beach.sharedMesh.vertices.Select(beach.transform.TransformPoint)
                    .Where(point => point.y >= BeautySceneBuilder.SeaLevel && point.y < -2.45f)
                    .Select(point => islandCamera.WorldToViewportPoint(point).x).ToArray();
                Assert.That(coast.Min(), Is.GreaterThan(0f));
                Assert.That(coast.Max(), Is.LessThan(1f));
                Assert.That(coast.Max() - coast.Min(), Is.InRange(0.9f, 0.99f));
            });
        }

        [Test]
        public void DockStepMeetsExposedBeachAndBoatSideFacesWater()
        {
            WithSavedScene(roots =>
            {
                var dock = roots["island"].transform.Find("Dressing/Buildings/Dock Cell").GetChild(0);
                var terrain = roots["Island Set"].transform.Find("PF_Env_IslandBase").gameObject;
                var step = dock.TransformPoint(BeautySceneBuilder.DockStep);
                Assert.That(step.y, Is.GreaterThan(BeautySceneBuilder.SeaLevel));
                Assert.That(dock.lossyScale, Is.EqualTo(Vector3.one));
                BeautySceneBuilder.WithTerrainCollider(terrain, collider =>
                {
                    var origin = new Vector3(step.x, BeautySceneBuilder.SeaLevel + 0.035f, collider.bounds.min.z - 1f);
                    Assert.That(collider.Raycast(new Ray(origin, Vector3.forward), out var shore, dock.parent.position.z - origin.z), Is.True);
                    Assert.That(collider.Raycast(new Ray(step + Vector3.up, Vector3.down), out var land, 2f), Is.True);
                    Assert.That(land.point.z - shore.point.z, Is.GreaterThanOrEqualTo(1f));
                    Assert.That(land.point.y, Is.EqualTo(step.y).Within(0.03f));
                    // Use the bounds of the beach triangle hit directly under the stone step.
                    var vertices = collider.sharedMesh.vertices;
                    var indices = collider.sharedMesh.triangles;
                    int triangle = land.triangleIndex * 3;
                    var sand = new Bounds(collider.transform.TransformPoint(vertices[indices[triangle]]), Vector3.zero);
                    for (int i = 1; i < 3; i++)
                        sand.Encapsulate(collider.transform.TransformPoint(vertices[indices[triangle + i]]));
                    var pier = dock.GetComponentsInChildren<MeshRenderer>().Single().bounds;
                    Assert.That(pier.Intersects(sand), Is.True);
                    // The landing sits on dry sand; the pier and boat stay at the wet edge of the beach.
                    Assert.That(pier.min.z, Is.LessThan(shore.point.z + 1.5f));
                    // The boat hull is alongside the pier, offset +X and extending out toward -Z.
                    var hull = dock.TransformPoint(new Vector3(0.92f, 0f, -1.5f));
                    Assert.That(collider.Raycast(new Ray(hull + Vector3.up, Vector3.down), out var seabed, 2f), Is.True);
                    Assert.That(seabed.point.y, Is.LessThan(BeautySceneBuilder.SeaLevel + BeautySceneBuilder.DryBeachHeight));
                });
            });
        }

        [Test]
        public void BattleDressingLeavesOneCellClearAroundRoadAndPedestals()
        {
            WithSavedScene(roots =>
            {
                var set = roots["Island Set"];
                var hall = set.transform.Find("Buildings/PF_Bld_TownHall_L4");
                var layout = new BeautyLayout();
                roots["island"].SetActive(false);
                roots["battle"].SetActive(true);
                Assert.That(hall.gameObject.activeInHierarchy, Is.True);
                foreach (string path in new[] { "Buildings", "Courtyard Props", "Corner Palms", "Wall Foot Planting" })
                {
                    foreach (var renderer in set.transform.Find(path).GetComponentsInChildren<Renderer>())
                    {
                        if (renderer.transform.IsChildOf(hall))
                            continue;
                        Assert.That(layout.ClearOfBattleDressing(renderer.bounds), Is.True, renderer.name);
                    }
                }
                Assert.That(Children(set, "Courtyard Props/Roadside").Select(PrefabName), Does.Not.Contain("PF_Prop_Lamp"));
                Assert.That(Children(roots["island"], "Dressing/Courtyard Props/Roadside").Select(PrefabName),
                    Does.Contain("PF_Prop_Lamp"));
            });
        }

        [Test]
        public void BattleUsesFiveStandardSlotsWithPosedRobotsAndThirteenEnemies()
        {
            WithSavedScene(roots =>
            {
                var battle = roots["battle"];
                Assert.That(battle.activeSelf, Is.False);
                var pedestals = Children(battle, "Slots");
                var monsters = Children(battle, "Wave");
                var shots = Children(battle, "Volley");
                var layout = new BeautyLayout();
                var slots = layout.Slots;
                Assert.That(pedestals.Select(PrefabName), Is.EqualTo(Enumerable.Repeat("PF_Env_Pedestal", 5)));
                Assert.That(monsters.Select(PrefabName), Is.EquivalentTo(
                    Enumerable.Repeat("PF_Monster_Normal", 7).Concat(Enumerable.Repeat("PF_Monster_Fast", 4))
                        .Concat(Enumerable.Repeat("PF_Monster_Tank", 2))));
                Assert.That(shots.Select(PrefabName), Is.EquivalentTo(new[]
                    { "PF_Proj_Arrow", "PF_Proj_Arrow", "PF_Proj_Cannonball", "PF_Proj_Cannonball", "PF_Proj_IceShard" }));
                Assert.That(battle.GetComponentsInChildren<Animator>(true), Has.Length.EqualTo(18));

                var camera = battle.GetComponentInChildren<Camera>(true);
                camera.aspect = BeautySceneBuilder.Aspect;
                var hall = roots["Island Set"].transform.Find("Buildings/PF_Bld_TownHall_L4");
                var roof = hall.GetComponentsInChildren<Renderer>().Max(renderer => renderer.bounds.max.y);
                Assert.That(pedestals.Concat(monsters).Concat(shots)
                    .Select(item => camera.WorldToViewportPoint(item.position))
                    .Append(camera.WorldToViewportPoint(hall.position))
                    .Append(camera.WorldToViewportPoint(new Vector3(hall.position.x, roof, hall.position.z))),
                    Is.All.Matches<Vector3>(point => point.x > 0f && point.x < 1f && point.y > 0f && point.y < 1f && point.z > 0f));
                Assert.That(camera.WorldToViewportPoint(hall.position).x,
                    Is.GreaterThan(camera.WorldToViewportPoint(pedestals[0].position).x));
                float roadHeight = roots["Island Set"].transform.Find("PF_Env_Path_Standard")
                    .GetComponentsInChildren<Renderer>(true).Max(renderer => renderer.bounds.max.y);
                var gaps = monsters.Skip(1).Select((item, index) => Vector3.Distance(item.position, monsters[index].position)).ToArray();
                Assert.That(gaps.Count(gap => gap > 4f), Is.EqualTo(2));
                Assert.That(gaps.Where(gap => gap <= 4f), Is.All.LessThan(2.2f));

                string[] expectedRobots = { "Archer_Lv1", "Cannon_Lv2", "Frost_Lv3", "Archer_Lv3", "Cannon_Lv1" };
                var preview = EditorSceneManager.NewPreviewScene();
                try
                {
                    for (int i = 0; i < pedestals.Length; i++)
                    {
                        var pedestal = pedestals[i];
                        Assert.That(Vector3.Distance(pedestal.position, slots[i].Position), Is.LessThan(0.001f));
                        var robot = pedestal.Find("PF_Robot_" + expectedRobots[i]);
                        Assert.That(robot, Is.Not.Null);
                        Assert.That(PrefabName(robot), Is.EqualTo("PF_Robot_" + expectedRobots[i]));
                        Assert.That(robot.position.y, Is.GreaterThan(pedestal.position.y));
                        Assert.That(robot.position.x, Is.EqualTo(pedestal.position.x).Within(0.001f));
                        Assert.That(robot.position.z, Is.EqualTo(pedestal.position.z).Within(0.001f));
                        Assert.That(pedestal.GetComponentsInChildren<Renderer>(true)
                            .Where(renderer => !renderer.transform.IsChildOf(robot))
                            .SelectMany(renderer => renderer.sharedMaterials)
                            .Any(material => material.IsKeywordEnabled("_EMISSION")), Is.True);
                        var target = monsters.OrderBy(monster => (monster.position - pedestal.position).sqrMagnitude).First();
                        var aim = target.position - robot.position;
                        aim.y = 0f;
                        Assert.That(Vector3.Dot(aim.normalized, robot.forward), Is.GreaterThan(0.999f));
                        if (i == 0)
                            Assert.That(aim.magnitude, Is.InRange(3f, 4f));

                        var shot = shots[i];
                        var origin = new Vector3(robot.position.x, roadHeight + 1.2f, robot.position.z);
                        float progress = Vector3.Dot(shot.position - origin, aim) / aim.sqrMagnitude;
                        Assert.That(progress, Is.InRange(0.4f, 0.6f), shot.name);
                        Assert.That(Vector3.Distance(shot.position, origin + aim * progress), Is.LessThan(0.001f), shot.name);
                        Assert.That(Vector3.Dot(aim.normalized, shot.forward), Is.GreaterThan(0.999f), shot.name);
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                            PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(shot.gameObject));
                        float scale = shot.localScale.z / prefab.transform.localScale.z;
                        float originalPixels = BeautySceneBuilder.ProjectedLength(camera, shot.gameObject, 1920, 1080) / scale;
                        bool enlarge = originalPixels < BeautySceneBuilder.MinimumProjectilePixels;
                        Assert.That(scale, Is.EqualTo(enlarge ? 1.5f : 1f).Within(0.001f), shot.name);
                        CheckPose(preview, robot, ArtImportRules.RobotAttack, 0f);
                    }
                    float[] distances = { 5.9f, 7.25f, 8.6f, 9.95f, 25f, 26.3f, 27.9f, 29.5f, 30.9f, 46.4f, 47.9f, 49.4f, 50.8f };
                    for (int i = 0; i < monsters.Length; i++)
                    {
                        var point = monsters[i].position;
                        point.y = 0f;
                        Assert.That(Vector3.Distance(point, layout.Road.Nearest(point)), Is.LessThan(0.37f));
                        layout.Road.AtDistance(distances[i], out var forward);
                        Assert.That(Vector3.Dot(monsters[i].forward, forward), Is.GreaterThan(0.999f), monsters[i].name);
                        CheckPose(preview, monsters[i], "A_Monster_Walk", 0.05f + i * 0.071f);
                    }
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(preview);
                }
            });
        }

        [Test]
        public void BeautyEffectsMatchCatalogAndFreezeWithVisibleParticles()
        {
            WithSavedScene(roots =>
            {
                var catalog = BeautySceneBuilder.Load<FxCatalog>(BeautySceneBuilder.FxCatalogPath);
                var island = roots["island"];
                var battle = roots["battle"];
                var battleCamera = battle.GetComponentInChildren<Camera>(true);
                battleCamera.aspect = BeautySceneBuilder.Aspect;
                Verify(island, new[] { "FX-STAR" });
                island.SetActive(false);
                battle.SetActive(true);
                Verify(battle, new[]
                {
                    "FX-MUZZLE-ARROW", "FX-MUZZLE-CANNON", "FX-HIT-ARROW", "FX-EXPLODE",
                    "FX-HIT-FROST", "FX-SLOW", "FX-MONSTER-DIE", "FX-PORTAL-SPAWN"
                });

                var slots = Children(battle, "Slots");
                CheckMuzzle("FX-MUZZLE-ARROW", slots[0]);
                CheckMuzzle("FX-MUZZLE-CANNON", slots[4]);

                void Verify(GameObject shot, string[] expected)
                {
                    var effects = Children(shot, "Effects");
                    Assert.That(effects.Select(effect => effect.name), Is.EquivalentTo(expected));
                    BeautyCapture.SimulateEffects(shot);
                    foreach (var effect in effects)
                    {
                        Assert.That(catalog.TryGet(effect.name, out var entry), Is.True, effect.name);
                        Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(effect.gameObject), Is.EqualTo(entry.Prefab));
                        var systems = effect.GetComponentsInChildren<ParticleSystem>();
                        Assert.That(systems.All(system => !system.main.playOnAwake && !system.isPlaying), Is.True, effect.name);
                        Assert.That(systems.Sum(system => system.particleCount), Is.Positive, effect.name);
                        if (shot == battle)
                        {
                            var point = battleCamera.WorldToViewportPoint(effect.position);
                            Assert.That(point.z, Is.Positive, effect.name);
                            Assert.That(point.x, Is.InRange(0.02f, 0.98f), effect.name);
                            Assert.That(point.y, Is.InRange(0.02f, 0.98f), effect.name);
                        }
                    }
                }

                void CheckMuzzle(string id, Transform slot)
                {
                    var muzzle = slot.GetComponentsInChildren<Transform>().Single(bone => bone.name == "muzzle");
                    var effect = battle.transform.Find("Effects/" + id);
                    Assert.That(Vector3.Distance(effect.position, muzzle.position), Is.LessThan(0.001f));
                }
            });
        }

        [Test]
        public void BattleForegroundCutKeepsSourceTerrainAndMaterialSlots()
        {
            WithSavedScene(roots =>
            {
                var lods = roots["Island Set"].transform.Find("PF_Env_IslandBase").GetComponentInChildren<LODGroup>();
                var filter = lods.GetLODs()[0].renderers.Single().GetComponent<MeshFilter>();
                var source = filter.sharedMesh;
                int indexCount = source.triangles.Length;
                var cutaway = BeautyCapture.CutBattleForeground(filter, new BeautyLayout());
                try
                {
                    Assert.That(filter.sharedMesh, Is.SameAs(source));
                    Assert.That(source.triangles.Length, Is.EqualTo(indexCount));
                    Assert.That(cutaway.subMeshCount, Is.EqualTo(source.subMeshCount));
                    Assert.That(cutaway.triangles.Length, Is.InRange(indexCount / 2, indexCount - 1));
                }
                finally
                {
                    Object.DestroyImmediate(cutaway);
                }
            });
        }

        [Test]
        public void EveryRendererUsesProjectMaterialsAndEveryModelComesFromProjectPrefabs()
        {
            WithSavedScene(roots =>
            {
                var renderers = roots.Values.SelectMany(root => root.GetComponentsInChildren<Renderer>(true)).ToArray();
                Assert.That(renderers, Is.Not.Empty);
                foreach (var renderer in renderers)
                {
                    var particle = renderer as ParticleSystemRenderer;
                    if (particle != null && !particle.enabled)
                        continue;
                    var materials = renderer.sharedMaterials;
                    Assert.That(materials, Is.Not.Empty, renderer.name);
                    for (int slot = 0; slot < materials.Length; slot++)
                    {
                        var material = materials[slot];
                        if (particle != null && slot == 1 && material == null && !particle.GetComponent<ParticleSystem>().trails.enabled)
                            continue;
                        Assert.That(material, Is.Not.Null, renderer.name);
                        string folder = particle == null ? "Assets/_Project/Art/Materials/" : "Assets/_Project/Art/VFX/Materials/";
                        Assert.That(AssetDatabase.GetAssetPath(material), Does.StartWith(folder));
                        Assert.That(material.shader, Is.Not.Null, material.name);
                        Assert.That(material.shader.name, Is.Not.EqualTo("Hidden/InternalErrorShader"), material.name);
                        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                            Assert.That(material.shader.isSupported, Is.True, material.name);
                    }
                    if (renderer.gameObject != roots["Island Set"].transform.Find("Sea").gameObject)
                    {
                        var instance = PrefabUtility.GetOutermostPrefabInstanceRoot(renderer.gameObject);
                        string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instance);
                        string folder = particle == null ? ArtPrefabBuilder.PrefabFolder + "/" : "Assets/_Project/Art/VFX/";
                        Assert.That(path, Does.StartWith(folder), renderer.name);
                    }
                }
            });
        }

        private static void CheckPose(Scene preview, Transform actor, string name, float phase)
        {
            var posedAnimator = actor.GetComponentsInChildren<Animator>(true).Single();
            Assert.That(posedAnimator.transform, Is.EqualTo(actor.Find("Model")), actor.name);
            Assert.That(posedAnimator.enabled, Is.False, actor.name);
            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(actor.gameObject);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var copy = (GameObject)PrefabUtility.InstantiatePrefab(source, preview);
            try
            {
                var animator = copy.GetComponentsInChildren<Animator>(true).Single();
                animator.enabled = false;
                Assert.That(Quaternion.Angle(posedAnimator.transform.localRotation, animator.transform.localRotation),
                    Is.LessThan(0.15f), actor.name);
                var clip = animator.runtimeAnimatorController.animationClips.Single(item => ArtImportRules.ClipName(item.name) == name);
                float time = name == ArtImportRules.RobotAttack
                    ? AnimationUtility.GetAnimationEvents(clip).Single(item => item.functionName == ArtImportRules.HitEvent).time
                    : clip.length * phase;
                var referenceBones = animator.GetComponentsInChildren<Transform>(true).Skip(1).ToArray();
                var rest = referenceBones.Select(bone => (bone.localPosition, bone.localRotation)).ToArray();
                clip.SampleAnimation(animator.gameObject, time);
                var bones = posedAnimator.GetComponentsInChildren<Transform>(true).Skip(1).ToArray();
                Assert.That(bones.Select(bone => bone.name), Is.EqualTo(referenceBones.Select(bone => bone.name)));
                bool changed = false;
                for (int i = 0; i < bones.Length; i++)
                {
                    Assert.That(Vector3.Distance(bones[i].localPosition, referenceBones[i].localPosition), Is.LessThan(0.001f));
                    Assert.That(Quaternion.Angle(bones[i].localRotation, referenceBones[i].localRotation), Is.LessThan(0.15f));
                    changed |= Vector3.Distance(rest[i].localPosition, referenceBones[i].localPosition) > 0.001f ||
                        Quaternion.Angle(rest[i].localRotation, referenceBones[i].localRotation) > 0.15f;
                }
                Assert.That(changed, Is.True, $"{actor.name} {name} must animate at least one saved transform.");
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        private static Transform[] Children(GameObject root, string name) => root.transform.Find(name).Cast<Transform>().ToArray();

        private static IEnumerable<Transform> IslandDressing(Dictionary<string, GameObject> roots, string path) =>
            Children(roots["Island Set"], path).Concat(Children(roots["island"], "Dressing/" + path));

        private static string PrefabName(Transform item) => Path.GetFileNameWithoutExtension(
            PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item.gameObject));

        private static string Hash(string path)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(stream));
        }
    }
}
