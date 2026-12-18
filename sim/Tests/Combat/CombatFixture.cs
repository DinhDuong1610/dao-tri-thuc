using System;
using System.IO;
using System.Text.Json.Nodes;
using DaoTriThuc.Domain.Combat.Core;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Combat
{
    internal static class CombatFixture
    {
        internal static JsonObject ReadConfig() =>
            JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "combat.json")))!.AsObject();

        // Published checkpoints and shared vectors can predate the live wave roster.
        internal static CombatConfig ForVersion(string version)
        {
            JsonObject current = ReadConfig();
            if (current["configVersion"]!.GetValue<string>() == version)
            {
                return CombatConfig.Parse(current.ToJsonString());
            }

            string path = Path.Combine(AppContext.BaseDirectory, "audit", "matched.json");
            JsonNode snapshot = JsonNode.Parse(File.ReadAllText(path))!["snapshot"]!["config"]!;
            CombatConfig archived = CombatConfig.Parse(snapshot.ToJsonString());
            Assert.That(archived.ConfigVersion, Is.EqualTo(version));
            // Island and contest still run against the live rules. Check their shared inputs.
            Assert.That(JsonNode.DeepEquals(snapshot["layouts"], current["layouts"]), Is.True);
            Assert.That(archived.BaseHp, Is.EqualTo(current["baseHp"]!.GetValue<int>()));
            Assert.That(archived.Waves.Count, Is.EqualTo(current["waves"]!.AsArray().Count));
            return archived;
        }

        internal static CombatConfig Arena(string sequence = "n", Action<JsonObject>? setup = null)
        {
            JsonObject root = ReadConfig();
            JsonNode layout = root["layouts"]![0]!;
            layout["wallCells"] = new JsonArray();
            layout["structures"] = new JsonArray();
            layout["spawnPoints"]![0]!["cell"] = Pair(10, 7);
            layout["spawnPoints"]![0]!["spreadMm"] = 0;
            layout["slots"]![0]!["posMm"] = Pair(21_000, 15_000);
            layout["slots"]![1]!["posMm"] = Pair(21_000, 15_000);
            layout["rallyPoints"]![0]!["cell"] = Pair(10, 7);
            layout["rallyPoints"]![1]!["cell"] = Pair(11, 8);
            layout["rallyPoints"]![2]!["cell"] = Pair(17, 7);

            foreach (JsonNode? wave in root["waves"]!.AsArray())
            {
                wave!["sequence"] = sequence;
                wave["spawnIntervalMs"] = 50;
                wave["spawnGroups"] = new JsonArray(new JsonObject { ["spawnPointId"] = "monster_gate", ["count"] = sequence.Length });
            }

            // Fixed target for armor, slow and upgrade arithmetic in the isolated arena.
            root["enemies"]![2]!["hp"] = 50;
            setup?.Invoke(root);
            return CombatConfig.Parse(root.ToJsonString());
        }

        internal static JsonArray Pair(int x, int y) => new JsonArray(JsonValue.Create(x), JsonValue.Create(y));

        internal static CombatWaveResult Finish(CombatState state, int maxTicks = 15_000)
        {
            while (!state.IsFinished && state.TickCount < maxTicks)
            {
                state.Tick();
            }

            Assert.That(state.IsFinished, Is.True, $"Wave did not terminate in {maxTicks} ticks.");
            return state.GetResult();
        }

        internal static void Until(CombatState state, Func<bool> condition, int maxTicks = 5_000)
        {
            while (!condition() && !state.IsFinished && state.TickCount < maxTicks)
            {
                state.Tick();
            }

            Assert.That(condition(), Is.True, $"Condition was not reached at tick {state.TickCount}.");
        }
    }
}
