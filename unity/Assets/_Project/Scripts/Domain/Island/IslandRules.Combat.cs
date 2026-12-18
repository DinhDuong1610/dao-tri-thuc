using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;

namespace DaoTriThuc.Domain.Island
{
    public sealed record IslandBattle(CombatLayout Layout, CombatAttemptOptions Options);

    public sealed partial class IslandRules
    {
        public IReadOnlyList<StructurePlacement> ToStructures(IslandState state) =>
            Array.AsReadOnly(state.Buildings.Where(item => !item.Stored)
                .Select(item => Footprint(item).WithRepairStatus(_combat, item.Status)).ToArray());

        public IslandBattle ToBattle(IslandState state, bool contest = false)
        {
            if (contest)
            {
                return new IslandBattle(_combat.StandardLayout, new CombatAttemptOptions(IsContest: true));
            }

            var structures = ToStructures(state);
            var hall = structures.Single(item => item.Type == "town_hall");
            var layout = _combat.StandardLayout.WithIslandStructures(structures.Where(item => item != hall));
            int bonus = structures.Where(item => !item.RuinedAtAttemptStart)
                .Sum(item => Catalog[item.Type].DamagePctPerLevel * item.Level);
            return new IslandBattle(layout, new CombatAttemptOptions(WorkshopPct: bonus, StartingTownHallHp: hall.StartingHp));
        }

        /// <summary>Use the attempt-start island and the lowest HP across waves, including the hall under its building ID.</summary>
        public IslandState PreviewDamage(IslandState state, IReadOnlyDictionary<string, int> lowestHp,
            bool contest = false, bool waveStarted = true, bool expired = false)
        {
            if (contest || !waveStarted || expired)
            {
                return state;
            }

            // Allocate once for the whole attempt. Repairing one building must not reprice the others.
            var placements = ToStructures(state);
            // A ruined structure's temporary 25% starting HP does not repair it.
            var effectiveHp = placements.ToDictionary(item => item.Id,
                item => item.RuinedAtAttemptStart ? 0 : lowestHp[item.Id], StringComparer.Ordinal);
            var repairs = CombatRepair.RepairCost(_combat, placements, effectiveHp)
                .ToDictionary(item => item.StructureId, StringComparer.Ordinal);
            return new IslandState(state.Version, state.Buildings.Select(item =>
            {
                if (item.Stored)
                {
                    return item;
                }

                StructureRepair repair = repairs[item.Id];
                return item with { Status = repair.Status, RepairCost = repair.Cost };
            }));
        }
    }
}
