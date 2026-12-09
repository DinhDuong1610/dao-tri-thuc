#!/usr/bin/env python3
"""Build 64x64 pure-white UI icons (tintable via USS) from Kenney packs (T-109).

Usage:
    python tools/ui/icons/build_icons.py [--sources D:/IT/TRAINING/UNITY/dtt-asset-sources]

Outputs:
    unity/Assets/_Project/UI/Icons/ic-*.png  (64x64 RGBA, white RGB with source alpha)
    unity/Assets/_Project/UI/Icons/ic-*.svg  (source SVG when available in Kenney pack or procedural)
"""
from __future__ import annotations

import argparse
import io
import sys
import zipfile
from dataclasses import dataclass
from pathlib import Path

from PIL import Image, ImageDraw

DEFAULT_SOURCES = Path("D:/IT/TRAINING/UNITY/dtt-asset-sources")
REPO_ROOT = Path(__file__).resolve().parents[3]
ICONS_OUT = REPO_ROOT / "unity" / "Assets" / "_Project" / "UI" / "Icons"

CANVAS_SIZE = 64
INNER_BOX = 52  # 6px optical margin on each side at 64x64


@dataclass(frozen=True)
class IconSpec:
    name: str
    pack_id: str  # "game-icons" | "game-icons-exp" | "board-game-icons" | "procedural"
    png_member: str | None
    svg_member: str | None = None
    note: str = ""


PACK_ZIPS = {
    "game-icons": "ico-kenney-game-icons/kenney_game-icons.zip",
    "game-icons-exp": "ico-kenney-game-icons-exp/kenney_game-icons-expansion.zip",
    "board-game-icons": "ico-kenney-board-game-icons/kenney_board-game-icons.zip",
}

ICON_SPECS: list[IconSpec] = [
    IconSpec("ic-material", "board-game-icons", "PNG/Double (128px)/resource_planks.png", "Vector/Icons/resource_planks.svg", "Vật liệu (ván gỗ/khối xây dựng)"),
    IconSpec("ic-reinforce", "procedural", None, None, "Tiếp viện (tia sét vector, khớp phong cách Kenney)"),
    IconSpec("ic-base", "board-game-icons", "PNG/Double (128px)/shield.png", "Vector/Icons/shield.svg", "Máu căn cứ (khiên)"),
    IconSpec("ic-wave", "board-game-icons", "PNG/Double (128px)/sword.png", "Vector/Icons/sword.svg", "Đợt quái (kiếm)"),
    IconSpec("ic-star", "game-icons", "PNG/White/2x/star.png", None, "Sao / cấp nâng"),
    IconSpec("ic-trophy", "game-icons", "PNG/White/2x/trophy.png", None, "Contest / xếp hạng"),
    IconSpec("ic-lock", "game-icons", "PNG/White/2x/locked.png", None, "Khóa / nút disabled"),
    IconSpec("ic-check", "game-icons", "PNG/White/2x/checkmark.png", None, "Đáp án đúng / hoàn thành"),
    IconSpec("ic-cross", "game-icons", "PNG/White/2x/cross.png", None, "Đáp án sai / lỗi"),
    IconSpec("ic-info", "game-icons", "PNG/White/2x/information.png", None, "Thông tin / gợi ý"),
    IconSpec("ic-pause", "game-icons", "PNG/White/2x/pause.png", None, "Tạm dừng"),
    IconSpec("ic-sound", "game-icons", "PNG/White/2x/audioOn.png", None, "Âm thanh bật"),
    IconSpec("ic-sound-off", "game-icons", "PNG/White/2x/audioOff.png", None, "Âm thanh tắt"),
    IconSpec("ic-settings", "game-icons", "PNG/White/2x/gear.png", None, "Cài đặt"),
    IconSpec("ic-exit", "game-icons", "PNG/White/2x/exitRight.png", None, "Thoát / đăng xuất"),
    IconSpec("ic-back", "game-icons", "PNG/White/2x/return.png", None, "Quay lại"),
    IconSpec("ic-close", "game-icons", "PNG/White/2x/cross.png", None, "Đóng panel/modal"),
    IconSpec("ic-build", "game-icons", "PNG/White/2x/wrench.png", None, "Xây dựng"),
    IconSpec("ic-upgrade", "game-icons", "PNG/White/2x/arrowUp.png", None, "Nâng cấp"),
    IconSpec("ic-timer", "board-game-icons", "PNG/Double (128px)/hourglass.png", "Vector/Icons/hourglass.svg", "Thời gian / đồng hồ"),
    IconSpec("ic-play", "game-icons", "PNG/White/2x/right.png", None, "Tiếp tục / Bắt đầu đợt"),
    IconSpec("ic-mission", "board-game-icons", "PNG/Double (128px)/book_open.png", "Vector/Icons/book_open.svg", "Nhiệm vụ học tập"),
    IconSpec("ic-spinner", "board-game-icons", "PNG/Double (128px)/arrow_clockwise.png", "Vector/Icons/arrow_clockwise.svg", "Đang gửi (pending)"),
]


