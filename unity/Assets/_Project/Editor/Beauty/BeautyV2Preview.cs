using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.EditorTools.Art;
using DaoTriThuc.Presentation.Fx;
using UnityEditor;
using UnityEngine;

namespace DaoTriThuc.EditorTools.Beauty
{
    public static partial class BeautySceneBuilder
    {
        private static void BuildV2Preview(Transform shot, BeautyLayout layout, MeshCollider terrain, FxCatalog fx)
        {
            var cameraPosition = new Vector3(24f, 29f, -21f);
            AddCamera(shot, cameraPosition, Quaternion.LookRotation(new Vector3(21f, 0f, 5f) - cameraPosition), 27f);
            var overviewPosition = new Vector3(33f, 57f, -37f);
            var overview = AddCamera(shot, overviewPosition,
                Quaternion.LookRotation(new Vector3(23f, 0f, -3f) - overviewPosition), 46f);
            overview.name = "Overview Camera";
            overview.tag = "Untagged";
            overview.enabled = false;

            var effects = Child(shot, "Effects");
            var skirmish = Child(shot, "Squads");
            var targets = new List<Transform>();
            AddSquad("West Squad", new Vector3(12.2f, 0f, 3.2f), Vector3.right);
            AddSquad("East Squad", new Vector3(25f, 0f, 10.8f), Vector3.left);

            var siege = Child(shot, "Siege");
            var housePosition = new Vector3(32f, 0f, 6.6f);
            var house = Spawn(siege, "Buildings/Bld_House", housePosition);
            var half = BoundsOf(house).extents;
            // At crack height the wall is inside the roof overhang.
            var wallContact = housePosition + new Vector3(0.33f, 0f, -0.68f);
            Spawn(siege, "Props/Ruin_Overlay_Debris",
                housePosition + new Vector3(half.x * 0.65f, 0f, -half.z * 0.95f), 20f);
            Spawn(siege, "Props/Ruin_Overlay_Crack", wallContact + new Vector3(0f, half.y * 0.76f, -0.01f), 180f);
            Spawn(siege, "Props/Ruin_Overlay_Smoke", housePosition + new Vector3(half.x * 0.3f, half.y * 1.56f, 0f));
            var breakerPosition = wallContact + new Vector3(0.6f, 0f, -1.25f);
            var breaker = Spawn(siege, "Characters/Monster_Breaker", breakerPosition, Yaw(wallContact - breakerPosition));
            Pose(breaker, ArtImportRules.BreakerAttack, 0f);
            targets.Add(breaker.transform);
            AddFx(effects, fx, "FX-EXPLODE", wallContact + Vector3.up * 0.7f, 0.42f);

            var wall = Child(shot, "South Wall");
            var ruins = Spawn(wall, "Environment/Env_Wall_Ruined", V2BreachCenter);
            ruins.transform.localScale = new Vector3(V2BreachWidth / BoundsOf(ruins).size.x, 1f, 1.12f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ruins.transform);
            var intruder = Spawn(wall, "Characters/Monster_Normal", V2BreachCenter + new Vector3(0f, 0.32f, 0.22f));
            Pose(intruder, "A_Monster_Walk", 0.35f);
            targets.Add(intruder.transform);

            AddLanding(Child(shot, "Shore"), terrain, targets);
            var positions = Child(shot, "Slots");
            string[] turrets = { "Bolt_Lv1", "Cannon_Lv2", "Frost_Lv3", "Bolt_Lv3", "Cannon_Lv1" };
            if (layout.Slots.Length != turrets.Length)
                throw new InvalidOperationException("Beauty V2 requires the five standard slots.");
            for (int i = 0; i < turrets.Length; i++)
            {
                var position = layout.Slots[i].Position;
                var pedestal = Spawn(positions, "Environment/Env_Pedestal", position);
                var feet = new Vector3(position.x, BoundsOf(pedestal).max.y, position.z);
                var target = targets.OrderBy(monster => FlatDistanceSquared(monster.position, feet)).First();
                var turret = Spawn(pedestal.transform, "Turrets/Turret_" + turrets[i], feet);
                var yaw = turret.GetComponentsInChildren<Transform>(true).Single(node => node.name == "turret_yaw");
                yaw.rotation = Quaternion.Euler(0f, Yaw(target.position - feet), 0f) * yaw.rotation;
                PrefabUtility.RecordPrefabInstancePropertyModifications(yaw);
            }

            var settlement = Child(shot, "Settlement");
            Spawn(settlement, "Buildings/Bld_TownHall_L4", new Vector3(44f, 0f, 22f));
            Spawn(settlement, "Buildings/Bld_Barracks_L3", new Vector3(6f, 0f, 19f), 180f);
            Spawn(settlement, "Buildings/Bld_Workshop_L3", new Vector3(29f, 0f, 25f), 180f);

            void AddSquad(string name, Vector3 contact, Vector3 forward)
            {
                var squad = Child(skirmish, name);
                var side = Vector3.Cross(Vector3.up, forward);
                for (int i = -1; i <= 1; i += 2)
                {
                    var center = contact + side * (0.87f * i);
                    var guard = Spawn(squad, "Characters/Robot_Guard", center - forward * 0.75f, Yaw(forward));
                    Pose(guard, i < 0 ? ArtImportRules.GuardAttack : "A_Robot_Block", i < 0 ? 0f : 0.5f);
                    var archer = Spawn(squad, "Characters/Robot_Archer_Lv1", center - forward * 2.65f, Yaw(forward));
                    Pose(archer, ArtImportRules.RobotAttack, 0f);
                    var monster = Spawn(squad, "Characters/Monster_Normal", center + forward * 0.85f, Yaw(-forward));
                    Pose(monster, i < 0 ? "A_Monster_Hit" : "A_Monster_Walk", 0.43f);
                    targets.Add(monster.transform);
                }
                var bolt = contact - forward * 1.55f + side * 0.87f + Vector3.up * 1.15f;
                Spawn(squad, "Projectiles/Proj_Arrow", bolt, Yaw(forward));
                AddFx(effects, fx, "FX-HIT-ARROW", contact + forward * 0.55f + side * 0.87f + Vector3.up, 0.5f);
            }
        }

