"""Mesh statistics, P-34 rev 2 budget validation, and Unity FBX export helpers."""

from __future__ import annotations

from pathlib import Path
from typing import Optional

import bpy
from mathutils import Vector


# Budgets from DECISIONS P-34 rev 2 (09/12/2026)
BUDGETS: dict[str, dict[str, int]] = {
    "building": {"min_tris": 3000, "max_tris": 12000, "max_mats": 2},
    "house": {"min_tris": 3000, "max_tris": 6000, "max_mats": 1},
    "town_hall": {"min_tris": 3000, "max_tris": 18000, "max_mats": 2},
    "character": {"min_tris": 0, "max_tris": 12000, "max_mats": 2},
    "robot": {"min_tris": 6000, "max_tris": 12000, "max_mats": 2},
    "monster": {"min_tris": 4000, "max_tris": 8000, "max_mats": 2},
    "tree": {"min_tris": 1000, "max_tris": 4000, "max_mats": 2},
    "prop": {"min_tris": 200, "max_tris": 2000, "max_mats": 2},
    "island": {"min_tris": 30000, "max_tris": 80000, "max_mats": 2},
    "island_mini": {"min_tris": 2000, "max_tris": 5000, "max_mats": 2},
}


def stats(obj: bpy.types.Object) -> dict:
    """Return evaluated triangle count, vertex count, materials, and world bounds."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    eval_obj = obj.evaluated_get(depsgraph)
    eval_mesh = eval_obj.to_mesh()
    eval_mesh.calc_loop_triangles()

    tris = len(eval_mesh.loop_triangles)
    verts = len(eval_mesh.vertices)
    faces = len(eval_mesh.polygons)
    mat_names = [m.name for m in eval_mesh.materials if m is not None]

    world_pts = [eval_obj.matrix_world @ v.co for v in eval_mesh.vertices]
    if world_pts:
        min_v = Vector((min(p.x for p in world_pts), min(p.y for p in world_pts), min(p.z for p in world_pts)))
        max_v = Vector((max(p.x for p in world_pts), max(p.y for p in world_pts), max(p.z for p in world_pts)))
        dims = max_v - min_v
    else:
        min_v = Vector((0.0, 0.0, 0.0))
        max_v = Vector((0.0, 0.0, 0.0))
        dims = Vector((0.0, 0.0, 0.0))

    eval_obj.to_mesh_clear()

    return {
        "name": obj.name,
        "tris": tris,
        "verts": verts,
        "faces": faces,
        "materials": len(mat_names),
        "material_names": mat_names,
        "dims": (round(dims.x, 4), round(dims.y, 4), round(dims.z, 4)),
        "bounds_min": (round(min_v.x, 4), round(min_v.y, 4), round(min_v.z, 4)),
        "bounds_max": (round(max_v.x, 4), round(max_v.y, 4), round(max_v.z, 4)),
    }


def check_budget(
    obj: bpy.types.Object,
    kind: str,
    enforce_min: bool = False,
) -> dict:
    """Validate mesh stats against P-34 rev 2 budget; raise ValueError on violation."""
    if kind not in BUDGETS:
        raise KeyError(f"Unknown budget kind '{kind}'. Known: {sorted(BUDGETS.keys())}")

    info = stats(obj)
    b = BUDGETS[kind]
    errors: list[str] = []

    if info["tris"] > b["max_tris"]:
        errors.append(f"tris={info['tris']} exceeds max_tris={b['max_tris']} for kind '{kind}'")
    if enforce_min and info["tris"] < b["min_tris"]:
        errors.append(f"tris={info['tris']} below min_tris={b['min_tris']} for kind '{kind}'")
    if info["materials"] > b["max_mats"]:
        errors.append(f"materials={info['materials']} exceeds max_mats={b['max_mats']} for kind '{kind}'")

    if errors:
        raise ValueError("Budget check failed: " + "; ".join(errors))
    return info


def export_fbx(
    obj: bpy.types.Object | list[bpy.types.Object],
    path: Path | str,
    kind: str = "static",
    budget_kind: Optional[str] = None,
) -> dict:
    """Export one or multiple objects (e.g. _LOD0 + _LOD1) to Unity FBX following BLENDER_PIPELINE §5."""
    out_path = Path(path)
    out_path.parent.mkdir(parents=True, exist_ok=True)

    objs = obj if isinstance(obj, (list, tuple)) else [obj]
    primary = objs[0]
    info = check_budget(primary, budget_kind) if budget_kind else stats(primary)

    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = primary

    is_static = kind == "static"
    bpy.ops.export_scene.fbx(
        filepath=str(out_path.resolve()),
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        use_space_transform=True,
        bake_space_transform=is_static,
        object_types={"MESH"} if is_static else {"MESH", "ARMATURE"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=False,
        axis_forward="-Z",
        axis_up="Y",
        add_leaf_bones=False,
        use_armature_deform_only=True,
        bake_anim=not is_static,
        bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=not is_static,
        path_mode="AUTO",
        embed_textures=False,
    )

    dx, dy, dz = info["dims"]
    names = ",".join(o.name for o in objs)
    print(
        f"OK {out_path} objs=[{names}] tris={info['tris']} verts={info['verts']} "
        f"mats={info['materials']} dims={dx:.3f},{dy:.3f},{dz:.3f}"
    )
    return info
