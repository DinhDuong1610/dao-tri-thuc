"""Stylized EEVEE preview scene and 4-angle renderer for Dao Tri Thuc models.

Matches ART_BIBLE §5 (FOV ~32 deg, pitch ~52 deg, yaw 45 deg) and §7
(warm sun #FFF1D6, soft sky ambient #BFE6FF, soft shadows, turquoise sea plane).

Usage (headless):
    blender -b --factory-startup --python tools/blender/preview/preview.py -- \
        --fbx unity/Assets/_Project/Art/Models/Buildings/SM_Bld_House.fbx \
        --out docs/ai/reports/T-120 --prefix house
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
TOOLS_BLENDER_DIR = SCRIPT_DIR.parent
if str(TOOLS_BLENDER_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_BLENDER_DIR))

from lib.palette_utils import get_or_create_palette_material


def _hex_to_linear(hex_str: str) -> tuple[float, float, float]:
    s = hex_str.strip().lstrip("#")
    vals = [int(s[i : i + 2], 16) / 255.0 for i in (0, 2, 4)]
    lin = []
    for c in vals:
        lin.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (lin[0], lin[1], lin[2])


def _select_eevee_engine(scene: bpy.types.Scene) -> str:
    prop = scene.render.bl_rna.properties["engine"]
    available = {item.identifier for item in prop.enum_items}
    for candidate in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        if candidate in available:
            scene.render.engine = candidate
            return candidate
    raise RuntimeError(f"No EEVEE render engine found in {sorted(available)}")


def setup_preview_environment(
    scene: Optional[bpy.types.Scene] = None,
    resolution: tuple[int, int] = (1920, 1080),
    file_format: str = "WEBP",
    webp_quality: int = 86,
) -> dict:
    """Configure EEVEE, ART_BIBLE §7 B2 lighting (golden afternoon + blue-violet shadows) and turquoise sea."""
    scene = scene or bpy.context.scene
    engine = _select_eevee_engine(scene)

    scene.render.resolution_x = int(resolution[0])
    scene.render.resolution_y = int(resolution[1])
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = file_format
    if file_format == "WEBP":
        scene.render.image_settings.quality = int(webp_quality)
    scene.render.image_settings.color_mode = "RGB"
    scene.render.film_transparent = False

    if hasattr(scene, "eevee"):
        if hasattr(scene.eevee, "taa_render_samples"):
            scene.eevee.taa_render_samples = 32
        if hasattr(scene.eevee, "use_shadows"):
            scene.eevee.use_shadows = True

    # Color management: vibrant B2 matte-plastic look matching concept art
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = -0.10
    scene.view_settings.gamma = 1.0

    # Remove old preview rig objects if re-running in live Blender
    for name in ("Preview_Sun", "Preview_Fill", "Preview_Sea", "Preview_Camera"):
        old = bpy.data.objects.get(name)
        if old is not None:
            bpy.data.objects.remove(old, do_unlink=True)

    # World: cool blue-violet ambient (#B8C6F0) for soft blue-violet shadows (ART_BIBLE §7)
    world = scene.world
    if world is None:
        world = bpy.data.worlds.new("Preview_World")
        scene.world = world
    world.use_nodes = True
    w_nt = world.node_tree
    w_nt.nodes.clear()
    w_out = w_nt.nodes.new("ShaderNodeOutputWorld")
    w_bg = w_nt.nodes.new("ShaderNodeBackground")
    r, g, b = _hex_to_linear("#B8C6F0")
    w_bg.inputs["Color"].default_value = (r, g, b, 1.0)
    w_bg.inputs["Strength"].default_value = 0.78
    w_nt.links.new(w_bg.outputs["Background"], w_out.inputs["Surface"])

    # Warm golden afternoon sun (#FFE8BC) from top-left, soft shadow angle
    sun_data = bpy.data.lights.new("Preview_Sun", type="SUN")
    sun_data.color = _hex_to_linear("#FFE8BC")
    sun_data.energy = 3.0
    sun_data.angle = math.radians(10.0)
    sun_obj = bpy.data.objects.new("Preview_Sun", sun_data)
    scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = Euler((math.radians(48.0), 0.0, math.radians(-38.0)), "XYZ")

    # Gentle cool blue-violet fill from opposite side for soft stylized shadows
    fill_data = bpy.data.lights.new("Preview_Fill", type="SUN")
    fill_data.color = _hex_to_linear("#9EA8E4")
    fill_data.energy = 0.55
    fill_data.use_shadow = False
    fill_obj = bpy.data.objects.new("Preview_Fill", fill_data)
    scene.collection.objects.link(fill_obj)
    fill_obj.rotation_euler = Euler((math.radians(32.0), 0.0, math.radians(142.0)), "XYZ")

    # Flat turquoise sea plane (#4FD6D2)
    bpy.ops.mesh.primitive_plane_add(size=80.0, location=(0.0, 0.0, 0.0))
    sea = bpy.context.active_object
    sea.name = "Preview_Sea"
    sea_mat = bpy.data.materials.get("M_Preview_Sea")
    if sea_mat is None:
        sea_mat = bpy.data.materials.new("M_Preview_Sea")
    sea_mat.use_nodes = True
    s_nt = sea_mat.node_tree
    s_nt.nodes.clear()
    s_out = s_nt.nodes.new("ShaderNodeOutputMaterial")
    s_bsdf = s_nt.nodes.new("ShaderNodeBsdfPrincipled")
    sr, sg, sb = _hex_to_linear("#4FD6D2")
    s_bsdf.inputs["Base Color"].default_value = (sr, sg, sb, 1.0)
    s_bsdf.inputs["Roughness"].default_value = 0.65
    if "Specular IOR Level" in s_bsdf.inputs:
        s_bsdf.inputs["Specular IOR Level"].default_value = 0.15
    s_nt.links.new(s_bsdf.outputs["BSDF"], s_out.inputs["Surface"])
    sea.data.materials.clear()
    sea.data.materials.append(sea_mat)

    # Camera
    cam_data = bpy.data.cameras.new("Preview_Camera")
    cam_data.lens_unit = "FOV"
    cam_data.angle = math.radians(32.0)
    cam_data.clip_start = 0.1
    cam_data.clip_end = 200.0
    cam_obj = bpy.data.objects.new("Preview_Camera", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    return {"engine": engine, "camera": cam_obj, "sun": sun_obj, "sea": sea}


def _aim_camera(
    cam_obj: bpy.types.Object,
    target: Vector,
    yaw_deg: float,
    pitch_deg: float,
    distance: float,
    fov_deg: float = 32.0,
) -> None:
    """Position camera around target at given yaw (0 = -Y front) and pitch (above horizon)."""
    cam_obj.data.lens_unit = "FOV"
    cam_obj.data.angle = math.radians(fov_deg)

    yaw = math.radians(yaw_deg)
    pitch = math.radians(pitch_deg)
    # Direction from target to camera: yaw=0 -> -Y, yaw=45 -> (+X, -Y) front-right
    horiz = math.cos(pitch)
    offset = Vector((
        math.sin(yaw) * horiz,
        -math.cos(yaw) * horiz,
        math.sin(pitch),
    )) * distance
    cam_obj.location = target + offset
    direction = target - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def _bounds_center_and_radius(obj: bpy.types.Object) -> tuple[Vector, float]:
    pts = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    min_v = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    max_v = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    center = (min_v + max_v) * 0.5
    radius = (max_v - min_v).length * 0.5
    return center, max(radius, 0.5)


def render_previews(
    obj: bpy.types.Object,
    out_dir: Path | str,
    prefix: str = "house",
    resolution: tuple[int, int] = (1920, 1080),
    file_format: str = "WEBP",
) -> list[Path]:
    """Render 4 standard preview views (game_cam, front, 34, top) for a model."""
    out_path = Path(out_dir)
    out_path.mkdir(parents=True, exist_ok=True)

    scene = bpy.context.scene
    env = setup_preview_environment(scene, resolution=resolution, file_format=file_format)
    cam = env["camera"]

    center, radius = _bounds_center_and_radius(obj)
    # Distance to fit comfortably in 32 deg vertical FOV (~55-65% frame height)
    base_dist = radius / math.tan(math.radians(32.0 * 0.5)) * 1.45

    shots = [
        ("game_cam", 45.0, 52.0, base_dist * 1.08, 32.0),
        ("front", 0.0, 12.0, base_dist * 1.02, 32.0),
        ("34", 36.0, 26.0, base_dist * 1.02, 32.0),
        ("top", 0.0, 86.0, base_dist * 1.05, 32.0),
    ]

    ext = "webp" if file_format == "WEBP" else "png"
    rendered: list[Path] = []
    for suffix, yaw, pitch, dist, fov in shots:
        _aim_camera(cam, center, yaw, pitch, dist, fov)
        file_path = out_path / f"{prefix}_{suffix}.{ext}"
        scene.render.filepath = str(file_path.resolve())
        bpy.ops.render.render(write_still=True)
        rendered.append(file_path)
        print(f"RENDERED {file_path}")

    return rendered


def _parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description="Render 4-angle EEVEE preview for a model")
    parser.add_argument("--fbx", type=Path, required=True, help="Input FBX file")
    parser.add_argument("--out", type=Path, required=True, help="Output directory for PNGs")
    parser.add_argument("--prefix", type=str, default="model", help="Filename prefix")
    return parser.parse_args(argv)


def main() -> None:
    args = _parse_args()
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)

    bpy.ops.import_scene.fbx(filepath=str(args.fbx.resolve()))
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not meshes:
        raise RuntimeError(f"No mesh imported from {args.fbx}")
    obj = meshes[0]
    mat = get_or_create_palette_material()
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    render_previews(obj, args.out, prefix=args.prefix)


if __name__ == "__main__":
    main()
