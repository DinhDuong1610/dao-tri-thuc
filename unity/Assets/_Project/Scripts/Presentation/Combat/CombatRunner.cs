using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using Newtonsoft.Json.Linq;

namespace DaoTriThuc.Presentation.Combat
{
    public sealed class CombatRunner
    {
        private readonly Dictionary<int, PositionMm> previous = new();
        private double elapsedMs;
        public CombatState State { get; }
        public bool DoubleSpeed { get; set; }
        public float Alpha => State.IsFinished ? 1f : (float)(elapsedMs / State.Config.TickMs);
        public CombatRunner(CombatState state) => State = state;
        public PositionMm Previous(CombatUnit unit) =>
            previous.TryGetValue(unit.EntityId, out var point) ? point : unit.Position;

        public void Advance(double seconds, Action<CombatState> afterTick = null)
        {
            elapsedMs += seconds * (DoubleSpeed ? 2000 : 1000);
            while (!State.IsFinished && elapsedMs + 1e-8 >= State.Config.TickMs)
            {
                previous.Clear();
                foreach (var enemy in State.Enemies)
                    previous.Add(enemy.EntityId, enemy.Position);
                foreach (var squad in State.Squads)
                    foreach (var robot in squad.Robots)
                        previous.Add(robot.EntityId, robot.Position);
                elapsedMs -= State.Config.TickMs;
                State.Tick();
                afterTick?.Invoke(State);
            }
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public static class CombatReplay
    {
        public static CombatState Create(CombatConfig config, string vectors, int index,
            out string expected, out long ticks)
        {
            var cases = JObject.Parse(vectors)["cases"];
            var item = cases.Single(x => (string)x["id"] == (index == 2 ? "mixed-deployment" : "towers-only"));
            var wave = item["waves"][0];
            if (index != 3 && (int)wave["index"] != index)
                throw new FormatException("Unexpected combat vector wave.");
            var commands = new List<DeployCommand>();
            foreach (var cmd in wave["commands"])
            {
                int slot = (int?)cmd["slotId"] ?? 0;
                int squad = (int?)cmd["squadId"] ?? 0;
                int rally = (int?)cmd["rallyPointId"] ?? 0;
                commands.Add((string)cmd["type"] switch
                {
                    "placeTower" => new DeployCommand.PlaceTower(index, slot, (string)cmd["towerId"]),
                    "upgradeTower" => new DeployCommand.UpgradeTower(index, slot),
                    "buySquad" => new DeployCommand.BuySquad(index, squad, (string)cmd["squadTypeId"], rally),
                    "setRallyPoint" => new DeployCommand.SetRallyPoint(index, squad, rally),
                    _ => throw new FormatException(cmd.ToString())
                });
            }
            int balance = (int)wave["reinforcement"];
            expected = (string)item["expected"][0]["simHash"];
            ticks = (long)item["expected"][0]["ticks"];
            var options = new CombatAttemptOptions(balance, (int?)item["workshopPct"] ?? 0);
            // No third wave in sim-v2. Extend towers-only in an independent arena; its
            // reference result comes from the headless sim so it follows combat.json.
            if (index == 3)
            {
                commands.Add(new DeployCommand.BuySquad(3, 1, "guard_squad", 1));
                commands.Add(new DeployCommand.BuySquad(3, 2, "archer_squad", 3));
                commands.Add(new DeployCommand.BuySquad(3, 3, "cannon_squad", 2));
                options = new CombatAttemptOptions(balance + 13, (int?)item["workshopPct"] ?? 0);
                var reference = new CombatState(config, config.StandardLayout, (uint)item["seed"], commands, index, options);
                while (!reference.IsFinished) reference.Tick();
                expected = reference.GetResult().SimHash;
                ticks = reference.TickCount;
            }
            return new CombatState(config, config.StandardLayout, (uint)item["seed"], commands, index, options);
        }
    }
#endif
}
