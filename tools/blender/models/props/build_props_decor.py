"""T-125b — Build ENV-KIT-PROPS (5 props + 2 distant isles + 2 clouds) in Blender.

Creates editable part collections in art/blender/props/Props_Decor.blend,
verifies budgets and outward normals (0 inward faces), and exports 9 Unity FBXs:
  - unity/Assets/_Project/Art/Models/Props/SM_Prop_Fence.fbx
  - unity/Assets/_Project/Art/Models/Props/SM_Prop_FencePost.fbx
  - unity/Assets/_Project/Art/Models/Props/SM_Prop_Lamp.fbx
  - unity/Assets/_Project/Art/Models/Props/SM_Prop_BookBanner.fbx
  - unity/Assets/_Project/Art/Models/Props/SM_Prop_VeggiePlot.fbx
  - unity/Assets/_Project/Art/Models/Environment/SM_Env_DistantIsle_A.fbx
  - unity/Assets/_Project/Art/Models/Environment/SM_Env_DistantIsle_B.fbx
  - unity/Assets/_Project/Art/Models/Environment/SM_Env_Cloud_A.fbx
  - unity/Assets/_Project/Art/Models/Environment/SM_Env_Cloud_B.fbx
"""

from __future__ import annotations

import math
import sys
from pathlib import Path
from typing import Iterable, Optional, Sequence

import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

REPO_ROOT = Path(r"D:\IT\TRAINING\UNITY\dtt-wt\GM1-slot")
TOOLS_BLENDER = REPO_ROOT / "tools" / "blender"
if str(TOOLS_BLENDER) not in sys.path:
    sys.path.insert(0, str(TOOLS_BLENDER))

from lib.palette_utils import (
    get_or_create_emissive_material,
    get_or_create_palette_material,
    get_palette_uv,
    paint,
)
from lib.mesh_utils import clear_scene, ensure_collection, join_objects, set_smooth
from lib.export_utils import export_fbx, stats


# ---------------------------------------------------------------------------
# Low-level BMesh helpers (all ensure outward normals via recalc_face_normals)
# ---------------------------------------------------------------------------

def _finish_bm(
    bm: bmesh.types.BMesh,
    name: str,
    token: str,
    col: bpy.types.Collection,
    *,
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    smooth: bool = True,
    emissive: bool = False,
) -> bpy.types.Object:
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for f in bm.faces:
        f.smooth = smooth
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    obj.location = Vector(location)
    obj.rotation_euler = Euler(rotation, "XYZ")
    set_smooth(obj, smooth)
    mat_name = "M_Palette_Main_Emissive" if emissive else "M_Palette_Main"
    paint(obj, token, material_name=mat_name, emissive=emissive)
    return obj


def _make_beveled_box(
    name: str,
    size: Sequence[float],
    location: Sequence[float],
    token: str,
    col: bpy.types.Collection,
    *,
    bevel: float = 0.012,
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    base_z: bool = True,
    smooth: bool = True,
    emissive: bool = False,
) -> bpy.types.Object:
    sx, sy, sz = float(size[0]), float(size[1]), float(size[2])
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector((sx, sy, sz)), verts=bm.verts[:])
    if base_z:
        bmesh.ops.translate(bm, vec=Vector((0.0, 0.0, sz * 0.5)), verts=bm.verts[:])
    if bevel > 0.0:
        eff = min(bevel, sx * 0.25, sy * 0.25, sz * 0.28)
        bmesh.ops.bevel(
            bm,
            geom=bm.edges[:],
            offset=eff,
            offset_type="OFFSET",
            segments=1,
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
    return _finish_bm(bm, name, token, col, location=location, rotation=rotation, smooth=smooth, emissive=emissive)


def _make_stud_mesh(
    name: str,
    positions: Sequence[tuple[float, float, float]],
    token: str,
    col: bpy.types.Collection,
    *,
    radius: float = 0.06,
    height: float = 0.042,
    verts: int = 8,
) -> bpy.types.Object:
    """Create a single mesh containing multiple closed (watertight) low-poly studs."""
    bm = bmesh.new()
    n = max(6, int(verts))
    r_top = radius * 0.92
    for cx, cy, bz in positions:
        tz = bz + height
        bot_ring = []
        top_ring = []
        for i in range(n):
            ang = 2.0 * math.pi * i / n
            ca, sa = math.cos(ang), math.sin(ang)
            bot_ring.append(bm.verts.new((cx + ca * radius, cy + sa * radius, bz)))
            top_ring.append(bm.verts.new((cx + ca * r_top, cy + sa * r_top, tz)))
        for i in range(n):
            j = (i + 1) % n
            f = bm.faces.new((bot_ring[i], bot_ring[j], top_ring[j], top_ring[i]))
            f.smooth = True
        tf = bm.faces.new(top_ring)
        tf.smooth = False
        bf = bm.faces.new(list(reversed(bot_ring)))
        bf.smooth = False
    return _finish_bm(bm, name, token, col, smooth=True)


def _make_lathe(
    name: str,
    profile_rz: Sequence[tuple[float, float]],
    segments: int,
    token: str,
    col: bpy.types.Collection,
    *,
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    smooth: bool = True,
    emissive: bool = False,
) -> bpy.types.Object:
    """Closed solid of revolution around Z axis from (radius, z) profile."""
    bm = bmesh.new()
    n = max(4, int(segments))
    rings = []
    for r, z in profile_rz:
        if r <= 1e-5:
            rings.append([bm.verts.new((0.0, 0.0, z))])
        else:
            ring = []
            for i in range(n):
                ang = 2.0 * math.pi * i / n + (math.pi / n if n == 4 else 0.0)
                ring.append(bm.verts.new((math.cos(ang) * r, math.sin(ang) * r, z)))
            rings.append(ring)

    # Bottom cap if first ring has radius > 0
    if len(rings[0]) > 1:
        bm.faces.new(list(reversed(rings[0])))

    for k in range(len(rings) - 1):
        r0, r1 = rings[k], rings[k + 1]
        if len(r0) == 1 and len(r1) > 1:
            v0 = r0[0]
            for i in range(n):
                j = (i + 1) % n
                bm.faces.new((v0, r1[j], r1[i]))
        elif len(r0) > 1 and len(r1) == 1:
            v1 = r1[0]
            for i in range(n):
                j = (i + 1) % n
                bm.faces.new((r0[i], r0[j], v1))
        elif len(r0) > 1 and len(r1) > 1:
            for i in range(n):
                j = (i + 1) % n
                bm.faces.new((r0[i], r0[j], r1[j], r1[i]))

    # Top cap if last ring has radius > 0
    if len(rings[-1]) > 1:
        bm.faces.new(rings[-1])

    return _finish_bm(bm, name, token, col, location=location, rotation=rotation, smooth=smooth, emissive=emissive)


def _make_tube(
    name: str,
    points: Sequence[Sequence[float]],
    radii: Sequence[float] | float,
    segments: int,
    token: str,
    col: bpy.types.Collection,
    *,
    smooth: bool = True,
) -> bpy.types.Object:
    """Closed swept tube along a 3D polyline."""
    pts = [Vector(p) for p in points]
    if isinstance(radii, (int, float)):
        rads = [float(radii)] * len(pts)
    else:
        rads = [float(r) for r in radii]

    bm = bmesh.new()
    n = max(4, int(segments))
    rings = []
    prev_up = Vector((0.0, 1.0, 0.0))

    for idx, p in enumerate(pts):
        if idx == 0:
            t = (pts[1] - pts[0]).normalized()
        elif idx == len(pts) - 1:
            t = (pts[-1] - pts[-2]).normalized()
        else:
            t = ((pts[idx + 1] - pts[idx]).normalized() + (pts[idx] - pts[idx - 1]).normalized())
            if t.length < 1e-5:
                t = (pts[idx + 1] - pts[idx - 1]).normalized()
            else:
                t.normalize()

        # Parallel transport-ish orthogonal frame
        side = t.cross(prev_up)
        if side.length < 1e-4:
            alt = Vector((1.0, 0.0, 0.0)) if abs(t.x) < 0.8 else Vector((0.0, 0.0, 1.0))
            side = t.cross(alt)
        side.normalize()
        up = side.cross(t).normalized()
        prev_up = up

        r = rads[idx]
        ring = []
        for i in range(n):
            ang = 2.0 * math.pi * i / n
            offset = (side * math.cos(ang) + up * math.sin(ang)) * r
            ring.append(bm.verts.new(p + offset))
        rings.append(ring)

    bm.faces.new(list(reversed(rings[0])))
    for k in range(len(rings) - 1):
        r0, r1 = rings[k], rings[k + 1]
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    bm.faces.new(rings[-1])
    return _finish_bm(bm, name, token, col, smooth=smooth)


def _make_extruded_poly(
    name: str,
    poly_xz: Sequence[tuple[float, float]],
    thickness_y: float,
    token: str,
    col: bpy.types.Collection,
    *,
    location: Sequence[float] = (0.0, 0.0, 0.0),
    bevel: float = 0.0,
    smooth: bool = True,
) -> bpy.types.Object:
    """Extrude a 2D (x, z) polygon symmetrically along Y."""
    bm = bmesh.new()
    hy = thickness_y * 0.5
    front = [bm.verts.new((x, -hy, z)) for x, z in poly_xz]
    back = [bm.verts.new((x, hy, z)) for x, z in poly_xz]
    bm.faces.new(front)
    bm.faces.new(list(reversed(back)))
    m = len(poly_xz)
    for i in range(m):
        j = (i + 1) % m
        bm.faces.new((front[i], back[i], back[j], front[j]))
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
    return _finish_bm(bm, name, token, col, location=location, smooth=smooth)


def _make_sphere(
    name: str,
    radius: float,
    location: Sequence[float],
    token: str,
    col: bpy.types.Collection,
    *,
    u_segs: int = 10,
    v_segs: int = 6,
    scale: Sequence[float] = (1.0, 1.0, 1.0),
    flatten_bottom_z: Optional[float] = None,
) -> bpy.types.Object:
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=u_segs, v_segments=v_segs, radius=radius)
    bmesh.ops.scale(bm, vec=Vector(scale), verts=bm.verts[:])
    if flatten_bottom_z is not None:
        # Softly flatten vertices below threshold in local space
        for v in bm.verts:
            if v.co.z < flatten_bottom_z:
                v.co.z = flatten_bottom_z + (v.co.z - flatten_bottom_z) * 0.18
    return _finish_bm(bm, name, token, col, location=location, smooth=True)


