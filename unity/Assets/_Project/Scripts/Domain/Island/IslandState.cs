using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Domain.Economy;

namespace DaoTriThuc.Domain.Island
{
    public sealed record Building(string Id, string Type, int Level, GridCell? Cell, int Rotation, int Invested,
        StructureRepairStatus Status = StructureRepairStatus.Intact, int RepairCost = 0)
    {
        public bool Stored => Cell == null;
    }

    public sealed class IslandState
    {
        public IslandState(int version, IEnumerable<Building> buildings)
        {
            Version = version;
            Buildings = Array.AsReadOnly(buildings.ToArray());
            if (Buildings.Any(item => item.Invested < 0 || item.RepairCost < 0) ||
                Buildings.Select(item => item.Id).Distinct().Count() != Buildings.Count)
            {
                throw new ArgumentException("Invalid investment, repair cost or duplicate ID.", nameof(buildings));
            }
        }

        public int Version { get; }
        public IReadOnlyList<Building> Buildings { get; }
        public int BuildScore => Buildings.Sum(item => item.Invested);
    }

    public abstract record IslandCommand;
    public sealed record Build(string Id, string Type, GridCell Cell, int Rotation = 0) : IslandCommand;
    public sealed record Upgrade(string Id) : IslandCommand;
    public sealed record Store(string Id) : IslandCommand;
    public sealed record Repair(string Id) : IslandCommand;
    public sealed record Placement(string Id, GridCell Cell, int Rotation);
    public sealed record PlaceStored(Placement Placement) : IslandCommand;
    public sealed record SaveLayout(IReadOnlyList<Placement> Placements) : IslandCommand;

    public sealed record IslandPreview(IslandState Island, Wallet Wallet, int Cost, string? Error = null, string? Reason = null)
    {
        public bool Valid => Error == null;
    }
}
