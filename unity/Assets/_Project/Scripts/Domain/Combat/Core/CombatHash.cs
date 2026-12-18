using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    internal static class CombatHash
    {
        internal static string Compute(CombatState state)
        {
            using var bytes = new MemoryStream();
            using var writer = new BinaryWriter(bytes, Encoding.UTF8, leaveOpen: true);
            writer.Write("combat-v2-core-2");
            writer.Write(state.Config.ConfigVersion);
            writer.Write(state.WaveIndex);
            writer.Write(state.Seed);
            WriteLayout(writer, state.Layout);
            writer.Write(state.TickCount);
            writer.Write(state.TownHallHp);
            writer.Write(state.WorkshopPct);
            writer.Write(state.ReinforcementRemaining);
            writer.Write(state.RandomState);
            writer.Write(state.SpawnedCount);
            writer.Write(state.NextEntityId);

            writer.Write(state.CommandLog.Count);
            foreach (DeployCommand command in state.CommandLog)
            {
                WriteCommand(writer, command);
            }

            writer.Write(state.Structures.Count);
            foreach (CombatStructure structure in state.Structures)
            {
                StructurePlacement placement = structure.Placement;
                writer.Write(structure.EntityId);
                writer.Write(placement.Id);
                writer.Write(placement.Type);
                writer.Write(placement.Level);
                WriteCell(writer, placement.Cell);
                writer.Write(placement.Width);
                writer.Write(placement.Height);
                writer.Write(structure.MaxHp);
                writer.Write(structure.Hp);
                writer.Write(structure.LowestHp);
                writer.Write(placement.RuinedAtAttemptStart);
                writer.Write(structure.ReadyAtTick);
            }

            writer.Write(state.Towers.Count);
            foreach (CombatTower tower in state.Towers)
            {
                writer.Write(tower.EntityId);
                writer.Write(tower.Slot.Id);
                writer.Write(tower.Type.Id);
                writer.Write(tower.Level);
                writer.Write(tower.Hp);
                writer.Write(tower.ReadyAtTick);
            }

            writer.Write(state.Squads.Count);
            foreach (CombatSquad squad in state.Squads)
            {
                writer.Write(squad.SquadId);
                writer.Write(squad.Type.Id);
                writer.Write(squad.RallyPoint.Id);
                writer.Write(squad.Robots.Count);
                foreach (CombatRobot robot in squad.Robots)
                {
                    WriteUnit(writer, robot);
                }
            }

            writer.Write(state.Enemies.Count);
            foreach (CombatEnemy enemy in state.Enemies)
            {
                WriteUnit(writer, enemy);
                writer.Write(enemy.Type.Id);
                writer.Write(enemy.SpawnPointId);
                writer.Write(enemy.BoatGroupId ?? string.Empty);
                writer.Write(enemy.Destination.HasValue);
                if (enemy.Destination is GridCell destination)
                {
                    WriteCell(writer, destination);
                }

                writer.Write(enemy.SlowPct);
                writer.Write(enemy.SlowUntilTick);
            }

            writer.Write(state.EnemyKills.Count);
            foreach (var entry in state.EnemyKills.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                writer.Write(entry.Key);
                writer.Write(entry.Value);
            }

            writer.Flush();
            bytes.Position = 0;
            using var sha = SHA256.Create();
            byte[] digest = sha.ComputeHash(bytes);
            return BitConverter.ToString(digest).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static void WriteUnit(BinaryWriter writer, CombatUnit unit)
        {
            writer.Write(unit.EntityId);
            writer.Write(unit.Position.X);
            writer.Write(unit.Position.Y);
            writer.Write(unit.Hp);
            writer.Write(unit.ReadyAtTick);
            writer.Write(unit.MovementRemainder);
        }

        private static void WriteLayout(BinaryWriter writer, CombatLayout layout)
        {
            writer.Write(layout.Id);
            writer.Write(layout.Grid.Columns);
            writer.Write(layout.Grid.Rows);
            writer.Write(layout.Grid.CellMm);
            WriteCell(writer, layout.TownHallCell);

            writer.Write(layout.Slots.Count);
            foreach (TowerSlot slot in layout.Slots.OrderBy(item => item.Id))
            {
                writer.Write(slot.Id);
                writer.Write(slot.Position.X);
                writer.Write(slot.Position.Y);
            }

            writer.Write(layout.SpawnPoints.Count);
            foreach (SpawnPoint point in layout.SpawnPoints.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                writer.Write(point.Id);
                WriteCell(writer, point.Cell);
                writer.Write(point.SpreadMm);
                writer.Write(point.IsLanding);
            }

            writer.Write(layout.RallyPoints.Count);
            foreach (RallyPoint point in layout.RallyPoints.OrderBy(item => item.Id))
            {
                writer.Write(point.Id);
                WriteCell(writer, point.Cell);
            }
        }

        private static void WriteCell(BinaryWriter writer, GridCell cell)
        {
            writer.Write(cell.Column);
            writer.Write(cell.Row);
        }

        private static void WriteCommand(BinaryWriter writer, DeployCommand command)
        {
            writer.Write(command.WaveIndex);
            switch (command)
            {
                case DeployCommand.PlaceTower tower:
                    writer.Write((byte)1);
                    writer.Write(tower.SlotId);
                    writer.Write(tower.TowerId);
                    break;
                case DeployCommand.UpgradeTower upgrade:
                    writer.Write((byte)2);
                    writer.Write(upgrade.SlotId);
                    break;
                case DeployCommand.BuySquad squad:
                    writer.Write((byte)3);
                    writer.Write(squad.SquadId);
                    writer.Write(squad.SquadTypeId);
                    writer.Write(squad.RallyPointId);
                    break;
                case DeployCommand.SetRallyPoint rally:
                    writer.Write((byte)4);
                    writer.Write(rally.SquadId);
                    writer.Write(rally.RallyPointId);
                    break;
                default:
                    throw new ArgumentException("Unsupported deployment command.", nameof(command));
            }
        }
    }
}
