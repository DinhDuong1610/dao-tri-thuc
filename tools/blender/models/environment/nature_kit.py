"""T-125a (Rev 2): High-detail stylized Nature Kit (ENV-KIT-NATURE) for Dao Tri Thuc.

Builds 11 new stylized nature models matching docs/art/concepts/3d/ENV/ENV-KIT-NATURE.webp:
  - Single material M_Palette_Main, colors strictly from tools/blender/palette/palette.json
  - No brick studs, pivot at bottom-center Z=0, 0 inward faces
  - LOD1 (~50%) embedded in same FBX for trees > 2,000 tris

Models & Rev 2 budgets:
  1. SM_Env_Palm_B            (<= 3,000 tris, ~4.5 m, lean <= 15 deg, thick serrated fronds + coconuts)
  2. SM_Env_TreeRound_A       (<= 4,000 tris, ~4.9 m, 7 full puffed spheres H~0.82W, scalloped rim)
  3. SM_Env_TreeRound_B       (<= 4,000 tris, ~4.7 m, twisted trunk, wide boughs, 5 puffed tiers H~0.60W)
  4. SM_Env_Pine              (<= 2,500 tris, ~4.9 m, 5 drooping scalloped tiers, grass-dark / dark-lo)
  5. SM_Env_FlowerBush_Yellow (<= 2,000 tris, ~1.18 m solid round dome of overlapping leaf scales + 8 flowers)
  6. SM_Env_FlowerBush_Pink   (<= 2,000 tris, ~1.18 m solid round dome of overlapping leaf scales + 8 flowers)
  7. SM_Env_Fern_Cyan         (<= 1,500 tris, ~0.82 m, 12 continuous serrated wide fronds 360 deg + 4 cyan flowers)
  8. SM_Env_Rock_A            (<= 1,200 tris, ~1.50 m, faceted beveled boulders, warm beige-grey light/dark)
  9. SM_Env_Rock_B            (<= 1,200 tris, ~1.15 m, faceted beveled boulders + crevice grass tuft)
 10. SM_Env_Rock_C            (<= 1,200 tris, ~0.66 m, stepped flat stone ledges + 2 grass tufts)
 11. SM_Env_GrassTuft         (<=   150 tris, ~0.33 m, 7 curved grass blades)
"""

from __future__ import annotations

import math
import random
import sys
from pathlib import Path
from typing import Iterable, Optional

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

REPO_ROOT = Path(__file__).resolve().parents[4]
TOOLS_BLENDER_DIR = REPO_ROOT / "tools" / "blender"
if str(TOOLS_BLENDER_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_BLENDER_DIR))

from lib.palette_utils import get_or_create_palette_material, get_palette_uv
from lib.export_utils import export_fbx, stats


# ---------------------------------------------------------------------------
# Low-level BMesh helpers (closed manifold, outward normals)
# ---------------------------------------------------------------------------

def _paint_faces(
    bm: bmesh.types.BMesh,
    faces: Iterable[bmesh.types.BMFace],
    token: str,
    smooth: bool = True,
) -> None:
    uv_layer = bm.loops.layers.uv.verify()
    uv = get_palette_uv(token)
    for f in faces:
        f.material_index = 0
        f.smooth = smooth
        for loop in f.loops:
            loop[uv_layer].uv = uv


def _finalize_bmesh(
    bm: bmesh.types.BMesh,
    name: str,
    collection: bpy.types.Collection,
    align_z_zero: bool = True,
    z_offset: float = 0.0,
) -> bpy.types.Object:
    """Recalculate normals outward, snap bottom to Z=z_offset, create object with M_Palette_Main."""
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if align_z_zero and bm.verts:
        min_z = min(v.co.z for v in bm.verts)
        dz = z_offset - min_z
        if abs(dz) > 1e-6:
            for v in bm.verts:
                v.co.z += dz

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()

    mat = get_or_create_palette_material("M_Palette_Main")
    mesh.materials.clear()
    mesh.materials.append(mat)
    mesh.update()

    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    return obj


def _add_tube(
    bm: bmesh.types.BMesh,
    points: list[Vector],
    radii: list[float],
    sides: int = 10,
    token: str = "wood",
    ring_tokens: Optional[list[str]] = None,
    cap_start: bool = True,
    cap_end: bool = True,
    flare_roots: Optional[tuple[int, float, float]] = None,
    twist_total: float = 0.0,
    flute_lobes: int = 0,
    flute_amp: float = 0.0,
) -> list[bmesh.types.BMFace]:
    """Create a closed smooth tube along a 3D polyline with optional root flare & bark twist."""
    assert len(points) == len(radii) and len(points) >= 2
    rings: list[list[bmesh.types.BMVert]] = []
    prev_n = None
    prev_t = None
    n_pts = len(points)

    for idx, (pt, rad) in enumerate(zip(points, radii)):
        t_param = idx / max(n_pts - 1, 1)
        if idx == 0:
            t = (points[1] - points[0]).normalized()
        elif idx == n_pts - 1:
            t = (points[-1] - points[-2]).normalized()
        else:
            t = (points[idx + 1] - points[idx - 1]).normalized()
        if t.length < 1e-6:
            t = Vector((0, 0, 1))

        if prev_n is None:
            ref = Vector((1, 0, 0)) if abs(t.x) < 0.8 else Vector((0, 1, 0))
            n = (ref - ref.dot(t) * t).normalized()
        else:
            rot = prev_t.rotation_difference(t)
            n = (rot @ prev_n).normalized()
            n = (n - n.dot(t) * t).normalized()
        b = t.cross(n).normalized()
        prev_n = n
        prev_t = t

        twist_ang = twist_total * t_param
        ring: list[bmesh.types.BMVert] = []
        for s in range(sides):
            ang = math.tau * s / sides + twist_ang
            r_local = rad
            if flute_lobes > 0 and flute_amp > 0.0:
                r_local *= 1.0 + flute_amp * math.cos(flute_lobes * (ang - twist_ang * 0.35))
            if flare_roots is not None and idx <= 2:
                lobes, amp, phase = flare_roots
                weight = max(0.0, (1.0 - idx / 2.2)) ** 1.6
                r_local *= 1.0 + amp * weight * (0.5 + 0.5 * math.cos(lobes * ang + phase))
            offset = (math.cos(ang) * n + math.sin(ang) * b) * r_local
            ring.append(bm.verts.new(pt + offset))
        rings.append(ring)

    created_faces: list[bmesh.types.BMFace] = []
    for i in range(len(rings) - 1):
        r0 = rings[i]
        r1 = rings[i + 1]
        seg_tok = ring_tokens[i] if (ring_tokens and i < len(ring_tokens)) else token
        seg_faces = []
        for s in range(sides):
            sn = (s + 1) % sides
            seg_faces.append(bm.faces.new((r0[s], r0[sn], r1[sn], r1[s])))
        _paint_faces(bm, seg_faces, seg_tok, smooth=True)
        created_faces.extend(seg_faces)

    if cap_start:
        f = bm.faces.new(list(reversed(rings[0])))
        _paint_faces(bm, [f], ring_tokens[0] if ring_tokens else token, smooth=True)
        created_faces.append(f)
    if cap_end:
        f = bm.faces.new(rings[-1])
        _paint_faces(bm, [f], ring_tokens[-1] if ring_tokens else token, smooth=True)
        created_faces.append(f)

    return created_faces


