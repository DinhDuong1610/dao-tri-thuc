"""T-125b — Independent FBX verifier + lineup & island-context preview renderer.

Imports the 9 exported FBX files, verifies tris/mats/dims/pivot/normals (0 inward),
and renders:
  (a) docs/ai/reports/T-125b/lineup_render.png (and stitched lineup_compare.webp)
  (b) docs/ai/reports/T-125b/island_context.webp
"""

from __future__ import annotations

import math
import sys
from pathlib import Path

import bpy
import bmesh
from mathutils import Euler, Vector

REPO_ROOT = Path(r"D:\IT\TRAINING\UNITY\dtt-wt\GM1-slot")
TOOLS_BLENDER = REPO_ROOT / "tools" / "blender"
if str(TOOLS_BLENDER) not in sys.path:
    sys.path.insert(0, str(TOOLS_BLENDER))

from lib.mesh_utils import clear_scene
from lib.palette_utils import get_or_create_emissive_material, get_or_create_palette_material
from lib.export_utils import stats
from preview.preview import setup_preview_environment, _hex_to_linear

OUT_DIR = REPO_ROOT / "docs" / "ai" / "reports" / "T-125b"
OUT_DIR.mkdir(parents=True, exist_ok=True)

FBX_CHECKS = [
    ("SM_Prop_Fence",        "unity/Assets/_Project/Art/Models/Props/SM_Prop_Fence.fbx",            900, 1),
    ("SM_Prop_FencePost",    "unity/Assets/_Project/Art/Models/Props/SM_Prop_FencePost.fbx",        400, 1),
    ("SM_Prop_Lamp",         "unity/Assets/_Project/Art/Models/Props/SM_Prop_Lamp.fbx",            1200, 2),
    ("SM_Prop_BookBanner",   "unity/Assets/_Project/Art/Models/Props/SM_Prop_BookBanner.fbx",       900, 1),
    ("SM_Prop_VeggiePlot",   "unity/Assets/_Project/Art/Models/Props/SM_Prop_VeggiePlot.fbx",      2000, 1),
    ("SM_Env_DistantIsle_A", "unity/Assets/_Project/Art/Models/Environment/SM_Env_DistantIsle_A.fbx", 2500, 1),
    ("SM_Env_DistantIsle_B", "unity/Assets/_Project/Art/Models/Environment/SM_Env_DistantIsle_B.fbx", 2500, 1),
    ("SM_Env_Cloud_A",       "unity/Assets/_Project/Art/Models/Environment/SM_Env_Cloud_A.fbx",     400, 1),
    ("SM_Env_Cloud_B",       "unity/Assets/_Project/Art/Models/Environment/SM_Env_Cloud_B.fbx",     400, 1),
]


def _import_fbx(rel_path: str) -> list[bpy.types.Object]:
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str((REPO_ROOT / rel_path).resolve()))
    imported = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    mat_main = get_or_create_palette_material("M_Palette_Main")
    mat_emit = get_or_create_emissive_material("M_Palette_Main_Emissive", emission_strength=1.8)
    for o in imported:
        for i, m in enumerate(o.data.materials):
            if m and "Emissive" in m.name:
                o.data.materials[i] = mat_emit
            else:
                o.data.materials[i] = mat_main
    return imported


def _verify_normals(obj: bpy.types.Object) -> tuple[int, int, int, int]:
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()
    visited = set()
    closed_ok = closed_flipped = open_comp = open_inward = 0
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
                vs = [v.co for v in cf.verts]
                v0 = vs[0]
                for k in range(1, len(vs) - 1):
                    vol += v0.dot(vs[k].cross(vs[k + 1])) / 6.0
            if vol >= 0.0:
                closed_ok += 1
            else:
                closed_flipped += 1
        else:
            open_comp += 1
            vset = {v for cf in comp for v in cf.verts}
            cent = sum((v.co for v in vset), Vector((0, 0, 0))) / max(1, len(vset))
            for cf in comp:
                if (cf.calc_center_median() - cent).dot(cf.normal) < -1e-4:
                    open_inward += 1
    bm.free()
    return closed_ok, closed_flipped, open_comp, open_inward


def verify_all_fbxs() -> bool:
    print("=== INDEPENDENT FBX VERIFICATION ===")
    all_ok = True
    for name, rel_path, max_tris, max_mats in FBX_CHECKS:
        clear_scene()
        objs = _import_fbx(rel_path)
        assert len(objs) == 1, f"{name}: expected 1 mesh, got {len(objs)}"
        o = objs[0]
        st = stats(o)
        c_ok, c_flip, o_comp, o_in = _verify_normals(o)
        fbm_dir = (REPO_ROOT / rel_path).with_suffix(".fbm")
        no_fbm = not fbm_dir.exists()
        ok = (
            st["tris"] <= max_tris
            and st["materials"] <= max_mats
            and c_flip == 0
            and o_in == 0
            and abs(st["bounds_min"][2]) <= 0.015
            and no_fbm
        )
        all_ok = all_ok and ok
        tag = "PASS" if ok else "FAIL"
        print(
            f"[{tag}] {name}: tris={st['tris']}/{max_tris} verts={st['verts']} "
            f"mats={st['materials']}({st['material_names']}) "
            f"dims={st['dims']} z_min={st['bounds_min'][2]:.4f} "
            f"closed_ok={c_ok} flipped={c_flip} open_inward={o_in} no_fbm={no_fbm}"
        )
    return all_ok


