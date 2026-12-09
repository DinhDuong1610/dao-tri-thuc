"""Build Standard Island Base (SM_Env_IslandBase.fbx containing _LOD0 & _LOD1) for Dao Tri Thuc.

V2 (after CL-1 review round 1):
- Playable 32x20 m grass plane at Z = 0: clean uniform fresh green (`grass-light`), no per-cell
  checkerboard pattern (only subtle soft transition along outer rim).
- Layered warm brown-grey stylized cliffs (`cliff-light`, `cliff`, `cliff-dark`) with smooth shading
  and overhanging green grass lip; zero faceted loose boulder spheres (rocks belong to T-125).
- Recessed cliff cove waterfall: vertical-sloped 1.7 m stream tucked cleanly inside the front-left
  cliff notch from grass lip down to a compact foam splash pool inside the sand shoreline.
- No hard white foam ring outline around beach (handled by Unity water shader).
- B2 brick fortress perimeter walls + 4 corner towers with left gate opening matching SM_Env_Gate.
- Single FBX `SM_Env_IslandBase.fbx` containing BOTH `SM_Env_IslandBase_LOD0` and
  `SM_Env_IslandBase_LOD1` (~45-52% tris) so Unity ArtImportPostprocessor builds an LODGroup.

Usage (headless):
    blender --background --factory-startup --python tools/blender/models/environment/island_base.py -- \
        --out unity/Assets/_Project/Art/Models/Environment
"""

from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path
from typing import Optional

import bpy
import bmesh
from mathutils import Vector

SCRIPT_DIR = Path(__file__).resolve().parent
TOOLS_BLENDER_DIR = SCRIPT_DIR.parents[1]
REPO_ROOT = TOOLS_BLENDER_DIR.parents[1]
if str(TOOLS_BLENDER_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_BLENDER_DIR))
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

from config_loader import load_combat_layout, load_island_config, resolve_fbx_out
from lib import (
    BRICK_HEIGHT,
    PLATE_HEIGHT,
    STUD_UNIT,
    brick,
    check_budget,
    clear_scene,
    ensure_collection,
    export_fbx,
    get_or_create_palette_material,
    get_palette_uv,
    join_objects,
    make_box,
    make_sphere,
    set_smooth,
    stats,
)

DEFAULT_OUT_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "Models" / "Environment"
GATE_OPENING_WIDTH_M = 3.6
SEA_LEVEL_Z = -3.0
WATERFALL_X = 5.2


def _get_uv_layer(bm: bmesh.types.BMesh):
    """Always use canonical 'UVMap' so join_objects() preserves UVs across all parts."""
    return bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")


def _assign_bm_face_token(bm: bmesh.types.BMesh, face: bmesh.types.BMFace, token: str, uv_layer) -> None:
    uv = get_palette_uv(token)
    face.material_index = 0
    for loop in face.loops:
        loop[uv_layer].uv = uv


def _perimeter_point_rect(t: float, w: float, d: float) -> tuple[float, float, float, float]:
    """Return (x, y, nx, ny) along the rectangle [0, w] x [0, d] for t in [0, 1)."""
    p = 2.0 * (w + d)
    s = (t % 1.0) * p
    if s < w:
        return (s, 0.0, 0.0, -1.0)
    s -= w
    if s < d:
        return (w, s, 1.0, 0.0)
    s -= d
    if s < w:
        return (w - s, d, 0.0, 1.0)
    s -= w
    return (0.0, d - s, -1.0, 0.0)


def _cove_factor(x: float, y: float, wf_x: float) -> float:
    """Return smooth [0..1] indentation factor for the waterfall cliff notch on the south edge."""
    if y > 0.5:
        return 0.0
    dx = abs(x - wf_x)
    half_span = 2.1
    if dx >= half_span:
        return 0.0
    return math.cos((dx / half_span) * math.pi * 0.5) ** 2


