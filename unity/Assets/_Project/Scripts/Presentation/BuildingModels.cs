using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DaoTriThuc.Presentation
{
    public static class BuildingModels
    {
        public static IReadOnlyList<string> PortraitTypes { get; } = System.Array.AsReadOnly(new[]
        {
            "library", "forge", "windmill", "fountain", "dock_grand",
            "statue", "torch", "fence_long", "cart", "class_flag"
        });

        public static string Name(string type, int level) => type switch
        {
            "town_hall" => $"PF_Bld_TownHall_L{level}",
            "workshop" => $"PF_Bld_Workshop_L{level}",
            "barracks" => $"PF_Bld_Barracks_L{level}",
            "storage" => $"PF_Bld_Storage_L{level}",
            "dock" => "PF_Bld_Dock",
            "watchtower" => "PF_Bld_Watchtower",
            "house" => "PF_Bld_House",
            "crystal" => "PF_Bld_Crystal",
            "tree" => "PF_Bld_Tree",
            "crate" => "PF_Bld_Crate",
            "library" => $"PF_Bld_Library_Lv{level}",
            "forge" => $"PF_Bld_Forge_Lv{level}",
            "windmill" => "PF_Bld_Windmill",
            "fountain" => "PF_Bld_Fountain",
            "dock_grand" => "PF_Bld_DockGrand",
            "statue" => "PF_Prop_StudentStatue",
            "torch" => "PF_Prop_Torch",
            "fence_long" => "PF_Prop_FenceLong",
            "cart" => "PF_Prop_Cart",
            "class_flag" => "PF_Prop_ClassFlag",
            _ => null
        };

        public static bool IsBuildingProp(string name) =>
            name.StartsWith("PF_Prop_") && PortraitTypes.Any(type => Name(type, 1) == name);

        public static string Folder(string name) => name.StartsWith("PF_Prop_") ? "Props" : "Buildings";

        public static GameObject Spawn(IEnumerable<GameObject> assets, string name, Vector3 point,
            Transform parent, float yaw = 0)
        {
            var prefab = assets?.FirstOrDefault(asset => asset && asset.name == name);
            var rotation = Quaternion.Euler(0, yaw, 0);
            if (prefab) return Object.Instantiate(prefab, point, rotation, parent);

            Debug.LogWarning($"Missing building prefab: {name ?? "unknown type"}");
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Missing building";
            marker.transform.SetParent(parent, false);
            marker.transform.SetPositionAndRotation(point + Vector3.up * .5f, rotation);
            return marker;
        }
    }
}
