using System;
using System.Collections.Generic;
using DaoTriThuc.Domain.Combat.Map;
using static DaoTriThuc.Domain.Combat.Core.CombatUnit;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed partial class CombatState
    {
        private readonly List<CombatUnit> _mobileUnits = new List<CombatUnit>();
        private readonly List<EnemyTarget> _enemyTargets = new List<EnemyTarget>();
        private readonly List<RobotTurn> _robotTurns = new List<RobotTurn>();
        private readonly List<DefenderHit> _defenderHits = new List<DefenderHit>();
        private readonly List<EnemyHit> _enemyHits = new List<EnemyHit>();

        private void MoveEnemies()
        {
            _enemyTargets.Clear();
            foreach (CombatEnemy enemy in _enemies)
            {
                long budget = enemy.MovementBudget(Config.TickMs, TickCount);
                EnemyTarget target = ChooseEnemyTarget(enemy, out GridCell? route);
                if (target.HasValue)
                {
                    enemy.Destination = null;
                    PositionMm point = target.Point(enemy.Position, _hallPosition);
                    if (DistanceSquared(enemy.Position, point) > Square(enemy.Type.RangeMm))
                    {
                        enemy.MoveToward(point, budget);
                    }
                }
                else if (route is GridCell destination)
                {
                    enemy.Destination = enemy.MoveToward(Layout.Grid.Center(destination), budget) ? null : destination;
                }

                _enemyTargets.Add(target);
            }
        }

        private EnemyTarget ChooseEnemyTarget(CombatEnemy enemy, out GridCell? route)
        {
            route = null;
            if (enemy.Type.Id == "flyer")
            {
                return new EnemyTarget(TownHall: true);
            }

            PositionMm position = enemy.Position;
            CombatRobot? robot = NearestRobot(position, enemy.Type.AggroMm);
            if (robot is not null)
            {
                return new EnemyTarget(Robot: robot);
            }

            GridCell? next = enemy.Destination;
            if (next is null || DistanceSquared(position, Layout.Grid.Center(next.Value)) == 0)
            {
                next = _flow.TryGetNextCell(position, out GridCell cell) ? cell : (GridCell?)null;
            }

            if (next is GridCell step && _blockers[Layout.Grid.IndexOf(step)] is CombatStructure blocker)
            {
                return new EnemyTarget(Structure: blocker);
            }

            if (next is null)
            {
                return new EnemyTarget(TownHall: true);
            }

            EnemyTarget nearby = NearestBuilding(enemy);
            // On the final approach the hall competes with nearby structures by distance.
            if (next == Layout.TownHallCell && (!nearby.HasValue ||
                DistanceSquared(position, _hallPosition) <= DistanceSquared(position, nearby.Point(position, _hallPosition))))
            {
                return new EnemyTarget(TownHall: true);
            }

            if (!nearby.HasValue)
            {
                route = next;
            }

            return nearby;
        }

        private CombatRobot? NearestRobot(PositionMm position, int range)
        {
            long best = Square(range);
            CombatRobot? nearest = null;
            foreach (CombatSquad squad in _squads)
            {
                foreach (CombatRobot robot in squad.Robots)
                {
                    if (robot.Hp > 0)
                    {
                        long distance = DistanceSquared(position, robot.Position);
                        // Squad and robot lists are in entity allocation order.
                        if (distance <= best && (nearest is null || distance < best))
                        {
                            best = distance;
                            nearest = robot;
                        }
                    }
                }
            }

            return nearest;
        }

        private EnemyTarget NearestBuilding(CombatEnemy enemy)
        {
            PositionMm position = enemy.Position;
            bool breaker = enemy.Type.Id == "breaker";
            long best = breaker ? long.MaxValue : Square(enemy.Type.BuildingAggroMm);
            int bestId = int.MaxValue;
            EnemyTarget target = default;
            if (breaker)
            {
                foreach (CombatStructure structure in Structures)
                {
                    Consider(structure);
                }
            }
            else
            {
                CombatGrid grid = Layout.Grid;
                long range = enemy.Type.BuildingAggroMm;
                int minX = (int)(Math.Max(0, position.X - range) / grid.CellMm);
                int maxX = (int)(Math.Min(grid.WidthMm - 1L, position.X + range) / grid.CellMm);
                int minY = (int)(Math.Max(0, position.Y - range) / grid.CellMm);
                int maxY = (int)(Math.Min(grid.HeightMm - 1L, position.Y + range) / grid.CellMm);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        CombatStructure? structure = _blockers[y * grid.Columns + x];
                        if (structure is not null)
                        {
                            Consider(structure);
                        }
                    }
                }
            }

            foreach (CombatTower tower in _towers)
            {
                if (tower.Hp > 0)
                {
                    long distance = DistanceSquared(position, tower.Slot.Position);
                    if (distance < best || (distance == best && tower.EntityId < bestId))
                    {
                        best = distance;
                        bestId = tower.EntityId;
                        target = new EnemyTarget(Tower: tower);
                    }
                }
            }

            return target;

            void Consider(CombatStructure structure)
            {
                if (structure.Hp > 0)
                {
                    long distance = DistanceSquared(position, structure.NearestPoint(position));
                    if (distance < best || (distance == best && structure.EntityId < bestId))
                    {
                        best = distance;
                        bestId = structure.EntityId;
                        target = new EnemyTarget(Structure: structure);
                    }
                }
            }
        }

        private void MoveRobots()
        {
            _mobileUnits.Clear();
            _robotTurns.Clear();
            long leashSquared = Square(Config.Squads.LeashMm);
            foreach (CombatSquad squad in _squads)
            {
                PositionMm rally = Layout.Grid.Center(squad.RallyPoint.Cell);
                AttackConfig attack = squad.Type.Attack;
                foreach (CombatRobot robot in squad.Robots)
                {
                    if (robot.Hp == 0)
                    {
                        continue;
                    }

                    CombatEnemy? target = DistanceSquared(robot.Position, rally) <= leashSquared
                        ? ChooseDefenderTarget(robot.Position, attack, rally, leashSquared)
                        : null;
                    if (target is null)
                    {
                        robot.MoveToward(rally, robot.MovementBudget(squad.Type.SpeedMmPerS, Config.TickMs));
                    }

                    _mobileUnits.Add(robot);
                    _robotTurns.Add(new RobotTurn(robot, attack, target, rally));
                }
            }

            // Ground separation must not deflect a flight or push units below it.
            foreach (CombatEnemy enemy in _enemies)
            {
                if (enemy.Type.Id != "flyer")
                {
                    _mobileUnits.Add(enemy);
                }
            }
        }

        private CombatEnemy? ChooseDefenderTarget(PositionMm position, AttackConfig attack, PositionMm? rally = null, long leashSquared = 0)
        {
            long rangeSquared = Square(attack.RangeMm);
            long bestDistance = long.MaxValue;
            long bestFlow = long.MaxValue;
            CombatEnemy? target = null;
            foreach (CombatEnemy enemy in _enemies)
            {
                long distance = DistanceSquared(position, enemy.Position);
                if (distance > rangeSquared || (enemy.Type.Id == "flyer" && !attack.CanHitFlyer) ||
                    (rally is PositionMm point && DistanceSquared(point, enemy.Position) > leashSquared))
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

        private void SeparateUnits()
        {
            const int separationRadiusMm = 240;
            const int separationNudgeMm = 12;
            CombatGrid grid = Layout.Grid;
            for (int i = 0; i < _mobileUnits.Count; i++)
            {
                CombatUnit first = _mobileUnits[i];
                for (int j = i + 1; j < _mobileUnits.Count; j++)
                {
                    CombatUnit second = _mobileUnits[j];
                    int dx = second.Position.X - first.Position.X;
                    int dy = second.Position.Y - first.Position.Y;
                    if (Math.Abs(dx) >= separationRadiusMm || Math.Abs(dy) >= separationRadiusMm ||
                        dx * dx + dy * dy >= separationRadiusMm * separationRadiusMm)
                    {
                        continue;
                    }

                    // Coincident units use the first ID's parity to choose a stable axis.
                    bool horizontal = (dx == 0 && dy == 0) ? first.EntityId % 2 == 0 : Math.Abs(dx) >= Math.Abs(dy);
                    int x = horizontal ? (dx < 0 ? -separationNudgeMm : separationNudgeMm) : 0;
                    int y = horizontal ? 0 : (dy < 0 ? -separationNudgeMm : separationNudgeMm);
                    first.Nudge(grid, -x, -y);
                    second.Nudge(grid, x, y);
                }
            }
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
                    DistanceSquared(enemy.Position, target.Point(enemy.Position, _hallPosition)) <= Square(enemy.Type.RangeMm))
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
            internal bool HasValue => Robot is not null || Structure is not null || Tower is not null || TownHall;

            internal PositionMm Point(PositionMm from, PositionMm hall) =>
                Robot?.Position ?? Structure?.NearestPoint(from) ?? Tower?.Slot.Position ?? hall;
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
