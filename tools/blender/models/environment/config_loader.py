"""Load island grid, starting buildings, and standard combat layout from content/config/*.json.

Single source of truth for all T-121 environment scripts — never hardcode coordinates.
Coordinate convention (BLENDER_PIPELINE):
    mm (x, y) -> Blender (x / 1000.0, y / 1000.0, 0.0) meters.
    Origin (0, 0, 0) = outer corner of grid cell [0, 0]; grass playable plane at Z = 0.
"""

from __future__ import annotations

import json
from pathlib import Path
from typing import Any


ENV_DIR = Path(__file__).resolve().parent
TOOLS_BLENDER_DIR = ENV_DIR.parents[1]
REPO_ROOT = TOOLS_BLENDER_DIR.parents[1]
ISLAND_JSON = REPO_ROOT / "content" / "config" / "island.json"
COMBAT_JSON = REPO_ROOT / "content" / "config" / "combat.json"


def load_island_config(path: Path | None = None) -> dict[str, Any]:
    """Load content/config/island.json and derive metric grid and starting building footprints."""
    cfg_path = Path(path) if path else ISLAND_JSON
    raw = json.loads(cfg_path.read_text(encoding="utf-8"))

    grid = raw["grid"]
    cols = int(grid["cols"])
    rows = int(grid["rows"])
    cell_mm = float(grid["cellMm"])
    cell_m = cell_mm / 1000.0
    width_m = cols * cell_m
    depth_m = rows * cell_m

    catalog_by_type = {item["type"]: item for item in raw["catalog"]}
    starting_buildings: list[dict[str, Any]] = []
    for entry in raw["starting"]:
        btype = entry["type"]
        cat = catalog_by_type[btype]
        col_i, row_i = int(entry["cell"][0]), int(entry["cell"][1])
        fp_w, fp_h = int(cat["footprint"][0]), int(cat["footprint"][1])
        x0 = col_i * cell_m
        y0 = row_i * cell_m
        x1 = (col_i + fp_w) * cell_m
        y1 = (row_i + fp_h) * cell_m
        starting_buildings.append(
            {
                "type": btype,
                "level": int(entry["level"]),
                "cell": (col_i, row_i),
                "footprint": (fp_w, fp_h),
                "rotation": int(entry.get("rotation", 0)),
                "rect_m": (x0, y0, x1, y1),
                "center_m": ((x0 + x1) * 0.5, (y0 + y1) * 0.5),
                "size_m": (x1 - x0, y1 - y0),
            }
        )

    return {
        "raw": raw,
        "cols": cols,
        "rows": rows,
        "cell_mm": cell_mm,
        "cell_m": cell_m,
        "width_m": width_m,
        "depth_m": depth_m,
        "catalog": catalog_by_type,
        "starting": starting_buildings,
    }


def load_combat_layout(layout_id: str = "standard", path: Path | None = None) -> dict[str, Any]:
    """Load layouts[id=layout_id] from content/config/combat.json in meters."""
    cfg_path = Path(path) if path else COMBAT_JSON
    raw = json.loads(cfg_path.read_text(encoding="utf-8"))

    layout = None
    for item in raw.get("layouts", []):
        if item.get("id") == layout_id:
            layout = item
            break
    if layout is None:
        raise KeyError(f"Layout '{layout_id}' not found in {cfg_path}")

    waypoints_mm = [(float(pt[0]), float(pt[1])) for pt in layout["pathWaypointsMm"]]
    waypoints_m = [(x / 1000.0, y / 1000.0) for x, y in waypoints_mm]
    corridor_mm = float(layout["pathCorridorMm"])
    corridor_m = corridor_mm / 1000.0

    slots: list[dict[str, Any]] = []
    for s in layout["slots"]:
        px, py = float(s["posMm"][0]), float(s["posMm"][1])
        slots.append(
            {
                "id": int(s["id"]),
                "pos_mm": (px, py),
                "pos_m": (px / 1000.0, py / 1000.0),
            }
        )

    return {
        "id": layout_id,
        "waypoints_mm": waypoints_mm,
        "waypoints_m": waypoints_m,
        "corridor_mm": corridor_mm,
        "corridor_m": corridor_m,
        "slots": slots,
    }


def resolve_fbx_out(out_arg: Path, default_filename: str) -> Path:
    """Support both `--out <dir>` (spec T-121) and `--out <path/to/file.fbx>`."""
    p = Path(out_arg)
    if p.suffix.lower() == ".fbx":
        return p
    return p / default_filename
