"""Build Monster Entry Gate (SM_Env_Gate) for Dao Tri Thuc (V2 — with side towers & horned monster head).

Matches ENV-ISLAND & ENV-KIT-TERRAIN (after CL-1 review round 1):
- Dimensions: width ~3.6 m, height ~4.2 m (to horn tips), pivot at bottom-center (0, 0, 0)
- Archway clearance 2.0 m wide x 2.35 m tall matching pathCorridorMm
- Two flanking B2 brick fortress side towers with stepped plinths, buttresses, and crenellations
- Sculpted B2 brick monster head centerpiece above the arch: brow ridges, recessed glowing eyes,
  snout, hanging stone fangs framing the arch, and twin curved segmented horns (visible both sides)
- Facing -Y in Blender (+Z in Unity); placed at (0, 5.0, 0) with rot_z = +90 deg so gate faces +X into island
- Budget (P-34 rev 2): building 3,000-12,000 tris (< 8k -> no LOD1 needed), 1 material (M_Palette_Main)

Usage (headless):
    blender --background --factory-startup --python tools/blender/models/environment/gate.py -- \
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

from config_loader import resolve_fbx_out
from lib import (
    BRICK_HEIGHT,
    brick,
    check_budget,
    clear_scene,
    ensure_collection,
    export_fbx,
    join_objects,
    make_box,
    make_wedge,
)

DEFAULT_OUT_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "Models" / "Environment"

GATE_WIDTH_M = 3.60
GATE_DEPTH_M = 1.40
ARCH_OPENING_W = 2.00
ARCH_SPRING_Z = 1.48
ARCH_RADIUS = ARCH_OPENING_W * 0.5  # 1.00 m -> arch crown at Z = 2.48 m


def _add_tower_masonry(
    parts: list[bpy.types.Object],
    col: bpy.types.Collection,
    side_lbl: str,
    cx: float,
    w_m: float,
    d_m: float,
    z_start: float,
    z_end: float,
) -> None:
    """Build running-bond B2 stone masonry courses for one flanking gate tower."""
    h = z_end - z_start
    rows = 10
    row_h = h / rows
    tokens = ("rock", "rock-light", "rock", "rock-dark", "rock")

    for r in range(rows):
        zc = z_start + (r + 0.5) * row_h
        if r % 2 == 0:
            splits = [(-0.22 * w_m, 0.56 * w_m), (0.28 * w_m, 0.44 * w_m)]
        else:
            splits = [(-0.28 * w_m, 0.44 * w_m), (0.22 * w_m, 0.56 * w_m)]
        for ci, (ox, bw) in enumerate(splits):
            tok = tokens[(r * 3 + ci) % len(tokens)]
            parts.append(
                make_box(
                    f"Gate_{side_lbl}_Brk_r{r}_c{ci}",
                    size=(bw - 0.014, d_m, row_h - 0.014),
                    location=(cx + ox, 0.0, zc),
                    bevel=0.012,
                    segments=1,
                    token=tok,
                    collection=col,
                )
            )


def _add_monster_head_and_horns(
    parts: list[bpy.types.Object],
    col: bpy.types.Collection,
) -> None:
    """Build B2 brick horned monster head centerpiece crowning the arch (matches ENV-ISLAND)."""
    # Main skull / head block above arch (Z: 2.58..3.52 m, centered X=0)
    parts.append(
        make_box(
            "Gate_Monster_Skull",
            size=(1.56, GATE_DEPTH_M + 0.22, 0.86),
            location=(0.0, 0.0, 3.06),
            bevel=0.020,
            segments=1,
            token="rock",
            collection=col,
        )
    )
    # Upper cranium ridge (stepped B2 brick crown)
    parts.append(
        make_box(
            "Gate_Monster_Cranium",
            size=(1.22, GATE_DEPTH_M + 0.14, 0.30),
            location=(0.0, 0.0, 3.58),
            bevel=0.018,
            segments=1,
            token="rock-light",
            collection=col,
        )
    )
    # Center crest fin on top of skull
    parts.append(
        make_box(
            "Gate_Monster_Crest",
            size=(0.30, GATE_DEPTH_M + 0.24, 0.22),
            location=(0.0, 0.0, 3.78),
            bevel=0.014,
            segments=1,
            token="rock-dark",
            collection=col,
        )
    )

    # Sculpt facial features on BOTH front (-Y, facing into island when rotated) and back (+Y)
    for face_lbl, fsign in (("F", -1.0), ("B", 1.0)):
        face_y = fsign * (GATE_DEPTH_M * 0.5 + 0.12)

        # Heavy protruding snout / upper jaw bridge
        parts.append(
            make_box(
                f"Gate_Monster_Snout_{face_lbl}",
                size=(1.18, 0.28, 0.34),
                location=(0.0, face_y + fsign * 0.10, 2.74),
                bevel=0.018,
                segments=1,
                token="rock-light",
                collection=col,
            )
        )
        # Two dark recessed nostrils on snout
        for n_lbl, nx in (("L", -0.24), ("R", 0.24)):
            parts.append(
                make_box(
                    f"Gate_Monster_Nostril_{face_lbl}_{n_lbl}",
                    size=(0.14, 0.08, 0.12),
                    location=(nx, face_y + fsign * 0.22, 2.76),
                    bevel=0.008,
                    segments=1,
                    token="chimney-dark",
                    collection=col,
                )
            )

        # Angry angled brow ridges + dark recessed eye sockets + glowing monster eyes
        for side_lbl, s in (("L", -1.0), ("R", 1.0)):
            # Angled brow brick
            parts.append(
                make_box(
                    f"Gate_Monster_Brow_{face_lbl}_{side_lbl}",
                    size=(0.56, 0.22, 0.18),
                    location=(s * 0.42, face_y + fsign * 0.08, 3.30),
                    rotation=(0.0, s * math.radians(14.0), 0.0),
                    bevel=0.014,
                    segments=1,
                    token="rock-light",
                    collection=col,
                )
            )
            # Dark eye socket
            parts.append(
                make_box(
                    f"Gate_Monster_EyeSocket_{face_lbl}_{side_lbl}",
                    size=(0.36, 0.12, 0.22),
                    location=(s * 0.40, face_y + fsign * 0.02, 3.08),
                    bevel=0.008,
                    segments=1,
                    token="chimney-dark",
                    collection=col,
                )
            )
            # Glowing purple eye core (`magic-glow`)
            parts.append(
                make_box(
                    f"Gate_Monster_Eye_{face_lbl}_{side_lbl}",
                    size=(0.18, 0.09, 0.11),
                    location=(s * 0.40, face_y + fsign * 0.06, 3.07),
                    bevel=0.006,
                    segments=1,
                    token="magic-glow",
                    collection=col,
                )
            )

        # 4 sharp hanging stone fangs along upper jaw framing the archway opening
        fang_specs = [
            (-0.62, 0.18, 0.34),
            (-0.24, 0.14, 0.24),
            (0.24, 0.14, 0.24),
            (0.62, 0.18, 0.34),
        ]
        for fi, (fx, fw, fh) in enumerate(fang_specs):
            parts.append(
                make_box(
                    f"Gate_Monster_Fang_{face_lbl}_{fi}",
                    size=(fw, 0.16, fh),
                    location=(fx, face_y + fsign * 0.06, 2.54 - fh * 0.45),
                    bevel=0.014,
                    segments=1,
                    token="wall-light",
                    collection=col,
                )
            )

    # Twin curved segmented B2 brick horns sweeping outward & upward to Z ~ 4.20 m
    for side_lbl, s in (("L", -1.0), ("R", 1.0)):
        horn_segs = [
            # (x, z, w, d, h, rot_y_deg, token)
            (s * 0.86, 3.38, 0.36, 0.36, 0.34, -s * 42.0, "rock-dark"),
            (s * 1.12, 3.60, 0.30, 0.30, 0.36, -s * 24.0, "rock-light"),
            (s * 1.24, 3.88, 0.23, 0.23, 0.34, -s * 6.0, "wall"),
            (s * 1.22, 4.10, 0.15, 0.15, 0.24, s * 10.0, "wall-light"),
        ]
        for hi, (hx, hz, hw, hd, hh, ry_deg, tok) in enumerate(horn_segs):
            parts.append(
                make_box(
                    f"Gate_Monster_Horn_{side_lbl}_{hi}",
                    size=(hw, hd, hh),
                    location=(hx, 0.0, hz),
                    rotation=(0.0, math.radians(ry_deg), 0.0),
                    bevel=0.014,
                    segments=1,
                    token=tok,
                    collection=col,
                )
            )


def build_gate(name: str = "SM_Env_Gate", clear: bool = True) -> bpy.types.Object:
    """Construct SM_Env_Gate (~3.6 x 4.2 m) with flanking towers & horned monster head, 1 material."""
    if clear:
        clear_scene()

    col = ensure_collection(f"{name}_Col")
    parts: list[bpy.types.Object] = []

    pillar_w = (GATE_WIDTH_M - ARCH_OPENING_W) * 0.5  # 0.80 m each flanking tower
    pillar_cx = (ARCH_OPENING_W + pillar_w) * 0.5     # +/- 1.40 m

    # 1. Two flanking B2 brick fortress side towers (Z: 0.00..3.60 m)
    for side_lbl, sign in (("L", -1.0), ("R", 1.0)):
        px = sign * pillar_cx
        # Stepped tower plinth
        parts.append(
            make_box(
                f"Gate_Plinth_{side_lbl}",
                size=(pillar_w + 0.14, GATE_DEPTH_M + 0.24, 0.36),
                location=(px, 0.0, 0.18),
                bevel=0.014,
                segments=1,
                token="rock-dark",
                collection=col,
            )
        )
        # Front & back fortress buttresses
        for face_lbl, fy, rz in (("F", -(GATE_DEPTH_M * 0.5 + 0.08), 0.0), ("B", (GATE_DEPTH_M * 0.5 + 0.08), math.pi)):
            parts.append(
                make_wedge(
                    f"Gate_Buttress_{side_lbl}_{face_lbl}",
                    size=(pillar_w * 0.68, 0.26, 1.05),
                    location=(px, fy, 0.36),
                    rotation=(0.0, 0.0, rz),
                    bevel=0.012,
                    segments=1,
                    token="rock",
                    collection=col,
                )
            )
        # Masonry tower shaft (Z: 0.36..3.08 m)
        _add_tower_masonry(parts, col, side_lbl, px, pillar_w, GATE_DEPTH_M, 0.36, 3.08)

        # Tower overhang cornice (Z: 3.08..3.32 m)
        parts.append(
            make_box(
                f"Gate_TowerCrown_{side_lbl}",
                size=(pillar_w + 0.16, GATE_DEPTH_M + 0.20, 0.24),
                location=(px, 0.0, 3.20),
                bevel=0.014,
                segments=1,
                token="rock-light",
                collection=col,
            )
        )
        # 4 corner merlons on each side tower (Z: 3.32..3.64 m)
        for mx_s in (-1.0, 1.0):
            for my_s in (-1.0, 1.0):
                parts.append(
                    brick(
                        f"Gate_TowerMerlon_{side_lbl}_{mx_s}_{my_s}",
                        w=1.8,
                        d=1.8,
                        h=1.35,
                        studs=[(0, 0)] if (mx_s * sign > 0) else "none",
                        location=(px + mx_s * 0.30, my_s * 0.58, 3.32),
                        bevel=0.011,
                        token="rock-light" if mx_s * my_s > 0 else "rock",
                        collection=col,
                    )
                )

    # 2. Archway shoulders (outside R = 1.0 m) + 11 arched stone voussoirs
    for side_lbl, sign in (("L", -1.0), ("R", 1.0)):
        parts.append(
            make_box(
                f"Gate_ArchShoulder_{side_lbl}",
                size=(0.30, GATE_DEPTH_M - 0.08, 0.42),
                location=(sign * 1.04, 0.0, 2.34),
                bevel=0.010,
                segments=1,
                token="rock-dark",
                collection=col,
            )
        )

    n_voussoirs = 11
    for i in range(n_voussoirs):
        t = (i + 0.5) / n_voussoirs
        ang = math.pi * (1.0 - t)
        r_mid = ARCH_RADIUS + 0.14
        vx = math.cos(ang) * r_mid
        vz = ARCH_SPRING_Z + math.sin(ang) * r_mid
        rot_y = (math.pi * 0.5) - ang
        is_keystone = i == n_voussoirs // 2
        vw = 0.34 if is_keystone else 0.31
        vh = 0.34 if is_keystone else 0.26
        vd = GATE_DEPTH_M + (0.12 if is_keystone else 0.06)
        parts.append(
            make_box(
                f"Gate_Voussoir_{i}",
                size=(vw, vd, vh),
                location=(vx, 0.0, vz),
                rotation=(0.0, rot_y, 0.0),
                bevel=0.012,
                segments=1,
                token="rock-light" if is_keystone or i % 2 == 0 else "rock-dark",
                collection=col,
            )
        )

    # 3. Dark recessed arch shadow + raised iron portcullis grille
    parts.append(
        make_box(
            "Gate_ArchShadowTop",
            size=(ARCH_OPENING_W + 0.06, GATE_DEPTH_M - 0.24, 0.28),
            location=(0.0, 0.0, 2.46),
            bevel=0.0,
            segments=1,
            token="chimney-dark",
            collection=col,
        )
    )
    for bi, bx in enumerate((-0.72, -0.36, 0.0, 0.36, 0.72)):
        bar_h = 0.85 if abs(bx) < 0.5 else 0.65
        parts.append(
            make_box(
                f"Gate_Portcullis_V{bi}",
                size=(0.065, 0.08, bar_h),
                location=(bx, 0.0, 2.00),
                bevel=0.006,
                segments=1,
                token="metal-dark",
                collection=col,
            )
        )
    for hi, hz in enumerate((1.70, 2.02)):
        parts.append(
            make_box(
                f"Gate_Portcullis_H{hi}",
                size=(ARCH_OPENING_W - 0.08, 0.09, 0.065),
                location=(0.0, 0.0, hz),
                bevel=0.006,
                segments=1,
                token="metal-dark",
                collection=col,
            )
        )

    # 4. Hanging dark-metal chains on both front & back side towers
    for face_lbl, fy in (("F", -(GATE_DEPTH_M * 0.5 + 0.05)), ("B", (GATE_DEPTH_M * 0.5 + 0.05))):
        for side_lbl, sign in (("L", -1.0), ("R", 1.0)):
            cx = sign * pillar_cx
            parts.append(
                make_box(
                    f"Gate_ChainMount_{face_lbl}_{side_lbl}",
                    size=(0.22, 0.10, 0.22),
                    location=(cx, fy, 2.48),
                    bevel=0.008,
                    segments=1,
                    token="metal-dark",
                    collection=col,
                )
            )
            for li in range(4):
                lz = 2.27 - li * 0.22
                parts.append(
                    make_box(
                        f"Gate_ChainLink_{face_lbl}_{side_lbl}_{li}",
                        size=(0.12 if li % 2 == 0 else 0.07, 0.07 if li % 2 == 0 else 0.12, 0.18),
                        location=(cx, fy, lz),
                        bevel=0.006,
                        segments=1,
                        token="metal-dark",
                        collection=col,
                    )
                )

    # 5. Horned B2 brick monster head centerpiece crowning the gate arch
    _add_monster_head_and_horns(parts, col)

    gate_obj = join_objects(
        parts,
        name=name,
        pivot="bottom_center",
        apply_transform=True,
        material_name="M_Palette_Main",
    )
    return gate_obj


def _parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description="Build SM_Env_Gate FBX")
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT_DIR, help="Output directory or FBX path")
    return parser.parse_args(argv)


def main(out_path: Optional[Path] = None) -> dict:
    args = _parse_args() if out_path is None else None
    target = Path(out_path) if out_path is not None else args.out
    fbx_out = resolve_fbx_out(target, "SM_Env_Gate.fbx")

    obj = build_gate("SM_Env_Gate", clear=True)
    info = check_budget(obj, "building", enforce_min=False)
    export_fbx(obj, fbx_out, kind="static", budget_kind="building")
    return info


if __name__ == "__main__":
    main()
