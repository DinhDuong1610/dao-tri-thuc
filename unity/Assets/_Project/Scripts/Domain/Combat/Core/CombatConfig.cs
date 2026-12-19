using System;
using System.Collections.Generic;
using System.Linq;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatConfig
    {
        internal CombatConfig(int schemaVersion, string configVersion, string status, int tickMs, int baseHp,
            int baseHpDisplayMultiplier, ReinforcementConfig reinforcement, UpgradeConfig upgrade,
            IReadOnlyList<TowerConfig> towers, SquadConfig squads, IReadOnlyList<EnemyConfig> enemies,
            IReadOnlyList<WaveConfig> waves, IReadOnlyList<StructureConfig> structures, int wallCellCost, int buildingCellCost, int hallGuardRadiusMm,
            RepairConfig repair, IReadOnlyList<CombatLayout> layouts, int? watchtowerRangeMm)
        {
            SchemaVersion = schemaVersion;
            ConfigVersion = configVersion;
            Status = status;
            TickMs = tickMs;
            BaseHp = baseHp;
            BaseHpDisplayMultiplier = baseHpDisplayMultiplier;
            Reinforcement = reinforcement;
            Upgrade = upgrade;
            Towers = towers;
            Squads = squads;
            Enemies = enemies;
            Waves = waves;
            Structures = structures;
            WallCellCost = wallCellCost;
            BuildingCellCost = buildingCellCost;
            HallGuardRadiusMm = hallGuardRadiusMm;
            Repair = repair;
            Layouts = layouts;
            WatchtowerRangeMm = watchtowerRangeMm;
        }

        public int SchemaVersion { get; }
        public string ConfigVersion { get; }
        public string Status { get; }
        public int TickMs { get; }
        public int BaseHp { get; }
        public int BaseHpDisplayMultiplier { get; }
        public ReinforcementConfig Reinforcement { get; }
        public UpgradeConfig Upgrade { get; }
        public IReadOnlyList<TowerConfig> Towers { get; }
        public SquadConfig Squads { get; }
        public IReadOnlyList<EnemyConfig> Enemies { get; }
        public IReadOnlyList<WaveConfig> Waves { get; }
        public IReadOnlyList<StructureConfig> Structures { get; }
        public int WallCellCost { get; }
        public int BuildingCellCost { get; }
        public int HallGuardRadiusMm { get; }
        public RepairConfig Repair { get; }
        public IReadOnlyList<CombatLayout> Layouts { get; }
        public int? WatchtowerRangeMm { get; }
        public CombatLayout StandardLayout => Layouts.Single(layout => layout.Id == "standard");

        public static CombatConfig Parse(string json) => CombatConfigReader.Read(json);
    }

    public sealed record ReinforcementConfig(int Initial, int PerRequirementMet);
    public sealed record UpgradeConfig(int Cost, int DamagePctPerLevel, int MaxLevel);
    public sealed record AttackConfig(int Damage, int RangeMm, int CooldownMs, int SplashRadiusMm,
        bool ArmorPiercing, bool CanHitFlyer, int SlowPct, int SlowDurationMs);
    public sealed record TowerConfig(string Id, int Cost, int Hp, AttackConfig Attack);
    public sealed record SquadTypeConfig(string Id, int Cost, int RobotCount, int Hp, int SpeedMmPerS, AttackConfig Attack);

    public sealed class SquadConfig
    {
        internal SquadConfig(int aggroMm, int leashMm, IReadOnlyList<int> maxByBarracksLevel, IReadOnlyList<SquadTypeConfig> types)
        {
            AggroMm = aggroMm;
            LeashMm = leashMm;
            MaxByBarracksLevel = maxByBarracksLevel;
            Types = types;
        }

        public int AggroMm { get; }
        public int LeashMm { get; }
        public IReadOnlyList<int> MaxByBarracksLevel { get; }
        public IReadOnlyList<SquadTypeConfig> Types { get; }
    }

    public sealed record EnemyConfig(string Id, char Code, bool Enabled, int Hp, int Armor, int SpeedMmPerS,
        int Damage, int RangeMm, int CooldownMs, int AggroMm, int BuildingAggroMm, int StructureDamagePct);

    public sealed class StructureConfig
    {
        internal StructureConfig(string id, IReadOnlyList<int> hpByLevel)
        {
            Id = id;
            HpByLevel = hpByLevel;
        }

        public string Id { get; }
        public IReadOnlyList<int> HpByLevel { get; }

        public int GetHp(int level)
        {
            if (level <= 0 || level > HpByLevel.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(level), $"Invalid level {level} for {Id}.");
            }

            return HpByLevel[level - 1];
        }
    }

    public sealed class RepairConfig
    {
        internal RepairConfig(int damagedPct, int ruinedPct, int maxPerAttempt, IReadOnlyDictionary<string, int> baseValue)
        {
            DamagedPct = damagedPct;
            RuinedPct = ruinedPct;
            MaxPerAttempt = maxPerAttempt;
            BaseValue = baseValue;
        }

        public int DamagedPct { get; }
        public int RuinedPct { get; }
        public int MaxPerAttempt { get; }
        public IReadOnlyDictionary<string, int> BaseValue { get; }
    }
}
