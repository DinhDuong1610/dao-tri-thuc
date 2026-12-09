"""Parametric B2 matte-plastic brick builders and wall/roof tiling helpers.

Follows ART_BIBLE §2.1 (Brick Language):
- 1 stud unit (1U) = 0.20 m  (1 island cell 2.0 x 2.0 m = 10 x 10U)
- 1 plate (1P)     = 0.08 m
- 1 brick (1B)     = 0.24 m  (3 plates; classic 1.2 height-to-pitch ratio)
- Stud cylinder    = radius 0.06 m (dia 0.12 m), height 0.045 m, 8-sided (no bottom cap)
- Edge bevel       = 0.012-0.016 m, 1 segment (clean matte ABS seams, low tris)
"""

from __future__ import annotations

import math
from typing import Iterable, Optional, Sequence, Union

import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

from .mesh_utils import set_smooth
from .palette_utils import paint

STUD_UNIT: float = 0.20
PLATE_HEIGHT: float = 0.08
BRICK_HEIGHT: float = 0.24
STUD_RADIUS: float = 0.06
STUD_HEIGHT: float = 0.045
BRICK_BEVEL: float = 0.014

StudSpec = Union[str, bool, Iterable[tuple[int, int]]]


def _resolve_stud_coords(w: int, d: int, studs: StudSpec) -> list[tuple[int, int]]:
    """Resolve stud specification into integer grid coordinates (ix, iy)."""
    if not studs or studs == "none":
        return []
    wi, di = max(1, int(round(w))), max(1, int(round(d)))
    if studs is True or studs == "all":
        return [(ix, iy) for ix in range(wi) for iy in range(di)]
    if studs == "border":
        coords: list[tuple[int, int]] = []
        for ix in range(wi):
            for iy in range(di):
                if ix == 0 or ix == wi - 1 or iy == 0 or iy == di - 1:
                    coords.append((ix, iy))
        return coords
    if studs == "corners":
        pts = {(0, 0), (wi - 1, 0), (0, di - 1), (wi - 1, di - 1)}
        return sorted(pts)
    return [(int(x), int(y)) for x, y in studs]


def _add_stud_to_bm(
    bm: bmesh.types.BMesh,
    cx: float,
    cy: float,
    base_z: float,
    radius: float = STUD_RADIUS,
    height: float = STUD_HEIGHT,
    verts: int = 8,
) -> None:
    """Append a low-poly 8-sided stud (no bottom cap) at (cx, cy, base_z)."""
    n = max(6, int(verts))
    top_z = base_z + height
    r_top = radius * 0.94  # subtle draft taper catches golden afternoon light
    bot_ring = []
    top_ring = []
    for i in range(n):
        ang = 2.0 * math.pi * i / n
        ca, sa = math.cos(ang), math.sin(ang)
        bot_ring.append(bm.verts.new((cx + ca * radius, cy + sa * radius, base_z)))
        top_ring.append(bm.verts.new((cx + ca * r_top, cy + sa * r_top, top_z)))
    for i in range(n):
        j = (i + 1) % n
        f = bm.faces.new((bot_ring[i], bot_ring[j], top_ring[j], top_ring[i]))
        f.smooth = True
    top_face = bm.faces.new(top_ring)
    top_face.smooth = False


def _finish_brick_bmesh(
    bm: bmesh.types.BMesh,
    name: str,
    location: Sequence[float],
    rotation: Sequence[float],
    token: Optional[str],
    collection: Optional[bpy.types.Collection],
) -> bpy.types.Object:
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    if collection is not None:
        collection.objects.link(obj)
    else:
        bpy.context.scene.collection.objects.link(obj)

    obj.location = Vector(location)
    obj.rotation_euler = Euler(rotation, "XYZ")
    if token is not None:
        paint(obj, token)
    return obj


