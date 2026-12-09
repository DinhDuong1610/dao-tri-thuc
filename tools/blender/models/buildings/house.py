"""Build B2 Matte-Plastic Brick Village House (SM_Bld_House) for Dao Tri Thuc (V2).

Matches approved concept BLD-KIT-DECOR (top-right):
- Footprint: 1x1 cell (10x10U grey baseplate = 2.0 x 2.0 m)
- Proportions: broad & cozy — total height 3.0-3.5 m (walls ~1.55 m, medium gable pitch,
  compact stepped chimney), pivot bottom-center (0, 0, 0), facing -Y in Blender (+Z in Unity)
- Materials & budget: 1 material (M_Palette_Main), 3,000-6,000 triangles (P-34 rev 2), no .fbm/

Usage (headless):
    blender --background --factory-startup --python tools/blender/models/buildings/house.py -- \
        --out unity/Assets/_Project/Art/Models/Buildings/SM_Bld_House.fbx
"""

from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path
from typing import Optional

import bpy
from mathutils import Euler, Vector

SCRIPT_DIR = Path(__file__).resolve().parent
TOOLS_BLENDER_DIR = SCRIPT_DIR.parents[1]
REPO_ROOT = TOOLS_BLENDER_DIR.parents[1]
if str(TOOLS_BLENDER_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_BLENDER_DIR))

from lib import (
    BRICK_HEIGHT,
    PLATE_HEIGHT,
    STUD_UNIT,
    brick,
    check_budget,
    clear_scene,
    ensure_collection,
    export_fbx,
    join_objects,
    make_arch_door,
    make_box,
    make_roof_prism,
    plate,
    round_brick,
)

DEFAULT_OUT = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "Models" / "Buildings" / "SM_Bld_House.fbx"


def _add_masonry_facade(
    parts: list[bpy.types.Object],
    col: bpy.types.Collection,
    prefix: str,
    width_m: float,
    height_m: float,
    rows: int,
    cols: int,
    origin: tuple[float, float, float],
    rot_z: float,
    depth_m: float = 0.045,
    gap_m: float = 0.012,
    tokens: tuple[str, ...] = ("wall-warm", "wall-warm-light", "wall-warm", "wall-warm", "wall-warm-dark"),
) -> None:
    """Lay staggered running-bond cream brick courses with subtle vertical & horizontal mortar seams."""
    ox, oy, oz = origin
    cos_r, sin_r = math.cos(rot_z), math.sin(rot_z)
    row_h = height_m / rows
    brick_w = width_m / cols

    for r in range(rows):
        zc = oz + (r + 0.5) * row_h
        stagger = (brick_w * 0.5) if (r % 2 == 1) else 0.0
        # Walk along [-width_m/2, +width_m/2] with clipped end bricks on odd rows
        x_start = -width_m * 0.5
        x_end = width_m * 0.5
        x = x_start - stagger
        c = 0
        while x < x_end - 0.01:
            bx0 = max(x, x_start)
            bx1 = min(x + brick_w, x_end)
            bw = bx1 - bx0
            if bw > 0.04:
                lx = (bx0 + bx1) * 0.5
                wx = ox + lx * cos_r
                wy = oy + lx * sin_r
                tok = tokens[(r * 7 + c * 3) % len(tokens)]
                parts.append(
                    make_box(
                        f"{prefix}_r{r}_c{c}",
                        size=(bw - gap_m, depth_m, row_h - gap_m),
                        location=(wx, wy, zc),
                        rotation=(0.0, 0.0, rot_z),
                        bevel=0.0,
                        segments=1,
                        token=tok,
                        collection=col,
                    )
                )
            x += brick_w
            c += 1