def _add_puffed_scallop_sphere(
    bm: bmesh.types.BMesh,
    center: Vector,
    radius_xy: float,
    height_ratio: float = 0.82,
    u_segs: int = 20,
    v_rings: int = 10,
    lobes: int = 7,
    lobe_amp: float = 0.19,
    phase: float = 0.0,
    flatten_bottom: float = 0.14,
    top_token: str = "grass-light",
    mid_token: str = "grass-dark-hi",
    low_token: str = "grass-dark",
    under_token: str = "grass-dark-lo",
) -> list[bmesh.types.BMFace]:
    """Create a FULL puffed cloud sphere (H ~ 0.8*W or 0.6*W) with scalloped lower rim & 3-band shading."""
    res = bmesh.ops.create_uvsphere(bm, u_segments=u_segs, v_segments=v_rings, radius=1.0)
    verts = res["verts"]

    rz = radius_xy * height_ratio
    for v in verts:
        p = v.co.copy()
        theta = math.atan2(p.y, p.x)
        horiz = math.hypot(p.x, p.y)

        # Strong scalloped lobes around the lower-equator skirt, gentle billowy puffs on upper dome
        skirt_weight = math.exp(-((p.z + 0.18) / 0.48) ** 2)
        upper_weight = max(0.0, p.z)
        scallop = abs(math.cos(0.5 * lobes * theta + phase)) ** 0.72
        upper_puff = 0.5 + 0.5 * math.cos((lobes - 2) * theta + phase * 1.3)

        radial_boost = (
            1.0
            + lobe_amp * horiz * skirt_weight * (scallop - 0.30)
            + (lobe_amp * 0.38) * horiz * upper_weight * (upper_puff - 0.4)
        )
        p.x *= radial_boost
        p.y *= radial_boost
        # Scalloped bottom edge dips gently on lobe peaks
        p.z -= (lobe_amp * 0.32) * horiz * skirt_weight * (scallop - 0.45)

        if p.z < 0.0:
            p.z *= (1.0 - flatten_bottom)

        v.co = Vector((p.x * radius_xy, p.y * radius_xy, p.z * rz)) + center

    vset = set(verts)
    faces = [f for f in bm.faces if all(v in vset for v in f.verts)]
    for f in faces:
        c = f.calc_center_median() - center
        nz = c.z / max(rz, 1e-4)
        if nz > 0.42:
            tok = top_token
        elif nz > -0.08:
            tok = mid_token
        elif nz > -0.35:
            tok = low_token
        else:
            tok = under_token
        _paint_faces(bm, [f], tok, smooth=True)
    return faces


def _add_serrated_continuous_frond(
    bm: bmesh.types.BMesh,
    origin: Vector,
    yaw: float,
    pitch_start: float,
    length: float,
    max_half_width: float,
    droop: float,
    n_notches: int,
    notch_depth: float,
    thickness: float,
    v_fold: float,
    tok_top: str,
    tok_midrib: str,
    tok_bot: str,
) -> list[bmesh.types.BMFace]:
    """Create a thick, continuous, deeply serrated closed frond blade with raised midrib.

    Alternating wide leaflet tips and deep inward notches along a single solid 4-sided cross-section
    so it reads as lush, chunky, continuous foliage (never thin detached feathers).
    """
    ca, sa = math.cos(yaw), math.sin(yaw)
    fwd = Vector((ca, sa, 0.0))
    side = Vector((-sa, ca, 0.0))
    up = Vector((0.0, 0.0, 1.0))

    # Build alternating (peak, notch) stations along the frond
    stations = []
    stations.append((0.0, 0.14))  # petiole base
    for i in range(n_notches):
        t_peak = (i + 0.55) / (n_notches + 0.45)
        t_notch = (i + 1.02) / (n_notches + 0.45)
        env_p = math.sin((0.12 + 0.86 * t_peak) * math.pi) ** 0.65
        stations.append((t_peak, env_p))
        if i < n_notches - 1:
            env_n = math.sin((0.12 + 0.86 * t_notch) * math.pi) ** 0.65
            stations.append((t_notch, env_n * (1.0 - notch_depth)))

    rings = []
    for t, w_factor in stations:
        dist = length * t
        z_off = math.sin(pitch_start) * dist - droop * (t ** 2.05)
        center = origin + fwd * (math.cos(pitch_start) * dist) + up * z_off
        w = max(0.03, max_half_width * w_factor)
        thk = thickness * (1.0 - 0.55 * t)
        edge_drop = w * v_fold

        v_top = bm.verts.new(center + up * thk)
        v_r = bm.verts.new(center + side * w - up * edge_drop)
        v_bot = bm.verts.new(center - up * (thk * 0.72))
        v_l = bm.verts.new(center - side * w - up * edge_drop)
        rings.append((v_top, v_r, v_bot, v_l))

    tip_z = math.sin(pitch_start) * length - droop
    tip = bm.verts.new(origin + fwd * (math.cos(pitch_start) * length) + up * tip_z)

    faces = []
    for i in range(len(rings) - 1):
        r0 = rings[i]
        r1 = rings[i + 1]
        for k in range(4):
            kn = (k + 1) % 4
            f = bm.faces.new((r0[k], r0[kn], r1[kn], r1[k]))
            if k in (0, 3):
                tok = tok_midrib if i == 0 else tok_top
            else:
                tok = tok_bot
            _paint_faces(bm, [f], tok, smooth=True)
            faces.append(f)

    rl = rings[-1]
    for k in range(4):
        kn = (k + 1) % 4
        f = bm.faces.new((rl[k], rl[kn], tip))
        _paint_faces(bm, [f], tok_top if k in (0, 3) else tok_bot, smooth=True)
        faces.append(f)

    r0 = rings[0]
    f0 = bm.faces.new((r0[3], r0[2], r0[1], r0[0]))
    _paint_faces(bm, [f0], tok_bot, smooth=True)
    faces.append(f0)
    return faces


def _add_leaf_scale(
    bm: bmesh.types.BMesh,
    center: Vector,
    normal: Vector,
    tangent: Vector,
    length: float,
    width: float,
    thickness: float,
    tok_top: str,
    tok_bot: str,
) -> list[bmesh.types.BMFace]:
    """Create a plump, overlapping stylized leaf scale lying along a bush dome (8 tris, closed)."""
    n = normal.normalized()
    f = (tangent - tangent.dot(n) * n).normalized()
    s = n.cross(f).normalized()

    p0 = center - f * (length * 0.35)
    p1 = center - s * (width * 0.5) + f * (length * 0.12)
    p2 = center + f * (length * 0.65) + n * (thickness * 0.35)
    p3 = center + s * (width * 0.5) + f * (length * 0.12)
    p_top = center + f * (length * 0.12) + n * thickness
    p_bot = center + f * (length * 0.12) - n * (thickness * 0.45)

    v0, v1, v2, v3 = bm.verts.new(p0), bm.verts.new(p1), bm.verts.new(p2), bm.verts.new(p3)
    vt, vb = bm.verts.new(p_top), bm.verts.new(p_bot)

    top_f = [
        bm.faces.new((v0, v1, vt)),
        bm.faces.new((v1, v2, vt)),
        bm.faces.new((v2, v3, vt)),
        bm.faces.new((v3, v0, vt)),
    ]
    bot_f = [
        bm.faces.new((v1, v0, vb)),
        bm.faces.new((v2, v1, vb)),
        bm.faces.new((v3, v2, vb)),
        bm.faces.new((v0, v3, vb)),
    ]
    _paint_faces(bm, top_f, tok_top, smooth=True)
    _paint_faces(bm, bot_f, tok_bot, smooth=True)
    return top_f + bot_f


