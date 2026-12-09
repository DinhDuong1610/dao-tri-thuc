"""Assemble complete Standard Island preview scene, run automated overlap/coord checks, and render T-121 images.

Reads all grid, starting building, path, and pedestal coordinates from:
    - content/config/island.json
    - content/config/combat.json (layouts[id="standard"])

Builds:
    - SM_Env_IslandBase (at origin 0, 0, 0)
    - SM_Env_Path_Standard (at origin 0, 0, 0)
    - 5x SM_Env_Pedestal (at combat.json slots[].posMm)
    - SM_Env_Gate (at path start (0, 5.0, 0), rot_z = +90 deg facing +X into island)
    - SM_Bld_House (imported from Art/Models/Buildings/SM_Bld_House.fbx on a free cell for scale check)
    - Placeholder grey boxes for starting buildings (town_hall, barracks, storage) for overlap check
    - Translucent 16x10 grid overlay (for top view verification)
    - Flat turquoise sea plane (#4FD6D2) at Z = -3.0 m (preview only, not exported)

Usage (headless):
    blender --background --factory-startup --python tools/blender/models/environment/assemble_island.py -- \
        --preview-dir docs/ai/reports/T-121
"""

from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path
from typing import Optional

import bpy
import bmesh
from mathutils import Euler, Vector

SCRIPT_DIR = Path(__file__).resolve().parent
TOOLS_BLENDER_DIR = SCRIPT_DIR.parents[1]
REPO_ROOT = TOOLS_BLENDER_DIR.parents[1]
if str(TOOLS_BLENDER_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_BLENDER_DIR))
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

from config_loader import load_combat_layout, load_island_config
from gate import build_gate
from island_base import SEA_LEVEL_Z, build_island_base
from lib import (
    clear_scene,
    ensure_collection,
    get_or_create_palette_material,
    make_box,
    stats,
)
from path_standard import build_path_standard
from pedestal import build_pedestal
from preview.preview import _aim_camera, _hex_to_linear, setup_preview_environment

DEFAULT_PREVIEW_DIR = REPO_ROOT / "docs" / "ai" / "reports" / "T-121"
HOUSE_FBX = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "Models" / "Buildings" / "SM_Bld_House.fbx"

# Reference heights from ART_BIBLE §8 for placeholder boxes
PLACEHOLDER_HEIGHTS = {
    "town_hall": 4.8,
    "barracks": 3.6,
    "storage": 2.8,
}


def _rects_overlap(a: tuple[float, float, float, float], b: tuple[float, float, float, float], eps: float = 1e-4) -> bool:
    """Return True if open interiors of axis-aligned rectangles a and b intersect."""
    ax0, ay0, ax1, ay1 = a
    bx0, by0, bx1, by1 = b
    return (ax0 < bx1 - eps) and (ax1 > bx0 + eps) and (ay0 < by1 - eps) and (ay1 > by0 + eps)