def _normalize_white_64(img: Image.Image) -> Image.Image:
    """Convert any silhouette RGBA image to pure-white centered 64x64 RGBA."""
    rgba = img.convert("RGBA")
    alpha = rgba.getchannel("A")
    bbox = alpha.getbbox()
    if bbox is None:
        return Image.new("RGBA", (CANVAS_SIZE, CANVAS_SIZE), (255, 255, 255, 0))

    cropped_alpha = alpha.crop(bbox)
    cw, ch = cropped_alpha.size
    scale = min(INNER_BOX / cw, INNER_BOX / ch)
    nw = max(1, round(cw * scale))
    nh = max(1, round(ch * scale))
    resized_alpha = cropped_alpha.resize((nw, nh), Image.Resampling.LANCZOS)

    out_alpha = Image.new("L", (CANVAS_SIZE, CANVAS_SIZE), 0)
    ox = (CANVAS_SIZE - nw) // 2
    oy = (CANVAS_SIZE - nh) // 2
    out_alpha.paste(resized_alpha, (ox, oy))

    white = Image.new("RGBA", (CANVAS_SIZE, CANVAS_SIZE), (255, 255, 255, 255))
    white.putalpha(out_alpha)
    return white


def _build_lightning_bolt() -> tuple[Image.Image, str]:
    """Generate crisp 64x64 white lightning bolt (supersampled 4x) + matching SVG."""
    scale = 4
    size = CANVAS_SIZE * scale
    canvas = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    draw = ImageDraw.Draw(canvas)

    # Clean bold lightning bolt polygon in 64x64 coordinate space
    pts_64 = [
        (37.5, 6.0),
        (14.5, 34.5),
        (28.5, 34.5),
        (23.0, 58.0),
        (49.5, 27.5),
        (34.5, 27.5),
    ]
    pts = [(x * scale, y * scale) for x, y in pts_64]
    draw.polygon(pts, fill=(255, 255, 255, 255))

    down = canvas.resize((CANVAS_SIZE, CANVAS_SIZE), Image.Resampling.LANCZOS)
    svg_points = " ".join(f"{x:.1f},{y:.1f}" for x, y in pts_64)
    svg = (
        '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" width="64" height="64">\n'
        f'  <polygon points="{svg_points}" fill="#FFFFFF"/>\n'
        "</svg>\n"
    )
    return down, svg


def build_icons(sources: Path, out_dir: Path) -> list[tuple[IconSpec, Path, Path | None]]:
    out_dir.mkdir(parents=True, exist_ok=True)
    zips = {
        key: zipfile.ZipFile(sources / rel, "r")
        for key, rel in PACK_ZIPS.items()
    }
    results: list[tuple[IconSpec, Path, Path | None]] = []
    try:
        for spec in ICON_SPECS:
            png_path = out_dir / f"{spec.name}.png"
            svg_path: Path | None = None
            if spec.pack_id == "procedural":
                img, svg_text = _build_lightning_bolt()
                img.save(png_path, format="PNG", optimize=True)
                svg_path = out_dir / f"{spec.name}.svg"
                svg_path.write_text(svg_text, encoding="utf-8", newline="\n")
            else:
                zf = zips[spec.pack_id]
                assert spec.png_member is not None
                raw = zf.read(spec.png_member)
                with Image.open(io.BytesIO(raw)) as src_img:
                    out_img = _normalize_white_64(src_img)
                    out_img.save(png_path, format="PNG", optimize=True)
                if spec.svg_member is not None and spec.svg_member in zf.namelist():
                    svg_path = out_dir / f"{spec.name}.svg"
                    svg_path.write_bytes(zf.read(spec.svg_member))
            results.append((spec, png_path, svg_path))
    finally:
        for zf in zips.values():
            zf.close()
    return results


def main(argv: list[str] | None = None) -> int:
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")

    parser = argparse.ArgumentParser(description="Build 64x64 white UI icons from Kenney packs.")
    parser.add_argument("--sources", type=Path, default=DEFAULT_SOURCES)
    parser.add_argument("--out", type=Path, default=ICONS_OUT)
    args = parser.parse_args(argv)

    built = build_icons(args.sources, args.out)
    print(f"Built {len(built)} icons in {args.out}:")
    for spec, png_path, svg_path in built:
        with Image.open(png_path) as im:
            w, h = im.size
            mode = im.mode
        src_desc = f"{spec.pack_id}:{spec.png_member}" if spec.png_member else "procedural"
        svg_flag = "+SVG" if svg_path else ""
        print(f"  [OK] {spec.name}.png ({w}x{h} {mode}) {svg_flag:4s} <- {src_desc}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