def _add_flower_5petal(
    bm: bmesh.types.BMesh,
    center: Vector,
    normal: Vector,
    radius: float,
    petal_token: str,
    center_token: str,
    spin: float = 0.0,
) -> list[bmesh.types.BMFace]:
    """Create a bold stylized 5-petal closed flower (diameter = 2*radius)."""
    n = normal.normalized()
    ref = Vector((0, 0, 1)) if abs(n.z) < 0.9 else Vector((1, 0, 0))
    t1 = (ref - ref.dot(n) * n).normalized()
    t2 = n.cross(t1).normalized()
    basis = Matrix((t1, t2, n)).transposed()

    faces: list[bmesh.types.BMFace] = []
    bud_r = radius * 0.34
    res = bmesh.ops.create_uvsphere(bm, u_segments=7, v_segments=3, radius=bud_r)
    for v in res["verts"]:
        p = Vector((v.co.x, v.co.y, v.co.z * 0.72))
        v.co = center + basis @ (p + Vector((0, 0, bud_r * 0.35)))
    vset = set(res["verts"])
    bfaces = [f for f in bm.faces if all(v in vset for v in f.verts)]
    _paint_faces(bm, bfaces, center_token, smooth=True)
    faces.extend(bfaces)

    for i in range(5):
        ang = spin + math.tau * i / 5.0
        ca, sa = math.cos(ang), math.sin(ang)
        p_len = radius * 1.00
        p_wid = radius * 0.46
        p_thk = radius * 0.18

        local_pts = [
            Vector((radius * 0.12, 0.0, 0.0)),
            Vector((p_len * 0.56, -p_wid, p_thk * 0.45)),
            Vector((p_len, 0.0, p_thk * 0.12)),
            Vector((p_len * 0.56, p_wid, p_thk * 0.45)),
            Vector((p_len * 0.52, 0.0, p_thk * 1.15)),
            Vector((p_len * 0.52, 0.0, -p_thk * 0.65)),
        ]
        pverts = []
        for lp in local_pts:
            rx = lp.x * ca - lp.y * sa
            ry = lp.x * sa + lp.y * ca
            pverts.append(bm.verts.new(center + basis @ Vector((rx, ry, lp.z))))

        tris = [
            (0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4),
            (1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5),
        ]
        pfaces = [bm.faces.new((pverts[a], pverts[b], pverts[c])) for a, b, c in tris]
        _paint_faces(bm, pfaces, petal_token, smooth=True)
        faces.extend(pfaces)

    return faces


def _add_grass_blade(
    bm: bmesh.types.BMesh,
    base: Vector,
    yaw: float,
    height: float,
    width: float,
    bend: float,
    token_base: str = "grass-dark-hi",
    token_tip: str = "grass-light",
    segments: int = 2,
) -> list[bmesh.types.BMFace]:
    """Create a closed 3-sided curved grass blade."""
    ca, sa = math.cos(yaw), math.sin(yaw)
    fwd = Vector((ca, sa, 0.0))
    right = Vector((-sa, ca, 0.0))
    up = Vector((0.0, 0.0, 1.0))

    rings = []
    for i in range(segments):
        t = i / segments
        w = width * (1.0 - 0.65 * t)
        thk = width * 0.36 * (1.0 - 0.60 * t)
        pos = base + fwd * (bend * (t ** 1.65)) + up * (height * t)
        v_l = bm.verts.new(pos - right * (w * 0.5))
        v_r = bm.verts.new(pos + right * (w * 0.5))
        v_b = bm.verts.new(pos - fwd * thk)
        rings.append((v_l, v_r, v_b))

    tip = bm.verts.new(base + fwd * bend + up * height)
    faces = []
    for i in range(segments - 1):
        a0, b0, c0 = rings[i]
        a1, b1, c1 = rings[i + 1]
        tok = token_base if i == 0 else token_tip
        sfaces = [
            bm.faces.new((a0, b0, b1, a1)),
            bm.faces.new((b0, c0, c1, b1)),
            bm.faces.new((c0, a0, a1, c1)),
        ]
        _paint_faces(bm, sfaces, tok, smooth=True)
        faces.extend(sfaces)

    a_last, b_last, c_last = rings[-1]
    tfaces = [
        bm.faces.new((a_last, b_last, tip)),
        bm.faces.new((b_last, c_last, tip)),
        bm.faces.new((c_last, a_last, tip)),
    ]
    _paint_faces(bm, tfaces, token_tip, smooth=True)
    faces.extend(tfaces)

    a0, b0, c0 = rings[0]
    bf = bm.faces.new((c0, b0, a0))
    _paint_faces(bm, [bf], token_base, smooth=True)
    faces.append(bf)
    return faces


# ---------------------------------------------------------------------------
# 1. SM_Env_Palm_B — Thick chunky serrated palm fronds, lean <= 15 deg, coconuts
# ---------------------------------------------------------------------------

def build_palm_b(collection: bpy.types.Collection) -> bpy.types.Object:
    bm = bmesh.new()

    # Gentle reverse lean (~5.5 deg <= 15 deg), total height ~4.55 m, full crown width ~4.8 m
    n_seg = 12
    trunk_h = 3.85
    pts = []
    rads = []
    ring_toks = []
    for i in range(n_seg + 1):
        t = i / n_seg
        x = -0.36 * (t ** 1.45) + 0.05 * math.sin(t * math.pi)
        y = -0.10 * (t ** 1.35)
        z = trunk_h * t
        base_r = 0.28 * (1.0 - 0.54 * (t ** 0.85))
        if i == 0:
            r = 0.32
        elif i == n_seg:
            r = 0.135
        else:
            r = base_r * (1.05 if (i % 2 == 1) else 0.96)
        pts.append(Vector((x, y, z)))
        rads.append(r)
        if i < n_seg:
            ring_toks.append("wood" if (i % 2 == 0) else "wood-light")

    _add_tube(bm, pts, rads, sides=12, token="wood", ring_tokens=ring_toks, flare_roots=(4, 0.15, 0.3))

    crown = pts[-1] + Vector((0.0, 0.0, 0.06))

    # Clear cluster of 4 plump brown coconuts beneath the crown
    coconuts = [
        (Vector((0.21, -0.16, -0.22)), 0.195, "wood-dark"),
        (Vector((-0.20, -0.18, -0.24)), 0.190, "wood"),
        (Vector((0.00, -0.27, -0.31)), 0.185, "wood-light"),
        (Vector((0.02, 0.21, -0.20)), 0.185, "wood-dark"),
    ]
    for off, rad, tok in coconuts:
        res = bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=rad)
        for v in res["verts"]:
            v.co = Vector((v.co.x, v.co.y, v.co.z * 1.15)) + crown + off
        vset = set(res["verts"])
        cfaces = [f for f in bm.faces if all(v in vset for v in f.verts)]
        _paint_faces(bm, cfaces, tok, smooth=True)

    # 10 thick, chunky continuous serrated fronds (broad 0.16-0.22m lobes, deep V-notches, arched droop)
    # 6 outer wide arching fronds
    for i in range(6):
        yaw = i * (math.tau / 6.0) + 0.22
        _add_serrated_continuous_frond(
            bm,
            origin=crown,
            yaw=yaw,
            pitch_start=0.60 + 0.06 * math.sin(i * 1.9),
            length=2.48 + 0.14 * math.cos(i * 2.1),
            max_half_width=0.56,
            droop=1.84,
            n_notches=6,
            notch_depth=0.48,
            thickness=0.075,
            v_fold=0.26,
            tok_top="grass-light" if (i % 2 == 0) else "grass-dark-hi",
            tok_midrib="grass-dark-hi",
            tok_bot="grass-dark",
        )
    # 4 upper rising fronds
    for i in range(4):
        yaw = i * (math.tau / 4.0) + 0.72
        _add_serrated_continuous_frond(
            bm,
            origin=crown + Vector((0, 0, 0.05)),
            yaw=yaw,
            pitch_start=0.98 + 0.05 * math.sin(i * 2.3),
            length=1.96 + 0.10 * math.cos(i * 1.7),
            max_half_width=0.48,
            droop=1.34,
            n_notches=5,
            notch_depth=0.46,
            thickness=0.068,
            v_fold=0.24,
            tok_top="grass-light",
            tok_midrib="grass-dark-hi",
            tok_bot="grass-dark",
        )

    # Central crown rosette cap
    res = bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=5, radius=0.24)
    for v in res["verts"]:
        v.co = Vector((v.co.x, v.co.y, v.co.z * 0.65)) + crown + Vector((0, 0, 0.10))
    vset = set(res["verts"])
    _paint_faces(bm, [f for f in bm.faces if all(v in vset for v in f.verts)], "grass-dark-hi", smooth=True)

    return _finalize_bmesh(bm, "SM_Env_Palm_B", collection)


