using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DaoTriThuc.Domain.Combat.Core;
using static DaoTriThuc.Domain.Combat.Core.DeployCommand;

namespace DaoTriThuc.BalanceRunner
{
    public static class Matrix
    {
        private static IEnumerable<DeployCommand> Plan(string strategy, int limit)
        {
            PlaceTower Cannon(int slot) => new PlaceTower(1, slot, "cannon_tower");
            PlaceTower Bolt(int slot) => new PlaceTower(1, slot, "bolt_tower");
            UpgradeTower Up(int slot) => new UpgradeTower(1, slot);
            var guard = new BuySquad(1, 1, "guard_squad", 3);
            var archers = new BuySquad(1, 2, "archer_squad", 3);
            return strategy switch
            {
                "none" => Array.Empty<DeployCommand>(),
                "cheap" => new DeployCommand[] { Bolt(5), Bolt(4), Bolt(2), Bolt(1), Bolt(3), Up(5), Up(4) },
                "focus" => new DeployCommand[] { Bolt(5), Up(5), Up(5), Bolt(4), Up(4), Up(4), Bolt(2) },
                "squads" => new DeployCommand[] { guard, archers, archers with { SquadId = 3 } }.Take(limit),
                "mixed" => new DeployCommand[] { Bolt(1), Cannon(5), guard, Cannon(4), Up(5), Up(4) },
                "ground" => new DeployCommand[] { new PlaceTower(1, 1, "frost_tower"), Cannon(5), guard, Cannon(4), Up(5), Up(4) },
                "poor" => new DeployCommand[] { new PlaceTower(1, 3, "frost_tower"), Up(3), guard with { RallyPointId = 1 }, Up(3), Bolt(1), Up(1), Up(1) },
                _ => throw new ArgumentException(strategy),
            };
        }

        public sealed record Row(uint Seed, int Level, int Workshop, string Strategy, int Met, int Hp, int Fee, long[] Ticks)
        {
            public bool Won => Hp > 0;
            public override string ToString() =>
                $"{Seed} {Level} {Workshop} {Strategy} {Met} {(Won ? "W" : "L" + Ticks.Length)} {Hp} {Fee} {string.Join("/", Ticks)}";
        }

        private static Row Run(CombatConfig config, CombatLayout layout, uint seed, int level, int workshop, string strategy, int met)
        {
            var plan = new Queue<DeployCommand>(Plan(strategy, config.Squads.MaxByBarracksLevel[level - 1]));
            var ticks = new List<long>();
            CombatState? state = null;
            for (int wave = 1; wave <= 3; wave++)
            {
                // Round-robin successes across groups of 3, 3 and 2.
                int count = (met + 3 - wave) / 3;
                int grant = count * config.Reinforcement.PerRequirementMet + (wave == 1 ? config.Reinforcement.Initial : 0);
                int budget = grant + (state?.ReinforcementRemaining ?? 0);
                var commands = new List<DeployCommand>();
                while (plan.TryPeek(out var next))
                {
                    int cost = next switch
                    {
                        PlaceTower tower => config.Towers.Single(t => t.Id == tower.TowerId).Cost,
                        BuySquad squad => config.Squads.Types.Single(t => t.Id == squad.SquadTypeId).Cost,
                        _ => config.Upgrade.Cost,
                    };
                    if (cost > budget)
                    {
                        break;
                    }

                    budget -= cost;
                    commands.Add(plan.Dequeue() with { WaveIndex = wave });
                }

                state = state == null
                    ? new CombatState(config, layout, seed, commands, wave, new CombatAttemptOptions(grant, workshop))
                    : state.StartNextWave(commands, grant);
                Finish(state);

                ticks.Add(state.TickCount);
                if (state.TownHallHp == 0)
                {
                    break;
                }
            }

            var result = state!.GetResult();
            int fee = CombatRepair.RepairCost(config, layout.Structures, result.LowestStructureHp).Sum(r => r.Cost);
            return new Row(seed, level, workshop, strategy, met, state.TownHallHp, fee, ticks.ToArray());
        }

        public static bool Check(CombatConfig config, Row[] rows, TextWriter output)
        {
            bool passed = true;
            void Require(bool valid, string message)
            {
                if (!valid)
                {
                    passed = false;
                    output.WriteLine($"FAIL {message}");
                }
            }

            Require(rows.Length > 0, "Empty matrix");
            foreach (var row in rows)
            {
                Require(row.Strategy != "none" || (!row.Won && row.Ticks.Length <= 2), $"No deployment: {row}");
                Require(row.Met > 3 || !row.Won, $"Low score win: {row}");
                Require(row.Met != 8 || row.Strategy != "mixed" || row.Hp * 100 >= config.BaseHp * 70, $"Mixed HP: {row}");
                Require(row.Ticks.All(t => t * config.TickMs is >= 45000 and <= 90000), $"Duration: {row}");
            }

            foreach (var group in rows.GroupBy(r => (r.Level, r.Workshop, r.Seed)))
            {
                Require(group.Any(r => r.Met == 6 && r.Won), $"No win at 6: {group.Key}");
            }

            foreach (var group in rows.GroupBy(r => (r.Level, r.Workshop)))
            {
                CheckFee(group.Where(r => r.Strategy == "mixed" && !r.Won && r.Ticks.Length == 3),
                    config.Repair.MaxPerAttempt / 2m, $"mixed L3 {group.Key}");
                CheckFee(group.Where(r => r.Won && r.Met == 8), 5, $"wins at 8 {group.Key}");
            }

            return passed;

            void CheckFee(IEnumerable<Row> sample, decimal limit, string label)
            {
                int[] fees = sample.Select(r => r.Fee).OrderBy(f => f).ToArray();
                if (fees.Length == 0)
                {
                    Require(false, $"No fee samples: {label}");
                    return;
                }

                decimal median = (fees[(fees.Length - 1) / 2] + fees[fees.Length / 2]) / 2m;
                output.WriteLine($"Median fee {label} = {median} (n={fees.Length}, max={limit})");
                Require(median <= limit, label);
            }
        }

        internal static void Finish(CombatState state)
        {
            while (!state.IsFinished)
            {
                if (state.TickCount >= 15000)
                {
                    throw new InvalidDataException($"Wave {state.WaveIndex} exceeded 15000 ticks.");
                }

                state.Tick();
            }
        }

        public static Row[] Generate(CombatConfig config, uint[] seeds, int[] scores)
        {
            using var island = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "island.json")));
            var shop = island.RootElement.GetProperty("catalog").EnumerateArray().Single(b => b.GetProperty("type").GetString() == "workshop");
            int max = shop.GetProperty("levels").GetArrayLength() * shop.GetProperty("effect").GetProperty("damagePctPerLevel").GetInt32();
            var standard = config.StandardLayout;
            var cases = from level in new[] { 1, 2 }
                        let layout = level == 2 ? standard : standard.WithIslandStructures(
                            standard.Structures.Where(s => s.Type is not ("wall" or "gate"))
                                .Select(s => s.Type == "barracks" ? s with { Level = level } : s))
                        from workshop in new[] { 0, max }
                        from seed in seeds
                        from strategy in new[] { "none", "cheap", "focus", "squads", "mixed", "ground", "poor" }
                        from met in scores
                        select new { level, layout, workshop, seed, strategy, met };
            return cases.AsParallel().AsOrdered().Select(c => Run(config, c.layout, c.seed, c.level, c.workshop, c.strategy, c.met)).ToArray();
        }
    }
}
