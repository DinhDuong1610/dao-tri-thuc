"""Build Robot Placement Pedestal (SM_Env_Pedestal) for Dao Tri Thuc.

Matches ENV-KIT-TERRAIN (bottom-left) & ENV-ISLAND (T-121 spec):
- Exact dimensions: 2.0 x 2.0 x 0.45 m, pivot at bottom-center (0, 0, 0)
- Square-octagonal B2 brick stone stepped plinth with sparse corner studs
- Flat top platform for robot placement + recessed circular pad
- Dedicated emissive cyan ring (`select-glow`) assigned to material slot 1 `M_Palette_Main_Emissive`
- Budget (P-34 rev 2): prop <= 2,000 tris (target 1,000-1,600 tris), 2 materials

Usage (headless):
    blender --background --factory-startup --python tools/blender/models/environment/pedestal.py -- \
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

from config_loader import resolve_fbx_out
from lib import (
    PLATE_HEIGHT,
    STUD_UNIT,
    check_budget,
    clear_scene,
    ensure_collection,
    export_fbx,
    join_objects,
    make_box,
    make_cylinder,
    paint,
    plate,
    set_smooth,
)

DEFAULT_OUT_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "Models" / "Environment"


def _make_octagonal_prism(
    name: str,
    width_m: float,
    chamfer_m: float,
    z0: float,
    z1: float,
    bevel: float,
    token: str,
    col: bpy.types.Collection,
    material_name: str = "M_Palette_Main",
    emissive: bool = False,
) -> bpy.types.Object:
    """Create a chamfered square (octagonal) prism centered in X/Y spanning [z0, z1]."""
    hw = width_m * 0.5
    c = min(chamfer_m, hw * 0.85)
    pts_2d = [
        (-hw + c, -hw),
        (hw - c, -hw),
        (hw, -hw + c),
        (hw, hw - c),
        (hw - c, hw),
        (-hw + c, hw),
        (-hw, hw - c),
        (-hw, -hw + c),
    ]
    bm = bmesh.new()
    bot = [bm.verts.new((x, y, z0)) for x, y in pts_2d]
    top = [bm.verts.new((x, y, z1)) for x, y in pts_2d]

    bm.faces.new(list(reversed(bot)))
    bm.faces.new(top)
    n = len(pts_2d)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((bot[i], bot[j], top[j], top[i]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if bevel > 0.0:
        bmesh.ops.bevel(
            bm,
            geom=bm.edges[:],
            offset=bevel,
            offset_type="OFFSET",
            segments=1,
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for f in bm.faces:
        f.smooth = True

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    set_smooth(obj, True)
    paint(obj, token, material_name=material_name, emissive=emissive)
    return obj


def _make_octagonal_glow_ring(
    name: str,
    outer_w: float,
    inner_w: float,
    outer_chamfer: float,
    inner_chamfer: float,
    z0: float,
    z1: float,
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Create hollow octagonal emissive cyan ring (`select-glow`) using M_Palette_Main_Emissive."""
    def oct_pts(w: float, ch: float) -> list[tuple[float, float]]:
        hw = w * 0.5
        c = min(ch, hw * 0.85)
        return [
            (-hw + c, -hw),
            (hw - c, -hw),
            (hw, -hw + c),
            (hw, hw - c),
            (hw - c, hw),
            (-hw + c, hw),
            (-hw, hw - c),
            (-hw, -hw + c),
        ]

    o_pts = oct_pts(outer_w, outer_chamfer)
    i_pts = oct_pts(inner_w, inner_chamfer)
    bm = bmesh.new()
    ob = [bm.verts.new((x, y, z0)) for x, y in o_pts]
    ot = [bm.verts.new((x, y, z1)) for x, y in o_pts]
    ib = [bm.verts.new((x, y, z0)) for x, y in i_pts]
    it = [bm.verts.new((x, y, z1)) for x, y in i_pts]

    n = len(o_pts)
    for k in range(n):
        j = (k + 1) % n
        bm.faces.new((ob[k], ob[j], ot[j], ot[k]))  # outer wall
        bm.faces.new((it[k], it[j], ib[j], ib[k]))  # inner wall
        bm.faces.new((ot[k], ot[j], it[j], it[k]))  # top rim
        bm.faces.new((ib[k], ib[j], ob[j], ob[k]))  # bottom rim

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for f in bm.faces:
        f.smooth = True

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    set_smooth(obj, True)
    paint(obj, "select-glow", material_name="M_Palette_Main_Emissive", emissive=True)
    return obj