def _organic_margin(x: float, y: float, w: float, d: float, wf_x: float) -> float:
    """Smooth organic outward expansion (2.4-3.7 m) outside the 32x20 m playable grid."""
    cx, cy = w * 0.5, d * 0.5
    ang = math.atan2(y - cy, x - cx)
    wave = (
        0.50 * math.sin(ang * 3.0 + 0.55)
        + 0.30 * math.cos(ang * 5.0 - 0.85)
        + 0.16 * math.sin(ang * 7.0 + 1.3)
    )
    # Recessed notch for waterfall tucked cleanly inside the cliff line
    cove = -1.25 * _cove_factor(x, y, wf_x)
    return max(1.65, min(3.75, 2.95 + wave + cove))


def _build_playable_grass(
    w: float,
    d: float,
    subdiv_per_m: int,
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Build strictly flat Z=0 playable grass grid [0, w] x [0, d] with clean uniform fresh green."""
    nx = int(round(w * subdiv_per_m))
    ny = int(round(d * subdiv_per_m))
    dx = w / nx
    dy = d / ny

    bm = bmesh.new()
    uv_layer = _get_uv_layer(bm)

    verts = [[bm.verts.new((ix * dx, iy * dy, 0.0)) for ix in range(nx + 1)] for iy in range(ny + 1)]
    for iy in range(ny):
        for ix in range(nx):
            f = bm.faces.new((verts[iy][ix], verts[iy][ix + 1], verts[iy + 1][ix + 1], verts[iy + 1][ix]))
            f.smooth = True
            # Uniform fresh green grass-light matching ENV-ISLAND (no checkerboard cells)
            _assign_bm_face_token(bm, f, "grass-light", uv_layer)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new("Island_GrassPlayable")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("Island_GrassPlayable", mesh)
    col.objects.link(obj)
    obj.data.materials.append(get_or_create_palette_material())
    set_smooth(obj, True)
    return obj


def _build_shore_and_cliffs(
    w: float,
    d: float,
    wf_x: float,
    lod: int,
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Build smooth stylized overhanging grass lip, layered warm brown-grey cliffs, and gentle sand beach."""
    n_ring = 220 if lod == 0 else 120
    cx, cy = w * 0.5, d * 0.5

    # Layered cliff profile:
    # (margin_frac, extra_out_m, z_m, token, strata_ripple_amp)
    # Includes overhanging grass turf lip draping over warm brown-grey terraced rock ledges -> gentle sand beach
    if lod == 0:
        profile = [
            (0.00, 0.00, 0.00, "grass-light", 0.00),
            (0.55, 0.00, -0.02, "grass-light", 0.00),
            (0.92, 0.00, -0.05, "grass-light", 0.01),
            (1.03, 0.08, -0.14, "grass-light-lo", 0.03),   # Soft overhanging grass edge
            (1.04, 0.10, -0.34, "grass-dark-hi", 0.04),    # Grass lip draping down cliff top
            (1.01, 0.04, -0.44, "cliff-dark", 0.06),       # Subtle undercut shadow under grass lip
            (1.04, 0.24, -0.82, "cliff-light", 0.16),      # Upper warm rock ledge
            (1.07, 0.40, -1.28, "cliff", 0.20),            # Upper cliff face
            (1.06, 0.36, -1.42, "cliff-dark", 0.14),       # Mid-cliff strata crease
            (1.11, 0.68, -1.78, "cliff-light", 0.18),      # Lower warm rock terrace
            (1.15, 0.96, -2.26, "cliff", 0.16),            # Lower cliff slope
            (1.17, 1.18, -2.48, "cliff-dark", 0.08),       # Cliff toe meeting sand
            (1.22, 1.95, -2.64, "sand-light", 0.04),       # Dry warm beach top
            (1.26, 3.05, -2.84, "sand", 0.03),             # Mid beach slope
            (1.30, 4.15, -3.04, "sand-dark", 0.02),        # Wet sand at waterline (Z ~ -3.0)
            (1.34, 5.15, -3.38, "sand-dark", 0.01),        # Submerged sand apron
            (1.37, 5.80, -3.65, "sea-shallow", 0.00),
        ]
    else:
        profile = [
            (0.00, 0.00, 0.00, "grass-light", 0.00),
            (0.75, 0.00, -0.04, "grass-light", 0.00),
            (1.03, 0.08, -0.26, "grass-dark-hi", 0.03),
            (1.04, 0.24, -0.88, "cliff-light", 0.14),
            (1.09, 0.56, -1.68, "cliff", 0.15),
            (1.16, 1.08, -2.45, "cliff-dark", 0.08),
            (1.25, 2.55, -2.76, "sand", 0.03),
            (1.31, 4.25, -3.08, "sand-dark", 0.02),
            (1.36, 5.60, -3.60, "sea-shallow", 0.00),
        ]

    bm = bmesh.new()
    uv_layer = _get_uv_layer(bm)

    rings: list[list[bmesh.types.BMVert]] = []

    for r_idx, (frac, extra_out, z_base, _, ripple_amp) in enumerate(profile):
        ring_verts: list[bmesh.types.BMVert] = []
        for i in range(n_ring):
            t = i / n_ring
            rx, ry, nx_e, ny_e = _perimeter_point_rect(t, w, d)
            rad_v = Vector((rx - cx, ry - cy))
            if rad_v.length > 1e-5:
                rad_v.normalize()
            edge_dx = min(rx, w - rx)
            edge_dy = min(ry, d - ry)
            corner_factor = max(0.0, 1.0 - min(edge_dx, edge_dy) / 3.4)
            dir_v = Vector((nx_e, ny_e)).lerp(rad_v, 0.36 + 0.54 * corner_factor).normalized()

            margin = _organic_margin(rx, ry, w, d, wf_x)
            cove = _cove_factor(rx, ry, wf_x)

            # Beach widens naturally around the island, staying smooth in front of the waterfall cove
            beach_wave = 0.55 * math.sin(t * math.tau * 4.0 + 0.7) + 0.35 * math.cos(t * math.tau * 7.0)
            extra_scaled = extra_out * (1.0 + 0.16 * beach_wave) if extra_out > 1.2 else extra_out

            # Smooth organic cliff strata modulation (no sharp faceted spikes)
            cliff_mod = (
                0.60 * math.sin(t * math.tau * 9.0 + r_idx * 0.45)
                + 0.40 * math.cos(t * math.tau * 15.0 - r_idx * 0.65)
            ) * ripple_amp * (1.0 - 0.7 * cove)

            dist = margin * frac + extra_scaled + cliff_mod
            corner_pull = corner_factor * 0.55 * min(1.0, frac) if frac > 0.2 else 0.0
            px = rx + dir_v.x * max(0.0, dist - corner_pull)
            py = ry + dir_v.y * max(0.0, dist - corner_pull)

            pz = z_base
            if r_idx >= 3 and z_base > -2.5:
                # Soft natural vertical wave on cliff strata & grass lip
                pz += 0.07 * math.sin(t * math.tau * 8.0 + r_idx * 0.5) * (1.0 - 0.6 * cove)
                # Deeper smooth channel at the waterfall lip
                if cove > 0.01 and z_base > -0.5:
                    pz -= 0.10 * cove

            ring_verts.append(bm.verts.new((px, py, pz)))
        rings.append(ring_verts)

    for r_idx in range(len(rings) - 1):
        base_tok = profile[r_idx + 1][3]
        for i in range(n_ring):
            j = (i + 1) % n_ring
            v00 = rings[r_idx][i]
            v01 = rings[r_idx][j]
            v11 = rings[r_idx + 1][j]
            v10 = rings[r_idx + 1][i]
            f = bm.faces.new((v00, v01, v11, v10))
            f.smooth = True
            _assign_bm_face_token(bm, f, base_tok, uv_layer)

    # Close underside watertight
    bottom_ring = rings[-1]
    center_bot = bm.verts.new((cx, cy, -3.75))
    for i in range(n_ring):
        j = (i + 1) % n_ring
        f = bm.faces.new((bottom_ring[j], bottom_ring[i], center_bot))
        f.smooth = False
        _assign_bm_face_token(bm, f, "sea-deep", uv_layer)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new("Island_ShoreCliffs")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("Island_ShoreCliffs", mesh)
    col.objects.link(obj)
    obj.data.materials.append(get_or_create_palette_material())
    set_smooth(obj, True)
    return obj


def _build_waterfall(
    wf_x: float,
    lod: int,
    col: bpy.types.Collection,
) -> list[bpy.types.Object]:
    """Build recessed waterfall stream tucked inside the front-left cliff notch + compact splash pool."""
    objs: list[bpy.types.Object] = []
    cols_u = 16 if lod == 0 else 8
    rows_v = 20 if lod == 0 else 10

    # At x = wf_x on south edge (y = 0), cliff lip is around y ~ -1.8 m, cliff foot meets sand
    # around y ~ -3.2 m (Z ~ -2.55 m), and sand beach extends out to y ~ -6.0 m.
    # Waterfall hugs the recessed cliff face from y = -1.55 m down to splash pool at y = -3.55 m (well inside beach!).
    bm = bmesh.new()
    uv_layer = _get_uv_layer(bm)

    grid_v: list[list[bmesh.types.BMVert]] = []
    for iv in range(rows_v + 1):
        v = iv / rows_v
        y = -1.55 - 1.95 * (v ** 0.85)
        z = -0.04 - 2.54 * (v ** 1.38)
        # Width 1.55 m at lip widening softly to 1.85 m at pool (within 1.5-2.0 m spec)
        half_w = 0.76 + 0.16 * v
        row: list[bmesh.types.BMVert] = []
        for iu in range(cols_u + 1):
            u = (iu / cols_u) * 2.0 - 1.0  # -1..+1
            x = wf_x + u * half_w
            bulge = 0.14 * (1.0 - u * u)
            row.append(bm.verts.new((x, y - bulge, z + bulge * 0.40)))
        grid_v.append(row)

    for iv in range(rows_v):
        v_mid = (iv + 0.5) / rows_v
        for iu in range(cols_u):
            f = bm.faces.new(
                (grid_v[iv][iu], grid_v[iv][iu + 1], grid_v[iv + 1][iu + 1], grid_v[iv + 1][iu])
            )
            f.smooth = True
            is_edge = iu == 0 or iu == cols_u - 1
            if v_mid > 0.84 or is_edge:
                tok = "foam"
            else:
                tok = "sea-shallow"
            _assign_bm_face_token(bm, f, tok, uv_layer)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new("Island_WaterfallStream")
    bm.to_mesh(mesh)
    bm.free()
    stream_obj = bpy.data.objects.new("Island_WaterfallStream", mesh)
    col.objects.link(stream_obj)
    stream_obj.data.materials.append(get_or_create_palette_material())
    set_smooth(stream_obj, True)
    objs.append(stream_obj)

    # Compact shallow turquoise splash basin nestled right at the cliff foot (well inside sand beach)
    u_seg = 18 if lod == 0 else 10
    v_seg = 12 if lod == 0 else 6
    objs.append(
        make_sphere(
            "WF_SplashPool",
            radius=1.35,
            uv_segments=u_seg,
            uv_rings=v_seg,
            location=(wf_x, -3.72, -2.62),
            scale=(1.20, 0.78, 0.14),
            token="sea-shallow",
            collection=col,
        )
    )

    # Smooth white foam puffs at waterfall impact base (zero faceting)
    foam_puffs = [
        (wf_x, -3.48, -2.42, (0.78, 0.54, 0.38)),
        (wf_x - 0.62, -3.60, -2.48, (0.54, 0.45, 0.30)),
        (wf_x + 0.62, -3.58, -2.48, (0.56, 0.45, 0.30)),
        (wf_x - 0.25, -3.86, -2.52, (0.48, 0.40, 0.24)),
        (wf_x + 0.28, -3.88, -2.52, (0.50, 0.42, 0.24)),
    ]
    if lod == 1:
        foam_puffs = foam_puffs[:3]
    for idx, (fx, fy, fz, sc) in enumerate(foam_puffs):
        objs.append(
            make_sphere(
                f"WF_Foam_{idx}",
                radius=0.48,
                uv_segments=u_seg,
                uv_rings=v_seg,
                location=(fx, fy, fz),
                scale=sc,
                token="foam",
                collection=col,
            )
        )
    return objs


def _add_wall_segment(
    parts: list[bpy.types.Object],
    col: bpy.types.Collection,
    prefix: str,
    p0: tuple[float, float],
    p1: tuple[float, float],
    lod: int,
    outward_sign: float = 1.0,
) -> None:
    """Build a B2 brick fortress wall segment between p0 and p1 with running-bond bricks & merlons."""
    x0, y0 = p0
    x1, y1 = p1
    dx, dy = x1 - x0, y1 - y0
    length = math.hypot(dx, dy)
    if length < 0.4:
        return
    rot_z = math.atan2(dy, dx)
    ux, uy = dx / length, dy / length
    nx, ny = -uy * outward_sign, ux * outward_sign

    mid_x = (x0 + x1) * 0.5
    mid_y = (y0 + y1) * 0.5
    wall_thick = 0.88
    plinth_h = BRICK_HEIGHT  # 0.24 m
    courses = 6 if lod == 0 else 4
    course_h = (6 * BRICK_HEIGHT) / courses
    wall_top_z = plinth_h + 6 * BRICK_HEIGHT  # 1.68 m

    # 1. Solid inner core
    parts.append(
        make_box(
            f"{prefix}_Core",
            size=(length, wall_thick - 0.08, wall_top_z),
            location=(mid_x, mid_y, wall_top_z * 0.5),
            rotation=(0.0, 0.0, rot_z),
            bevel=0.0,
            segments=1,
            token="rock-shadow",
            collection=col,
        )
    )

    # 2. Stepped stone plinth
    parts.append(
        make_box(
            f"{prefix}_Plinth",
            size=(length + 0.04, wall_thick + 0.16, plinth_h),
            location=(mid_x, mid_y, plinth_h * 0.5),
            rotation=(0.0, 0.0, rot_z),
            bevel=0.014 if lod == 0 else 0.0,
            segments=1,
            token="rock-dark",
            collection=col,
        )
    )

    # 3. Running-bond B2 brick masonry
    brick_len = 1.50 if lod == 0 else 2.00
    tokens = ("rock", "rock-light", "rock", "rock-dark", "rock")
    bevel_w = 0.012 if lod == 0 else 0.010

    for r in range(courses):
        zc = plinth_h + (r + 0.5) * course_h
        stagger = (brick_len * 0.5) if (r % 2 == 1) else 0.0
        s = -stagger
        ci = 0
        while s < length - 0.05:
            s0 = max(0.0, s)
            s1 = min(length, s + brick_len)
            bw = s1 - s0
            if bw > 0.18:
                sc = (s0 + s1) * 0.5
                wx = x0 + ux * sc
                wy = y0 + uy * sc
                tok = tokens[(r * 3 + ci * 2) % len(tokens)]
                parts.append(
                    make_box(
                        f"{prefix}_Brk_r{r}_c{ci}",
                        size=(bw - 0.016, wall_thick + 0.02, course_h - 0.014),
                        location=(wx, wy, zc),
                        rotation=(0.0, 0.0, rot_z),
                        bevel=bevel_w,
                        segments=1,
                        token=tok,
                        collection=col,
                    )
                )
            s += brick_len
            ci += 1

    # 4. Top walkway plate
    cap_h = PLATE_HEIGHT * 1.5  # 0.12 m
    parts.append(
        make_box(
            f"{prefix}_Cap",
            size=(length + 0.04, wall_thick + 0.14, cap_h),
            location=(mid_x, mid_y, wall_top_z + cap_h * 0.5),
            rotation=(0.0, 0.0, rot_z),
            bevel=0.012 if lod == 0 else 0.0,
            segments=1,
            token="rock-light",
            collection=col,
        )
    )

    # 5. Battlement merlons with sparse B2 studs
    merlon_z = wall_top_z + cap_h
    merlon_step = 1.60
    merlon_w = 0.80
    merlon_d = 0.40
    merlon_h = 0.40
    n_merlons = max(1, int(length // merlon_step))
    actual_step = length / n_merlons
    out_offset = (wall_thick + 0.14 - merlon_d) * 0.5

    for m in range(n_merlons):
        sc = (m + 0.5) * actual_step
        mx = x0 + ux * sc + nx * out_offset
        my = y0 + uy * sc + ny * out_offset
        studs_spec = [(0, 0), (3, 0)] if (lod == 0 and m % 2 == 0) else "none"
        parts.append(
            brick(
                f"{prefix}_Merlon_{m}",
                w=merlon_w / STUD_UNIT,
                d=merlon_d / STUD_UNIT,
                h=merlon_h / BRICK_HEIGHT,
                studs=studs_spec,
                location=(mx, my, merlon_z),
                rotation=(0.0, 0.0, rot_z),
                bevel=0.012 if lod == 0 else 0.0,
                token="rock-light" if m % 2 == 0 else "rock",
                collection=col,
            )
        )


def _add_corner_tower(
    parts: list[bpy.types.Object],
    col: bpy.types.Collection,
    name: str,
    center: tuple[float, float],
    lod: int,
) -> None:
    """Build a B2 brick corner fortress tower with stepped plinth, masonry body, and battlements."""
    cx, cy = center
    bevel_w = 0.014 if lod == 0 else 0.0

    parts.append(
        make_box(
            f"{name}_Base",
            size=(2.60, 2.60, 0.36),
            location=(cx, cy, 0.18),
            bevel=bevel_w,
            segments=1,
            token="rock-dark",
            collection=col,
        )
    )

    tiers = 5 if lod == 0 else 3
    tier_h = 2.24 / tiers
    tokens = ("rock", "rock-light", "rock-dark", "rock")
    for t in range(tiers):
        zt = 0.36 + (t + 0.5) * tier_h
        parts.append(
            make_box(
                f"{name}_Tier_{t}",
                size=(2.20, 2.20, tier_h - 0.014),
                location=(cx, cy, zt),
                bevel=bevel_w,
                segments=1,
                token=tokens[t % len(tokens)],
                collection=col,
            )
        )

    parts.append(
        make_box(
            f"{name}_Crown",
            size=(2.60, 2.60, 0.24),
            location=(cx, cy, 2.72),
            bevel=bevel_w,
            segments=1,
            token="rock-light",
            collection=col,
        )
    )

    merlon_z = 2.84
    offsets = [
        (-1.0, -1.0), (0.0, -1.0), (1.0, -1.0),
        (1.0, 0.0), (1.0, 1.0),
        (0.0, 1.0), (-1.0, 1.0), (-1.0, 0.0),
    ]
    for idx, (ox, oy) in enumerate(offsets):
        studs_spec = "corners" if (lod == 0 and idx % 2 == 0) else "none"
        parts.append(
            brick(
                f"{name}_Merlon_{idx}",
                w=3,
                d=3,
                h=2,
                studs=studs_spec,
                location=(cx + ox, cy + oy, merlon_z),
                bevel=0.012 if lod == 0 else 0.0,
                token="rock-light" if idx % 2 == 0 else "rock",
                collection=col,
            )
        )


def build_island_base(
    name: str = "SM_Env_IslandBase_LOD0",
    lod: int = 0,
    clear: bool = True,
) -> bpy.types.Object:
    """Construct SM_Env_IslandBase_LOD0 (lod=0) or SM_Env_IslandBase_LOD1 (lod=1) from config JSON."""
    if clear:
        clear_scene()

    island_cfg = load_island_config()
    combat_cfg = load_combat_layout("standard")

    w = island_cfg["width_m"]  # 32.0 m
    d = island_cfg["depth_m"]  # 20.0 m
    _, gate_y = combat_cfg["waypoints_m"][0]  # (0.0, 5.0) m
    wf_x = WATERFALL_X

    col = ensure_collection(f"{name}_Col")
    parts: list[bpy.types.Object] = []

    # 1. Playable flat grass grid [0, w] x [0, d] at Z = 0.0
    subdiv = 2 if lod == 0 else 1
    parts.append(_build_playable_grass(w, d, subdiv_per_m=subdiv, col=col))

    # 2. Smooth stylized overhanging grass lip, layered warm cliffs, and sand beach
    parts.append(_build_shore_and_cliffs(w, d, wf_x=wf_x, lod=lod, col=col))

    # 3. Recessed waterfall stream + compact splash pool inside cliff notch
    parts.extend(_build_waterfall(wf_x=wf_x, lod=lod, col=col))

    # 4. B2 brick fortress perimeter walls strictly outside [0, w] x [0, d]
    wall_pad = 0.65
    wx0, wy0 = -wall_pad, -wall_pad
    wx1, wy1 = w + wall_pad, d + wall_pad
    tower_half = 1.15

    _add_wall_segment(parts, col, "Wall_South", (wx0 + tower_half, wy0), (wx1 - tower_half, wy0), lod, outward_sign=-1.0)
    _add_wall_segment(parts, col, "Wall_East", (wx1, wy0 + tower_half), (wx1, wy1 - tower_half), lod, outward_sign=-1.0)
    _add_wall_segment(parts, col, "Wall_North", (wx1 - tower_half, wy1), (wx0 + tower_half, wy1), lod, outward_sign=-1.0)

    gate_half = GATE_OPENING_WIDTH_M * 0.5
    gate_y0 = max(wy0 + tower_half, gate_y - gate_half)
    gate_y1 = min(wy1 - tower_half, gate_y + gate_half)
    _add_wall_segment(parts, col, "Wall_West_South", (wx0, gate_y0), (wx0, wy0 + tower_half), lod, outward_sign=-1.0)
    _add_wall_segment(parts, col, "Wall_West_North", (wx0, wy1 - tower_half), (wx0, gate_y1), lod, outward_sign=-1.0)

    _add_corner_tower(parts, col, "Tower_SW", (wx0, wy0), lod)
    _add_corner_tower(parts, col, "Tower_SE", (wx1, wy0), lod)
    _add_corner_tower(parts, col, "Tower_NE", (wx1, wy1), lod)
    _add_corner_tower(parts, col, "Tower_NW", (wx0, wy1), lod)

    island_obj = join_objects(
        parts,
        name=name,
        pivot="origin",
        apply_transform=True,
        material_name="M_Palette_Main",
    )
    return island_obj


def _parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description="Build single SM_Env_IslandBase.fbx containing _LOD0 & _LOD1")
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT_DIR, help="Output directory or FBX path")
    return parser.parse_args(argv)


def main(out_path: Optional[Path] = None) -> dict:
    args = _parse_args() if out_path is None else None
    target = Path(out_path) if out_path is not None else args.out
    fbx_out = resolve_fbx_out(target, "SM_Env_IslandBase.fbx")

    clear_scene()
    obj_lod0 = build_island_base("SM_Env_IslandBase_LOD0", lod=0, clear=False)
    obj_lod1 = build_island_base("SM_Env_IslandBase_LOD1", lod=1, clear=False)

    info_lod0 = check_budget(obj_lod0, "island", enforce_min=True)
    info_lod1 = stats(obj_lod1)
    ratio = info_lod1["tris"] / max(1, info_lod0["tris"])
    print(f"LOD0 tris={info_lod0['tris']} verts={info_lod0['verts']} mats={info_lod0['materials']}")
    print(f"LOD1 tris={info_lod1['tris']} verts={info_lod1['verts']} mats={info_lod1['materials']} ({ratio * 100:.1f}% of LOD0)")

    # Export BOTH _LOD0 and _LOD1 into a single FBX so Unity ArtImportPostprocessor builds an LODGroup
    export_fbx([obj_lod0, obj_lod1], fbx_out, kind="static", budget_kind="island")
    return {"lod0": info_lod0, "lod1": info_lod1, "ratio": ratio}


if __name__ == "__main__":
    main()
