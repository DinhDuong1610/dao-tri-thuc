"""Palette lookup, shared M_Palette_Main material, and UV face painting helpers."""

from __future__ import annotations

import json
from pathlib import Path
from typing import Iterable, Optional

import bpy


LIB_DIR = Path(__file__).resolve().parent
TOOLS_BLENDER_DIR = LIB_DIR.parent
REPO_ROOT = TOOLS_BLENDER_DIR.parents[1]
DEFAULT_PALETTE_JSON = TOOLS_BLENDER_DIR / "palette" / "palette.json"
DEFAULT_PALETTE_PNG = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "Textures" / "T_Palette_Main.png"

_PALETTE_CACHE: dict[str, dict] = {}


def load_palette(palette_path: Optional[Path] = None) -> dict:
    """Load palette.json and cache token -> cell UV mapping."""
    path = Path(palette_path) if palette_path else DEFAULT_PALETTE_JSON
    key = str(path.resolve())
    if key in _PALETTE_CACHE:
        return _PALETTE_CACHE[key]

    data = json.loads(path.read_text(encoding="utf-8"))
    cols = int(data["grid"]["cols"])
    rows = int(data["grid"]["rows"])
    uv_map: dict[str, tuple[float, float]] = {}
    hex_map: dict[str, str] = {}
    for entry in data["entries"]:
        token = entry["token"]
        col, row = int(entry["cell"][0]), int(entry["cell"][1])
        u = (col + 0.5) / cols
        v = 1.0 - (row + 0.5) / rows
        uv_map[token] = (u, v)
        hex_map[token] = entry["hex"]

    result = {"raw": data, "uv_map": uv_map, "hex_map": hex_map, "cols": cols, "rows": rows}
    _PALETTE_CACHE[key] = result
    return result


def get_palette_uv(token: str, palette_path: Optional[Path] = None) -> tuple[float, float]:
    """Return center (u, v) coordinates for a palette token."""
    pal = load_palette(palette_path)
    if token not in pal["uv_map"]:
        raise KeyError(f"Unknown palette token: '{token}'. Available: {sorted(pal['uv_map'].keys())}")
    return pal["uv_map"][token]


def get_or_create_palette_material(
    name: str = "M_Palette_Main",
    texture_path: Optional[Path] = None,
) -> bpy.types.Material:
    """Return the shared stylized palette material using T_Palette_Main.png."""
    tex_path = Path(texture_path) if texture_path else DEFAULT_PALETTE_PNG
    if not tex_path.exists():
        raise FileNotFoundError(
            f"Palette texture not found at {tex_path}. Run tools/blender/palette/make_palette.py first."
        )

    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)

    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (300, 0)

    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (0, 0)
    bsdf.inputs["Roughness"].default_value = 0.72
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.24

    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.location = (-320, 0)
    tex.interpolation = "Closest"
    tex.extension = "CLIP"

    img = bpy.data.images.load(str(tex_path.resolve()), check_existing=True)
    img.colorspace_settings.name = "sRGB"
    tex.image = img

    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def get_or_create_emissive_material(
    name: str = "M_Palette_Main_Emissive",
    emission_strength: float = 2.4,
    texture_path: Optional[Path] = None,
) -> bpy.types.Material:
    """Return the shared emissive palette material using T_Palette_Main.png (e.g. select-glow)."""
    tex_path = Path(texture_path) if texture_path else DEFAULT_PALETTE_PNG
    if not tex_path.exists():
        raise FileNotFoundError(
            f"Palette texture not found at {tex_path}. Run tools/blender/palette/make_palette.py first."
        )

    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)

    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (300, 0)

    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (0, 0)
    bsdf.inputs["Roughness"].default_value = 0.35
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.30
    if "Emission Strength" in bsdf.inputs:
        bsdf.inputs["Emission Strength"].default_value = float(emission_strength)

    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.location = (-320, 0)
    tex.interpolation = "Closest"
    tex.extension = "CLIP"

    img = bpy.data.images.load(str(tex_path.resolve()), check_existing=True)
    img.colorspace_settings.name = "sRGB"
    tex.image = img

    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    if "Emission Color" in bsdf.inputs:
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def paint(
    target,
    token: str,
    face_indices: Optional[Iterable[int]] = None,
    palette_path: Optional[Path] = None,
    material_name: str = "M_Palette_Main",
    emissive: bool = False,
) -> None:
    """Assign palette UV coordinates for an Object (all or selected faces) or BMesh faces."""
    uv = get_palette_uv(token, palette_path)

    if isinstance(target, bpy.types.Object):
        if target.type != "MESH":
            raise TypeError(f"paint() requires a MESH object, got {target.type}")
        mesh = target.data
        mat = (
            get_or_create_emissive_material(material_name)
            if emissive
            else get_or_create_palette_material(material_name)
        )
        if len(mesh.materials) == 0:
            mesh.materials.append(mat)
        else:
            mesh.materials[0] = mat

        if not mesh.uv_layers:
            mesh.uv_layers.new(name="UVMap")
        uv_layer = mesh.uv_layers.active.data

        indices = set(face_indices) if face_indices is not None else None
        for poly in mesh.polygons:
            if indices is not None and poly.index not in indices:
                continue
            poly.material_index = 0
            for loop_idx in poly.loop_indices:
                uv_layer[loop_idx].uv = uv
        mesh.update()
        return

    if isinstance(target, tuple) and len(target) == 2:
        bm, faces = target
        uv_layer = bm.loops.layers.uv.verify()
        for f in faces:
            f.material_index = 0
            for loop in f.loops:
                loop[uv_layer].uv = uv
        return

    raise TypeError("paint() target must be a bpy.types.Object or (bmesh, faces) tuple")
