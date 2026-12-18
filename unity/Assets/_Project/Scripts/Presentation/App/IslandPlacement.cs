using System.Linq;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Domain.Economy;
using DaoTriThuc.Domain.Island;
using UnityEngine;
using Command = DaoTriThuc.Application.Ports.IslandCommand;

namespace DaoTriThuc.Presentation.App
{
    public sealed class IslandPlacement
    {
        readonly IslandRules rules;
        readonly IslandState snapshot;
        readonly Wallet wallet;
        readonly Building source;
        Command pending;
        public BuildingType Type { get; }
        public GridCell Cell { get; private set; }
        public int Rotation { get; private set; }
        public IslandPreview Result { get; private set; }
        public bool Active { get; private set; } = true;
        public int Width => Rotation % 2 == 0 ? Type.Width : Type.Height;
        public int Height => Rotation % 2 == 0 ? Type.Height : Type.Width;
        public float Unit => rules.Grid.CellMm * .001f;
        public Vector3 Center => new((Cell.Column + Width * .5f) * Unit, .06f, (Cell.Row + Height * .5f) * Unit);

        public IslandPlacement(IslandRules rules, IslandState state, int materials, string type, string id = null)
        {
            this.rules = rules;
            snapshot = state;
            wallet = new Wallet(materials);
            Type = rules.Catalog[type];
            source = id == null ? null : state.Buildings.Single(b => b.Id == id);
            Preview(source?.Cell ?? new GridCell(4, 1), source?.Rotation ?? 0);
        }

        public static bool Ground(Ray ray, out Vector3 point)
        {
            bool hit = new Plane(Vector3.up, -.06f).Raycast(ray, out float distance);
            point = ray.GetPoint(distance);
            return hit;
        }

        public GridCell Snap(Vector3 point) => new(
            Mathf.FloorToInt(point.x / Unit - (Width - 1) * .5f),
            Mathf.FloorToInt(point.z / Unit - (Height - 1) * .5f));

        public void Preview(GridCell cell, int rotation)
        {
            if (!Active || (Result != null && Cell == cell && Rotation == rotation)) return;
            Cell = cell;
            Rotation = rotation;
            var pair = new[] { cell.Column, cell.Row };
            DaoTriThuc.Domain.Island.IslandCommand preview;
            if (source == null)
            {
                preview = new Build("preview", Type.Type, cell, rotation);
                pending = new("build", Type.Type, pair, rotation);
            }
            else if (source.Stored)
            {
                preview = new PlaceStored(new Placement(source.Id, cell, rotation));
                pending = new("place_stored", Cell: pair, Rotation: rotation, BuildingId: source.Id);
            }
            else
            {
                var layout = snapshot.Buildings.Where(b => !b.Stored).Select(b =>
                    b.Id == source.Id ? new Placement(b.Id, cell, rotation)
                        : new Placement(b.Id, b.Cell.Value, b.Rotation)).ToArray();
                preview = new SaveLayout(layout);
                pending = new("save_layout", Placements: layout.Select(p => new BuildingPlacement(
                    p.Id, new[] { p.Cell.Column, p.Cell.Row }, p.Rotation)).ToArray());
            }
            Result = rules.Preview(snapshot, wallet, snapshot.Version, preview);
        }

        public Command Drop()
        {
            if (!Active || !Result.Valid) return null;
            Active = false;
            return pending;
        }

        public void Cancel()
        {
            Active = false;
            if (source?.Cell is GridCell original) Cell = original;
            Rotation = source?.Rotation ?? 0;
        }
    }
}
