# -*- coding: utf-8 -*-
"""
T-142 Lô 1 — Render 4 ảnh mockup giao diện 1920x1080 (WebP) cho Đảo Tri Thức:
  1. docs/art/concepts/ui/UI-KIT.webp
  2. docs/art/concepts/ui/SCR-ISLAND.webp
  3. docs/art/concepts/ui/SCR-PVE.webp
  4. docs/art/concepts/ui/SCR-REGION.webp

Phong cách: bộ đôi ứng viên UI-01 (Free Casual GUI) + UI-02 (Kenney UI Pack CC0),
bảng màu navy–vàng–xanh theo CONCEPT_BRIEF §7, Q7-1 và UI_STYLE_GUIDE §2–§5.
Nền cảnh 3D: dùng trực tiếp ảnh concept T-141 đã PM duyệt.
Chữ tiếng Việt: 100% đúng chính tả và dấu bằng font OFL (Baloo 2, Be Vietnam Pro, JetBrains Mono).
"""

import math
import os
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[3]
OUT_DIR = ROOT / "docs" / "art" / "concepts" / "ui"
OUT_DIR.mkdir(parents=True, exist_ok=True)

FONT_DIRS = [
    *([Path(os.environ["DTT_FONT_DIR"])] if os.environ.get("DTT_FONT_DIR") else []),
    ROOT / "unity" / "Assets" / "_Project" / "UI" / "Fonts",
    Path(r"C:\Windows\Fonts"),
]

# --- Color tokens (UI_STYLE_GUIDE §2) ---
C = {
    "panel_bg": (19, 37, 74),         # #13254A
    "panel_bg_top": (26, 51, 100),    # subtle top highlight
    "panel_bg_deep": (11, 26, 54),    # #0B1A36
    "panel_inset": (26, 51, 102),     # #1A3366
    "panel_row_me": (30, 63, 122),    # #1E3F7A
    "border_gold": (232, 184, 74),    # #E8B84A
    "border_gold_hi": (255, 224, 128),
    "border_light": (95, 168, 230),   # #5FA8E6
    "primary_top": (255, 221, 92),    # #FFDD5C
    "primary": (255, 200, 61),        # #FFC83D
    "primary_bot": (245, 166, 35),    # #F5A623
    "primary_edge": (199, 122, 18),   # #C77A12
    "on_primary": (58, 34, 3),        # #3A2203
    "secondary_top": (68, 146, 240),
    "secondary": (47, 123, 216),      # #2F7BD8
    "secondary_bot": (34, 98, 184),
    "secondary_edge": (27, 78, 150),  # #1B4E96
    "on_secondary": (255, 255, 255),
    "success": (47, 168, 79),         # #2FA84F
    "success_bg": (31, 107, 52),      # #1F6B34
    "success_border": (91, 211, 107), # #5BD36B
    "error": (224, 72, 72),           # #E04848
    "error_bg": (107, 31, 40),        # #6B1F28
    "error_border": (255, 122, 122),  # #FF7A7A
    "warning": (245, 166, 35),        # #F5A623
    "info": (95, 168, 230),           # #5FA8E6
    "highlight": (63, 224, 255),      # #3FE0FF
    "text": (255, 255, 255),          # #FFFFFF
    "text_muted": (184, 199, 230),    # #B8C7E6
    "text_disabled": (154, 167, 194), # #9AA7C2
    "disabled_bg": (43, 53, 80),      # #2B3550
    "text_accent": (255, 213, 74),    # #FFD54A
    "code_bg": (14, 22, 48),          # #0E1630
    "syn_text": (230, 237, 247),      # #E6EDF7
    "syn_kw": (199, 146, 234),        # #C792EA
    "syn_builtin": (224, 168, 255),   # #E0A8FF
    "syn_num": (247, 140, 108),       # #F78C6C
    "syn_str": (195, 232, 141),       # #C3E88D
    "syn_op": (137, 221, 255),        # #89DDFF
    "syn_comment": (138, 151, 184),   # #8A97B8
    "syn_func": (130, 170, 255),      # #82AAFF
    "gold": (255, 200, 61),
    "silver": (201, 211, 224),
    "bronze": (208, 138, 78),
}


def find_font(filename, fallback="segoeuib.ttf"):
    for d in FONT_DIRS:
        p = d / filename
        if p.exists():
            return str(p)
    return str(Path(r"C:\Windows\Fonts") / fallback)


def get_font(family, size, weight=None):
    if family == "display":
        f = ImageFont.truetype(find_font("Baloo2-Bold.ttf", "segoeuib.ttf"), size)
        try:
            f.set_variation_by_axes([weight or 750])
        except Exception:
            pass
        return f
    elif family == "body":
        if (weight or 400) >= 700:
            return ImageFont.truetype(find_font("BeVietnamPro-Bold.ttf", "segoeuib.ttf"), size)
        elif (weight or 400) >= 600:
            return ImageFont.truetype(find_font("BeVietnamPro-SemiBold.ttf", "seguisb.ttf"), size)
        else:
            return ImageFont.truetype(find_font("BeVietnamPro-Regular.ttf", "segoeui.ttf"), size)
    elif family == "code":
        f = ImageFont.truetype(find_font("JetBrainsMono-Regular.ttf", "consola.ttf"), size)
        try:
            f.set_variation_by_axes([weight or 500])
        except Exception:
            pass
        return f
    return ImageFont.load_default()


# --- Image helpers ---
def load_bg(rel_path, size=(1920, 1080)):
    im = Image.open(ROOT / rel_path).convert("RGBA")
    return im.resize(size, Image.Resampling.LANCZOS)


def extract_beige_cutout(rel_path, box_frac, out_size=None, tol=36):
    """Crop from a studio-beige (#EDE3D2) concept sheet and softly remove beige background."""
    im = Image.open(ROOT / rel_path).convert("RGBA")
    w, h = im.size
    x0, y0, x1, y1 = int(w * box_frac[0]), int(h * box_frac[1]), int(w * box_frac[2]), int(h * box_frac[3])
    crop = im.crop((x0, y0, x1, y1))
    px = crop.load()
    cw, ch = crop.size
    # Sample corner color as studio background
    bg = px[2, 2][:3]
    for y in range(ch):
        for x in range(cw):
            r, g, b, a = px[x, y]
            dist = math.sqrt((r - bg[0]) ** 2 + (g - bg[1]) ** 2 + (b - bg[2]) ** 2)
            if dist < tol:
                px[x, y] = (r, g, b, 0)
            elif dist < tol + 18:
                na = int(255 * (dist - tol) / 18.0)
                px[x, y] = (r, g, b, min(a, na))
    # Trim transparent margins
    bbox = crop.getbbox()
    if bbox:
        crop = crop.crop(bbox)
    if out_size:
        crop.thumbnail(out_size, Image.Resampling.LANCZOS)
    return crop


def make_gradient_rect(w, h, top_rgb, bot_rgb, alpha=255, radius=0):
    """Create vertical gradient RGBA image clipped to rounded rectangle."""
    w, h = max(1, int(w)), max(1, int(h))
    grad = Image.new("RGBA", (w, h))
    draw = ImageDraw.Draw(grad)
    for y in range(h):
        t = y / max(1, h - 1)
        r = int(top_rgb[0] + (bot_rgb[0] - top_rgb[0]) * t)
        g = int(top_rgb[1] + (bot_rgb[1] - top_rgb[1]) * t)
        b = int(top_rgb[2] + (bot_rgb[2] - top_rgb[2]) * t)
        draw.line([(0, y), (w, y)], fill=(r, g, b, alpha))
    if radius > 0:
        mask = Image.new("L", (w, h), 0)
        ImageDraw.Draw(mask).rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=255)
        grad.putalpha(Image.composite(grad.getchannel("A"), Image.new("L", (w, h), 0), mask))
    return grad


def draw_shadow(canvas, box, radius=20, offset=(0, 8), blur=16, alpha=110):
    x0, y0, x1, y1 = [int(v) for v in box]
    pad = blur * 2
    sw, sh = (x1 - x0) + pad * 2, (y1 - y0) + pad * 2
    sh_img = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
    ImageDraw.Draw(sh_img).rounded_rectangle(
        [pad, pad, sw - pad - 1, sh - pad - 1], radius=radius, fill=(5, 11, 24, alpha)
    )
    sh_img = sh_img.filter(ImageFilter.GaussianBlur(blur))
    canvas.alpha_composite(sh_img, (x0 - pad + offset[0], y0 - pad + offset[1]))


