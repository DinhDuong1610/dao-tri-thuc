using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Domain.Common;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatState
    {
        private readonly List<CombatEnemy> _enemies = new List<CombatEnemy>();
        private readonly List<CombatEnemy> _arrived = new List<CombatEnemy>();
        private readonly Dictionary<string, int> _enemyKills;
        private readonly XorShift32Random _random;
        private readonly FlowField _flow;
        private readonly List<SpawnEntry> _spawnSchedule = new List<SpawnEntry>();
        private int _nextSpawn;
        private int _nextEntityId = 1;

        public CombatState(CombatConfig config, CombatLayout layout, uint seed, IEnumerable<DeployCommand> commands, int waveIndex)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            WaveConfig wave = config.Waves.SingleOrDefault(item => item.Index == waveIndex)
                ?? throw new ArgumentOutOfRangeException(nameof(waveIndex));
            if (commands is null)
            {
                throw new ArgumentNullException(nameof(commands));
            }

            WaveIndex = waveIndex;
            CommandLog = Array.AsReadOnly(commands.Where(command => command.WaveIndex == waveIndex).ToArray());
            TownHallHp = config.BaseHp;
            Seed = seed;
            _random = new XorShift32Random(seed);
            RandomState = seed == 0 ? 1u : seed;
            Enemies = _enemies.AsReadOnly();
            _enemyKills = config.Enemies.ToDictionary(enemy => enemy.Id, _ => 0, StringComparer.Ordinal);
            _flow = new FlowField(layout.Grid, layout.TownHallCell, config.BlockedCellCost);
            Structures = CreateStructures();
            BuildSchedule(wave);
        }

        public CombatConfig Config { get; }
        public CombatLayout Layout { get; }
        public uint Seed { get; }
        public int WaveIndex { get; }
        public long TickCount { get; private set; }
        public int TownHallHp { get; private set; }
        public bool IsFinished => TownHallHp == 0 || (_nextSpawn == _spawnSchedule.Count && _enemies.Count == 0);
        public IReadOnlyList<DeployCommand> CommandLog { get; }
        public IReadOnlyList<CombatStructure> Structures { get; }
        public IReadOnlyList<CombatEnemy> Enemies { get; }
        internal uint RandomState { get; private set; }
        internal int NextEntityId => _nextEntityId;
        internal int SpawnedCount => _nextSpawn;
        internal IReadOnlyDictionary<string, int> EnemyKills => _enemyKills;

        public long FlowDistanceAt(GridCell cell) => _flow.DistanceAt(cell);

        /// <summary>Advances one config tick. Commands are closed once a wave starts.</summary>
        public void Tick()
        {
            if (IsFinished)
            {
                throw new InvalidOperationException("The combat wave has already ended.");
            }

            SpawnDueEnemies();
            _flow.Refresh();
            MoveEnemies();
            // Robot movement, separation, and attack cooldowns are the T-205b phases between movement and damage.
            ApplyContactDamage();
            RemoveArrivals();
            TickCount++;
            // The terminal condition is evaluated on the state after all removals.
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
                CombatHash.Compute(this));
        }

        internal void DamageStructure(CombatStructure structure, int damage)
        {
            if (damage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            bool wasStanding = structure.Hp > 0;
            structure.ApplyDamage(damage);
            if (wasStanding && structure.Hp == 0)
            {
                foreach (GridCell cell in StructureCells.For(structure.Placement))
                {
                    _flow.SetBlocked(cell, false);
                }
            }
        }

        private IReadOnlyList<CombatStructure> CreateStructures()
        {
            var byType = Config.Structures.ToDictionary(item => item.Id, StringComparer.Ordinal);
            var occupied = new HashSet<GridCell> { Layout.TownHallCell };
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<CombatStructure>();
            foreach (StructurePlacement placement in Layout.Structures)
            {
                if (!ids.Add(placement.Id) || !StructureCells.Fits(Layout.Grid, placement) ||
                    !byType.TryGetValue(placement.Type, out StructureConfig? definition))
                {
                    throw new ArgumentException($"Invalid combat structure '{placement.Id}'.", nameof(Layout));
                }

                var structure = new CombatStructure(_nextEntityId++, placement, definition.GetHp(placement.Level));
                foreach (GridCell cell in StructureCells.For(placement))
                {
                    if (!occupied.Add(cell))
                    {
                        throw new ArgumentException($"Overlapping combat structure '{placement.Id}'.", nameof(Layout));
                    }

                    _flow.SetBlocked(cell, structure.Hp > 0);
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

        private void MoveEnemies()
        {
            foreach (CombatEnemy enemy in _enemies)
            {
                if (enemy.Move(Config.TickMs, Layout.Grid, _flow))
                {
                    _arrived.Add(enemy);
                }
            }
        }

        private void ApplyContactDamage()
        {
            foreach (CombatEnemy enemy in _arrived)
            {
                TownHallHp = Math.Max(0, TownHallHp - enemy.Type.Damage);
            }
        }

        private void RemoveArrivals()
        {
            if (_arrived.Count > 0)
            {
                _enemies.RemoveAll(_arrived.Contains);
                _arrived.Clear();
            }
        }

        private sealed record SpawnEntry(long Tick, EnemyConfig Type, SpawnPoint Point, string? BoatGroupId);
    }
}
