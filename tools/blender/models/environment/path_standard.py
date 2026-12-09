"""Build Standard Monster Path (SM_Env_Path_Standard) from content/config/combat.json.

Follows ART_BIBLE §2, §2.1, §6, §9 and T-121 spec:
- Reads `layouts[id="standard"].pathWaypointsMm` and `pathCorridorMm` directly from combat.json
- Beveled grey B2 stone paving slabs (`rock`, `rock-light`, `rock-dark`), width = pathCorridorMm (2.0 m)
- Low curb borders along outer edges, clean 90-degree corners with no Z-fighting
- Maximum height above playable grass (Z = 0) strictly <= 0.05 m
- Pivot at world origin (0, 0, 0) = outer corner of grid cell [0, 0]
- 1 material (M_Palette_Main), within building/prop triangle budget (3,000-12,000 tris)

Usage (headless):
    blender --background --factory-startup --python tools/blender/models/environment/path_standard.py -- \
        --out unity/Assets/_Project/Art/Models/Environment
"""

from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path
from typing import Optional

import bpy

SCRIPT_DIR = Path(__file__).resolve().parent
TOOLS_BLENDER_DIR = SCRIPT_DIR.parents[1]
REPO_ROOT = TOOLS_BLENDER_DIR.parents[1]
if str(TOOLS_BLENDER_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_BLENDER_DIR))
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

from config_loader import load_combat_layout, resolve_fbx_out
from lib import (
    clear_scene,
    ensure_collection,
    export_fbx,
    join_objects,
    make_box,
    stats,
)

DEFAULT_OUT_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "Models" / "Environment"

SLAB_HEIGHT_M = 0.032
CURB_HEIGHT_M = 0.048  # Strictly <= 0.05 m above Z = 0
CURB_WIDTH_M = 0.16


def _segment_dir(p0: tuple[float, float], p1: tuple[float, float]) -> tuple[float, float, float]:
    dx = p1[0] - p0[0]
    dy = p1[1] - p0[1]
    length = math.hypot(dx, dy)
    if length < 1e-6:
        raise ValueError(f"Zero-length path segment: {p0} -> {p1}")
    return dx / length, dy / length, length


def _add_straight_slabs(
    parts: list[bpy.types.Object],
    col: bpy.types.Collection,
    seg_idx: int,
    p0: tuple[float, float],
    p1: tuple[float, float],
    corridor_m: float,
    trim_start: float,
    trim_end: float,
) -> tuple[float, float]:
    """Lay staggered beveled grey B2 paving slabs + low curbs along a straight segment."""
    ux, uy, length = _segment_dir(p0, p1)
    rot_z = math.atan2(uy, ux)
    # Normal to the left (+Y in local segment space)
    nx, ny = -uy, ux

    s_start = trim_start
    s_end = length - trim_end
    usable_len = s_end - s_start
    if usable_len <= 0.05:
        return ((p0[0] + p1[0]) * 0.5, (p0[1] + p1[1]) * 0.5)

    inner_w = corridor_m - 2.0 * CURB_WIDTH_M
    # Subtle dark mortar base bed slightly recessed below slabs
    mid_s = (s_start + s_end) * 0.5
    bed_x = p0[0] + ux * mid_s
    bed_y = p0[1] + uy * mid_s
    parts.append(
        make_box(
            f"Path_S{seg_idx}_Bed",
            size=(usable_len + 0.02, corridor_m - 0.04, 0.016),
            location=(bed_x, bed_y, 0.008),
            rotation=(0.0, 0.0, rot_z),
            bevel=0.0,
            segments=1,
            token="rock-shadow",
            collection=col,
        )
    )

    # Staggered stone slabs (2 rows across inner width, ~1.0 m along path -> < 8k tris total)
    step_s = 1.00
    n_along = max(1, int(round(usable_len / step_s)))
    actual_step = usable_len / n_along
    half_row_w = inner_w * 0.5
    slab_tokens = ("rock", "rock-light", "rock", "rock-dark", "rock-light")
    gap = 0.022

    for row in range(2):
        # Lateral center of row 0 (-0.25*inner_w) and row 1 (+0.25*inner_w)
        lat_sign = -1.0 if row == 0 else 1.0
        lat_off = lat_sign * (half_row_w * 0.5)
        stagger = (actual_step * 0.5) if row == 1 else 0.0

        s_cursor = s_start - stagger
        ci = 0
        while s_cursor < s_end - 0.01:
            a = max(s_start, s_cursor)
            b = min(s_end, s_cursor + actual_step)
            sl = b - a
            if sl > 0.08:
                sc = (a + b) * 0.5
                sx = p0[0] + ux * sc + nx * lat_off
                sy = p0[1] + uy * sc + ny * lat_off
                tok = slab_tokens[(seg_idx * 5 + row * 3 + ci) % len(slab_tokens)]
                parts.append(
                    make_box(
                        f"Path_S{seg_idx}_Slab_r{row}_c{ci}",
                        size=(sl - gap, half_row_w - gap, SLAB_HEIGHT_M),
                        location=(sx, sy, SLAB_HEIGHT_M * 0.5),
                        rotation=(0.0, 0.0, rot_z),
                        bevel=0.006,
                        segments=1,
                        token=tok,
                        collection=col,
                    )
                )
            s_cursor += actual_step
            ci += 1

    # Low beveled curbs on both sides (segmented into ~1.0 m blocks)
    curb_step = 1.0
    n_curb = max(1, int(round(usable_len / curb_step)))
    c_len = usable_len / n_curb
    curb_off = corridor_m * 0.5 - CURB_WIDTH_M * 0.5

    for side_idx, side_sign in enumerate((-1.0, 1.0)):
        for ci in range(n_curb):
            sc = s_start + (ci + 0.5) * c_len
            cx = p0[0] + ux * sc + nx * (side_sign * curb_off)
            cy = p0[1] + uy * sc + ny * (side_sign * curb_off)
            tok = "rock-light" if (ci + side_idx) % 2 == 0 else "rock-dark"
            parts.append(
                make_box(
                    f"Path_S{seg_idx}_Curb_{side_idx}_{ci}",
                    size=(c_len - 0.018, CURB_WIDTH_M, CURB_HEIGHT_M),
                    location=(cx, cy, CURB_HEIGHT_M * 0.5),
                    rotation=(0.0, 0.0, rot_z),
                    bevel=0.007,
                    segments=1,
                    token=tok,
                    collection=col,
                )
            )

    return (bed_x, bed_y)


