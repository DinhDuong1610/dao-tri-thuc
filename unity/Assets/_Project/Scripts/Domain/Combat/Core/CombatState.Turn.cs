using System;
using System.Collections.Generic;
using DaoTriThuc.Domain.Combat.Map;
using static DaoTriThuc.Domain.Combat.Core.CombatUnit;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed partial class CombatState
    {
        private readonly List<EnemyTarget> _enemyTargets = new List<EnemyTarget>();
        private readonly List<RobotTurn> _robotTurns = new List<RobotTurn>();
        private readonly List<DefenderHit> _defenderHits = new List<DefenderHit>();
        private readonly List<EnemyHit> _enemyHits = new List<EnemyHit>();

        private GridCell Cell(PositionMm p)
        {
            Layout.Grid.TryGetCell(p, out GridCell cell);
            return cell;
        }

        private int Index(PositionMm p) => Layout.Grid.IndexOf(Cell(p));

        private void RebuildGoals()
        {
            _buildings.Clear();
            _flow.ResetSources();
            Array.Clear(_goals, 0, _goals.Length);
            foreach (CombatStructure structure in Structures)
            {
                if (structure.Hp == 0 || structure.Placement.Type is "wall" or "gate") continue;
                var target = new EnemyTarget(Structure: structure);
                foreach (GridCell cell in StructureCells.For(structure.Placement))
                    _buildings.Add((Layout.Grid.IndexOf(cell), target));
            }

            foreach (CombatTower tower in _towers)
            {
                if (tower.Hp > 0) _buildings.Add((Index(tower.Slot.Position), new EnemyTarget(Tower: tower)));
            }

            bool guarded = false;
            foreach (var building in _buildings)
            {
                PositionMm point = building.Target.Point(_hall.Position, _hall);
                if (DistanceSquared(point, _hall.NearestPoint(point)) <= Square(Config.HallGuardRadiusMm))
                {
                    guarded = true;
                    AddApproaches(building.Cell, building.Target);
                }
            }

            if (!guarded)
            {
                foreach (GridCell cell in StructureCells.For(Layout.Hall))
                    AddApproaches(Layout.Grid.IndexOf(cell), new EnemyTarget(TownHall: true));
            }

            void AddApproaches(int index, EnemyTarget target)
            {
                foreach (int adjacent in _flow.Neighbors(index))
                {
                    if (!_goals[adjacent].HasValue || target.Id < _goals[adjacent].Id)
                    {
                        _flow.AddSource(adjacent);
                        _goals[adjacent] = target;
                    }
                }
            }
        }

        // Align with the corridor before turning. Even a mid-edge retarget uses one axis per tick.
        private void Walk(CombatUnit unit, GridCell next, long budget)
        {
            PositionMm center = Layout.Grid.Center(Cell(unit.Position));
            PositionMm end = Layout.Grid.Center(next);
            if (end.X != center.X && unit.Position.Y != center.Y)
                end = new PositionMm(unit.Position.X, center.Y);
            else if (end.Y != center.Y && unit.Position.X != center.X)
                end = new PositionMm(center.X, unit.Position.Y);
            unit.MoveToward(end, budget);
        }

        private void Approach(CombatUnit unit, PositionMm point, long budget)
        {
            GridCell cell = Cell(unit.Position);
            int size = Layout.Grid.CellMm;
            int x = cell.Column * size;
            int y = cell.Row * size;
            int goalX = Math.Clamp(point.X, x, x + size - 1);
            int goalY = Math.Clamp(point.Y, y, y + size - 1);
            unit.MoveToward(new PositionMm(goalX, goalX == unit.Position.X ? goalY : unit.Position.Y), budget);
        }

        private void Follow(CombatUnit unit, int destination, PositionMm point, long budget)
        {
            int current = Index(unit.Position);
            int[] steps = _flow.StepsTo(destination);
            if (steps[current] == 0 || (steps[current] == 1 && _flow.IsBlocked(Layout.Grid.CellAt(destination))))
            {
                Approach(unit, point, budget);
                return;
            }

            foreach (int next in _flow.Neighbors(current))
            {
                if (steps[next] < steps[current])
                {
                    Walk(unit, Layout.Grid.CellAt(next), budget);
                    return;
                }
            }
        }

        private void MoveEnemies()
        {
            _enemyTargets.Clear();
            foreach (CombatEnemy enemy in _enemies)
            {
                long budget = enemy.MovementBudget(Config.TickMs, TickCount);
                EnemyTarget target = ChooseEnemyTarget(enemy, out int destination);
                if (target.HasValue)
                {
                    enemy.Destination = null;
                    PositionMm point = target.Point(enemy.Position, _hall);
                    if (DistanceSquared(enemy.Position, point) > Square(enemy.Type.RangeMm))
                    {
                        if (enemy.Type.Id == "flyer") enemy.MoveToward(point, budget);
                        else if (destination >= 0) Follow(enemy, destination, point, budget);
                        else Approach(enemy, point, budget);
                    }
                }
                else if (enemy.Destination is GridCell next)
                {
                    Walk(enemy, next, budget);
                }

                _enemyTargets.Add(target);
            }
        }

        private EnemyTarget ChooseEnemyTarget(CombatEnemy enemy, out int destination)
        {
            destination = -1;
            if (enemy.Type.Id == "flyer") return new EnemyTarget(TownHall: true);

            PositionMm position = enemy.Position;
            int current = Index(position);
            long best = Square(enemy.Type.AggroMm);
            CombatRobot? nearest = null;
            foreach (CombatSquad squad in _squads)
            {
                foreach (CombatRobot robot in squad.Robots)
                {
                    if (robot.Hp == 0) continue;
                    long distance = DistanceSquared(position, robot.Position);
                    if (distance <= best && (nearest is null || distance < best) &&
                        _flow.StepsTo(Index(robot.Position))[current] != int.MaxValue)
                    {
                        nearest = robot;
                        best = distance;
                    }
                }
            }

            if (nearest is not null)
            {
                destination = Index(nearest.Position);
                return new EnemyTarget(Robot: nearest);
            }

            enemy.Destination = null;
            if (_flow.TryGetNextCell(position, out GridCell next, enemy.EntityId % 3))
            {
                if (_blockers[Layout.Grid.IndexOf(next)] is CombatStructure blocker)
                    return new EnemyTarget(Structure: blocker);
                enemy.Destination = next;
            }

            EnemyTarget target = default;
            best = enemy.Type.Id == "breaker" ? long.MaxValue : enemy.Type.BuildingAggroMm;
            foreach (var building in _buildings)
            {
                int[] route = _flow.StepsTo(building.Cell);
                int steps = route[current];
                if (steps == int.MaxValue) continue;
                PositionMm point = building.Target.Point(position, _hall);
                long distance = Math.Abs(position.X - point.X) + Math.Abs(position.Y - point.Y);
                if (steps > 1)
                {
                    // Count the actual first segment, whole cells and the final half cell to the face.
                    int size = Layout.Grid.CellMm;
                    foreach (int neighbor in _flow.Neighbors(current))
                    {
                        if (route[neighbor] != steps - 1) continue;
                        PositionMm first = Layout.Grid.Center(Layout.Grid.CellAt(neighbor));
                        distance = Math.Abs(position.X - first.X) + Math.Abs(position.Y - first.Y)
                            + (steps - 2L) * size + size / 2;
                        break;
                    }
                }

                if (distance < best || (distance == best && (!target.HasValue || building.Target.Id < target.Id)))
                {
                    best = distance;
                    target = building.Target;
                    destination = building.Cell;
                }
            }

            return target.HasValue ? target : _goals[current];
        }

        private void MoveRobots()
        {
            _robotTurns.Clear();
            long leashSquared = Square(Config.Squads.LeashMm);
            foreach (CombatSquad squad in _squads)
            {
                PositionMm rally = Layout.Grid.Center(squad.RallyPoint.Cell);
                AttackConfig attack = squad.Type.Attack;
                foreach (CombatRobot robot in squad.Robots)
                {
                    if (robot.Hp == 0) continue;
                    CombatEnemy? target = ChooseDefenderTarget(robot.Position, attack, rally, leashSquared);
                    PositionMm point = target?.Position ?? rally;
                    if (target is null || DistanceSquared(robot.Position, point) > Square(attack.RangeMm))
                        Follow(robot, Index(point), point, robot.MovementBudget(squad.Type.SpeedMmPerS, Config.TickMs));
                    _robotTurns.Add(new RobotTurn(robot, attack, target, rally));
                }
            }
        }

        private CombatEnemy? ChooseDefenderTarget(PositionMm position, AttackConfig attack, PositionMm? rally = null, long leashSquared = 0)
        {
            long rangeSquared = Square(rally is null ? attack.RangeMm : Config.Squads.AggroMm);
            long bestDistance = long.MaxValue;
            long bestFlow = long.MaxValue;
            CombatEnemy? target = null;
            foreach (CombatEnemy enemy in _enemies)
            {
                long distance = DistanceSquared(position, enemy.Position);
                if (distance > rangeSquared || (enemy.Type.Id == "flyer" && !attack.CanHitFlyer) ||
                    (rally is PositionMm point && (DistanceSquared(point, enemy.Position) > leashSquared ||
                        _flow.StepsTo(Index(enemy.Position))[Index(position)] == int.MaxValue)))
                {
                    continue;
                }

                long flow = 0;
                if (rally is null)
                {
                    Layout.Grid.TryGetCell(enemy.Position, out GridCell cell);
                    flow = _flow.DistanceAt(cell);
                }

                // Enemies are iterated by spawn ID, the final tie-breaker.
                if (flow < bestFlow || (flow == bestFlow && distance < bestDistance))
                {
                    target = enemy;
                    bestFlow = flow;
                    bestDistance = distance;
                }
            }

            return target;
        }

        private void ResolveAttacks()
        {
            _defenderHits.Clear();
            _enemyHits.Clear();
            foreach (CombatTower tower in _towers)
            {
                if (tower.Hp > 0 && tower.ReadyAtTick <= TickCount &&
                    ChooseDefenderTarget(tower.Slot.Position, tower.Type.Attack) is CombatEnemy target)
                {
                    QueueDefenderAttack(tower.Type.Attack, tower.Level, target);
                    tower.ReadyAtTick = TickCount + tower.Type.Attack.CooldownMs / Config.TickMs;
                }
            }

            foreach (CombatStructure watchtower in _watchtowers)
            {
                if (watchtower.Hp > 0 && watchtower.ReadyAtTick <= TickCount &&
                    ChooseDefenderTarget(watchtower.Position, _watchtowerAttack) is CombatEnemy target)
                {
                    QueueDefenderAttack(_watchtowerAttack, 1, target);
                    watchtower.ReadyAtTick = TickCount + _watchtowerAttack.CooldownMs / Config.TickMs;
                }
            }

            long leashSquared = Square(Config.Squads.LeashMm);
            foreach (RobotTurn turn in _robotTurns)
            {
                if (turn.Robot.ReadyAtTick <= TickCount && turn.Target is CombatEnemy target &&
                    DistanceSquared(turn.Robot.Position, target.Position) <= Square(turn.Attack.RangeMm) &&
                    DistanceSquared(turn.Rally, target.Position) <= leashSquared)
                {
                    QueueDefenderAttack(turn.Attack, 1, target);
                    turn.Robot.ReadyAtTick = TickCount + turn.Attack.CooldownMs / Config.TickMs;
                }
            }

            for (int index = 0; index < _enemies.Count; index++)
            {
                CombatEnemy enemy = _enemies[index];
                EnemyTarget target = _enemyTargets[index];
                if (enemy.ReadyAtTick <= TickCount && target.HasValue &&
                    DistanceSquared(enemy.Position, target.Point(enemy.Position, _hall)) <= Square(enemy.Type.RangeMm))
                {
                    long damage = target.Robot is null
                        ? Math.Max(1, (long)enemy.Type.Damage * enemy.Type.StructureDamagePct / 100)
                        : enemy.Type.Damage;
                    _enemyHits.Add(new EnemyHit(target, damage));
                    enemy.ReadyAtTick = TickCount + enemy.Type.CooldownMs / Config.TickMs;
                }
            }

            foreach (DefenderHit hit in _defenderHits)
            {
                hit.Target.ApplyDamage(hit.Damage);
                if (hit.Attack.SlowPct > 0 && hit.Attack.SlowDurationMs > 0)
                {
                    hit.Target.ApplySlow(hit.Attack.SlowPct, TickCount + 1, hit.Attack.SlowDurationMs / Config.TickMs);
                }
            }

            foreach (EnemyHit hit in _enemyHits)
            {
                ApplyEnemyHit(hit);
            }

            _enemies.RemoveAll(CountDeadEnemy);
        }

        private void QueueDefenderAttack(AttackConfig attack, int level, CombatEnemy target)
        {
            long scaled = checked(attack.Damage * (100L + WorkshopPct) * (100L + (long)Config.Upgrade.DamagePctPerLevel * (level - 1))) / 10000;
            QueueHit(target);
            if (attack.SplashRadiusMm > 0)
            {
                long radiusSquared = Square(attack.SplashRadiusMm);
                foreach (CombatEnemy enemy in _enemies)
                {
                    if (enemy != target && (attack.CanHitFlyer || enemy.Type.Id != "flyer") &&
                        DistanceSquared(target.Position, enemy.Position) <= radiusSquared)
                    {
                        QueueHit(enemy);
                    }
                }
            }

            void QueueHit(CombatEnemy enemy)
            {
                long damage = Math.Max(1, scaled - (attack.ArmorPiercing ? 0 : enemy.Type.Armor));
                _defenderHits.Add(new DefenderHit(enemy, attack, damage));
            }
        }

        private void ApplyEnemyHit(EnemyHit hit)
        {
            if (hit.Target.Robot is CombatRobot robot)
            {
                robot.ApplyDamage(hit.Damage);
            }
            else if (hit.Target.Tower is CombatTower tower)
            {
                tower.ApplyDamage(hit.Damage);
                if (tower.Hp == 0) _terrainChanged = true;
            }
            else if (hit.Target.Structure is CombatStructure structure)
            {
                DamageStructure(structure, hit.Damage);
            }
            else
            {
                TownHallHp = (int)Math.Max(0, TownHallHp - hit.Damage);
            }
        }

        private bool CountDeadEnemy(CombatEnemy enemy)
        {
            if (enemy.Hp > 0)
            {
                return false;
            }

            _enemyKills[enemy.Type.Id]++;
            return true;
        }

        private readonly struct EnemyTarget
        {
            internal EnemyTarget(CombatRobot? Robot = null, CombatStructure? Structure = null, CombatTower? Tower = null,
                bool TownHall = false)
            {
                this.Robot = Robot;
                this.Structure = Structure;
                this.Tower = Tower;
                this.TownHall = TownHall;
            }

            internal CombatRobot? Robot { get; }
            internal CombatStructure? Structure { get; }
            internal CombatTower? Tower { get; }
            private bool TownHall { get; }
            internal int Id => Structure?.EntityId ?? Tower?.EntityId ?? 0;
            internal bool HasValue => Robot is not null || Structure is not null || Tower is not null || TownHall;

            internal PositionMm Point(PositionMm from, CombatStructure hall) =>
                Robot?.Position ?? Structure?.NearestPoint(from) ?? Tower?.NearestPoint(from) ?? hall.NearestPoint(from);
        }

        private readonly struct RobotTurn
        {
            internal RobotTurn(CombatRobot robot, AttackConfig attack, CombatEnemy? target, PositionMm rally)
            {
                Robot = robot;
                Attack = attack;
                Target = target;
                Rally = rally;
            }

            internal CombatRobot Robot { get; }
            internal AttackConfig Attack { get; }
            internal CombatEnemy? Target { get; }
            internal PositionMm Rally { get; }
        }

        private readonly struct DefenderHit
        {
            internal DefenderHit(CombatEnemy target, AttackConfig attack, long damage)
            {
                Target = target;
                Attack = attack;
                Damage = damage;
            }

            internal CombatEnemy Target { get; }
            internal AttackConfig Attack { get; }
            internal long Damage { get; }
        }

        private readonly struct EnemyHit
        {
            internal EnemyHit(EnemyTarget target, long damage)
            {
                Target = target;
                Damage = damage;
            }

            internal EnemyTarget Target { get; }
            internal long Damage { get; }
        }
    }
}