def _aim_camera(cam_obj: bpy.types.Object, location: Vector, target: Vector, fov_deg: float = 32.0) -> None:
    cam_obj.location = location
    direction = (target - location).normalized()
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    cam_obj.data.lens_unit = "FOV"
    cam_obj.data.angle = math.radians(fov_deg)


def render_lineup() -> Path:
    """Render (a) all 9 models on cream backdrop in concept lineup order (scaled so distant isles fit nicely)."""
    clear_scene()
    setup_preview_environment(bpy.context.scene, resolution=(1920, 1080), file_format="PNG")

    # Cream studio floor + matching cream horizon background (ENV-KIT-PROPS look)
    sea = bpy.data.objects.get("Preview_Sea")
    if sea:
        bpy.data.objects.remove(sea, do_unlink=True)

    bpy.ops.mesh.primitive_plane_add(size=240.0, location=(0.0, 0.0, -0.002))
    floor = bpy.context.active_object
    floor.name = "Studio_Floor"
    mat = bpy.data.materials.new("M_Studio_Cream")
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    r, g, b = _hex_to_linear("#EFE5D6")
    bsdf.inputs["Base Color"].default_value = (r, g, b, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.94
    floor.data.materials.append(mat)

    # Warm cream world sky so no blue stripe at top of studio shot, while keeping soft cool fill light
    w_bg = bpy.context.scene.world.node_tree.nodes.get("Background")
    if w_bg:
        w_bg.inputs["Color"].default_value = (r, g, b, 1.0)
        w_bg.inputs["Strength"].default_value = 0.72

    # Place FencePost + Fence + FencePost (showing seamless tiling!)
    fp1 = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_FencePost.fbx")[0]
    fp1.location = Vector((-6.25, 0.0, 0.0))
    fn = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_Fence.fbx")[0]
    fn.location = Vector((-5.00, 0.0, 0.0))
    fp2 = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_FencePost.fbx")[0]
    fp2.location = Vector((-3.75, 0.0, 0.0))

    # Lamp
    lamp = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_Lamp.fbx")[0]
    lamp.location = Vector((-2.35, 0.0, 0.0))

    # BookBanner
    banner = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_BookBanner.fbx")[0]
    banner.location = Vector((-0.65, 0.0, 0.0))

    # VeggiePlot
    plot = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_VeggiePlot.fbx")[0]
    plot.location = Vector((1.65, 0.0, 0.0))

    # DistantIsle_A + Cloud_A + Cloud_B (display scale 0.22x to match ENV-KIT-PROPS diorama lineup)
    isle_a = _import_fbx("unity/Assets/_Project/Art/Models/Environment/SM_Env_DistantIsle_A.fbx")[0]
    isle_a.location = Vector((4.65, 0.15, 0.0))
    isle_a.scale = Vector((0.22, 0.22, 0.22))

    cloud_a = _import_fbx("unity/Assets/_Project/Art/Models/Environment/SM_Env_Cloud_A.fbx")[0]
    cloud_a.location = Vector((5.15, 0.65, 1.85))
    cloud_a.scale = Vector((0.20, 0.20, 0.20))

    # DistantIsle_B + Cloud_B beside Isle_A so all 9 models are clearly visible
    isle_b = _import_fbx("unity/Assets/_Project/Art/Models/Environment/SM_Env_DistantIsle_B.fbx")[0]
    isle_b.location = Vector((7.65, 0.35, 0.0))
    isle_b.scale = Vector((0.20, 0.20, 0.20))

    cloud_b = _import_fbx("unity/Assets/_Project/Art/Models/Environment/SM_Env_Cloud_B.fbx")[0]
    cloud_b.location = Vector((7.85, 0.65, 1.65))
    cloud_b.scale = Vector((0.22, 0.22, 0.22))

    # Camera matching ENV-KIT-PROPS.webp 3/4 elevated view — frames all 9 models cleanly
    cam_data = bpy.data.cameras.new("Lineup_Cam")
    cam_obj = bpy.data.objects.new("Lineup_Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    bpy.context.scene.camera = cam_obj
    _aim_camera(cam_obj, Vector((-3.8, -23.5, 10.6)), Vector((0.85, 0.15, 0.95)), fov_deg=32.0)

    out_png = OUT_DIR / "lineup_render.png"
    bpy.context.scene.render.filepath = str(out_png)
    bpy.ops.render.render(write_still=True)
    print(f"RENDERED {out_png}")
    return out_png


def render_island_context() -> Path:
    """Render (b) game camera angle: props around SM_Bld_House on IslandBase + distant isles & clouds at horizon."""
    clear_scene()
    setup_preview_environment(bpy.context.scene, resolution=(1920, 1080), file_format="WEBP", webp_quality=86)

    # Set sea level to Z=-3.0 matching Island_Standard (BLENDER_PIPELINE §5.1)
    sea = bpy.data.objects.get("Preview_Sea")
    if sea:
        sea.location = Vector((36.0, 26.0, -3.0))
        sea.scale = Vector((6.0, 6.0, 1.0))

    # Import SM_Env_IslandBase (keep LOD0 only)
    isle_objs = _import_fbx("unity/Assets/_Project/Art/Models/Environment/SM_Env_IslandBase.fbx")
    for o in isle_objs:
        if "LOD1" in o.name:
            bpy.data.objects.remove(o, do_unlink=True)

    # Place SM_Bld_House near the north-east grass corner (36, 20, 0) so ocean & distant isles frame the upper horizon
    house = _import_fbx("unity/Assets/_Project/Art/Models/Buildings/SM_Bld_House.fbx")[0]
    house.location = Vector((36.5, 19.5, 0.0))

    # Arrange our T-125b props harmoniously around the house:
    # Fence + 3 FencePosts forming a front garden border
    for px, py in [(34.0, 16.8), (36.5, 16.8), (39.0, 16.8)]:
        fp = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_FencePost.fbx")[0]
        fp.location = Vector((px, py, 0.0))
    for fx in (35.25, 37.75):
        fn = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_Fence.fbx")[0]
        fn.location = Vector((fx, 16.8, 0.0))

    # Lamp beside the front path corner (preserve FBX import X rotation, only rotate around world Z)
    lamp = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_Lamp.fbx")[0]
    lamp.location = Vector((33.1, 17.8, 0.0))
    lamp.rotation_euler.z += math.radians(-15.0)

    # BookBanner standing proudly near the house entrance
    banner = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_BookBanner.fbx")[0]
    banner.location = Vector((33.6, 21.0, 0.0))
    banner.rotation_euler.z += math.radians(-15.0)

    # VeggiePlot right next to the house inside the fenced garden
    plot = _import_fbx("unity/Assets/_Project/Art/Models/Props/SM_Prop_VeggiePlot.fbx")[0]
    plot.location = Vector((39.8, 19.2, 0.0))

    # Distant Isles & Clouds framing the ocean edge beyond the north-east island wall (Z=-3.0 water surface)
    isle_a = _import_fbx("unity/Assets/_Project/Art/Models/Environment/SM_Env_DistantIsle_A.fbx")[0]
    isle_a.location = Vector((64.0, 42.0, -3.0))
    isle_a.rotation_euler.z += math.radians(-30.0)

    isle_b = _import_fbx("unity/Assets/_Project/Art/Models/Environment/SM_Env_DistantIsle_B.fbx")[0]
    isle_b.location = Vector((36.0, 52.0, -3.0))
    isle_b.rotation_euler.z += math.radians(15.0)

    cloud_a = _import_fbx("unity/Assets/_Project/Art/Models/Environment/SM_Env_Cloud_A.fbx")[0]
    cloud_a.location = Vector((58.0, 43.0, 5.5))
    cloud_a.rotation_euler.z += math.radians(-25.0)

    cloud_b = _import_fbx("unity/Assets/_Project/Art/Models/Environment/SM_Env_Cloud_B.fbx")[0]
    cloud_b.location = Vector((39.0, 49.0, 4.8))
    cloud_b.rotation_euler.z += math.radians(12.0)

    # Game camera (ART_BIBLE §5: FOV 32°, 3/4 diagonal showing full house+props yard + distant isles & clouds at frame edge)
    cam_data = bpy.data.cameras.new("Game_Cam")
    cam_obj = bpy.data.objects.new("Game_Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    bpy.context.scene.camera = cam_obj
    _aim_camera(cam_obj, Vector((11.0, -13.0, 23.5)), Vector((41.0, 27.0, 0.5)), fov_deg=32.0)

    out_webp = OUT_DIR / "island_context.webp"
    bpy.context.scene.render.filepath = str(out_webp)
    bpy.ops.render.render(write_still=True)
    print(f"RENDERED {out_webp}")
    return out_webp


if __name__ == "__main__":
    ok = verify_all_fbxs()
    render_lineup()
    render_island_context()
    if not ok:
        sys.exit(1)
