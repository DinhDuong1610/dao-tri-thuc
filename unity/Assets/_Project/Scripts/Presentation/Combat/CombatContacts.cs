using System;
using System.Collections;
using System.Reflection;
using DaoTriThuc.Domain.Combat.Core;

namespace DaoTriThuc.Presentation.Combat
{
    // T-205b exposes no attack events. Read completed turns on Mono only.
    // No target selection, damage calculation or writes back into the simulation.
    public static class CombatContacts
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo Hits = typeof(CombatState).GetField("_defenderHits", Hidden);
        private static readonly FieldInfo Turns = typeof(CombatState).GetField("_robotTurns", Hidden);
        private static readonly PropertyInfo TowerReady = typeof(CombatTower).GetProperty("ReadyAtTick", Hidden);
        private static readonly PropertyInfo UnitReady = typeof(CombatUnit).GetProperty("ReadyAtTick", Hidden);
        private static PropertyInfo Member(FieldInfo field, string name) =>
            field.FieldType.GetGenericArguments()[0].GetProperty(name, Hidden);
        private static readonly PropertyInfo Attack = Member(Hits, "Attack");
        private static readonly PropertyInfo Enemy = Member(Hits, "Target");
        private static readonly PropertyInfo Robot = Member(Turns, "Robot");
        private static readonly PropertyInfo Aim = Member(Turns, "Target");

        public static bool Fired(CombatUnit unit, int cooldown, CombatState state) =>
            (long)UnitReady.GetValue(unit) == state.TickCount - 1 + cooldown / state.Config.TickMs;

        public static void Read(CombatState state, Action<int, CombatEnemy> fire)
        {
            var hits = (IList)Hits.GetValue(state);
            int cursor = 0;
            foreach (var tower in state.Towers)
            {
                var attack = tower.Type.Attack;
                if ((long)TowerReady.GetValue(tower) != state.TickCount - 1 + attack.CooldownMs / state.Config.TickMs)
                    continue;
                // The primary hit precedes splash hits. Skip secondary targets from
                // a preceding cannon when the next tower uses a different attack.
                while (cursor < hits.Count && !ReferenceEquals(Attack.GetValue(hits[cursor]), attack))
                    cursor++;
                if (cursor < hits.Count)
                    fire(tower.EntityId, (CombatEnemy)Enemy.GetValue(hits[cursor++]));
            }

            foreach (var turn in (IList)Turns.GetValue(state))
            {
                if (Aim.GetValue(turn) is CombatEnemy target)
                {
                    var robot = (CombatRobot)Robot.GetValue(turn);
                    var attack = (AttackConfig)TurnAttack.GetValue(turn);
                    if (Fired(robot, attack.CooldownMs, state))
                        fire(robot.EntityId, target);
                }
            }
        }

        private static readonly PropertyInfo TurnAttack = Member(Turns, "Attack");
    }
}
