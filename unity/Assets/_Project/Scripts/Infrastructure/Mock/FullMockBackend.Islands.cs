#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Domain.Contest;
using DaoTriThuc.Domain.Economy;
using DaoTriThuc.Domain.Island;

namespace DaoTriThuc.Infrastructure.Mock
{
    public sealed partial class FullMockBackend
    {
        // Used only after the normal capture flow, so mission balance and starting layouts stay unchanged.
        public void SeedShowcaseBuildings()
        {
            var layout = _island;
            int id = 650;
            foreach (var (type, x, y) in new[] { ("library", 5, 9), ("windmill", 13, 3), ("class_flag", 18, 10) })
            {
                var cells = from row in Enumerable.Range(0, _rules.Grid.Rows)
                            from col in Enumerable.Range(0, _rules.Grid.Columns)
                            orderby Math.Abs(col - x) + Math.Abs(row - y)
                            select new GridCell(col, row);
                string key = Id(id++);
                var result = cells.Select(cell => _rules.Preview(layout, new Wallet(1000), layout.Version,
                    new Build(key, type, cell))).First(preview => preview.Valid);
                layout = result.Island;
            }
            _island = layout;
        }

        private void Activity(string kind, string field, string value)
        {
            var payload = new System.Collections.ObjectModel.ReadOnlyDictionary<string, object?>(
                new Dictionary<string, object?> { [field] = value });
            _events.Add(new RegionEvent(_events.Count + 1, kind, Student, _names[0], payload, Now));
        }

        private static IReadOnlyList<int> Cell(GridCell c) => Array.AsReadOnly(new[] { c.Column, c.Row });
        private static IslandBuilding ToDto(Building b) => new IslandBuilding(b.Id, b.Type, b.Level,
            b.Cell.HasValue ? Cell(b.Cell.Value) : null, b.Rotation, b.Stored, b.Status.ToString().ToLowerInvariant(), b.RepairCost);

        private GetIslandResponse Island(int slot)
        {
            bool mine = slot == 1;
            var island = mine ? _island : _rules.Starting;
            return new GetIslandResponse(Id(30 + slot), Id(slot), mine ? _name : "Đảo của " + _names[slot - 1],
                island.Version, _rules.IslandLevel(island), island.BuildScore,
                Array.AsReadOnly(island.Buildings.Select((b, n) => ToDto(mine ? b : b with { Id = Id(500 + slot * 100 + n) })).ToArray()),
                Array.AsReadOnly(mine ? _badges.ToArray() : slot == 2 && _peerBadge != null ? new[] { _peerBadge } : Array.Empty<IslandBadge>()), mine ? _balance : null);
        }

        public Task<GetIslandResponse> GetIslandAsync(GetIslandRequest request, CancellationToken ct) => Call(() =>
        {
            int slot = Enumerable.Range(1, _names.Length).FirstOrDefault(x => Id(x) == request.StudentId);
            return slot == 0 ? throw Error(BackendErrorCodes.NotFound) : Island(slot);
        }, ct);

        public Task<GetRegionSnapshotResponse> GetRegionSnapshotAsync(GetRegionSnapshotRequest request,
            CancellationToken ct) => Call(() =>
        {
            var islands = Enumerable.Range(1, _names.Length).Select(slot =>
            {
                var island = Island(slot);
                return new RegionIsland(island.StudentId, slot, _names[slot - 1], island.Name, island.IslandLevel,
                    island.BuildScore, 0, slot == 1 && _attempts.Values.Any(x => x.Mode == RewardMode.Mission && x.Learning.Passed) ? 1 : 0,
                    slot == 1 && Scored?.Learning.Passed == true ? 1 : 0, island.Badges.Select(b => b.Tier).ToArray(), slot == 1);
            }).ToArray();
            var rows = islands.Select(x => x with
            {
                Rank = 1 + islands.Count(other => other.BuildScore > x.BuildScore)
            }).ToArray();
            var active = HideContest || _contest.Phase == ContestPhase.Finalized ? null :
                new ActiveContest(_contest.ContestId, Competition, _set.Title, Status, Closing,
                    Scored == null ? "none" : Scored.Status == AttemptStatuses.Active ? "active" : "completed");
            return new GetRegionSnapshotResponse(new RegionInfo(Id(21), "Lớp 7A"),
                new RegionMember(Student, rows[0].Rank, _island.BuildScore, _balance), rows, active,
                _events.Where(x => x.Id > request.SinceEventId).Take(_feedLimit).ToArray(), Now);
        }, ct);

