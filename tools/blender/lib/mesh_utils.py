"""Stylized beveled primitive builders and mesh finalization helpers for Blender 5.x."""

from __future__ import annotations

import math
from typing import Iterable, Optional, Sequence

import bpy
import bmesh
from mathutils import Euler, Vector

from .palette_utils import get_or_create_palette_material, paint


def clear_scene() -> None:
    """Remove all objects and purge orphan data blocks."""
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)

    for collection in list(bpy.data.collections):
        bpy.data.collections.remove(collection)
    for mesh in list(bpy.data.meshes):
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)
    for mat in list(bpy.data.materials):
        if mat.users == 0:
            bpy.data.materials.remove(mat)
    for cam in list(bpy.data.cameras):
        if cam.users == 0:
            bpy.data.cameras.remove(cam)
    for light in list(bpy.data.lights):
        if light.users == 0:
            bpy.data.lights.remove(light)


def ensure_collection(name: str) -> bpy.types.Collection:
    """Get or create a collection linked to the active scene."""
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def set_smooth(obj: bpy.types.Object, smooth: bool = True) -> None:
    """Set smooth shading on all polygons (Blender 4.1+/5.x compatible)."""
    mesh = obj.data
    if len(mesh.polygons) > 0:
        mesh.polygons.foreach_set("use_smooth", [smooth] * len(mesh.polygons))
    mesh.update()