def run_overlap_and_coord_checks(
    island_cfg: dict,
    combat_cfg: dict,
    gate_obj: bpy.types.Object,
    pedestal_objs: list[bpy.types.Object],
    path_verify: list[dict],
) -> dict:
    """Verify zero overlap with starting buildings and <= 0.2 m coordinate deviation."""
    corridor_half = combat_cfg["corridor_m"] * 0.5
    waypoints = combat_cfg["waypoints_m"]
    starting = island_cfg["starting"]
    slots = combat_cfg["slots"]

    # Build exact axis-aligned rects for every path segment (expand laterally by corridor_half;
    # extend longitudinally at interior corners only, never past start/end waypoints)
    path_rects: list[tuple[str, tuple[float, float, float, float]]] = []
    n_segs = len(waypoints) - 1
    for i in range(n_segs):
        x0, y0 = waypoints[i]
        x1, y1 = waypoints[i + 1]
        is_horiz = abs(x1 - x0) >= abs(y1 - y0)
        pad_start = corridor_half if i > 0 else 0.0
        pad_end = corridor_half if i < n_segs - 1 else 0.0
        if is_horiz:
            min_x, max_x = (x0 - pad_start, x1 + pad_end) if x1 >= x0 else (x1 - pad_end, x0 + pad_start)
            r = (min_x, min(y0, y1) - corridor_half, max_x, max(y0, y1) + corridor_half)
        else:
            min_y, max_y = (y0 - pad_start, y1 + pad_end) if y1 >= y0 else (y1 - pad_end, y0 + pad_start)
            r = (min(x0, x1) - corridor_half, min_y, max(x0, x1) + corridor_half, max_y)
        path_rects.append((f"path_seg_{i}", r))

    overlaps: list[str] = []
    for b in starting:
        brect = b["rect_m"]
        for seg_name, prect in path_rects:
            if _rects_overlap(brect, prect):
                overlaps.append(f"OVERLAP: {b['type']} {brect} vs {seg_name} {prect}")
        for s in slots:
            sx, sy = s["pos_m"]
            srect = (sx - 1.0, sy - 1.0, sx + 1.0, sy + 1.0)
            if _rects_overlap(brect, srect):
                overlaps.append(f"OVERLAP: {b['type']} {brect} vs slot_{s['id']} {srect}")

    for s in slots:
        sx, sy = s["pos_m"]
        srect = (sx - 1.0, sy - 1.0, sx + 1.0, sy + 1.0)
        for seg_name, prect in path_rects:
            if _rects_overlap(srect, prect):
                overlaps.append(f"OVERLAP: slot_{s['id']} {srect} vs {seg_name} {prect}")

    # Coordinate deviation checks
    coord_rows: list[dict] = []
    for r in path_verify:
        coord_rows.append(r)

    for s, pobj in zip(slots, pedestal_objs):
        ex, ey = s["pos_m"]
        ax, ay = float(pobj.location.x), float(pobj.location.y)
        err = math.hypot(ax - ex, ay - ey)
        coord_rows.append(
            {"kind": f"pedestal_slot_{s['id']}", "expected": (ex, ey), "actual": (ax, ay), "error_m": err}
        )

    gx_exp, gy_exp = waypoints[0]
    gx_act, gy_act = float(gate_obj.location.x), float(gate_obj.location.y)
    g_err = math.hypot(gx_act - gx_exp, gy_act - gy_exp)
    coord_rows.append(
        {"kind": "gate_origin", "expected": (gx_exp, gy_exp), "actual": (gx_act, gy_act), "error_m": g_err}
    )

    max_err = max(r["error_m"] for r in coord_rows)
    passed = (len(overlaps) == 0) and (max_err <= 0.2)

    print("=== AUTOMATED COORD & OVERLAP CHECK ===")
    for row in coord_rows:
        ex, ey = row["expected"]
        ax, ay = row["actual"]
        print(f"  {row['kind']:18s}: expected=({ex:5.2f}, {ey:5.2f}) actual=({ax:5.2f}, {ay:5.2f}) err={row['error_m']:.4f}m")
    if overlaps:
        for msg in overlaps:
            print(f"  [FAIL] {msg}")
    else:
        print("  [PASS] 0 overlaps between starting buildings, path, and 5 pedestals.")
    print(f"  [RESULT] {'PASS' if passed else 'FAIL'} (max_err={max_err:.4f}m <= 0.2000m)")

    return {"passed": passed, "overlaps": overlaps, "coord_rows": coord_rows, "max_err": max_err}