def _add_staggered_shingles(
    parts: list[bpy.types.Object],
    col: bpy.types.Collection,
    prefix: str,
    width_m: float,
    slope_len_m: float,
    rows: int,
    cols: int,
    center: tuple[float, float, float],
    rot_y: float,
    side_sign: float,
    tokens: tuple[str, ...] = ("roof-slate", "roof-slate", "roof-slate-light", "roof-slate", "roof-slate-dark"),
) -> None:
    """Lay small staggered overlapping slate-blue roof tiles (6-8 rows) along a roof slope."""
    cx, cy, cz = center
    rot_mat = Euler((0.0, rot_y, 0.0), "XYZ").to_matrix()
    step_s = slope_len_m / rows
    step_y = width_m / cols
    y_min = -width_m * 0.5
    y_max = width_m * 0.5
    # Slight tilt so lower edge of each shingle row visibly overlaps the row below
    tilt = 0.09 if side_sign < 0 else -0.09

    for r in range(rows):
        # s_local from eave (r=0) up to ridge (r=rows-1)
        s_local = (-slope_len_m * 0.5 + (r + 0.5) * step_s) * (-side_sign)
        stagger = (step_y * 0.5) if (r % 2 == 1) else 0.0
        y = y_min - stagger
        c = 0
        while y < y_max - 0.01:
            by0 = max(y, y_min)
            by1 = min(y + step_y, y_max)
            ty = by1 - by0
            if ty > 0.05:
                y_local = (by0 + by1) * 0.5
                # Subtle organic thickness lift per shingle
                z_local = 0.042 + ((r * 3 + c) % 3) * 0.005
                world_pos = Vector((cx, cy, cz)) + rot_mat @ Vector((s_local, y_local, z_local))
                tok = tokens[(r * 5 + c * 2) % len(tokens)]
                parts.append(
                    make_box(
                        f"{prefix}_r{r}_c{c}",
                        size=(step_s * 1.14, ty - 0.012, 0.048),
                        location=(world_pos.x, world_pos.y, world_pos.z),
                        rotation=(0.0, rot_y + tilt, 0.0),
                        bevel=0.0,
                        segments=1,
                        token=tok,
                        collection=col,
                    )
                )
            y += step_y
            c += 1


