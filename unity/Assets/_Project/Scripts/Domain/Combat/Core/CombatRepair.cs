using System;
using System.Collections.Generic;
using System.Linq;

namespace DaoTriThuc.Domain.Combat.Core
{
    public enum StructureRepairStatus
    {
        Intact,
        Damaged,
        Ruined
    }

    public sealed record StructureRepair(string StructureId, StructureRepairStatus Status, int Cost);

    public static class CombatRepair
    {
        /// <summary>Computes the final status and allocated material cost of each persistent building.</summary>
        public static IReadOnlyList<StructureRepair> RepairCost(CombatConfig config, IEnumerable<StructurePlacement> structures,
            IReadOnlyDictionary<string, int> lowestHp)
        {
            var definitions = config.Structures.ToDictionary(item => item.Id, StringComparer.Ordinal);
            var entries = new List<StructureRepair>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (StructurePlacement structure in structures.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                if (structure.Type == "wall" || structure.Type == "gate")
                {
                    continue;
                }

                if (!ids.Add(structure.Id) || !definitions.TryGetValue(structure.Type, out StructureConfig? definition) ||
                    !lowestHp.TryGetValue(structure.Id, out int hp))
                {
                    throw new ArgumentException($"Invalid or missing repair input for structure '{structure.Id}'.", nameof(structures));
                }

                int maxHp = definition.GetHp(structure.Level);
                if (hp < 0 || hp > maxHp || structure.PaidValue is < 0)
                {
                    throw new ArgumentException($"Invalid HP or paid value for structure '{structure.Id}'.", nameof(structures));
                }

                StructureRepairStatus status = hp == 0 ? StructureRepairStatus.Ruined
                    : hp <= maxHp / 2 ? StructureRepairStatus.Damaged : StructureRepairStatus.Intact;
                int percent = status == StructureRepairStatus.Ruined ? config.Repair.RuinedPct : config.Repair.DamagedPct;
                int value = structure.PaidValue ?? config.Repair.BaseValue[structure.Type];
                int cost = status == StructureRepairStatus.Intact ? 0 : (int)Math.Max(1, ((long)value * percent + 99) / 100);
                entries.Add(new StructureRepair(structure.Id, status, cost));
            }

            ApplyCap(entries, config.Repair.MaxPerAttempt);
            return entries.AsReadOnly();
        }

        private static void ApplyCap(List<StructureRepair> entries, int cap)
        {
            long total = entries.Sum(entry => (long)entry.Cost);
            if (total <= cap)
            {
                return;
            }

            int[] affected = Enumerable.Range(0, entries.Count).Where(index => entries[index].Cost > 0).ToArray();
            // Keep a floor of one whenever the cap can cover every affected building.
            int minimum = affected.Length <= cap ? 1 : 0;
            var amounts = new int[entries.Count];
            var deficits = new long[entries.Count];
            long assigned = 0;
            foreach (int index in affected)
            {
                long numerator = (long)entries[index].Cost * cap;
                amounts[index] = Math.Max(minimum, (int)(numerator / total));
                deficits[index] = numerator - amounts[index] * total;
                assigned += amounts[index];
            }

            // Largest remainders receive leftover units. Reverse the tie order when taking a unit away.
            while (assigned < cap)
            {
                int index = affected.OrderByDescending(item => deficits[item]).ThenBy(item => item).First();
                amounts[index]++;
                deficits[index] -= total;
                assigned++;
            }

            while (assigned > cap)
            {
                int index = affected.Where(item => amounts[item] > minimum)
                    .OrderBy(item => deficits[item]).ThenByDescending(item => item).First();
                amounts[index]--;
                deficits[index] += total;
                assigned--;
            }

            foreach (int index in affected)
            {
                entries[index] = entries[index] with { Cost = amounts[index] };
            }
        }
    }
}