def _make_flat_material(name: str, hex_str: str, alpha: float = 1.0) -> bpy.types.Material:
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    r, g, b = _hex_to_linear(hex_str)
    bsdf.inputs["Base Color"].default_value = (r, g, b, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.78
    if "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = alpha
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def _build_grid_overlay(cols: int, rows: int, cell_m: float, col: bpy.types.Collection) -> bpy.types.Object:
    """Create thin translucent white grid lines (16x10 cells) hovering at Z = 0.06 m for top-view verification."""
    w = cols * cell_m
    d = rows * cell_m
    line_w = 0.065
    z = 0.065
    bm = bmesh.new()

    def add_strip(x0: float, y0: float, x1: float, y1: float) -> None:
        v0 = bm.verts.new((x0, y0, z))
        v1 = bm.verts.new((x1, y0, z))
        v2 = bm.verts.new((x1, y1, z))
        v3 = bm.verts.new((x0, y1, z))
        bm.faces.new((v0, v1, v2, v3))

    for c in range(cols + 1):
        x = c * cell_m
        add_strip(x - line_w * 0.5, 0.0, x + line_w * 0.5, d)
    for r in range(rows + 1):
        y = r * cell_m
        add_strip(0.0, y - line_w * 0.5, w, y + line_w * 0.5)

    mesh = bpy.data.meshes.new("Preview_Grid16x10")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Preview_Grid16x10", mesh)
    col.objects.link(obj)
    mat = _make_flat_material("M_Preview_Grid", "#FFFFFF", alpha=0.55)
    obj.data.materials.append(mat)
    return obj


def _build_placeholders_and_house(island_cfg: dict, col: bpy.types.Collection) -> list[bpy.types.Object]:
    """Place grey footprint placeholder boxes for starting buildings + SM_Bld_House on free cell [10, 1]."""
    objs: list[bpy.types.Object] = []
    grey_mat = _make_flat_material("M_Placeholder_Grey", "#B8C0C8", alpha=1.0)

    for b in island_cfg["starting"]:
        cx, cy = b["center_m"]
        sx, sy = b["size_m"]
        hz = PLACEHOLDER_HEIGHTS.get(b["type"], 3.0)
        box = make_box(
            f"Placeholder_{b['type']}",
            size=(sx - 0.06, sy - 0.06, hz),
            location=(cx, cy, hz * 0.5),
            bevel=0.04,
            segments=1,
            token=None,
            collection=col,
        )
        box.data.materials.clear()
        box.data.materials.append(grey_mat)
        objs.append(box)

    # Import SM_Bld_House if available and place on free cell [10, 1] -> center (21.0, 3.0, 0.0)
    if HOUSE_FBX.exists():
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(HOUSE_FBX.resolve()))
        new_objs = [o for o in bpy.context.scene.objects if o not in before and o.type == "MESH"]
        if new_objs:
            house = new_objs[0]
            house.name = "Preview_SM_Bld_House"
            cell_m = island_cfg["cell_m"]
            house.location = Vector((10.5 * cell_m, 1.5 * cell_m, 0.0))
            house.data.materials.clear()
            house.data.materials.append(get_or_create_palette_material())
            objs.append(house)
    return objs


