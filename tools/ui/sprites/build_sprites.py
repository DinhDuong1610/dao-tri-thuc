#!/usr/bin/env python3
"""Generate @2x 9-slice UI sprites + contact-sheet preview for Dao Tri Thuc (T-109).

All colors come from a single PALETTE dict matching unity/Assets/_Project/UI/USS/tokens.uss
and docs/ux/UI_STYLE_GUIDE.md §2.

Usage:
    python tools/ui/sprites/build_sprites.py [--preview docs/ai/reports/T-109-preview.png]

Outputs:
    unity/Assets/_Project/UI/Sprites/*.png   (@2x PNGs; use -unity-slice-scale: 0.5 in USS)
    docs/ai/reports/T-109-preview.png        (contact sheet of sprites, icons, palette, fonts)
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

REPO_ROOT = Path(__file__).resolve().parents[3]
SPRITES_OUT = REPO_ROOT / "unity" / "Assets" / "_Project" / "UI" / "Sprites"
ICONS_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "UI" / "Icons"
FONTS_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "UI" / "Fonts"
DEFAULT_PREVIEW = REPO_ROOT / "docs" / "ai" / "reports" / "T-109-preview.png"

# Exact palette synchronized with UI_STYLE_GUIDE.md §2 & tokens.uss
PALETTE = {
    "panel_bg": "#13254A",
    "panel_bg_deep": "#0B1A36",
    "panel_inset": "#1A3366",
    "panel_border_gold": "#E8B84A",
    "panel_border_light": "#5FA8E6",
    "primary": "#FFC83D",
    "primary_top": "#FFDD5C",
    "primary_bottom": "#F5A623",
    "primary_edge": "#C77A12",
    "on_primary": "#3A2203",
    "secondary": "#2F7BD8",
    "secondary_top": "#4A96EE",
    "secondary_bottom": "#2466B8",
    "secondary_edge": "#1B4E96",
    "on_secondary": "#FFFFFF",
    "success": "#2FA84F",
    "success_bg": "#1F6B34",
    "success_border": "#5BD36B",
    "error": "#E04848",
    "error_bg": "#6B1F28",
    "error_border": "#FF7A7A",
    "warning": "#F5A623",
    "info": "#5FA8E6",
    "highlight": "#3FE0FF",
    "text": "#FFFFFF",
    "text_muted": "#B8C7E6",
    "disabled_bg": "#2B3550",
    "disabled_border": "#465578",
    "disabled_text": "#9AA7C2",
    "text_accent": "#FFD54A",
    "menu_top": "#1E3B70",
    "menu_bottom": "#102145",
    "menu_edge": "#9A6F1E",
}

# 9-slice specs in @2x pixels (L, R, T, B), mirrored in components.uss with -unity-slice-scale: 0.5
SLICE_SPECS: dict[str, tuple[int, int, int, int]] = {
    "panel-main.png": (68, 68, 60, 76),
    "panel-hud.png": (40, 40, 36, 44),
    "btn-primary-normal.png": (32, 32, 28, 36),
    "btn-primary-hover.png": (32, 32, 28, 36),
    "btn-primary-pressed.png": (32, 32, 28, 36),
    "btn-primary-disabled.png": (32, 32, 28, 36),
    "btn-secondary-normal.png": (32, 32, 28, 36),
    "btn-secondary-hover.png": (32, 32, 28, 36),
    "btn-secondary-pressed.png": (32, 32, 28, 36),
    "btn-secondary-disabled.png": (32, 32, 28, 36),
    "btn-ghost-normal.png": (28, 28, 28, 28),
    "btn-ghost-hover.png": (28, 28, 28, 28),
    "btn-ghost-pressed.png": (28, 28, 28, 28),
    "btn-ghost-disabled.png": (28, 28, 28, 28),
    "btn-menu-normal.png": (44, 44, 44, 52),
    "btn-menu-hover.png": (44, 44, 44, 52),
    "btn-menu-pressed.png": (44, 44, 44, 52),
    "btn-menu-disabled.png": (44, 44, 44, 52),
    "btn-menu-selected.png": (44, 44, 44, 52),
    "chip-pill.png": (36, 36, 16, 16),
    "answer-normal.png": (28, 28, 28, 28),
    "answer-selected.png": (28, 28, 28, 28),
    "answer-correct.png": (28, 28, 28, 28),
    "answer-wrong.png": (28, 28, 28, 28),
    "toast-info.png": (56, 56, 24, 24),
    "toast-success.png": (56, 56, 24, 24),
    "toast-error.png": (56, 56, 24, 24),
    "progress-track.png": (14, 14, 6, 6),
    "progress-fill-primary.png": (14, 14, 6, 6),
    "progress-fill-success.png": (14, 14, 6, 6),
    "progress-fill-error.png": (14, 14, 6, 6),
    "banner-wave.png": (48, 48, 44, 52),
    "banner-wave-won.png": (48, 48, 44, 52),
    "banner-wave-lost.png": (48, 48, 44, 52),
}


def hex_rgba(hex_str: str, alpha: int = 255) -> tuple[int, int, int, int]:
    h = hex_str.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), alpha)


def adjust_brightness(rgba: tuple[int, int, int, int], factor: float) -> tuple[int, int, int, int]:
    r, g, b, a = rgba
    return (
        max(0, min(255, round(r * factor))),
        max(0, min(255, round(g * factor))),
        max(0, min(255, round(b * factor))),
        a,
    )


def vertical_gradient(
    size: tuple[int, int],
    top_rgba: tuple[int, int, int, int],
    bottom_rgba: tuple[int, int, int, int],
) -> Image.Image:
    w, h = size
    strip = Image.new("RGBA", (1, h))
    px = strip.load()
    for y in range(h):
        t = y / max(1, h - 1)
        px[0, y] = tuple(round(top_rgba[i] + (bottom_rgba[i] - top_rgba[i]) * t) for i in range(4))
    return strip.resize((w, h), Image.Resampling.NEAREST)


def rounded_mask(size: tuple[int, int], box: tuple[int, int, int, int], radius: int, ss: int = 4) -> Image.Image:
    w, h = size
    m = Image.new("L", (w * ss, h * ss), 0)
    d = ImageDraw.Draw(m)
    x0, y0, x1, y1 = box
    d.rounded_rectangle(
        [x0 * ss, y0 * ss, x1 * ss, y1 * ss],
        radius=radius * ss,
        fill=255,
    )
    return m.resize((w, h), Image.Resampling.LANCZOS)


def draw_rounded_gradient(
    canvas: Image.Image,
    box: tuple[int, int, int, int],
    radius: int,
    top_rgba: tuple[int, int, int, int],
    bottom_rgba: tuple[int, int, int, int],
) -> None:
    x0, y0, x1, y1 = box
    bw, bh = x1 - x0, y1 - y0
    if bw <= 0 or bh <= 0:
        return
    grad = vertical_gradient((bw, bh), top_rgba, bottom_rgba)
    mask = rounded_mask((bw, bh), (0, 0, bw - 1, bh - 1), radius)
    # Multiply gradient alpha with rounded mask alpha
    g_alpha = grad.getchannel("A")
    combined_alpha = ImageChops.multiply(g_alpha, mask)
    grad.putalpha(combined_alpha)
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    layer.paste(grad, (x0, y0))
    canvas.alpha_composite(layer)


def draw_rounded_stroke(
    canvas: Image.Image,
    box: tuple[int, int, int, int],
    radius: int,
    width: int,
    color: tuple[int, int, int, int],
    ss: int = 4,
) -> None:
    w, h = canvas.size
    layer = Image.new("RGBA", (w * ss, h * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    x0, y0, x1, y1 = box
    d.rounded_rectangle(
        [x0 * ss, y0 * ss, x1 * ss, y1 * ss],
        radius=radius * ss,
        outline=color,
        width=width * ss,
    )
    down = layer.resize((w, h), Image.Resampling.LANCZOS)
    canvas.alpha_composite(down)


def add_drop_shadow(
    canvas: Image.Image,
    box: tuple[int, int, int, int],
    radius: int,
    offset_y: int,
    blur_radius: int,
    alpha: int = 90,  # ~35%
) -> None:
    x0, y0, x1, y1 = box
    s_box = (x0, y0 + offset_y, x1, y1 + offset_y)
    mask = rounded_mask(canvas.size, s_box, radius, ss=2)
    mask = mask.filter(ImageFilter.GaussianBlur(radius=blur_radius))
    # Scale mask intensity to desired alpha
    mask = mask.point(lambda v: (v * alpha) // 255)
    shadow = Image.new("RGBA", canvas.size, (0, 0, 0, 255))
    shadow.putalpha(mask)
    canvas.alpha_composite(shadow)


# ---------------------------------------------------------------------------
# Sprite builders
# ---------------------------------------------------------------------------

def build_panel_main() -> Image.Image:
    # 196x196 @2x: shadow padding L28 R28 T20 B36, body 140x140
    img = Image.new("RGBA", (196, 196), (0, 0, 0, 0))
    body = (28, 20, 168, 160)
    add_drop_shadow(img, body, radius=32, offset_y=8, blur_radius=12, alpha=90)
    draw_rounded_gradient(
        img,
        body,
        radius=32,
        top_rgba=hex_rgba("#172D59", 242),
        bottom_rgba=hex_rgba(PALETTE["panel_bg"], 242),
    )
    # Outer gold border (6px @2x = 3px ref)
    draw_rounded_stroke(img, body, radius=32, width=6, color=hex_rgba(PALETTE["panel_border_gold"]))
    # Subtle bright top-edge rim on gold frame
    inner_box = (body[0] + 10, body[1] + 10, body[2] - 10, body[3] - 10)
    # Inner light blue border (4px @2x = 2px ref)
    draw_rounded_stroke(img, inner_box, radius=24, width=4, color=hex_rgba(PALETTE["panel_border_light"], 230))
    return img


def build_panel_hud() -> Image.Image:
    # 128x128 @2x: shadow padding L12 R12 T8 B16, body 104x104
    img = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    body = (12, 8, 116, 112)
    add_drop_shadow(img, body, radius=24, offset_y=4, blur_radius=6, alpha=80)
    draw_rounded_gradient(
        img,
        body,
        radius=24,
        top_rgba=hex_rgba("#0F2347", 240),
        bottom_rgba=hex_rgba(PALETTE["panel_bg_deep"], 242),
    )
    draw_rounded_stroke(img, body, radius=24, width=3, color=hex_rgba(PALETTE["panel_border_light"], 190))
    return img


def build_3d_button(
    top_hex: str,
    bottom_hex: str,
    edge_hex: str,
    state: str,
    size: tuple[int, int] = (128, 96),
    radius: int = 22,
    border_hex: str | None = None,
    border_w: int = 0,
) -> Image.Image:
    w, h = size
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    margin_x = 4
    margin_top = 4
    margin_bottom = 4

    if state == "disabled":
        box = (margin_x, margin_top + 4, w - margin_x, h - margin_bottom - 4)
        draw_rounded_gradient(
            img,
            box,
            radius=radius,
            top_rgba=hex_rgba(PALETTE["disabled_bg"]),
            bottom_rgba=hex_rgba(PALETTE["disabled_bg"]),
        )
        draw_rounded_stroke(img, box, radius=radius, width=3, color=hex_rgba(PALETTE["disabled_border"]))
        return img

    top_c = hex_rgba(top_hex)
    bot_c = hex_rgba(bottom_hex)
    edge_c = hex_rgba(edge_hex)

    if state == "hover":
        top_c = adjust_brightness(top_c, 1.08)
        bot_c = adjust_brightness(bot_c, 1.08)
        edge_c = adjust_brightness(edge_c, 1.06)
        edge_h = 8
        shift_y = 0
    elif state == "pressed":
        top_c = adjust_brightness(top_c, 0.94)
        bot_c = adjust_brightness(bot_c, 0.94)
        edge_h = 2
        shift_y = 6
    else:  # normal
        edge_h = 8
        shift_y = 0

    face_top = margin_top + shift_y
    face_bottom = h - margin_bottom - 8 + shift_y
    edge_box = (margin_x, face_top + edge_h, w - margin_x, face_bottom + edge_h)
    face_box = (margin_x, face_top, w - margin_x, face_bottom)

    # Bottom 3D bevel edge
    draw_rounded_gradient(img, edge_box, radius=radius, top_rgba=edge_c, bottom_rgba=edge_c)
    # Main button face
    draw_rounded_gradient(img, face_box, radius=radius, top_rgba=top_c, bottom_rgba=bot_c)
    # Subtle glossy top inner highlight
    hl_box = (face_box[0] + 6, face_box[1] + 4, face_box[2] - 6, face_box[1] + (face_box[3] - face_box[1]) // 2)
    draw_rounded_gradient(
        img,
        hl_box,
        radius=max(6, radius - 6),
        top_rgba=(255, 255, 255, 68 if state != "pressed" else 32),
        bottom_rgba=(255, 255, 255, 0),
    )
    if border_hex and border_w > 0:
        draw_rounded_stroke(img, face_box, radius=radius, width=border_w, color=hex_rgba(border_hex))
    return img


def build_ghost_button(state: str) -> Image.Image:
    w, h = 128, 96
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    box = (6, 6, w - 6, h - 6)
    radius = 20
    if state == "normal":
        draw_rounded_gradient(img, box, radius, hex_rgba(PALETTE["panel_bg"], 70), hex_rgba(PALETTE["panel_bg"], 90))
        draw_rounded_stroke(img, box, radius, width=4, color=hex_rgba(PALETTE["panel_border_light"]))
    elif state == "hover":
        draw_rounded_gradient(img, box, radius, hex_rgba(PALETTE["secondary"], 90), hex_rgba(PALETTE["secondary"], 70))
        draw_rounded_stroke(img, box, radius, width=4, color=hex_rgba(PALETTE["highlight"]))
    elif state == "pressed":
        draw_rounded_gradient(img, box, radius, hex_rgba(PALETTE["secondary_edge"], 140), hex_rgba(PALETTE["secondary_edge"], 140))
        draw_rounded_stroke(img, box, radius, width=4, color=hex_rgba(PALETTE["panel_border_light"]))
    else:  # disabled
        draw_rounded_gradient(img, box, radius, hex_rgba(PALETTE["disabled_bg"], 130), hex_rgba(PALETTE["disabled_bg"], 130))
        draw_rounded_stroke(img, box, radius, width=4, color=hex_rgba(PALETTE["disabled_border"]))
    return img


def build_menu_button(state: str) -> Image.Image:
    w, h = 160, 160
    radius = 30
    if state == "selected":
        img = build_3d_button(
            "#264C92",
            "#152D5C",
            PALETTE["secondary_edge"],
            "normal",
            size=(w, h),
            radius=radius,
            border_hex=PALETTE["highlight"],
            border_w=6,
        )
        inner = (16, 16, w - 16, h - 24)
        draw_rounded_stroke(img, inner, radius=radius - 8, width=3, color=hex_rgba(PALETTE["highlight"], 140))
        return img

    border = PALETTE["panel_border_gold"] if state != "hover" else "#FFE07D"
    img = build_3d_button(
        PALETTE["menu_top"],
        PALETTE["menu_bottom"],
        PALETTE["menu_edge"],
        state,
        size=(w, h),
        radius=radius,
        border_hex=border if state != "disabled" else None,
        border_w=6 if state != "disabled" else 0,
    )
    if state != "disabled":
        shift = 6 if state == "pressed" else 0
        inner = (16, 16 + shift, w - 16, h - 24 + shift)
        draw_rounded_stroke(img, inner, radius=radius - 8, width=3, color=hex_rgba(PALETTE["panel_border_light"], 170))
    return img


def build_chip_pill() -> Image.Image:
    w, h = 128, 72
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    box = (2, 2, w - 2, h - 2)
    r = (h - 4) // 2
    draw_rounded_gradient(img, box, r, hex_rgba("#102246", 240), hex_rgba(PALETTE["panel_bg_deep"], 242))
    draw_rounded_stroke(img, box, r, width=3, color=hex_rgba(PALETTE["panel_border_light"], 230))
    return img


def build_answer_bar(state: str) -> Image.Image:
    w, h = 128, 96
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    box = (4, 4, w - 4, h - 4)
    r = 20
    if state == "normal":
        draw_rounded_gradient(img, box, r, hex_rgba("#1E3A72"), hex_rgba(PALETTE["panel_inset"]))
        draw_rounded_stroke(img, box, r, width=3, color=hex_rgba(PALETTE["panel_border_light"], 210))
    elif state == "selected":
        draw_rounded_gradient(img, box, r, hex_rgba("#24498C"), hex_rgba("#1A356B"))
        draw_rounded_stroke(img, box, r, width=5, color=hex_rgba(PALETTE["highlight"]))
    elif state == "correct":
        draw_rounded_gradient(img, box, r, hex_rgba("#267F3E"), hex_rgba(PALETTE["success_bg"]))
        draw_rounded_stroke(img, box, r, width=4, color=hex_rgba(PALETTE["success_border"]))
    elif state == "wrong":
        draw_rounded_gradient(img, box, r, hex_rgba("#822631"), hex_rgba(PALETTE["error_bg"]))
        draw_rounded_stroke(img, box, r, width=4, color=hex_rgba(PALETTE["error_border"]))
    return img


def build_toast(border_hex: str) -> Image.Image:
    w, h = 160, 112
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    box = (8, 6, w - 8, h - 10)
    r = (box[3] - box[1]) // 2
    add_drop_shadow(img, box, radius=r, offset_y=4, blur_radius=5, alpha=85)
    draw_rounded_gradient(img, box, r, hex_rgba("#102246", 246), hex_rgba(PALETTE["panel_bg_deep"], 248))
    draw_rounded_stroke(img, box, r, width=4, color=hex_rgba(border_hex))
    return img


def build_progress_track() -> Image.Image:
    w, h = 64, 24
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    box = (1, 1, w - 1, h - 1)
    r = (h - 2) // 2
    draw_rounded_gradient(img, box, r, hex_rgba("#071226"), hex_rgba(PALETTE["panel_bg_deep"]))
    draw_rounded_stroke(img, box, r, width=2, color=hex_rgba(PALETTE["panel_border_light"], 210))
    return img


def build_progress_fill(top_hex: str, bottom_hex: str) -> Image.Image:
    w, h = 64, 24
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    box = (2, 2, w - 2, h - 2)
    r = (h - 4) // 2
    draw_rounded_gradient(img, box, r, hex_rgba(top_hex), hex_rgba(bottom_hex))
    return img


def build_wave_banner(variant: str) -> Image.Image:
    w, h = 256, 144
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    body = (16, 12, w - 16, h - 20)
    r = 24
    add_drop_shadow(img, body, radius=r, offset_y=6, blur_radius=8, alpha=95)
    if variant == "won":
        top_c, bot_c = hex_rgba("#278040", 246), hex_rgba("#144722", 248)
        border_out, border_in = hex_rgba(PALETTE["success_border"]), hex_rgba("#9BF0A7", 170)
    elif variant == "lost":
        top_c, bot_c = hex_rgba("#822631", 246), hex_rgba("#451219", 248)
        border_out, border_in = hex_rgba(PALETTE["error_border"]), hex_rgba("#FFB0B0", 170)
    else:
        top_c, bot_c = hex_rgba("#183263", 246), hex_rgba(PALETTE["panel_bg_deep"], 248)
        border_out, border_in = hex_rgba(PALETTE["panel_border_gold"]), hex_rgba(PALETTE["panel_border_light"], 200)

    draw_rounded_gradient(img, body, r, top_c, bot_c)
    draw_rounded_stroke(img, body, r, width=6, color=border_out)
    inner = (body[0] + 10, body[1] + 10, body[2] - 10, body[3] - 10)
    draw_rounded_stroke(img, inner, r - 6, width=3, color=border_in)
    return img


def build_reward_sunburst() -> Image.Image:
    size = 512
    cx = cy = size / 2.0
    max_r = size * 0.49
    rays = 16
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    px = img.load()
    gold_r, gold_g, gold_b, _ = hex_rgba(PALETTE["text_accent"])
    warm_r, warm_g, warm_b, _ = hex_rgba(PALETTE["primary"])

    for y in range(size):
        dy = y - cy
        for x in range(size):
            dx = x - cx
            dist = math.hypot(dx, dy)
            if dist >= max_r:
                continue
            r_norm = dist / max_r
            angle = math.atan2(dy, dx)
            # Soft radial rays + central glow
            ray_wave = 0.5 + 0.5 * math.cos(angle * rays)
            ray_strength = (ray_wave ** 2.2) * ((1.0 - r_norm) ** 1.45)
            core_glow = max(0.0, 1.0 - (r_norm / 0.55)) ** 2.0 * 0.75
            alpha_f = min(1.0, ray_strength * 0.85 + core_glow)
            if alpha_f <= 0.004:
                continue
            mix = min(1.0, r_norm * 1.1)
            cr = round(gold_r + (warm_r - gold_r) * mix)
            cg = round(gold_g + (warm_g - gold_g) * mix)
            cb = round(gold_b + (warm_b - gold_b) * mix)
            px[x, y] = (cr, cg, cb, round(alpha_f * 235))
    return img


def build_all_sprites(out_dir: Path) -> list[Path]:
    out_dir.mkdir(parents=True, exist_ok=True)
    builders = {
        "panel-main.png": build_panel_main,
        "panel-hud.png": build_panel_hud,
        "btn-primary-normal.png": lambda: build_3d_button(PALETTE["primary_top"], PALETTE["primary_bottom"], PALETTE["primary_edge"], "normal"),
        "btn-primary-hover.png": lambda: build_3d_button(PALETTE["primary_top"], PALETTE["primary_bottom"], PALETTE["primary_edge"], "hover"),
        "btn-primary-pressed.png": lambda: build_3d_button(PALETTE["primary_top"], PALETTE["primary_bottom"], PALETTE["primary_edge"], "pressed"),
        "btn-primary-disabled.png": lambda: build_3d_button(PALETTE["primary_top"], PALETTE["primary_bottom"], PALETTE["primary_edge"], "disabled"),
        "btn-secondary-normal.png": lambda: build_3d_button(PALETTE["secondary_top"], PALETTE["secondary_bottom"], PALETTE["secondary_edge"], "normal"),
        "btn-secondary-hover.png": lambda: build_3d_button(PALETTE["secondary_top"], PALETTE["secondary_bottom"], PALETTE["secondary_edge"], "hover"),
        "btn-secondary-pressed.png": lambda: build_3d_button(PALETTE["secondary_top"], PALETTE["secondary_bottom"], PALETTE["secondary_edge"], "pressed"),
        "btn-secondary-disabled.png": lambda: build_3d_button(PALETTE["secondary_top"], PALETTE["secondary_bottom"], PALETTE["secondary_edge"], "disabled"),
        "btn-ghost-normal.png": lambda: build_ghost_button("normal"),
        "btn-ghost-hover.png": lambda: build_ghost_button("hover"),
        "btn-ghost-pressed.png": lambda: build_ghost_button("pressed"),
        "btn-ghost-disabled.png": lambda: build_ghost_button("disabled"),
        "btn-menu-normal.png": lambda: build_menu_button("normal"),
        "btn-menu-hover.png": lambda: build_menu_button("hover"),
        "btn-menu-pressed.png": lambda: build_menu_button("pressed"),
        "btn-menu-disabled.png": lambda: build_menu_button("disabled"),
        "btn-menu-selected.png": lambda: build_menu_button("selected"),
        "chip-pill.png": build_chip_pill,
        "answer-normal.png": lambda: build_answer_bar("normal"),
        "answer-selected.png": lambda: build_answer_bar("selected"),
        "answer-correct.png": lambda: build_answer_bar("correct"),
        "answer-wrong.png": lambda: build_answer_bar("wrong"),
        "toast-info.png": lambda: build_toast(PALETTE["info"]),
        "toast-success.png": lambda: build_toast(PALETTE["success_border"]),
        "toast-error.png": lambda: build_toast(PALETTE["error_border"]),
        "progress-track.png": build_progress_track,
        "progress-fill-primary.png": lambda: build_progress_fill(PALETTE["primary_top"], PALETTE["primary_bottom"]),
        "progress-fill-success.png": lambda: build_progress_fill(PALETTE["success_border"], PALETTE["success"]),
        "progress-fill-error.png": lambda: build_progress_fill(PALETTE["error_border"], PALETTE["error"]),
        "banner-wave.png": lambda: build_wave_banner("default"),
        "banner-wave-won.png": lambda: build_wave_banner("won"),
        "banner-wave-lost.png": lambda: build_wave_banner("lost"),
        "reward-sunburst.png": build_reward_sunburst,
    }
    outputs: list[Path] = []
    for filename, fn in builders.items():
        img = fn()
        dest = out_dir / filename
        img.save(dest, format="PNG", optimize=True)
        outputs.append(dest)
    return outputs


# ---------------------------------------------------------------------------
# Contact sheet preview generator
# ---------------------------------------------------------------------------

def _load_font(rel: str, size: int) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    p = FONTS_DIR / rel
    if p.exists():
        return ImageFont.truetype(str(p), size=size)
    return ImageFont.load_default()


def build_contact_sheet(sprites_dir: Path, icons_dir: Path, preview_path: Path) -> None:
    preview_path.parent.mkdir(parents=True, exist_ok=True)
    W, H = 1920, 1280
    sheet = Image.new("RGBA", (W, H), hex_rgba("#081329"))
    draw = ImageDraw.Draw(sheet)

    f_title = _load_font("Baloo2/Baloo2-ExtraBold.ttf", 34)
    f_h2 = _load_font("Baloo2/Baloo2-Bold.ttf", 22)
    f_body = _load_font("BeVietnamPro/BeVietnamPro-SemiBold.ttf", 15)
    f_cap = _load_font("BeVietnamPro/BeVietnamPro-Regular.ttf", 13)
    f_code = _load_font("JetBrainsMono/JetBrainsMono-Regular.ttf", 15)

    draw.text((36, 22), "DAO TRI THUC — UI KIT PREVIEW (T-109 @2x Sprites, 64px Icons, Static VN Fonts)", fill=hex_rgba(PALETTE["text_accent"]), font=f_title)
    draw.text((36, 66), "Generated procedurally via tools/ui/{sprites,icons,fonts} | Palette synced with tokens.uss & UI_STYLE_GUIDE §2-5", fill=hex_rgba(PALETTE["text_muted"]), font=f_cap)

    # Section 1: 9-slice sprites grid (left & top)
    draw.text((36, 100), "1. @2x 9-SLICE SPRITES (scaled down to preview)", fill=hex_rgba(PALETTE["info"]), font=f_h2)
    sprite_files = sorted(p for p in sprites_dir.glob("*.png"))
    cols = 6
    cell_w, cell_h = 200, 118
    start_x, start_y = 36, 134
    for idx, sp in enumerate(sprite_files):
        col = idx % cols
        row = idx // cols
        cx = start_x + col * cell_w
        cy = start_y + row * cell_h
        # Cell card backdrop
        draw.rounded_rectangle([cx, cy, cx + cell_w - 12, cy + cell_h - 12], radius=8, fill=hex_rgba("#0E1D3B"), outline=hex_rgba("#243B6B"))
        with Image.open(sp) as im:
            im_rgba = im.convert("RGBA")
            max_w, max_h = cell_w - 28, cell_h - 40
            scale = min(max_w / im_rgba.width, max_h / im_rgba.height, 1.0)
            nw, nh = max(1, round(im_rgba.width * scale)), max(1, round(im_rgba.height * scale))
            thumb = im_rgba.resize((nw, nh), Image.Resampling.LANCZOS)
            px = cx + (cell_w - 12 - nw) // 2
            py = cy + 6 + (max_h - nh) // 2
            sheet.alpha_composite(thumb, (px, py))
        draw.text((cx + 8, cy + cell_h - 30), sp.stem, fill=hex_rgba(PALETTE["text_muted"]), font=f_cap)

    # Section 2: Icons (right column)
    rx = 1264
    draw.text((rx, 100), "2. WHITE 64x64 ICONS (tintable via USS)", fill=hex_rgba(PALETTE["info"]), font=f_h2)
    icon_files = sorted(icons_dir.glob("ic-*.png"))
    i_cols = 4
    i_cw, i_ch = 152, 92
    for idx, ic in enumerate(icon_files):
        col = idx % i_cols
        row = idx // i_cols
        cx = rx + col * i_cw
        cy = 134 + row * i_ch
        draw.rounded_rectangle([cx, cy, cx + i_cw - 10, cy + i_ch - 10], radius=8, fill=hex_rgba("#12264C"), outline=hex_rgba("#2B487D"))
        with Image.open(ic) as im:
            thumb = im.convert("RGBA").resize((44, 44), Image.Resampling.LANCZOS)
            sheet.alpha_composite(thumb, (cx + (i_cw - 10 - 44) // 2, cy + 8))
        draw.text((cx + 8, cy + 58), ic.stem, fill=hex_rgba(PALETTE["text"]), font=f_cap)

    # Section 3: Vietnamese Fonts verification strip (bottom)
    fy = 860
    draw.rounded_rectangle([36, fy, W - 36, H - 30], radius=14, fill=hex_rgba(PALETTE["panel_bg"]), outline=hex_rgba(PALETTE["panel_border_gold"]), width=3)
    draw.text((60, fy + 18), "3. VIETNAMESE STATIC FONTS CHECK (UI_STYLE_GUIDE §3)", fill=hex_rgba(PALETTE["text_accent"]), font=f_h2)

    vn_check = "ẮẰẲẴẶắằẳẵặẤẦẨẪẬấầẩẫậỨỪỬỮỰứừửữựỐỒỔỖỘốồổỗộƠỚỜỞỠỢơớờởỡợĐđ ẾỀỂỄỆếềểễệ ỳỷỹỵ"
    draw.text((60, fy + 58), "Baloo 2 ExtraBold (800):  ĐẢO TRI THỨC — CÂU HỎI KIẾN THỨC — TIẾP TỤC BỐ TRÍ", fill=hex_rgba(PALETTE["text"]), font=_load_font("Baloo2/Baloo2-ExtraBold.ttf", 26))
    draw.text((60, fy + 98), f"Baloo 2 Bold (700): {vn_check}", fill=hex_rgba(PALETTE["text_accent"]), font=_load_font("Baloo2/Baloo2-Bold.ttf", 21))
    draw.text((60, fy + 138), f"Be Vietnam Pro Regular (400): {vn_check}", fill=hex_rgba(PALETTE["text"]), font=_load_font("BeVietnamPro/BeVietnamPro-Regular.ttf", 20))
    draw.text((60, fy + 174), f"Be Vietnam Pro SemiBold (600): Đạt 6/8 yêu cầu · Thưởng học +80 vật liệu · Cần thêm 40 vật liệu", fill=hex_rgba(PALETTE["text_muted"]), font=_load_font("BeVietnamPro/BeVietnamPro-SemiBold.ttf", 19))
    draw.text((60, fy + 212), f"JetBrains Mono Regular (400): def tinh_tong(n): return sum(range(1, n + 1))  # Kết quả tiếng Việt", fill=hex_rgba("#C3E88D"), font=f_code)
    draw.text((60, fy + 244), f"JetBrains Mono Bold (700):    {vn_check}", fill=hex_rgba("#89DDFF"), font=_load_font("JetBrainsMono/JetBrainsMono-Bold.ttf", 16))

    # Swatch bar at bottom of font panel
    swatches = [
        ("panel-bg", PALETTE["panel_bg"]),
        ("bg-deep", PALETTE["panel_bg_deep"]),
        ("inset", PALETTE["panel_inset"]),
        ("gold", PALETTE["panel_border_gold"]),
        ("light", PALETTE["panel_border_light"]),
        ("primary", PALETTE["primary"]),
        ("secondary", PALETTE["secondary"]),
        ("success", PALETTE["success"]),
        ("error", PALETTE["error"]),
        ("highlight", PALETTE["highlight"]),
        ("disabled", PALETTE["disabled_bg"]),
    ]
    sx = 60
    sy = fy + 292
    for label, hex_c in swatches:
        draw.rounded_rectangle([sx, sy, sx + 150, sy + 64], radius=8, fill=hex_rgba(hex_c), outline=hex_rgba("#FFFFFF", 90), width=2)
        text_c = hex_rgba("#13254A") if label in ("primary", "gold", "highlight") else hex_rgba("#FFFFFF")
        draw.text((sx + 10, sy + 12), label, fill=text_c, font=f_body)
        draw.text((sx + 10, sy + 36), hex_c, fill=text_c, font=f_cap)
        sx += 162

    sheet.convert("RGB").save(preview_path, format="PNG", optimize=True)


def main(argv: list[str] | None = None) -> int:
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")

    parser = argparse.ArgumentParser(description="Generate @2x 9-slice UI sprites and contact sheet.")
    parser.add_argument("--out", type=Path, default=SPRITES_OUT)
    parser.add_argument("--preview", type=Path, default=DEFAULT_PREVIEW)
    parser.add_argument("--no-preview", action="store_true")
    args = parser.parse_args(argv)

    built = build_all_sprites(args.out)
    print(f"Generated {len(built)} @2x sprites in {args.out}:")
    for p in built:
        with Image.open(p) as im:
            w, h = im.size
        sl = SLICE_SPECS.get(p.name)
        sl_str = f"slice(L={sl[0]},R={sl[1]},T={sl[2]},B={sl[3]})" if sl else "non-9slice"
        print(f"  [OK] {p.name:28s} {w:3d}x{h:<3d}  {sl_str}")

    if not args.no_preview:
        build_contact_sheet(args.out, ICONS_DIR, args.preview)
        print(f"Saved preview contact sheet: {args.preview}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
