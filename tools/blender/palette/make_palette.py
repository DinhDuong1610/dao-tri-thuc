"""Generate deterministic palette texture T_Palette_Main.png from palette.json.

Usage:
    python tools/blender/palette/make_palette.py
    python tools/blender/palette/make_palette.py --out unity/Assets/_Project/Art/Textures/T_Palette_Main.png
"""

from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
from PIL import Image


SCRIPT_DIR = Path(__file__).resolve().parent
REPO_ROOT = SCRIPT_DIR.parents[2]
DEFAULT_PALETTE = SCRIPT_DIR / "palette.json"
DEFAULT_OUT = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "Textures" / "T_Palette_Main.png"


def hex_to_rgb(hex_str: str) -> tuple[int, int, int]:
    s = hex_str.strip().lstrip("#")
    if len(s) != 6:
        raise ValueError(f"Invalid hex color: {hex_str}")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16))


def build_palette(palette_path: Path, out_path: Path) -> tuple[Path, str, int, tuple[int, int]]:
    data = json.loads(palette_path.read_text(encoding="utf-8"))
    grid = data["grid"]
    cols = int(grid["cols"])
    rows = int(grid["rows"])
    cell_px = int(grid["cell_px"])
    width = cols * cell_px
    height = rows * cell_px

    bg = hex_to_rgb(data.get("default_bg", "#1E8CC8"))
    img = Image.new("RGB", (width, height), bg)
    px = img.load()

    seen_cells: set[tuple[int, int]] = set()
    seen_tokens: set[str] = set()

    for entry in data["entries"]:
        token = entry["token"]
        col, row = int(entry["cell"][0]), int(entry["cell"][1])
        if not (0 <= col < cols and 0 <= row < rows):
            raise ValueError(f"Cell out of bounds for {token}: {(col, row)}")
        if (col, row) in seen_cells:
            raise ValueError(f"Duplicate cell {(col, row)} for {token}")
        if token in seen_tokens:
            raise ValueError(f"Duplicate token: {token}")
        seen_cells.add((col, row))
        seen_tokens.add(token)

        rgb = hex_to_rgb(entry["hex"])
        x0 = col * cell_px
        y0 = row * cell_px
        # Fill full cell (including border padding) with solid color so mipmaps never bleed.
        for y in range(y0, y0 + cell_px):
            for x in range(x0, x0 + cell_px):
                px[x, y] = rgb

    out_path.parent.mkdir(parents=True, exist_ok=True)
    img.save(out_path, format="PNG", compress_level=9, optimize=False)
    digest = hashlib.sha256(out_path.read_bytes()).hexdigest()
    return out_path, digest, len(data["entries"]), (width, height)


def main() -> None:
    parser = argparse.ArgumentParser(description="Generate T_Palette_Main.png from palette.json")
    parser.add_argument("--palette", type=Path, default=DEFAULT_PALETTE, help="Path to palette.json")
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT, help="Output PNG path")
    args = parser.parse_args()

    out_path, digest, count, dims = build_palette(args.palette, args.out)
    print(f"OK {out_path} size={dims[0]}x{dims[1]} tokens={count} sha256={digest}")


if __name__ == "__main__":
    main()
