using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;

namespace DaoTriThuc.Infrastructure.Mock
{
    public sealed partial class StaticMockBackend
    {
        private const int _demoConstructionCost = 10;

        private static readonly string[] _studentNames =
        {
            "Lam Vân", "Mộc Sam", "Hạ Miên", "Tùng Lạc", "Viễn Sa", "Bình Khuê"
        };

        private static readonly string[] _islandNames =
        {
            "Đảo Mây Lam", "Đảo Gió Xanh", "Đảo Sao Mai", "Đảo Trăng Khuyết", "Đảo Vỏ Ốc", "Đảo San Hô"
        };

        public Task<IslandCommandResponse> IslandCommandAsync(IslandCommandRequest request, CancellationToken ct) =>
            Call(() =>
            {
                var command = request.Command;
                var snapshot = request with
                {
                    Command = command with
                    {
                        Cell = command.Cell?.ToArray(),
                        Placements = command.Placements?.Select(item => item with { Cell = item.Cell.ToArray() }).ToArray()
                    }
                };
                return Write(request.IdempotencyKey, snapshot, () => ApplyIslandCommand(snapshot),
                    previous => previous is IslandCommandRequest saved && IslandRequestsMatch(saved, snapshot));
            }, ct);

        private IslandCommandResponse ApplyIslandCommand(IslandCommandRequest request)
        {
            var island = _islands[0];
            if (request.ExpectedVersion != island.LayoutVersion)
            {
                throw Error(BackendErrorCodes.VersionConflict);
            }

            var command = request.Command;
            var buildings = island.Buildings.ToList();
            int index = buildings.FindIndex(item => item.Id == command.BuildingId);
            var change = index >= 0 ? buildings[index] : null;
            IslandLedgerEntry? entry = null;
            string? name = island.Name;

            switch (command.Kind)
            {
                case IslandCommandKinds.Build when !string.IsNullOrWhiteSpace(command.Type):
                    entry = ConstructionEntry(command.Kind);
                    buildings.Add(new IslandBuilding(Id(1000 + island.LayoutVersion), command.Type!, 1,
                        CheckedCell(command.Cell, command.Rotation), command.Rotation!.Value, false));
                    break;
                case IslandCommandKinds.Upgrade when change != null:
                    entry = ConstructionEntry(command.Kind);
                    buildings[index] = change with { Level = change.Level + 1 };
                    break;
                case IslandCommandKinds.SaveLayout when command.Placements != null:
                    if (command.Placements.Count != buildings.Count(item => !item.Stored) ||
                        command.Placements.Select(item => item.BuildingId).Distinct().Count() != command.Placements.Count)
                    {
                        throw Error(BackendErrorCodes.ValidationFailed);
                    }

                    foreach (var placement in command.Placements)
                    {
                        int target = buildings.FindIndex(item => item.Id == placement.BuildingId && !item.Stored);
                        if (target < 0)
                        {
                            throw Error(BackendErrorCodes.ValidationFailed);
                        }

                        buildings[target] = buildings[target] with
                        {
                            Cell = CheckedCell(placement.Cell, placement.Rotation),
                            Rotation = placement.Rotation
                        };
                    }

                    break;
                case IslandCommandKinds.Store when change != null:
                    if (change.Type is "town_hall" or "barracks" or "storage")
                    {
                        throw Error(BackendErrorCodes.NotStorable);
                    }

                    buildings[index] = change with { Cell = null, Stored = true };
                    break;
                case IslandCommandKinds.PlaceStored when change?.Stored == true:
                    buildings[index] = change with
                    {
                        Cell = CheckedCell(command.Cell, command.Rotation),
                        Rotation = command.Rotation!.Value,
                        Stored = false
                    };
                    break;
                case IslandCommandKinds.Rename when !string.IsNullOrWhiteSpace(command.Name):
                    if (name != null)
                    {
                        throw Error(BackendErrorCodes.NameAlreadySet);
                    }

                    name = command.Name.Trim();
                    break;
                default:
                    throw Error(BackendErrorCodes.ValidationFailed);
            }

            var cells = buildings.Where(item => !item.Stored).Select(item => (item.Cell![0], item.Cell![1])).ToArray();
            if (cells.Distinct().Count() != cells.Length)
            {
                throw Error(BackendErrorCodes.InvalidPlacement, "{\"reason\":\"overlap\"}");
            }

            int delta = entry?.Delta ?? 0;
            int balance = _balance + delta;
            island = island with
            {
                Name = name,
                LayoutVersion = island.LayoutVersion + 1,
                BuildScore = island.BuildScore - delta,
                Buildings = buildings.AsReadOnly()
            };

            if (entry != null)
            {
                _ledger.Add(new WalletEntry(entry.Delta, entry.Kind, balance, _serverTime));
            }

            _islands[0] = island;
            _balance = balance;
            return new IslandCommandResponse(island, balance, entry);
        }

        private IslandLedgerEntry ConstructionEntry(string kind)
        {
            if (_balance < _demoConstructionCost)
            {
                throw Error(BackendErrorCodes.InsufficientMaterials);
            }

            return new IslandLedgerEntry(-_demoConstructionCost, kind);
        }

        private static IReadOnlyList<int> CheckedCell(
            IReadOnlyList<int>? cell, int? rotation)
        {
            if (cell == null || cell.Count != 2 || !rotation.HasValue || rotation < 0 || rotation > 3)
            {
                throw Error(BackendErrorCodes.ValidationFailed);
            }

            if (cell[0] < 0 || cell[0] >= 16 || cell[1] < 0 || cell[1] >= 10)
            {
                throw Error(BackendErrorCodes.InvalidPlacement, "{\"reason\":\"out_of_bounds\"}");
            }

            return Array.AsReadOnly(cell.ToArray());
        }

        private static bool IslandRequestsMatch(IslandCommandRequest saved, IslandCommandRequest current)
        {
            var oldCommand = saved.Command;
            var command = current.Command;
            return saved.ExpectedVersion == current.ExpectedVersion && saved.IdempotencyKey == current.IdempotencyKey &&
                (oldCommand with { Cell = command.Cell, Placements = command.Placements }) == command &&
                SameCell(oldCommand.Cell, command.Cell) && SamePlacements();

            bool SamePlacements()
            {
                if (oldCommand.Placements == null || command.Placements == null)
                {
                    return oldCommand.Placements == command.Placements;
                }

                return oldCommand.Placements.Count == command.Placements.Count &&
                    oldCommand.Placements.Zip(command.Placements, (left, right) =>
                        left.BuildingId == right.BuildingId && left.Rotation == right.Rotation &&
                        SameCell(left.Cell, right.Cell)).All(equal => equal);
            }
        }

        private static bool SameCell(IReadOnlyList<int>? left,
            IReadOnlyList<int>? right) =>
            left == null || right == null ? left == right : left.SequenceEqual(right);

        private static GetIslandResponse CreateIsland(int slot)
        {
            var buildings = Array.AsReadOnly(new[]
            {
                new IslandBuilding(Id(slot * 100 + 501), "town_hall", 2, Array.AsReadOnly(new[] { 7, 4 }), 0, false),
                new IslandBuilding(Id(slot * 100 + 502), "barracks", 1, Array.AsReadOnly(new[] { 5, 4 }), 0, false),
                new IslandBuilding(Id(slot * 100 + 503), "storage", 1, Array.AsReadOnly(new[] { 9, 4 }), 0, false)
            });
            return new GetIslandResponse(Id(30 + slot), Id(slot), _islandNames[slot - 1], 1, 1,
                (slot - 1) * 20, buildings, Array.Empty<IslandBadge>());
        }
    }
}