        public Task<IslandCommandResponse> IslandCommandAsync(IslandCommandRequest request, CancellationToken ct) => Call(() =>
        {
            var c = request.Command;
            var copy = request with
            {
                Command = c with
                {
                    Cell = c.Cell?.ToArray(),
                    Placements = c.Placements?.Select(p => p with { Cell = p.Cell.ToArray() }).ToArray()
                }
            };
            return Write(copy.IdempotencyKey, copy, () => Apply(copy),
                old => old is IslandCommandRequest saved && IslandRequestsMatch(saved, copy));
        }, ct);

        private static string Clean(string text) => new string(text.Normalize().ToLowerInvariant().Where(c => !char.IsWhiteSpace(c)).ToArray());

        private IslandCommandResponse Apply(IslandCommandRequest request)
        {
            if (_island.Version != request.ExpectedVersion) throw Error(BackendErrorCodes.VersionConflict);
            var c = request.Command;
            if (c.Kind == IslandCommandKinds.Rename)
            {
                if (_name != null) throw Error(BackendErrorCodes.NameAlreadySet);
                string name = c.Name?.Normalize().Trim() ?? "";
                if (name.Length < _minName || name.Length > _maxName) throw Error(BackendErrorCodes.NameRejected, "{\"reason\":\"length\"}");
                string normalized = Clean(name);
                if (_blocked.Any(normalized.Contains)) throw Error(BackendErrorCodes.NameRejected, "{\"reason\":\"blocked_word\"}");
                _name = name;
                _island = new IslandState(_island.Version + 1, _island.Buildings);
                return new IslandCommandResponse(Island(1), _balance, null);
            }

            GridCell Parse(IReadOnlyList<int>? pair) => pair?.Count == 2 ? new GridCell(pair[0], pair[1])
                : throw Error(BackendErrorCodes.ValidationFailed);
            Domain.Island.IslandCommand command = c.Kind switch
            {
                IslandCommandKinds.Build when c.Type != null && c.Rotation.HasValue =>
                    new Build(_keys.NewKey(), c.Type, Parse(c.Cell), c.Rotation.Value),
                IslandCommandKinds.Upgrade when c.BuildingId != null => new Upgrade(c.BuildingId),
                IslandCommandKinds.Repair when c.BuildingId != null => new Repair(c.BuildingId),
                IslandCommandKinds.Store when c.BuildingId != null => new Store(c.BuildingId),
                IslandCommandKinds.PlaceStored when c.BuildingId != null && c.Rotation.HasValue =>
                    new PlaceStored(new Placement(c.BuildingId, Parse(c.Cell), c.Rotation.Value)),
                IslandCommandKinds.SaveLayout when c.Placements != null =>
                    new SaveLayout(c.Placements.Select(p => new Placement(p.BuildingId, Parse(p.Cell), p.Rotation)).ToArray()),
                _ => throw Error(BackendErrorCodes.ValidationFailed)
            };
            var preview = _rules.Preview(_island, new Wallet(_balance), request.ExpectedVersion, command);
            if (!preview.Valid) throw Error(preview.Error!, preview.Reason == null ? null : "{\"reason\":\"" + preview.Reason + "\"}");
            _island = preview.Island;
            if (command is Build build) Activity(RegionEventKinds.BuildingBuilt, "type", build.Type);
            if (command is Upgrade upgrade) Activity(RegionEventKinds.BuildingUpgraded, "buildingId", upgrade.Id);
            if (preview.Cost > 0) Post(-preview.Cost, c.Kind);
            return new IslandCommandResponse(Island(1), _balance,
                preview.Cost == 0 ? null : new IslandLedgerEntry(-preview.Cost, c.Kind));
        }
    }
}
#endif