def _add_diamond_window(
    parts: list[bpy.types.Object],
    col: bpy.types.Collection,
    name: str,
    center: tuple[float, float, float],
    rot_z: float,
    width_m: float = 0.50,
    height_m: float = 0.46,
    glass_token: str = "window-glow",
    with_flower_box: bool = False,
) -> None:
    """Build a B2 wood-framed window with diamond lattice mullions (song mat cao) and optional flower box."""
    cx, cy, cz = center
    cos_r = math.cos(rot_z)
    sin_r = math.sin(rot_z)

    def to_world(lx: float, ly: float, lz: float) -> tuple[float, float, float]:
        return (
            cx + lx * cos_r - ly * sin_r,
            cy + lx * sin_r + ly * cos_r,
            cz + lz,
        )

    rot = (0.0, 0.0, rot_z)
    frame_t = 0.055
    depth = 0.075

    # Recessed glass pane
    parts.append(
        make_box(
            f"{name}_Glass",
            size=(width_m - 0.04, 0.03, height_m - 0.04),
            location=to_world(0.0, 0.015, 0.0),
            rotation=rot,
            bevel=0.0,
            segments=1,
            token=glass_token,
            collection=col,
        )
    )

    # Outer wooden brick frame (lintel, sill, left/right jambs)
    parts.append(
        make_box(
            f"{name}_Top",
            size=(width_m + 0.08, depth, frame_t),
            location=to_world(0.0, -0.025, height_m * 0.5),
            rotation=rot,
            bevel=0.008,
            segments=1,
            token="wood",
            collection=col,
        )
    )
    parts.append(
        make_box(
            f"{name}_Sill",
            size=(width_m + 0.12, depth + 0.04, frame_t + 0.01),
            location=to_world(0.0, -0.04, -height_m * 0.5),
            rotation=rot,
            bevel=0.008,
            segments=1,
            token="wood-light",
            collection=col,
        )
    )
    for side, sx in (("L", -1.0), ("R", 1.0)):
        parts.append(
            make_box(
                f"{name}_Jamb_{side}",
                size=(frame_t, depth, height_m),
                location=to_world(sx * (width_m * 0.5), -0.025, 0.0),
                rotation=rot,
                bevel=0.008,
                segments=1,
                token="wood",
                collection=col,
            )
        )

    # Diamond lattice mullions (song mat cao: diagonal bars at +45 and -45 deg in window plane)
    bar_len_main = math.hypot(width_m - 0.08, height_m - 0.08) * 0.92
    bar_len_side = bar_len_main * 0.55
    lattice_specs = [
        (0.0, 0.0, bar_len_main, math.radians(45.0)),
        (0.0, 0.0, bar_len_main, math.radians(-45.0)),
        (-width_m * 0.24, 0.0, bar_len_side, math.radians(45.0)),
        (width_m * 0.24, 0.0, bar_len_side, math.radians(45.0)),
        (-width_m * 0.24, 0.0, bar_len_side, math.radians(-45.0)),
        (width_m * 0.24, 0.0, bar_len_side, math.radians(-45.0)),
    ]
    for i, (lx, lz, blen, tilt) in enumerate(lattice_specs):
        # Local X-Z plane tilt maps cleanly via Euler(0, tilt, rot_z) with ZXY or matrix
        local_rot = Euler((0.0, 0.0, rot_z), "XYZ").to_matrix() @ Euler((0.0, tilt, 0.0), "XYZ").to_matrix()
        parts.append(
            make_box(
                f"{name}_Lat_{i}",
                size=(0.022, 0.032, blen),
                location=to_world(lx, -0.015, lz),
                rotation=tuple(local_rot.to_euler("XYZ")),
                bevel=0.0,
                segments=1,
                token="wood-dark",
                collection=col,
            )
        )

    if with_flower_box:
        box_z = -height_m * 0.5 - 0.105
        parts.append(
            make_box(
                f"{name}_FBox",
                size=(width_m + 0.08, 0.14, 0.11),
                location=to_world(0.0, -0.075, box_z),
                rotation=rot,
                bevel=0.010,
                segments=1,
                token="wood-dark",
                collection=col,
            )
        )
        # Green brick foliage bed + 4 tiny colorful brick flowers (matching BLD-KIT-DECOR)
        parts.append(
            make_box(
                f"{name}_LeafBed",
                size=(width_m + 0.01, 0.10, 0.055),
                location=to_world(0.0, -0.075, box_z + 0.072),
                rotation=rot,
                bevel=0.0,
                segments=1,
                token="grass-light",
                collection=col,
            )
        )
        flower_specs = [
            (-0.17, "flower-yellow"),
            (-0.06, "brick-red"),
            (0.06, "roof-slate-light"),
            (0.17, "flower-yellow"),
        ]
        for i, (fx, ftok) in enumerate(flower_specs):
            parts.append(
                round_brick(
                    f"{name}_Flw_{i}",
                    diameter=0.40,
                    h=0.65,
                    is_plate=True,
                    stud=False,
                    vertices=6,
                    location=to_world(fx, -0.08, box_z + 0.095),
                    bevel=0.0,
                    token=ftok,
                    collection=col,
                )
            )


