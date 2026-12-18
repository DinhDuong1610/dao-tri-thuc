using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed partial class CombatState
    {
        private void RestoreDeployment(CombatState previous)
        {
            foreach (CombatTower tower in previous._towers)
            {
                _towers.Add(new CombatTower(tower.EntityId, tower.Slot, tower.Type, tower.Level));
            }

            foreach (CombatSquad squad in previous._squads)
            {
                var robots = new List<CombatRobot>(squad.Robots.Count);
                foreach (CombatRobot robot in squad.Robots)
                {
                    var copy = new CombatRobot(robot.EntityId, robot.SquadId, robot.Position, robot.MaxHp);
                    if (robot.Hp == 0)
                    {
                        copy.ApplyDamage(copy.MaxHp);
                    }

                    robots.Add(copy);
                }

                _squads.Add(new CombatSquad(squad.SquadId, squad.Type, squad.RallyPoint, robots));
            }
        }

        private void ApplyDeployment()
        {
            foreach (DeployCommand command in CommandLog)
            {
                switch (command)
                {
                    case DeployCommand.PlaceTower place:
                        PlaceTower(place);
                        break;
                    case DeployCommand.UpgradeTower upgrade:
                        UpgradeTower(upgrade);
                        break;
                    case DeployCommand.BuySquad buy:
                        BuySquad(buy);
                        break;
                    case DeployCommand.SetRallyPoint rally:
                        CombatSquad squad = _squads.Find(item => item.SquadId == rally.SquadId)
                            ?? throw new CombatDeploymentException(rally, "unknown_squad", $"Unknown squad {rally.SquadId}.");
                        squad.RallyPoint = FindRallyPoint(rally, rally.RallyPointId);
                        break;
                    default:
                        throw new CombatDeploymentException(command, "unknown_command", "Unsupported deployment command.");
                }
            }

            _towers.Sort((left, right) => left.Slot.Id.CompareTo(right.Slot.Id));
        }

        private void PlaceTower(DeployCommand.PlaceTower command)
        {
            TowerSlot slot = Layout.Slots.SingleOrDefault(item => item.Id == command.SlotId)
                ?? throw new CombatDeploymentException(command, "unknown_slot", $"Unknown tower slot {command.SlotId}.");
            if (_towers.Exists(tower => tower.Slot.Id == slot.Id))
            {
                throw new CombatDeploymentException(command, "occupied_slot", $"Tower slot {slot.Id} is already occupied.");
            }

            TowerConfig type = Config.Towers.SingleOrDefault(item => item.Id == command.TowerId)
                ?? throw new CombatDeploymentException(command, "unknown_tower_type", $"Unknown tower type '{command.TowerId}'.");
            Spend(command, type.Cost);
            _towers.Add(new CombatTower(_nextEntityId++, slot, type));
        }

        private void UpgradeTower(DeployCommand.UpgradeTower command)
        {
            CombatTower tower = _towers.Find(item => item.Slot.Id == command.SlotId)
                ?? throw new CombatDeploymentException(command, "missing_tower", $"No tower in slot {command.SlotId}.");
            if (tower.Level >= Config.Upgrade.MaxLevel)
            {
                throw new CombatDeploymentException(command, "tower_level_limit", $"Tower in slot {command.SlotId} has reached the level limit.");
            }

            Spend(command, Config.Upgrade.Cost);
            tower.Level++;
        }

        private void BuySquad(DeployCommand.BuySquad command)
        {
            if (command.SquadId <= 0 || _squads.Exists(item => item.SquadId == command.SquadId))
            {
                throw new CombatDeploymentException(command, "invalid_squad_id", $"Squad ID {command.SquadId} is invalid or already used.");
            }

            int barracksLevel = _barracks?.Placement.Level ?? 1;
            int limit = Config.Squads.MaxByBarracksLevel[Math.Min(barracksLevel, Config.Squads.MaxByBarracksLevel.Count) - 1];
            if (_squads.Count(item => item.Robots.Any(robot => robot.Hp > 0)) >= limit)
            {
                throw new CombatDeploymentException(command, "squad_limit", $"The Barracks allows up to {limit} active squads.");
            }

            SquadTypeConfig type = Config.Squads.Types.SingleOrDefault(item => item.Id == command.SquadTypeId)
                ?? throw new CombatDeploymentException(command, "unknown_squad_type", $"Unknown squad type '{command.SquadTypeId}'.");
            RallyPoint rally = FindRallyPoint(command, command.RallyPointId);
            Spend(command, type.Cost);
            PositionMm door = SquadDoor();
            var robots = new List<CombatRobot>(type.RobotCount);
            for (int i = 0; i < type.RobotCount; i++)
            {
                robots.Add(new CombatRobot(_nextEntityId++, command.SquadId, door, type.Hp));
            }

            _squads.Add(new CombatSquad(command.SquadId, type, rally, robots));
        }

        private PositionMm SquadDoor()
        {
            if (_barracks is null || _barracks.Hp == 0 || _barracks.Placement.RuinedAtAttemptStart)
            {
                return _hallPosition;
            }

            StructurePlacement placement = _barracks.Placement;
            CombatGrid grid = Layout.Grid;
            int firstColumn = placement.Cell.Column - 1;
            int lastColumn = placement.Cell.Column + placement.Width;
            int firstRow = placement.Cell.Row - 1;
            int lastRow = placement.Cell.Row + placement.Height;
            for (int row = firstRow; row <= lastRow; row++)
            {
                for (int column = firstColumn; column <= lastColumn; column++)
                {
                    bool outsideRows = row == firstRow || row == lastRow;
                    bool outsideColumns = column == firstColumn || column == lastColumn;
                    var cell = new GridCell(column, row);
                    if (outsideRows != outsideColumns && grid.Contains(cell) && _blockers[grid.IndexOf(cell)] is null)
                    {
                        return grid.Center(cell);
                    }
                }
            }

            return _hallPosition;
        }

        private RallyPoint FindRallyPoint(DeployCommand command, int id) =>
            Layout.RallyPoints.SingleOrDefault(item => item.Id == id)
            ?? throw new CombatDeploymentException(command, "unknown_rally_point", $"Unknown rally point {id}.");

        private void Spend(DeployCommand command, int amount)
        {
            if (ReinforcementRemaining < amount)
            {
                throw new CombatDeploymentException(command, "insufficient_reinforcement",
                    $"The command costs {amount} reinforcement but only {ReinforcementRemaining} remains.");
            }

            ReinforcementRemaining -= amount;
        }
    }
}