# ---------------------------------------------------------------------------
# 2. SM_Env_TreeRound_A — 7 FULL puffed cloud spheres (H~0.82*W), scalloped rim
# ---------------------------------------------------------------------------

def build_tree_round_a(collection: bpy.types.Collection) -> bpy.types.Object:
    bm = bmesh.new()

    trunk_pts = [
        Vector((0.0, 0.0, 0.0)),
        Vector((0.02, -0.01, 0.44)),
        Vector((0.03, 0.01, 1.08)),
        Vector((0.0, 0.02, 1.82)),
    ]
    trunk_rads = [0.42, 0.26, 0.22, 0.20]
    _add_tube(bm, trunk_pts, trunk_rads, sides=10, token="wood", flare_roots=(5, 0.28, 0.2))

    for ang in (0.4, 2.5, 4.6):
        ca, sa = math.cos(ang), math.sin(ang)
        rpts = [
            Vector((ca * 0.15, sa * 0.15, 0.38)),
            Vector((ca * 0.44, sa * 0.44, 0.14)),
            Vector((ca * 0.64, sa * 0.64, 0.02)),
        ]
        _add_tube(bm, rpts, [0.13, 0.09, 0.03], sides=6, token="wood")

    branches = [
        ([Vector((0.0, 0.02, 1.65)), Vector((-0.48, -0.10, 2.28)), Vector((-0.88, -0.18, 2.82))], [0.15, 0.11, 0.07]),
        ([Vector((0.0, 0.02, 1.68)), Vector((0.50, 0.12, 2.34)), Vector((0.92, 0.18, 2.88))], [0.15, 0.11, 0.07]),
        ([Vector((0.0, 0.02, 1.72)), Vector((0.08, -0.40, 2.42)), Vector((0.16, -0.68, 3.05))], [0.14, 0.10, 0.07]),
        ([Vector((0.0, 0.02, 1.72)), Vector((-0.10, 0.40, 2.44)), Vector((-0.18, 0.68, 3.08))], [0.13, 0.09, 0.06]),
    ]
    for bpts, brads in branches:
        _add_tube(bm, bpts, brads, sides=7, token="wood")

    # 7 BIG FULL PUFFED CLOUD SPHERES (H ≈ 0.82 * W, NOT flat discs!) stacked into tall round canopy
    # Rich colors: top = grass-light, body = grass-dark-hi, underside = grass-dark / grass-dark-lo
    spheres = [
        # (center, radius_xy, height_ratio, lobes, phase)
        # Summit center sphere
        (Vector((0.0, 0.0, 4.02)), 1.12, 0.86, 8, 0.15),
        # Front-center big hero sphere (signature of ENV-KIT-NATURE #3)
        (Vector((0.18, -0.82, 3.22)), 1.02, 0.84, 8, 0.70),
        # Left upper-mid sphere
        (Vector((-1.04, -0.16, 3.22)), 0.98, 0.82, 7, 1.35),
        # Right upper-mid sphere
        (Vector((1.06, 0.14, 3.28)), 0.98, 0.82, 7, 2.10),
        # Back-left sphere
        (Vector((-0.58, 0.84, 3.44)), 0.94, 0.82, 7, 2.85),
        # Back-right sphere
        (Vector((0.64, 0.80, 3.40)), 0.92, 0.82, 7, 0.45),
        # Lower front-left/right accent sphere
        (Vector((-0.68, -0.68, 2.74)), 0.72, 0.78, 6, 1.80),
        (Vector((0.82, -0.58, 2.78)), 0.72, 0.78, 6, 2.40),
    ]
    for c, rxy, hr, lobes, ph in spheres:
        _add_puffed_scallop_sphere(
            bm,
            center=c,
            radius_xy=rxy,
            height_ratio=hr,
            u_segs=18,
            v_rings=9,
            lobes=lobes,
            lobe_amp=0.19,
            phase=ph,
            flatten_bottom=0.14,
            top_token="grass-light",
            mid_token="grass-dark-hi",
            low_token="grass-dark",
            under_token="grass-dark-lo",
        )

    return _finalize_bmesh(bm, "SM_Env_TreeRound_A", collection)


# ---------------------------------------------------------------------------
# 3. SM_Env_TreeRound_B — Twisted trunk, wide boughs, 5 puffed tiers (H~0.60*W)
# ---------------------------------------------------------------------------

def build_tree_round_b(collection: bpy.types.Collection) -> bpy.types.Object:
    bm = bmesh.new()

    trunk_pts = [
        Vector((0.0, 0.0, 0.0)),
        Vector((-0.08, 0.04, 0.52)),
        Vector((0.06, -0.04, 1.15)),
        Vector((0.12, 0.02, 1.72)),
    ]
    trunk_rads = [0.64, 0.40, 0.33, 0.28]
    _add_tube(
        bm,
        trunk_pts,
        trunk_rads,
        sides=12,
        token="wood",
        flare_roots=(5, 0.34, 0.4),
        twist_total=0.85,
        flute_lobes=5,
        flute_amp=0.10,
    )

    for ang, rlen in [(0.15, 1.02), (1.35, 0.92), (2.55, 0.98), (3.85, 0.95), (5.05, 0.94)]:
        ca, sa = math.cos(ang), math.sin(ang)
        rpts = [
            Vector((ca * 0.20, sa * 0.20, 0.64)),
            Vector((ca * (rlen * 0.48), sa * (rlen * 0.48), 0.26)),
            Vector((ca * (rlen * 0.82), sa * (rlen * 0.82), 0.09)),
            Vector((ca * rlen, sa * rlen, 0.025)),
        ]
        _add_tube(bm, rpts, [0.19, 0.14, 0.085, 0.03], sides=7, token="wood")

    boughs = [
        ([Vector((0.08, 0.0, 1.56)), Vector((-0.68, -0.10, 2.08)), Vector((-1.46, -0.15, 2.48)), Vector((-1.98, -0.18, 2.82))], [0.22, 0.17, 0.12, 0.08]),
        ([Vector((-0.78, -0.08, 2.16)), Vector((-1.10, 0.18, 2.86)), Vector((-1.20, 0.24, 3.35))], [0.13, 0.10, 0.07]),
        ([Vector((0.10, 0.02, 1.62)), Vector((0.80, 0.06, 2.15)), Vector((1.50, 0.12, 2.52)), Vector((1.92, 0.16, 2.84))], [0.21, 0.16, 0.11, 0.075]),
        ([Vector((0.76, 0.06, 2.18)), Vector((1.04, -0.14, 2.88)), Vector((1.10, -0.18, 3.36))], [0.13, 0.10, 0.07]),
        ([Vector((0.08, 0.02, 1.68)), Vector((-0.08, 0.10, 2.48)), Vector((0.02, 0.06, 3.35))], [0.19, 0.14, 0.09]),
        ([Vector((0.28, -0.06, 1.88)), Vector((0.40, -0.78, 2.46)), Vector((0.32, -1.20, 2.92))], [0.15, 0.11, 0.07]),
        ([Vector((-0.24, 0.08, 1.90)), Vector((-0.34, 0.80, 2.50)), Vector((-0.28, 1.20, 2.98))], [0.15, 0.11, 0.07]),
    ]
    for bpts, brads in boughs:
        _add_tube(bm, bpts, brads, sides=7, token="wood")

    # 6 puffed oblate cloud spheres (H ≈ 0.60 * W) seated on the spreading boughs
    tiers = [
        # (center, radius_xy, height_ratio, lobes, phase)
        (Vector((0.0, 0.0, 3.96)), 1.56, 0.62, 9, 0.20),
        (Vector((-1.92, -0.16, 3.04)), 1.24, 0.58, 8, 0.90),
        (Vector((1.88, 0.16, 3.02)), 1.22, 0.58, 8, 1.70),
        (Vector((-1.04, 0.36, 3.56)), 1.22, 0.60, 8, 2.40),
        (Vector((1.02, -0.32, 3.52)), 1.20, 0.60, 8, 0.50),
        (Vector((0.18, -1.18, 3.16)), 1.14, 0.58, 7, 1.30),
        (Vector((-0.18, 1.18, 3.22)), 1.14, 0.58, 7, 2.80),
    ]
    for c, rxy, hr, lobes, ph in tiers:
        _add_puffed_scallop_sphere(
            bm,
            center=c,
            radius_xy=rxy,
            height_ratio=hr,
            u_segs=18,
            v_rings=9,
            lobes=lobes,
            lobe_amp=0.20,
            phase=ph,
            flatten_bottom=0.22,
            top_token="grass-light",
            mid_token="grass-dark-hi",
            low_token="grass-dark",
            under_token="grass-dark-lo",
        )

    return _finalize_bmesh(bm, "SM_Env_TreeRound_B", collection)