def draw_panel(canvas, box, radius=24, alpha=242, gold_border=True, header_h=0):
    """9-slice-style stylized navy panel with gold outer + light blue inner border."""
    x0, y0, x1, y1 = [int(v) for v in box]
    w, h = x1 - x0, y1 - y0
    draw_shadow(canvas, box, radius=radius, offset=(0, 8), blur=14, alpha=115)
    bg = make_gradient_rect(w, h, C["panel_bg_top"], C["panel_bg_deep"], alpha=alpha, radius=radius)
    canvas.alpha_composite(bg, (x0, y0))

    d = ImageDraw.Draw(canvas)
    if header_h > 0:
        hdr = make_gradient_rect(w - 10, header_h, (24, 49, 98), (16, 33, 68), alpha=245, radius=radius - 5)
        canvas.alpha_composite(hdr, (x0 + 5, y0 + 5))
        d.line([(x0 + 18, y0 + header_h + 6), (x1 - 18, y0 + header_h + 6)], fill=(*C["border_light"], 90), width=2)

    if gold_border:
        # Inner light blue border
        d.rounded_rectangle([x0 + 5, y0 + 5, x1 - 5, y1 - 5], radius=max(4, radius - 4), outline=(*C["border_light"], 190), width=2)
        # Outer gold border
        d.rounded_rectangle([x0, y0, x1, y1], radius=radius, outline=(*C["border_gold"], 255), width=4)
        # Top subtle gold gleam
        d.line([(x0 + radius, y0 + 2), (x1 - radius, y0 + 2)], fill=(*C["border_gold_hi"], 220), width=2)
    else:
        d.rounded_rectangle([x0, y0, x1, y1], radius=radius, outline=(*C["border_light"], 200), width=2)