def build_pedestal(name: str = "SM_Env_Pedestal", clear: bool = True) -> bpy.types.Object:
    """Construct SM_Env_Pedestal (2.0 x 2.0 x 0.45 m), bottom-center pivot, 2 material slots."""
    if clear:
        clear_scene()

    col = ensure_collection(f"{name}_Col")
    parts: list[bpy.types.Object] = []

    # 1. Square 10x10U baseplate (2.0 x 2.0 m, Z: 0.00..0.08 m) with sparse corner studs (4 studs total)
    parts.append(
        plate(
            "Ped_Baseplate",
            w=10,
            d=10,
            h=1,
            studs="corners",
            location=(0.0, 0.0, 0.0),
            bevel=0.011,
            gap=0.0,
            token="rock-dark",
            collection=col,
        )
    )

    # 2. Lower octagonal stone plinth (1.76 m wide, Z: 0.08..0.20 m)
    parts.append(
        _make_octagonal_prism(
            "Ped_OctLower",
            width_m=1.76,
            chamfer_m=0.36,
            z0=0.08,
            z1=0.20,
            bevel=0.012,
            token="rock",
            col=col,
        )
    )

    # 3. Four mini stair steps on cardinal sides (matches ENV-KIT-TERRAIN bottom-left)
    step_specs = [
        ("S", (0.0, -0.84), 0.0),
        ("N", (0.0, 0.84), math.pi),
        ("E", (0.84, 0.0), math.pi * 0.5),
        ("W", (-0.84, 0.0), -math.pi * 0.5),
    ]
    for lbl, (sx, sy), rz in step_specs:
        # Lower step
        parts.append(
            make_box(
                f"Ped_StepLow_{lbl}",
                size=(0.82, 0.24, 0.11),
                location=(sx, sy, 0.08 + 0.055),
                rotation=(0.0, 0.0, rz),
                bevel=0.009,
                segments=1,
                token="rock-light",
                collection=col,
            )
        )
        # Upper step
        ux = sx * 0.86
        uy = sy * 0.86
        parts.append(
            make_box(
                f"Ped_StepHi_{lbl}",
                size=(0.76, 0.20, 0.12),
                location=(ux, uy, 0.19 + 0.06),
                rotation=(0.0, 0.0, rz),
                bevel=0.009,
                segments=1,
                token="rock",
                collection=col,
            )
        )

    # 4. Upper octagonal stone pedestal body (1.48 m wide, Z: 0.20..0.37 m)
    parts.append(
        _make_octagonal_prism(
            "Ped_OctUpper",
            width_m=1.48,
            chamfer_m=0.30,
            z0=0.20,
            z1=0.37,
            bevel=0.012,
            token="rock-light",
            col=col,
        )
    )

    # 5. Emissive cyan octagonal glow ring (Z: 0.365..0.425 m) -> slot 1: M_Palette_Main_Emissive
    glow_ring = _make_octagonal_glow_ring(
        "Ped_GlowRing",
        outer_w=1.46,
        inner_w=1.24,
        outer_chamfer=0.29,
        inner_chamfer=0.24,
        z0=0.365,
        z1=0.425,
        col=col,
    )

    # 6. Flat top deck plate for robot feet (Z: 0.37..0.442 m)
    parts.append(
        _make_octagonal_prism(
            "Ped_TopDeck",
            width_m=1.26,
            chamfer_m=0.25,
            z0=0.37,
            z1=0.442,
            bevel=0.010,
            token="rock-light",
            col=col,
        )
    )

    # Subtle center robot-placement disc cleanly above top deck (Z = 0.436..0.450 -> exact 0.45 m, no Z-fighting)
    parts.append(
        make_cylinder(
            "Ped_CenterPad",
            radius=0.36,
            depth=0.014,
            vertices=16,
            location=(0.0, 0.0, 0.443),
            bevel=0.003,
            segments=1,
            token="rock",
            collection=col,
        )
    )

    # Join stone parts first (slot 0 = M_Palette_Main), then join with glow_ring (slot 1 = M_Palette_Main_Emissive)
    stone_obj = join_objects(
        parts,
        name=f"{name}_StoneTmp",
        pivot="origin",
        apply_transform=True,
        material_name="M_Palette_Main",
        preserve_materials=False,
    )
    pedestal_obj = join_objects(
        [stone_obj, glow_ring],
        name=name,
        pivot="bottom_center",
        apply_transform=True,
        preserve_materials=True,
    )
    return pedestal_obj


def _parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description="Build SM_Env_Pedestal FBX")
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT_DIR, help="Output directory or FBX path")
    return parser.parse_args(argv)


def main(out_path: Optional[Path] = None) -> dict:
    args = _parse_args() if out_path is None else None
    target = Path(out_path) if out_path is not None else args.out
    fbx_out = resolve_fbx_out(target, "SM_Env_Pedestal.fbx")

    obj = build_pedestal("SM_Env_Pedestal", clear=True)
    info = check_budget(obj, "prop", enforce_min=True)
    print(f"PEDESTAL_MATS={info['material_names']}")
    export_fbx(obj, fbx_out, kind="static", budget_kind="prop")
    return info


if __name__ == "__main__":
    main()