def brick(
    name: str,
    w: float = 2,
    d: float = 1,
    h: float = 1,
    *,
    studs: StudSpec = "none",
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    unit: float = STUD_UNIT,
    height_unit: float = BRICK_HEIGHT,
    bevel: float = BRICK_BEVEL,
    stud_verts: int = 8,
    gap: float = 0.002,
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    """Create a beveled B2 plastic brick centered in X/Y with base at Z=0."""
    sx = max(0.02, float(w) * unit - gap)
    sy = max(0.02, float(d) * unit - gap)
    sz = max(0.02, float(h) * height_unit - gap * 0.5)

    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector((sx, sy, sz)), verts=bm.verts[:])
    bmesh.ops.translate(bm, vec=Vector((0.0, 0.0, sz * 0.5)), verts=bm.verts[:])

    if bevel > 0.0:
        eff_bevel = min(bevel, sx * 0.22, sy * 0.22, sz * 0.28)
        bmesh.ops.bevel(
            bm,
            geom=bm.edges[:],
            offset=eff_bevel,
            offset_type="OFFSET",
            segments=1,
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
    for f in bm.faces:
        f.smooth = True

    stud_coords = _resolve_stud_coords(int(round(w)), int(round(d)), studs)
    if stud_coords:
        wi, di = max(1, int(round(w))), max(1, int(round(d)))
        x0 = -(wi - 1) * 0.5 * unit
        y0 = -(di - 1) * 0.5 * unit
        for ix, iy in stud_coords:
            _add_stud_to_bm(bm, x0 + ix * unit, y0 + iy * unit, sz, verts=stud_verts)

    return _finish_brick_bmesh(bm, name, location, rotation, token, collection)


def plate(
    name: str,
    w: float = 2,
    d: float = 2,
    h: float = 1,
    *,
    studs: StudSpec = "none",
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    unit: float = STUD_UNIT,
    bevel: float = 0.011,
    stud_verts: int = 8,
    gap: float = 0.002,
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    """Create a beveled B2 plate (height_unit = PLATE_HEIGHT = 0.08 m), base at Z=0."""
    return brick(
        name,
        w=w,
        d=d,
        h=h,
        studs=studs,
        location=location,
        rotation=rotation,
        unit=unit,
        height_unit=PLATE_HEIGHT,
        bevel=bevel,
        stud_verts=stud_verts,
        gap=gap,
        token=token,
        collection=collection,
    )


def slope(
    name: str,
    w: float = 2,
    d: float = 2,
    h: float = 1,
    *,
    top_flat_ratio: float = 0.25,
    front_lip_ratio: float = 0.22,
    studs: StudSpec = "none",
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    unit: float = STUD_UNIT,
    height_unit: float = BRICK_HEIGHT,
    bevel: float = 0.012,
    stud_verts: int = 8,
    gap: float = 0.002,
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    """Create a B2 roof/architectural slope brick centered in X/Y, base at Z=0, rising toward +Y."""
    sx = max(0.02, float(w) * unit - gap)
    sy = max(0.02, float(d) * unit - gap)
    sz = max(0.02, float(h) * height_unit - gap * 0.5)
    hx, hy = sx * 0.5, sy * 0.5
    lip_z = sz * max(0.08, min(0.4, front_lip_ratio))
    top_y = hy - sy * max(0.1, min(0.6, top_flat_ratio))

    bm = bmesh.new()
    # 2D profile in (Y, Z): (-hy,0) -> (hy,0) -> (hy,sz) -> (top_y,sz) -> (-hy,lip_z)
    prof = [(-hy, 0.0), (hy, 0.0), (hy, sz), (top_y, sz), (-hy, lip_z)]
    left_v = [bm.verts.new((-hx, y, z)) for y, z in prof]
    right_v = [bm.verts.new((hx, y, z)) for y, z in prof]

    bm.faces.new(list(reversed(left_v)))
    bm.faces.new(right_v)
    n = len(prof)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((left_v[i], left_v[j], right_v[j], right_v[i]))

    if bevel > 0.0:
        eff_bevel = min(bevel, sx * 0.18, sy * 0.18, lip_z * 0.45)
        bmesh.ops.bevel(
            bm,
            geom=bm.edges[:],
            offset=eff_bevel,
            offset_type="OFFSET",
            segments=1,
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
    for f in bm.faces:
        f.smooth = True

    if studs and studs != "none":
        wi = max(1, int(round(w)))
        x0 = -(wi - 1) * 0.5 * unit
        stud_y = (top_y + hy) * 0.5
        for ix in range(wi):
            _add_stud_to_bm(bm, x0 + ix * unit, stud_y, sz, verts=stud_verts)

    return _finish_brick_bmesh(bm, name, location, rotation, token, collection)


def round_brick(
    name: str,
    diameter: float = 1,
    h: float = 1,
    *,
    is_plate: bool = False,
    stud: bool = False,
    vertices: int = 12,
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    unit: float = STUD_UNIT,
    bevel: float = 0.011,
    stud_verts: int = 8,
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    """Create a cylindrical B2 round brick/plate (centered in X/Y, base at Z=0)."""
    r = max(0.015, float(diameter) * unit * 0.5 - 0.002)
    h_unit = PLATE_HEIGHT if is_plate else BRICK_HEIGHT
    sz = max(0.02, float(h) * h_unit)

    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=max(8, int(vertices)),
        radius1=r,
        radius2=r,
        depth=sz,
    )
    bmesh.ops.translate(bm, vec=Vector((0.0, 0.0, sz * 0.5)), verts=bm.verts[:])

    if bevel > 0.0:
        cap_edges = [e for e in bm.edges if len(e.link_faces) == 2 and any(len(f.verts) > 4 for f in e.link_faces)]
        if cap_edges:
            bmesh.ops.bevel(
                bm,
                geom=cap_edges,
                offset=min(bevel, r * 0.25, sz * 0.25),
                offset_type="OFFSET",
                segments=1,
                profile=0.5,
                affect="EDGES",
                clamp_overlap=True,
            )
    for f in bm.faces:
        f.smooth = True

    if stud:
        _add_stud_to_bm(bm, 0.0, 0.0, sz, verts=stud_verts)

    return _finish_brick_bmesh(bm, name, location, rotation, token, collection)


def lay_brick_wall(
    prefix: str,
    length_u: int,
    height_bricks: int,
    thickness_u: float = 1.0,
    *,
    origin: Sequence[float] = (0.0, 0.0, 0.0),
    rot_z: float = 0.0,
    tokens: Sequence[str] = ("wall", "wall-light", "wall", "wall-dark"),
    brick_lengths: Sequence[int] = (3, 2),
    studs_top: bool = False,
    unit: float = STUD_UNIT,
    height_unit: float = BRICK_HEIGHT,
    bevel: float = BRICK_BEVEL,
    collection: Optional[bpy.types.Collection] = None,
) -> list[bpy.types.Object]:
    """Lay a running-bond brick wall centered along local X, base at Z=0."""
    objs: list[bpy.types.Object] = []
    ox, oy, oz = float(origin[0]), float(origin[1]), float(origin[2])
    cos_r, sin_r = math.cos(rot_z), math.sin(rot_z)
    total_x = length_u * unit

    for row in range(height_bricks):
        z = oz + row * height_unit
        is_top = row == height_bricks - 1
        # Stagger odd rows by half of the first brick length
        cursor = 0
        pat_idx = row % len(brick_lengths)
        first_len = max(1, brick_lengths[pat_idx] // 2) if (row % 2 == 1 and length_u > 2) else brick_lengths[pat_idx]
        col_i = 0
        while cursor < length_u:
            step = first_len if col_i == 0 else brick_lengths[(pat_idx + col_i) % len(brick_lengths)]
            w_u = min(step, length_u - cursor)
            lx = -total_x * 0.5 + (cursor + w_u * 0.5) * unit
            wx = ox + lx * cos_r
            wy = oy + lx * sin_r
            tok = tokens[(row * 3 + col_i) % len(tokens)]
            objs.append(
                brick(
                    f"{prefix}_r{row}_c{col_i}",
                    w=w_u,
                    d=thickness_u,
                    h=1,
                    studs="all" if (studs_top and is_top) else "none",
                    location=(wx, wy, z),
                    rotation=(0.0, 0.0, rot_z),
                    unit=unit,
                    height_unit=height_unit,
                    bevel=bevel,
                    token=tok,
                    collection=collection,
                )
            )
            cursor += w_u
            col_i += 1
    return objs


def lay_roof_tiles(
    prefix: str,
    width_m: float,
    slope_len_m: float,
    rows: int,
    cols: int,
    *,
    center: Sequence[float] = (0.0, 0.0, 0.0),
    rot_y: float = 0.0,
    side_sign: float = 1.0,
    tile_thickness: float = 0.075,
    tokens: Sequence[str] = ("roof-blue", "roof-blue-light", "roof-blue", "roof-blue-dark"),
    collection: Optional[bpy.types.Collection] = None,
) -> list[bpy.types.Object]:
    """Lay staggered beveled B2 brick roof tiles along a roof slope (ridge along Y)."""
    objs: list[bpy.types.Object] = []
    cx, cy, cz = float(center[0]), float(center[1]), float(center[2])
    rot_mat = Euler((0.0, rot_y, 0.0), "XYZ").to_matrix()
    step_s = slope_len_m / rows
    step_y = width_m / cols

    for r in range(rows):
        # local X along the slope from bottom (-slope_len/2) to ridge (+slope_len/2)
        s_local = (-slope_len_m * 0.5 + (r + 0.5) * step_s) * (-side_sign)
        stagger = (r % 2) * (step_y * 0.25)
        for c in range(cols):
            y_local = -width_m * 0.5 + (c + 0.5) * step_y
            # Subtle height step (brick overlap feel)
            z_local = tile_thickness * 0.5 + ((r + c) % 2) * 0.012
            world_pos = Vector((cx, cy, cz)) + rot_mat @ Vector((s_local, y_local, z_local))
            tok = tokens[(r * 3 + c) % len(tokens)]
            objs.append(
                brick(
                    f"{prefix}_r{r}_c{c}",
                    w=(step_s * 1.06) / STUD_UNIT,
                    d=(step_y * 0.96) / STUD_UNIT,
                    h=tile_thickness / PLATE_HEIGHT,
                    height_unit=PLATE_HEIGHT,
                    studs="none",
                    location=(world_pos.x, world_pos.y, world_pos.z),
                    rotation=(0.0, rot_y, 0.0),
                    bevel=0.014,
                    token=tok,
                    collection=collection,
                )
            )
    return objs
