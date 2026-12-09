# -*- coding: utf-8 -*-
"""
T-142 Lô 3 — Render 9 ảnh mockup Web Giáo viên 1440x900 (WebP) cho Đảo Tri Thức (0.1):
  1. docs/art/concepts/ui/WEB-LOGIN.webp
  2. docs/art/concepts/ui/WEB-HOME.webp
  3. docs/art/concepts/ui/WEB-CLASSES.webp
  4. docs/art/concepts/ui/WEB-CLASS-STUDENTS.webp
  5. docs/art/concepts/ui/WEB-SETS.webp
  6. docs/art/concepts/ui/WEB-IMPORT.webp
  7. docs/art/concepts/ui/WEB-ASSIGN.webp
  8. docs/art/concepts/ui/WEB-CONTEST.webp
  9. docs/art/concepts/ui/WEB-REPORTS.webp

Phong cách: block dashboard shadcn/ui + Tailwind CSS theme sáng theo CONCEPT_BRIEF §8,
UI_STYLE_GUIDE §8, Q8-1 & Q8-2. Chỉ phạm vi bản 0.1 (P-17): không timeline lộ trình,
không sửa ngân hàng câu hỏi hay duyệt đề trên web.
Font: Be Vietnam Pro + JetBrains Mono (đọc qua biến môi trường DTT_FONT_DIR).
Dữ liệu học sinh: 100% tên giả.
"""

import math
import os
import unicodedata
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[3]
OUT_DIR = ROOT / "docs" / "art" / "concepts" / "ui"
OUT_DIR.mkdir(parents=True, exist_ok=True)

W, H = 1440, 900
SIDEBAR_W = 240

FONT_DIRS = [
    *([Path(os.environ["DTT_FONT_DIR"])] if os.environ.get("DTT_FONT_DIR") else []),
    ROOT / "unity" / "Assets" / "_Project" / "UI" / "Fonts",
    Path(r"C:\Windows\Fonts"),
]

# --- Color tokens (UI_STYLE_GUIDE §8 — shadcn/ui light theme) ---
C = {
    "bg": (246, 247, 251),           # #F6F7FB
    "card": (255, 255, 255),         # #FFFFFF
    "fg": (30, 34, 64),              # #1E2240
    "muted_fg": (107, 113, 148),     # #6B7194
    "muted_bg": (241, 243, 249),     # #F1F3F9
    "row_hover": (248, 249, 253),    # #F8F9FD
    "border": (229, 231, 239),       # #E5E7EF
    "border_strong": (205, 210, 226),
    "primary": (91, 75, 232),        # #5B4BE8
    "primary_dark": (72, 57, 206),
    "primary_fg": (255, 255, 255),
    "accent": (236, 235, 255),       # #ECEBFF
    "accent_fg": (63, 49, 201),      # #3F31C9
    "ring": (124, 109, 242),         # #7C6DF2
    "success": (22, 163, 74),        # #16A34A
    "success_bg": (231, 247, 238),   # #E7F7EE
    "warning": (217, 119, 6),        # #D97706
    "warning_bg": (254, 243, 226),   # #FEF3E2
    "destructive": (220, 38, 38),    # #DC2626
    "destructive_bg": (253, 236, 236),  # #FDECEC
    "info": (37, 99, 235),           # #2563EB
    "info_bg": (232, 240, 254),      # #E8F0FE
    "stat_1": (238, 240, 255),       # #EEF0FF
    "stat_2": (232, 242, 255),       # #E8F2FF
    "stat_3": (255, 246, 224),       # #FFF6E0
    "stat_4": (231, 247, 238),       # #E7F7EE
    "stat_4_warn": (253, 236, 236),
    "disabled_bg": (226, 229, 239),
    "disabled_fg": (146, 152, 180),
    "gold": (217, 155, 16),
    "silver": (110, 122, 142),
    "bronze": (176, 102, 52),
}

_FONT_CACHE = {}


def nfc(text: str) -> str:
    return unicodedata.normalize("NFC", str(text))


def find_font(filename: str, fallback: str = "segoeui.ttf") -> str:
    for d in FONT_DIRS:
        p = d / filename
        if p.exists():
            return str(p)
    return str(Path(r"C:\Windows\Fonts") / fallback)


def get_font(family: str, size: int, weight: int = 400):
    key = (family, size, weight)
    if key in _FONT_CACHE:
        return _FONT_CACHE[key]
    if family == "mono":
        f = ImageFont.truetype(find_font("JetBrainsMono-Regular.ttf", "consola.ttf"), size)
        try:
            f.set_variation_by_axes([weight])
        except Exception:
            pass
    else:
        if weight >= 700:
            f = ImageFont.truetype(find_font("BeVietnamPro-Bold.ttf", "segoeuib.ttf"), size)
        elif weight >= 600:
            f = ImageFont.truetype(find_font("BeVietnamPro-SemiBold.ttf", "seguisb.ttf"), size)
        else:
            f = ImageFont.truetype(find_font("BeVietnamPro-Regular.ttf", "segoeui.ttf"), size)
    _FONT_CACHE[key] = f
    return f


def text_size(draw: ImageDraw.ImageDraw, text: str, font) -> tuple[int, int]:
    t = nfc(text)
    box = draw.textbbox((0, 0), t, font=font)
    return box[2] - box[0], box[3] - box[1]


def fit_font(draw, text: str, family: str, max_size: int, weight: int, max_w: int, min_size: int = 10):
    t = nfc(text)
    for s in range(max_size, min_size - 1, -1):
        f = get_font(family, s, weight)
        w, _ = text_size(draw, t, f)
        if w <= max_w:
            return f
    return get_font(family, min_size, weight)


def draw_text(draw, xy, text: str, font, fill, anchor="lt"):
    draw.text(xy, nfc(text), font=font, fill=fill, anchor=anchor)


def draw_text_fit(draw, x, y, max_w, text: str, family="sans", size=14, weight=400, fill=None, anchor="lm"):
    fill = fill or C["fg"]
    f = fit_font(draw, text, family, size, weight, max_w)
    draw_text(draw, (x, y), text, f, fill, anchor=anchor)


# --- Primitive UI Components (shadcn/ui light theme) ---
def new_canvas():
    im = Image.new("RGBA", (W, H), C["bg"] + (255,))
    return im, ImageDraw.Draw(im)


def draw_card(im, draw, box, fill=None, outline=None, radius=12, shadow=True, border_w=1):
    x1, y1, x2, y2 = box
    fill = fill or C["card"]
    outline = outline or C["border"]
    if shadow:
        sh = Image.new("RGBA", im.size, (0, 0, 0, 0))
        sd = ImageDraw.Draw(sh)
        sd.rounded_rectangle((x1, y1 + 2, x2, y2 + 3), radius=radius, fill=(24, 32, 68, 14))
        im.alpha_composite(sh)
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=border_w)


def draw_icon(draw, name: str, cx: int, cy: int, size: int = 16, color=None, lw: int = 2):
    """Draw crisp geometric Lucide-style icons without relying on Unicode emoji/symbol glyphs."""
    color = color or C["muted_fg"]
    r = size // 2
    if name == "home":
        draw.polygon([(cx, cy - r), (cx + r, cy - 1), (cx - r, cy - 1)], outline=color, width=lw)
        draw.rectangle((cx - r + 3, cy - 1, cx + r - 3, cy + r), outline=color, width=lw)
    elif name == "users":
        draw.ellipse((cx - r + 1, cy - r + 1, cx - r + 8, cy - r + 8), outline=color, width=lw)
        draw.arc((cx - r - 1, cy + 1, cx + 2, cy + r + 5), 180, 360, fill=color, width=lw)
        draw.ellipse((cx + 1, cy - r + 2, cx + 7, cy - r + 8), outline=color, width=lw)
        draw.arc((cx, cy + 2, cx + r + 1, cy + r + 5), 180, 360, fill=color, width=lw)
    elif name == "book":
        draw.rounded_rectangle((cx - r + 1, cy - r + 1, cx + r - 1, cy + r - 1), radius=2, outline=color, width=lw)
        draw.line((cx, cy - r + 2, cx, cy + r - 2), fill=color, width=lw)
    elif name == "send":
        draw.polygon([(cx - r + 1, cy - r + 2), (cx + r, cy), (cx - r + 1, cy + r - 2), (cx - r + 4, cy)], outline=color, width=lw)
    elif name == "trophy":
        draw.rectangle((cx - r + 3, cy - r + 1, cx + r - 3, cy + 1), outline=color, width=lw)
        draw.line((cx, cy + 1, cx, cy + r - 2), fill=color, width=lw)
        draw.line((cx - 4, cy + r - 1, cx + 4, cy + r - 1), fill=color, width=lw)
        draw.arc((cx - r, cy - r + 2, cx - r + 5, cy), 90, 270, fill=color, width=lw)
        draw.arc((cx + r - 5, cy - r + 2, cx + r, cy), 270, 90, fill=color, width=lw)
    elif name == "chart":
        draw.line((cx - r + 1, cy + r - 1, cx + r - 1, cy + r - 1), fill=color, width=lw)
        draw.rectangle((cx - r + 2, cy, cx - r + 5, cy + r - 1), fill=color)
        draw.rectangle((cx - 2, cy - r + 3, cx + 2, cy + r - 1), fill=color)
        draw.rectangle((cx + r - 5, cy - 3, cx + r - 2, cy + r - 1), fill=color)
    elif name == "plus":
        draw.line((cx - r + 3, cy, cx + r - 3, cy), fill=color, width=lw)
        draw.line((cx, cy - r + 3, cx, cy + r - 3), fill=color, width=lw)
    elif name == "search":
        draw.ellipse((cx - r + 1, cy - r + 1, cx + 3, cy + 3), outline=color, width=lw)
        draw.line((cx + 2, cy + 2, cx + r - 1, cy + r - 1), fill=color, width=lw)
    elif name == "upload":
        draw.line((cx, cy + 3, cx, cy - r + 2), fill=color, width=lw)
        draw.line((cx - 4, cy - r + 6, cx, cy - r + 2, cx + 4, cy - r + 6), fill=color, width=lw)
        draw.line((cx - r + 2, cy + r - 2, cx + r - 2, cy + r - 2), fill=color, width=lw)
    elif name == "download":
        draw.line((cx, cy - r + 2, cx, cy + 3), fill=color, width=lw)
        draw.line((cx - 4, cy - 1, cx, cy + 3, cx + 4, cy - 1), fill=color, width=lw)
        draw.line((cx - r + 2, cy + r - 2, cx + r - 2, cy + r - 2), fill=color, width=lw)
    elif name == "printer":
        draw.rectangle((cx - r + 2, cy - 2, cx + r - 2, cy + 4), outline=color, width=lw)
        draw.rectangle((cx - r + 4, cy - r + 1, cx + r - 4, cy - 2), outline=color, width=lw)
        draw.rectangle((cx - r + 4, cy + 2, cx + r - 4, cy + r - 1), fill=C["card"], outline=color, width=lw)
    elif name == "check":
        draw.line((cx - r + 2, cy, cx - 1, cy + r - 3, cx + r - 2, cy - r + 3), fill=color, width=lw)
    elif name == "check_circle":
        draw.ellipse((cx - r + 1, cy - r + 1, cx + r - 1, cy + r - 1), outline=color, width=lw)
        draw.line((cx - 4, cy, cx - 1, cy + 3, cx + 4, cy - 3), fill=color, width=lw)
    elif name == "x":
        draw.line((cx - r + 3, cy - r + 3, cx + r - 3, cy + r - 3), fill=color, width=lw)
        draw.line((cx + r - 3, cy - r + 3, cx - r + 3, cy + r - 3), fill=color, width=lw)
    elif name == "x_circle":
        draw.ellipse((cx - r + 1, cy - r + 1, cx + r - 1, cy + r - 1), outline=color, width=lw)
        draw.line((cx - 3, cy - 3, cx + 3, cy + 3), fill=color, width=lw)
        draw.line((cx + 3, cy - 3, cx - 3, cy + 3), fill=color, width=lw)
    elif name == "refresh":
        draw.arc((cx - r + 2, cy - r + 2, cx + r - 2, cy + r - 2), 35, 315, fill=color, width=lw)
        draw.polygon([(cx + r - 2, cy - 4), (cx + r - 2, cy + 1), (cx + r - 6, cy - 1)], fill=color)
    elif name == "alert":
        draw.ellipse((cx - r + 1, cy - r + 1, cx + r - 1, cy + r - 1), outline=color, width=lw)
        draw.line((cx, cy - 4, cx, cy + 1), fill=color, width=lw)
        draw.ellipse((cx - 1, cy + 3, cx + 1, cy + 5), fill=color)
    elif name == "clock":
        draw.ellipse((cx - r + 1, cy - r + 1, cx + r - 1, cy + r - 1), outline=color, width=lw)
        draw.line((cx, cy - 4, cx, cy, cx + 3, cy + 2), fill=color, width=lw)
    elif name == "lock":
        draw.rounded_rectangle((cx - 5, cy - 1, cx + 5, cy + r - 1), radius=2, outline=color, width=lw)
        draw.arc((cx - 3, cy - r + 1, cx + 3, cy + 1), 180, 360, fill=color, width=lw)
    elif name == "key":
        draw.ellipse((cx - r + 1, cy - 3, cx - 1, cy + 3), outline=color, width=lw)
        draw.line((cx - 1, cy, cx + r - 1, cy), fill=color, width=lw)
        draw.line((cx + r - 3, cy, cx + r - 3, cy + 3), fill=color, width=lw)
    elif name == "file":
        draw.rounded_rectangle((cx - r + 2, cy - r + 1, cx + r - 2, cy + r - 1), radius=2, outline=color, width=lw)
        draw.line((cx - 3, cy - 2, cx + 3, cy - 2), fill=color, width=1)
        draw.line((cx - 3, cy + 2, cx + 3, cy + 2), fill=color, width=1)
    elif name == "dot":
        draw.ellipse((cx - 4, cy - 4, cx + 4, cy + 4), fill=color)
    elif name == "dash":
        draw.line((cx - 4, cy, cx + 4, cy), fill=color, width=lw)
    elif name == "chevron_right":
        draw.line((cx - 2, cy - 4, cx + 2, cy, cx - 2, cy + 4), fill=color, width=lw)
    elif name == "chevron_down":
        draw.line((cx - 4, cy - 2, cx, cy + 2, cx + 4, cy - 2), fill=color, width=lw)
    elif name == "calendar":
        draw.rounded_rectangle((cx - r + 1, cy - r + 3, cx + r - 1, cy + r - 1), radius=2, outline=color, width=lw)
        draw.line((cx - r + 1, cy - 1, cx + r - 1, cy - 1), fill=color, width=1)
    elif name == "logout":
        draw.line((cx - r + 2, cy - r + 2, cx - r + 2, cy + r - 2), fill=color, width=lw)
        draw.line((cx - 1, cy, cx + r - 1, cy), fill=color, width=lw)
        draw.line((cx + r - 4, cy - 3, cx + r - 1, cy, cx + r - 4, cy + 3), fill=color, width=lw)
    elif name == "island":
        # Stylized mini island + book logo mark for sidebar
        draw.arc((cx - r + 1, cy, cx + r - 1, cy + r + 2), 180, 360, fill=color, width=lw)
        draw.line((cx - r + 2, cy + r - 2, cx + r - 2, cy + r - 2), fill=color, width=lw)
        draw.line((cx, cy - r + 3, cx, cy + 1), fill=color, width=lw)
        draw.polygon([(cx, cy - r + 3), (cx + 6, cy - r + 5), (cx, cy - 1)], fill=color)