        internal static float FlatDistanceSquared(Vector3 a, Vector3 b) =>
            (a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z);

        private static void AddLanding(Transform shore, MeshCollider terrain, List<Transform> targets)
        {
            var beach = FindV2Landing(terrain, V2BreachCenter.x);
            var boat = Spawn(shore, "Props/Prop_LandingBoat", new Vector3(beach.x, SeaLevel, 0f));
            var ramp = boat.GetComponentsInChildren<Transform>(true).Single(node => node.name == "ramp");
            // Match the extended toe to the beach by pitching about the authored hinge.
            var hinge = ramp.position;
            var mesh = ramp.GetComponent<MeshFilter>().sharedMesh;
            var toeLocal = mesh.vertices.OrderByDescending(point => ramp.TransformPoint(point).z).First();
            var offset = ramp.TransformPoint(toeLocal) - hinge;
            var toe = new Vector2(offset.z, offset.y);
            float slope = Mathf.Asin((beach.y - hinge.y) / toe.magnitude);
            float pitch = Mathf.Atan2(toe.y, toe.x) - slope;
            ramp.rotation = Quaternion.AngleAxis(pitch * Mathf.Rad2Deg, boat.transform.right) * ramp.rotation;
            boat.transform.position = new Vector3(beach.x, SeaLevel, beach.z - ramp.TransformPoint(toeLocal).z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(boat.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ramp);

            var deck = ramp.gameObject.AddComponent<MeshCollider>();
            try
            {
                deck.sharedMesh = mesh;
                Physics.SyncTransforms();
                AddRaider(deck, -1.15f, -0.24f, 0.18f);
                AddRaider(deck, -0.48f, 0.24f, 0.46f);
                AddRaider(terrain, 0.53f, -0.24f, 0.74f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(deck);
            }

            void AddRaider(MeshCollider surface, float distance, float side, float phase)
            {
                var above = new Vector3(beach.x + side, 10f, beach.z + distance);
                // Probe adjacent treads when the authored planks leave a gap under the first ray.
                for (int sample = 0; sample <= 12; sample++)
                {
                    var ray = new Ray(above + Vector3.forward * (0.02f * sample), Vector3.down);
                    if (!surface.Raycast(ray, out var footing, 20f))
                        continue;
                    var raider = Spawn(shore, "Characters/Monster_Normal", footing.point);
                    Pose(raider, "A_Monster_Walk", phase);
                    targets.Add(raider.transform);
                    return;
                }
                throw new InvalidOperationException($"Beauty V2 raider needs footing near {above}.");
            }
        }

        private static Vector3 FindV2Landing(MeshCollider terrain, float x)
        {
            const float drySandHeight = SeaLevel + 0.08f;
            const float increment = 0.05f;
            for (float z = terrain.bounds.min.z; z < V2BreachCenter.z; z += increment)
            {
                if (terrain.Raycast(new Ray(new Vector3(x, 10f, z), Vector3.down), out var hit, 20f)
                    && hit.point.y >= drySandHeight)
                    return hit.point;
            }
            throw new InvalidOperationException("Beauty V2 requires a shoreline south of the breached wall.");
        }
    }
}
