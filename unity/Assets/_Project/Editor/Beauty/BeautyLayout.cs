using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using DaoTriThuc.Sandbox.Perf;
using Newtonsoft.Json.Linq;
using UnityEngine;

[assembly: InternalsVisibleTo("DaoTriThuc.Tests.EditMode")]

namespace DaoTriThuc.EditorTools.Beauty
{
    internal sealed class BeautyLayout
    {
        internal const string IslandConfig = "content/config/island.json";
        internal const string CombatConfig = "content/config/combat.json";
        internal const string ScatterConfig = "art/blender/environment/scatter_standard.json";
        // The art road is wider than the gameplay corridor and ends in an authored paved apron.
        private const float PavedHalfWidth = 1.55f;
        private static readonly Rect Apron = Rect.MinMaxRect(39.8f, 9.5f, 51.4f, 19.7f);

        internal static string RepoPath(string relative) =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "../..", relative));

        internal readonly float CellSize;
        internal readonly int Columns;
        internal readonly int Rows;
        internal readonly PerfPath Road;
        internal readonly (int Id, Vector3 Position)[] Slots;
        private readonly float _roadRadius;
        private readonly Dictionary<string, JToken> _catalog;
        private readonly HashSet<Vector2Int> _used = new HashSet<Vector2Int>();

        internal BeautyLayout()
        {
            var island = JObject.Parse(File.ReadAllText(RepoPath(IslandConfig)));
            var grid = island["grid"];
            CellSize = (int)grid["cellMm"] * 0.001f;
            Columns = (int)grid["cols"];
            Rows = (int)grid["rows"];
            _catalog = island["catalog"].ToDictionary(entry => (string)entry["type"]);

            var combat = JObject.Parse(File.ReadAllText(RepoPath(CombatConfig)));
            var standard = combat["layouts"].Single(item => (string)item["id"] == "standard");
            Road = new PerfPath(standard["pathWaypointsMm"].Select(point => Position(point, 0.001f)).ToArray());
            _roadRadius = Mathf.Max(PavedHalfWidth, (float)standard["pathCorridorMm"] * 0.0005f);
            Slots = standard["slots"].Select(slot => ((int)slot["id"], Position(slot["posMm"], 0.001f)))
                .OrderBy(slot => slot.Item1).ToArray();
        }

        internal Vector3 Reserve(string type, int column, int row, int yaw)
        {
            var entry = _catalog[type];
            bool turned = yaw % 180 != 0;
            int width = (int)entry["footprint"][turned ? 1 : 0];
            int depth = (int)entry["footprint"][turned ? 0 : 1];
            return Reserve(type, column, row, width, depth, (bool?)entry["edgeOnly"] == true);
        }

        internal Vector3 Reserve(string type, int column, int row, int width, int depth, bool edgeOnly = false)
        {
            if (column < 0 || row < 0 || column + width > Columns || row + depth > Rows)
                throw new InvalidOperationException($"{type} at ({column},{row}) exceeds the island grid.");
            if (edgeOnly && column != 0 && row != 0 &&
                column + width != Columns && row + depth != Rows)
                throw new InvalidOperationException($"{type} must touch an island edge.");

            // A circumscribed circle reserves every cell the corridor could graze, including corners.
            for (int x = column; x < column + width; x++)
            for (int z = row; z < row + depth; z++)
            {
                if (!CanDressCell(x, z))
                    throw new InvalidOperationException($"{type} meets an occupied cell, battle slot or road at ({x},{z}).");
                _used.Add(new Vector2Int(x, z));
            }

            return PerfMath.CellCenter(column, row, CellSize, width, depth);
        }

        internal bool CanDressCell(int column, int row)
        {
            if (column < 0 || row < 0 || column >= Columns || row >= Rows ||
                _used.Contains(new Vector2Int(column, row)))
                return false;

            var center = PerfMath.CellCenter(column, row, CellSize);
            var cell = new Rect(column * CellSize, row * CellSize, CellSize, CellSize);
            float halfDiagonal = CellSize * Mathf.Sqrt(0.5f);
            return !Apron.Overlaps(cell) && ClearOfBattle(center, _roadRadius + halfDiagonal, 1f + halfDiagonal);
        }

        internal Vector3 ReserveGarden(int column, int row)
        {
            for (int x = column; x < column + 2; x++)
            for (int z = row; z < row + 2; z++)
            {
                if (!CanDressCell(x, z))
                    throw new InvalidOperationException($"Garden meets an occupied cell, battle slot or road at ({x},{z}).");
                _used.Add(new Vector2Int(x, z));
            }
            return PerfMath.CellCenter(column, row, CellSize, 2, 2);
        }

        internal bool TryReserveLamp(Vector3 point)
        {
            var cell = new Vector2Int(Mathf.FloorToInt(point.x / CellSize), Mathf.FloorToInt(point.z / CellSize));
            if (cell.x < 0 || cell.y < 0 || cell.x >= Columns || cell.y >= Rows ||
                Apron.Contains(new Vector2(point.x, point.z)) || !ClearOfBattle(point, _roadRadius + 0.45f, 1.65f))
                return false;
            return _used.Add(cell);
        }

        internal bool ClearOfBattleDressing(Bounds bounds)
        {
            // The horizontal circle encloses the renderer bounds, including overhanging branches.
            var center = new Vector3(bounds.center.x, 0f, bounds.center.z);
            float extent = new Vector2(bounds.extents.x, bounds.extents.z).magnitude;
            const float pedestalHalfDiagonal = 1.414214f;
            return ClearOfBattle(center, _roadRadius + CellSize + extent, pedestalHalfDiagonal + CellSize + extent);
        }

        private bool ClearOfBattle(Vector3 point, float roadClearance, float slotClearance) =>
            (point - Road.Nearest(point)).sqrMagnitude > roadClearance * roadClearance &&
            Slots.All(slot => (point - slot.Position).sqrMagnitude > slotClearance * slotClearance);

        internal static Vector3 Position(JToken coordinates, float scale) =>
            new Vector3((float)coordinates[0] * scale, 0f, (float)coordinates[1] * scale);
    }
}