def draw_button(draw, box, label: str, variant="primary", icon=None, font_size=14, radius=8):
    x1, y1, x2, y2 = box
    cy = (y1 + y2) // 2
    if variant == "primary":
        bg, fg, border = C["primary"], C["primary_fg"], C["primary"]
    elif variant == "destructive":
        bg, fg, border = C["destructive"], C["primary_fg"], C["destructive"]
    elif variant == "destructive_outline":
        bg, fg, border = C["destructive_bg"], C["destructive"], (245, 194, 194)
    elif variant == "secondary":
        bg, fg, border = C["card"], C["fg"], C["border"]
    elif variant == "ghost":
        bg, fg, border = C["muted_bg"], C["fg"], C["muted_bg"]
    elif variant == "disabled":
        bg, fg, border = C["disabled_bg"], C["disabled_fg"], C["border"]
    else:
        bg, fg, border = C["card"], C["fg"], C["border"]

    draw.rounded_rectangle(box, radius=radius, fill=bg, outline=border, width=1)
    pad = 12
    avail_w = (x2 - x1) - pad * 2 - (20 if icon else 0)
    font = fit_font(draw, label, "sans", font_size, 600, max(30, avail_w))
    tw, _ = text_size(draw, label, font)
    total_w = tw + (20 if icon else 0)
    start_x = (x1 + x2 - total_w) // 2
    if icon:
        draw_icon(draw, icon, start_x + 7, cy, size=14, color=fg, lw=2)
        draw_text(draw, (start_x + 20, cy), label, font, fg, anchor="lm")
    else:
        draw_text(draw, ((x1 + x2) // 2, cy), label, font, fg, anchor="mm")


def draw_badge(draw, x, y, label: str, kind="neutral", icon=None, height=26, font_size=12, max_w=240):
    palette = {
        "success": (C["success_bg"], C["success"]),
        "warning": (C["warning_bg"], C["warning"]),
        "destructive": (C["destructive_bg"], C["destructive"]),
        "info": (C["info_bg"], C["info"]),
        "accent": (C["accent"], C["accent_fg"]),
        "neutral": (C["muted_bg"], C["muted_fg"]),
    }
    bg, fg = palette.get(kind, palette["neutral"])
    pad_x = 10
    icon_w = 16 if icon else 0
    font = fit_font(draw, label, "sans", font_size, 600, max_w - pad_x * 2 - icon_w)
    tw, _ = text_size(draw, label, font)
    w = tw + pad_x * 2 + icon_w
    box = (x, y, x + w, y + height)
    draw.rounded_rectangle(box, radius=height // 2, fill=bg)
    cy = y + height // 2
    if icon:
        draw_icon(draw, icon, x + pad_x + 5, cy, size=12, color=fg, lw=2)
        draw_text(draw, (x + pad_x + icon_w, cy), label, font, fg, anchor="lm")
    else:
        draw_text(draw, (x + pad_x, cy), label, font, fg, anchor="lm")
    return w


def draw_input(draw, box, value: str = "", placeholder: str = "", icon=None, mono=False, error=False, dropdown=False):
    x1, y1, x2, y2 = box
    cy = (y1 + y2) // 2
    border = C["destructive"] if error else C["border"]
    draw.rounded_rectangle(box, radius=8, fill=C["card"], outline=border, width=1)
    tx = x1 + 12
    if icon:
        draw_icon(draw, icon, x1 + 18, cy, size=14, color=C["muted_fg"])
        tx = x1 + 34
    right_pad = 30 if dropdown else 12
    if value:
        draw_text_fit(draw, tx, cy, x2 - tx - right_pad, value, family="mono" if mono else "sans", size=14, weight=400, fill=C["fg"])
    else:
        draw_text_fit(draw, tx, cy, x2 - tx - right_pad, placeholder, family="sans", size=14, weight=400, fill=C["muted_fg"])
    if dropdown:
        draw_icon(draw, "chevron_down", x2 - 16, cy, size=14, color=C["muted_fg"])


def draw_progress_bar(draw, box, pct: float, fill_color=None, bg_color=None):
    x1, y1, x2, y2 = box
    h = y2 - y1
    r = max(2, h // 2)
    draw.rounded_rectangle(box, radius=r, fill=bg_color or C["muted_bg"])
    pct = max(0.0, min(1.0, pct))
    fw = int((x2 - x1) * pct)
    if fw > 0:
        draw.rounded_rectangle((x1, y1, max(x1 + h, x1 + fw), y2), radius=r, fill=fill_color or C["primary"])


def draw_sidebar(im, draw, active_key: str):
    # White sidebar with right border
    draw.rectangle((0, 0, SIDEBAR_W, H), fill=C["card"])
    draw.line((SIDEBAR_W, 0, SIDEBAR_W, H), fill=C["border"], width=1)

    # Brand header
    draw.rounded_rectangle((20, 20, 56, 56), radius=10, fill=C["primary"])
    draw_icon(draw, "island", 38, 38, size=18, color=C["primary_fg"], lw=2)
    draw_text(draw, (66, 29), "Đảo Tri Thức", get_font("sans", 16, 700), C["fg"], anchor="lm")
    draw_text(draw, (66, 48), "Web Giáo viên · 0.1", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")

    draw.line((20, 74, SIDEBAR_W - 20, 74), fill=C["border"], width=1)
    draw_text(draw, (20, 96), "KHÔNG GIAN GIÁO VIÊN", get_font("sans", 11, 700), C["muted_fg"], anchor="lm")

    nav_items = [
        ("home", "Tổng quan", "home", None),
        ("classes", "Lớp học", "users", None),
        ("sets", "Bộ đề", "book", None),
        ("assign", "Giao bài", "send", None),
        ("contest", "Contest", "trophy", "Đang mở"),
        ("reports", "Báo cáo", "chart", None),
    ]

    y = 116
    for key, label, icon, pill in nav_items:
        is_active = (key == active_key)
        if is_active:
            draw.rounded_rectangle((14, y, SIDEBAR_W - 14, y + 42), radius=8, fill=C["accent"])
            fg = C["accent_fg"]
            wt = 600
        else:
            fg = C["fg"]
            wt = 400
        draw_icon(draw, icon, 34, y + 21, size=16, color=fg if is_active else C["muted_fg"])
        draw_text(draw, (54, y + 21), label, get_font("sans", 14, wt), fg, anchor="lm")
        if pill:
            pw = draw_badge(draw, SIDEBAR_W - 88, y + 10, pill, kind="success", height=22, font_size=11)
        y += 48

    # Subtle 0.1 scope info card near bottom
    draw.rounded_rectangle((16, H - 148, SIDEBAR_W - 16, H - 84), radius=10, fill=C["bg"], outline=C["border"], width=1)
    draw_text(draw, (28, H - 130), "Phạm vi bản 0.1", get_font("sans", 12, 600), C["fg"], anchor="lm")
    draw_text(draw, (28, H - 111), "Tối đa 16 HS / lớp · Đề nhập", get_font("sans", 11, 400), C["muted_fg"], anchor="lm")
    draw_text(draw, (28, H - 96), "từ Excel đã duyệt ngoài web.", get_font("sans", 11, 400), C["muted_fg"], anchor="lm")

    # Bottom profile footer
    draw.line((0, H - 68, SIDEBAR_W, H - 68), fill=C["border"], width=1)
    draw.ellipse((18, H - 52, 54, H - 16), fill=C["accent"], outline=C["border"], width=1)
    draw_text(draw, (36, H - 34), "MT", get_font("sans", 13, 700), C["accent_fg"], anchor="mm")
    draw_text(draw, (64, H - 41), "Cô Minh Thư", get_font("sans", 13, 600), C["fg"], anchor="lm")
    draw_text(draw, (64, H - 24), "GV Tin học · THCS", get_font("sans", 11, 400), C["muted_fg"], anchor="lm")
    draw_icon(draw, "logout", SIDEBAR_W - 24, H - 34, size=15, color=C["muted_fg"])


def draw_page_header(draw, breadcrumb: str, title: str, subtitle: str = None, actions=None):
    x0 = SIDEBAR_W + 32
    draw_text(draw, (x0, 28), breadcrumb, get_font("sans", 13, 400), C["muted_fg"], anchor="lm")
    draw_text(draw, (x0, 58), title, get_font("sans", 26, 700), C["fg"], anchor="lm")
    if subtitle:
        draw_text(draw, (x0, 86), subtitle, get_font("sans", 14, 400), C["muted_fg"], anchor="lm")
    if actions:
        # actions: list of dicts {label, variant, icon, w} from right to left
        rx = W - 32
        for act in reversed(actions):
            aw = act.get("w", 160)
            draw_button(draw, (rx - aw, 36, rx, 76), act["label"], variant=act.get("variant", "primary"), icon=act.get("icon"))
            rx -= aw + 12


def draw_stat_card(im, draw, box, title: str, value: str, sub: str, bg_color, icon: str, icon_color):
    draw_card(im, draw, box, fill=bg_color, outline=C["border"], radius=12, shadow=False)
    x1, y1, x2, y2 = box
    draw.rounded_rectangle((x2 - 52, y1 + 16, x2 - 16, y1 + 52), radius=10, fill=C["card"])
    draw_icon(draw, icon, x2 - 34, y1 + 34, size=18, color=icon_color)
    draw_text_fit(draw, x1 + 20, y1 + 28, (x2 - x1) - 82, title, size=13, weight=600, fill=C["muted_fg"])
    draw_text_fit(draw, x1 + 20, y1 + 66, (x2 - x1) - 40, value, size=28, weight=700, fill=C["fg"])
    draw_text_fit(draw, x1 + 20, y1 + 98, (x2 - x1) - 40, sub, size=12, weight=400, fill=C["muted_fg"])


def draw_table_header(draw, x1, y, x2, cols, h=42):
    draw.rectangle((x1 + 1, y, x2 - 1, y + h), fill=C["bg"])
    draw.line((x1, y + h, x2, y + h), fill=C["border"], width=1)
    for col_x, col_w, label in cols:
        draw_text_fit(draw, col_x, y + h // 2, col_w, label, size=12, weight=600, fill=C["muted_fg"])
    return y + h


def save_screen(im, name: str):
    out = OUT_DIR / f"{name}.webp"
    im.convert("RGB").save(out, "WEBP", quality=92, method=6)
    print(f"Saved {out.name}: {im.size}, {out.stat().st_size:,} B")


# =====================================================================
# 1. WEB-LOGIN — Đăng nhập giáo viên
# =====================================================================
def render_web_login():
    im, draw = new_canvas()

    # Subtle decorative top accent bar
    draw.rectangle((0, 0, W, 4), fill=C["primary"])

    # Centered split layout: clean left branding info + right shadcn Login Card
    # Left info panel (subtle)
    lx = 180
    draw.rounded_rectangle((lx, 250, lx + 56, 306), radius=14, fill=C["primary"])
    draw_icon(draw, "island", lx + 28, 278, size=26, color=C["primary_fg"], lw=2)
    draw_text(draw, (lx + 72, 268), "Đảo Tri Thức", get_font("sans", 28, 700), C["fg"], anchor="lm")
    draw_text(draw, (lx + 72, 296), "Cổng quản lý dành cho Giáo viên · v0.1", get_font("sans", 14, 400), C["muted_fg"], anchor="lm")

    draw_text(draw, (lx, 360), "Quản lý lớp học Python THCS", get_font("sans", 22, 700), C["fg"], anchor="lm")
    draw_text(draw, (lx, 392), "nhanh gọn trong tiết học 20–30 phút.", get_font("sans", 22, 700), C["primary"], anchor="lm")

    bullets = [
        ("users", "Tạo lớp (tối đa 16 học sinh) và in phiếu đăng nhập PDF hàng loạt."),
        ("upload", "Nhập bộ đề từ file Excel đã duyệt, kiểm tra lỗi theo từng dòng."),
        ("trophy", "Mở/đóng Contest theo đồng hồ máy chủ, chốt thưởng tự động."),
        ("chart", "Xem ma trận Học sinh × Yêu cầu và xuất báo cáo CSV / Excel."),
    ]
    by = 446
    for ic, txt in bullets:
        draw.rounded_rectangle((lx, by - 14, lx + 30, by + 16), radius=8, fill=C["accent"])
        draw_icon(draw, ic, lx + 15, by + 1, size=14, color=C["accent_fg"])
        draw_text_fit(draw, lx + 42, by + 1, 460, txt, size=14, weight=400, fill=C["fg"])
        by += 48

    # Right Login Card (shadcn/ui Card)
    cx1, cy1, cx2, cy2 = 790, 175, 1260, 715
    draw_card(im, draw, (cx1, cy1, cx2, cy2), radius=14)

    draw_text(draw, (cx1 + 36, cy1 + 48), "Đăng nhập Giáo viên", get_font("sans", 24, 700), C["fg"], anchor="lm")
    draw_text(draw, (cx1 + 36, cy1 + 78), "Nhập tài khoản giáo viên do nhà trường cấp để tiếp tục.", get_font("sans", 13, 400), C["muted_fg"], anchor="lm")

    # Email / Username
    draw_text(draw, (cx1 + 36, cy1 + 128), "Email hoặc tên đăng nhập", get_font("sans", 13, 600), C["fg"], anchor="lm")
    draw_input(draw, (cx1 + 36, cy1 + 144, cx2 - 36, cy1 + 188), value="minhthu.gv@thcs-demo.edu.vn")

    # Password
    draw_text(draw, (cx1 + 36, cy1 + 216), "Mật khẩu", get_font("sans", 13, 600), C["fg"], anchor="lm")
    draw_input(draw, (cx1 + 36, cy1 + 232, cx2 - 36, cy1 + 276), value="••••••••••••")
    draw_text(draw, (cx2 - 50, cy1 + 254), "Hiện", get_font("sans", 12, 600), C["primary"], anchor="rm")

    # Remember checkbox
    draw.rounded_rectangle((cx1 + 36, cy1 + 298, cx1 + 54, cy1 + 316), radius=4, fill=C["primary"])
    draw_icon(draw, "check", cx1 + 45, cy1 + 307, size=11, color=C["primary_fg"], lw=2)
    draw_text(draw, (cx1 + 64, cy1 + 307), "Ghi nhớ phiên đăng nhập trên máy này", get_font("sans", 13, 400), C["fg"], anchor="lm")

    # Primary Login Button
    draw_button(draw, (cx1 + 36, cy1 + 344, cx2 - 36, cy1 + 390), "Đăng nhập", variant="primary", font_size=15)

    # Subtle status note (shows error/network handling readiness cleanly without clutter)
    draw.rounded_rectangle((cx1 + 36, cy1 + 416, cx2 - 36, cy1 + 476), radius=8, fill=C["info_bg"])
    draw_icon(draw, "alert", cx1 + 56, cy1 + 446, size=16, color=C["info"])
    draw_text_fit(draw, cx1 + 76, cy1 + 436, cx2 - cx1 - 124, "Học sinh đăng nhập trên ứng dụng game Windows.", size=12, weight=600, fill=C["info"])
    draw_text_fit(draw, cx1 + 76, cy1 + 456, cx2 - cx1 - 124, "Cần cấp lại mật khẩu giáo viên? Liên hệ quản trị viên trường.", size=12, weight=400, fill=C["fg"])

    draw_text(draw, ((cx1 + cx2) // 2, cy2 - 26), "Đảo Tri Thức · Phiên bản 0.1.0-alpha · Kết nối máy chủ ổn định", get_font("sans", 11, 400), C["muted_fg"], anchor="mm")

    save_screen(im, "WEB-LOGIN")


# =====================================================================
# 2. WEB-HOME — Tổng quan
# =====================================================================
def render_web_home():
    im, draw = new_canvas()
    draw_sidebar(im, draw, "home")
    draw_page_header(
        draw,
        "Tổng quan",
        "Chào cô Minh Thư",
        "Theo dõi nhanh các lớp học, bộ đề đã giao và contest đang mở trong ngày.",
        actions=[
            {"label": "Nhập bộ đề", "variant": "secondary", "icon": "upload", "w": 138},
            {"label": "Mở contest mới", "variant": "primary", "icon": "plus", "w": 168},
        ],
    )

    x0 = SIDEBAR_W + 32
    cw = W - x0 - 32  # 1136

    # Live Contest Banner
    by1, by2 = 114, 178
    draw_card(im, draw, (x0, by1, x0 + cw, by2), fill=C["card"], outline=C["ring"], radius=12, border_w=1)
    draw.ellipse((x0 + 22, by1 + 24, x0 + 38, by1 + 40), fill=C["success_bg"])
    draw.ellipse((x0 + 26, by1 + 28, x0 + 34, by1 + 36), fill=C["success"])
    draw_text(draw, (x0 + 50, by1 + 32), "Contest đang mở: Đấu trường Vòng lặp Python — Lớp 7A1", get_font("sans", 15, 700), C["fg"], anchor="lm")
    draw_badge(draw, x0 + 505, by1 + 19, "Còn lại 14:32 (máy chủ)", kind="warning", icon="clock")
    draw_text(draw, (x0 + 730, by1 + 32), "11 / 14 HS đang làm · 3 đã nộp", get_font("sans", 13, 600), C["muted_fg"], anchor="lm")
    draw_button(draw, (x0 + cw - 178, by1 + 14, x0 + cw - 16, by1 + 50), "Xem trực tiếp", variant="primary", icon="chevron_right", font_size=13)

    # 4 Pastel Stat Cards
    gap = 18
    sw = (cw - gap * 3) // 4
    sy1, sy2 = 198, 320
    stats = [
        ("Tổng học sinh", "40 / 48", "3 lớp đang hoạt động (tối đa 16/lớp)", C["stat_1"], "users", C["primary"]),
        ("Bộ đề đã giao", "5", "Đóng băng phiên bản khi giao", C["stat_2"], "book", C["info"]),
        ("Contest đang mở", "1", "Lớp 7A1 · Đang đồng bộ 3 giây/lần", C["stat_3"], "trophy", C["warning"]),
        ("Cần hỗ trợ thêm", "4 HS", "Chưa đạt ≥ 2 yêu cầu gần nhất", C["stat_4_warn"], "alert", C["destructive"]),
    ]
    for i, (t, v, s, bgc, ic, icc) in enumerate(stats):
        sx1 = x0 + i * (sw + gap)
        draw_stat_card(im, draw, (sx1, sy1, sx1 + sw, sy2), t, v, s, bgc, ic, icc)

    # Bottom 2-column grid: Left = Classes quick table (730px), Right = Recent Activity / Needs Attention (388px)
    ly1, ly2 = 342, 868
    left_w = 730
    draw_card(im, draw, (x0, ly1, x0 + left_w, ly2))
    draw_text(draw, (x0 + 24, ly1 + 28), "Các lớp phụ trách", get_font("sans", 17, 700), C["fg"], anchor="lm")
    draw_text(draw, (x0 + 24, ly1 + 50), "Bấm vào lớp để quản lý tài khoản học sinh, bộ đề và báo cáo.", get_font("sans", 13, 400), C["muted_fg"], anchor="lm")
    draw_button(draw, (x0 + left_w - 134, ly1 + 18, x0 + left_w - 20, ly1 + 52), "Xem tất cả", variant="secondary", font_size=13)

    cols = [
        (x0 + 24, 140, "Lớp học"),
        (x0 + 180, 80, "Mã lớp"),
        (x0 + 275, 90, "Sĩ số"),
        (x0 + 380, 140, "Tiến độ bài mới nhất"),
        (x0 + 555, 145, "Trạng thái Contest"),
    ]
    ry = draw_table_header(draw, x0, ly1 + 72, x0 + left_w, cols)

    class_rows = [
        ("Lớp 7A1", "PY7A1", "14 / 16", 0.79, "11/14 HS", "Đang mở", "success"),
        ("Lớp 7A2", "PY7A2", "15 / 16", 0.67, "10/15 HS", "Đã chốt", "neutral"),
        ("Lớp 8A1", "PY8A1", "11 / 16", 0.91, "10/11 HS", "Chưa mở", "info"),
    ]
    for cname, code, count, pct, pct_lbl, cst, ckind in class_rows:
        cy = ry + 29
        draw_text(draw, (x0 + 24, cy), cname, get_font("sans", 14, 600), C["fg"], anchor="lm")
        draw_text(draw, (x0 + 180, cy), code, get_font("mono", 13, 500), C["accent_fg"], anchor="lm")
        draw_text(draw, (x0 + 275, cy), count, get_font("sans", 14, 400), C["fg"], anchor="lm")
        draw_progress_bar(draw, (x0 + 380, cy - 5, x0 + 478, cy + 5), pct, fill_color=C["primary"])
        draw_text(draw, (x0 + 486, cy), pct_lbl, get_font("sans", 12, 600), C["muted_fg"], anchor="lm")
        draw_badge(draw, x0 + 555, cy - 13, cst, kind=ckind, icon="dot" if ckind == "success" else None)
        ry += 58
        draw.line((x0 + 20, ry, x0 + left_w - 20, ry), fill=C["border"], width=1)

    # Bottom section inside left card: Bộ đề vừa giao
    draw_text(draw, (x0 + 24, ry + 26), "Bộ đề đã giao gần đây", get_font("sans", 15, 700), C["fg"], anchor="lm")
    assigned_quick = [
        ("Python Cơ bản — Vòng lặp for", "v1.1", "Lớp 7A1", "Hạn: 12/12 · 21:00", "11/14 xong"),
        ("Python Cơ bản — Biến & Kiểu dữ liệu", "v1.0", "Lớp 7A1, 7A2", "Hạn: 08/12 · Đã đóng", "28/29 xong"),
        ("Câu lệnh điều kiện if / elif / else", "v1.2", "Lớp 8A1", "Hạn: 15/12 · 21:00", "10/11 xong"),
    ]
    ay = ry + 48
    for title, ver, cls, due, prog in assigned_quick:
        draw.rounded_rectangle((x0 + 20, ay, x0 + left_w - 20, ay + 50), radius=10, fill=C["bg"])
        draw_text_fit(draw, x0 + 36, ay + 16, 320, title, size=14, weight=600, fill=C["fg"])
        draw_badge(draw, x0 + 364, ay + 13, ver, kind="accent", height=24)
        draw_text(draw, (x0 + 36, ay + 36), f"{cls} · {due}", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")
        draw_text(draw, (x0 + left_w - 36, ay + 25), prog, get_font("sans", 13, 600), C["success"], anchor="rm")
        ay += 58

    # Right card: Học sinh cần lưu ý (Lớp 7A1)
    rx1 = x0 + left_w + 18
    rw = cw - left_w - 18
    draw_card(im, draw, (rx1, ly1, rx1 + rw, ly2))
    draw_text(draw, (rx1 + 22, ly1 + 28), "Cần lưu ý · Lớp 7A1", get_font("sans", 17, 700), C["fg"], anchor="lm")
    draw_text(draw, (rx1 + 22, ly1 + 50), "Các em chưa đạt yêu cầu trong tuần này", get_font("sans", 13, 400), C["muted_fg"], anchor="lm")

    need_help = [
        ("Phạm Hoàng Nam", "Chưa đạt 3/8 yêu cầu", "Vòng lặp for", "Cần hỗ trợ", "destructive"),
        ("Vũ Đức Anh", "Chưa đạt 2/8 yêu cầu", "Điều kiện if", "Cần hỗ trợ", "destructive"),
        ("Bùi Ngọc Hà", "Đạt 5/8 (cần 6/8)", "Vòng lặp for", "Gần đạt", "warning"),
        ("Ngô Minh Khôi", "Chưa bắt đầu lượt", "Vòng lặp for", "Chưa làm", "neutral"),
    ]
    hy = ly1 + 80
    for sname, detail, topic, st, sk in need_help:
        draw.rounded_rectangle((rx1 + 18, hy, rx1 + rw - 18, hy + 82), radius=10, fill=C["bg"])
        draw_text_fit(draw, rx1 + 32, hy + 22, 190, sname, size=14, weight=600, fill=C["fg"])
        draw_badge(draw, rx1 + rw - 134, hy + 10, st, kind=sk, height=24, font_size=11)
        draw_text_fit(draw, rx1 + 32, hy + 46, rw - 64, detail, size=13, weight=400, fill=C["fg"])
        draw_text_fit(draw, rx1 + 32, hy + 66, rw - 64, f"Chủ đề: {topic}", size=12, weight=400, fill=C["muted_fg"])
        hy += 94

    draw_button(draw, (rx1 + 18, ly2 - 58, rx1 + rw - 18, ly2 - 18), "Mở báo cáo chi tiết lớp 7A1", variant="secondary", icon="chart")

    save_screen(im, "WEB-HOME")


# =====================================================================
# 3. WEB-CLASSES — Danh sách lớp + tạo lớp
# =====================================================================
def render_web_classes():
    im, draw = new_canvas()
    draw_sidebar(im, draw, "classes")
    draw_page_header(
        draw,
        "Lớp học",
        "Quản lý lớp học",
        "Mỗi lớp tương ứng một vùng biển riêng (tối đa 16 học sinh trong bản 0.1).",
        actions=[
            {"label": "Tạo lớp mới", "variant": "primary", "icon": "plus", "w": 152},
        ],
    )

    x0 = SIDEBAR_W + 32
    cw = W - x0 - 32

    # Main table card on left (720px) + Sheet/Form "Tạo lớp mới" on right (396px)
    left_w = 720
    ty1, ty2 = 114, 868
    draw_card(im, draw, (x0, ty1, x0 + left_w, ty2))

    # Search + filter bar
    draw_input(draw, (x0 + 20, ty1 + 18, x0 + 360, ty1 + 56), placeholder="Tìm theo tên lớp hoặc mã lớp…", icon="search")
    draw_badge(draw, x0 + left_w - 170, ty1 + 24, "3 lớp đang hoạt động", kind="accent", height=26)

    cols = [
        (x0 + 20, 150, "Tên lớp / Khu vực"),
        (x0 + 190, 80, "Mã lớp"),
        (x0 + 280, 90, "Sĩ số (0.1)"),
        (x0 + 385, 90, "Bộ đề"),
        (x0 + 485, 110, "Múi giờ"),
        (x0 + 605, 95, "Thao tác"),
    ]
    ry = draw_table_header(draw, x0, ty1 + 74, x0 + left_w, cols)

    classes = [
        ("Lớp 7A1", "Vùng biển 7A1", "PY7A1", "14 / 16", "3 bộ", "UTC+7", True),
        ("Lớp 7A2", "Vùng biển 7A2", "PY7A2", "15 / 16", "2 bộ", "UTC+7", False),
        ("Lớp 8A1", "Vùng biển 8A1", "PY8A1", "11 / 16", "2 bộ", "UTC+7", False),
    ]
    for name, region, code, cnt, sets_n, tz, active_c in classes:
        cy = ry + 38
        draw_text(draw, (x0 + 20, cy - 9), name, get_font("sans", 15, 700), C["fg"], anchor="lm")
        draw_text(draw, (x0 + 20, cy + 12), region, get_font("sans", 12, 400), C["muted_fg"], anchor="lm")
        draw_text(draw, (x0 + 190, cy), code, get_font("mono", 13, 600), C["accent_fg"], anchor="lm")
        draw_badge(draw, x0 + 280, cy - 13, cnt, kind="success" if active_c else "neutral")
        draw_text(draw, (x0 + 385, cy), sets_n, get_font("sans", 14, 400), C["fg"], anchor="lm")
        draw_text(draw, (x0 + 485, cy), tz, get_font("mono", 12, 400), C["muted_fg"], anchor="lm")
        draw_button(draw, (x0 + 598, cy - 17, x0 + 700, cy + 17), "Học sinh", variant="secondary", font_size=12)
        ry += 78
        draw.line((x0 + 20, ry, x0 + left_w - 20, ry), fill=C["border"], width=1)

    # Helpful info block in empty space below table
    draw.rounded_rectangle((x0 + 20, ry + 28, x0 + left_w - 20, ry + 132), radius=10, fill=C["bg"], outline=C["border"], width=1)
    draw_text(draw, (x0 + 38, ry + 52), "Quy định lớp học trong bản 0.1", get_font("sans", 14, 700), C["fg"], anchor="lm")
    draw_text(draw, (x0 + 38, ry + 78), "• Mỗi lớp là một khu vực đại dương riêng biệt; học sinh chỉ thấy đảo của bạn cùng lớp.", get_font("sans", 13, 400), C["muted_fg"], anchor="lm")
    draw_text(draw, (x0 + 38, ry + 102), "• Giới hạn tối đa 16 học sinh / lớp (16 vị trí đảo trên bản đồ khu vực).", get_font("sans", 13, 400), C["muted_fg"], anchor="lm")

    # Right Sheet: Tạo lớp mới
    sx1 = x0 + left_w + 20
    sw = cw - left_w - 20
    draw_card(im, draw, (sx1, ty1, sx1 + sw, ty2), radius=12)
    draw_text(draw, (sx1 + 24, ty1 + 32), "Tạo lớp mới", get_font("sans", 18, 700), C["fg"], anchor="lm")
    draw_text(draw, (sx1 + 24, ty1 + 56), "Khởi tạo vùng biển mới cho học sinh lớp em.", get_font("sans", 13, 400), C["muted_fg"], anchor="lm")
    draw.line((sx1, ty1 + 78, sx1 + sw, ty1 + 78), fill=C["border"], width=1)

    fy = ty1 + 104
    draw_text(draw, (sx1 + 24, fy), "Tên lớp *", get_font("sans", 13, 600), C["fg"], anchor="lm")
    draw_input(draw, (sx1 + 24, fy + 16, sx1 + sw - 24, fy + 58), value="Lớp 8A2 — Tin học")

    fy += 82
    draw_text(draw, (sx1 + 24, fy), "Mã lớp (tự sinh hoặc tùy chỉnh)", get_font("sans", 13, 600), C["fg"], anchor="lm")
    draw_input(draw, (sx1 + 24, fy + 16, sx1 + sw - 24, fy + 58), value="PY8A2", mono=True)
    draw_text(draw, (sx1 + 24, fy + 70), "Dùng để tạo tiền tố tài khoản học sinh.", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")

    fy += 98
    draw_text(draw, (sx1 + 24, fy), "Múi giờ lớp học", get_font("sans", 13, 600), C["fg"], anchor="lm")
    draw_input(draw, (sx1 + 24, fy + 16, sx1 + sw - 24, fy + 58), value="Asia/Ho_Chi_Minh (UTC+7)", dropdown=True)

    fy += 82
    draw_text(draw, (sx1 + 24, fy), "Giới hạn sĩ số (bản 0.1)", get_font("sans", 13, 600), C["fg"], anchor="lm")
    draw.rounded_rectangle((sx1 + 24, fy + 16, sx1 + sw - 24, fy + 58), radius=8, fill=C["muted_bg"], outline=C["border"], width=1)
    draw_text(draw, (sx1 + 38, fy + 37), "16 học sinh (cố định theo bản đồ 16 đảo)", get_font("sans", 13, 400), C["muted_fg"], anchor="lm")

    # Buttons at bottom of sheet
    draw.line((sx1, ty2 - 76, sx1 + sw, ty2 - 76), fill=C["border"], width=1)
    draw_button(draw, (sx1 + 24, ty2 - 58, sx1 + 140, ty2 - 18), "Đặt lại", variant="secondary")
    draw_button(draw, (sx1 + 152, ty2 - 58, sx1 + sw - 24, ty2 - 18), "Tạo lớp học", variant="primary", icon="plus")

    save_screen(im, "WEB-CLASSES")


# =====================================================================
# 4. WEB-CLASS-STUDENTS — Tài khoản học sinh trong lớp
# =====================================================================
def render_web_class_students():
    im, draw = new_canvas()
    draw_sidebar(im, draw, "classes")
    draw_page_header(
        draw,
        "Lớp học  /  Lớp 7A1",
        "Học sinh — Lớp 7A1",
        "Quản lý tài khoản đăng nhập (tên đăng nhập + mã PIN), in phiếu PDF và khóa/mở khóa.",
        actions=[
            {"label": "In phiếu đăng nhập (PDF)", "variant": "secondary", "icon": "printer", "w": 220},
            {"label": "Tạo tài khoản hàng loạt", "variant": "primary", "icon": "plus", "w": 212},
        ],
    )

    x0 = SIDEBAR_W + 32
    cw = W - x0 - 32

    # Class summary card + 0.1 tabs (Học sinh / Bộ đề / Contest / Báo cáo)
    cy1, cy2 = 112, 184
    draw_card(im, draw, (x0, cy1, x0 + cw, cy2), radius=12)
    draw_text(draw, (x0 + 22, cy1 + 26), "Lớp 7A1 — Vùng biển 7A1", get_font("sans", 16, 700), C["fg"], anchor="lm")
    draw_badge(draw, x0 + 240, cy1 + 13, "Mã lớp: PY7A1", kind="accent")
    draw_badge(draw, x0 + 365, cy1 + 13, "14 / 16 học sinh (còn 2 chỗ)", kind="success")
    draw_badge(draw, x0 + 575, cy1 + 13, "5 em đang trực tuyến", kind="info", icon="dot")

    # Tabs strip inside bottom of summary card
    tabs = [("Học sinh", True), ("Bộ đề đã giao", False), ("Contest", False), ("Báo cáo", False)]
    tx = x0 + 22
    for tlbl, act in tabs:
        tw, _ = text_size(draw, tlbl, get_font("sans", 13, 600))
        draw_text(draw, (tx, cy2 - 17), tlbl, get_font("sans", 13, 600 if act else 400), C["primary"] if act else C["muted_fg"], anchor="lm")
        if act:
            draw.rectangle((tx, cy2 - 3, tx + tw, cy2), fill=C["primary"])
        tx += tw + 28

    # Table Card
    ty1, ty2 = 202, 868
    draw_card(im, draw, (x0, ty1, x0 + cw, ty2))

    # Search + limit alert pill
    draw_input(draw, (x0 + 20, ty1 + 16, x0 + 380, ty1 + 54), placeholder="Tìm theo họ tên hoặc tên đăng nhập…", icon="search")
    draw_badge(draw, x0 + 396, ty1 + 22, "Mọi thao tác khóa / đặt lại PIN đều có hộp thoại xác nhận", kind="neutral", icon="lock", max_w=420)

    cols = [
        (x0 + 20, 210, "Họ và tên (dữ liệu giả)"),
        (x0 + 240, 150, "Tên đăng nhập"),
        (x0 + 400, 145, "Tên đảo"),
        (x0 + 555, 115, "Trạng thái"),
        (x0 + 680, 120, "Trực tuyến"),
        (x0 + 810, 115, "Lần vào cuối"),
        (x0 + 935, 180, "Thao tác"),
    ]
    ry = draw_table_header(draw, x0, ty1 + 70, x0 + cw, cols)

    students = [
        ("Nguyễn Minh An", "py7a1_an01", "Đảo của An", "Hoạt động", "success", True, "Vừa xong", False),
        ("Trần Gia Huy", "py7a1_huy02", "Pháo đài Huy", "Hoạt động", "success", True, "1 phút trước", False),
        ("Lê Khánh Linh", "py7a1_linh03", "Đảo Tri Thức Linh", "Hoạt động", "success", True, "2 phút trước", False),
        ("Phạm Hoàng Nam", "py7a1_nam04", "Đảo Sao Mai", "Hoạt động", "success", False, "Hôm qua 19:40", False),
        ("Đỗ Thảo Vy", "py7a1_vy05", "Đảo Hoa Biển", "Hoạt động", "success", True, "Vừa xong", False),
        ("Vũ Đức Anh", "py7a1_anh06", "Pháo đài Xanh", "Hoạt động", "success", False, "09/12 15:12", False),
        ("Bùi Ngọc Hà", "py7a1_ha07", "Đảo San Hô", "Hoạt động", "success", True, "3 phút trước", False),
        ("Hoàng Minh Quân", "py7a1_quan08", "Đảo Rồng Xanh", "Tạm khóa", "destructive", False, "07/12 10:05", True),
    ]

    for name, uname, island, st, sk, online, last_seen, locked in students:
        cy = ry + 31
        if locked:
            draw.rectangle((x0 + 1, ry, x0 + cw - 1, ry + 62), fill=(254, 248, 248))
        draw_text_fit(draw, x0 + 20, cy, 205, name, size=14, weight=600, fill=C["fg"])
        draw_text_fit(draw, x0 + 240, cy, 145, uname, family="mono", size=13, weight=500, fill=C["accent_fg"])
        draw_text_fit(draw, x0 + 400, cy, 140, island, size=13, weight=400, fill=C["fg"])
        draw_badge(draw, x0 + 555, cy - 13, st, kind=sk, icon="lock" if locked else "check")
        if online:
            draw_badge(draw, x0 + 680, cy - 13, "Đang chơi", kind="success", icon="dot")
        else:
            draw_badge(draw, x0 + 680, cy - 13, "Ngoại tuyến", kind="neutral")
        draw_text_fit(draw, x0 + 810, cy, 110, last_seen, size=13, weight=400, fill=C["muted_fg"])
        draw_button(draw, (x0 + 930, cy - 16, x0 + 1024, cy + 16), "Đặt lại PIN", variant="secondary", font_size=12)
        if locked:
            draw_button(draw, (x0 + 1032, cy - 16, x0 + 1116, cy + 16), "Mở khóa", variant="primary", font_size=12)
        else:
            draw_button(draw, (x0 + 1032, cy - 16, x0 + 1116, cy + 16), "Khóa", variant="destructive_outline", font_size=12)
        ry += 62
        draw.line((x0 + 20, ry, x0 + cw - 20, ry), fill=C["border"], width=1)

    # Pagination footer
    draw_text(draw, (x0 + 22, ty2 - 28), "Hiển thị 1–8 trên tổng số 14 học sinh (giới hạn 16 học sinh / lớp)", get_font("sans", 13, 400), C["muted_fg"], anchor="lm")
    draw_button(draw, (x0 + cw - 196, ty2 - 44, x0 + cw - 114, ty2 - 12), "Trước", variant="disabled", font_size=12)
    draw_button(draw, (x0 + cw - 104, ty2 - 44, x0 + cw - 20, ty2 - 12), "Tiếp", variant="secondary", font_size=12)

    save_screen(im, "WEB-CLASS-STUDENTS")


# =====================================================================
# 5. WEB-SETS — Danh sách bộ đề
# =====================================================================
def render_web_sets():
    im, draw = new_canvas()
    draw_sidebar(im, draw, "sets")
    draw_page_header(
        draw,
        "Bộ đề",
        "Danh sách bộ đề Python",
        "Bộ đề nhập từ file Excel đã duyệt ngoài web (không chỉnh sửa câu hỏi trực tiếp trên web ở bản 0.1).",
        actions=[
            {"label": "Tải file mẫu Excel", "variant": "secondary", "icon": "download", "w": 176},
            {"label": "Nhập file đề mới", "variant": "primary", "icon": "upload", "w": 170},
        ],
    )

    x0 = SIDEBAR_W + 32
    cw = W - x0 - 32

    # Info banner reminding 0.1 read-only sets
    by1, by2 = 114, 166
    draw.rounded_rectangle((x0, by1, x0 + cw, by2), radius=10, fill=C["info_bg"], outline=(196, 219, 254), width=1)
    draw_icon(draw, "file", x0 + 22, (by1 + by2) // 2, size=16, color=C["info"])
    draw_text(draw, (x0 + 44, (by1 + by2) // 2), "Quy trình 0.1: Giáo viên soạn/duyệt câu hỏi trên file mẫu Excel, nhập lên web để tự động chuyển JSON và kiểm tra hợp lệ trước khi giao.", get_font("sans", 13, 600), C["info"], anchor="lm")

    # Main Table Card
    ty1, ty2 = 184, 868
    draw_card(im, draw, (x0, ty1, x0 + cw, ty2))

    draw_input(draw, (x0 + 20, ty1 + 18, x0 + 390, ty1 + 56), placeholder="Tìm bộ đề theo tên hoặc chủ đề…", icon="search")
    draw_badge(draw, x0 + cw - 155, ty1 + 24, "5 bộ đề sẵn sàng", kind="success", icon="check")

    cols = [
        (x0 + 20, 310, "Tên bộ đề"),
        (x0 + 345, 95, "Phiên bản"),
        (x0 + 455, 145, "Yêu cầu / Câu hỏi"),
        (x0 + 615, 110, "Ngưỡng đạt"),
        (x0 + 740, 125, "Ngày nhập"),
        (x0 + 880, 105, "Trạng thái"),
        (x0 + 995, 125, "Thao tác"),
    ]
    ry = draw_table_header(draw, x0, ty1 + 74, x0 + cw, cols)

    sets_data = [
        ("Python Cơ bản — Bài 1: Biến & Kiểu dữ liệu", "Khối 7 · Nhập từ bai1_bien_v1.xlsx", "v1.0", "8 yêu cầu · 24 câu", "6 / 8", "02/12/2026", "Hợp lệ"),
        ("Python Cơ bản — Bài 2: Toán tử & Biểu thức", "Khối 7 · Nhập từ bai2_toantu_v1.xlsx", "v1.0", "8 yêu cầu · 24 câu", "6 / 8", "04/12/2026", "Hợp lệ"),
        ("Python Cơ bản — Bài 3: Câu lệnh if / elif / else", "Khối 7 · Nhập từ bai3_if_v1.2.xlsx", "v1.2", "8 yêu cầu · 26 câu", "6 / 8", "06/12/2026", "Hợp lệ"),
        ("Python Cơ bản — Bài 4: Vòng lặp for & range()", "Khối 7 · Nhập từ bai4_for_v1.1.xlsx", "v1.1", "8 yêu cầu · 24 câu", "6 / 8", "08/12/2026", "Hợp lệ"),
        ("Đề Contest Tuần 10: Đấu trường Vòng lặp", "Khối 7 · Nhập từ contest_t10_v1.xlsx", "v1.0", "10 yêu cầu · 30 câu", "Tính điểm", "09/12/2026", "Hợp lệ"),
    ]

    for title, sub, ver, counts, thresh, dt, st in sets_data:
        cy = ry + 38
        draw_text_fit(draw, x0 + 20, cy - 9, 315, title, size=14, weight=600, fill=C["fg"])
        draw_text_fit(draw, x0 + 20, cy + 12, 315, sub, size=12, weight=400, fill=C["muted_fg"])
        draw_badge(draw, x0 + 345, cy - 13, ver, kind="accent")
        draw_text(draw, (x0 + 455, cy), counts, get_font("sans", 13, 400), C["fg"], anchor="lm")
        draw_text(draw, (x0 + 615, cy), thresh, get_font("mono" if "/" in thresh else "sans", 13, 600), C["fg"], anchor="lm")
        draw_text(draw, (x0 + 740, cy), dt, get_font("sans", 13, 400), C["muted_fg"], anchor="lm")
        draw_badge(draw, x0 + 880, cy - 13, st, kind="success", icon="check")
        draw_button(draw, (x0 + 995, cy - 17, x0 + 1114, cy + 17), "Giao bài", variant="primary", icon="send", font_size=12)
        ry += 78
        draw.line((x0 + 20, ry, x0 + cw - 20, ry), fill=C["border"], width=1)

    # Footer note
    draw_text(draw, (x0 + 22, ty2 - 28), "Lưu ý: Khi cần sửa đề, vui lòng sửa file Excel và nhập thành phiên bản mới (vd v1.3). Các bài đã giao giữ nguyên phiên bản cũ.", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")

    save_screen(im, "WEB-SETS")


# =====================================================================
# 6. WEB-IMPORT — Nhập file đề (kèm trạng thái lỗi theo dòng/cột)
# =====================================================================
def render_web_import():
    im, draw = new_canvas()
    draw_sidebar(im, draw, "sets")
    draw_page_header(
        draw,
        "Bộ đề  /  Nhập file đề",
        "Nhập bộ đề từ Excel sang JSON",
        "Hệ thống tự động kiểm tra cấu trúc từng dòng trước khi lưu lên máy chủ.",
        actions=[
            {"label": "Tải file mẫu Excel", "variant": "secondary", "icon": "download", "w": 176},
            {"label": "Chọn file khác", "variant": "secondary", "icon": "upload", "w": 152},
        ],
    )

    x0 = SIDEBAR_W + 32
    cw = W - x0 - 32

    # File status + validation summary bar
    fy1, fy2 = 112, 206
    draw_card(im, draw, (x0, fy1, x0 + cw, fy2), radius=12)
    draw.rounded_rectangle((x0 + 20, fy1 + 20, x0 + 74, fy1 + 74), radius=10, fill=C["destructive_bg"])
    draw_icon(draw, "file", x0 + 47, fy1 + 47, size=24, color=C["destructive"])
    draw_text(draw, (x0 + 90, fy1 + 35), "bai5_vong_lap_while_v1.xlsx", get_font("mono", 15, 700), C["fg"], anchor="lm")
    draw_text(draw, (x0 + 90, fy1 + 59), "42 KB · Đọc 21 dòng câu hỏi · 8 yêu cầu kiến thức", get_font("sans", 13, 400), C["muted_fg"], anchor="lm")

    # Summary pills on right
    draw_badge(draw, x0 + 545, fy1 + 34, "18 dòng hợp lệ", kind="success", icon="check", height=28, font_size=13)
    draw_badge(draw, x0 + 695, fy1 + 34, "3 lỗi cần sửa", kind="destructive", icon="x_circle", height=28, font_size=13)
    draw_button(draw, (x0 + cw - 190, fy1 + 26, x0 + cw - 20, fy1 + 68), "Lưu bộ đề", variant="disabled", icon="lock", font_size=14)
    draw_text(draw, (x0 + cw - 20, fy1 + 82), "Sửa hết 3 lỗi trong file Excel rồi nhập lại để lưu", get_font("sans", 11, 600), C["destructive"], anchor="rm")

    # Card 1: Lỗi theo dòng / cột (highlighted destructive border)
    ey1, ey2 = 224, 526
    draw_card(im, draw, (x0, ey1, x0 + cw, ey2), outline=(245, 194, 194), radius=12)
    draw.rectangle((x0 + 1, ey1 + 1, x0 + cw - 1, ey1 + 52), fill=C["destructive_bg"])
    draw_icon(draw, "x_circle", x0 + 28, ey1 + 27, size=18, color=C["destructive"])
    draw_text(draw, (x0 + 48, ey1 + 27), "Phát hiện 3 lỗi cấu trúc theo dòng / cột — không thể lưu cho tới khi sửa", get_font("sans", 15, 700), C["destructive"], anchor="lm")

    err_cols = [
        (x0 + 20, 90, "Dòng Excel"),
        (x0 + 125, 155, "Tên cột"),
        (x0 + 295, 165, "Giá trị hiện tại"),
        (x0 + 475, 420, "Mô tả lỗi chi tiết"),
        (x0 + 915, 200, "Cách khắc phục"),
    ]
    ry = draw_table_header(draw, x0, ey1 + 52, x0 + cw, err_cols, h=40)

    errors = [
        ("Dòng 5", "correct_option", "A, C", "Câu chọn một (MCQ) phải có đúng 1 đáp án đúng.", "Chỉ giữ 1 chữ cái (A/B/C/D)"),
        ("Dòng 11", "explanation", "(trống)", "Lời giải thích sau khi trả lời không được để trống.", "Điền giải thích ngắn ≤ 240 ký tự"),
        ("Dòng 16", "requirement_id", "REQ-99", "Mã yêu cầu REQ-99 không tồn tại trong sheet Yêu cầu.", "Dùng mã hợp lệ (REQ-01..08)"),
    ]
    for rnum, coln, val, desc, fix in errors:
        cy = ry + 34
        draw_badge(draw, x0 + 20, cy - 13, rnum, kind="destructive", height=26)
        draw_text(draw, (x0 + 125, cy), coln, get_font("mono", 13, 600), C["fg"], anchor="lm")
        draw_text(draw, (x0 + 295, cy), val, get_font("mono", 13, 500), C["destructive"], anchor="lm")
        draw_text_fit(draw, x0 + 475, cy, 425, desc, size=13, weight=600, fill=C["fg"])
        draw_text_fit(draw, x0 + 915, cy, 200, fix, size=13, weight=400, fill=C["muted_fg"])
        ry += 68
        draw.line((x0 + 20, ry, x0 + cw - 20, ry), fill=C["border"], width=1)

    # Card 2: Xem trước các dòng hợp lệ (JSON preview table)
    py1, py2 = 544, 868
    draw_card(im, draw, (x0, py1, x0 + cw, py2), radius=12)
    draw_text(draw, (x0 + 22, py1 + 28), "Xem trước câu hỏi hợp lệ (18 / 21 dòng)", get_font("sans", 16, 700), C["fg"], anchor="lm")
    draw_badge(draw, x0 + cw - 210, py1 + 15, "Chuẩn hóa Unicode NFC: Đạt", kind="success", icon="check")

    p_cols = [
        (x0 + 20, 75, "Dòng"),
        (x0 + 105, 110, "Mã yêu cầu"),
        (x0 + 230, 420, "Nội dung câu hỏi (rút gọn)"),
        (x0 + 665, 150, "Đoạn lệnh Python"),
        (x0 + 835, 110, "Đáp án đúng"),
        (x0 + 965, 145, "Kiểm tra"),
    ]
    ry = draw_table_header(draw, x0, py1 + 54, x0 + cw, p_cols, h=40)

    preview_rows = [
        ("Dòng 2", "REQ-01", "Vòng lặp while dưới đây in ra bao nhiêu số?", "i=1; while i<4:...", "B (3 số)", "Hợp lệ"),
        ("Dòng 3", "REQ-01", "Điều kiện nào khiến vòng lặp while dừng lại?", "while n > 0:", "A (n <= 0)", "Hợp lệ"),
        ("Dòng 4", "REQ-02", "Đoạn lệnh sau in ra giá trị cuối cùng của s?", "s=0; while i<=3:...", "C (6)", "Hợp lệ"),
        ("Dòng 6", "REQ-02", "Lệnh break trong vòng lặp while có tác dụng gì?", "if x == 5: break", "D (Thoát vòng)", "Hợp lệ"),
    ]
    for rnum, req, qtxt, code, ans, st in preview_rows:
        cy = ry + 28
        draw_text(draw, (x0 + 20, cy), rnum, get_font("sans", 13, 400), C["muted_fg"], anchor="lm")
        draw_text(draw, (x0 + 105, cy), req, get_font("mono", 13, 600), C["accent_fg"], anchor="lm")
        draw_text_fit(draw, x0 + 230, cy, 415, qtxt, size=13, weight=400, fill=C["fg"])
        draw_text_fit(draw, x0 + 665, cy, 155, code, family="mono", size=12, weight=400, fill=C["muted_fg"])
        draw_text_fit(draw, x0 + 835, cy, 115, ans, size=13, weight=600, fill=C["fg"])
        draw_badge(draw, x0 + 965, cy - 13, st, kind="success", icon="check")
        ry += 56
        draw.line((x0 + 20, ry, x0 + cw - 20, ry), fill=C["border"], width=1)

    save_screen(im, "WEB-IMPORT")


# =====================================================================
# 7. WEB-ASSIGN — Giao bộ đề
# =====================================================================
def render_web_assign():
    im, draw = new_canvas()
    draw_sidebar(im, draw, "assign")
    draw_page_header(
        draw,
        "Giao bài",
        "Giao bộ đề cho lớp",
        "Khi giao, hệ thống đóng băng phiên bản bộ đề để đảm bảo công bằng cho mọi học sinh.",
    )

    x0 = SIDEBAR_W + 32
    cw = W - x0 - 32
    left_w = 696
    ty1, ty2 = 114, 868

    # Left Card: Danh sách đã giao + tiến độ
    draw_card(im, draw, (x0, ty1, x0 + left_w, ty2))
    draw_text(draw, (x0 + 22, ty1 + 28), "Danh sách bộ đề đã giao", get_font("sans", 17, 700), C["fg"], anchor="lm")
    draw_input(draw, (x0 + left_w - 220, ty1 + 14, x0 + left_w - 20, ty1 + 48), value="Tất cả các lớp", dropdown=True)

    cols = [
        (x0 + 20, 245, "Bộ đề & Phiên bản"),
        (x0 + 275, 85, "Lớp"),
        (x0 + 370, 120, "Hạn chót"),
        (x0 + 500, 175, "Tiến độ hoàn thành"),
    ]
    ry = draw_table_header(draw, x0, ty1 + 64, x0 + left_w, cols)

    assigned = [
        ("Bài 4: Vòng lặp for & range()", "v1.1 (đóng băng)", "Lớp 7A1", "12/12 · 21:00", 11, 14, "Đang mở", "success"),
        ("Bài 3: Câu lệnh if / elif / else", "v1.2 (đóng băng)", "Lớp 8A1", "15/12 · 21:00", 10, 11, "Đang mở", "success"),
        ("Bài 2: Toán tử & Biểu thức", "v1.0 (đóng băng)", "Lớp 7A1", "08/12 · Đã đóng", 14, 14, "Hoàn thành", "neutral"),
        ("Bài 2: Toán tử & Biểu thức", "v1.0 (đóng băng)", "Lớp 7A2", "08/12 · Đã đóng", 13, 15, "Đã hết hạn", "warning"),
        ("Bài 1: Biến & Kiểu dữ liệu", "v1.0 (đóng băng)", "Lớp 7A1", "04/12 · Đã đóng", 14, 14, "Hoàn thành", "neutral"),
    ]
    for title, ver, cls, due, done_n, tot_n, st, sk in assigned:
        cy = ry + 42
        draw_text_fit(draw, x0 + 20, cy - 12, 240, title, size=14, weight=600, fill=C["fg"])
        draw_badge(draw, x0 + 20, cy + 4, ver, kind="accent", height=22, font_size=11)
        draw_text(draw, (x0 + 275, cy), cls, get_font("sans", 14, 600), C["fg"], anchor="lm")
        draw_text(draw, (x0 + 370, cy - 10), due, get_font("sans", 13, 400), C["fg"], anchor="lm")
        draw_badge(draw, x0 + 370, cy + 4, st, kind=sk, height=22, font_size=11)
        pct = done_n / tot_n
        draw_progress_bar(draw, (x0 + 500, cy - 10, x0 + 620, cy), pct, fill_color=C["success"] if pct >= 0.99 else C["primary"])
        draw_text(draw, (x0 + 628, cy - 5), f"{done_n}/{tot_n}", get_font("mono", 12, 600), C["fg"], anchor="lm")
        draw_text(draw, (x0 + 500, cy + 16), f"{int(pct*100)}% học sinh đạt", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")
        ry += 86
        draw.line((x0 + 20, ry, x0 + left_w - 20, ry), fill=C["border"], width=1)

    # Right Sheet: Giao bộ đề mới
    sx1 = x0 + left_w + 20
    sw = cw - left_w - 20
    draw_card(im, draw, (sx1, ty1, sx1 + sw, ty2), radius=12)
    draw_text(draw, (sx1 + 24, ty1 + 32), "Giao bộ đề mới", get_font("sans", 18, 700), C["fg"], anchor="lm")
    draw_text(draw, (sx1 + 24, ty1 + 56), "Chọn bộ đề đã hợp lệ và lớp nhận bài.", get_font("sans", 13, 400), C["muted_fg"], anchor="lm")
    draw.line((sx1, ty1 + 78, sx1 + sw, ty1 + 78), fill=C["border"], width=1)

    fy = ty1 + 104
    draw_text(draw, (sx1 + 24, fy), "1. Chọn bộ đề *", get_font("sans", 13, 600), C["fg"], anchor="lm")
    draw_input(draw, (sx1 + 24, fy + 16, sx1 + sw - 24, fy + 58), value="Bài 4: Vòng lặp for & range() (v1.1)", dropdown=True)

    fy += 82
    draw_text(draw, (sx1 + 24, fy), "2. Chọn lớp nhận bài *", get_font("sans", 13, 600), C["fg"], anchor="lm")
    draw_input(draw, (sx1 + 24, fy + 16, sx1 + sw - 24, fy + 58), value="Lớp 7A2 (15 học sinh)", dropdown=True)

    fy += 82
    draw_text(draw, (sx1 + 24, fy), "3. Hạn chót hoàn thành *", get_font("sans", 13, 600), C["fg"], anchor="lm")
    draw_input(draw, (sx1 + 24, fy + 16, sx1 + sw - 24, fy + 58), value="14/12/2026  ·  21:00 (UTC+7)", icon="calendar")

    # Summary preview box before confirming
    fy += 88
    draw.rounded_rectangle((sx1 + 24, fy, sx1 + sw - 24, fy + 150), radius=10, fill=C["bg"], outline=C["border"], width=1)
    draw_text(draw, (sx1 + 40, fy + 24), "Tóm tắt giao bài", get_font("sans", 14, 700), C["fg"], anchor="lm")
    summary_lines = [
        ("Phiên bản đóng băng:", "v1.1 (8 yêu cầu · 24 câu)"),
        ("Ngưỡng hoàn thành:", "Đạt ≥ 6 / 8 yêu cầu"),
        ("Thưởng mặc định:", "+80 học · +40 chiến đấu"),
        ("Ghi chú:", "Không đổi phiên bản sau khi giao."),
    ]
    sy = fy + 52
    for k, v in summary_lines:
        draw_text(draw, (sx1 + 40, sy), k, get_font("sans", 12, 400), C["muted_fg"], anchor="lm")
        draw_text(draw, (sx1 + sw - 40, sy), v, get_font("sans", 12, 600), C["fg"], anchor="rm")
        sy += 24

    # Warning box: confirmation dialog reminder
    fy += 168
    draw.rounded_rectangle((sx1 + 24, fy, sx1 + sw - 24, fy + 60), radius=8, fill=C["warning_bg"])
    draw_icon(draw, "alert", sx1 + 44, fy + 30, size=16, color=C["warning"])
    draw_text_fit(draw, sx1 + 64, fy + 21, sw - 104, "Bấm Giao bài sẽ mở hộp thoại xác nhận.", size=12, weight=600, fill=C["warning"])
    draw_text_fit(draw, sx1 + 64, fy + 40, sw - 104, "Học sinh lớp 7A2 sẽ thấy nhiệm vụ ngay trên đảo.", size=12, weight=400, fill=C["fg"])

    draw.line((sx1, ty2 - 76, sx1 + sw, ty2 - 76), fill=C["border"], width=1)
    draw_button(draw, (sx1 + 24, ty2 - 58, sx1 + sw - 24, ty2 - 18), "Xác nhận & Giao bộ đề", variant="primary", icon="send")

    save_screen(im, "WEB-ASSIGN")


# =====================================================================
# 8. WEB-CONTEST — Quản lý Contest (trực tiếp + đồng hồ máy chủ)
# =====================================================================
def render_web_contest():
    im, draw = new_canvas()
    draw_sidebar(im, draw, "contest")
    draw_page_header(
        draw,
        "Lớp 7A1  /  Contest",
        "Đấu trường Vòng lặp Python",
        "Theo dõi tiến độ trực tiếp (polling 3 giây/lần) · Điểm không tính tốc độ.",
        actions=[
            {"label": "Tạo contest mới", "variant": "secondary", "icon": "plus", "w": 164},
            {"label": "Đóng contest ngay", "variant": "destructive", "icon": "lock", "w": 182},
        ],
    )

    x0 = SIDEBAR_W + 32
    cw = W - x0 - 32

    # Top 3 status cards (Server Clock + Live Progress + Scoring Formula)
    cy1, cy2 = 114, 242
    gap = 18
    c1w, c2w = 340, 360
    c3w = cw - c1w - c2w - gap * 2

    # Card 1: Server Clock & State
    draw_card(im, draw, (x0, cy1, x0 + c1w, cy2))
    draw_badge(draw, x0 + 20, cy1 + 18, "Đang mở (Open)", kind="success", icon="dot")
    draw_text(draw, (x0 + 20, cy1 + 74), "14 : 32", get_font("mono", 36, 700), C["fg"], anchor="lm")
    draw_text(draw, (x0 + 20, cy1 + 108), "Đồng hồ máy chủ · Tự động chốt khi 00:00", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")

    # Card 2: Class Progress
    x2 = x0 + c1w + gap
    draw_card(im, draw, (x2, cy1, x2 + c2w, cy2))
    draw_text(draw, (x2 + 20, cy1 + 26), "Tiến độ lớp 7A1 (14 học sinh)", get_font("sans", 14, 700), C["fg"], anchor="lm")
    draw_text(draw, (x2 + 20, cy1 + 58), "11 đang làm  ·  3 đã nộp  ·  0 chưa vào", get_font("sans", 13, 600), C["primary"], anchor="lm")
    draw_progress_bar(draw, (x2 + 20, cy1 + 80, x2 + c2w - 20, cy1 + 92), 14 / 14, fill_color=C["primary"])
    draw_text(draw, (x2 + 20, cy1 + 110), "Cập nhật từ máy chủ: 2 giây trước", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")

    # Card 3: Transparent Formula + Close warning
    x3 = x2 + c2w + gap
    draw_card(im, draw, (x3, cy1, x3 + c3w, cy2), fill=C["stat_1"])
    draw_text(draw, (x3 + 20, cy1 + 26), "Công thức tính điểm minh bạch", get_font("sans", 14, 700), C["accent_fg"], anchor="lm")
    draw_text(draw, (x3 + 20, cy1 + 56), "10 × đạt ngay + 6 × sau sửa + máu (0–10) + 20 thắng", get_font("mono", 12, 600), C["fg"], anchor="lm")
    draw_text(draw, (x3 + 20, cy1 + 82), "• Không cộng điểm tốc độ. Đóng contest sẽ tự chốt", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")
    draw_text(draw, (x3 + 20, cy1 + 102), "  (Finalized) và phát huy hiệu Top 3 tự động.", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")

    # Main Leaderboard Card
    ty1, ty2 = 262, 868
    draw_card(im, draw, (x0, ty1, x0 + cw, ty2))
    draw_text(draw, (x0 + 22, ty1 + 28), "Bảng xếp hạng Contest trực tiếp — Lớp 7A1", get_font("sans", 17, 700), C["fg"], anchor="lm")
    draw_badge(draw, x0 + cw - 246, ty1 + 15, "Đề: Đấu trường Vòng lặp (v1.0)", kind="accent")

    cols = [
        (x0 + 20, 85, "Hạng"),
        (x0 + 115, 220, "Học sinh (dữ liệu giả)"),
        (x0 + 350, 120, "Trạng thái"),
        (x0 + 490, 110, "Đạt ngay"),
        (x0 + 615, 110, "Sau sửa"),
        (x0 + 740, 110, "Máu căn cứ"),
        (x0 + 865, 100, "Kết quả trận"),
        (x0 + 990, 125, "Tổng điểm"),
    ]
    ry = draw_table_header(draw, x0, ty1 + 56, x0 + cw, cols)

    board = [
        ("Hạng 1", C["gold"], "Trần Gia Huy", "Đã nộp", "success", "9 / 10", "1 / 10", "90/100 (9đ)", "Thắng (+20)", "125 đ"),
        ("Hạng 2", C["silver"], "Nguyễn Minh An", "Đã nộp", "success", "8 / 10", "2 / 10", "80/100 (8đ)", "Thắng (+20)", "120 đ"),
        ("Hạng 3", C["bronze"], "Lê Khánh Linh", "Đã nộp", "success", "8 / 10", "1 / 10", "90/100 (9đ)", "Thắng (+20)", "115 đ"),
        ("#4", C["muted_fg"], "Đỗ Thảo Vy", "Đang làm", "info", "7 / 10", "1 / 10", "Đang đấu", "—", "76 đ*"),
        ("#5", C["muted_fg"], "Bùi Ngọc Hà", "Đang làm", "info", "6 / 10", "2 / 10", "Đang đấu", "—", "72 đ*"),
        ("#6", C["muted_fg"], "Vũ Đức Anh", "Đang làm", "info", "5 / 10", "2 / 10", "Đang đấu", "—", "62 đ*"),
        ("#7", C["muted_fg"], "Phạm Hoàng Nam", "Đang làm", "info", "4 / 10", "1 / 10", "Đang đấu", "—", "46 đ*"),
    ]

    for rank, rcol, sname, st, sk, r1, r2, hp, res, pts in board:
        cy = ry + 33
        if rank.startswith("Hạng"):
            draw_icon(draw, "trophy", x0 + 28, cy, size=15, color=rcol)
            draw_text(draw, (x0 + 44, cy), rank, get_font("sans", 13, 700), rcol, anchor="lm")
        else:
            draw_text(draw, (x0 + 24, cy), rank, get_font("mono", 13, 600), rcol, anchor="lm")
        draw_text_fit(draw, x0 + 115, cy, 215, sname, size=14, weight=600, fill=C["fg"])
        draw_badge(draw, x0 + 350, cy - 13, st, kind=sk, icon="check" if sk == "success" else "clock")
        draw_text(draw, (x0 + 490, cy), r1, get_font("mono", 13, 600), C["success"], anchor="lm")
        draw_text(draw, (x0 + 615, cy), r2, get_font("mono", 13, 600), C["warning"], anchor="lm")
        draw_text(draw, (x0 + 740, cy), hp, get_font("mono", 13, 400), C["fg"], anchor="lm")
        draw_text(draw, (x0 + 865, cy), res, get_font("sans", 13, 600 if "Thắng" in res else 400), C["success"] if "Thắng" in res else C["muted_fg"], anchor="lm")
        draw_text(draw, (x0 + 990, cy), pts, get_font("mono", 15, 700), C["fg"], anchor="lm")
        ry += 66
        draw.line((x0 + 20, ry, x0 + cw - 20, ry), fill=C["border"], width=1)

    draw_text(draw, (x0 + 22, ty2 - 26), "* Điểm tạm tính đến câu cuối cùng học sinh đã nộp. Học sinh vắng hôm nay sẽ thấy thẻ 'Làm bù — không tính xếp hạng contest'.", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")

    save_screen(im, "WEB-CONTEST")


# =====================================================================
# 9. WEB-REPORTS — Báo cáo (Ma trận HS × Yêu cầu + Top hay sai + Thưởng + Xuất)
# =====================================================================
def render_web_reports():
    im, draw = new_canvas()
    draw_sidebar(im, draw, "reports")
    draw_page_header(
        draw,
        "Báo cáo  /  Lớp 7A1",
        "Báo cáo học tập & Contest — Lớp 7A1",
        "Bộ đề: Bài 4 — Vòng lặp for & range() (v1.1) · Đã nộp 14/14 học sinh.",
        actions=[
            {"label": "Xuất CSV", "variant": "secondary", "icon": "download", "w": 124},
            {"label": "Xuất Excel (.xlsx)", "variant": "primary", "icon": "download", "w": 176},
        ],
    )

    x0 = SIDEBAR_W + 32
    cw = W - x0 - 32

    # Top Card: Ma trận Học sinh × Yêu cầu (UX_SPEC §3.1 & UI_STYLE_GUIDE §8)
    my1, my2 = 112, 548
    draw_card(im, draw, (x0, my1, x0 + cw, my2))
    draw_text(draw, (x0 + 22, my1 + 26), "Ma trận Học sinh × Yêu cầu kiến thức", get_font("sans", 17, 700), C["fg"], anchor="lm")

    # Legend (icon + text — never color alone)
    lx = x0 + 420
    lx += draw_badge(draw, lx, my1 + 13, "Đạt ngay", kind="success", icon="check") + 10
    lx += draw_badge(draw, lx, my1 + 13, "Sau sửa", kind="warning", icon="refresh") + 10
    lx += draw_badge(draw, lx, my1 + 13, "Chưa đạt", kind="destructive", icon="x") + 10
    draw_badge(draw, lx, my1 + 13, "Chưa làm", kind="neutral", icon="dash")

    # Filter dropdowns
    draw_input(draw, (x0 + cw - 240, my1 + 10, x0 + cw - 18, my1 + 44), value="Lớp 7A1 · Bài 4 (v1.1)", dropdown=True)

    # Matrix header
    m_cols = [
        (x0 + 20, 185, "Học sinh (dữ liệu giả)"),
        (x0 + 215, 130, "YC1: Cú pháp for"),
        (x0 + 355, 130, "YC2: range(n)"),
        (x0 + 495, 130, "YC3: range(a,b,s)"),
        (x0 + 635, 130, "YC4: Biến đếm"),
        (x0 + 775, 130, "YC5: Cộng dồn"),
        (x0 + 915, 110, "Kết quả học"),
        (x0 + 1030, 95, "Thưởng"),
    ]
    ry = draw_table_header(draw, x0, my1 + 54, x0 + cw, m_cols, h=42)

    # Cell codes: P=Đạt, F=Sau sửa, X=Chưa, N=Chưa làm
    cell_cfg = {
        "P": ("Đạt", "success", "check"),
        "F": ("Sau sửa", "warning", "refresh"),
        "X": ("Chưa", "destructive", "x"),
        "N": ("Chưa làm", "neutral", "dash"),
    }

    matrix = [
        ("Nguyễn Minh An", ["P", "P", "P", "P", "F"], "8/8 Đạt", "+120 VL"),
        ("Trần Gia Huy", ["P", "P", "P", "P", "P"], "8/8 Đạt", "+120 VL"),
        ("Lê Khánh Linh", ["P", "P", "F", "P", "P"], "8/8 Đạt", "+120 VL"),
        ("Đỗ Thảo Vy", ["P", "F", "F", "P", "X"], "7/8 Đạt", "+120 VL"),
        ("Bùi Ngọc Hà", ["P", "P", "X", "F", "X"], "5/8 Chưa", "+0 VL"),
        ("Phạm Hoàng Nam", ["F", "X", "X", "F", "N"], "4/8 Chưa", "+0 VL"),
    ]

    for sname, vals, res, rew in matrix:
        cy = ry + 28
        draw_text_fit(draw, x0 + 20, cy, 185, sname, size=14, weight=600, fill=C["fg"])
        for idx, code in enumerate(vals):
            lbl, kind, ic = cell_cfg[code]
            cx = x0 + 215 + idx * 140
            draw_badge(draw, cx, cy - 13, lbl, kind=kind, icon=ic, height=26, font_size=12)
        is_pass = "Đạt" in res
        draw_text(draw, (x0 + 915, cy), res, get_font("mono", 13, 700), C["success"] if is_pass else C["destructive"], anchor="lm")
        draw_text(draw, (x0 + 1030, cy), rew, get_font("mono", 13, 600), C["fg"], anchor="lm")
        ry += 56
        draw.line((x0 + 20, ry, x0 + cw - 20, ry), fill=C["border"], width=1)

    # Bottom 2-column grid: Left = Top Yêu cầu hay sai nhất, Right = Bảng Contest & Thưởng đã phát
    by1, by2 = 566, 868
    left_w = 540
    draw_card(im, draw, (x0, by1, x0 + left_w, by2))
    draw_text(draw, (x0 + 22, by1 + 26), "Yêu cầu hay sai nhất (Lớp 7A1)", get_font("sans", 16, 700), C["fg"], anchor="lm")
    draw_text(draw, (x0 + 22, by1 + 48), "Gợi ý nội dung cần ôn tập lại trên lớp trong tiết tới.", get_font("sans", 12, 400), C["muted_fg"], anchor="lm")

    hard_reqs = [
        ("YC3 · range(start, stop, step) bước nhảy âm", "6 / 14 HS sai lần đầu (43%)", 0.43, C["destructive"]),
        ("YC5 · Biến tích lũy cộng dồn trong vòng lặp", "5 / 14 HS sai lần đầu (36%)", 0.36, C["warning"]),
        ("YC2 · Giới hạn trên không bao gồm stop", "3 / 14 HS sai lần đầu (21%)", 0.21, C["info"]),
    ]
    hy = by1 + 78
    for rtitle, rsub, pct, barc in hard_reqs:
        draw_text_fit(draw, x0 + 22, hy, left_w - 44, rtitle, size=14, weight=600, fill=C["fg"])
        draw_text(draw, (x0 + left_w - 22, hy + 22), rsub, get_font("sans", 12, 600), barc, anchor="rm")
        draw_progress_bar(draw, (x0 + 22, hy + 18, x0 + left_w - 210, hy + 28), pct, fill_color=barc)
        hy += 66

    # Right card: Bảng Contest & Thưởng đã phát
    rx1 = x0 + left_w + 18
    rw = cw - left_w - 18
    draw_card(im, draw, (rx1, by1, rx1 + rw, by2))
    draw_text(draw, (rx1 + 22, by1 + 26), "Thưởng & Huy hiệu Contest đã phát", get_font("sans", 16, 700), C["fg"], anchor="lm")
    draw_button(draw, (rx1 + rw - 126, by1 + 12, rx1 + rw - 18, by1 + 44), "Xuất bảng", variant="secondary", icon="download", font_size=12)

    r_cols = [
        (rx1 + 20, 175, "Học sinh"),
        (rx1 + 205, 100, "Hạng Contest"),
        (rx1 + 315, 130, "Huy hiệu"),
        (rx1 + 455, 110, "Tổng vật liệu"),
    ]
    ry2 = draw_table_header(draw, rx1, by1 + 54, rx1 + rw, r_cols, h=38)

    rewards = [
        ("Trần Gia Huy", "Hạng 1", "Vàng (Hạng 1)", "warning", "+220 VL"),
        ("Nguyễn Minh An", "Hạng 2", "Bạc (Hạng 2)", "neutral", "+190 VL"),
        ("Lê Khánh Linh", "Hạng 3", "Đồng (Hạng 3)", "warning", "+170 VL"),
        ("Đỗ Thảo Vy", "#4", "Hoàn thành", "success", "+120 VL"),
    ]
    for sname, rk, badge, bkind, mat in rewards:
        cy = ry2 + 25
        draw_text_fit(draw, rx1 + 20, cy, 170, sname, size=13, weight=600, fill=C["fg"])
        draw_text(draw, (rx1 + 205, cy), rk, get_font("mono", 13, 700), C["fg"], anchor="lm")
        draw_badge(draw, rx1 + 315, cy - 12, badge, kind=bkind, icon="trophy" if "Hạng" in badge else "check", height=24, font_size=11)
        draw_text(draw, (rx1 + 455, cy), mat, get_font("mono", 13, 700), C["primary"], anchor="lm")
        ry2 += 50
        draw.line((rx1 + 20, ry2, rx1 + rw - 20, ry2), fill=C["border"], width=1)

    save_screen(im, "WEB-REPORTS")


def main():
    render_web_login()
    render_web_home()
    render_web_classes()
    render_web_class_students()
    render_web_sets()
    render_web_import()
    render_web_assign()
    render_web_contest()
    render_web_reports()
    print("Done rendering all 9 Lo 3 web teacher mockups.")


if __name__ == "__main__":
    main()
