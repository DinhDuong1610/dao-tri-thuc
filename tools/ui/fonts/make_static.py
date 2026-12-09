#!/usr/bin/env python3
"""Prepare static Vietnamese TTF fonts for Dao Tri Thuc UI Toolkit (T-109).

Usage:
    python tools/ui/fonts/make_static.py [--sources D:/IT/TRAINING/UNITY/dtt-asset-sources]

Outputs (9 static TTFs + 3 OFL.txt):
    unity/Assets/_Project/UI/Fonts/Baloo2/{Baloo2-SemiBold,Baloo2-Bold,Baloo2-ExtraBold}.ttf + OFL.txt
    unity/Assets/_Project/UI/Fonts/BeVietnamPro/{BeVietnamPro-Regular,Medium,SemiBold,Bold}.ttf + OFL.txt
    unity/Assets/_Project/UI/Fonts/JetBrainsMono/{JetBrainsMono-Regular,JetBrainsMono-Bold}.ttf + OFL.txt
"""
from __future__ import annotations

import argparse
import shutil
import sys
import unicodedata
import zipfile
from pathlib import Path

from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

# UI_STYLE_GUIDE.md §3 Vietnamese verification string
VIETNAMESE_CHECK_STRING = (
    "ẮẰẲẴẶắằẳẵặẤẦẨẪẬấầẩẫậỨỪỬỮỰứừửữựỐỒỔỖỘốồổỗộƠỚỜỞỠỢơớờởỡợĐđ ẾỀỂỄỆếềểễệ ỳỷỹỵ"
)

DEFAULT_SOURCES = Path("D:/IT/TRAINING/UNITY/dtt-asset-sources")
REPO_ROOT = Path(__file__).resolve().parents[3]
FONTS_OUT = REPO_ROOT / "unity" / "Assets" / "_Project" / "UI" / "Fonts"


def _set_static_names(font: TTFont, family: str, subfamily: str) -> None:
    """Ensure name table reflects the instantiated static weight cleanly."""
    name_table = font["name"]
    full_name = f"{family} {subfamily}" if subfamily != "Regular" else family
    ps_name = f"{family.replace(' ', '')}-{subfamily.replace(' ', '')}"
    for record in name_table.names:
        if record.nameID == 1:
            record.string = family
        elif record.nameID == 2:
            record.string = subfamily
        elif record.nameID == 4:
            record.string = full_name
        elif record.nameID == 6:
            record.string = ps_name
        elif record.nameID == 16:
            record.string = family
        elif record.nameID == 17:
            record.string = subfamily


def build_baloo2(sources: Path, out_dir: Path) -> list[Path]:
    out_dir.mkdir(parents=True, exist_ok=True)
    src_dir = sources / "fnt-baloo2"
    var_ttf = src_dir / "Baloo2[wght].ttf"
    if not var_ttf.exists():
        raise FileNotFoundError(f"Missing variable font: {var_ttf}")
    shutil.copy2(src_dir / "OFL.txt", out_dir / "OFL.txt")

    weights = [
        (600, "SemiBold", "Baloo2-SemiBold.ttf"),
        (700, "Bold", "Baloo2-Bold.ttf"),
        (800, "ExtraBold", "Baloo2-ExtraBold.ttf"),
    ]
    outputs: list[Path] = []
    for weight, subfamily, filename in weights:
        tt = TTFont(var_ttf)
        inst = instancer.instantiateVariableFont(
            tt, {"wght": weight}, inplace=False, updateFontNames=True
        )
        _set_static_names(inst, "Baloo 2", subfamily)
        dest = out_dir / filename
        inst.save(dest)
        inst.close()
        tt.close()
        outputs.append(dest)
    return outputs


def build_be_vietnam_pro(sources: Path, out_dir: Path) -> list[Path]:
    out_dir.mkdir(parents=True, exist_ok=True)
    src_dir = sources / "fnt-bevietnampro"
    shutil.copy2(src_dir / "OFL.txt", out_dir / "OFL.txt")

    files = [
        "BeVietnamPro-Regular.ttf",
        "BeVietnamPro-Medium.ttf",
        "BeVietnamPro-SemiBold.ttf",
        "BeVietnamPro-Bold.ttf",
    ]
    outputs: list[Path] = []
    for filename in files:
        src = src_dir / filename
        if not src.exists():
            raise FileNotFoundError(f"Missing font: {src}")
        dest = out_dir / filename
        shutil.copy2(src, dest)
        outputs.append(dest)
    return outputs


def build_jetbrains_mono(sources: Path, out_dir: Path) -> list[Path]:
    out_dir.mkdir(parents=True, exist_ok=True)
    src_dir = sources / "fnt-jetbrainsmono"
    zip_path = src_dir / "JetBrainsMono-2.304.zip"
    if not zip_path.exists():
        raise FileNotFoundError(f"Missing zip: {zip_path}")
    shutil.copy2(src_dir / "OFL.txt", out_dir / "OFL.txt")

    members = [
        ("fonts/ttf/JetBrainsMono-Regular.ttf", "JetBrainsMono-Regular.ttf"),
        ("fonts/ttf/JetBrainsMono-Bold.ttf", "JetBrainsMono-Bold.ttf"),
    ]
    outputs: list[Path] = []
    with zipfile.ZipFile(zip_path, "r") as zf:
        for member, filename in members:
            dest = out_dir / filename
            dest.write_bytes(zf.read(member))
            outputs.append(dest)
    return outputs


def verify_ttf(path: Path, check_str: str) -> tuple[bool, list[str], bool]:
    """Return (all_present, missing_chars, is_static)."""
    nfc = unicodedata.normalize("NFC", check_str)
    unique_chars = sorted({c for c in nfc if not c.isspace()})
    with TTFont(path) as font:
        cmap = font.getBestCmap() or {}
        missing = [c for c in unique_chars if ord(c) not in cmap]
        is_static = "fvar" not in font
    return (len(missing) == 0, missing, is_static)


def main(argv: list[str] | None = None) -> int:
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")

    parser = argparse.ArgumentParser(description="Build and verify static Vietnamese TTF fonts.")
    parser.add_argument("--sources", type=Path, default=DEFAULT_SOURCES)
    parser.add_argument("--out", type=Path, default=FONTS_OUT)
    args = parser.parse_args(argv)

    built: list[Path] = []
    built.extend(build_baloo2(args.sources, args.out / "Baloo2"))
    built.extend(build_be_vietnam_pro(args.sources, args.out / "BeVietnamPro"))
    built.extend(build_jetbrains_mono(args.sources, args.out / "JetBrainsMono"))

    check_count = len({c for c in unicodedata.normalize("NFC", VIETNAMESE_CHECK_STRING) if not c.isspace()})
    print(f"Verified {len(built)} static TTF fonts against {check_count} unique Vietnamese glyphs (UI_STYLE_GUIDE §3):")
    all_ok = True
    for ttf in built:
        ok, missing, is_static = verify_ttf(ttf, VIETNAMESE_CHECK_STRING)
        rel = ttf.relative_to(REPO_ROOT) if ttf.is_relative_to(REPO_ROOT) else ttf
        status = "PASS" if (ok and is_static) else "FAIL"
        print(f"  [{status}] {rel} | static={is_static} | size={ttf.stat().st_size:,} B | missing={len(missing)}")
        if not ok or not is_static:
            all_ok = False
            if missing:
                print(f"         Missing: {''.join(missing)}")

    return 0 if all_ok else 1


if __name__ == "__main__":
    raise SystemExit(main())
