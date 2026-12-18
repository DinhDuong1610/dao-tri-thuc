using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using NUnit.Framework;
using static DaoTriThuc.Tests.Combat.CombatFixture;

namespace DaoTriThuc.Tests.Combat
{
    public class CombatVectorTests
    {
        private static readonly JsonSerializerOptions _camelCase = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
        };

        private static string VectorPath(string name)
        {
            // Test project is unchanged. Locate shared fixtures from the runner output under sim/Tests/bin.
            DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null)
            {
                string candidate = Path.Combine(folder.FullName, "content", "test-vectors", name);
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                folder = folder.Parent;
            }

            throw new FileNotFoundException($"Shared combat vector '{name}' was not found.");
        }

        private static IEnumerable<TestCaseData> Cases(string name)
        {
            JsonNode root = JsonNode.Parse(File.ReadAllText(VectorPath(name)))!;
            Assert.That(root["schemaVersion"]!.GetValue<int>(), Is.EqualTo(1));
            string published = root["configVersion"]!.GetValue<string>();
            string live = ReadConfig()["configVersion"]!.GetValue<string>();
            // 1.2.1 only adds Group B structures. Existing combat and repair inputs are unchanged.
            if (published != live)
            {
                Assert.That((published, live), Is.EqualTo(("1.2.0", "1.2.1")));
            }

            return root["cases"]!.AsArray().Select(item =>
                new TestCaseData(item!).SetArgDisplayNames(item!["id"]!.GetValue<string>()));
        }

        public static IEnumerable<TestCaseData> SimCases() => Cases("sim-v2.json");
        public static IEnumerable<TestCaseData> RepairCases() => Cases("repair.json");

        [TestCaseSource(nameof(SimCases))]
        public void ReplaysSimVector(JsonNode vector)
        {
            JsonArray actual = Replay(vector);
            Assert.That(JsonNode.DeepEquals(actual, vector["expected"]), Is.True, actual.ToJsonString(_camelCase));
        }

        [TestCaseSource(nameof(RepairCases))]
        public void MatchesRepairVectorAndIgnoresInputOrdering(JsonNode vector)
        {
            JsonObject root = ReadConfig();
            if (vector["maxPerAttempt"] is JsonNode cap)
            {
                root["repair"]!["maxPerAttempt"] = cap.DeepClone();
            }

            CombatConfig config = CombatConfig.Parse(root.ToJsonString());
            StructurePlacement[] structures = Structures(vector["structures"]!);
            var lowestHp = vector["lowestHp"]!.Deserialize<Dictionary<string, int>>()!;
            JsonArray actual = Repair(config, structures, lowestHp);

            Assert.That(JsonNode.DeepEquals(actual, vector["expected"]), Is.True, actual.ToJsonString(_camelCase));
            Assert.That(JsonNode.DeepEquals(actual, Repair(config, structures.Reverse(), lowestHp)), Is.True);
        }

        private static JsonArray Replay(JsonNode vector)
        {
            JsonObject root = ReadConfig();
            // CombatHash includes the published version in every wave hash.
            root["configVersion"] = vector.Root["configVersion"]!.GetValue<string>();
            if (vector["configPatch"] is JsonObject patch)
            {
                foreach (var item in patch)
                {
                    ApplyPatch(root, item.Key, item.Value);
                }
            }

            CombatConfig config = CombatConfig.Parse(root.ToJsonString());
            CombatLayout layout = vector["structures"] is JsonNode structures
                ? config.StandardLayout.WithIslandStructures(Structures(structures))
                : config.StandardLayout;
            var outcomes = new JsonArray();
            CombatState? state = null;
            foreach (JsonNode? wave in vector["waves"]!.AsArray())
            {
                int index = wave!["index"]!.GetValue<int>();
                DeployCommand[] commands = wave["commands"]!.AsArray().Select(item => ReadCommand(item!, index)).ToArray();
                int reinforcement = wave["reinforcement"]!.GetValue<int>();
                state = state is null
                    ? new CombatState(config, layout, vector["seed"]!.GetValue<uint>(), commands, index,
                        new CombatAttemptOptions(reinforcement, vector["workshopPct"]?.GetValue<int>() ?? 0))
                    : state.StartNextWave(commands, reinforcement);

                Assert.That(state.WaveIndex, Is.EqualTo(index));
                CombatWaveResult result = Finish(state);
                var outcome = new JsonObject
                {
                    ["waveIndex"] = index,
                    ["ticks"] = state.TickCount,
                    ["townHallHpAfter"] = result.TownHallHpAfter,
                    ["enemyKillsByType"] = JsonSerializer.SerializeToNode(result.EnemyKillsByType),
                    ["lowestStructureHp"] = JsonSerializer.SerializeToNode(result.LowestStructureHp),
                    ["robotsAliveBySquad"] = JsonSerializer.SerializeToNode(result.RobotsAliveBySquad),
                    ["won"] = result.Won,
                    ["simHash"] = result.SimHash,
                };
                if (vector["includeRepair"]?.GetValue<bool>() == true)
                {
                    outcome["repair"] = Repair(config, layout.Structures, result.LowestStructureHp);
                }

                outcomes.Add(outcome);
            }

            return outcomes;
        }

        private static JsonArray Repair(CombatConfig config, IEnumerable<StructurePlacement> structures, IReadOnlyDictionary<string, int> lowestHp)
        {
            return new JsonArray(CombatRepair.RepairCost(config, structures, lowestHp).Select(item => (JsonNode?)new JsonObject
            {
                ["structureId"] = item.StructureId,
                ["status"] = item.Status.ToString().ToLowerInvariant(),
                ["cost"] = item.Cost,
            }).ToArray());
        }

        private static void ApplyPatch(JsonObject root, string path, JsonNode? value)
        {
            string[] segments = path.Split('/');
            JsonNode parent = root;
            foreach (string segment in segments.Take(segments.Length - 1))
            {
                parent = parent is JsonArray array ? array[int.Parse(segment)]! : parent[segment]!;
            }

            if (parent is JsonArray target)
            {
                target[int.Parse(segments.Last())] = value?.DeepClone();
            }
            else
            {
                parent[segments.Last()] = value?.DeepClone();
            }
        }

        private static StructurePlacement[] Structures(JsonNode node) =>
            node.Deserialize<StructureInput[]>(_camelCase)!.Select(item =>
                new StructurePlacement(item.Id, item.Type, item.Level, new GridCell(item.Column, item.Row),
                    item.Width, item.Height, item.StartingHp, item.RuinedAtAttemptStart, item.PaidValue)).ToArray();

        private static DeployCommand ReadCommand(JsonNode command, int index) => command["type"]!.GetValue<string>() switch
        {
            "placeTower" => new DeployCommand.PlaceTower(index, Id(command, "slotId"), command["towerId"]!.GetValue<string>()),
            "upgradeTower" => new DeployCommand.UpgradeTower(index, Id(command, "slotId")),
            "buySquad" => new DeployCommand.BuySquad(index, Id(command, "squadId"), command["squadTypeId"]!.GetValue<string>(), Id(command, "rallyPointId")),
            "setRallyPoint" => new DeployCommand.SetRallyPoint(index, Id(command, "squadId"), Id(command, "rallyPointId")),
            _ => throw new InvalidDataException("Unknown command type in a sim vector."),
        };

        private static int Id(JsonNode command, string key) => command[key]!.GetValue<int>();

        private sealed record StructureInput(string Id, string Type, int Level, int Column = 0, int Row = 0,
            int Width = 1, int Height = 1, int? StartingHp = null, bool RuinedAtAttemptStart = false, int? PaidValue = null);
    }
}
