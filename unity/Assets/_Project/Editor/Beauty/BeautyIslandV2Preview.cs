using UnityEngine;

namespace DaoTriThuc.EditorTools.Beauty
{
    public static partial class BeautySceneBuilder
    {
        internal const string IslandV2CloseShot = "island-v2-close";
        internal const string IslandV2CloseCamera = "Close Camera";
        internal const float DockGrandBankClearance = 0.23f;
        // Dry contact at the inboard end of the dock, in unscaled FBX space.
        internal static readonly Vector3 DockGrandLanding = new Vector3(0f, 0.18f, 0.70f);

        private static void BuildIslandV2Preview(Transform shot, BeautyLayout layout, MeshCollider terrain, Vector3 gate)
        {
            var cameraPosition = new Vector3(16f, 53f, -43f);
            AddCamera(shot, cameraPosition, Quaternion.LookRotation(new Vector3(22f, 0f, 0f) - cameraPosition), 43f);
            var closePosition = new Vector3(20f, 49f, -10f);
            var close = AddCamera(shot, closePosition,
                Quaternion.LookRotation(new Vector3(21f, 0f, 12f) - closePosition), 30f);
            close.name = IslandV2CloseCamera;
            close.tag = "Untagged";
            close.enabled = false;

            var buildings = Child(shot, "Buildings");
            PlaceExisting(buildings, "town_hall", "TownHall_L4", 21, 10, 0);
            for (int level = 1; level <= 3; level++)
            {
                Place($"Library_Lv{level}", 2 * (level - 1), 9);
                Place($"Forge_Lv{level}", 9 + 2 * (level - 1), 2);
            }
            Place("Fountain", 16, 2);
            Place("Windmill", 18, 2);

            // Align the inboard step with dry sand, using the same shore probe as the G1 dock.
            var dockCell = layout.Reserve("DockGrand", 9, 0, 3, 2, edgeOnly: true);
            var dock = Spawn(buildings, "Buildings/Bld_DockGrand", dockCell);
            dock.transform.position = DockLanding(dockCell, terrain,
                dock.transform.TransformVector(DockGrandLanding), DockGrandBankClearance);
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(dock.transform);

            var props = Child(shot, "Plaza Props");
            for (int column = 12; column <= 14; column++)
                Decorate("FenceLong", column, 1);
            Decorate("FenceLong", 8, 2, 90);
            Decorate("FenceLong", 15, 3, 90);
            Decorate("ClassFlag", 20, 11, 180);
            Decorate("StudentStatue", 5, 8);
            Decorate("Torch", 6, 1);
            Decorate("Torch", 9, 4);
            Decorate("Torch", 13, 4);
            Decorate("Cart", 15, 2, 90);

            var settlement = Child(shot, "Settlement");
            PlaceExisting(settlement, "house", "House", 1, 8);
            PlaceExisting(settlement, "house", "House", 12, 7);
            PlaceExisting(settlement, "house", "House", 19, 10);
            PlaceExisting(settlement, "house", "House", 21, 3);
            PlaceExisting(settlement, "tree", "Tree", 0, 12);
            PlaceExisting(settlement, "tree", "Tree", 6, 12);
            PlaceExisting(settlement, "tree", "Tree", 12, 6);
            PlaceExisting(settlement, "tree", "Tree", 21, 2);

            var monsters = Child(shot, "Gate Monsters");
            AddMonster("Boss", "A_Monster_Idle", gate + new Vector3(3.8f, 0f, 3.8f), 0.12f);
            AddMonster("Flyer", "A_Flyer_Idle_Fly", gate + new Vector3(5.5f, 0f, -2.8f), 0.25f);

            void Place(string name, int column, int row) =>
                Spawn(buildings, $"Buildings/Bld_{name}", layout.Reserve(name, column, row, 2, 2));

            void PlaceExisting(Transform parent, string type, string name, int column, int row, int yaw = 180) =>
                Spawn(parent, $"Buildings/Bld_{name}", layout.Reserve(type, column, row, yaw), yaw);

            void Decorate(string name, int column, int row, int yaw = 0) =>
                Spawn(props, $"Props/Prop_{name}", layout.Reserve(name, column, row, 1, 1), yaw);

            void AddMonster(string name, string clip, Vector3 position, float phase)
            {
                var forward = cameraPosition - position;
                var actor = Spawn(monsters, $"Characters/Monster_{name}", position, Yaw(forward));
                Pose(actor, clip, phase, playInGame: true);
            }
        }
    }
}
