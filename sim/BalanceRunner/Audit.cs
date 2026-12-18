using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.BalanceRunner
{
    public static class Audit
    {
        public static bool Replay(string json, TextWriter output)
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var log = document.RootElement;
            uint seed = log.GetProperty("seed").GetUInt32();
            var snapshot = log.GetProperty("snapshot");
            var config = CombatConfig.Parse(snapshot.GetProperty("config").GetRawText());
            bool contest = snapshot.GetProperty("isContest").GetBoolean();
            int workshop = Int(snapshot, "workshopPct");
            int hp = Int(snapshot, "startingTownHallHp");
            var layout = config.StandardLayout;
            if (snapshot.TryGetProperty("structures", out var structures))
            {
                layout = layout.WithIslandStructures(structures.EnumerateArray().Select(ReadStructure));
            }

            bool matched = true;
            CombatState? state = null;
            foreach (var wave in log.GetProperty("waves").EnumerateArray())
            {
                int index = Int(wave, "index");
                if (index != (state?.WaveIndex ?? 0) + 1 || index > config.Waves.Count || state?.TownHallHp == 0)
                {
                    throw new InvalidDataException($"Unexpected wave {index}.");
                }

                var commands = wave.GetProperty("commands").EnumerateArray().Select(c => Command(c, index)).ToArray();
                int grant = Int(wave, "reinforcement");
                state = state == null
                    ? new CombatState(config, layout, seed, commands, index, new CombatAttemptOptions(grant, workshop, contest, hp))
                    : state.StartNextWave(commands, grant);
                Matrix.Finish(state);
                var result = state.GetResult();
                var actual = JsonSerializer.SerializeToElement(new
                {
                    townHallHpAfter = result.TownHallHpAfter,
                    enemyKillsByType = result.EnemyKillsByType,
                    robotsAliveBySquad = result.RobotsAliveBySquad,
                    lowestStructureHp = result.LowestStructureHp,
                    simHash = result.SimHash,
                    won = result.Won,
                });
                var reported = wave.GetProperty("reported");
                var differences = actual.EnumerateObject().Where(p =>
                    !reported.TryGetProperty(p.Name, out var value) || !JsonElement.DeepEquals(value, p.Value))
                    .Select(p => p.Name).ToArray();
                matched &= differences.Length == 0;
                output.WriteLine($"Wave {index}: " + (differences.Length == 0 ? "MATCH" : "MISMATCH " + string.Join(", ", differences)));
            }

            if (state == null || (state.TownHallHp > 0 && state.WaveIndex != config.Waves.Count))
            {
                throw new InvalidDataException("Incomplete attempt.");
            }

            return matched;
        }

        private static StructurePlacement ReadStructure(JsonElement item) =>
            new StructurePlacement(StringValue(item, "id"), StringValue(item, "type"), Int(item, "level"),
                new GridCell(Int(item, "column"), Int(item, "row")), Int(item, "width"), Int(item, "height"),
                Int(item, "startingHp"), item.GetProperty("ruinedAtAttemptStart").GetBoolean());

        private static DeployCommand Command(JsonElement c, int index) => StringValue(c, "type") switch
        {
            "placeTower" => new DeployCommand.PlaceTower(index, Int(c, "slotId"), StringValue(c, "towerId")),
            "upgradeTower" => new DeployCommand.UpgradeTower(index, Int(c, "slotId")),
            "buySquad" => new DeployCommand.BuySquad(index, Int(c, "squadId"), StringValue(c, "squadTypeId"), Int(c, "rallyPointId")),
            "setRallyPoint" => new DeployCommand.SetRallyPoint(index, Int(c, "squadId"), Int(c, "rallyPointId")),
            _ => throw new InvalidDataException($"Unknown command in wave {index}."),
        };

        private static int Int(JsonElement item, string key) => item.GetProperty(key).GetInt32();

        private static string StringValue(JsonElement item, string key) =>
            item.GetProperty(key).GetString() ?? throw new InvalidDataException($"Missing {key}.");
    }
}
