using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DaoTriThuc.Sandbox.Perf.Editor
{
    internal sealed class PerfPlacement : IDisposable
    {
        private readonly List<MeshCollider> _ground = new List<MeshCollider>();
        private readonly List<MeshCollider> _road = new List<MeshCollider>();
        private readonly List<Bounds> _reserved;
        private readonly float _seaLevel;
        private readonly PerfPath _path;
        private readonly float _roadRadius;

        public PerfPlacement(GameObject terrain, GameObject road, LODGroup lodGroup, List<Bounds> reserved,
            float seaLevel, PerfPath path, float roadRadius)
        {
            _reserved = reserved;
            _seaLevel = seaLevel;
            _path = path;
            _roadRadius = roadRadius;
            foreach (var renderer in lodGroup.GetLODs()[0].renderers)
                AddCollider(renderer.GetComponent<MeshFilter>(), _ground);
            foreach (var filter in road.GetComponentsInChildren<MeshFilter>())
                AddCollider(filter, _road);
            Physics.SyncTransforms();

            if (_ground.Count == 0 || _road.Count == 0)
                throw new InvalidOperationException($"Placement needs mesh geometry on {terrain.name} and {road.name}.");
        }

        public Bounds AddBuildings(Transform parent, JObject island)
        {
            var grid = island["grid"];
            int columns = (int)grid["cols"];
            int rows = (int)grid["rows"];
            float cellSize = (float)grid["cellMm"] * 0.001f;
            Bounds townHall = default;
            var catalog = island["catalog"].ToDictionary(entry => (string)entry["type"]);
            foreach (var item in island["starting"])
            {
                string type = (string)item["type"];
                string model = type switch
                {
                    "town_hall" => "SM_Bld_TownHall",
                    "barracks" => "SM_Bld_Barracks",
                    "storage" => "SM_Bld_Storage",
                    _ => throw new InvalidOperationException($"No model mapping for {type}.")
                };

                int rotation = (int)item["rotation"];
                var footprint = catalog[type]["footprint"];
                bool turned = rotation % 180 != 0;
                int width = (int)footprint[turned ? 1 : 0];
                int depth = (int)footprint[turned ? 0 : 1];
                var cell = item["cell"];
                var position = PerfMath.CellCenter((int)cell[0], (int)cell[1], cellSize, width, depth);
                var building = PerfSceneBuilder.Building($"{model}_L{item["level"]}", parent, position, rotation);
                var bounds = PerfSceneBuilder.BoundsOf(building);
                _reserved.Add(bounds);
                if (type == "town_hall")
                    townHall = bounds;
                _reserved.Add(new Bounds(position, new Vector3(width * cellSize, 1f, depth * cellSize)));
            }

            const int houseCount = 8;
            var random = new System.Random(106);
            int placed = 0;
            var cells = Enumerable.Range(0, columns * rows).OrderBy(_ => random.Next());
            foreach (int cell in cells)
            {
                var position = PerfMath.CellCenter(cell % columns, cell / columns, cellSize);
                float half = cellSize * 0.5f;
                if (!IsClear(position, half) || !HouseGround(position, half))
                    continue;

                var house = PerfSceneBuilder.Building("SM_Bld_House", parent, position, 0f);
                house.name += $" {++placed}";
                _reserved.Add(new Bounds(position, new Vector3(cellSize, 1f, cellSize)));
                _reserved.Add(PerfSceneBuilder.BoundsOf(house));
                if (placed == houseCount)
                    return townHall;
            }

            throw new InvalidOperationException($"Only {placed} of {houseCount} houses fit on the island.");
        }

        public GameObject AddScatter(Transform parent, PerfSceneBuilder.Scatter[] scatter)
        {
            var plants = PerfSceneBuilder.Child(parent, "Standard Scatter");
            var extra = PerfSceneBuilder.Child(parent, "Extra Scatter");
            var occupied = new List<Vector3>(scatter.Length * 2);
            var grounded = new List<PerfSceneBuilder.Scatter>(scatter.Length);
            foreach (var entry in scatter)
            {
                var position = new Vector3(entry.Position[0], 0f, entry.Position[1]);
                if (!ScatterGround(position, out float height))
                {
                    Debug.LogWarning($"Skipping {entry.Model} at {position}: no ground above the sea.");
                    continue;
                }

                position.y = height;
                SpawnPlant(plants.transform, entry, position, -entry.Rotation);
                grounded.Add(entry);
                occupied.Add(position);
            }

            Debug.Log($"PerfIsland scatter: {grounded.Count}/{scatter.Length} source placements above sea Y={_seaLevel:F2} m.");
            var random = new System.Random(206);
            for (int i = 0; i < grounded.Count; i++)
            {
                var entry = grounded[i];
                Vector3 origin = occupied[i];
                bool placed = false;
                for (int attempt = 0; attempt < 384; attempt++)
                {
                    float angle = (float)(random.NextDouble() * 2d * Math.PI);
                    // Most copies stay near the source. Broaden the search around cliffs and tight corners.
                    float maxOffset = attempt < 128 ? 6f : 18f;
                    float offset = 1f + (float)random.NextDouble() * (maxOffset - 1f);
                    var candidate = origin + offset * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    if (!IsClear(candidate, 0.6f) ||
                        !ScatterGround(candidate, out float height))
                        continue;

                    candidate.y = height;
                    if ((attempt < 128 && Mathf.Abs(candidate.y - origin.y) > 0.8f) ||
                        occupied.Any(other => (other - candidate).sqrMagnitude < 0.8f * 0.8f))
                        continue;

                    SpawnPlant(extra.transform, entry, candidate, -entry.Rotation + (float)random.NextDouble() * 40f - 20f);
                    occupied.Add(candidate);
                    placed = true;
                    break;
                }

                if (!placed)
                    throw new InvalidOperationException($"Could not place extra {entry.Model} near {origin}.");
            }

            extra.SetActive(false);
            return extra;
        }

        private bool ScatterGround(Vector3 point, out float height)
        {
            // The coast material is visible from both sides. Use the same surfaces for placement.
            bool previous = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            try
            {
                return RayDown(_ground, point, 1.5f, _seaLevel + 0.1f, out height);
            }
            finally
            {
                Physics.queriesHitBackfaces = previous;
            }
        }

        private bool IsClear(Vector3 point, float half)
        {
            foreach (var bounds in _reserved)
            {
                if (point.x + half > bounds.min.x && point.x - half < bounds.max.x &&
                    point.z + half > bounds.min.z && point.z - half < bounds.max.z)
                    return false;
            }

            point.y = 0f;
            float clearance = _roadRadius + Mathf.Sqrt(2f) * half;
            if ((_path.Nearest(point) - point).sqrMagnitude < clearance * clearance ||
                RayDown(_road, point, 2f, -0.2f, out _))
                return false;

            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                if (RayDown(_road, point + new Vector3(x * half, 0f, z * half), 2f, -0.2f, out _))
                    return false;
            }

            return true;
        }

        private bool HouseGround(Vector3 point, float half)
        {
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                if (!RayDown(_ground, point + new Vector3(x * half * 0.95f, 0f, z * half * 0.95f), 15f, -0.1f,
                    out float height) || Mathf.Abs(height) > 0.08f)
                    return false;
            }

            return true;
        }

        private static void SpawnPlant(Transform parent, PerfSceneBuilder.Scatter entry, Vector3 position, float yaw)
        {
            var plant = PerfSceneBuilder.EnvironmentModel(entry.Model, parent, position, yaw);
            plant.transform.localScale = Vector3.one * entry.Scale;
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(plant.transform);
        }

        private static void AddCollider(MeshFilter filter, List<MeshCollider> colliders)
        {
            if (filter != null && filter.sharedMesh != null)
            {
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                colliders.Add(collider);
            }
        }

        private static bool RayDown(List<MeshCollider> colliders, Vector3 point, float top, float bottom, out float height)
        {
            var ray = new Ray(new Vector3(point.x, top, point.z), Vector3.down);
            height = float.NegativeInfinity;
            foreach (var collider in colliders)
            {
                if (collider.Raycast(ray, out var hit, top - bottom))
                    height = Mathf.Max(height, hit.point.y);
            }
            return !float.IsNegativeInfinity(height);
        }

        public void Dispose()
        {
            foreach (var collider in _ground.Concat(_road))
                Object.DestroyImmediate(collider);
        }
    }
}