def draw_button(canvas, box, text, style="primary", font_size=30, icon_fn=None, radius=16):
    """Stylized 3D extruded casual game button (UI-01 / UI-02 style)."""
    x0, y0, x1, y1 = [int(v) for v in box]
    w, h = x1 - x0, y1 - y0
    d = ImageDraw.Draw(canvas)
    edge_h = 6 if style in ("primary", "secondary") else 0

    if style == "primary":
        draw_shadow(canvas, box, radius=radius, offset=(0, 6), blur=10, alpha=90)
        d.rounded_rectangle([x0, y0 + edge_h, x1, y1], radius=radius, fill=(*C["primary_edge"], 255))
        face = make_gradient_rect(w, h - edge_h, C["primary_top"], C["primary_bot"], radius=radius)
        canvas.alpha_composite(face, (x0, y0))
        d.rounded_rectangle([x0 + 2, y0 + 2, x1 - 2, y1 - edge_h - 2], radius=radius - 2, outline=(255, 244, 185, 190), width=2)
        d.rounded_rectangle([x0, y0, x1, y1], radius=radius, outline=(145, 86, 10, 210), width=2)
        txt_col = C["on_primary"]
    elif style == "secondary":
        draw_shadow(canvas, box, radius=radius, offset=(0, 5), blur=8, alpha=85)
        d.rounded_rectangle([x0, y0 + edge_h, x1, y1], radius=radius, fill=(*C["secondary_edge"], 255))
        face = make_gradient_rect(w, h - edge_h, C["secondary_top"], C["secondary_bot"], radius=radius)
        canvas.alpha_composite(face, (x0, y0))
        d.rounded_rectangle([x0 + 2, y0 + 2, x1 - 2, y1 - edge_h - 2], radius=radius - 2, outline=(160, 212, 255, 160), width=2)
        txt_col = C["on_secondary"]
    elif style == "ghost":
        d.rounded_rectangle([x0, y0, x1, y1], radius=radius, fill=(19, 37, 74, 170), outline=(*C["border_light"], 220), width=2)
        txt_col = C["text"]
    elif style == "disabled":
        d.rounded_rectangle([x0, y0, x1, y1], radius=radius, fill=(*C["disabled_bg"], 255), outline=(90, 105, 138, 180), width=2)
        txt_col = C["text_disabled"]
    elif style == "pending":
        d.rounded_rectangle([x0, y0, x1, y1], radius=radius, fill=(75, 92, 130, 240), outline=(*C["border_light"], 190), width=2)
        txt_col = C["text"]
    else:
        txt_col = C["text"]

    font = get_font("display", font_size, 750)
    bbox = d.textbbox((0, 0), text, font=font)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    icon_w = 34 if icon_fn else 0
    total_w = tw + icon_w
    cx = x0 + (w - total_w) // 2
    cy = y0 + (h - edge_h - th) // 2 - bbox[1]
    if icon_fn:
        icon_fn(d, cx + 12, y0 + (h - edge_h) // 2, txt_col)
        cx += icon_w
    d.text((cx, cy), text, font=font, fill=(*txt_col, 255))


def draw_chip(canvas, box, text, icon_img=None, icon_fn=None, accent_prefix=None, bg_col=None, border_col=None, font_size=22):
    x0, y0, x1, y1 = [int(v) for v in box]
    h = y1 - y0
    r = h // 2
    d = ImageDraw.Draw(canvas)
    bg = bg_col or (*C["panel_bg_deep"], 235)
    bd = border_col or (*C["border_light"], 210)
    d.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=bg, outline=bd, width=2)

    cur_x = x0 + 16
    mid_y = (y0 + y1) // 2
    if icon_img is not None:
        iw, ih = icon_img.size
        canvas.alpha_composite(icon_img, (cur_x, mid_y - ih // 2))
        cur_x += iw + 10
    elif icon_fn is not None:
        icon_fn(d, cur_x + 12, mid_y)
        cur_x += 34

    if accent_prefix:
        f_num = get_font("display", font_size + 2, 750)
        b1 = d.textbbox((0, 0), accent_prefix, font=f_num)
        d.text((cur_x, mid_y - (b1[3] - b1[1]) // 2 - b1[1]), accent_prefix, font=f_num, fill=(*C["text_accent"], 255))
        cur_x += (b1[2] - b1[0]) + 8

    f_txt = get_font("body", font_size, 600)
    b2 = d.textbbox((0, 0), text, font=f_txt)
    tw2 = b2[2] - b2[0]
    if icon_img is None and icon_fn is None and accent_prefix is None:
        cur_x = x0 + ((x1 - x0) - tw2) // 2
    d.text((cur_x, mid_y - (b2[3] - b2[1]) // 2 - b2[1]), text, font=f_txt, fill=(*C["text"], 255))


def draw_icon_btn(canvas, cx, cy, size, icon_fn, bg=None, border=None):
    r = size // 2
    d = ImageDraw.Draw(canvas)
    x0, y0, x1, y1 = cx - r, cy - r, cx + r, cy + r
    d.rounded_rectangle([x0, y0, x1, y1], radius=14, fill=bg or (*C["panel_bg_deep"], 235), outline=border or (*C["border_light"], 220), width=2)
    icon_fn(d, cx, cy, C["text"])


# --- Crisp vector icons ---
def ic_play(d, cx, cy, col):
    d.polygon([(cx - 7, cy - 10), (cx - 7, cy + 10), (cx + 10, cy)], fill=(*col, 255))

def ic_up_arrow(d, cx, cy, col):
    d.polygon([(cx, cy - 12), (cx + 11, cy), (cx + 4, cy), (cx + 4, cy + 11), (cx - 4, cy + 11), (cx - 4, cy), (cx - 11, cy)], fill=(*col, 255))

def ic_lock(d, cx, cy, col):
    d.arc([cx - 7, cy - 12, cx + 7, cy + 2], 180, 360, fill=(*col, 255), width=3)
    d.rounded_rectangle([cx - 9, cy - 3, cx + 9, cy + 10], radius=3, fill=(*col, 255))

def ic_spinner(d, cx, cy, col):
    d.arc([cx - 10, cy - 10, cx + 10, cy + 10], 0, 270, fill=(*col, 255), width=3)

def ic_check(d, cx, cy, col=(255, 255, 255)):
    d.line([(cx - 9, cy + 1), (cx - 2, cy + 8), (cx + 10, cy - 7)], fill=(*col, 255), width=4, joint="curve")

def ic_cross(d, cx, cy, col=(255, 255, 255)):
    d.line([(cx - 8, cy - 8), (cx + 8, cy + 8)], fill=(*col, 255), width=4)
    d.line([(cx + 8, cy - 8), (cx - 8, cy + 8)], fill=(*col, 255), width=4)

def ic_pause(d, cx, cy, col=(255, 255, 255)):
    d.rounded_rectangle([cx - 8, cy - 10, cx - 2, cy + 10], radius=2, fill=(*col, 255))
    d.rounded_rectangle([cx + 2, cy - 10, cx + 8, cy + 10], radius=2, fill=(*col, 255))

def ic_sound(d, cx, cy, col=(255, 255, 255)):
    d.polygon([(cx - 11, cy - 5), (cx - 5, cy - 5), (cx + 2, cy - 11), (cx + 2, cy + 11), (cx - 5, cy + 5), (cx - 11, cy + 5)], fill=(*col, 255))
    d.arc([cx + 3, cy - 7, cx + 11, cy + 7], -60, 60, fill=(*col, 255), width=2)
    d.arc([cx + 6, cy - 11, cx + 16, cy + 11], -60, 60, fill=(*col, 255), width=2)

def ic_gear(d, cx, cy, col=(255, 255, 255)):
    for ang in range(0, 360, 45):
        rad = math.radians(ang)
        px = cx + int(math.cos(rad) * 11)
        py = cy + int(math.sin(rad) * 11)
        d.ellipse([px - 3, py - 3, px + 3, py + 3], fill=(*col, 255))
    d.ellipse([cx - 9, cy - 9, cx + 9, cy + 9], fill=(*col, 255))
    d.ellipse([cx - 4, cy - 4, cx + 4, cy + 4], fill=(*C["panel_bg_deep"], 255))

def ic_exit(d, cx, cy, col=(255, 255, 255)):
    d.line([(cx - 9, cy - 10), (cx - 9, cy + 10), (cx + 2, cy + 10)], fill=(*col, 255), width=3)
    d.line([(cx - 9, cy - 10), (cx + 2, cy - 10)], fill=(*col, 255), width=3)
    d.line([(cx - 2, cy), (cx + 11, cy)], fill=(*col, 255), width=3)
    d.polygon([(cx + 12, cy), (cx + 6, cy - 6), (cx + 6, cy + 6)], fill=(*col, 255))

def ic_sword(d, cx, cy, col=(255, 213, 74)):
    d.line([(cx - 9, cy + 9), (cx + 9, cy - 9)], fill=(*col, 255), width=4)
    d.line([(cx - 9, cy - 9), (cx + 9, cy + 9)], fill=(*col, 255), width=4)

def ic_shield(d, cx, cy, col=(63, 224, 255)):
    d.polygon([(cx, cy - 12), (cx + 10, cy - 7), (cx + 9, cy + 4), (cx, cy + 12), (cx - 9, cy + 4), (cx - 10, cy - 7)], fill=(*col, 255), outline=(255, 255, 255, 200))

def ic_info(d, cx, cy, col=(95, 168, 230)):
    d.ellipse([cx - 11, cy - 11, cx + 11, cy + 11], outline=(*col, 255), width=2)
    d.ellipse([cx - 2, cy - 7, cx + 2, cy - 3], fill=(*col, 255))
    d.rectangle([cx - 2, cy - 1, cx + 2, cy + 7], fill=(*col, 255))

def ic_hammer(d, cx, cy, col=(255, 213, 74)):
    d.line([(cx - 10, cy + 12), (cx + 6, cy - 4)], fill=(196, 132, 68, 255), width=6)
    d.rounded_rectangle([cx - 4, cy - 14, cx + 16, cy - 2], radius=4, fill=(*col, 255), outline=(120, 75, 15, 255), width=2)

def ic_scroll(d, cx, cy, col=(255, 232, 168)):
    d.rounded_rectangle([cx - 12, cy - 14, cx + 12, cy + 14], radius=4, fill=(*col, 255), outline=(145, 95, 32, 255), width=2)
    d.line([(cx - 7, cy - 6), (cx + 7, cy - 6)], fill=(120, 78, 30, 255), width=2)
    d.line([(cx - 7, cy), (cx + 7, cy)], fill=(120, 78, 30, 255), width=2)
    d.line([(cx - 7, cy + 6), (cx + 3, cy + 6)], fill=(120, 78, 30, 255), width=2)

def ic_trophy(d, cx, cy, col=(255, 213, 74)):
    d.polygon([(cx - 11, cy - 11), (cx + 11, cy - 11), (cx + 7, cy + 3), (cx - 7, cy + 3)], fill=(*col, 255))
    d.rectangle([cx - 3, cy + 3, cx + 3, cy + 9], fill=(*col, 255))
    d.rectangle([cx - 9, cy + 9, cx + 9, cy + 13], fill=(*col, 255))

def ic_back(d, cx, cy, col=(255, 255, 255)):
    d.polygon([(cx - 10, cy), (cx - 1, cy - 9), (cx - 1, cy + 9)], fill=(*col, 255))
    d.line([(cx - 2, cy), (cx + 10, cy)], fill=(*col, 255), width=4)


def draw_outlined_text(draw, pos, text, font, fill, outline_col=(11, 26, 54), stroke_w=3):
    draw.text(pos, text, font=font, fill=(*fill, 255), stroke_width=stroke_w, stroke_fill=(*outline_col, 255))


def fit_font(draw, text, family, max_w, max_h, start_size, min_size=11, weight=700):
    """Measure text before drawing and shrink font size until it fits inside (max_w, max_h)."""
    size = int(start_size)
    while size >= min_size:
        f = get_font(family, size, weight)
        bb = draw.textbbox((0, 0), text, font=f)
        if (bb[2] - bb[0]) <= max_w and (bb[3] - bb[1]) <= max_h:
            return f, bb
        size -= 1
    f = get_font(family, min_size, weight)
    return f, draw.textbbox((0, 0), text, font=f)


def draw_progress_bar(canvas, box, ratio, fill_col, label=None, label_pos="auto"):
    x0, y0, x1, y1 = [int(v) for v in box]
    w, h = x1 - x0, y1 - y0
    r = h // 2
    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=(*C["panel_bg_deep"], 255), outline=(*C["border_light"], 190), width=2)
    fw = max(h, int((w - 4) * max(0.0, min(1.0, ratio))))
    d.rounded_rectangle([x0 + 2, y0 + 2, x0 + 2 + fw, y1 - 2], radius=max(2, r - 2), fill=(*fill_col, 255))
    if label:
        mode = ("above" if h < 22 else "inside") if label_pos == "auto" else label_pos
        if mode == "above":
            f, bb = fit_font(d, label, "body", w, 20, 16, min_size=12, weight=600)
            tw, th = bb[2] - bb[0], bb[3] - bb[1]
            d.text((x1 - tw, y0 - th - 6 - bb[1]), label, font=f, fill=(*C["text_muted"], 255))
        else:
            f, bb = fit_font(d, label, "body", max(20, w - 24), max(10, h - 10), min(16, h - 8), min_size=11, weight=700)
            tw, th = bb[2] - bb[0], bb[3] - bb[1]
            tx = x0 + (w - tw) // 2
            ty = y0 + (h - th) // 2 - bb[1]
            d.text((tx, ty), label, font=f, fill=(255, 255, 255, 255), stroke_width=2, stroke_fill=(*C["panel_bg_deep"], 255))


def draw_code_block(canvas, box, lines, font_size=24):
    """Draw syntax-highlighted Python code block."""
    x0, y0, x1, y1 = [int(v) for v in box]
    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle([x0, y0, x1, y1], radius=14, fill=(*C["code_bg"], 250), outline=(*C["border_light"], 170), width=2)
    f = get_font("code", font_size, 500)
    lh = int(font_size * 1.5)
    cy = y0 + 18
    for idx, tokens in enumerate(lines):
        # line number
        ln = f"{idx + 1}"
        d.text((x0 + 16, cy), ln, font=f, fill=(*C["syn_comment"], 180))
        cx = x0 + 52
        for txt, col_key in tokens:
            d.text((cx, cy), txt, font=f, fill=(*C[col_key], 255))
            bb = d.textbbox((0, 0), txt, font=f)
            cx += bb[2] - bb[0]
        cy += lh


def draw_answer_option(canvas, box, letter, text, state="normal"):
    x0, y0, x1, y1 = [int(v) for v in box]
    h = y1 - y0
    d = ImageDraw.Draw(canvas)
    if state == "correct":
        bg, bd, lbg, ltxt = C["success_bg"], C["success_border"], C["success"], C["text"]
    elif state == "wrong":
        bg, bd, lbg, ltxt = C["error_bg"], C["error_border"], C["error"], C["text"]
    elif state == "selected":
        bg, bd, lbg, ltxt = (34, 68, 134), C["highlight"], C["primary"], C["on_primary"]
    else:
        bg, bd, lbg, ltxt = C["panel_inset"], C["border_light"], (42, 74, 133), C["text"]

    bw = 3 if state in ("selected", "correct", "wrong") else 2
    d.rounded_rectangle([x0, y0, x1, y1], radius=14, fill=(*bg, 245), outline=(*bd, 255), width=bw)

    # Letter box
    lb_s = h - 16
    lx0, ly0 = x0 + 10, y0 + 8
    d.rounded_rectangle([lx0, ly0, lx0 + lb_s, ly0 + lb_s], radius=10, fill=(*lbg, 255))
    fl = get_font("display", 26, 750)
    bl = d.textbbox((0, 0), letter, font=fl)
    d.text((lx0 + (lb_s - (bl[2] - bl[0])) // 2, ly0 + (lb_s - (bl[3] - bl[1])) // 2 - bl[1]), letter, font=fl, fill=(*ltxt, 255))

    # Answer text
    ft = get_font("body", 25, 600)
    bt = d.textbbox((0, 0), text, font=ft)
    d.text((lx0 + lb_s + 18, y0 + (h - (bt[3] - bt[1])) // 2 - bt[1]), text, font=ft, fill=(*C["text"], 255))

    # Right state icon + label (accessibility: never color alone!)
    if state == "correct":
        ic_check(d, x1 - 30, y0 + h // 2, C["success_border"])
        fs = get_font("body", 18, 700)
        bs = d.textbbox((0, 0), "Đúng", font=fs)
        d.text((x1 - 52 - (bs[2] - bs[0]), y0 + (h - (bs[3] - bs[1])) // 2 - bs[1]), "Đúng", font=fs, fill=(*C["success_border"], 255))
    elif state == "wrong":
        ic_cross(d, x1 - 30, y0 + h // 2, C["error_border"])
        fs = get_font("body", 18, 700)
        bs = d.textbbox((0, 0), "Chưa đúng", font=fs)
        d.text((x1 - 52 - (bs[2] - bs[0]), y0 + (h - (bs[3] - bs[1])) // 2 - bs[1]), "Chưa đúng", font=fs, fill=(*C["error_border"], 255))


def draw_unit_card(canvas, box, portrait, name, cost, bolt_icon, state="normal"):
    x0, y0, x1, y1 = [int(v) for v in box]
    if state == "selected":
        y0 -= 8
        y1 -= 8
    w, h = x1 - x0, y1 - y0
    d = ImageDraw.Draw(canvas)
    bg = (24, 52, 102) if state == "selected" else C["panel_inset"]
    bd = C["highlight"] if state == "selected" else (C["disabled_bg"] if state == "lack" else C["border_gold"])
    bw = 4 if state == "selected" else 2
    draw_shadow(canvas, (x0, y0, x1, y1), radius=16, offset=(0, 5), blur=8, alpha=90)
    d.rounded_rectangle([x0, y0, x1, y1], radius=16, fill=(*bg, 245), outline=(*bd, 255), width=bw)

    # Portrait area
    p_img = portrait.copy()
    if state == "lack":
        # Dim grayscale
        gray = p_img.convert("LA").convert("RGBA")
        p_img = Image.blend(p_img, gray, 0.75)
    p_img.thumbnail((w - 28, h - 76), Image.Resampling.LANCZOS)
    pw, ph = p_img.size
    canvas.alpha_composite(p_img, (x0 + (w - pw) // 2, y0 + 10 + (h - 76 - ph) // 2))

    # Name
    fn = get_font("display", 22, 750)
    bn = d.textbbox((0, 0), name, font=fn)
    d.text((x0 + (w - (bn[2] - bn[0])) // 2, y1 - 62), name, font=fn, fill=(*C["text"], 255))

    # Cost row
    cost_str = f"{cost} tiếp viện" if state != "lack" else f"Thiếu {cost} tiếp viện"
    fc = get_font("body", 17, 600)
    bc = d.textbbox((0, 0), cost_str, font=fc)
    cw = bc[2] - bc[0]
    col = C["error_border"] if state == "lack" else C["highlight"]
    bi = bolt_icon.resize((18, 22), Image.Resampling.LANCZOS)
    sx = x0 + (w - (cw + 24)) // 2
    canvas.alpha_composite(bi, (sx, y1 - 31))
    d.text((sx + 22, y1 - 31), cost_str, font=fc, fill=(*col, 255))


# --- Preload shared cutouts from T-141 approved art ---
print("Loading T-141 approved cutouts...")
IC_MATERIAL = extract_beige_cutout("docs/art/concepts/3d/PROP/ICON-ITEMS.webp", (0.04, 0.14, 0.50, 0.86), out_size=(34, 34))
IC_REINFORCE = extract_beige_cutout("docs/art/concepts/3d/PROP/ICON-ITEMS.webp", (0.55, 0.12, 0.90, 0.88), out_size=(30, 34))
PORT_ARCHER = extract_beige_cutout("docs/art/concepts/3d/CHR/CHR-ROBOT-ARCHER.webp", (0.34, 0.11, 0.63, 0.83), out_size=(140, 140), tol=44)
PORT_CANNON = extract_beige_cutout("docs/art/concepts/3d/CHR/CHR-ROBOT-CANNON.webp", (0.34, 0.11, 0.64, 0.83), out_size=(140, 140), tol=44)
PORT_FROST = extract_beige_cutout("docs/art/concepts/3d/CHR/CHR-ROBOT-FROST.webp", (0.33, 0.09, 0.63, 0.83), out_size=(140, 140), tol=44)
AVATAR_ROBOT = extract_beige_cutout("docs/art/concepts/3d/CHR/CHR-ROBOT-ARCHER.webp", (0.40, 0.11, 0.59, 0.43), out_size=(84, 84), tol=42)
BLD_WORKSHOP_L2 = extract_beige_cutout("docs/art/concepts/3d/BLD/BLD-WORKSHOP.webp", (0.34, 0.12, 0.62, 0.81), out_size=(280, 224), tol=46)
TROPHY_GOLD = extract_beige_cutout("docs/art/concepts/3d/PROP/PROP-BADGES.webp", (0.16, 0.08, 0.39, 0.55), out_size=(38, 38))
TROPHY_SILVER = extract_beige_cutout("docs/art/concepts/3d/PROP/PROP-BADGES.webp", (0.39, 0.08, 0.61, 0.55), out_size=(38, 38))
TROPHY_BRONZE = extract_beige_cutout("docs/art/concepts/3d/PROP/PROP-BADGES.webp", (0.61, 0.08, 0.84, 0.55), out_size=(38, 38))


# ==============================================================================
# 1. UI-KIT.webp (1920x1080)
# ==============================================================================
def render_ui_kit():
    canvas = make_gradient_rect(1920, 1080, (14, 30, 62), (7, 16, 36), alpha=255)
    d = ImageDraw.Draw(canvas)
    # Subtle grid dots
    for gx in range(32, 1920, 48):
        for gy in range(32, 1080, 48):
            d.ellipse([gx - 1, gy - 1, gx + 1, gy + 1], fill=(95, 168, 230, 35))

    # Top header banner
    draw_panel(canvas, (36, 24, 1884, 114), radius=20, alpha=245, gold_border=True)
    draw_outlined_text(d, (66, 40), "BỘ THÀNH PHẦN GIAO DIỆN (UI-KIT) — ĐẢO TRI THỨC", get_font("display", 38, 800), C["text_accent"], C["on_primary"], 3)
    d.text((66, 86), "Theo bộ đôi ứng viên UI-01 (Free Casual GUI) + UI-02 (Kenney UI Pack CC0) · Bảng màu navy–vàng–xanh (Q7-1 / UI_STYLE_GUIDE) · Khung tham chiếu 1920×1080", font=get_font("body", 17, 500), fill=(*C["text_muted"], 255))

    # --- Column 1 (Left): Palette + Typography + Buttons ---
    draw_panel(canvas, (36, 134, 620, 560), radius=20, alpha=240, gold_border=True, header_h=48)
    d.text((60, 148), "1. BẢNG MÀU & CHỮ TIẾNG VIỆT (OFL)", font=get_font("display", 23, 750), fill=(*C["text_accent"], 255))

    swatches = [
        ("Nền chính", "#13254A", C["panel_bg"]),
        ("Nền đậm", "#0B1A36", C["panel_bg_deep"]),
        ("Viền vàng", "#E8B84A", C["border_gold"]),
        ("Viền xanh", "#5FA8E6", C["border_light"]),
        ("Nút chính", "#FFC83D", C["primary"]),
        ("Nút phụ", "#2F7BD8", C["secondary"]),
        ("Đúng", "#2FA84F", C["success"]),
        ("Sai", "#E04848", C["error"]),
        ("Chọn", "#3FE0FF", C["highlight"]),
    ]
    sx0, sy0 = 60, 206
    for i, (lbl, hx, col) in enumerate(swatches):
        r, c = divmod(i, 3)
        x = sx0 + c * 176
        y = sy0 + r * 54
        d.rounded_rectangle([x, y, x + 38, y + 38], radius=8, fill=(*col, 255), outline=(255, 255, 255, 160), width=2)
        d.text((x + 48, y + 1), lbl, font=get_font("body", 16, 600), fill=(*C["text"], 255))
        d.text((x + 48, y + 20), hx, font=get_font("code", 14, 500), fill=(*C["text_muted"], 255))

    # Typography specimen
    ty = 380
    d.line([(60, ty - 8), (596, ty - 8)], fill=(*C["border_light"], 90), width=2)
    d.text((60, ty), "Baloo 2 Bold — Tiêu đề, nút, số HUD", font=get_font("display", 26, 750), fill=(*C["text"], 255))
    d.text((60, ty + 38), "Be Vietnam Pro — Đề bài, đáp án, giải thích rõ dấu.", font=get_font("body", 19, 500), fill=(*C["text"], 255))
    d.text((60, ty + 70), "JetBrains Mono — for i in range(1, 5): print(i)", font=get_font("code", 18, 500), fill=(*C["syn_op"], 255))
    d.rounded_rectangle([60, ty + 106, 596, ty + 158], radius=10, fill=(*C["panel_bg_deep"], 230), outline=(*C["border_light"], 120), width=1)
    d.text((74, ty + 114), "Kiểm dấu NFC: ẮẰẲẴẶ ẤẦẨẪẬ ỨỪỬỮỰ ỐỒỔỖỘ ƠỚỜỞỠỢ Đđ", font=get_font("body", 15, 600), fill=(*C["text_accent"], 255))
    d.text((74, ty + 136), "Đảo Tri Thức · Vật liệu · Tiếp viện · Nhiệm vụ · Xếp hạng", font=get_font("body", 15, 400), fill=(*C["text_muted"], 255))

    # Buttons panel (Bottom Left)
    draw_panel(canvas, (36, 580, 620, 1044), radius=20, alpha=240, gold_border=True, header_h=48)
    d.text((60, 594), "2. NÚT BẤM, TOAST & THANH TIẾN ĐỘ", font=get_font("display", 23, 750), fill=(*C["text_accent"], 255))

    draw_button(canvas, (60, 650, 330, 712), "TIẾP TỤC BỐ TRÍ", style="primary", font_size=24, icon_fn=ic_play)
    draw_button(canvas, (350, 650, 596, 712), "BẮT ĐẦU ĐỢT", style="secondary", font_size=24, icon_fn=ic_play)
    draw_button(canvas, (60, 728, 330, 784), "NÂNG CẤP", style="disabled", font_size=22, icon_fn=ic_lock)
    draw_button(canvas, (350, 728, 596, 784), "Đang gửi…", style="pending", font_size=22, icon_fn=ic_spinner)
    d.text((66, 790), "Cần thêm 40 vật liệu (lý do dưới nút khóa)", font=get_font("body", 14, 500), fill=(*C["text_muted"], 255))

    # Progress bars
    d.text((60, 822), "Thanh tiến độ cấp đảo / yêu cầu / máu căn cứ:", font=get_font("body", 16, 600), fill=(*C["text_muted"], 255))
    draw_progress_bar(canvas, (60, 850, 315, 878), 0.75, C["primary"], "Cấp 4 · 320/400", label_pos="inside")
    draw_progress_bar(canvas, (335, 850, 596, 878), 0.75, C["success"], "Đạt 6/8 yêu cầu", label_pos="inside")
    draw_progress_bar(canvas, (60, 888, 596, 916), 0.25, C["error"], "Căn cứ 25 / 100 (Nguy cấp)", label_pos="inside")

    # Toast & Pill
    draw_chip(canvas, (60, 934, 596, 980), "Đã xây Xưởng máy cấp 1! (-100 vật liệu)", icon_fn=lambda dr, x, y: ic_check(dr, x, y, C["success_border"]), bg_col=(*C["panel_bg_deep"], 250), border_col=(*C["success_border"], 230), font_size=18)
    draw_chip(canvas, (60, 992, 410, 1030), "TẠM DỪNG ĐỂ TRẢ LỜI", icon_fn=lambda dr, x, y: ic_pause(dr, x, y, C["highlight"]), bg_col=(*C["panel_bg_deep"], 250), border_col=(*C["highlight"], 230), font_size=17)

    # --- Column 2 (Middle): Chips, Unit Cards, Mission Card ---
    draw_panel(canvas, (644, 134, 1266, 400), radius=20, alpha=240, gold_border=True, header_h=48)
    d.text((668, 148), "3. CHIP TÀI NGUYÊN & BỘ ICON CHÍNH", font=get_font("display", 23, 750), fill=(*C["text_accent"], 255))

    draw_chip(canvas, (668, 206, 945, 256), "vật liệu", icon_img=IC_MATERIAL, accent_prefix="160", font_size=20)
    draw_chip(canvas, (965, 206, 1242, 256), "tiếp viện", icon_img=IC_REINFORCE, accent_prefix="6", font_size=20)
    draw_chip(canvas, (668, 270, 945, 320), "Căn cứ 80 / 100", icon_fn=ic_shield, font_size=20)
    draw_chip(canvas, (965, 270, 1242, 320), "Đợt 2 / 3", icon_fn=ic_sword, font_size=20)

    # Icon row
    ix = 696
    for fn in (ic_sound, ic_gear, ic_pause, ic_exit, ic_back, ic_hammer, ic_scroll, ic_trophy):
        draw_icon_btn(canvas, ix, 358, 48, fn)
        ix += 62
    canvas.alpha_composite(TROPHY_GOLD, (1166, 339))
    canvas.alpha_composite(TROPHY_SILVER, (1208, 339))

    # Unit Cards panel
    draw_panel(canvas, (644, 420, 1266, 728), radius=20, alpha=240, gold_border=True, header_h=48)
    d.text((668, 434), "4. THẺ QUÂN ROBOT (T-141 MINIFIGURE)", font=get_font("display", 23, 750), fill=(*C["text_accent"], 255))
    draw_unit_card(canvas, (668, 496, 848, 706), PORT_ARCHER, "Xạ thủ", 2, IC_REINFORCE, state="selected")
    draw_unit_card(canvas, (866, 496, 1046, 706), PORT_CANNON, "Pháo thủ", 3, IC_REINFORCE, state="normal")
    draw_unit_card(canvas, (1064, 496, 1244, 706), PORT_FROST, "Pháp sư băng", 3, IC_REINFORCE, state="lack")

    # Mission Card panel
    draw_panel(canvas, (644, 748, 1266, 1044), radius=20, alpha=240, gold_border=True, header_h=48)
    d.text((668, 762), "5. THẺ NHIỆM VỤ & BẢNG XẾP HẠNG", font=get_font("display", 23, 750), fill=(*C["text_accent"], 255))

    # Mission card inside
    d.rounded_rectangle([668, 816, 1242, 948], radius=14, fill=(*C["panel_inset"], 245), outline=(*C["border_gold"], 210), width=2)
    d.text((688, 828), "Vòng lặp for trong Python", font=get_font("display", 24, 750), fill=(*C["text"], 255))
    draw_chip(canvas, (1096, 826, 1226, 860), "Sẵn sàng", bg_col=(*C["success_bg"], 255), border_col=(*C["success_border"], 255), font_size=15)
    d.text((688, 864), "Đạt 6/8 yêu cầu · Hạn: 18/12 · 3 đợt quái", font=get_font("body", 17, 500), fill=(*C["text_muted"], 255))
    d.text((688, 898), "Thưởng học: +80 vật liệu   |   Thưởng trận: +40 vật liệu", font=get_font("body", 17, 600), fill=(*C["text_accent"], 255))

    # Rank row sample
    d.rounded_rectangle([668, 964, 1242, 1024], radius=12, fill=(*C["panel_row_me"], 255), outline=(*C["border_gold"], 240), width=2)
    canvas.alpha_composite(TROPHY_SILVER, (680, 975))
    d.text((726, 978), "Hạng 2 · Nguyễn Minh An", font=get_font("display", 21, 750), fill=(*C["text"], 255))
    d.ellipse([995, 988, 1007, 1000], fill=(*C["success_border"], 255))
    d.text((1014, 982), "Đang chơi", font=get_font("body", 16, 600), fill=(*C["success_border"], 255))
    d.text((1130, 978), "385 điểm", font=get_font("display", 21, 750), fill=(*C["text_accent"], 255))

    # --- Column 3 (Right): Answers A-D + Code Block + Feedback ---
    draw_panel(canvas, (1290, 134, 1884, 1044), radius=20, alpha=240, gold_border=True, header_h=48)
    d.text((1314, 148), "6. ĐÁP ÁN A–D, KHỐI CODE & PHẢN HỒI", font=get_font("display", 23, 750), fill=(*C["text_accent"], 255))

    d.text((1314, 206), "Khối code Python (JetBrains Mono + tô màu cú pháp):", font=get_font("body", 17, 600), fill=(*C["text_muted"], 255))
    code_lines = [
        [("def ", "syn_kw"), ("tinh_tong", "syn_func"), ("(n):", "syn_op")],
        [("    # Cộng các số từ 1 đến n", "syn_comment")],
        [("    ", "syn_text"), ("return ", "syn_kw"), ("sum", "syn_builtin"), ("(", "syn_op"), ("range", "syn_builtin"), ("(", "syn_op"), ("1", "syn_num"), (", n + ", "syn_op"), ("1", "syn_num"), ("))", "syn_op")],
        [("print", "syn_builtin"), ("(", "syn_op"), ('"Kết quả:"', "syn_str"), (", tinh_tong(", "syn_op"), ("3", "syn_num"), ("))", "syn_op")],
    ]
    draw_code_block(canvas, (1314, 238, 1860, 412), code_lines, font_size=21)

    d.text((1314, 434), "4 trạng thái đáp án (luôn có icon + chữ, không chỉ màu):", font=get_font("body", 17, 600), fill=(*C["text_muted"], 255))
    draw_answer_option(canvas, (1314, 466, 1860, 530), "A", "3  (Trạng thái thường)", state="normal")
    draw_answer_option(canvas, (1314, 544, 1860, 608), "B", "6  (Đang chọn — viền cyan)", state="selected")
    draw_answer_option(canvas, (1314, 622, 1860, 686), "C", "6  (Đáp án đúng)", state="correct")
    draw_answer_option(canvas, (1314, 700, 1860, 764), "D", "9  (Đáp án chưa đúng)", state="wrong")

    # Feedback boxes
    d.rounded_rectangle([1314, 788, 1860, 894], radius=14, fill=(*C["success_bg"], 245), outline=(*C["success_border"], 255), width=2)
    d.ellipse([1334, 818, 1378, 862], fill=(*C["success"], 255))
    ic_check(d, 1356, 840, C["text"])
    d.text((1394, 804), "Chính xác! +2 tiếp viện", font=get_font("display", 24, 750), fill=(*C["text"], 255))
    d.text((1394, 840), "Vòng lặp cộng 1 + 2 + 3 = 6.", font=get_font("body", 18, 500), fill=(224, 250, 230, 255))

    d.rounded_rectangle([1314, 912, 1860, 1018], radius=14, fill=(*C["error_bg"], 245), outline=(*C["error_border"], 255), width=2)
    d.ellipse([1334, 942, 1378, 986], fill=(*C["error"], 255))
    ic_cross(d, 1356, 964, C["text"])
    d.text((1394, 928), "Chưa đúng. Thử một câu tương tự nhé!", font=get_font("display", 22, 750), fill=(*C["text"], 255))
    d.text((1394, 964), "Hàm range(1, 4) sinh ra 1, 2, 3 (không gồm 4).", font=get_font("body", 18, 500), fill=(255, 224, 224, 255))

    out = OUT_DIR / "UI-KIT.webp"
    canvas.convert("RGB").save(out, "WEBP", quality=92)
    print("Saved:", out, out.stat().st_size, "bytes")


# ==============================================================================
# 2. SCR-ISLAND.webp (1920x1080)
# ==============================================================================
def render_scr_island():
    canvas = load_bg("docs/art/concepts/3d/KEY/KEY-ISLAND.webp", (1920, 1080))
    d = ImageDraw.Draw(canvas)

    # Highlight around Workshop on the island (approx x=760..1030, y=250..465 on 1920x1080)
    wx0, wy0, wx1, wy1 = 758, 252, 1034, 466
    # Glow ring
    glow = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.rounded_rectangle([wx0, wy0, wx1, wy1], radius=24, outline=(*C["highlight"], 230), width=6)
    glow = glow.filter(ImageFilter.GaussianBlur(6))
    canvas.alpha_composite(glow)
    d.rounded_rectangle([wx0, wy0, wx1, wy1], radius=24, outline=(*C["highlight"], 255), width=3)

    # World-space label above Workshop
    draw_panel(canvas, (780, 186, 1012, 238), radius=14, alpha=240, gold_border=False)
    d.text((800, 198), "Xưởng máy · Cấp 1", font=get_font("display", 22, 750), fill=(*C["text"], 255))
    # Upgrade up-arrow badge
    d.ellipse([994, 174, 1034, 214], fill=(*C["highlight"], 255), outline=(255, 255, 255, 255), width=2)
    ic_up_arrow(d, 1014, 194, C["panel_bg_deep"])

    # --- Top Left HUD: Avatar + Island Name + Level Bar + Back to Map ---
    draw_panel(canvas, (28, 24, 520, 126), radius=22, alpha=240, gold_border=True)
    # Circular avatar
    av_cx, av_cy, av_r = 84, 75, 42
    d.ellipse([av_cx - av_r - 4, av_cy - av_r - 4, av_cx + av_r + 4, av_cy + av_r + 4], fill=(*C["border_gold"], 255))
    d.ellipse([av_cx - av_r, av_cy - av_r, av_cx + av_r, av_cy + av_r], fill=(22, 56, 108, 255))
    av_mask = Image.new("L", (av_r * 2, av_r * 2), 0)
    ImageDraw.Draw(av_mask).ellipse([0, 0, av_r * 2, av_r * 2], fill=255)
    av_im = AVATAR_ROBOT.resize((av_r * 2, av_r * 2), Image.Resampling.LANCZOS)
    canvas.paste(av_im, (av_cx - av_r, av_cy - av_r), av_mask)

    d.text((142, 32), "Đảo của An", font=get_font("display", 29, 800), fill=(*C["text"], 255))
    d.text((142, 68), "Cấp 4", font=get_font("display", 19, 750), fill=(*C["text_accent"], 255))
    draw_progress_bar(canvas, (142, 95, 496, 111), 0.80, C["primary"], "320 / 400 điểm", label_pos="above")

    # Back button next to profile
    draw_button(canvas, (538, 44, 706, 104), "BẢN ĐỒ", style="secondary", font_size=22, icon_fn=ic_back, radius=16)

    # --- Top Right HUD: Material chip + Sound + Settings ---
    draw_chip(canvas, (1390, 36, 1696, 98), "vật liệu", icon_img=IC_MATERIAL, accent_prefix="160", font_size=24)
    draw_icon_btn(canvas, 1744, 67, 58, ic_sound)
    draw_icon_btn(canvas, 1816, 67, 58, ic_gear)

    # --- Right Panel: PNL-UPGRADE (Xưởng máy Cấp 1 -> Cấp 2) ---
    px0, py0, px1, py1 = 1368, 128, 1888, 922
    draw_panel(canvas, (px0, py0, px1, py1), radius=24, alpha=244, gold_border=True, header_h=64)
    d.text((px0 + 26, py0 + 18), "NÂNG CẤP CÔNG TRÌNH", font=get_font("display", 28, 800), fill=(*C["text_accent"], 255))
    draw_icon_btn(canvas, px1 - 38, py0 + 36, 42, ic_cross, bg=(*C["panel_bg_deep"], 240), border=(*C["border_gold"], 220))

    # Building preview card
    d.rounded_rectangle([px0 + 24, py0 + 84, px1 - 24, py0 + 340], radius=18, fill=(*C["panel_bg_deep"], 230), outline=(*C["border_light"], 160), width=2)
    bw, bh = BLD_WORKSHOP_L2.size
    canvas.alpha_composite(BLD_WORKSHOP_L2, (px0 + (px1 - px0 - bw) // 2, py0 + 96 + (232 - bh) // 2))

    # Name & Level transition
    fn = get_font("display", 34, 800)
    bn = d.textbbox((0, 0), "Xưởng máy", font=fn)
    d.text((px0 + (px1 - px0 - (bn[2] - bn[0])) // 2, py0 + 356), "Xưởng máy", font=fn, fill=(*C["text"], 255))

    draw_chip(canvas, (px0 + 62, py0 + 408, px0 + 206, py0 + 452), "Cấp 1", bg_col=(*C["panel_inset"], 255), border_col=(*C["border_light"], 200), font_size=21)
    d.text((px0 + 244, py0 + 412), "→", font=get_font("display", 30, 800), fill=(*C["success_border"], 255))
    draw_chip(canvas, (px0 + 298, py0 + 408, px1 - 62, py0 + 452), "Cấp 2", bg_col=(*C["success_bg"], 255), border_col=(*C["success_border"], 255), font_size=21)

    # Effect box
    d.rounded_rectangle([px0 + 24, py0 + 474, px1 - 24, py0 + 566], radius=16, fill=(*C["panel_inset"], 240), outline=(*C["border_light"], 160), width=2)
    d.text((px0 + 44, py0 + 488), "Tác dụng khi nâng cấp:", font=get_font("body", 17, 600), fill=(*C["text_muted"], 255))
    d.text((px0 + 44, py0 + 518), "+15% vật liệu thưởng từ nhiệm vụ", font=get_font("body", 21, 700), fill=(*C["success_border"], 255))

    # Cost box
    d.rounded_rectangle([px0 + 24, py0 + 584, px1 - 24, py0 + 692], radius=16, fill=(*C["panel_bg_deep"], 230), outline=(*C["border_light"], 140), width=2)
    d.text((px0 + 44, py0 + 598), "Chi phí nâng cấp:", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))
    canvas.alpha_composite(IC_MATERIAL, (px0 + 230, py0 + 594))
    d.text((px0 + 274, py0 + 594), "100 vật liệu", font=get_font("display", 26, 750), fill=(*C["text_accent"], 255))
    d.text((px0 + 44, py0 + 644), "Còn lại sau nâng cấp: 60 vật liệu", font=get_font("body", 19, 600), fill=(*C["text"], 255))

    # Primary CTA
    draw_button(canvas, (px0 + 24, py0 + 708, px1 - 24, py0 + 776), "NÂNG CẤP", style="primary", font_size=30, icon_fn=ic_up_arrow, radius=18)

    # --- Bottom Menu (EXACTLY 3 buttons for 0.1 — NO Boss / NO PvP per P-15!) ---
    menu_items = [
        ("Xây dựng", ic_hammer, True, None, None),
        ("Nhiệm vụ", ic_scroll, False, "3", None),
        ("Contest", ic_trophy, False, None, "Đang mở"),
    ]
    mx = 40
    my0, my1 = 924, 1052
    mw = 180
    for title, ic_fn, selected, badge_num, sub_tag in menu_items:
        box = (mx, my0, mx + mw, my1)
        draw_shadow(canvas, box, radius=20, offset=(0, 6), blur=10, alpha=110)
        bg_top = (42, 82, 148) if selected else (26, 51, 96)
        bg_bot = (22, 46, 88) if selected else (14, 29, 58)
        face = make_gradient_rect(mw, my1 - my0, bg_top, bg_bot, alpha=246, radius=20)
        canvas.alpha_composite(face, (mx, my0))
        bd_col = C["border_gold_hi"] if selected else C["border_gold"]
        d.rounded_rectangle(box, radius=20, outline=(*bd_col, 255), width=4 if selected else 3)
        ic_fn(d, mx + mw // 2, my0 + 46, C["text_accent"])
        ft = get_font("display", 25, 750)
        bt = d.textbbox((0, 0), title, font=ft)
        d.text((mx + (mw - (bt[2] - bt[0])) // 2, my0 + 76), title, font=ft, fill=(*C["text"], 255))
        if badge_num:
            d.ellipse([mx + mw - 30, my0 - 10, mx + mw + 8, my0 + 28], fill=(*C["error"], 255), outline=(255, 255, 255, 255), width=2)
            fb = get_font("display", 22, 800)
            bb = d.textbbox((0, 0), badge_num, font=fb)
            d.text((mx + mw - 11 - (bb[2] - bb[0]) // 2, my0 + 9 - (bb[3] - bb[1]) // 2 - bb[1]), badge_num, font=fb, fill=(255, 255, 255, 255))
        if sub_tag:
            draw_chip(canvas, (mx + 22, my0 - 16, mx + mw - 22, my0 + 16), sub_tag, bg_col=(*C["success_bg"], 255), border_col=(*C["success_border"], 255), font_size=14)
        mx += mw + 22

    out = OUT_DIR / "SCR-ISLAND.webp"
    canvas.convert("RGB").save(out, "WEBP", quality=92)
    print("Saved:", out, out.stat().st_size, "bytes")


# ==============================================================================
# 3. SCR-PVE.webp (1920x1080)
# ==============================================================================
def render_scr_pve():
    canvas = load_bg("docs/art/concepts/3d/KEY/KEY-BATTLE.webp", (1920, 1080))
    d = ImageDraw.Draw(canvas)

    # --- Top HUD Bar ---
    draw_panel(canvas, (0, 0, 1920, 86), radius=0, alpha=238, gold_border=False)
    d.line([(0, 85), (1920, 85)], fill=(*C["border_gold"], 210), width=3)

    draw_outlined_text(d, (26, 12), "ĐẢO TRI THỨC", get_font("display", 32, 800), C["text_accent"], C["on_primary"], 2)
    d.text((28, 52), "Bảo vệ bờ biển · Vòng lặp Python", font=get_font("body", 16, 600), fill=(*C["text_muted"], 255))

    draw_chip(canvas, (356, 16, 560, 70), "Đợt 2 / 3", icon_fn=ic_sword, font_size=22)
    draw_chip(canvas, (578, 16, 862, 70), "Căn cứ 80 / 100", icon_fn=ic_shield, font_size=22)
    draw_chip(canvas, (880, 16, 1146, 70), "vật liệu", icon_img=IC_MATERIAL, accent_prefix="120", font_size=22)
    draw_chip(canvas, (1164, 16, 1412, 70), "tiếp viện", icon_img=IC_REINFORCE, accent_prefix="6", font_size=22)

    # Mission HUD controls (btn-pause, btn-sound, btn-settings, btn-quit-mission)
    draw_icon_btn(canvas, 1664, 43, 52, ic_pause)
    draw_icon_btn(canvas, 1730, 43, 52, ic_sound)
    draw_icon_btn(canvas, 1796, 43, 52, ic_gear)
    draw_icon_btn(canvas, 1862, 43, 52, ic_exit, border=(*C["error_border"], 220))

    # --- Status Pill: TẠM DỪNG ĐỂ TRẢ LỜI ---
    draw_chip(canvas, (450, 108, 796, 162), "TẠM DỪNG ĐỂ TRẢ LỜI", icon_fn=lambda dr, x, y: ic_pause(dr, x, y, C["highlight"]), bg_col=(*C["panel_bg_deep"], 238), border_col=(*C["highlight"], 240), font_size=22)

    # --- Bottom Deploy Tray (panel-deploy) ---
    draw_panel(canvas, (26, 818, 1266, 1058), radius=22, alpha=240, gold_border=True)
    # Hint pill above tray
    draw_chip(canvas, (466, 784, 826, 826), "Chọn quân rồi chọn ô để bố trí.", icon_fn=ic_info, bg_col=(*C["panel_bg_deep"], 244), border_col=(*C["border_gold"], 220), font_size=18)

    d.text((52, 850), "ĐỘI QUÂN CỦA EM", font=get_font("display", 26, 800), fill=(*C["text"], 255))
    d.text((52, 888), "Tiếp viện chỉ dùng", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))
    d.text((52, 914), "trong lượt chơi này.", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))
    draw_button(canvas, (52, 964, 290, 1028), "BẮT ĐẦU ĐỢT", style="secondary", font_size=22, icon_fn=ic_play, radius=14)

    draw_unit_card(canvas, (320, 844, 594, 1038), PORT_ARCHER, "Xạ thủ", 2, IC_REINFORCE, state="selected")
    draw_unit_card(canvas, (618, 844, 892, 1038), PORT_CANNON, "Pháo thủ", 3, IC_REINFORCE, state="normal")
    draw_unit_card(canvas, (916, 844, 1190, 1038), PORT_FROST, "Pháp sư băng", 3, IC_REINFORCE, state="normal")

    # --- Right Panel: CÂU HỎI KIẾN THỨC ---
    px0, py0, px1, py1 = 1296, 106, 1894, 1058
    draw_panel(canvas, (px0, py0, px1, py1), radius=24, alpha=245, gold_border=True, header_h=64)
    d.text((px0 + 28, py0 + 17), "CÂU HỎI KIẾN THỨC", font=get_font("display", 30, 800), fill=(*C["text_accent"], 255))

    # Meta chips
    draw_chip(canvas, (px0 + 24, py0 + 82, px0 + 306, py0 + 120), "Python cơ bản • Câu 3/8", bg_col=(*C["panel_inset"], 255), border_col=(*C["border_light"], 190), font_size=16)
    draw_chip(canvas, (px0 + 318, py0 + 82, px1 - 24, py0 + 120), "Đã đạt 3/8 yêu cầu", bg_col=(*C["success_bg"], 240), border_col=(*C["success_border"], 220), font_size=16)

    # Question prompt
    d.text((px0 + 26, py0 + 136), "Đoạn lệnh sau in ra kết quả nào?", font=get_font("body", 24, 700), fill=(*C["text"], 255))

    # Python code block
    code_lines = [
        [("tong ", "syn_text"), ("= ", "syn_op"), ("0", "syn_num")],
        [("for ", "syn_kw"), ("i ", "syn_text"), ("in ", "syn_kw"), ("range", "syn_builtin"), ("(", "syn_op"), ("1", "syn_num"), (", ", "syn_op"), ("4", "syn_num"), ("):", "syn_op")],
        [("    tong ", "syn_text"), ("= ", "syn_op"), ("tong ", "syn_text"), ("+ ", "syn_op"), ("i", "syn_text")],
        [("print", "syn_builtin"), ("(", "syn_op"), ("tong", "syn_text"), (")", "syn_op")],
    ]
    draw_code_block(canvas, (px0 + 24, py0 + 178, px1 - 24, py0 + 356), code_lines, font_size=24)

    # 4 Answer Options A-D
    draw_answer_option(canvas, (px0 + 24, py0 + 374, px1 - 24, py0 + 436), "A", "3", state="normal")
    draw_answer_option(canvas, (px0 + 24, py0 + 448, px1 - 24, py0 + 510), "B", "6", state="correct")
    draw_answer_option(canvas, (px0 + 24, py0 + 522, px1 - 24, py0 + 584), "C", "10", state="normal")
    draw_answer_option(canvas, (px0 + 24, py0 + 596, px1 - 24, py0 + 658), "D", "12", state="normal")

    # Feedback box (green, server-confirmed)
    d.rounded_rectangle([px0 + 24, py0 + 676, px1 - 24, py0 + 788], radius=16, fill=(*C["success_bg"], 248), outline=(*C["success_border"], 255), width=2)
    d.ellipse([px0 + 42, py0 + 708, px0 + 88, py0 + 754], fill=(*C["success"], 255))
    ic_check(d, px0 + 65, py0 + 731, C["text"])
    d.text((px0 + 104, py0 + 690), "Chính xác! +2 tiếp viện", font=get_font("display", 26, 750), fill=(*C["text"], 255))
    d.text((px0 + 104, py0 + 728), "range(1, 4) sinh ra 1, 2, 3 nên tổng là 1 + 2 + 3 = 6.", font=get_font("body", 18, 500), fill=(224, 250, 232, 255))

    # Info line
    ic_info(d, px0 + 40, py0 + 820, C["info"])
    d.text((px0 + 62, py0 + 808), "Dùng tiếp viện để đặt hoặc nâng cấp quân.", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))

    # Primary CTA
    draw_button(canvas, (px0 + 24, py0 + 852, px1 - 24, py0 + 926), "TIẾP TỤC BỐ TRÍ", style="primary", font_size=30, icon_fn=ic_play, radius=18)

    out = OUT_DIR / "SCR-PVE.webp"
    canvas.convert("RGB").save(out, "WEBP", quality=92)
    print("Saved:", out, out.stat().st_size, "bytes")


# ==============================================================================
# 4. SCR-REGION.webp (1920x1080)
# ==============================================================================
def draw_island_tag(canvas, cx, cy, student, island, rank, online=False, is_me=False):
    w = 278 if is_me else 246
    h = 74 if is_me else 66
    x0, y0, x1, y1 = cx - w // 2, cy - h // 2, cx + w // 2, cy + h // 2
    d = ImageDraw.Draw(canvas)
    draw_shadow(canvas, (x0, y0, x1, y1), radius=14, offset=(0, 5), blur=8, alpha=110)
    bg = (22, 52, 108, 244) if is_me else (*C["panel_bg_deep"], 232)
    bd = C["border_gold_hi"] if is_me else C["border_light"]
    bw = 3 if is_me else 2
    d.rounded_rectangle([x0, y0, x1, y1], radius=14, fill=bg, outline=(*bd, 255), width=bw)

    # Rank pill
    d.rounded_rectangle([x0 + 10, y0 + 10, x0 + 54, y0 + 38], radius=8, fill=(*(C["primary"] if is_me else C["panel_inset"]), 255))
    fr = get_font("display", 18, 800)
    br = d.textbbox((0, 0), f"#{rank}", font=fr)
    d.text((x0 + 32 - (br[2] - br[0]) // 2, y0 + 24 - (br[3] - br[1]) // 2 - br[1]), f"#{rank}", font=fr, fill=(*(C["on_primary"] if is_me else C["text_accent"]), 255))

    # Student name
    d.text((x0 + 64, y0 + 8), student, font=get_font("display", 20 if is_me else 18, 750), fill=(*C["text"], 255))
    # Island name + online dot
    d.text((x0 + 12, y0 + 42), island, font=get_font("body", 15, 500), fill=(*C["text_muted"], 255))
    if online:
        d.ellipse([x1 - 92, y0 + 47, x1 - 82, y0 + 57], fill=(*C["success_border"], 255))
        d.text((x1 - 78, y0 + 42), "Đang chơi", font=get_font("body", 14, 600), fill=(*C["success_border"], 255))


def render_scr_region():
    canvas = load_bg("docs/art/concepts/brief/Q3-3-ban-do-16-dao.webp", (1920, 1080))
    d = ImageDraw.Draw(canvas)

    # --- Top Left HUD: Region Title ---
    draw_panel(canvas, (24, 22, 488, 96), radius=20, alpha=240, gold_border=True)
    draw_outlined_text(d, (44, 30), "ĐẢO TRI THỨC", get_font("display", 29, 800), C["text_accent"], C["on_primary"], 2)
    d.text((246, 44), "Vùng biển lớp 7A1 · 16 đảo", font=get_font("body", 16, 600), fill=(*C["text"], 255))

    # --- Top Center: Contest Open Banner (panel-contest-banner) ---
    draw_panel(canvas, (506, 18, 1364, 100), radius=20, alpha=244, gold_border=True)
    canvas.alpha_composite(TROPHY_GOLD, (526, 40))
    d.text((574, 28), "CONTEST ĐANG MỞ: Đấu trường Vòng lặp Python", font=get_font("display", 22, 800), fill=(*C["text_accent"], 255))
    d.text((574, 60), "Còn lại 14:32 (đồng hồ máy chủ) · 1 lượt tính điểm", font=get_font("body", 16, 600), fill=(*C["text"], 255))
    draw_button(canvas, (1146, 30, 1344, 88), "VÀO CONTEST", style="primary", font_size=21, radius=14)

    # --- Top Right HUD: Material + Sound + Settings ---
    draw_chip(canvas, (1410, 28, 1700, 88), "vật liệu", icon_img=IC_MATERIAL, accent_prefix="160", font_size=23)
    draw_icon_btn(canvas, 1748, 58, 56, ic_sound)
    draw_icon_btn(canvas, 1820, 58, 56, ic_gear)

    # --- World-space Island Name Tags on Map (matching Q3-3 island positions) ---
    draw_island_tag(canvas, 956, 868, "Nguyễn Minh An (Em)", "Đảo của An", 2, online=True, is_me=True)
    draw_island_tag(canvas, 960, 290, "Trần Gia Huy", "Đảo Rồng", 1, online=True, is_me=False)
    draw_island_tag(canvas, 486, 316, "Lê Thảo Vy", "Đảo Sao Biển", 3, online=True, is_me=False)
    draw_island_tag(canvas, 344, 622, "Phạm Đức Anh", "Đảo Gạch Vàng", 4, online=False, is_me=False)
    draw_island_tag(canvas, 464, 836, "Vũ Ngọc Linh", "Đảo San Hô", 5, online=False, is_me=False)

    # --- Right Panel: Leaderboard / Activity Tabs ---
    px0, py0, px1, py1 = 1364, 118, 1894, 1054
    draw_panel(canvas, (px0, py0, px1, py1), radius=24, alpha=244, gold_border=True, header_h=64)
    d.text((px0 + 26, py0 + 16), "KHU VỰC LỚP 7A1", font=get_font("display", 28, 800), fill=(*C["text_accent"], 255))
    d.text((px1 - 196, py0 + 28), "Cập nhật 3 giây trước", font=get_font("body", 14, 500), fill=(*C["text_muted"], 255))

    # Tabs (tab-leaderboard active | tab-activity inactive)
    draw_button(canvas, (px0 + 22, py0 + 82, px0 + 258, py0 + 132), "Bảng xếp hạng", style="secondary", font_size=21, radius=12)
    draw_button(canvas, (px0 + 270, py0 + 82, px1 - 22, py0 + 132), "Hoạt động", style="ghost", font_size=21, radius=12)

    # Leaderboard rows
    rows = [
        (1, "Trần Gia Huy", "Đảo Rồng", True, 420, False, TROPHY_GOLD),
        (2, "Nguyễn Minh An", "Đảo của An", True, 385, True, TROPHY_SILVER),
        (3, "Lê Thảo Vy", "Đảo Sao Biển", True, 350, False, TROPHY_BRONZE),
        (4, "Phạm Đức Anh", "Đảo Gạch Vàng", False, 310, False, None),
        (5, "Vũ Ngọc Linh", "Đảo San Hô", False, 295, False, None),
        (6, "Đỗ Hoàng Nam", "Đảo Hải Đăng", False, 270, False, None),
    ]
    ry = py0 + 152
    for rank, name, isl, online, pts, is_me, trophy in rows:
        rh = 84
        bg = C["panel_row_me"] if is_me else C["panel_inset"]
        bd = C["border_gold"] if is_me else C["border_light"]
        d.rounded_rectangle([px0 + 22, ry, px1 - 22, ry + rh], radius=14, fill=(*bg, 245), outline=(*bd, 230 if is_me else 130), width=3 if is_me else 1)

        if trophy is not None:
            canvas.alpha_composite(trophy, (px0 + 34, ry + 12))
            d.text((px0 + 30, ry + 54), f"Hạng {rank}", font=get_font("body", 13, 700), fill=(*C["text_accent"], 255))
        else:
            d.text((px0 + 40, ry + 26), f"#{rank}", font=get_font("display", 24, 750), fill=(*C["text_muted"], 255))

        d.text((px0 + 94, ry + 12), name + (" (Em)" if is_me else ""), font=get_font("display", 22, 750), fill=(*C["text"], 255))
        d.text((px0 + 94, ry + 46), isl, font=get_font("body", 16, 500), fill=(*C["text_muted"], 255))
        if online:
            d.ellipse([px0 + 244, ry + 52, px0 + 254, ry + 62], fill=(*C["success_border"], 255))
            d.text((px0 + 260, ry + 46), "Đang chơi", font=get_font("body", 15, 600), fill=(*C["success_border"], 255))

        # Score right-aligned
        s_txt = f"{pts}"
        fs = get_font("display", 26, 800)
        bs = d.textbbox((0, 0), s_txt, font=fs)
        d.text((px1 - 40 - (bs[2] - bs[0]), ry + 14), s_txt, font=fs, fill=(*C["text_accent"], 255))
        d.text((px1 - 80, ry + 48), "điểm", font=get_font("body", 14, 500), fill=(*C["text_muted"], 255))
        ry += rh + 12

    # Recent activity ticker box at bottom of panel
    d.rounded_rectangle([px0 + 22, ry + 8, px1 - 22, ry + 96], radius=14, fill=(*C["panel_bg_deep"], 235), outline=(*C["border_light"], 140), width=1)
    d.text((px0 + 38, ry + 18), "Hoạt động mới nhất:", font=get_font("body", 15, 700), fill=(*C["info"], 255))
    d.text((px0 + 38, ry + 44), "• Trần Gia Huy vừa nâng Nhà chính lên Cấp 4", font=get_font("body", 16, 500), fill=(*C["text"], 255))
    d.text((px0 + 38, ry + 68), "• Lê Thảo Vy vừa hoàn thành Vòng lặp for (8/8)", font=get_font("body", 16, 500), fill=(*C["text_muted"], 255))

    # Primary CTA to enter own island
    draw_button(canvas, (px0 + 22, py1 - 86, px1 - 22, py1 - 18), "VÀO ĐẢO CỦA EM", style="primary", font_size=28, icon_fn=ic_play, radius=16)

    out = OUT_DIR / "SCR-REGION.webp"
    canvas.convert("RGB").save(out, "WEBP", quality=92)
    print("Saved:", out, out.stat().st_size, "bytes")


if __name__ == "__main__":
    render_ui_kit()
    render_scr_island()
    render_scr_pve()
    render_scr_region()
    print("ALL 4 LO 1 MOCKUPS RENDERED SUCCESSFULLY.")