# ---------------------------------------------------------------------------
# 4. SM_Env_Pine — 5 drooping scalloped tiers, DEEP pine green (grass-dark / dark-lo)
# ---------------------------------------------------------------------------

def build_pine(collection: bpy.types.Collection) -> bpy.types.Object:
    bm = bmesh.new()

    _add_tube(
        bm,
        [Vector((0, 0, 0.0)), Vector((0, 0, 0.55)), Vector((0, 0, 1.25))],
        [0.34, 0.25, 0.18],
        sides=10,
        token="wood",
        flare_roots=(4, 0.14, 0.0),
    )

    # Strictly deep evergreen palette: grass-dark primary + grass-dark-lo underside/lower tiers
    tiers = [
        # (z_bot, z_top, r_bot, r_top, lobes, phase, tok_top, tok_mid, tok_under)
        (0.84, 2.08, 1.50, 0.70, 9, 0.00, "grass-dark", "grass-dark", "grass-dark-lo"),
        (1.64, 2.78, 1.26, 0.56, 8, 0.40, "grass-dark", "grass-dark", "grass-dark-lo"),
        (2.38, 3.46, 1.02, 0.42, 7, 0.18, "grass-dark", "grass-dark", "grass-dark-lo"),
        (3.08, 4.08, 0.76, 0.26, 6, 0.54, "grass-dark", "grass-dark", "grass-dark-lo"),
        (3.72, 4.88, 0.50, 0.00, 5, 0.22, "grass-dark-hi", "grass-dark", "grass-dark-lo"),
    ]

    for zb, zt, rb, rt, lobes, phase, tok_top, tok_mid, tok_under in tiers:
        n_ang = lobes * 4
        rings = []
        v_steps = 6
        for vi in range(v_steps):
            if vi == 0:
                r_base = rb * 0.90
                z_base = zb - 0.06
                scallop_amp = 0.20
                z_dip_amp = 0.14
            elif vi == v_steps - 1 and rt <= 0.001:
                r_base = 0.055
                z_base = zt - 0.05
                scallop_amp = 0.0
                z_dip_amp = 0.0
            else:
                tt = (vi - 1) / (v_steps - 2)
                r_base = rb * ((1.0 - tt) ** 0.82) + rt * tt
                z_base = zb + (zt - zb) * tt
                scallop_amp = 0.24 * ((1.0 - tt) ** 1.15)
                z_dip_amp = 0.16 * ((1.0 - tt) ** 1.30)

            ring = []
            for s in range(n_ang):
                ang = math.tau * s / n_ang
                wave = math.cos(lobes * ang + phase)
                r = r_base * (1.0 + scallop_amp * wave)
                z = z_base - z_dip_amp * (0.5 + 0.5 * wave)
                ring.append(bm.verts.new(Vector((math.cos(ang) * r, math.sin(ang) * r, z))))
            rings.append(ring)

        for vi in range(len(rings) - 1):
            r0 = rings[vi]
            r1 = rings[vi + 1]
            tok = tok_under if vi == 0 else (tok_mid if vi <= 2 else tok_top)
            sfaces = [bm.faces.new((r0[s], r0[(s + 1) % n_ang], r1[(s + 1) % n_ang], r1[s])) for s in range(n_ang)]
            _paint_faces(bm, sfaces, tok, smooth=True)

        under_center = bm.verts.new(Vector((0.0, 0.0, zb + 0.18)))
        r0 = rings[0]
        bfaces = [bm.faces.new((r0[(s + 1) % n_ang], r0[s], under_center)) for s in range(n_ang)]
        _paint_faces(bm, bfaces, "grass-dark-lo", smooth=True)

        top_center = bm.verts.new(Vector((0.0, 0.0, zt + (0.04 if rt <= 0.001 else 0.0))))
        rl = rings[-1]
        tfaces = [bm.faces.new((rl[s], rl[(s + 1) % n_ang], top_center)) for s in range(n_ang)]
        _paint_faces(bm, tfaces, tok_top, smooth=True)

    return _finalize_bmesh(bm, "SM_Env_Pine", collection)


# ---------------------------------------------------------------------------
# 5 & 6. SM_Env_FlowerBush_Yellow / _Pink — Solid round dome (1.18m) + leaf scales + 8 flowers
# ---------------------------------------------------------------------------