# ---------------------------------------------------------------------------
# 1. SM_Prop_Fence (<= 900 tris, L=2.0 m, H=1.1 m)
# ---------------------------------------------------------------------------

def build_fence(offset: Vector = Vector((0, 0, 0))) -> list[bpy.types.Object]:
    col = ensure_collection("Props_Fence")
    objs: list[bpy.types.Object] = []

    # Dirt baseplate (2.00 x 0.44 x 0.08 m)
    objs.append(_make_beveled_box(
        "Fence_BaseDirt", (2.00, 0.44, 0.08), (0.0, 0.0, 0.0), "wood-dark", col, bevel=0.011
    ))
    # Grass brick layer (2.00 x 0.40 x 0.08 m)
    objs.append(_make_beveled_box(
        "Fence_BaseGrass", (2.00, 0.40, 0.08), (0.0, 0.0, 0.08), "grass-light", col, bevel=0.011
    ))
    # Exposed grass studs along front (-Y) and back (+Y)
    stud_pts = [(-0.80 + i * 0.32, -0.125, 0.158) for i in range(6)]
    stud_pts += [(-0.60 + i * 0.40, 0.125, 0.158) for i in range(4)]
    objs.append(_make_stud_mesh("Fence_GrassStuds", stud_pts, "grass-light-hi", col, radius=0.056, height=0.038, verts=6))

    # Small stylized grass tufts near ends
    for idx, (gx, gy, sc) in enumerate([(-0.88, -0.11, 1.0), (0.86, -0.12, 0.9), (-0.18, -0.13, 0.8)]):
        tuft_poly = [(-0.04 * sc, 0.0), (0.04 * sc, 0.0), (0.02 * sc, 0.14 * sc), (-0.01 * sc, 0.16 * sc)]
        objs.append(_make_extruded_poly(
            f"Fence_Tuft_{idx}", tuft_poly, 0.035, "grass-dark", col, location=(gx, gy, 0.155)
        ))

    # 5 pointed wooden pickets spaced evenly at 0.40 m pitch (-0.80, -0.40, 0.0, 0.40, 0.80)
    picket_tokens = ["wood", "wood-light", "wood", "wood-dark", "wood"]
    picket_poly = [
        (-0.135, 0.0),
        (0.135, 0.0),
        (0.135, 0.79),
        (0.0, 0.945),
        (-0.135, 0.79),
    ]
    for i, px in enumerate([-0.80, -0.40, 0.0, 0.40, 0.80]):
        objs.append(_make_extruded_poly(
            f"Fence_Picket_{i}",
            picket_poly,
            0.072,
            picket_tokens[i],
            col,
            location=(px, -0.015, 0.155),
            bevel=0.010,
        ))

    # 2 full-length horizontal wooden rails (x = -1.00 .. +1.00 so segments tile seamlessly)
    objs.append(_make_beveled_box(
        "Fence_Rail_Low", (2.00, 0.068, 0.105), (0.0, 0.045, 0.34), "wood-dark", col, bevel=0.010
    ))
    objs.append(_make_beveled_box(
        "Fence_Rail_High", (2.00, 0.068, 0.105), (0.0, 0.045, 0.76), "wood", col, bevel=0.010
    ))

    for o in objs:
        o.location += offset
    return objs


# ---------------------------------------------------------------------------
# 2. SM_Prop_FencePost (<= 400 tris, 0.50 x 0.50 x 1.50 m)
# ---------------------------------------------------------------------------