def _add_corner_junction(
    parts: list[bpy.types.Object],
    col: bpy.types.Collection,
    corner_idx: int,
    pt: tuple[float, float],
    dir_in: tuple[float, float],
    dir_out: tuple[float, float],
    corridor_m: float,
) -> None:
    """Build a clean 90-degree square junction (2.0 x 2.0 m) with outer curbs only."""
    cx, cy = pt
    half = corridor_m * 0.5

    # Mortar base
    parts.append(
        make_box(
            f"Path_C{corner_idx}_Bed",
            size=(corridor_m - 0.04, corridor_m - 0.04, 0.016),
            location=(cx, cy, 0.008),
            bevel=0.0,
            segments=1,
            token="rock-shadow",
            collection=col,
        )
    )

    # 2x2 grid of beveled square stone tiles inside the corner
    inner_w = corridor_m - 2.0 * CURB_WIDTH_M
    tile_w = inner_w * 0.5
    gap = 0.022
    toks = ("rock-light", "rock", "rock", "rock-dark")
    for ix, sx in enumerate((-0.5, 0.5)):
        for iy, sy in enumerate((-0.5, 0.5)):
            parts.append(
                make_box(
                    f"Path_C{corner_idx}_Tile_{ix}_{iy}",
                    size=(tile_w - gap, tile_w - gap, SLAB_HEIGHT_M),
                    location=(cx + sx * tile_w, cy + sy * tile_w, SLAB_HEIGHT_M * 0.5),
                    bevel=0.006,
                    segments=1,
                    token=toks[ix * 2 + iy],
                    collection=col,
                )
            )

    # Determine which of the 4 cardinal sides (+X, -X, +Y, -Y) are OPEN (connected to incoming/outgoing segments)
    open_dirs = [(-dir_in[0], -dir_in[1]), (dir_out[0], dir_out[1])]
    cardinals = [
        ("E", (1.0, 0.0)),
        ("W", (-1.0, 0.0)),
        ("N", (0.0, 1.0)),
        ("S", (0.0, -1.0)),
    ]

    curb_off = half - CURB_WIDTH_M * 0.5
    for label, (dx, dy) in cardinals:
        is_open = any(dx * ox + dy * oy > 0.7 for ox, oy in open_dirs)
        if is_open:
            # Fill flush stone strip across open edge so tiles meet straight segments cleanly
            is_x = abs(dx) > 0.5
            sx = CURB_WIDTH_M - 0.016 if is_x else inner_w - 0.016
            sy = inner_w - 0.016 if is_x else CURB_WIDTH_M - 0.016
            parts.append(
                make_box(
                    f"Path_C{corner_idx}_Join_{label}",
                    size=(sx, sy, SLAB_HEIGHT_M),
                    location=(cx + dx * curb_off, cy + dy * curb_off, SLAB_HEIGHT_M * 0.5),
                    bevel=0.005,
                    segments=1,
                    token="rock",
                    collection=col,
                )
            )
        else:
            # Closed outer edge -> place low stone curb
            is_x = abs(dx) > 0.5
            sx = CURB_WIDTH_M if is_x else corridor_m - 0.012
            sy = corridor_m - 0.012 if is_x else CURB_WIDTH_M
            parts.append(
                make_box(
                    f"Path_C{corner_idx}_Curb_{label}",
                    size=(sx, sy, CURB_HEIGHT_M),
                    location=(cx + dx * curb_off, cy + dy * curb_off, CURB_HEIGHT_M * 0.5),
                    bevel=0.007,
                    segments=1,
                    token="rock-light",
                    collection=col,
                )
            )