def assemble_and_render(preview_dir: Optional[Path] = None) -> dict:
    clear_scene()
    island_cfg = load_island_config()
    combat_cfg = load_combat_layout("standard")

    # 1. Build the 4 environment models
    island_obj = build_island_base("SM_Env_IslandBase", lod=0, clear=False)
    path_obj, path_verify = build_path_standard("SM_Env_Path_Standard", clear=False)

    ped_master = build_pedestal("SM_Env_Pedestal_Slot1", clear=False)
    pedestal_objs: list[bpy.types.Object] = []
    for idx, slot in enumerate(combat_cfg["slots"]):
        px, py = slot["pos_m"]
        if idx == 0:
            pobj = ped_master
        else:
            pobj = ped_master.copy()
            pobj.name = f"SM_Env_Pedestal_Slot{slot['id']}"
            bpy.context.scene.collection.objects.link(pobj)
        pobj.location = Vector((px, py, 0.0))
        pedestal_objs.append(pobj)

    gate_obj = build_gate("SM_Env_Gate", clear=False)
    gx, gy = combat_cfg["waypoints_m"][0]
    gate_obj.location = Vector((gx, gy, 0.0))
    # Gate faces -Y locally; rotate +90 deg around Z so front faces +X into the island
    gate_obj.rotation_euler = Euler((0.0, 0.0, math.pi * 0.5), "XYZ")

    # 2. Compute total island scene triangle budget (excluding buildings)
    st_island = stats(island_obj)
    st_path = stats(path_obj)
    st_ped = stats(ped_master)
    st_gate = stats(gate_obj)
    total_env_tris = st_island["tris"] + st_path["tris"] + len(pedestal_objs) * st_ped["tris"] + st_gate["tris"]
    print(
        f"ENV_SCENE_TRIS total={total_env_tris} "
        f"(island={st_island['tris']} + path={st_path['tris']} + 5xped={5 * st_ped['tris']} + gate={st_gate['tris']}) "
        f"[budget <= 120000: {'PASS' if total_env_tris <= 120000 else 'FAIL'}]"
    )

    # 3. Automated overlap & coordinate verification
    check_res = run_overlap_and_coord_checks(island_cfg, combat_cfg, gate_obj, pedestal_objs, path_verify)
    if not check_res["passed"]:
        raise RuntimeError("Island overlap/coordinate check FAILED")

    # 4. Preview-only helpers (sea plane at Z = -3.0 m, grid overlay, placeholders + house)
    helper_col = ensure_collection("Preview_Helpers")
    grid_obj = _build_grid_overlay(island_cfg["cols"], island_cfg["rows"], island_cfg["cell_m"], helper_col)
    placeholder_objs = _build_placeholders_and_house(island_cfg, helper_col)

    rendered: list[Path] = []
    if preview_dir is not None:
        out_dir = Path(preview_dir)
        out_dir.mkdir(parents=True, exist_ok=True)
        scene = bpy.context.scene
        env = setup_preview_environment(scene, resolution=(1920, 1080), file_format="WEBP", webp_quality=82)
        cam = env["camera"]
        cam.data.clip_end = 400.0

        # Position large turquoise sea plane at Z = SEA_LEVEL_Z (-3.0 m), centered on island
        sea = env["sea"]
        sea.location = Vector((island_cfg["width_m"] * 0.5, island_cfg["depth_m"] * 0.5, SEA_LEVEL_Z))
        sea.scale = Vector((4.0, 4.0, 1.0))

        center = Vector((island_cfg["width_m"] * 0.5, island_cfg["depth_m"] * 0.5, -0.3))

        # Shot 1: Clean game camera (ART_BIBLE §5: FOV 32, pitch 52, yaw 45) — full island in frame
        grid_obj.hide_render = True
        for o in placeholder_objs:
            o.hide_render = True
        _aim_camera(cam, center, yaw_deg=45.0, pitch_deg=52.0, distance=104.0, fov_deg=32.0)
        p1 = out_dir / "island_game_cam.webp"
        scene.render.filepath = str(p1.resolve())
        bpy.ops.render.render(write_still=True)
        rendered.append(p1)
        print(f"RENDERED {p1}")

        # Shot 2: 3/4 closeup of Monster Gate + Front-Left Waterfall (clearly showing both gate & waterfall)
        wf_gate_target = Vector((1.6, 1.4, 0.6))
        _aim_camera(cam, wf_gate_target, yaw_deg=-46.0, pitch_deg=28.0, distance=26.0, fov_deg=34.0)
        p2 = out_dir / "island_gate_waterfall_34.webp"
        scene.render.filepath = str(p2.resolve())
        bpy.ops.render.render(write_still=True)
        rendered.append(p2)
        print(f"RENDERED {p2}")

        # Shot 3: Top-down view with 16x10 grid overlay + starting building placeholders + SM_Bld_House
        grid_obj.hide_render = False
        for o in placeholder_objs:
            o.hide_render = False
        _aim_camera(cam, Vector((island_cfg["width_m"] * 0.5, island_cfg["depth_m"] * 0.5, 0.0)), yaw_deg=0.0, pitch_deg=89.0, distance=72.0, fov_deg=34.0)
        p3 = out_dir / "island_top_grid.webp"
        scene.render.filepath = str(p3.resolve())
        bpy.ops.render.render(write_still=True)
        rendered.append(p3)
        print(f"RENDERED {p3}")

    return {"total_env_tris": total_env_tris, "check": check_res, "rendered": rendered}


def _parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description="Assemble island preview & run verification checks")
    parser.add_argument("--preview-dir", type=Path, default=DEFAULT_PREVIEW_DIR, help="Output dir for preview renders")
    parser.add_argument("--no-render", action="store_true", help="Skip rendering images")
    return parser.parse_args(argv)


def main() -> None:
    args = _parse_args()
    assemble_and_render(preview_dir=None if args.no_render else args.preview_dir)


if __name__ == "__main__":
    main()