def build_flower_bush(
    collection: bpy.types.Collection,
    name: str,
    flower_token: str,
    center_token: str,
    seed: int,
) -> bpy.types.Object:
    bm = bmesh.new()
    rng = random.Random(seed)

    # Full solid round dome (height ≈ width ≈ 1.15 - 1.28 m)
    core_center = Vector((0.0, 0.0, 0.56))
    core_r = 0.62
    _add_puffed_scallop_sphere(
        bm,
        center=core_center,
        radius_xy=core_r,
        height_ratio=0.92,
        u_segs=14,
        v_rings=8,
        lobes=7,
        lobe_amp=0.10,
        phase=rng.uniform(0, math.tau),
        flatten_bottom=0.14,
        top_token="grass-dark-hi",
        mid_token="grass-dark",
        low_token="grass-dark-lo",
        under_token="grass-dark-lo",
    )

    # 84 overlapping broad leaf scales shingled densely across the dome (zero patchy gaps)
    # 84 * 8 tris = 672 tris -> lush shingled foliage exactly like ENV-KIT-NATURE!
    n_leaves = 84
    golden = math.pi * (3.0 - math.sqrt(5.0))
    for i in range(n_leaves):
        t = (i + 0.5) / n_leaves
        el = math.radians(-22.0 + 106.0 * (t ** 0.88))
        az = i * golden + rng.uniform(-0.08, 0.08)
        dir_v = Vector((math.cos(el) * math.cos(az), math.cos(el) * math.sin(az), math.sin(el))).normalized()
        surf_pt = core_center + Vector((dir_v.x * core_r * 0.96, dir_v.y * core_r * 0.96, dir_v.z * core_r * 0.90))

        # Tangent points upward/outward like shingled leaves
        up_proj = Vector((0, 0, 1)) - dir_v * dir_v.z
        if up_proj.length < 0.08:
            tang = Vector((math.cos(az), math.sin(az), 0.0))
        else:
            tang = up_proj.normalized()
            side_t = dir_v.cross(tang).normalized()
            # Slight fan variation so shingles interlock organically
            ang_fan = rng.uniform(-0.55, 0.55)
            tang = (tang * math.cos(ang_fan) + side_t * math.sin(ang_fan)).normalized()

        if dir_v.z > 0.42:
            tok_t = "grass-light"
        elif dir_v.z > -0.05:
            tok_t = "grass-dark-hi" if (i % 3 != 0) else "grass-light"
        else:
            tok_t = "grass-dark"

        _add_leaf_scale(
            bm,
            center=surf_pt,
            normal=dir_v,
            tangent=tang,
            length=0.34 + rng.uniform(-0.03, 0.04),
            width=0.25 + rng.uniform(-0.02, 0.03),
            thickness=0.055,
            tok_top=tok_t,
            tok_bot="grass-dark-lo",
        )

    # 8 prominent 5-petal flowers (diameter 0.22 - 0.24 m => radius 0.11 - 0.12 m, actually scale 0.13-0.14 for bold read)
    # Wait: petal length = radius*1.0 -> diameter = 2*radius = 0.22 m when radius = 0.11 m. Use radius 0.115-0.125 (dia 0.23-0.25 m)
    # so they sit proudly on the 1.26 m dome just like concept!
    flower_spots = [
        (-74, 20, 0.125),
        (-114, 24, 0.130),
        (-30, 26, 0.120),
        (-152, 26, 0.120),
        (34, 28, 0.125),
        (118, 28, 0.125),
        (-86, 58, 0.125),
        (60, 62, 0.120),
    ]
    for az_d, el_d, frad in flower_spots:
        az = math.radians(az_d + rng.uniform(-6, 6))
        el = math.radians(el_d + rng.uniform(-4, 4))
        dir_v = Vector((math.cos(el) * math.cos(az), math.cos(el) * math.sin(az), math.sin(el))).normalized()
        pos = core_center + Vector((dir_v.x * (core_r + 0.085), dir_v.y * (core_r + 0.085), dir_v.z * (core_r * 0.92 + 0.08)))
        _add_flower_5petal(
            bm,
            center=pos,
            normal=dir_v,
            radius=frad,
            petal_token=flower_token,
            center_token=center_token,
            spin=rng.uniform(0, math.tau),
        )

    return _finalize_bmesh(bm, name, collection)


# ---------------------------------------------------------------------------
# 7. SM_Env_Fern_Cyan — 12 wide continuous serrated fronds (360 deg) + 4 bold cyan flowers
# ---------------------------------------------------------------------------

def build_fern_cyan(collection: bpy.types.Collection) -> bpy.types.Object:
    bm = bmesh.new()

    # 7 outer wide continuous serrated fronds (360 deg full rosette)
    for i in range(7):
        yaw = i * (math.tau / 7.0) + 0.18
        _add_serrated_continuous_frond(
            bm,
            origin=Vector((0.0, 0.0, 0.08)),
            yaw=yaw,
            pitch_start=0.78 + 0.05 * math.sin(i * 1.7),
            length=0.94 + 0.05 * math.cos(i * 2.1),
            max_half_width=0.26,
            droop=0.44,
            n_notches=6,
            notch_depth=0.48,
            thickness=0.032,
            v_fold=0.14,
            tok_top="grass-dark-hi" if (i % 2 == 0) else "grass-light",
            tok_midrib="grass-dark",
            tok_bot="grass-dark",
        )
    # 5 inner taller continuous serrated fronds framing the cyan heart (height ~0.76 m)
    for i in range(5):
        yaw = i * (math.tau / 5.0) + 0.58
        _add_serrated_continuous_frond(
            bm,
            origin=Vector((0.0, 0.0, 0.12)),
            yaw=yaw,
            pitch_start=1.22 + 0.04 * math.cos(i * 1.9),
            length=0.82,
            max_half_width=0.23,
            droop=0.22,
            n_notches=5,
            notch_depth=0.46,
            thickness=0.028,
            v_fold=0.12,
            tok_top="grass-light",
            tok_midrib="grass-dark-hi",
            tok_bot="grass-dark",
        )

    # 4 bold cyan 5-petal flowers raised clearly at the heart (ENV-KIT-NATURE #8)
    cyan_spots = [
        (Vector((0.00, 0.04, 0.48)), Vector((0.0, -0.22, 1.0)), 0.165, 0.15),
        (Vector((-0.22, -0.06, 0.40)), Vector((-0.25, -0.35, 1.0)), 0.155, 0.85),
        (Vector((0.22, -0.05, 0.41)), Vector((0.25, -0.35, 1.0)), 0.155, 1.55),
        (Vector((0.02, -0.22, 0.34)), Vector((0.0, -0.45, 1.0)), 0.145, 2.25),
    ]
    for pos, nrm, rad, sp in cyan_spots:
        _add_flower_5petal(
            bm,
            center=pos,
            normal=nrm,
            radius=rad,
            petal_token="select-glow",
            center_token="foam",
            spin=sp,
        )

    return _finalize_bmesh(bm, "SM_Env_Fern_Cyan", collection)


# ---------------------------------------------------------------------------
# 8, 9, 10. SM_Env_Rock_A / _B / _C — Faceted beveled rocks (approved direction)
# ---------------------------------------------------------------------------

def _add_faceted_rock(
    bm: bmesh.types.BMesh,
    center: Vector,
    scale: Vector,
    seed: int,
    n_cuts: int = 8,
    bevel_width: float = 0.055,
    flat_top: bool = False,
    rot_euler: Optional[Euler] = None,
) -> list[bmesh.types.BMFace]:
    """Build a crisp faceted stylized boulder using bisect_plane + dissolve + light edge bevel."""
    rng = random.Random(seed)
    tmp = bmesh.new()
    bmesh.ops.create_icosphere(tmp, subdivisions=1, radius=1.0)

    for v in tmp.verts:
        v.co = Vector((v.co.x * scale.x, v.co.y * scale.y, v.co.z * scale.z))

    bmesh.ops.bisect_plane(
        tmp,
        geom=tmp.verts[:] + tmp.edges[:] + tmp.faces[:],
        plane_co=Vector((0.0, 0.0, -scale.z * 0.42)),
        plane_no=Vector((0.0, 0.0, -1.0)),
        clear_outer=True,
        use_snap_center=False,
    )
    bmesh.ops.contextual_create(tmp, geom=[e for e in tmp.edges if e.is_boundary])

    if flat_top:
        bmesh.ops.bisect_plane(
            tmp,
            geom=tmp.verts[:] + tmp.edges[:] + tmp.faces[:],
            plane_co=Vector((0.0, 0.0, scale.z * 0.48)),
            plane_no=Vector((rng.uniform(-0.08, 0.08), rng.uniform(-0.08, 0.08), 1.0)).normalized(),
            clear_outer=True,
            use_snap_center=False,
        )
        bmesh.ops.contextual_create(tmp, geom=[e for e in tmp.edges if e.is_boundary])

    for i in range(n_cuts):
        ang = (math.tau * i / n_cuts) + rng.uniform(-0.22, 0.22)
        elev = rng.uniform(0.08, 0.62) if not flat_top else rng.uniform(-0.05, 0.25)
        n = Vector((math.cos(elev) * math.cos(ang), math.cos(elev) * math.sin(ang), math.sin(elev))).normalized()
        r_ellip = 1.0 / math.sqrt(
            (n.x / max(scale.x, 1e-4)) ** 2
            + (n.y / max(scale.y, 1e-4)) ** 2
            + (n.z / max(scale.z, 1e-4)) ** 2
        )
        dist = r_ellip * rng.uniform(0.74, 0.86)
        bmesh.ops.bisect_plane(
            tmp,
            geom=tmp.verts[:] + tmp.edges[:] + tmp.faces[:],
            plane_co=n * dist,
            plane_no=n,
            clear_outer=True,
            use_snap_center=False,
        )
        b_edges = [e for e in tmp.edges if e.is_boundary]
        if b_edges:
            bmesh.ops.contextual_create(tmp, geom=b_edges)

    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
    bmesh.ops.dissolve_limit(
        tmp,
        angle_limit=math.radians(15.0),
        verts=tmp.verts[:],
        edges=tmp.edges[:],
        delimit={'NORMAL'},
    )
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)

    if bevel_width > 0.0 and tmp.edges:
        bmesh.ops.bevel(
            tmp,
            geom=list(tmp.edges),
            offset=bevel_width,
            segments=1,
            profile=0.5,
            affect='EDGES',
            clamp_overlap=True,
        )
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)

    rot_mat = rot_euler.to_matrix() if rot_euler is not None else Matrix.Identity(3)
    for v in tmp.verts:
        v.co = (rot_mat @ v.co) + center

    tmp.faces.ensure_lookup_table()
    tmp.normal_update()
    vert_map = {v: bm.verts.new(v.co) for v in tmp.verts}

    sun_dir = Vector((-0.55, -0.45, 0.70)).normalized()
    created: list[bmesh.types.BMFace] = []
    for f in tmp.faces:
        nf = bm.faces.new([vert_map[v] for v in f.verts])
        nrm = f.normal
        lit = nrm.dot(sun_dir)
        if nrm.z > 0.58:
            tok = "path-light"
        elif lit > 0.25:
            tok = "path"
        elif lit > -0.18:
            tok = "cliff-light"
        elif lit > -0.50:
            tok = "cliff"
        else:
            tok = "cliff-dark"
        _paint_faces(bm, [nf], tok, smooth=False)
        created.append(nf)

    tmp.free()
    return created