def _finalize_bmesh(
    bm: bmesh.types.BMesh,
    name: str,
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    bevel: float = 0.0,
    segments: int = 2,
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if bevel > 0.0 and len(bm.edges) > 0:
        bmesh.ops.bevel(
            bm,
            geom=bm.edges[:],
            offset=bevel,
            offset_type="OFFSET",
            segments=max(1, int(segments)),
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

    is_smooth = True if bevel > 0.0 else False
    for f in bm.faces:
        f.smooth = is_smooth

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
    set_smooth(obj, is_smooth)

    if token is not None:
        paint(obj, token)
    return obj


def make_box(
    name: str,
    size: Sequence[float] = (1.0, 1.0, 1.0),
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    bevel: float = 0.03,
    segments: int = 2,
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    """Create a beveled box centered at location with exact dimensions (sx, sy, sz)."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = float(size[0]), float(size[1]), float(size[2])
    bmesh.ops.scale(bm, vec=Vector((sx, sy, sz)), verts=bm.verts[:])
    return _finalize_bmesh(bm, name, location, rotation, bevel, segments, token, collection)


def make_cylinder(
    name: str,
    radius: float = 0.5,
    depth: float = 1.0,
    vertices: int = 16,
    radius_top: Optional[float] = None,
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    bevel: float = 0.02,
    segments: int = 2,
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    """Create a beveled cylinder or tapered cone centered at location."""
    bm = bmesh.new()
    r1 = float(radius)
    r2 = float(radius_top) if radius_top is not None else r1
    bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=max(6, int(vertices)),
        radius1=r1,
        radius2=r2,
        depth=float(depth),
    )
    if bevel > 0.0:
        cap_edges = [e for e in bm.edges if len(e.link_faces) == 2 and any(len(f.verts) > 4 for f in e.link_faces)]
        if cap_edges:
            bmesh.ops.bevel(
                bm,
                geom=cap_edges,
                offset=bevel,
                offset_type="OFFSET",
                segments=max(1, int(segments)),
                profile=0.5,
                affect="EDGES",
                clamp_overlap=True,
            )
    return _finalize_bmesh(bm, name, location, rotation, 0.0, segments, token, collection)


def make_roof_prism(
    name: str,
    width: float = 1.6,
    depth: float = 1.6,
    height: float = 1.2,
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    bevel: float = 0.03,
    segments: int = 2,
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    """Create a triangular gable roof prism centered in X/Y with base at Z=0 and ridge along Y."""
    bm = bmesh.new()
    hw = width * 0.5
    hd = depth * 0.5
    v0 = bm.verts.new((-hw, -hd, 0.0))
    v1 = bm.verts.new((hw, -hd, 0.0))
    v2 = bm.verts.new((0.0, -hd, height))
    v3 = bm.verts.new((-hw, hd, 0.0))
    v4 = bm.verts.new((hw, hd, 0.0))
    v5 = bm.verts.new((0.0, hd, height))

    bm.faces.new((v0, v1, v2))
    bm.faces.new((v4, v3, v5))
    bm.faces.new((v3, v4, v1, v0))
    bm.faces.new((v0, v2, v5, v3))
    bm.faces.new((v1, v4, v5, v2))
    return _finalize_bmesh(bm, name, location, rotation, bevel, segments, token, collection)


def make_wedge(
    name: str,
    size: Sequence[float] = (1.0, 1.0, 1.0),
    location: Sequence[float] = (0.0, 0.0, 0.0),
    rotation: Sequence[float] = (0.0, 0.0, 0.0),
    bevel: float = 0.02,
    segments: int = 2,
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    """Create a right-angled wedge centered in X/Y with base at Z=0, high edge at +Y."""
    bm = bmesh.new()
    hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2]
    v0 = bm.verts.new((-hx, -hy, 0.0))
    v1 = bm.verts.new((hx, -hy, 0.0))
    v2 = bm.verts.new((hx, hy, 0.0))
    v3 = bm.verts.new((-hx, hy, 0.0))
    v4 = bm.verts.new((-hx, hy, hz))
    v5 = bm.verts.new((hx, hy, hz))

    bm.faces.new((v0, v3, v2, v1))
    bm.faces.new((v3, v4, v5, v2))
    bm.faces.new((v0, v1, v5, v4))
    bm.faces.new((v0, v4, v3))
    bm.faces.new((v1, v2, v5))
    return _finalize_bmesh(bm, name, location, rotation, bevel, segments, token, collection)


def make_sphere(
    name: str,
    radius: float = 0.25,
    uv_segments: int = 12,
    uv_rings: int = 8,
    location: Sequence[float] = (0.0, 0.0, 0.0),
    scale: Sequence[float] = (1.0, 1.0, 1.0),
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    """Create a smooth stylized sphere (for foliage puffs, flowers, lantern bulbs)."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(
        bm,
        u_segments=max(8, int(uv_segments)),
        v_segments=max(6, int(uv_rings)),
        radius=float(radius),
    )
    bmesh.ops.scale(bm, vec=Vector(scale), verts=bm.verts[:])
    return _finalize_bmesh(bm, name, location, (0.0, 0.0, 0.0), 0.0, 1, token, collection)


def make_arch_door(
    name: str,
    width: float = 0.52,
    height: float = 0.92,
    thickness: float = 0.08,
    arch_segments: int = 10,
    location: Sequence[float] = (0.0, 0.0, 0.0),
    bevel: float = 0.015,
    token: Optional[str] = None,
    collection: Optional[bpy.types.Collection] = None,
) -> bpy.types.Object:
    """Create a flat-bottomed arched slab facing -Y, base at Z=0."""
    bm = bmesh.new()
    hw = width * 0.5
    ht = thickness * 0.5
    arch_r = hw
    straight_h = max(0.05, height - arch_r)

    profile: list[tuple[float, float]] = [(-hw, 0.0), (hw, 0.0)]
    for i in range(arch_segments + 1):
        ang = math.pi * (i / arch_segments)
        x = math.cos(ang) * arch_r
        z = straight_h + math.sin(ang) * arch_r
        profile.append((x, z))

    front_verts = [bm.verts.new((x, -ht, z)) for x, z in profile]
    back_verts = [bm.verts.new((x, ht, z)) for x, z in profile]

    bm.faces.new(front_verts)
    bm.faces.new(list(reversed(back_verts)))
    n = len(profile)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((front_verts[i], back_verts[i], back_verts[j], front_verts[j]))

    return _finalize_bmesh(bm, name, location, (0.0, 0.0, 0.0), bevel, 1, token, collection)


def join_objects(
    objs: Iterable[bpy.types.Object],
    name: str,
    pivot: str = "bottom_center",
    apply_transform: bool = True,
    material_name: str = "M_Palette_Main",
    preserve_materials: bool = False,
) -> bpy.types.Object:
    """Join mesh objects into one mesh, unify or preserve materials, set pivot, and apply transform."""
    mesh_objs = [o for o in objs if o is not None and o.type == "MESH"]
    if not mesh_objs:
        raise ValueError("join_objects() received no MESH objects")

    bpy.ops.object.select_all(action="DESELECT")
    for obj in mesh_objs:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_objs[0]

    if len(mesh_objs) > 1:
        bpy.ops.object.join()

    joined = bpy.context.view_layer.objects.active
    joined.name = name
    joined.data.name = name

    if apply_transform:
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    if not preserve_materials:
        mat = get_or_create_palette_material(material_name)
        joined.data.materials.clear()
        joined.data.materials.append(mat)
        for poly in joined.data.polygons:
            poly.material_index = 0

    if pivot == "bottom_center":
        coords = [v.co for v in joined.data.vertices]
        min_x = min(c.x for c in coords)
        max_x = max(c.x for c in coords)
        min_y = min(c.y for c in coords)
        max_y = max(c.y for c in coords)
        min_z = min(c.z for c in coords)
        offset = Vector(((min_x + max_x) * 0.5, (min_y + max_y) * 0.5, min_z))
        for v in joined.data.vertices:
            v.co -= offset
        joined.location = Vector((0.0, 0.0, 0.0))
        joined.rotation_euler = Euler((0.0, 0.0, 0.0), "XYZ")
        joined.scale = Vector((1.0, 1.0, 1.0))

    joined.data.update()
    return joined