def build_fence_post(offset: Vector = Vector((0, 0, 0))) -> list[bpy.types.Object]:
    col = ensure_collection("Props_FencePost")
    objs: list[bpy.types.Object] = []

    # Base footer + stone plinth (0.50 x 0.50 m)
    objs.append(_make_beveled_box(
        "Post_Base", (0.50, 0.50, 0.14), (0.0, 0.0, 0.0), "rock-dark", col, bevel=0.012
    ))

    # 5 brick courses (each 0.216 m tall, Z=0.14 .. 1.22, 0.43 x 0.43 m)
    course_tokens = ["rock", "rock-light", "rock", "rock-dark", "rock"]
    z = 0.14
    ch = 0.216
    for i, tok in enumerate(course_tokens):
        # Subtle 4 mm step variation for authentic B2 masonry texture
        w = 0.436 if i % 2 == 0 else 0.428
        objs.append(_make_beveled_box(
            f"Post_Course_{i}", (w, w, ch), (0.0, 0.0, z), tok, col, bevel=0.012
        ))
        z += ch

    # Overhanging collar (0.50 x 0.50 x 0.08 m, Z=1.22 .. 1.30)
    objs.append(_make_beveled_box(
        "Post_Collar", (0.50, 0.50, 0.08), (0.0, 0.0, 1.22), "rock-light", col, bevel=0.012
    ))

    # 4-sided pyramid cap (Z=1.30 .. 1.50, base 0.48 x 0.48 -> top 0.06 x 0.06)
    bm = bmesh.new()
    b0, b1 = 0.24, 0.03
    z0, z1 = 1.30, 1.50
    bot = [
        bm.verts.new((-b0, -b0, z0)),
        bm.verts.new((b0, -b0, z0)),
        bm.verts.new((b0, b0, z0)),
        bm.verts.new((-b0, b0, z0)),
    ]
    top = [
        bm.verts.new((-b1, -b1, z1)),
        bm.verts.new((b1, -b1, z1)),
        bm.verts.new((b1, b1, z1)),
        bm.verts.new((-b1, b1, z1)),
    ]
    bm.faces.new(list(reversed(bot)))
    bm.faces.new(top)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((bot[i], bot[j], top[j], top[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.bevel(
        bm, geom=bm.edges[:], offset=0.010, offset_type="OFFSET",
        segments=1, profile=0.5, affect="EDGES", clamp_overlap=True,
    )
    objs.append(_finish_bm(bm, "Post_Cap", "rock-light", col, smooth=True))

    for o in objs:
        o.location += offset
    return objs


# ---------------------------------------------------------------------------
# 3. SM_Prop_Lamp (<= 1,200 tris, H=2.60 m, M_Palette_Main + Emissive glass)
# ---------------------------------------------------------------------------

def build_lamp(offset: Vector = Vector((0, 0, 0))) -> list[bpy.types.Object]:
    col = ensure_collection("Props_Lamp")
    objs: list[bpy.types.Object] = []

    # Square dark metal baseplate (0.58 x 0.58 x 0.09 m) with 8 perimeter studs
    objs.append(_make_beveled_box(
        "Lamp_Base", (0.58, 0.58, 0.09), (0.0, 0.0, 0.0), "monster-armor-dark", col, bevel=0.012
    ))
    stud_coords = []
    for ix in (-1, 0, 1):
        for iy in (-1, 0, 1):
            if ix == 0 and iy == 0:
                continue
            stud_coords.append((ix * 0.19, iy * 0.19, 0.088))
    objs.append(_make_stud_mesh("Lamp_BaseStuds", stud_coords, "metal-dark", col, radius=0.058, height=0.040, verts=8))

    # Main pole (lathe profile: stepped pedestal -> decorative fluted bulb -> slender shaft -> finial cap at Z=2.60)
    pole_prof = [
        (0.18, 0.09),
        (0.18, 0.14),
        (0.14, 0.16),
        (0.125, 0.24),
        (0.145, 0.36),
        (0.135, 0.54),
        (0.095, 0.68),
        (0.115, 0.72),
        (0.115, 0.76),
        (0.072, 0.80),
        (0.064, 1.98),
        (0.095, 2.02),
        (0.095, 2.07),
        (0.072, 2.11),
        (0.088, 2.38),
        (0.115, 2.42),
        (0.115, 2.48),
        (0.065, 2.53),
        (0.032, 2.60),
    ]
    objs.append(_make_lathe("Lamp_Pole", pole_prof, 8, "monster-armor-dark", col))

    # Curved upper bracket arm extending toward +X
    arm_pts = [
        (0.04, 0.0, 2.34),
        (0.18, 0.0, 2.32),
        (0.34, 0.0, 2.27),
        (0.49, 0.0, 2.20),
        (0.60, 0.0, 2.13),
        (0.60, 0.0, 2.04),
    ]
    objs.append(_make_tube("Lamp_BracketArm", arm_pts, [0.042, 0.038, 0.035, 0.032, 0.030, 0.028], 6, "metal-dark", col))

    # Ornate scroll filigree under the bracket arm
    scroll_pts = [
        (0.05, 0.0, 1.88),
        (0.13, 0.0, 1.94),
        (0.22, 0.0, 2.05),
        (0.32, 0.0, 2.16),
        (0.44, 0.0, 2.18),
        (0.49, 0.0, 2.11),
        (0.42, 0.0, 2.05),
        (0.35, 0.0, 2.10),
    ]
    objs.append(_make_tube("Lamp_Scroll", scroll_pts, 0.022, 5, "metal-dark", col))

    # Small inner curl accent near pole
    curl_pts = [
        (0.14, 0.0, 2.08),
        (0.20, 0.0, 2.14),
        (0.18, 0.0, 2.23),
        (0.11, 0.0, 2.23),
        (0.09, 0.0, 2.16),
    ]
    objs.append(_make_tube("Lamp_ScrollInner", curl_pts, 0.018, 5, "metal-dark", col))

    # Hanging lantern housing at X=0.60
    lx = 0.60
    roof_prof = [
        (0.23, 1.86),
        (0.24, 1.89),
        (0.16, 1.96),
        (0.12, 2.01),
        (0.04, 2.06),
        (0.02, 2.09),
    ]
    objs.append(_make_lathe("Lamp_LanternRoof", roof_prof, 4, "monster-armor-dark", col, location=(lx, 0.0, 0.0), smooth=False))

    # Lantern base + tiny bottom finial
    lbase_prof = [
        (0.02, 1.40),
        (0.05, 1.44),
        (0.15, 1.50),
        (0.17, 1.53),
    ]
    objs.append(_make_lathe("Lamp_LanternBase", lbase_prof, 4, "monster-armor-dark", col, location=(lx, 0.0, 0.0), smooth=False))

    # 4 corner frame bars around the lantern glass
    for i in range(4):
        ang = math.pi * 0.25 + i * math.pi * 0.5
        ca, sa = math.cos(ang), math.sin(ang)
        p_bot = (lx + ca * 0.145, sa * 0.145, 1.52)
        p_top = (lx + ca * 0.195, sa * 0.195, 1.87)
        objs.append(_make_tube(f"Lamp_Bar_{i}", [p_bot, p_top], 0.018, 4, "monster-armor-dark", col, smooth=False))

    # Glowing yellow lantern glass core (ONLY object using M_Palette_Main_Emissive!)
    glass_prof = [
        (0.125, 1.53),
        (0.170, 1.86),
    ]
    objs.append(_make_lathe(
        "Lamp_Glass_Emissive", glass_prof, 4, "window-glow", col,
        location=(lx, 0.0, 0.0), smooth=False, emissive=True
    ))

    for o in objs:
        o.location += offset
    return objs


# ---------------------------------------------------------------------------
# 4. SM_Prop_BookBanner (<= 900 tris, H=2.80 m)
# ---------------------------------------------------------------------------

def build_book_banner(offset: Vector = Vector((0, 0, 0))) -> list[bpy.types.Object]:
    col = ensure_collection("Props_BookBanner")
    objs: list[bpy.types.Object] = []

    # 2-tier grey stone brick base
    objs.append(_make_beveled_box(
        "Banner_BaseLow", (0.76, 0.76, 0.14), (0.0, 0.0, 0.0), "rock", col, bevel=0.012
    ))
    objs.append(_make_beveled_box(
        "Banner_BaseMid", (0.68, 0.68, 0.06), (0.0, 0.0, 0.14), "rock-light", col, bevel=0.010
    ))
    objs.append(_make_beveled_box(
        "Banner_BasePedestal", (0.44, 0.44, 0.28), (0.0, 0.0, 0.20), "rock-dark", col, bevel=0.012
    ))

    # Gold socket collar at pole base
    objs.append(_make_lathe(
        "Banner_PoleCollar", [(0.11, 0.48), (0.11, 0.53), (0.08, 0.57)], 8, "metal-gold", col
    ))

    # Vertical wooden pole (Z=0.55 .. 2.58)
    objs.append(_make_lathe(
        "Banner_Pole", [(0.055, 0.55), (0.052, 2.58)], 8, "wood", col
    ))

    # Top gold collar + sphere finial reaching Z=2.80
    objs.append(_make_lathe(
        "Banner_TopCollar", [(0.085, 2.54), (0.085, 2.60), (0.055, 2.62)], 8, "metal-gold", col
    ))
    objs.append(_make_sphere(
        "Banner_TopFinial", 0.095, (0.0, 0.0, 2.705), "metal-gold", col, u_segs=8, v_segs=4
    ))

    # Horizontal wooden crossbar at Z=2.36 (length 0.96 m) + gold end finials
    objs.append(_make_tube(
        "Banner_Crossbar", [(-0.48, 0.0, 2.36), (0.48, 0.0, 2.36)], 0.044, 8, "wood-light", col
    ))
    for side, sx in [("L", -0.53), ("R", 0.53)]:
        objs.append(_make_sphere(
            f"Banner_EndFinial_{side}", 0.075, (sx, 0.0, 2.36), "metal-gold", col, u_segs=8, v_segs=4
        ))

    # 2 blue hanging loops connecting crossbar to banner
    for side, lx in [("L", -0.26), ("R", 0.26)]:
        objs.append(_make_beveled_box(
            f"Banner_Strap_{side}", (0.09, 0.11, 0.14), (lx, -0.02, 2.27), "roof-blue-dark", col, bevel=0.0
        ))

    # Swallowtail blue banner (#2F5DB5 = roof-blue), longer proportions matching concept
    bw = 0.39  # half-width = 0.39 -> total 0.78 m
    z_top = 2.32
    z_tip = 0.88
    z_notch = 1.20
    banner_poly = [
        (-bw, z_top),
        (bw, z_top),
        (bw, z_tip),
        (0.0, z_notch),
        (-bw, z_tip),
    ]
    objs.append(_make_extruded_poly(
        "Banner_Cloth", banner_poly, 0.052, "roof-blue", col, location=(0.0, -0.065, 0.0), bevel=0.008
    ))

    # Raised gold border trim strips along the swallowtail perimeter (front & back)
    trim_t = 0.064
    objs.append(_make_beveled_box(
        "Banner_Trim_Top", (bw * 2.0 - 0.05, trim_t, 0.036), (0.0, -0.065, z_top - 0.068), "metal-gold", col, bevel=0.0
    ))
    for side, sx in [("L", -(bw - 0.048)), ("R", (bw - 0.048))]:
        objs.append(_make_beveled_box(
            f"Banner_Trim_{side}", (0.034, trim_t, z_top - z_tip - 0.13), (sx, -0.065, z_tip + 0.08), "metal-gold", col, bevel=0.0
        ))
    for side, sign in [("L", -1.0), ("R", 1.0)]:
        p0 = Vector((sign * (bw - 0.048), -0.065, z_tip + 0.095))
        p1 = Vector((0.0, -0.065, z_notch + 0.07))
        objs.append(_make_tube(
            f"Banner_Trim_V{side}", [p0, p1], 0.022, 4, "metal-gold", col, smooth=False
        ))

    # Larger 3D Open Book emblem (metal-gold) centered at Z=1.74, crisp on both front (-Y) and back (+Y)
    by = -0.065
    bz = 1.74
    objs.append(_make_beveled_box(
        "Banner_Book_Spine", (0.044, 0.076, 0.34), (0.0, by, bz - 0.17), "metal-gold", col, bevel=0.0
    ))
    for side, sign in [("L", -1.0), ("R", 1.0)]:
        objs.append(_make_beveled_box(
            f"Banner_Book_Page_{side}",
            (0.21, 0.072, 0.32),
            (sign * 0.13, by, bz - 0.15),
            "metal-gold",
            col,
            bevel=0.0,
            rotation=(0.0, sign * math.radians(-12.0), 0.0),
        ))
        objs.append(_make_beveled_box(
            f"Banner_Book_Line_{side}",
            (0.13, 0.078, 0.21),
            (sign * 0.13, by, bz - 0.095),
            "roof-blue",
            col,
            bevel=0.0,
            rotation=(0.0, sign * math.radians(-12.0), 0.0),
        ))

    for o in objs:
        o.location += offset
    return objs


# ---------------------------------------------------------------------------
# 5. SM_Prop_VeggiePlot (<= 2,000 tris, 2.00 x 2.00 x 0.60 m)
# ---------------------------------------------------------------------------

def build_veggie_plot(offset: Vector = Vector((0, 0, 0))) -> list[bpy.types.Object]:
    col = ensure_collection("Props_VeggiePlot")
    objs: list[bpy.types.Object] = []

    # Wooden timber border frame (2.00 x 2.00 x 0.24 m)
    objs.append(_make_beveled_box("Plot_Frame_Front", (2.00, 0.14, 0.24), (0.0, -0.93, 0.0), "wood", col, bevel=0.014))
    objs.append(_make_beveled_box("Plot_Frame_Back",  (2.00, 0.14, 0.24), (0.0,  0.93, 0.0), "wood", col, bevel=0.014))
    objs.append(_make_beveled_box("Plot_Frame_Left",  (0.14, 1.72, 0.24), (-0.93, 0.0, 0.0), "wood-light", col, bevel=0.014))
    objs.append(_make_beveled_box("Plot_Frame_Right", (0.14, 1.72, 0.24), ( 0.93, 0.0, 0.0), "wood-light", col, bevel=0.014))

    # Corner timber peg studs on top of frame corners
    corner_studs = [(-0.93, -0.93, 0.238), (0.93, -0.93, 0.238), (-0.93, 0.93, 0.238), (0.93, 0.93, 0.238)]
    objs.append(_make_stud_mesh("Plot_CornerPegs", corner_studs, "wood-dark", col, radius=0.045, height=0.025, verts=6))

    # Dark brown soil bed inside frame (1.74 x 1.74 x 0.18 m)
    objs.append(_make_beveled_box("Plot_Soil", (1.74, 1.74, 0.18), (0.0, 0.0, 0.0), "wood-dark", col, bevel=0.008))

    # Soil studs on unoccupied spots (6-sided to stay crisp and light on tris)
    occupied = [
        # Cabbages (left column)
        (-0.56, -0.52), (-0.56, 0.02), (-0.56, 0.54),
        # Stepping stones (middle)
        (0.00, -0.48), (0.00, 0.02), (0.00, 0.50),
        # Carrots (2 rows on right)
        (0.38, -0.54), (0.38, -0.14), (0.38, 0.26), (0.38, 0.62),
        (0.68, -0.44), (0.68, 0.04), (0.68, 0.52),
    ]
    soil_studs = []
    for ix in range(-3, 4):
        for iy in range(-3, 4):
            sx, sy = ix * 0.25, iy * 0.25
            if abs(sx) > 0.78 or abs(sy) > 0.78:
                continue
            if all((sx - ox) ** 2 + (sy - oy) ** 2 > 0.26 ** 2 for ox, oy in occupied):
                soil_studs.append((sx, sy, 0.178))
    objs.append(_make_stud_mesh("Plot_SoilStuds", soil_studs, "wood-dark", col, radius=0.056, height=0.036, verts=6))

    # 3 smooth stepping stones in the middle column
    for i, (sx, sy, rot) in enumerate([(0.00, -0.48, 0.12), (-0.02, 0.02, -0.08), (0.02, 0.50, 0.18)]):
        objs.append(_make_beveled_box(
            f"Plot_Stone_{i}", (0.32, 0.22, 0.065), (sx, sy, 0.17),
            "rock-light" if i % 2 == 0 else "rock",
            col, bevel=0.024, rotation=(0.0, 0.0, rot)
        ))

    # 3 stylized lush cabbages on the left column (4 fuller cupped leaves each -> rich & <=2000 tris)
    for idx, (cx, cy) in enumerate([(-0.56, -0.52), (-0.56, 0.02), (-0.56, 0.54)]):
        objs.append(_make_sphere(
            f"Plot_CabHeart_{idx}", 0.148, (cx, cy, 0.295), "grass-light-hi", col,
            u_segs=8, v_segs=4, scale=(1.0, 1.0, 0.85)
        ))
        for li in range(4):
            ang = idx * 0.7 + li * (2.0 * math.pi / 4.0)
            ca, sa = math.cos(ang), math.sin(ang)
            lx = cx + ca * 0.135
            ly = cy + sa * 0.135
            tok = "grass-light" if li % 2 == 0 else "grass-dark"
            objs.append(_make_sphere(
                f"Plot_CabLeaf_{idx}_{li}", 0.125, (lx, ly, 0.265), tok, col,
                u_segs=6, v_segs=4, scale=(1.22, 0.65, 0.95)
            ))
            objs[-1].rotation_euler = Euler((0.32 * sa, -0.32 * ca, ang + math.pi * 0.5), "XYZ")

    # 7 plump carrots in 2 rows on the right side (orange root shoulder + 3 green leafy fronds, max Z <= 0.60 m)
    carrot_pos = [
        (0.38, -0.54, 0.98), (0.38, -0.14, 0.92), (0.38, 0.26, 1.00), (0.38, 0.62, 0.88),
        (0.68, -0.44, 0.94), (0.68,  0.04, 1.00), (0.68, 0.52, 0.90),
    ]
    for idx, (kx, ky, sc) in enumerate(carrot_pos):
        c_prof = [
            (0.055 * sc, 0.14),
            (0.088 * sc, 0.24),
            (0.075 * sc, 0.29),
            (0.025 * sc, 0.315),
        ]
        objs.append(_make_lathe(
            f"Plot_CarrotRoot_{idx}", c_prof, 6,
            "roof-orange" if idx % 2 == 0 else "role-cannon",
            col, location=(kx, ky, 0.0)
        ))
        for fi in range(3):
            ang = idx * 1.1 + fi * (2.0 * math.pi / 3.0)
            ca, sa = math.cos(ang), math.sin(ang)
            f_pts = [
                (kx + ca * 0.015, ky + sa * 0.015, 0.295),
                (kx + ca * 0.045 * sc, ky + sa * 0.045 * sc, 0.43 * sc + 0.04),
                (kx + ca * 0.095 * sc, ky + sa * 0.095 * sc, 0.55 * sc + 0.02),
            ]
            tok = "grass-light" if fi == 0 else "grass-dark"
            objs.append(_make_tube(
                f"Plot_CarrotLeaf_{idx}_{fi}", f_pts, [0.024 * sc, 0.032 * sc, 0.008], 4, tok, col
            ))

    for o in objs:
        o.location += offset
    return objs


# ---------------------------------------------------------------------------
# Helper for Distant Isles (organic shore + sculpted rock spires + palm)
# ---------------------------------------------------------------------------

def _make_organic_slab(
    name: str,
    rx: float,
    ry: float,
    z_bot: float,
    z_top: float,
    n_pts: int,
    wobble_seed: float,
    wobble_amp: float,
    token: str,
    col: bpy.types.Collection,
    *,
    center: tuple[float, float] = (0.0, 0.0),
    top_inset: float = 0.08,
    smooth: bool = True,
) -> bpy.types.Object:
    bm = bmesh.new()
    cx, cy = center
    bot_ring = []
    top_ring = []
    for i in range(n_pts):
        ang = 2.0 * math.pi * i / n_pts
        w = 1.0 + wobble_amp * (
            0.6 * math.sin(ang * 3.0 + wobble_seed)
            + 0.4 * math.cos(ang * 5.0 - wobble_seed * 1.7)
        )
        bx = cx + math.cos(ang) * rx * w
        by = cy + math.sin(ang) * ry * w
        tx = cx + math.cos(ang) * rx * w * (1.0 - top_inset)
        ty = cy + math.sin(ang) * ry * w * (1.0 - top_inset)
        bot_ring.append(bm.verts.new((bx, by, z_bot)))
        top_ring.append(bm.verts.new((tx, ty, z_top)))

    bm.faces.new(list(reversed(bot_ring)))
    bm.faces.new(top_ring)
    for i in range(n_pts):
        j = (i + 1) % n_pts
        bm.faces.new((bot_ring[i], bot_ring[j], top_ring[j], top_ring[i]))

    return _finish_bm(bm, name, token, col, smooth=smooth)


def _make_rock_spire(
    name: str,
    base_rx: float,
    base_ry: float,
    height: float,
    location: Sequence[float],
    token: str,
    col: bpy.types.Collection,
    *,
    sides: int = 6,
    lean: tuple[float, float] = (0.0, 0.0),
    seed: float = 0.0,
    rot_z: float = 0.0,
) -> bpy.types.Object:
    """Multi-tiered faceted-beveled stylized rock spire matching ENV-KIT-PROPS."""
    bm = bmesh.new()
    tiers = [
        (0.0,  1.00, 0.00),
        (0.32, 0.86, 0.25),
        (0.68, 0.56, 0.65),
        (0.92, 0.26, 0.92),
        (1.00, 0.09, 1.00),
    ]
    rings = []
    for t_z, t_r, t_l in tiers:
        ring = []
        z = t_z * height
        lx = lean[0] * t_l
        ly = lean[1] * t_l
        for i in range(sides):
            ang = 2.0 * math.pi * i / sides + rot_z
            w = 1.0 + 0.14 * math.sin(ang * 2.0 + seed + t_z * 2.5)
            x = lx + math.cos(ang) * base_rx * t_r * w
            y = ly + math.sin(ang) * base_ry * t_r * w
            ring.append(bm.verts.new((x, y, z)))
        rings.append(ring)

    bm.faces.new(list(reversed(rings[0])))
    for k in range(len(rings) - 1):
        r0, r1 = rings[k], rings[k + 1]
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    bm.faces.new(rings[-1])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.bevel(
        bm, geom=bm.edges[:], offset=0.12, offset_type="OFFSET",
        segments=1, profile=0.5, affect="EDGES", clamp_overlap=True,
    )
    return _finish_bm(bm, name, token, col, location=location, smooth=True)


def _add_stylized_palm(
    prefix: str,
    base_pos: Sequence[float],
    lean_dir: tuple[float, float],
    height: float,
    col: bpy.types.Collection,
) -> list[bpy.types.Object]:
    """Smooth stylized palm tree for DistantIsle_A (~820 tris)."""
    objs: list[bpy.types.Object] = []
    bx, by, bz = base_pos
    dx, dy = lean_dir

    # Curved segmented trunk
    trunk_pts = []
    trunk_rads = []
    steps = 6
    for i in range(steps):
        t = i / (steps - 1)
        curve = math.sin(t * math.pi * 0.65)
        px = bx + dx * curve * 1.45
        py = by + dy * curve * 1.45
        pz = bz + t * height
        trunk_pts.append((px, py, pz))
        trunk_rads.append(0.34 * (1.0 - 0.42 * t))

    objs.append(_make_tube(f"{prefix}_Trunk", trunk_pts, trunk_rads, 7, "wood", col, smooth=True))

    top = Vector(trunk_pts[-1])

    # 3 small coconuts under the crown
    for ci in range(3):
        ang = ci * (2.0 * math.pi / 3.0) + 0.4
        cpos = top + Vector((math.cos(ang) * 0.28, math.sin(ang) * 0.28, -0.18))
        objs.append(_make_sphere(f"{prefix}_Coco_{ci}", 0.18, cpos, "wood-dark", col, u_segs=6, v_segs=4))

    # 8 fuller arching smooth stylized palm fronds (5 outer + 3 upper crown)
    frond_specs = [
        (i * (2.0 * math.pi / 5.0) + 0.15, 2.55, 0.52, -0.45, "grass-light" if i % 2 == 0 else "grass-dark")
        for i in range(5)
    ] + [
        (i * (2.0 * math.pi / 3.0) + 0.60, 1.95, 0.78, 0.10, "grass-light-hi")
        for i in range(3)
    ]
    for fi, (ang, length, apex_z, tip_z, tok) in enumerate(frond_specs):
        ca, sa = math.cos(ang), math.sin(ang)
        rad_dir = Vector((ca, sa, 0.0))
        side_dir = Vector((-sa, ca, 0.0))

        bm = bmesh.new()
        sections = [
            (0.00, 0.06, 0.16, 0.12),
            (0.32, apex_z, 0.50, 0.16),
            (0.68, apex_z * 0.65, 0.40, 0.11),
            (1.00, tip_z, 0.05, 0.05),
        ]
        rings = []
        for s_l, s_z, half_w, thick in sections:
            c = top + rad_dir * (s_l * length) + Vector((0.0, 0.0, s_z))
            v_l = bm.verts.new(c - side_dir * half_w)
            v_t = bm.verts.new(c + Vector((0.0, 0.0, thick)))
            v_r = bm.verts.new(c + side_dir * half_w)
            v_b = bm.verts.new(c - Vector((0.0, 0.0, thick * 0.5)))
            rings.append([v_l, v_t, v_r, v_b])

        bm.faces.new(list(reversed(rings[0])))
        for k in range(len(rings) - 1):
            r0, r1 = rings[k], rings[k + 1]
            for i in range(4):
                j = (i + 1) % 4
                bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
        bm.faces.new(rings[-1])

        objs.append(_finish_bm(bm, f"{prefix}_Frond_{fi}", tok, col, smooth=True))

    return objs


# ---------------------------------------------------------------------------
# 6. SM_Env_DistantIsle_A (<= 2,500 tris, width 10-16 m, 1 palm, water rim)
# ---------------------------------------------------------------------------

def build_distant_isle_a(offset: Vector = Vector((0, 0, 0))) -> list[bpy.types.Object]:
    col = ensure_collection("Env_DistantIsle_A")
    objs: list[bpy.types.Object] = []

    # Shallow turquoise water rim (pivot Z=0 at bottom/water level, ~13.6 x 12.2 m)
    objs.append(_make_organic_slab(
        "IsleA_WaterRim", 6.8, 6.0, 0.0, 0.18, 22, 0.4, 0.07, "sea-shallow", col, top_inset=0.05
    ))
    # White sea foam ring hugging the shore
    objs.append(_make_organic_slab(
        "IsleA_FoamRing", 5.8, 5.1, 0.12, 0.28, 20, 0.9, 0.08, "foam", col, top_inset=0.06
    ))
    # Warm sandy beach cove on the front (-Y) side
    objs.append(_make_organic_slab(
        "IsleA_SandBeach", 4.6, 4.0, 0.16, 0.72, 16, 1.3, 0.09, "sand", col, center=(-0.4, -1.2), top_inset=0.14
    ))
    objs.append(_make_organic_slab(
        "IsleA_SandBar", 2.8, 2.2, 0.20, 0.92, 12, 2.1, 0.08, "sand-light", col, center=(0.2, -2.1), top_inset=0.18
    ))

    # Jagged beige-grey rock peak cluster (cliff / cliff-light / cliff-dark / rock)
    objs.append(_make_rock_spire(
        "IsleA_PeakMain", 2.9, 2.7, 8.2, (0.8, 0.5, 0.2), "cliff", col, sides=6, lean=(-0.3, 0.2), seed=0.5, rot_z=0.3
    ))
    objs.append(_make_rock_spire(
        "IsleA_PeakFront", 2.2, 1.9, 5.4, (1.8, -1.3, 0.2), "cliff-light", col, sides=6, lean=(-0.4, 0.3), seed=1.7, rot_z=0.9
    ))
    objs.append(_make_rock_spire(
        "IsleA_PeakBack", 2.3, 2.1, 6.2, (-0.8, 1.6, 0.2), "cliff-dark", col, sides=6, lean=(0.3, -0.2), seed=2.4, rot_z=0.1
    ))
    objs.append(_make_rock_spire(
        "IsleA_LedgeLeft", 2.2, 2.0, 2.4, (-2.6, -0.2, 0.2), "cliff-light", col, sides=6, lean=(0.1, 0.0), seed=3.1, rot_z=0.6
    ))
    objs.append(_make_rock_spire(
        "IsleA_RockRight", 1.8, 1.6, 2.9, (3.2, 0.2, 0.2), "cliff-light", col, sides=5, lean=(-0.2, 0.1), seed=4.0, rot_z=1.2
    ))
    objs.append(_make_rock_spire(
        "IsleA_RockFrontLeft", 1.4, 1.2, 1.7, (-3.1, -1.8, 0.2), "cliff-dark", col, sides=5, lean=(0.1, 0.1), seed=5.2, rot_z=0.4
    ))

    # 1 stylized smooth palm tree leaning out from the left rocky ledge
    objs.extend(_add_stylized_palm("IsleA_Palm", (-2.7, -0.3, 2.25), (-0.85, -0.35), 4.1, col))

    for o in objs:
        o.location += offset
    return objs


# ---------------------------------------------------------------------------
# 7. SM_Env_DistantIsle_B (<= 2,500 tris, width 10-16 m, 2 peaks, NO palm)
# ---------------------------------------------------------------------------

def build_distant_isle_b(offset: Vector = Vector((0, 0, 0))) -> list[bpy.types.Object]:
    col = ensure_collection("Env_DistantIsle_B")
    objs: list[bpy.types.Object] = []

    # Elongated shallow water rim (~14.8 x 11.2 m)
    objs.append(_make_organic_slab(
        "IsleB_WaterRim", 7.4, 5.6, 0.0, 0.18, 22, 1.8, 0.08, "sea-shallow", col, top_inset=0.05
    ))
    objs.append(_make_organic_slab(
        "IsleB_FoamRing", 6.3, 4.7, 0.12, 0.28, 20, 2.3, 0.09, "foam", col, top_inset=0.06
    ))
    # Sandy cove connecting the two rocky peaks
    objs.append(_make_organic_slab(
        "IsleB_SandBeach", 5.0, 3.3, 0.16, 0.68, 16, 0.6, 0.08, "sand", col, center=(0.0, -0.9), top_inset=0.14
    ))
    objs.append(_make_organic_slab(
        "IsleB_SandPatch", 2.4, 1.8, 0.20, 0.85, 10, 1.5, 0.07, "sand-light", col, center=(0.3, -1.5), top_inset=0.18
    ))

    # Peak 1 (Left, taller ~7.4 m)
    objs.append(_make_rock_spire(
        "IsleB_Peak1_Main", 2.6, 2.3, 7.4, (-2.2, 0.4, 0.2), "cliff", col, sides=6, lean=(0.25, 0.1), seed=1.1, rot_z=0.2
    ))
    objs.append(_make_rock_spire(
        "IsleB_Peak1_Sub", 1.9, 1.7, 4.6, (-3.6, -0.6, 0.2), "cliff-light", col, sides=6, lean=(0.3, 0.2), seed=2.2, rot_z=0.8
    ))
    objs.append(_make_rock_spire(
        "IsleB_Peak1_Back", 2.0, 1.8, 5.0, (-1.4, 1.5, 0.2), "cliff-dark", col, sides=5, lean=(-0.1, -0.2), seed=3.0, rot_z=0.5
    ))

    # Peak 2 (Right, shorter ~5.4 m with clear saddle valley between them)
    objs.append(_make_rock_spire(
        "IsleB_Peak2_Main", 2.4, 2.1, 5.4, (2.7, 0.3, 0.2), "cliff-light", col, sides=6, lean=(-0.3, 0.15), seed=4.2, rot_z=1.0
    ))
    objs.append(_make_rock_spire(
        "IsleB_Peak2_Sub", 1.7, 1.6, 3.3, (3.8, -0.8, 0.2), "cliff", col, sides=5, lean=(-0.2, 0.1), seed=5.1, rot_z=0.4
    ))
    # Saddle ridge boulder
    objs.append(_make_rock_spire(
        "IsleB_SaddleRock", 1.8, 1.4, 2.0, (0.3, 0.8, 0.2), "cliff-dark", col, sides=5, lean=(0.0, 0.0), seed=6.3, rot_z=0.7
    ))

    for o in objs:
        o.location += offset
    return objs


# ---------------------------------------------------------------------------
# 8 & 9. SM_Env_Cloud_A & SM_Env_Cloud_B (<= 400 tris each, length 4-8 m, foam)
# ---------------------------------------------------------------------------

def build_cloud_a(offset: Vector = Vector((0, 0, 0))) -> list[bpy.types.Object]:
    col = ensure_collection("Env_Cloud_A")
    objs: list[bpy.types.Object] = []
    # 5 puffy smooth lobes, length ~6.8 m, softly flattened underside
    lobes = [
        ("CloudA_Center", 1.35, (0.00,  0.00, 1.05), (1.15, 0.95, 0.92)),
        ("CloudA_Left1",  1.05, (-1.45, 0.10, 0.82), (1.10, 0.92, 0.85)),
        ("CloudA_Right1", 1.12, ( 1.48, -0.08, 0.88), (1.12, 0.92, 0.88)),
        ("CloudA_Left2",  0.80, (-2.55, 0.05, 0.62), (1.05, 0.85, 0.78)),
        ("CloudA_Right2", 0.84, ( 2.58, 0.08, 0.65), (1.08, 0.85, 0.80)),
    ]
    for name, r, pos, sc in lobes:
        objs.append(_make_sphere(
            name, r, pos, "foam", col, u_segs=8, v_segs=5, scale=sc, flatten_bottom_z=-r * sc[2] * 0.48
        ))
    for o in objs:
        o.location += offset
    return objs


def build_cloud_b(offset: Vector = Vector((0, 0, 0))) -> list[bpy.types.Object]:
    col = ensure_collection("Env_Cloud_B")
    objs: list[bpy.types.Object] = []
    # 4 asymmetric puffy smooth lobes, length ~4.8 m
    lobes = [
        ("CloudB_Main",   1.12, (-0.30,  0.00, 0.90), (1.12, 0.94, 0.90)),
        ("CloudB_Right",  0.95, ( 0.95, -0.08, 0.74), (1.08, 0.90, 0.84)),
        ("CloudB_Left",   0.82, (-1.55,  0.06, 0.64), (1.06, 0.86, 0.78)),
        ("CloudB_FarR",   0.68, ( 1.85,  0.05, 0.54), (1.02, 0.84, 0.76)),
    ]
    for name, r, pos, sc in lobes:
        objs.append(_make_sphere(
            name, r, pos, "foam", col, u_segs=10, v_segs=5, scale=sc, flatten_bottom_z=-r * sc[2] * 0.48
        ))
    for o in objs:
        o.location += offset
    return objs


# ---------------------------------------------------------------------------
# Normals verification (T-121c style: 0 inward faces across all components)
# ---------------------------------------------------------------------------

def verify_mesh_normals(obj: bpy.types.Object) -> dict:
    """Check every connected component of obj for inward-facing normals."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()

    visited = set()
    closed_ok = 0
    closed_flipped = 0
    open_components = 0
    open_inward = 0

    for f in bm.faces:
        if f.index in visited:
            continue
        # BFS connected component
        stack = [f]
        comp_faces = []
        visited.add(f.index)
        while stack:
            cur = stack.pop()
            comp_faces.append(cur)
            for e in cur.edges:
                for nf in e.link_faces:
                    if nf.index not in visited:
                        visited.add(nf.index)
                        stack.append(nf)

        is_closed = all(len(e.link_faces) == 2 for cf in comp_faces for e in cf.edges)
        if is_closed:
            # Signed volume of closed mesh component
            vol = 0.0
            for cf in comp_faces:
                vs = [v.co for v in cf.verts]
                v0 = vs[0]
                for k in range(1, len(vs) - 1):
                    vol += v0.dot(vs[k].cross(vs[k + 1])) / 6.0
            if vol >= 0.0:
                closed_ok += 1
            else:
                closed_flipped += 1
        else:
            open_components += 1
            # Check average outward dot from component centroid
            verts_set = {v for cf in comp_faces for v in cf.verts}
            centroid = sum((v.co for v in verts_set), Vector((0, 0, 0))) / max(1, len(verts_set))
            for cf in comp_faces:
                if (cf.calc_center_median() - centroid).dot(cf.normal) < -1e-4:
                    open_inward += 1

    bm.free()
    return {
        "closed_ok": closed_ok,
        "closed_flipped": closed_flipped,
        "open_components": open_components,
        "open_inward": open_inward,
    }


# ---------------------------------------------------------------------------
# Main build + save + export pipeline
# ---------------------------------------------------------------------------

ASSET_SPECS = [
    # (col_name, export_name, out_rel_path, max_tris, max_mats, preserve_mats, lineup_offset)
    ("Props_Fence",      "SM_Prop_Fence",        "unity/Assets/_Project/Art/Models/Props/SM_Prop_Fence.fbx",           900, 1, False, Vector((-5.4, 0.0, 0.0))),
    ("Props_FencePost",  "SM_Prop_FencePost",    "unity/Assets/_Project/Art/Models/Props/SM_Prop_FencePost.fbx",       400, 1, False, Vector((-6.7, 0.0, 0.0))),
    ("Props_Lamp",       "SM_Prop_Lamp",         "unity/Assets/_Project/Art/Models/Props/SM_Prop_Lamp.fbx",           1200, 2, True,  Vector((-3.0, 0.0, 0.0))),
    ("Props_BookBanner", "SM_Prop_BookBanner",   "unity/Assets/_Project/Art/Models/Props/SM_Prop_BookBanner.fbx",      900, 1, False, Vector((-1.0, 0.0, 0.0))),
    ("Props_VeggiePlot", "SM_Prop_VeggiePlot",   "unity/Assets/_Project/Art/Models/Props/SM_Prop_VeggiePlot.fbx",     2000, 1, False, Vector(( 1.6, 0.0, 0.0))),
    ("Env_DistantIsle_A","SM_Env_DistantIsle_A", "unity/Assets/_Project/Art/Models/Environment/SM_Env_DistantIsle_A.fbx", 2500, 1, False, Vector((12.0, 2.0, 0.0))),
    ("Env_DistantIsle_B","SM_Env_DistantIsle_B", "unity/Assets/_Project/Art/Models/Environment/SM_Env_DistantIsle_B.fbx", 2500, 1, False, Vector((28.0, 2.0, 0.0))),
    ("Env_Cloud_A",      "SM_Env_Cloud_A",       "unity/Assets/_Project/Art/Models/Environment/SM_Env_Cloud_A.fbx",    400, 1, False, Vector((12.0, 2.0, 9.5))),
    ("Env_Cloud_B",      "SM_Env_Cloud_B",       "unity/Assets/_Project/Art/Models/Environment/SM_Env_Cloud_B.fbx",    400, 1, False, Vector((26.0, 2.0, 8.8))),
]


def build_all(save_blend: bool = True, do_export: bool = False) -> dict:
    clear_scene()
    get_or_create_palette_material("M_Palette_Main")
    get_or_create_emissive_material("M_Palette_Main_Emissive", emission_strength=1.8)

    builders = {
        "Props_Fence": build_fence,
        "Props_FencePost": build_fence_post,
        "Props_Lamp": build_lamp,
        "Props_BookBanner": build_book_banner,
        "Props_VeggiePlot": build_veggie_plot,
        "Env_DistantIsle_A": build_distant_isle_a,
        "Env_DistantIsle_B": build_distant_isle_b,
        "Env_Cloud_A": build_cloud_a,
        "Env_Cloud_B": build_cloud_b,
    }

    for col_name, _, _, _, _, _, offset in ASSET_SPECS:
        builders[col_name](offset)

    # Save editable .blend
    blend_path = REPO_ROOT / "art" / "blender" / "props" / "Props_Decor.blend"
    blend_path.parent.mkdir(parents=True, exist_ok=True)
    if save_blend:
        bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
        print(f"SAVED {blend_path}")

    report = {}
    if do_export:
        temp_col = ensure_collection("_TempExport")
        for col_name, exp_name, rel_out, max_tris, max_mats, preserve_mats, _ in ASSET_SPECS:
            src_col = bpy.data.collections[col_name]
            clones = []
            for o in src_col.objects:
                if o.type != "MESH":
                    continue
                c = o.copy()
                c.data = o.data.copy()
                temp_col.objects.link(c)
                clones.append(c)

            joined = join_objects(
                clones,
                name=exp_name,
                pivot="bottom_center",
                apply_transform=True,
                material_name="M_Palette_Main",
                preserve_materials=preserve_mats,
            )
            # Ensure clean material slot ordering for Lamp (0=M_Palette_Main, 1=M_Palette_Main_Emissive)
            if preserve_mats:
                mat_main = get_or_create_palette_material("M_Palette_Main")
                mat_emit = get_or_create_emissive_material("M_Palette_Main_Emissive", emission_strength=2.6)
                # Map existing polygon materials by name
                poly_is_emit = [
                    (joined.data.materials[p.material_index].name == "M_Palette_Main_Emissive")
                    for p in joined.data.polygons
                ]
                joined.data.materials.clear()
                joined.data.materials.append(mat_main)
                joined.data.materials.append(mat_emit)
                for p, is_e in zip(joined.data.polygons, poly_is_emit):
                    p.material_index = 1 if is_e else 0
                joined.data.update()

            st = stats(joined)
            nv = verify_mesh_normals(joined)
            out_path = REPO_ROOT / rel_out
            export_fbx(joined, out_path, kind="static")

            ok_tris = st["tris"] <= max_tris
            ok_mats = st["materials"] <= max_mats
            ok_norm = (nv["closed_flipped"] == 0 and nv["open_inward"] == 0)
            report[exp_name] = {
                "tris": st["tris"],
                "max_tris": max_tris,
                "mats": st["materials"],
                "max_mats": max_mats,
                "dims": st["dims"],
                "normals": nv,
                "pass": ok_tris and ok_mats and ok_norm,
            }
            bpy.data.objects.remove(joined, do_unlink=True)

        bpy.data.collections.remove(temp_col)

    return report


if __name__ == "__main__":
    res = build_all(save_blend=True, do_export=True)
    for k, v in res.items():
        status = "PASS" if v["pass"] else "FAIL"
        print(
            f"[{status}] {k}: tris={v['tris']}/{v['max_tris']} mats={v['mats']}/{v['max_mats']} "
            f"dims={v['dims']} closed_ok={v['normals']['closed_ok']} "
            f"flipped={v['normals']['closed_flipped']} open_inward={v['normals']['open_inward']}"
        )