def build_rock_a(collection: bpy.types.Collection) -> bpy.types.Object:
    bm = bmesh.new()
    _add_faceted_rock(
        bm, Vector((0.0, 0.06, 0.62)), Vector((0.68, 0.56, 0.96)),
        seed=311, n_cuts=9, bevel_width=0.055, rot_euler=Euler((0.04, -0.05, 0.25)),
    )
    _add_faceted_rock(
        bm, Vector((-0.68, -0.04, 0.30)), Vector((0.42, 0.38, 0.50)),
        seed=312, n_cuts=7, bevel_width=0.042, rot_euler=Euler((0.02, 0.14, -0.45)),
    )
    _add_faceted_rock(
        bm, Vector((0.66, -0.06, 0.34)), Vector((0.44, 0.40, 0.54)),
        seed=313, n_cuts=7, bevel_width=0.045, rot_euler=Euler((0.06, -0.12, 0.55)),
    )
    _add_faceted_rock(bm, Vector((-0.28, -0.48, 0.14)), Vector((0.28, 0.24, 0.22)), seed=314, n_cuts=5, bevel_width=0.025)
    _add_faceted_rock(bm, Vector((0.34, -0.50, 0.15)), Vector((0.30, 0.25, 0.23)), seed=315, n_cuts=5, bevel_width=0.025)
    _add_faceted_rock(bm, Vector((0.04, -0.64, 0.06)), Vector((0.12, 0.10, 0.09)), seed=316, n_cuts=4, bevel_width=0.0)
    return _finalize_bmesh(bm, "SM_Env_Rock_A", collection)


def build_rock_b(collection: bpy.types.Collection) -> bpy.types.Object:
    bm = bmesh.new()
    _add_faceted_rock(
        bm, Vector((0.06, 0.08, 0.48)), Vector((0.80, 0.64, 0.74)),
        seed=411, n_cuts=9, bevel_width=0.052, rot_euler=Euler((0.06, -0.14, -0.20)),
    )
    _add_faceted_rock(
        bm, Vector((-0.56, -0.18, 0.28)), Vector((0.52, 0.44, 0.44)),
        seed=412, n_cuts=7, bevel_width=0.042, rot_euler=Euler((0.04, 0.10, 0.35)),
    )
    _add_faceted_rock(
        bm, Vector((0.60, -0.26, 0.24)), Vector((0.40, 0.34, 0.36)),
        seed=413, n_cuts=7, bevel_width=0.036, rot_euler=Euler((0.0, -0.08, 0.25)),
    )
    _add_faceted_rock(bm, Vector((0.14, -0.52, 0.12)), Vector((0.28, 0.23, 0.19)), seed=414, n_cuts=6, bevel_width=0.026)

    tuft_base = Vector((0.36, -0.32, 0.34))
    for yaw, h, bnd in [(-0.9, 0.38, 0.14), (-0.2, 0.44, 0.15), (0.7, 0.36, 0.13), (2.0, 0.34, 0.12), (-1.9, 0.37, 0.13)]:
        _add_grass_blade(bm, tuft_base, yaw, h, 0.086, bnd, token_base="grass-dark", token_tip="grass-light", segments=2)

    return _finalize_bmesh(bm, "SM_Env_Rock_B", collection)


def build_rock_c(collection: bpy.types.Collection) -> bpy.types.Object:
    bm = bmesh.new()
    _add_faceted_rock(
        bm, Vector((0.06, 0.14, 0.34)), Vector((0.92, 0.64, 0.42)),
        seed=511, n_cuts=8, bevel_width=0.042, flat_top=True, rot_euler=Euler((0.01, -0.03, 0.12)),
    )
    _add_faceted_rock(
        bm, Vector((-0.52, -0.20, 0.20)), Vector((0.60, 0.44, 0.28)),
        seed=512, n_cuts=7, bevel_width=0.035, flat_top=True, rot_euler=Euler((0.0, 0.03, -0.18)),
    )
    _add_faceted_rock(
        bm, Vector((0.46, -0.26, 0.16)), Vector((0.48, 0.36, 0.22)),
        seed=513, n_cuts=7, bevel_width=0.032, flat_top=True, rot_euler=Euler((0.0, 0.0, 0.10)),
    )
    _add_faceted_rock(bm, Vector((0.82, -0.24, 0.09)), Vector((0.18, 0.15, 0.12)), seed=514, n_cuts=5, bevel_width=0.020)
    _add_faceted_rock(bm, Vector((-0.36, -0.58, 0.05)), Vector((0.12, 0.10, 0.07)), seed=515, n_cuts=5, bevel_width=0.015)

    left_base = Vector((-0.74, 0.08, 0.26))
    for yaw, h, bnd in [(2.1, 0.38, 0.15), (2.9, 0.42, 0.16), (3.8, 0.35, 0.13), (1.3, 0.34, 0.13)]:
        _add_grass_blade(bm, left_base, yaw, h, 0.084, bnd, token_base="grass-dark", token_tip="grass-light", segments=2)

    right_base = Vector((0.48, -0.50, 0.08))
    for yaw, h, bnd in [(-0.8, 0.32, 0.14), (-0.1, 0.36, 0.15), (0.7, 0.30, 0.13), (-1.7, 0.31, 0.13)]:
        _add_grass_blade(bm, right_base, yaw, h, 0.086, bnd, token_base="grass-dark-hi", token_tip="grass-light-hi", segments=2)

    return _finalize_bmesh(bm, "SM_Env_Rock_C", collection)


# ---------------------------------------------------------------------------
# 11. SM_Env_GrassTuft — Lightweight 7-blade stylized grass tuft (<= 150 tris)
# ---------------------------------------------------------------------------