def build_house(name: str = "SM_Bld_House") -> bpy.types.Object:
    """Construct the B2 1x1 Brick Village House matching BLD-KIT-DECOR proportions."""
    clear_scene()
    col = ensure_collection("House_B2_V2")
    parts: list[bpy.types.Object] = []

    # ------------------------------------------------------------------
    # 1. 10x10U Grey Brick Baseplate (1.998 x 1.998 m, Z: 0.00..0.08) with perimeter studs
    # ------------------------------------------------------------------
    parts.append(
        plate(
            "Baseplate_Main",
            w=10,
            d=10,
            h=1,
            studs="border",
            location=(0.0, 0.0, 0.0),
            bevel=0.011,
            token="rock",
            collection=col,
        )
    )

    # ------------------------------------------------------------------
    # 2. Single-course Grey Stone Brick Plinth (Z: 0.08..0.32 m, 1 brick high)
    # ------------------------------------------------------------------
    f_z = PLATE_HEIGHT  # 0.08 m
    plinth_h = BRICK_HEIGHT  # 0.24 m
    wall_w = 1.48
    wall_d = 1.54
    wall_base_z = f_z + plinth_h  # 0.32 m

    # Inner stone plinth core
    parts.append(
        make_box(
            "Found_Core",
            size=(wall_w + 0.02, wall_d + 0.02, plinth_h),
            location=(0.0, 0.0, f_z + plinth_h * 0.5),
            bevel=0.0,
            segments=1,
            token="rock-dark",
            collection=col,
        )
    )
    # Individual grey stone bricks around all 4 sides (1-course masonry)
    _add_masonry_facade(
        parts, col, "Stone_F", wall_w + 0.06, plinth_h, 1, 5,
        (0.0, -(wall_d * 0.5 + 0.02), f_z), 0.0,
        depth_m=0.05, gap_m=0.012, tokens=("rock", "rock-light", "rock", "rock-dark"),
    )
    _add_masonry_facade(
        parts, col, "Stone_B", wall_w + 0.06, plinth_h, 1, 5,
        (0.0, (wall_d * 0.5 + 0.02), f_z), math.pi,
        depth_m=0.05, gap_m=0.012, tokens=("rock-light", "rock", "rock-dark", "rock"),
    )
    _add_masonry_facade(
        parts, col, "Stone_R", wall_d + 0.04, plinth_h, 1, 5,
        ((wall_w * 0.5 + 0.02), 0.0, f_z), math.pi * 0.5,
        depth_m=0.05, gap_m=0.012, tokens=("rock", "rock-light", "rock", "rock-dark"),
    )
    _add_masonry_facade(
        parts, col, "Stone_L", wall_d + 0.04, plinth_h, 1, 5,
        (-(wall_w * 0.5 + 0.02), 0.0, f_z), -math.pi * 0.5,
        depth_m=0.05, gap_m=0.012, tokens=("rock-dark", "rock", "rock-light", "rock"),
    )

    # ------------------------------------------------------------------
    # 3. Warm Cream Brick Walls (Z: 0.32..1.56 m -> eave ~1.56 m) + Half-Timber Framing
    # ------------------------------------------------------------------
    wall_h = 1.24
    eave_z = wall_base_z + wall_h  # 1.56 m

    # Recessed cream-dark inner core creates subtle mortar grooves between bricks
    parts.append(
        make_box(
            "Wall_Core",
            size=(wall_w - 0.02, wall_d - 0.02, wall_h),
            location=(0.0, 0.0, wall_base_z + wall_h * 0.5),
            bevel=0.0,
            segments=1,
            token="wall-warm-dark",
            collection=col,
        )
    )

    # Running-bond warm cream masonry bricks on all 4 facades (5 rows x 4 cols)
    _add_masonry_facade(
        parts, col, "Wall_F", wall_w, wall_h, 5, 4,
        (0.0, -wall_d * 0.5, wall_base_z), 0.0,
    )
    _add_masonry_facade(
        parts, col, "Wall_B", wall_w, wall_h, 5, 4,
        (0.0, wall_d * 0.5, wall_base_z), math.pi,
    )
    _add_masonry_facade(
        parts, col, "Wall_R", wall_d, wall_h, 5, 4,
        (wall_w * 0.5, 0.0, wall_base_z), math.pi * 0.5,
    )
    _add_masonry_facade(
        parts, col, "Wall_L", wall_d, wall_h, 5, 4,
        (-wall_w * 0.5, 0.0, wall_base_z), -math.pi * 0.5,
    )

    # Gable triangular upper walls (medium pitch: rise 0.94 m -> peak at Z = 2.48 m)
    gable_h = 0.94
    parts.append(
        make_roof_prism(
            "Wall_Gable",
            width=wall_w,
            depth=wall_d,
            height=gable_h,
            location=(0.0, 0.0, eave_z - 0.02),
            bevel=0.012,
            segments=1,
            token="wall-warm-light",
            collection=col,
        )
    )

    # 4 warm-brown timber corner posts
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        parts.append(
            make_box(
                f"Timber_Post_{i}",
                size=(0.125, 0.125, wall_h + 0.04),
                location=(sx * (wall_w * 0.5 - 0.01), sy * (wall_d * 0.5 - 0.01), wall_base_z + wall_h * 0.5),
                bevel=0.012,
                segments=1,
                token="wood",
                collection=col,
            )
        )

    # Horizontal timber eave tie-beam
    parts.append(
        make_box(
            "Timber_Belt_Eave",
            size=(wall_w + 0.08, wall_d + 0.08, 0.105),
            location=(0.0, 0.0, eave_z - 0.03),
            bevel=0.012,
            segments=1,
            token="wood",
            collection=col,
        )
    )

    # Front & back gable half-timbering (center post + diagonal braces matching BLD-KIT-DECOR)
    for fb, sy in (("F", -1.0), ("B", 1.0)):
        gy = sy * (wall_d * 0.5 + 0.012)
        parts.append(
            make_box(
                f"Gable_CenterPost_{fb}",
                size=(0.075, 0.06, gable_h - 0.10),
                location=(0.0, gy, eave_z + (gable_h - 0.10) * 0.5),
                bevel=0.008,
                segments=1,
                token="wood",
                collection=col,
            )
        )
        for bside, bx, ang in (("L", -0.24, -0.58), ("R", 0.24, 0.58)):
            parts.append(
                make_box(
                    f"Gable_Diag_{fb}_{bside}",
                    size=(0.07, 0.055, 0.62),
                    location=(bx, gy, eave_z + 0.28),
                    rotation=(0.0, ang, 0.0),
                    bevel=0.008,
                    segments=1,
                    token="wood-dark",
                    collection=col,
                )
            )

    # ------------------------------------------------------------------
    # 4. Soft Slate-Blue Staggered Small Roof Tiles (7 rows x 5 cols) + Wood Trim
    # ------------------------------------------------------------------
    roof_span_x = 1.82  # broad eaves fitting <= 1.998 m footprint
    roof_depth_y = 1.84
    roof_base_z = eave_z - 0.10  # 1.46 m
    roof_rise_z = 1.04  # medium pitch (~47 deg) -> ridge at ~2.50 m
    half_span = roof_span_x * 0.5
    slope_len = math.hypot(half_span, roof_rise_z)
    slope_angle = math.atan2(roof_rise_z, half_span)

    for side, sx in (("L", -1.0), ("R", 1.0)):
        mid_x = sx * (half_span * 0.5)
        mid_z = roof_base_z + roof_rise_z * 0.5
        rot_y = -slope_angle if sx < 0 else slope_angle

        # Solid dark-slate under-deck
        parts.append(
            make_box(
                f"Roof_Deck_{side}",
                size=(slope_len + 0.04, roof_depth_y - 0.04, 0.09),
                location=(mid_x, 0.0, mid_z),
                rotation=(0.0, rot_y, 0.0),
                bevel=0.0,
                segments=1,
                token="roof-slate-dark",
                collection=col,
            )
        )

        # 7 overlapping staggered rows x 5 cols of small slate-blue tiles
        _add_staggered_shingles(
            parts,
            col,
            f"Shingle_{side}",
            width_m=roof_depth_y - 0.14,
            slope_len_m=slope_len - 0.02,
            rows=7,
            cols=5,
            center=(mid_x, 0.0, mid_z + 0.032),
            rot_y=rot_y,
            side_sign=sx,
        )

        # Warm brown wooden bargeboards (front & back eaves trim)
        for fb, sy in (("F", -1.0), ("B", 1.0)):
            parts.append(
                make_box(
                    f"Roof_Fascia_{side}_{fb}",
                    size=(slope_len + 0.10, 0.085, 0.13),
                    location=(mid_x, sy * (roof_depth_y * 0.5 - 0.02), mid_z + 0.035),
                    rotation=(0.0, rot_y, 0.0),
                    bevel=0.012,
                    segments=1,
                    token="wood-light" if fb == "F" else "wood",
                    collection=col,
                )
            )

        # Lower wooden eave gutter/edge trim
        parts.append(
            make_box(
                f"Roof_EaveEdge_{side}",
                size=(0.085, roof_depth_y + 0.02, 0.075),
                location=(sx * (half_span + 0.02), 0.0, roof_base_z + 0.02),
                bevel=0.010,
                segments=1,
                token="wood",
                collection=col,
            )
        )

    # Wooden brick ridge cap (with 2 subtle end studs)
    ridge_z = roof_base_z + roof_rise_z + 0.03
    parts.append(
        brick(
            "Roof_RidgeCap",
            w=0.8,
            d=9.4,
            h=0.55,
            studs=[(0, 0), (0, 8)],
            location=(0.0, 0.0, ridge_z - 0.01),
            bevel=0.012,
            token="wood",
            collection=col,
        )
    )

    # ------------------------------------------------------------------
    # 5. Compact Stepped Grey Brick Chimney (~60% size, top at Z ~ 3.22 m)
    # ------------------------------------------------------------------
    chim_x, chim_y = -0.24, 0.38
    parts.append(
        brick(
            "Chimney_Shaft",
            w=1.2,
            d=1.2,
            h=3.6,
            location=(chim_x, chim_y, 2.08),
            bevel=0.011,
            token="rock",
            collection=col,
        )
    )
    parts.append(
        plate(
            "Chimney_Band",
            w=1.35,
            d=1.35,
            h=1.1,
            location=(chim_x, chim_y, 2.94),
            bevel=0.010,
            token="rock-light",
            collection=col,
        )
    )
    parts.append(
        plate(
            "Chimney_Collar",
            w=1.55,
            d=1.55,
            h=1.2,
            location=(chim_x, chim_y, 3.03),
            bevel=0.010,
            token="rock-dark",
            collection=col,
        )
    )
    parts.append(
        plate(
            "Chimney_Cap",
            w=1.65,
            d=1.65,
            h=1.1,
            location=(chim_x, chim_y, 3.12),
            bevel=0.010,
            token="rock-light",
            collection=col,
        )
    )
    parts.append(
        plate(
            "Chimney_Flue",
            w=0.9,
            d=0.9,
            h=0.4,
            location=(chim_x, chim_y, 3.19),
            bevel=0.0,
            token="chimney-dark",
            collection=col,
        )
    )

    # ------------------------------------------------------------------
    # 6. Front Entrance (-Y): Stone Arch Door, 2 Stone Steps, Warm Wall Lantern
    # ------------------------------------------------------------------
    door_y = -wall_d * 0.5 - 0.018
    # Two compact stone brick steps in front of the door
    parts.append(
        plate(
            "Door_Step_Low",
            w=3.0,
            d=1.1,
            h=1.3,
            location=(0.0, -0.88, f_z),
            bevel=0.010,
            token="rock-light",
            collection=col,
        )
    )
    parts.append(
        plate(
            "Door_Step_Top",
            w=2.6,
            d=0.8,
            h=1.5,
            location=(0.0, -0.82, f_z + 1.3 * PLATE_HEIGHT),
            bevel=0.010,
            token="rock",
            collection=col,
        )
    )

    # Grey stone arched doorway frame
    parts.append(
        make_arch_door(
            "Door_ArchFrame",
            width=0.60,
            height=0.98,
            thickness=0.10,
            arch_segments=8,
            location=(0.0, door_y - 0.01, wall_base_z),
            bevel=0.012,
            token="rock-light",
            collection=col,
        )
    )
    # Recessed wooden door slab
    parts.append(
        make_arch_door(
            "Door_Panel",
            width=0.45,
            height=0.88,
            thickness=0.11,
            arch_segments=8,
            location=(0.0, door_y - 0.02, wall_base_z),
            bevel=0.008,
            token="wood-dark",
            collection=col,
        )
    )
    # Iron strap bands & gold knob
    for i, hz in enumerate((wall_base_z + 0.22, wall_base_z + 0.52)):
        parts.append(
            make_box(
                f"Door_Strap_{i}",
                size=(0.39, 0.028, 0.036),
                location=(0.0, door_y - 0.075, hz),
                bevel=0.0,
                segments=1,
                token="metal-dark",
                collection=col,
            )
        )
    parts.append(
        round_brick(
            "Door_Knob",
            diameter=0.32,
            h=0.45,
            is_plate=True,
            vertices=8,
            location=(0.14, door_y - 0.09, wall_base_z + 0.38),
            rotation=(math.pi * 0.5, 0.0, 0.0),
            bevel=0.0,
            token="metal-gold",
            collection=col,
        )
    )

    # Wall lantern next to front door (right side +X)
    lan_x, lan_y, lan_z = 0.44, -0.87, wall_base_z + 0.66
    parts.append(
        make_box(
            "Lantern_Bracket",
            size=(0.045, 0.14, 0.036),
            location=(lan_x, lan_y + 0.04, lan_z + 0.12),
            bevel=0.0,
            segments=1,
            token="metal-dark",
            collection=col,
        )
    )
    parts.append(
        round_brick(
            "Lantern_Cap",
            diameter=0.58,
            h=0.65,
            is_plate=True,
            vertices=8,
            location=(lan_x, lan_y, lan_z + 0.075),
            bevel=0.006,
            token="metal-dark",
            collection=col,
        )
    )
    parts.append(
        round_brick(
            "Lantern_Glow",
            diameter=0.46,
            h=1.35,
            is_plate=True,
            vertices=8,
            location=(lan_x, lan_y, lan_z - 0.03),
            bevel=0.006,
            token="window-glow",
            collection=col,
        )
    )
    parts.append(
        round_brick(
            "Lantern_Base",
            diameter=0.48,
            h=0.45,
            is_plate=True,
            vertices=8,
            location=(lan_x, lan_y, lan_z - 0.065),
            bevel=0.0,
            token="metal-dark",
            collection=col,
        )
    )

    # ------------------------------------------------------------------
    # 7. Side & Back Diamond-Lattice Windows (+ flower boxes on left/right walls)
    # ------------------------------------------------------------------
    _add_diamond_window(
        parts,
        col,
        "Win_Right",
        center=(wall_w * 0.5, -0.02, wall_base_z + 0.68),
        rot_z=math.pi * 0.5,
        width_m=0.52,
        height_m=0.44,
        glass_token="window-glow",
        with_flower_box=True,
    )
    _add_diamond_window(
        parts,
        col,
        "Win_Left",
        center=(-wall_w * 0.5, -0.02, wall_base_z + 0.68),
        rot_z=-math.pi * 0.5,
        width_m=0.52,
        height_m=0.44,
        glass_token="window-glass",
        with_flower_box=True,
    )
    _add_diamond_window(
        parts,
        col,
        "Win_Back",
        center=(0.0, wall_d * 0.5, wall_base_z + 0.68),
        rot_z=math.pi,
        width_m=0.48,
        height_m=0.42,
        glass_token="window-glass",
        with_flower_box=False,
    )

    # ------------------------------------------------------------------
    # 8. Join into single mesh, bottom-center pivot (0,0,0), 1 material
    # ------------------------------------------------------------------
    house = join_objects(parts, name=name, pivot="bottom_center", apply_transform=True)
    return house


