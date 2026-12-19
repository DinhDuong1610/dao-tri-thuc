using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Domain.Common;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed partial class CombatState
    {
        private readonly List<CombatEnemy> _enemies = new List<CombatEnemy>();
        private readonly List<CombatTower> _towers = new List<CombatTower>();
        private readonly List<CombatSquad> _squads = new List<CombatSquad>();
        private readonly Dictionary<string, int> _enemyKills;
        private readonly XorShift32Random _random;
        private readonly FlowField _flow;
        private readonly CombatStructure?[] _blockers;
        private readonly List<SpawnEntry> _spawnSchedule = new List<SpawnEntry>();
        private readonly CombatStructure? _barracks;
        private readonly CombatStructure[] _watchtowers;
        private readonly AttackConfig _watchtowerAttack;
        private readonly CombatStructure _hall;
        private readonly List<(int Cell, EnemyTarget Target)> _buildings = new List<(int, EnemyTarget)>();
        private readonly EnemyTarget[] _goals;
        private readonly CombatAttemptOptions _options;
        private int _nextSpawn;
        private int _nextEntityId = 1;
        private bool _terrainChanged;

        public CombatState(CombatConfig config, CombatLayout layout, uint seed, IEnumerable<DeployCommand> commands,
            int waveIndex, CombatAttemptOptions? options = null)
            : this(config, layout, seed, commands, waveIndex, options ?? new CombatAttemptOptions(), null, 0)
        {
        }

        private CombatState(CombatConfig config, CombatLayout layout, uint seed, IEnumerable<DeployCommand> commands,
            int waveIndex, CombatAttemptOptions options, CombatState? previous, int granted)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            if (layout is null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            Layout = options.IsContest ? config.StandardLayout : layout;
            WaveConfig wave = config.Waves.SingleOrDefault(item => item.Index == waveIndex)
                ?? throw new ArgumentOutOfRangeException(nameof(waveIndex));
            if (commands is null)
            {
                throw new ArgumentNullException(nameof(commands));
            }

            WaveIndex = waveIndex;
            CommandLog = Array.AsReadOnly(commands.Where(command => command.WaveIndex == waveIndex).ToArray());
            TownHallHp = previous?.TownHallHp ?? (options.IsContest ? config.BaseHp : options.StartingTownHallHp ?? config.BaseHp);
            if (TownHallHp <= 0 || TownHallHp > config.BaseHp)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "Initial Town Hall HP must be between 1 and baseHp.");
            }

            ReinforcementRemaining = previous is null
                ? options.StartingReinforcement ?? config.Reinforcement.Initial
                : checked(previous.ReinforcementRemaining + granted);
            if (options.WorkshopPct < 0 || ReinforcementRemaining < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "Workshop bonus and reinforcement must be nonnegative.");
            }

            _options = options;
            Seed = seed;
            RandomState = previous?.RandomState ?? (seed == 0 ? 1u : seed);
            _random = new XorShift32Random(RandomState);
            _nextEntityId = previous?.NextEntityId ?? 1;
            Enemies = _enemies.AsReadOnly();
            Towers = _towers.AsReadOnly();
            Squads = _squads.AsReadOnly();
            _enemyKills = config.Enemies.ToDictionary(enemy => enemy.Id, _ => 0, StringComparer.Ordinal);
            _flow = new FlowField(Layout.Grid, Layout.TownHallCell, config.BuildingCellCost);
            _blockers = new CombatStructure?[Layout.Grid.CellCount];
            _goals = new EnemyTarget[Layout.Grid.CellCount];
            _hall = new CombatStructure(0, Layout.Hall, config.BaseHp, Layout.Grid);
            foreach (GridCell cell in StructureCells.For(Layout.Hall)) _flow.SetCost(cell, 0);
            foreach (TowerSlot slot in Layout.Slots) _flow.SetCost(Cell(slot.Position), 0);
            Structures = CreateStructures(previous);
            WorkshopPct = previous?.WorkshopPct ?? InitialWorkshopBonus(options);
            _barracks = Structures.FirstOrDefault(item => item.Placement.Type == "barracks");
            _watchtowers = Structures.Where(item => item.Placement.Type == "watchtower" && !item.Placement.RuinedAtAttemptStart).ToArray();
            AttackConfig bolt = config.Towers.Single(item => item.Id == "bolt_tower").Attack;
            _watchtowerAttack = bolt with { CanHitFlyer = false, RangeMm = config.WatchtowerRangeMm ?? Math.Max(1, bolt.RangeMm / 2) };
            if (previous is not null)
            {
                RestoreDeployment(previous);
            }

            ApplyDeployment();
            RebuildGoals();
            BuildSchedule(wave);
        }

        public CombatConfig Config { get; }
        public CombatLayout Layout { get; }
        public uint Seed { get; }
        public int WaveIndex { get; }
        public long TickCount { get; private set; }
        public int TownHallHp { get; private set; }
        public int WorkshopPct { get; }
        public int ReinforcementRemaining { get; private set; }
        public bool IsFinished => TownHallHp == 0 || (_nextSpawn == _spawnSchedule.Count && _enemies.Count == 0);
        public IReadOnlyList<DeployCommand> CommandLog { get; }
        public IReadOnlyList<CombatStructure> Structures { get; }
        public IReadOnlyList<CombatEnemy> Enemies { get; }
        public IReadOnlyList<CombatTower> Towers { get; }
        public IReadOnlyList<CombatSquad> Squads { get; }
        internal uint RandomState { get; private set; }
        internal int NextEntityId => _nextEntityId;
        internal int SpawnedCount => _nextSpawn;
        internal IReadOnlyDictionary<string, int> EnemyKills => _enemyKills;

        public long FlowDistanceAt(GridCell cell) => _flow.DistanceAt(cell);

        /// <summary>Carries the finished wave's state forward, with an additional server-granted balance.</summary>
        public CombatState StartNextWave(IEnumerable<DeployCommand> commands, int reinforcementGranted = 0)
        {
            if (!IsFinished || TownHallHp == 0 || !Config.Waves.Any(wave => wave.Index == WaveIndex + 1))
            {
                throw new InvalidOperationException("The next wave requires a completed, won wave and a following wave in config.");
            }

            if (reinforcementGranted < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reinforcementGranted));
            }

            return new CombatState(Config, Layout, Seed, commands, WaveIndex + 1, _options, this, reinforcementGranted);
        }

        private int InitialWorkshopBonus(CombatAttemptOptions options)
        {
            if (options.IsContest || options.WorkshopPct == 0)
            {
                return 0;
            }

            CombatStructure[] workshops = Structures.Where(item => item.Placement.Type == "workshop").ToArray();
            return workshops.Length == 0 || workshops.Any(item => item.Hp > 0 && !item.Placement.RuinedAtAttemptStart)
                ? options.WorkshopPct
                : 0;
        }

        /// <summary>Advances one config tick. Commands are closed once a wave starts.</summary>
        public void Tick()
        {
            if (IsFinished)
            {
                throw new InvalidOperationException("The combat wave has already ended.");
            }

            SpawnDueEnemies();
            if (_terrainChanged)
            {
                RebuildGoals();

                _terrainChanged = false;
            }

            MoveEnemies();
            MoveRobots();
            ResolveAttacks();
            TickCount++;
        }

        public CombatWaveResult GetResult()
        {
            if (!IsFinished)
            {
                throw new InvalidOperationException("The combat wave is still running.");
            }

            return new CombatWaveResult(WaveIndex, TownHallHp,
                new ReadOnlyDictionary<string, int>(new Dictionary<string, int>(_enemyKills, StringComparer.Ordinal)),
                new ReadOnlyDictionary<string, int>(Structures.ToDictionary(
                    structure => structure.Placement.Id, structure => structure.LowestHp, StringComparer.Ordinal)),
                new ReadOnlyDictionary<int, int>(_squads.ToDictionary(squad => squad.SquadId,
                    squad => squad.Robots.Count(robot => robot.Hp > 0))),
                CombatHash.Compute(this));
        }

        private void DamageStructure(CombatStructure structure, long damage)
        {
            bool wasStanding = structure.Hp > 0;
            structure.ApplyDamage(damage);
            if (wasStanding && structure.Hp == 0)
            {
                _terrainChanged = true;
                foreach (GridCell cell in StructureCells.For(structure.Placement))
                {
                    _blockers[Layout.Grid.IndexOf(cell)] = null;
                    _flow.SetBlocked(cell, false);
                }
            }
        }

        private IReadOnlyList<CombatStructure> CreateStructures(CombatState? previous)
        {
            var byType = Config.Structures.ToDictionary(item => item.Id, StringComparer.Ordinal);
            var occupied = new HashSet<GridCell>(StructureCells.For(Layout.Hall));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<CombatStructure>();
            foreach (StructurePlacement placement in Layout.Structures)
            {
                if (!ids.Add(placement.Id) || !StructureCells.Fits(Layout.Grid, placement) ||
                    !byType.TryGetValue(placement.Type, out StructureConfig? definition))
                {
                    throw new ArgumentException($"Invalid combat structure '{placement.Id}'.", nameof(Layout));
                }

                int maxHp = definition.GetHp(placement.Level);
                var structure = previous is null
                    ? new CombatStructure(_nextEntityId++, placement, maxHp, Layout.Grid)
                    : new CombatStructure(previous.Structures[result.Count], Layout.Grid);
                foreach (GridCell cell in StructureCells.For(placement))
                {
                    if (!occupied.Add(cell))
                    {
                        throw new ArgumentException($"Overlapping combat structure '{placement.Id}'.", nameof(Layout));
                    }

                    if (structure.Hp > 0 && placement.Type != "gate")
                    {
                        _blockers[Layout.Grid.IndexOf(cell)] = structure;
                        _flow.SetCost(cell, placement.Type == "wall" ? Config.WallCellCost : Config.BuildingCellCost);
                    }
                }

                result.Add(structure);
            }

            return result.AsReadOnly();
        }

        private void BuildSchedule(WaveConfig wave)
        {
            var byCode = Config.Enemies.ToDictionary(enemy => enemy.Code);
            var bySpawn = Layout.SpawnPoints.ToDictionary(point => point.Id, StringComparer.Ordinal);
            int tickInterval = wave.SpawnIntervalMs / Config.TickMs;
            foreach (SpawnGroup group in wave.SpawnGroups)
            {
                long groupStart = (long)_spawnSchedule.Count * tickInterval;
                SpawnPoint point = bySpawn[group.SpawnPointId];
                for (int index = 0; index < group.Count; index++)
                {
                    long tick = groupStart + (group.BoatGroupId is null ? (long)index * tickInterval : 0);
                    _spawnSchedule.Add(new SpawnEntry(tick, byCode[wave.Sequence[_spawnSchedule.Count]], point, group.BoatGroupId));
                }
            }
        }

        private void SpawnDueEnemies()
        {
            while (_nextSpawn < _spawnSchedule.Count && _spawnSchedule[_nextSpawn].Tick == TickCount)
            {
                SpawnEntry spawn = _spawnSchedule[_nextSpawn++];
                RandomState = _random.NextUInt();
                int offset = (int)(RandomState % (uint)(2 * spawn.Point.SpreadMm + 1)) - spawn.Point.SpreadMm;
                _enemies.Add(new CombatEnemy(_nextEntityId++, spawn.Type, spawn.Point, spawn.BoatGroupId, Layout.Grid, offset));
            }
        }

        private sealed record SpawnEntry(long Tick, EnemyConfig Type, SpawnPoint Point, string? BoatGroupId);
    }
}