def build_grass_tuft(collection: bpy.types.Collection) -> bpy.types.Object:
    bm = bmesh.new()
    blades = [
        (Vector((0.00, 0.00, 0.0)), 0.20, 0.33, 0.072, 0.12, "grass-light-hi"),
        (Vector((0.03, -0.02, 0.0)), 1.10, 0.29, 0.068, 0.13, "grass-light"),
        (Vector((-0.03, 0.02, 0.0)), 2.05, 0.31, 0.070, 0.12, "grass-light-hi"),
        (Vector((-0.02, -0.03, 0.0)), 3.00, 0.28, 0.066, 0.13, "grass-light"),
        (Vector((0.02, 0.03, 0.0)), 3.95, 0.30, 0.068, 0.12, "grass-light-hi"),
        (Vector((0.00, -0.02, 0.0)), 4.90, 0.26, 0.064, 0.11, "grass-light"),
        (Vector((0.01, 0.01, 0.0)), 5.80, 0.27, 0.065, 0.12, "grass-dark-hi"),
    ]
    for off, yaw, h, w, bnd, tok_tip in blades:
        _add_grass_blade(bm, off, yaw, h, w, bnd, token_base="grass-dark-hi", token_tip=tok_tip, segments=2)

    return _finalize_bmesh(bm, "SM_Env_GrassTuft", collection)


# ---------------------------------------------------------------------------
# Normal verification & LOD1 generation
# ---------------------------------------------------------------------------

def check_inward_faces(obj: bpy.types.Object) -> dict:
    """Verify 0 inward faces by checking signed volume of every closed connected component."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()
    bm.verts.ensure_lookup_table()

    visited = set()
    closed_ok = 0
    closed_flipped = 0
    open_components = 0

    for f in bm.faces:
        if f.index in visited:
            continue
        stack = [f]
        comp = []
        visited.add(f.index)
        while stack:
            cur = stack.pop()
            comp.append(cur)
            for e in cur.edges:
                for nf in e.link_faces:
                    if nf.index not in visited:
                        visited.add(nf.index)
                        stack.append(nf)

        is_closed = all(len(e.link_faces) == 2 for cf in comp for e in cf.edges)
        if not is_closed:
            open_components += 1
            continue

        vol = 0.0
        for cf in comp:
            v0 = cf.verts[0].co
            for i in range(1, len(cf.verts) - 1):
                v1 = cf.verts[i].co
                v2 = cf.verts[i + 1].co
                vol += v0.dot(v1.cross(v2)) / 6.0
        if vol >= 0.0:
            closed_ok += 1
        else:
            closed_flipped += 1

    bm.free()
    return {
        "closed_ok": closed_ok,
        "closed_flipped": closed_flipped,
        "open_components": open_components,
    }


def make_lod1_copy(obj: bpy.types.Object, collection: bpy.types.Collection, ratio: float = 0.50) -> bpy.types.Object:
    """Create a ~50% triangle LOD1 sibling object with outward normals preserved."""
    lod1_mesh = obj.data.copy()
    lod1_name = f"{obj.name}_LOD1"
    lod1_mesh.name = lod1_name
    lod1 = bpy.data.objects.new(lod1_name, lod1_mesh)
    collection.objects.link(lod1)

    mod = lod1.modifiers.new(name="Decimate", type="DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = ratio
    mod.use_collapse_triangulate = True

    depsgraph = bpy.context.evaluated_depsgraph_get()
    eval_obj = lod1.evaluated_get(depsgraph)
    new_mesh = bpy.data.meshes.new_from_object(eval_obj)
    lod1.modifiers.clear()
    lod1.data = new_mesh
    bpy.data.meshes.remove(lod1_mesh)
    new_mesh.name = lod1_name

    bm = bmesh.new()
    bm.from_mesh(new_mesh)
    bm.faces.ensure_lookup_table()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    visited = set()
    for f in bm.faces:
        if f.index in visited:
            continue
        stack = [f]
        comp = []
        visited.add(f.index)
        while stack:
            cur = stack.pop()
            comp.append(cur)
            for e in cur.edges:
                for nf in e.link_faces:
                    if nf.index not in visited:
                        visited.add(nf.index)
                        stack.append(nf)
        if all(len(e.link_faces) == 2 for cf in comp for e in cf.edges):
            vol = 0.0
            for cf in comp:
                v0 = cf.verts[0].co
                for i in range(1, len(cf.verts) - 1):
                    vol += v0.dot(cf.verts[i].co.cross(cf.verts[i + 1].co)) / 6.0
            if vol < 0.0:
                bmesh.ops.reverse_faces(bm, faces=comp)

    bm.to_mesh(new_mesh)
    bm.free()
    new_mesh.update()
    return lod1


# ---------------------------------------------------------------------------
# Master builder
# ---------------------------------------------------------------------------

BUILDERS = [
    ("SM_Env_Palm_B", build_palm_b, 3000, True),
    ("SM_Env_TreeRound_A", build_tree_round_a, 4000, True),
    ("SM_Env_TreeRound_B", build_tree_round_b, 4000, True),
    ("SM_Env_Pine", build_pine, 2500, True),
    ("SM_Env_FlowerBush_Yellow", lambda col: build_flower_bush(col, "SM_Env_FlowerBush_Yellow", "flower-yellow", "roof-orange", 601), 2000, False),
    ("SM_Env_FlowerBush_Pink", lambda col: build_flower_bush(col, "SM_Env_FlowerBush_Pink", "flower-pink", "flower-yellow", 602), 2000, False),
    ("SM_Env_Fern_Cyan", build_fern_cyan, 1500, False),
    ("SM_Env_Rock_A", build_rock_a, 1200, False),
    ("SM_Env_Rock_B", build_rock_b, 1200, False),
    ("SM_Env_Rock_C", build_rock_c, 1200, False),
    ("SM_Env_GrassTuft", build_grass_tuft, 150, False),
]


def build_all(export: bool = False) -> dict[str, dict]:
    """Build all 11 nature kit assets at origin in collection 'NatureKit_Assets'."""
    scene = bpy.context.scene
    old_col = bpy.data.collections.get("NatureKit_Assets")
    if old_col is not None:
        for obj in list(old_col.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(old_col)

    col = bpy.data.collections.new("NatureKit_Assets")
    scene.collection.children.link(col)

    out_dir = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "Models" / "Environment"
    results = {}

    for name, fn, max_tris, is_tree in BUILDERS:
        obj = fn(col)
        st = stats(obj)
        nchk = check_inward_faces(obj)
        lod1 = None
        lod1_st = None
        lod1_nchk = None
        if is_tree and st["tris"] > 2000:
            lod1 = make_lod1_copy(obj, col, ratio=0.50)
            lod1_st = stats(lod1)
            lod1_nchk = check_inward_faces(lod1)

        if export:
            if lod1 is not None:
                orig_name = obj.name
                obj.name = f"{orig_name}_LOD0"
                with bpy.context.temp_override(selected_objects=[obj, lod1], active_object=obj):
                    export_fbx([obj, lod1], out_dir / f"{orig_name}.fbx", kind="static")
                obj.name = orig_name
            else:
                with bpy.context.temp_override(selected_objects=[obj], active_object=obj):
                    export_fbx(obj, out_dir / f"{name}.fbx", kind="static")

        results[name] = {
            "obj": obj,
            "lod1": lod1,
            "stats": st,
            "lod1_stats": lod1_st,
            "lod1_normals": lod1_nchk,
            "max_tris": max_tris,
            "normals": nchk,
        }
        lod_msg = f" | LOD1={lod1_st['tris']} tris (flip={lod1_nchk['closed_flipped']})" if lod1_st else ""
        over = " [OVER!]" if st["tris"] > max_tris else ""
        print(
            f"{name:26s} tris={st['tris']:4d}/{max_tris:4d}{over} "
            f"dims=({st['dims'][0]:.2f},{st['dims'][1]:.2f},{st['dims'][2]:.2f}) "
            f"mats={st['materials']} ok={nchk['closed_ok']} flip={nchk['closed_flipped']} open={nchk['open_components']}{lod_msg}"
        )

    return results


if __name__ == "__main__":
    export_flag = "--export" in sys.argv
    build_all(export=export_flag)