def _parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description="Build and export B2 V2 SM_Bld_House.fbx")
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT, help="Output FBX path (or directory)")
    parser.add_argument(
        "--preview-dir",
        type=Path,
        default=None,
        help="Optional directory to render 4-angle EEVEE WebP previews",
    )
    return parser.parse_args(argv)


def main(out_path: Optional[Path] = None, preview_dir: Optional[Path] = None) -> dict:
    if out_path is None:
        args = _parse_args()
        out_path = args.out
        preview_dir = args.preview_dir

    out_path = Path(out_path)
    if out_path.suffix.lower() != ".fbx":
        out_path = out_path / "SM_Bld_House.fbx"

    house = build_house("SM_Bld_House")
    info = check_budget(house, kind="house", enforce_min=True)

    dx, dy, dz = info["dims"]
    if dx > 2.001 or dy > 2.001:
        raise ValueError(f"House footprint exceeds 2.0 x 2.0 m: {dx:.3f} x {dy:.3f} m")
    if not (3.0 <= dz <= 3.5):
        raise ValueError(f"House height {dz:.3f} m outside 3.0-3.5 m range")

    export_fbx(house, out_path, kind="static", budget_kind="house")

    if preview_dir is not None:
        from preview.preview import render_previews

        render_previews(house, preview_dir, prefix="house", file_format="WEBP")

    return info


if __name__ == "__main__":
    main()