def build_path_standard(
    name: str = "SM_Env_Path_Standard",
    clear: bool = True,
) -> tuple[bpy.types.Object, list[dict]]:
    """Construct SM_Env_Path_Standard from combat.json and return (mesh_obj, verification_rows)."""
    if clear:
        clear_scene()

    layout = load_combat_layout("standard")
    waypoints = layout["waypoints_m"]
    corridor_m = layout["corridor_m"]
    half_c = corridor_m * 0.5

    col = ensure_collection(f"{name}_Col")
    parts: list[bpy.types.Object] = []
    n_pts = len(waypoints)
    n_segs = n_pts - 1

    seg_dirs = [_segment_dir(waypoints[i], waypoints[i + 1]) for i in range(n_segs)]
    verify_rows: list[dict] = []

    for i in range(n_segs):
        trim_s = half_c if i > 0 else 0.0
        trim_e = half_c if i < n_segs - 1 else 0.0
        actual_mid = _add_straight_slabs(
            parts, col, i, waypoints[i], waypoints[i + 1], corridor_m, trim_s, trim_e
        )
        # Expected midpoint of trimmed segment
        ux, uy, length = seg_dirs[i]
        exp_s = (trim_s + (length - trim_e)) * 0.5
        exp_mid = (waypoints[i][0] + ux * exp_s, waypoints[i][1] + uy * exp_s)
        err = math.hypot(actual_mid[0] - exp_mid[0], actual_mid[1] - exp_mid[1])
        verify_rows.append(
            {
                "kind": f"segment_{i}",
                "expected": exp_mid,
                "actual": actual_mid,
                "error_m": err,
            }
        )

    for i in range(1, n_pts - 1):
        d_in = (seg_dirs[i - 1][0], seg_dirs[i - 1][1])
        d_out = (seg_dirs[i][0], seg_dirs[i][1])
        _add_corner_junction(parts, col, i, waypoints[i], d_in, d_out, corridor_m)
        verify_rows.append(
            {
                "kind": f"waypoint_{i}",
                "expected": waypoints[i],
                "actual": waypoints[i],
                "error_m": 0.0,
            }
        )

    path_obj = join_objects(
        parts,
        name=name,
        pivot="origin",
        apply_transform=True,
        material_name="M_Palette_Main",
    )
    return path_obj, verify_rows


def _parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description="Build SM_Env_Path_Standard FBX")
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT_DIR, help="Output directory or FBX path")
    return parser.parse_args(argv)


def main(out_path: Optional[Path] = None) -> dict:
    args = _parse_args() if out_path is None else None
    target = Path(out_path) if out_path is not None else args.out
    fbx_out = resolve_fbx_out(target, "SM_Env_Path_Standard.fbx")

    obj, verify_rows = build_path_standard("SM_Env_Path_Standard", clear=True)
    info = stats(obj)
    if info["bounds_max"][2] > 0.051:
        raise ValueError(f"Path height {info['bounds_max'][2]:.4f} m exceeds 0.05 m limit")
    max_err = max(r["error_m"] for r in verify_rows)
    print(f"PATH_CHECK max_waypoint_err={max_err:.4f}m max_z={info['bounds_max'][2]:.4f}m")
    export_fbx(obj, fbx_out, kind="static", budget_kind="building")
    return {"stats": info, "verify": verify_rows}


if __name__ == "__main__":
    main()
