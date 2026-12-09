# -*- coding: utf-8 -*-
"""
T-142 Lô 2 — Render 18 ảnh mockup màn hình game còn lại (1920x1080, WebP) cho Đảo Tri Thức:
  1.  SCR-BOOT.webp
  2.  SCR-LOGIN.webp (kèm trạng thái sai PIN)
  3.  OVL-ISLAND-NAME.webp (trên nền SCR-REGION)
  4.  SCR-VISIT.webp
  5.  PNL-BUILD.webp (trên nền đảo có lưới preview xây dựng)
  6.  PNL-UPGRADE.webp (trên nền SCR-ISLAND, trạng thái khóa thiếu vật liệu)
  7.  SCR-MISSIONS.webp
  8.  SCR-MISSION-PREVIEW.webp
  9.  PNL-UNIT-UPGRADE.webp (trên nền SCR-PVE)
  10. SCR-RESULT.webp (tách riêng Kết quả học & Kết quả trận)
  11. SCR-CONTEST.webp
  12. OVL-REWARD.webp (trên nền SCR-RESULT)
  13. OVL-CONFIRM.webp (trên nền SCR-PVE)
  14. OVL-TOAST.webp (trên nền SCR-ISLAND)
  15. OVL-RECONNECT.webp (trên nền SCR-PVE)
  16. OVL-SETTINGS.webp (trên nền SCR-ISLAND)
  17. OVL-CREDITS.webp (trên nền SCR-ISLAND)
  18. OVL-TUTORIAL.webp (trên nền SCR-REGION có spotlight)

Dùng lại bảng màu, font OFL (đọc qua biến môi trường DTT_FONT_DIR) và thành phần UI
từ render_lo1.py (UI-01 Free Casual GUI + UI-02 Kenney UI Pack CC0).
Tuyệt đối không vẽ PvP hay nút Đánh boss / Thách đấu (P-15).
"""

import math
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

# Import shared UI primitives and cutouts from render_lo1.py
SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

import render_lo1 as lo1  # noqa: E402
from render_lo1 import (  # noqa: E402
    ROOT,
    OUT_DIR,
    C,
    get_font,
    fit_font,
    load_bg,
    extract_beige_cutout,
    make_gradient_rect,
    draw_shadow,
    draw_panel,
    draw_button,
    draw_chip,
    draw_icon_btn,
    draw_outlined_text,
    draw_progress_bar,
    ic_play,
    ic_up_arrow,
    ic_lock,
    ic_spinner,
    ic_check,
    ic_cross,
    ic_pause,
    ic_sound,
    ic_gear,
    ic_exit,
    ic_sword,
    ic_shield,
    ic_info,
    ic_hammer,
    ic_scroll,
    ic_trophy,
    ic_back,
    IC_MATERIAL,
    IC_REINFORCE,
    PORT_ARCHER,
    PORT_CANNON,
    PORT_FROST,
    AVATAR_ROBOT,
    BLD_WORKSHOP_L2,
    TROPHY_GOLD,
    TROPHY_SILVER,
    TROPHY_BRONZE,
)

# --- Additional T-141 cutouts for Lô 2 ---
print("Loading additional T-141 cutouts for Lô 2...")
BLD_BARRACKS_L2 = extract_beige_cutout("docs/art/concepts/3d/BLD/BLD-BARRACKS.webp", (0.33, 0.12, 0.61, 0.84), out_size=(260, 210), tol=44)
BLD_STORAGE_L1 = extract_beige_cutout("docs/art/concepts/3d/BLD/BLD-STORAGE.webp", (0.04, 0.15, 0.34, 0.82), out_size=(150, 120), tol=44)
BLD_WORKSHOP_L1 = extract_beige_cutout("docs/art/concepts/3d/BLD/BLD-WORKSHOP.webp", (0.04, 0.15, 0.34, 0.82), out_size=(150, 120), tol=46)
BLD_BARRACKS_L1 = extract_beige_cutout("docs/art/concepts/3d/BLD/BLD-BARRACKS.webp", (0.04, 0.16, 0.33, 0.84), out_size=(150, 120), tol=44)
BLD_TOWNHALL_L4 = extract_beige_cutout("docs/art/concepts/3d/BLD/BLD-TOWNHALL.webp", (0.64, 0.06, 0.96, 0.86), out_size=(150, 120), tol=44)
BLD_WATCHTOWER = extract_beige_cutout("docs/art/concepts/3d/BLD/BLD-KIT-DECOR.webp", (0.36, 0.04, 0.63, 0.48), out_size=(140, 115), tol=44)
BLD_DOCK = extract_beige_cutout("docs/art/concepts/3d/BLD/BLD-KIT-DECOR.webp", (0.04, 0.05, 0.36, 0.48), out_size=(150, 115), tol=44)
BLD_TREE = extract_beige_cutout("docs/art/concepts/3d/BLD/BLD-KIT-DECOR.webp", (0.36, 0.50, 0.63, 0.95), out_size=(140, 115), tol=44)
TROPHY_GOLD_LG = extract_beige_cutout("docs/art/concepts/3d/PROP/PROP-BADGES.webp", (0.16, 0.08, 0.39, 0.55), out_size=(124, 124))
IC_MATERIAL_LG = extract_beige_cutout("docs/art/concepts/3d/PROP/ICON-ITEMS.webp", (0.04, 0.14, 0.50, 0.86), out_size=(84, 84))


# --- Extra Lô 2 helpers ---
def save_webp(canvas, name):
    out = OUT_DIR / name
    canvas.convert("RGB").save(out, "WEBP", quality=92)
    print(f"Saved: {out} {out.stat().st_size} bytes")


def load_ui_bg(filename, blur=0, scrim_alpha=0):
    p = OUT_DIR / filename
    im = Image.open(p).convert("RGBA").resize((1920, 1080), Image.Resampling.LANCZOS)
    if blur > 0:
        im = im.filter(ImageFilter.GaussianBlur(blur))
    if scrim_alpha > 0:
        scrim = Image.new("RGBA", (1920, 1080), (5, 11, 24, scrim_alpha))
        im.alpha_composite(scrim)
    return im


def load_scene_scrim(rel_path, blur=4, scrim_alpha=135):
    im = load_bg(rel_path, (1920, 1080))
    if blur > 0:
        im = im.filter(ImageFilter.GaussianBlur(blur))
    if scrim_alpha > 0:
        scrim = Image.new("RGBA", (1920, 1080), (5, 11, 24, scrim_alpha))
        im.alpha_composite(scrim)
    return im


def draw_text_centered(draw, cx, y, text, font, fill, stroke_w=0, stroke_fill=(11, 26, 54)):
    bb = draw.textbbox((0, 0), text, font=font)
    tw = bb[2] - bb[0]
    if stroke_w > 0:
        draw.text((cx - tw // 2, y), text, font=font, fill=(*fill, 255), stroke_width=stroke_w, stroke_fill=(*stroke_fill, 255))
    else:
        draw.text((cx - tw // 2, y), text, font=font, fill=(*fill, 255))


def draw_text_wrapped(draw, x, y, max_w, text, font, fill, line_spacing=8):
    words = text.split(" ")
    lines = []
    cur = ""
    for w in words:
        test = (cur + " " + w).strip()
        bb = draw.textbbox((0, 0), test, font=font)
        if (bb[2] - bb[0]) <= max_w or not cur:
            cur = test
        else:
            lines.append(cur)
            cur = w
    if cur:
        lines.append(cur)
    cy = y
    for line in lines:
        draw.text((x, cy), line, font=font, fill=(*fill, 255))
        bb = draw.textbbox((0, 0), line, font=font)
        cy += (bb[3] - bb[1]) + line_spacing
    return cy


def draw_input_box(canvas, box, value, placeholder=False, focused=False, error=False, right_icon_fn=None):
    x0, y0, x1, y1 = [int(v) for v in box]
    h = y1 - y0
    d = ImageDraw.Draw(canvas)
    bd = C["error_border"] if error else (C["highlight"] if focused else C["border_light"])
    bw = 3 if (focused or error) else 2
    d.rounded_rectangle([x0, y0, x1, y1], radius=14, fill=(*C["panel_inset"], 245), outline=(*bd, 255), width=bw)
    f = get_font("body", 22, 500)
    col = C["text_disabled"] if placeholder else C["text"]
    bb = d.textbbox((0, 0), value, font=f)
    d.text((x0 + 20, y0 + (h - (bb[3] - bb[1])) // 2 - bb[1]), value, font=f, fill=(*col, 255))
    if right_icon_fn:
        right_icon_fn(d, x1 - 30, (y0 + y1) // 2, C["text_muted"])


def draw_toggle(d, x, y, on=True):
    w, h = 68, 36
    bg = C["success"] if on else C["disabled_bg"]
    bd = C["success_border"] if on else C["border_light"]
    d.rounded_rectangle([x, y, x + w, y + h], radius=h // 2, fill=(*bg, 255), outline=(*bd, 230), width=2)
    kx = x + w - h + 4 if on else x + 4
    d.ellipse([kx, y + 4, kx + h - 8, y + h - 4], fill=(255, 255, 255, 255))


def draw_slider(d, x0, y, x1, ratio):
    h = 12
    d.rounded_rectangle([x0, y, x1, y + h], radius=6, fill=(*C["panel_bg_deep"], 255), outline=(*C["border_light"], 170), width=1)
    fx = int(x0 + (x1 - x0) * ratio)
    d.rounded_rectangle([x0, y, max(x0 + h, fx), y + h], radius=6, fill=(*C["primary"], 255))
    d.ellipse([fx - 13, y + h // 2 - 13, fx + 13, y + h // 2 + 13], fill=(*C["primary_top"], 255), outline=(*C["on_primary"], 255), width=2)


def draw_dropdown(canvas, box, text):
    x0, y0, x1, y1 = [int(v) for v in box]
    h = y1 - y0
    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle([x0, y0, x1, y1], radius=12, fill=(*C["panel_inset"], 245), outline=(*C["border_light"], 200), width=2)
    f = get_font("body", 20, 600)
    bb = d.textbbox((0, 0), text, font=f)
    d.text((x0 + 18, y0 + (h - (bb[3] - bb[1])) // 2 - bb[1]), text, font=f, fill=(*C["text"], 255))
    # Down chevron
    cx, cy = x1 - 26, (y0 + y1) // 2
    d.polygon([(cx - 8, cy - 4), (cx + 8, cy - 4), (cx, cy + 6)], fill=(*C["text_muted"], 255))


def ic_eye(d, cx, cy, col):
    d.arc([cx - 12, cy - 8, cx + 12, cy + 8], 180, 360, fill=(*col, 255), width=2)
    d.arc([cx - 12, cy - 8, cx + 12, cy + 8], 0, 180, fill=(*col, 255), width=2)
    d.ellipse([cx - 4, cy - 4, cx + 4, cy + 4], fill=(*col, 255))


def ic_wifi_off(d, cx, cy, col):
    d.arc([cx - 26, cy - 18, cx + 26, cy + 28], 215, 325, fill=(*col, 255), width=5)
    d.arc([cx - 17, cy - 9, cx + 17, cy + 20], 215, 325, fill=(*col, 255), width=5)
    d.ellipse([cx - 4, cy + 8, cx + 4, cy + 16], fill=(*col, 255))
    d.line([(cx - 22, cy - 18), (cx + 22, cy + 20)], fill=(*C["error_border"], 255), width=5)


def ic_rotate(d, cx, cy, col):
    d.arc([cx - 10, cy - 10, cx + 10, cy + 10], 40, 320, fill=(*col, 255), width=3)
    d.polygon([(cx + 10, cy - 9), (cx + 3, cy - 11), (cx + 9, cy - 2)], fill=(*col, 255))


def ic_star(d, cx, cy, r, filled=True):
    pts = []
    for i in range(10):
        ang = math.radians(-90 + i * 36)
        rr = r if i % 2 == 0 else r * 0.45
        pts.append((cx + math.cos(ang) * rr, cy + math.sin(ang) * rr))
    col = C["primary"] if filled else C["disabled_bg"]
    out = C["border_gold_hi"] if filled else C["border_light"]
    d.polygon(pts, fill=(*col, 255), outline=(*out, 255))


# ==============================================================================
# 1. SCR-BOOT.webp — Khởi động & kiểm tra phiên bản
# ==============================================================================
def render_scr_boot():
    canvas = load_scene_scrim("docs/art/concepts/3d/KEY/KEY-ISLAND.webp", blur=5, scrim_alpha=125)
    d = ImageDraw.Draw(canvas)

    # Central title emblem panel
    draw_panel(canvas, (490, 210, 1430, 820), radius=30, alpha=238, gold_border=True)

    # Robot emblem badge on top
    cx, cy = 960, 336
    d.ellipse([cx - 72, cy - 72, cx + 72, cy + 72], fill=(*C["border_gold"], 255))
    d.ellipse([cx - 66, cy - 66, cx + 66, cy + 66], fill=(22, 56, 108, 255))
    av = AVATAR_ROBOT.resize((124, 124), Image.Resampling.LANCZOS)
    mask = Image.new("L", (124, 124), 0)
    ImageDraw.Draw(mask).ellipse([0, 0, 124, 124], fill=255)
    canvas.paste(av, (cx - 62, cy - 62), mask)

    draw_text_centered(d, 960, 434, "ĐẢO TRI THỨC", get_font("display", 78, 800), C["text_accent"], stroke_w=5, stroke_fill=C["on_primary"])
    draw_text_centered(d, 960, 526, "Học Python · Bảo vệ pháo đài · Xây dựng hòn đảo của em", get_font("body", 24, 600), C["text_muted"])

    # Loading progress bar with label above (zero overlap)
    d.text((620, 622), "Đang kiểm tra phiên bản và kết nối máy chủ…", font=get_font("body", 20, 600), fill=(*C["text"], 255))
    draw_progress_bar(canvas, (620, 662, 1300, 692), 0.72, C["primary"], "72%", label_pos="inside")

    # Subtle tip pill
    draw_chip(canvas, (650, 728, 1270, 774), "Mẹo: Trả lời đúng câu hỏi Python để nhận thêm tiếp viện!", icon_fn=ic_info, bg_col=(*C["panel_bg_deep"], 235), border_col=(*C["border_light"], 180), font_size=18)

    # Footer version
    d.text((40, 1034), "Phiên bản v0.1.0-alpha · Phòng máy THCS", font=get_font("body", 17, 500), fill=(*C["text_muted"], 220))
    save_webp(canvas, "SCR-BOOT.webp")


# ==============================================================================
# 2. SCR-LOGIN.webp — Đăng nhập (+ trạng thái sai PIN)
# ==============================================================================
def render_scr_login():
    canvas = load_scene_scrim("docs/art/concepts/brief/Q3-3-ban-do-16-dao.webp", blur=5, scrim_alpha=130)
    d = ImageDraw.Draw(canvas)

    # Top logo
    draw_text_centered(d, 960, 72, "ĐẢO TRI THỨC", get_font("display", 68, 800), C["text_accent"], stroke_w=5, stroke_fill=C["on_primary"])
    draw_text_centered(d, 960, 152, "Đăng nhập bằng tài khoản thầy cô đã phát", get_font("body", 22, 600), C["text"])

    # Main login card
    px0, py0, px1, py1 = 610, 212, 1310, 892
    draw_panel(canvas, (px0, py0, px1, py1), radius=26, alpha=244, gold_border=True, header_h=68)
    draw_text_centered(d, 960, py0 + 20, "ĐĂNG NHẬP", get_font("display", 32, 800), C["text_accent"])

    # Username field
    d.text((px0 + 48, py0 + 100), "Tên đăng nhập", font=get_font("body", 20, 600), fill=(*C["text_muted"], 255))
    draw_input_box(canvas, (px0 + 48, py0 + 134, px1 - 48, py0 + 196), "an.nm.7a1", focused=False)

    # Password / PIN field (error highlight)
    d.text((px0 + 48, py0 + 220), "Mật khẩu / Mã PIN", font=get_font("body", 20, 600), fill=(*C["text_muted"], 255))
    draw_input_box(canvas, (px0 + 48, py0 + 254, px1 - 48, py0 + 316), "••••••••", error=True, right_icon_fn=ic_eye)

    # Error feedback banner (login.error.invalid from UX_SPEC §4.6)
    ex0, ey0, ex1, ey1 = px0 + 48, py0 + 340, px1 - 48, py0 + 430
    d.rounded_rectangle([ex0, ey0, ex1, ey1], radius=14, fill=(*C["error_bg"], 245), outline=(*C["error_border"], 255), width=2)
    d.ellipse([ex0 + 18, ey0 + 23, ex0 + 60, ey0 + 65], fill=(*C["error"], 255))
    ic_cross(d, ex0 + 39, ey0 + 44, C["text"])
    draw_text_wrapped(d, ex0 + 76, ey0 + 18, (ex1 - ex0) - 96, "Tên đăng nhập hoặc mật khẩu chưa đúng. Em kiểm tra lại nhé.", get_font("body", 19, 600), (255, 232, 232), line_spacing=6)

    # Primary CTA
    draw_button(canvas, (px0 + 48, py0 + 460, px1 - 48, py0 + 534), "VÀO ĐẢO", style="primary", font_size=30, icon_fn=ic_play, radius=18)

    # Helper note (no self-service password reset per UX_SPEC §1.2)
    d.rounded_rectangle([px0 + 48, py0 + 562, px1 - 48, py0 + 634], radius=14, fill=(*C["panel_bg_deep"], 210), outline=(*C["border_light"], 140), width=1)
    ic_info(d, px0 + 76, py0 + 598, C["info"])
    d.text((px0 + 100, py0 + 586), "Quên mật khẩu hoặc mã PIN? Hỏi thầy cô để đặt lại giúp em nhé.", font=get_font("body", 16, 500), fill=(*C["text_muted"], 255))

    d.text((40, 1034), "Phiên bản v0.1.0-alpha · Nhấn Enter để đăng nhập", font=get_font("body", 17, 500), fill=(*C["text_muted"], 220))
    save_webp(canvas, "SCR-LOGIN.webp")


# ==============================================================================
# 3. OVL-ISLAND-NAME.webp — Đặt tên đảo lần đầu (overlay trên SCR-REGION)
# ==============================================================================
def render_ovl_island_name():
    canvas = load_ui_bg("SCR-REGION.webp", blur=3, scrim_alpha=155)
    d = ImageDraw.Draw(canvas)

    px0, py0, px1, py1 = 590, 260, 1330, 800
    draw_panel(canvas, (px0, py0, px1, py1), radius=26, alpha=248, gold_border=True, header_h=72)
    draw_text_centered(d, 960, py0 + 20, "ĐẶT TÊN CHO ĐẢO CỦA EM", get_font("display", 32, 800), C["text_accent"])

    draw_text_wrapped(
        d, px0 + 48, py0 + 102, (px1 - px0) - 96,
        "Chào mừng Nguyễn Minh An đến với vùng biển lớp 7A1! Hãy đặt một cái tên thật hay cho hòn đảo đầu tiên của em.",
        get_font("body", 21, 500), C["text"], line_spacing=8
    )

    d.text((px0 + 48, py0 + 196), "Tên đảo (3–24 ký tự)", font=get_font("body", 19, 600), fill=(*C["text_muted"], 255))
    draw_input_box(canvas, (px0 + 48, py0 + 230, px1 - 48, py0 + 296), "Đảo của An", focused=True)

    # Hint row
    ic_info(d, px0 + 62, py0 + 328, C["info"])
    d.text((px0 + 84, py0 + 315), "Tên đảo hiển thị trên bản đồ lớp. Giữ tên lịch sự, dễ nhớ nhé.", font=get_font("body", 17, 500), fill=(*C["text_muted"], 255))
    d.text((px1 - 110, py0 + 315), "10 / 24", font=get_font("code", 16, 600), fill=(*C["highlight"], 255))

    # Preview tag chip
    d.rounded_rectangle([px0 + 48, py0 + 362, px1 - 48, py0 + 422], radius=14, fill=(*C["panel_bg_deep"], 230), outline=(*C["border_gold"], 190), width=2)
    d.text((px0 + 70, py0 + 378), "Xem trước nhãn đảo:", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))
    d.text((px0 + 278, py0 + 374), "Đảo của An  ·  Nguyễn Minh An", font=get_font("display", 22, 750), fill=(*C["text_accent"], 255))

    draw_button(canvas, (px0 + 140, py0 + 448, px1 - 140, py0 + 516), "LƯU TÊN ĐẢO", style="primary", font_size=28, icon_fn=ic_check, radius=18)
    save_webp(canvas, "OVL-ISLAND-NAME.webp")


# ==============================================================================
# 4. SCR-VISIT.webp — Thăm đảo bạn (chỉ xem, KHÔNG có menu xây / chip tài nguyên)
# ==============================================================================
def render_scr_visit():
    canvas = load_bg("docs/art/concepts/3d/KEY/KEY-ISLAND.webp", (1920, 1080))
    d = ImageDraw.Draw(canvas)

    # Top center visit banner
    draw_panel(canvas, (560, 24, 1360, 96), radius=22, alpha=244, gold_border=True)
    draw_text_centered(d, 960, 44, "Em đang xem đảo của Trần Gia Huy (Chỉ xem)", get_font("display", 26, 750), C["text_accent"])

    # Top left: Back to map button
    draw_button(canvas, (32, 30, 250, 92), "VỀ BẢN ĐỒ", style="secondary", font_size=23, icon_fn=ic_back, radius=16)

    # Top right: Sound & Settings only (NO material chip of friend per UX_SPEC §1.7!)
    draw_icon_btn(canvas, 1784, 60, 58, ic_sound)
    draw_icon_btn(canvas, 1856, 60, 58, ic_gear)

    # Right compact public info card (NO build menu, NO answers)
    px0, py0, px1, py1 = 1430, 124, 1888, 636
    draw_panel(canvas, (px0, py0, px1, py1), radius=24, alpha=242, gold_border=True, header_h=62)
    d.text((px0 + 26, py0 + 18), "THÔNG TIN ĐẢO BẠN", font=get_font("display", 25, 800), fill=(*C["text_accent"], 255))

    # Avatar + Name
    av_cx, av_cy, av_r = px0 + 68, py0 + 124, 38
    d.ellipse([av_cx - av_r - 3, av_cy - av_r - 3, av_cx + av_r + 3, av_cy + av_r + 3], fill=(*C["border_gold"], 255))
    d.ellipse([av_cx - av_r, av_cy - av_r, av_cx + av_r, av_cy + av_r], fill=(22, 56, 108, 255))
    av_im = AVATAR_ROBOT.resize((av_r * 2, av_r * 2), Image.Resampling.LANCZOS)
    av_mask = Image.new("L", (av_r * 2, av_r * 2), 0)
    ImageDraw.Draw(av_mask).ellipse([0, 0, av_r * 2, av_r * 2], fill=255)
    canvas.paste(av_im, (av_cx - av_r, av_cy - av_r), av_mask)

    d.text((px0 + 122, py0 + 90), "Trần Gia Huy", font=get_font("display", 27, 800), fill=(*C["text"], 255))
    d.text((px0 + 122, py0 + 126), "Đảo Rồng · Lớp 7A1", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))

    # Rank + Completed stats
    d.rounded_rectangle([px0 + 24, py0 + 184, px1 - 24, py0 + 264], radius=14, fill=(*C["panel_inset"], 240), outline=(*C["border_light"], 160), width=2)
    d.text((px0 + 42, py0 + 198), "Xếp hạng lớp", font=get_font("body", 16, 500), fill=(*C["text_muted"], 255))
    d.text((px0 + 42, py0 + 224), "Hạng #1 · 420 điểm", font=get_font("display", 23, 750), fill=(*C["text_accent"], 255))
    canvas.alpha_composite(TROPHY_GOLD, (px1 - 78, py0 + 205))

    d.rounded_rectangle([px0 + 24, py0 + 280, px1 - 24, py0 + 356], radius=14, fill=(*C["panel_bg_deep"], 230), outline=(*C["border_light"], 140), width=1)
    d.text((px0 + 42, py0 + 294), "Hoạt động đã hoàn thành", font=get_font("body", 16, 500), fill=(*C["text_muted"], 255))
    d.text((px0 + 42, py0 + 320), "6 nhiệm vụ · 2 contest", font=get_font("body", 20, 700), fill=(*C["text"], 255))

    # Public Badges showcase
    d.text((px0 + 26, py0 + 376), "Huy hiệu đạt được", font=get_font("body", 18, 600), fill=(*C["text_muted"], 255))
    d.rounded_rectangle([px0 + 24, py0 + 408, px1 - 24, py0 + 486], radius=14, fill=(*C["panel_inset"], 230), outline=(*C["border_gold"], 180), width=2)
    canvas.alpha_composite(TROPHY_GOLD, (px0 + 40, py0 + 428))
    d.text((px0 + 88, py0 + 420), "Hạng 1 Contest", font=get_font("display", 20, 750), fill=(*C["text_accent"], 255))
    d.text((px0 + 88, py0 + 450), "Biến & Kiểu dữ liệu Python", font=get_font("body", 16, 500), fill=(*C["text_muted"], 255))

    save_webp(canvas, "SCR-VISIT.webp")


# ==============================================================================
# 5. PNL-BUILD.webp — Danh mục xây dựng + xem trước trên lưới đảo
# ==============================================================================
def render_pnl_build():
    canvas = load_bg("docs/art/concepts/3d/ENV/ENV-ISLAND.webp", (1920, 1080))
    d = ImageDraw.Draw(canvas)

    # Top Left HUD (matching SCR-ISLAND)
    draw_panel(canvas, (28, 24, 520, 126), radius=22, alpha=240, gold_border=True)
    av_cx, av_cy, av_r = 84, 75, 42
    d.ellipse([av_cx - av_r - 4, av_cy - av_r - 4, av_cx + av_r + 4, av_cy + av_r + 4], fill=(*C["border_gold"], 255))
    d.ellipse([av_cx - av_r, av_cy - av_r, av_cx + av_r, av_cy + av_r], fill=(22, 56, 108, 255))
    av_mask = Image.new("L", (av_r * 2, av_r * 2), 0)
    ImageDraw.Draw(av_mask).ellipse([0, 0, av_r * 2, av_r * 2], fill=255)
    canvas.paste(AVATAR_ROBOT.resize((av_r * 2, av_r * 2), Image.Resampling.LANCZOS), (av_cx - av_r, av_cy - av_r), av_mask)
    d.text((142, 32), "Đảo của An", font=get_font("display", 29, 800), fill=(*C["text"], 255))
    d.text((142, 68), "Cấp 4", font=get_font("display", 19, 750), fill=(*C["text_accent"], 255))
    draw_progress_bar(canvas, (142, 95, 496, 111), 0.80, C["primary"], "320 / 400 điểm", label_pos="above")

    # Preview status pill top-center
    draw_chip(canvas, (560, 38, 1030, 92), "CHẾ ĐỘ XEM TRƯỚC — Chọn ô trống để đặt", icon_fn=ic_info, bg_col=(*C["panel_bg_deep"], 242), border_col=(*C["highlight"], 230), font_size=19)

    # Top Right HUD
    draw_chip(canvas, (1390, 36, 1696, 98), "vật liệu", icon_img=IC_MATERIAL, accent_prefix="160", font_size=24)
    draw_icon_btn(canvas, 1744, 67, 58, ic_sound)
    draw_icon_btn(canvas, 1816, 67, 58, ic_gear)

    # Valid placement preview on island grass (green isometric diamond + ghost building)
    poly_ok = [(650, 490), (805, 425), (945, 488), (790, 558)]
    overlay = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    od.polygon(poly_ok, fill=(47, 168, 79, 105), outline=(91, 211, 107, 255), width=4)
    # Invalid tile indicator on path nearby (red)
    poly_bad = [(495, 585), (610, 535), (710, 580), (595, 632)]
    od.polygon(poly_bad, fill=(224, 72, 72, 95), outline=(255, 122, 122, 240), width=3)
    canvas.alpha_composite(overlay)

    # Ghost building preview on valid tile
    ghost_bld = BLD_STORAGE_L1.resize((180, 144), Image.Resampling.LANCZOS)
    canvas.alpha_composite(ghost_bld, (706, 378))

    # Valid status pill above preview
    draw_chip(canvas, (674, 326, 916, 368), "Đặt được (Xem trước)", icon_fn=lambda dr, x, y: ic_check(dr, x, y, C["success_border"]), bg_col=(*C["success_bg"], 245), border_col=(*C["success_border"], 255), font_size=17)
    # Invalid status pill on road
    draw_chip(canvas, (440, 640, 796, 680), "Không đặt được: Nằm trên đường", icon_fn=lambda dr, x, y: ic_cross(dr, x, y, C["error_border"]), bg_col=(*C["error_bg"], 240), border_col=(*C["error_border"], 255), font_size=15)

    # Right Panel: PNL-BUILD
    px0, py0, px1, py1 = 1300, 124, 1888, 1042
    draw_panel(canvas, (px0, py0, px1, py1), radius=24, alpha=246, gold_border=True, header_h=64)
    d.text((px0 + 26, py0 + 18), "XÂY DỰNG CÔNG TRÌNH", font=get_font("display", 27, 800), fill=(*C["text_accent"], 255))
    draw_icon_btn(canvas, px1 - 38, py0 + 36, 42, ic_cross, bg=(*C["panel_bg_deep"], 240), border=(*C["border_gold"], 220))

    # 2x3 Catalog grid
    items = [
        ("Kho chứa", "80", BLD_STORAGE_L1, "selected", "+200 sức chứa"),
        ("Xưởng máy", "100", BLD_WORKSHOP_L1, "normal", "+15% thưởng"),
        ("Doanh trại", "120", BLD_BARRACKS_L1, "normal", "Mở Pháo thủ"),
        ("Tháp canh", "60", BLD_WATCHTOWER, "normal", "+20 điểm đảo"),
        ("Bến tàu", "90", BLD_DOCK, "normal", "Đặt ven bờ"),
        ("Cung học viện", "240", BLD_TOWNHALL_L4, "locked", "Cần Nhà chính Cấp 3"),
    ]
    cw, ch = 258, 178
    for idx, (name, cost, img, st, note) in enumerate(items):
        r, c = divmod(idx, 2)
        cx0 = px0 + 24 + c * (cw + 20)
        cy0 = py0 + 84 + r * (ch + 16)
        cx1, cy1 = cx0 + cw, cy0 + ch
        bg = (28, 60, 118) if st == "selected" else (C["disabled_bg"] if st == "locked" else C["panel_inset"])
        bd = C["highlight"] if st == "selected" else (C["border_gold"] if st == "normal" else (95, 110, 140))
        bw = 3 if st == "selected" else 2
        d.rounded_rectangle([cx0, cy0, cx1, cy1], radius=16, fill=(*bg, 245), outline=(*bd, 255), width=bw)

        thumb = img.copy()
        if st == "locked":
            thumb = Image.blend(thumb, thumb.convert("LA").convert("RGBA"), 0.78)
        thumb.thumbnail((118, 86), Image.Resampling.LANCZOS)
        tw, th = thumb.size
        canvas.alpha_composite(thumb, (cx0 + (cw - tw) // 2, cy0 + 8 + (86 - th) // 2))

        if st == "locked":
            d.ellipse([cx1 - 36, cy0 + 8, cx1 - 8, cy0 + 36], fill=(*C["panel_bg_deep"], 240), outline=(*C["border_light"], 180), width=1)
            ic_lock(d, cx1 - 22, cy0 + 22, C["text_disabled"])

        draw_text_centered(d, cx0 + cw // 2, cy0 + 98, name, get_font("display", 21, 750), C["text_disabled"] if st == "locked" else C["text"])
        if st == "locked":
            draw_text_centered(d, cx0 + cw // 2, cy0 + 130, note, get_font("body", 14, 600), C["error_border"])
        else:
            f_c = get_font("display", 19, 750)
            c_txt = f"{cost} vật liệu"
            bb = d.textbbox((0, 0), c_txt, font=f_c)
            ic_s = IC_MATERIAL.resize((22, 22), Image.Resampling.LANCZOS)
            sx = cx0 + (cw - (bb[2] - bb[0] + 28)) // 2
            canvas.alpha_composite(ic_s, (sx, cy0 + 128))
            d.text((sx + 26, cy0 + 126), c_txt, font=f_c, fill=(*C["text_accent"], 255))
            draw_text_centered(d, cx0 + cw // 2, cy0 + 153, note, get_font("body", 14, 500), C["text_muted"])

    # Bottom cost summary + action bar
    sy0 = py0 + 678
    d.rounded_rectangle([px0 + 24, sy0, px1 - 24, sy0 + 92], radius=16, fill=(*C["panel_bg_deep"], 240), outline=(*C["border_light"], 150), width=2)
    d.text((px0 + 42, sy0 + 14), "Đang chọn: Kho chứa (2×1 ô)", font=get_font("body", 18, 600), fill=(*C["highlight"], 255))
    d.text((px0 + 42, sy0 + 48), "Chi phí: 80 vật liệu   ·   Còn lại sau xây: 80 vật liệu", font=get_font("body", 18, 600), fill=(*C["text"], 255))

    draw_button(canvas, (px0 + 24, sy0 + 108, px0 + 168, sy0 + 168), "XOAY", style="secondary", font_size=21, icon_fn=ic_rotate, radius=14)
    draw_button(canvas, (px0 + 182, sy0 + 108, px0 + 306, sy0 + 168), "HỦY", style="ghost", font_size=21, radius=14)
    draw_button(canvas, (px0 + 320, sy0 + 108, px1 - 24, sy0 + 168), "XÁC NHẬN XÂY", style="primary", font_size=22, icon_fn=ic_check, radius=14)

    save_webp(canvas, "PNL-BUILD.webp")


# ==============================================================================
# 6. PNL-UPGRADE.webp — Nâng công trình (trạng thái khóa thiếu vật liệu + lý do)
# ==============================================================================
def render_pnl_upgrade():
    canvas = load_bg("docs/art/concepts/3d/KEY/KEY-ISLAND.webp", (1920, 1080))
    d = ImageDraw.Draw(canvas)

    # Top Left HUD
    draw_panel(canvas, (28, 24, 520, 126), radius=22, alpha=240, gold_border=True)
    av_cx, av_cy, av_r = 84, 75, 42
    d.ellipse([av_cx - av_r - 4, av_cy - av_r - 4, av_cx + av_r + 4, av_cy + av_r + 4], fill=(*C["border_gold"], 255))
    d.ellipse([av_cx - av_r, av_cy - av_r, av_cx + av_r, av_cy + av_r], fill=(22, 56, 108, 255))
    av_mask = Image.new("L", (av_r * 2, av_r * 2), 0)
    ImageDraw.Draw(av_mask).ellipse([0, 0, av_r * 2, av_r * 2], fill=255)
    canvas.paste(AVATAR_ROBOT.resize((av_r * 2, av_r * 2), Image.Resampling.LANCZOS), (av_cx - av_r, av_cy - av_r), av_mask)
    d.text((142, 32), "Đảo của An", font=get_font("display", 29, 800), fill=(*C["text"], 255))
    d.text((142, 68), "Cấp 4", font=get_font("display", 19, 750), fill=(*C["text_accent"], 255))
    draw_progress_bar(canvas, (142, 95, 496, 111), 0.80, C["primary"], "320 / 400 điểm", label_pos="above")
    draw_button(canvas, (538, 44, 706, 104), "BẢN ĐỒ", style="secondary", font_size=22, icon_fn=ic_back, radius=16)

    # Top Right HUD (only 80 material -> not enough for 120!)
    draw_chip(canvas, (1390, 36, 1696, 98), "vật liệu", icon_img=IC_MATERIAL, accent_prefix="80", font_size=24)
    draw_icon_btn(canvas, 1744, 67, 58, ic_sound)
    draw_icon_btn(canvas, 1816, 67, 58, ic_gear)

    # Highlight Barracks on island
    bx0, by0, bx1, by1 = 440, 340, 740, 560
    d.rounded_rectangle([bx0, by0, bx1, by1], radius=24, outline=(*C["highlight"], 255), width=3)
    draw_panel(canvas, (466, 274, 714, 326), radius=14, alpha=242, gold_border=False)
    d.text((488, 286), "Doanh trại · Cấp 1", font=get_font("display", 22, 750), fill=(*C["text"], 255))

    # Right Panel: PNL-UPGRADE (Disabled state + reason below button per UI_STYLE_GUIDE §5)
    px0, py0, px1, py1 = 1368, 128, 1888, 958
    draw_panel(canvas, (px0, py0, px1, py1), radius=24, alpha=246, gold_border=True, header_h=64)
    d.text((px0 + 26, py0 + 18), "NÂNG CẤP CÔNG TRÌNH", font=get_font("display", 28, 800), fill=(*C["text_accent"], 255))
    draw_icon_btn(canvas, px1 - 38, py0 + 36, 42, ic_cross, bg=(*C["panel_bg_deep"], 240), border=(*C["border_gold"], 220))

    d.rounded_rectangle([px0 + 24, py0 + 84, px1 - 24, py0 + 334], radius=18, fill=(*C["panel_bg_deep"], 230), outline=(*C["border_light"], 160), width=2)
    bw, bh = BLD_BARRACKS_L2.size
    canvas.alpha_composite(BLD_BARRACKS_L2, (px0 + (px1 - px0 - bw) // 2, py0 + 96 + (226 - bh) // 2))

    draw_text_centered(d, (px0 + px1) // 2, py0 + 350, "Doanh trại", get_font("display", 34, 800), C["text"])
    draw_chip(canvas, (px0 + 62, py0 + 402, px0 + 206, py0 + 446), "Cấp 1", bg_col=(*C["panel_inset"], 255), border_col=(*C["border_light"], 200), font_size=21)
    d.text((px0 + 244, py0 + 406), "→", font=get_font("display", 30, 800), fill=(*C["success_border"], 255))
    draw_chip(canvas, (px0 + 298, py0 + 402, px1 - 62, py0 + 446), "Cấp 2", bg_col=(*C["success_bg"], 255), border_col=(*C["success_border"], 255), font_size=21)

    d.rounded_rectangle([px0 + 24, py0 + 468, px1 - 24, py0 + 560], radius=16, fill=(*C["panel_inset"], 240), outline=(*C["border_light"], 160), width=2)
    d.text((px0 + 44, py0 + 482), "Tác dụng trong trận PvE:", font=get_font("body", 17, 600), fill=(*C["text_muted"], 255))
    d.text((px0 + 44, py0 + 512), "+10% sát thương cho toàn đội robot", font=get_font("body", 21, 700), fill=(*C["success_border"], 255))

    d.rounded_rectangle([px0 + 24, py0 + 578, px1 - 24, py0 + 686], radius=16, fill=(*C["panel_bg_deep"], 230), outline=(*C["error_border"], 180), width=2)
    d.text((px0 + 44, py0 + 592), "Chi phí nâng cấp:", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))
    canvas.alpha_composite(IC_MATERIAL, (px0 + 230, py0 + 588))
    d.text((px0 + 274, py0 + 588), "120 vật liệu", font=get_font("display", 26, 750), fill=(*C["error_border"], 255))
    d.text((px0 + 44, py0 + 638), "Hiện có: 80 vật liệu (chưa đủ)", font=get_font("body", 19, 600), fill=(*C["text_muted"], 255))

    # Disabled button + clear reason below on panel background (high contrast)
    draw_button(canvas, (px0 + 24, py0 + 704, px1 - 24, py0 + 772), "NÂNG CẤP", style="disabled", font_size=30, icon_fn=ic_lock, radius=18)
    draw_text_centered(d, (px0 + px1) // 2, py0 + 786, "Cần thêm 40 vật liệu để nâng lên Cấp 2.", get_font("body", 18, 600), C["text_muted"])

    save_webp(canvas, "PNL-UPGRADE.webp")


# ==============================================================================
# 7. SCR-MISSIONS.webp — Danh sách nhiệm vụ
# ==============================================================================
def render_scr_missions():
    canvas = load_scene_scrim("docs/art/concepts/3d/KEY/KEY-ISLAND.webp", blur=5, scrim_alpha=150)
    d = ImageDraw.Draw(canvas)

    # Top bar
    draw_panel(canvas, (28, 20, 1892, 102), radius=20, alpha=244, gold_border=True)
    draw_button(canvas, (48, 34, 232, 88), "VỀ ĐẢO", style="secondary", font_size=21, icon_fn=ic_back, radius=14)
    d.text((264, 38), "DANH SÁCH NHIỆM VỤ — LỚP 7A1", font=get_font("display", 32, 800), fill=(*C["text_accent"], 255))
    draw_chip(canvas, (1400, 34, 1696, 88), "vật liệu", icon_img=IC_MATERIAL, accent_prefix="160", font_size=22)
    draw_icon_btn(canvas, 1748, 61, 52, ic_sound)
    draw_icon_btn(canvas, 1818, 61, 52, ic_gear)

    # Tabs: Đang mở (active) / Đã xong
    draw_button(canvas, (56, 126, 300, 182), "Đang mở (4)", style="secondary", font_size=22, radius=14)
    draw_button(canvas, (318, 126, 550, 182), "Đã xong (2)", style="ghost", font_size=22, radius=14)
    d.text((1310, 144), "Hoàn thành câu hỏi và bảo vệ đảo để nhận trọn 2 phần thưởng.", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))

    # 2x2 Mission Cards covering all UX_SPEC §1.5 states
    cards = [
        {
            "title": "Bài 3: Vòng lặp for trong Python",
            "badge": ("Sẵn sàng", C["success_bg"], C["success_border"]),
            "meta": "Đạt 6/8 yêu cầu  ·  3 đợt quái  ·  Hạn: 18/12",
            "learn": ("Thưởng học: +80 vật liệu", "Chưa nhận", C["text_accent"]),
            "combat": ("Thưởng trận: +40 vật liệu", "Chưa nhận", C["text_accent"]),
            "btn": ("BẮT ĐẦU", "primary", ic_play),
            "progress": None,
        },
        {
            "title": "Bài 2: Câu lệnh rẽ nhánh if – else",
            "badge": ("Đang làm", (34, 68, 134), C["highlight"]),
            "meta": "Đã đạt 4/8 yêu cầu  ·  Đợt 2/3  ·  Hạn: 15/12",
            "learn": ("Thưởng học: +80 vật liệu", "Chưa nhận", C["text_accent"]),
            "combat": ("Thưởng trận: +40 vật liệu", "Chưa nhận", C["text_accent"]),
            "btn": ("TIẾP TỤC", "primary", ic_play),
            "progress": (0.50, C["highlight"], "Tiến độ: 4/8 yêu cầu"),
        },
        {
            "title": "Bài 1: Biến và phép toán cơ bản",
            "badge": ("Học đạt · Trận chưa", (92, 62, 16), C["warning"]),
            "meta": "Đã đạt 7/8 yêu cầu  ·  Thua ở đợt 3  ·  Hạn: 12/12",
            "learn": ("Thưởng học: +80 vật liệu", "Đã nhận ✓", C["success_border"]),
            "combat": ("Thưởng trận: +40 vật liệu", "Chưa nhận", C["text_accent"]),
            "btn": ("CHƠI LẠI TRẬN", "secondary", ic_play),
            "progress": (0.875, C["success"], "Đạt 7/8 yêu cầu"),
        },
        {
            "title": "Bài 4: Hàm (def) và giá trị trả về",
            "badge": ("Chưa mở", C["disabled_bg"], C["text_disabled"]),
            "meta": "Đạt 6/8 yêu cầu  ·  3 đợt quái  ·  Mở ngày 20/12",
            "learn": ("Thưởng học: +100 vật liệu", "Chưa mở", C["text_disabled"]),
            "combat": ("Thưởng trận: +50 vật liệu", "Chưa mở", C["text_disabled"]),
            "btn": ("CHƯA MỞ", "disabled", ic_lock),
            "progress": None,
            "lock_note": "Thầy cô sẽ mở bộ đề này vào 20/12.",
        },
    ]

    cw, ch = 884, 386
    for i, m in enumerate(cards):
        r, c = divmod(i, 2)
        x0 = 56 + c * (cw + 40)
        y0 = 204 + r * (ch + 32)
        x1, y1 = x0 + cw, y0 + ch
        draw_panel(canvas, (x0, y0, x1, y1), radius=22, alpha=244, gold_border=(m["btn"][1] != "disabled"))

        d.text((x0 + 28, y0 + 24), m["title"], font=get_font("display", 27, 800), fill=(*C["text"], 255))
        b_txt, b_bg, b_bd = m["badge"]
        draw_chip(canvas, (x1 - 246, y0 + 22, x1 - 26, y0 + 62), b_txt, bg_col=(*b_bg, 255), border_col=(*b_bd, 255), font_size=16)
        d.text((x0 + 28, y0 + 68), m["meta"], font=get_font("body", 19, 500), fill=(*C["text_muted"], 255))

        if m["progress"]:
            ratio, fcol, plbl = m["progress"]
            draw_progress_bar(canvas, (x0 + 28, y0 + 106, x1 - 28, y0 + 134), ratio, fcol, plbl, label_pos="inside")

        # Separate Learn & Combat reward boxes
        ry0 = y0 + 150
        d.rounded_rectangle([x0 + 28, ry0, x0 + 428, ry0 + 96], radius=14, fill=(*C["panel_inset"], 235), outline=(*C["border_light"], 160), width=2)
        d.text((x0 + 46, ry0 + 14), m["learn"][0], font=get_font("body", 19, 700), fill=(*C["text"], 255))
        d.text((x0 + 46, ry0 + 50), m["learn"][1], font=get_font("body", 18, 600), fill=(*m["learn"][2], 255))

        d.rounded_rectangle([x0 + 448, ry0, x1 - 28, ry0 + 96], radius=14, fill=(*C["panel_inset"], 235), outline=(*C["border_light"], 160), width=2)
        d.text((x0 + 466, ry0 + 14), m["combat"][0], font=get_font("body", 19, 700), fill=(*C["text"], 255))
        d.text((x0 + 466, ry0 + 50), m["combat"][1], font=get_font("body", 18, 600), fill=(*m["combat"][2], 255))

        # Action row
        bt_txt, bt_st, bt_ic = m["btn"]
        draw_button(canvas, (x1 - 278, y1 - 88, x1 - 28, y1 - 26), bt_txt, style=bt_st, font_size=22, icon_fn=bt_ic, radius=14)
        if m.get("lock_note"):
            d.text((x0 + 28, y1 - 68), m["lock_note"], font=get_font("body", 17, 500), fill=(*C["text_muted"], 255))
        else:
            d.text((x0 + 28, y1 - 68), "Luyện tập thêm: +10 vật liệu (còn 20/30 hôm nay)", font=get_font("body", 17, 500), fill=(*C["text_muted"], 255))

    save_webp(canvas, "SCR-MISSIONS.webp")


# ==============================================================================
# 8. SCR-MISSION-PREVIEW.webp — Chuẩn bị lượt nhiệm vụ
# ==============================================================================
def render_scr_mission_preview():
    canvas = load_scene_scrim("docs/art/concepts/3d/KEY/KEY-BATTLE.webp", blur=4, scrim_alpha=145)
    d = ImageDraw.Draw(canvas)

    px0, py0, px1, py1 = 360, 110, 1560, 970
    draw_panel(canvas, (px0, py0, px1, py1), radius=28, alpha=246, gold_border=True, header_h=78)
    d.text((px0 + 36, py0 + 22), "CHUẨN BỊ NHIỆM VỤ", font=get_font("display", 34, 800), fill=(*C["text_accent"], 255))
    draw_chip(canvas, (px1 - 240, py0 + 20, px1 - 32, py0 + 62), "Python cơ bản", bg_col=(*C["panel_inset"], 255), border_col=(*C["border_light"], 220), font_size=18)

    d.text((px0 + 40, py0 + 104), "Bài 3: Vòng lặp for trong Python", font=get_font("display", 38, 800), fill=(*C["text"], 255))
    d.text((px0 + 40, py0 + 156), "Trả lời câu hỏi để nhận tiếp viện, bố trí robot bảo vệ Nhà chính qua 3 đợt quái!", font=get_font("body", 21, 500), fill=(*C["text_muted"], 255))

    # Goal & Waves boxes
    d.rounded_rectangle([px0 + 40, py0 + 206, px0 + 580, py0 + 318], radius=16, fill=(*C["panel_inset"], 240), outline=(*C["border_light"], 170), width=2)
    d.text((px0 + 62, py0 + 222), "MỤC TIÊU HỌC TẬP", font=get_font("display", 20, 750), fill=(*C["highlight"], 255))
    d.text((px0 + 62, py0 + 256), "Đạt tối thiểu 6 / 8 yêu cầu Python", font=get_font("body", 22, 700), fill=(*C["text"], 255))

    d.rounded_rectangle([px0 + 604, py0 + 206, px1 - 40, py0 + 318], radius=16, fill=(*C["panel_inset"], 240), outline=(*C["border_light"], 170), width=2)
    d.text((px0 + 626, py0 + 222), "TRẬN PHÒNG THỦ", font=get_font("display", 20, 750), fill=(*C["text_accent"], 255))
    d.text((px0 + 626, py0 + 256), "3 đợt quái · 5 bệ đặt quân · Căn cứ 100 máu", font=get_font("body", 22, 700), fill=(*C["text"], 255))

    # Unlocked units section
    d.text((px0 + 40, py0 + 344), "Đội quân đã mở khóa cho lượt này:", font=get_font("body", 20, 600), fill=(*C["text_muted"], 255))
    units = [
        ("Xạ thủ", "2 tiếp viện", "Bắn nhanh đơn mục tiêu", PORT_ARCHER),
        ("Pháo thủ", "3 tiếp viện", "Sát thương nổ lan diện rộng", PORT_CANNON),
        ("Pháp sư băng", "3 tiếp viện", "Làm chậm quái trên đường", PORT_FROST),
    ]
    ux = px0 + 40
    for name, cost, desc, port in units:
        d.rounded_rectangle([ux, py0 + 382, ux + 356, py0 + 544], radius=16, fill=(*C["panel_bg_deep"], 235), outline=(*C["border_gold"], 190), width=2)
        p_im = port.copy()
        p_im.thumbnail((110, 128), Image.Resampling.LANCZOS)
        canvas.alpha_composite(p_im, (ux + 16, py0 + 398 + (128 - p_im.size[1]) // 2))
        d.text((ux + 136, py0 + 402), name, font=get_font("display", 25, 750), fill=(*C["text"], 255))
        canvas.alpha_composite(IC_REINFORCE.resize((18, 22), Image.Resampling.LANCZOS), (ux + 136, py0 + 439))
        d.text((ux + 160, py0 + 438), cost, font=get_font("body", 19, 700), fill=(*C["highlight"], 255))
        draw_text_wrapped(d, ux + 136, py0 + 472, 206, desc, get_font("body", 16, 500), C["text_muted"], line_spacing=4)
        ux += 382

    # Rewards (separate Learn & Combat)
    d.text((px0 + 40, py0 + 572), "Phần thưởng dự kiến (tách riêng học và chiến đấu):", font=get_font("body", 20, 600), fill=(*C["text_muted"], 255))
    d.rounded_rectangle([px0 + 40, py0 + 610, px0 + 580, py0 + 712], radius=16, fill=(*C["success_bg"], 210), outline=(*C["success_border"], 230), width=2)
    canvas.alpha_composite(IC_MATERIAL, (px0 + 64, py0 + 644))
    d.text((px0 + 112, py0 + 624), "Thưởng học: +80 vật liệu", font=get_font("display", 25, 750), fill=(*C["text_accent"], 255))
    d.text((px0 + 112, py0 + 662), "Nhận ngay khi đạt 6/8 yêu cầu (dù thắng hay thua trận)", font=get_font("body", 16, 500), fill=(224, 250, 230, 255))

    d.rounded_rectangle([px0 + 604, py0 + 610, px1 - 40, py0 + 712], radius=16, fill=(*C["panel_inset"], 235), outline=(*C["border_gold"], 210), width=2)
    canvas.alpha_composite(IC_MATERIAL, (px0 + 628, py0 + 644))
    d.text((px0 + 676, py0 + 624), "Thưởng chiến đấu: +40 vật liệu", font=get_font("display", 25, 750), fill=(*C["text_accent"], 255))
    d.text((px0 + 676, py0 + 662), "Nhận thêm khi bảo vệ thành công Nhà chính qua 3 đợt", font=get_font("body", 16, 500), fill=(*C["text_muted"], 255))

    # Buttons
    draw_button(canvas, (px0 + 40, py1 - 102, px0 + 280, py1 - 34), "QUAY LẠI", style="ghost", font_size=24, icon_fn=ic_back, radius=16)
    draw_button(canvas, (px1 - 360, py1 - 102, px1 - 40, py1 - 34), "BẮT ĐẦU", style="primary", font_size=30, icon_fn=ic_play, radius=18)

    save_webp(canvas, "SCR-MISSION-PREVIEW.webp")


# ==============================================================================
# 9. PNL-UNIT-UPGRADE.webp — Nâng quân tạm thời (P-16, trên nền SCR-PVE)
# ==============================================================================
def render_pnl_unit_upgrade():
    canvas = load_ui_bg("SCR-PVE.webp", blur=0, scrim_alpha=0)
    d = ImageDraw.Draw(canvas)

    # Highlight ring around placed Archer robot on pedestal (left-mid battlefield)
    ux, uy = 638, 396
    d.ellipse([ux - 68, uy - 52, ux + 68, uy + 52], outline=(*C["highlight"], 255), width=4)

    # Compact floating unit-upgrade panel anchored near robot (480px wide at 1080p = 320px ref)
    px0, py0, px1, py1 = 720, 210, 1210, 742
    draw_panel(canvas, (px0, py0, px1, py1), radius=22, alpha=248, gold_border=False, header_h=58)
    # Cyan border to distinguish temporary unit upgrade from permanent gold building upgrade
    d.rounded_rectangle([px0, py0, px1, py1], radius=22, outline=(*C["highlight"], 255), width=3)

    d.text((px0 + 24, py0 + 16), "NÂNG QUÂN TẠM THỜI", font=get_font("display", 25, 800), fill=(*C["highlight"], 255))
    draw_icon_btn(canvas, px1 - 34, py0 + 32, 38, ic_cross, bg=(*C["panel_bg_deep"], 240), border=(*C["border_light"], 220))

    # Portrait + Name + Level + 3 stars + "Chỉ trong lượt này" pill
    d.rounded_rectangle([px0 + 24, py0 + 76, px0 + 136, py0 + 188], radius=14, fill=(*C["panel_bg_deep"], 240), outline=(*C["border_light"], 180), width=2)
    p_im = PORT_ARCHER.copy()
    p_im.thumbnail((96, 96), Image.Resampling.LANCZOS)
    canvas.alpha_composite(p_im, (px0 + 80 - p_im.size[0] // 2, py0 + 132 - p_im.size[1] // 2))

    d.text((px0 + 154, py0 + 78), "Xạ thủ", font=get_font("display", 30, 800), fill=(*C["text"], 255))
    d.text((px0 + 154, py0 + 116), "Cấp 1 / 3", font=get_font("body", 19, 700), fill=(*C["text_accent"], 255))
    ic_star(d, px0 + 262, py0 + 128, 11, filled=True)
    ic_star(d, px0 + 290, py0 + 128, 11, filled=False)
    ic_star(d, px0 + 318, py0 + 128, 11, filled=False)

    # Mandatory pill "Chỉ trong lượt này" (UX_SPEC §1.5 & UI_STYLE_GUIDE §5)
    draw_chip(canvas, (px0 + 154, py0 + 150, px0 + 374, py0 + 186), "Chỉ trong lượt này", bg_col=(24, 62, 118, 255), border_col=(*C["info"], 255), font_size=16)

    # Stats before -> after
    d.rounded_rectangle([px0 + 24, py0 + 206, px1 - 24, py0 + 344], radius=14, fill=(*C["panel_inset"], 240), outline=(*C["border_light"], 150), width=2)
    d.text((px0 + 42, py0 + 220), "Chỉ số Cấp 1", font=get_font("body", 17, 600), fill=(*C["text_muted"], 255))
    d.text((px0 + 150, py0 + 216), "→", font=get_font("display", 20, 750), fill=(*C["success_border"], 255))
    d.text((px0 + 178, py0 + 220), "Cấp 2:", font=get_font("body", 17, 600), fill=(*C["text_muted"], 255))
    stats = [
        ("Sát thương", "12", "18  (+50%)"),
        ("Tốc độ bắn", "1.0 / giây", "1.2 / giây"),
        ("Tầm bắn", "4.5 ô", "5.0 ô"),
    ]
    sy = py0 + 250
    for k, old_v, new_v in stats:
        d.text((px0 + 42, sy), k, font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))
        d.text((px0 + 184, sy), old_v, font=get_font("body", 18, 600), fill=(*C["text"], 255))
        d.text((px0 + 284, sy - 3), "→", font=get_font("display", 22, 750), fill=(*C["success_border"], 255))
        d.text((px0 + 314, sy), new_v, font=get_font("body", 18, 700), fill=(*C["success_border"], 255))
        sy += 28

    # Cost in reinforcement ⚡ (NOT materials!)
    d.rounded_rectangle([px0 + 24, py0 + 360, px1 - 24, py0 + 424], radius=14, fill=(*C["panel_bg_deep"], 235), outline=(*C["highlight"], 160), width=2)
    d.text((px0 + 42, py0 + 380), "Chi phí nâng:", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))
    canvas.alpha_composite(IC_REINFORCE.resize((24, 28), Image.Resampling.LANCZOS), (px0 + 186, py0 + 376))
    d.text((px0 + 218, py0 + 375), "2 tiếp viện", font=get_font("display", 24, 750), fill=(*C["highlight"], 255))
    d.text((px0 + 346, py0 + 382), "(Còn 4)", font=get_font("body", 17, 600), fill=(*C["text_muted"], 255))

    # Secondary blue CTA (distinguished from gold permanent building upgrade)
    draw_button(canvas, (px0 + 24, py0 + 444, px1 - 24, py0 + 508), "NÂNG QUÂN", style="secondary", font_size=26, icon_fn=ic_up_arrow, radius=16)

    save_webp(canvas, "PNL-UNIT-UPGRADE.webp")


# ==============================================================================
# 10. SCR-RESULT.webp — Màn Kết quả (tách riêng Kết quả học & Kết quả trận)
# ==============================================================================
def render_scr_result():
    canvas = load_scene_scrim("docs/art/concepts/3d/KEY/KEY-BATTLE.webp", blur=5, scrim_alpha=155)
    d = ImageDraw.Draw(canvas)

    # Top celebration banner
    draw_text_centered(d, 960, 56, "HOÀN THÀNH NHIỆM VỤ!", get_font("display", 62, 800), C["text_accent"], stroke_w=5, stroke_fill=C["on_primary"])
    draw_text_centered(d, 960, 134, "Bài 3: Vòng lặp for trong Python  ·  Lớp 7A1", get_font("body", 23, 600), C["text"])

    # LEFT CARD: KẾT QUẢ HỌC (strictly separated per UX_SPEC §1.5)
    lx0, ly0, lx1, ly1 = 170, 200, 930, 816
    draw_panel(canvas, (lx0, ly0, lx1, ly1), radius=26, alpha=246, gold_border=True, header_h=72)
    d.text((lx0 + 32, ly0 + 20), "KẾT QUẢ HỌC TẬP", font=get_font("display", 30, 800), fill=(*C["text_accent"], 255))
    draw_chip(canvas, (lx1 - 200, ly0 + 18, lx1 - 28, ly0 + 56), "Đạt yêu cầu", icon_fn=lambda dr, x, y: ic_check(dr, x, y, C["success_border"]), bg_col=(*C["success_bg"], 255), border_col=(*C["success_border"], 255), font_size=16)

    # Progress bar inside card
    draw_progress_bar(canvas, (lx0 + 32, ly0 + 96, lx1 - 32, ly0 + 128), 7 / 8, C["success"], "Đạt 7 / 8 yêu cầu (Ngưỡng: 6/8)", label_pos="inside")

    # 3 breakdown rows
    rows = [
        ("Đạt ngay lần đầu", "5 yêu cầu", C["success_border"], ic_check),
        ("Đạt sau khi sửa sai", "2 yêu cầu", C["warning"], ic_info),
        ("Chưa đạt (cần ôn thêm)", "1 yêu cầu", C["error_border"], ic_cross),
    ]
    ry = ly0 + 154
    for lbl, val, col, icf in rows:
        d.rounded_rectangle([lx0 + 32, ry, lx1 - 32, ry + 76], radius=14, fill=(*C["panel_inset"], 235), outline=(*C["border_light"], 150), width=2)
        icf(d, lx0 + 62, ry + 38, col)
        d.text((lx0 + 92, ry + 24), lbl, font=get_font("body", 22, 600), fill=(*C["text"], 255))
        f_v = get_font("display", 24, 750)
        bb = d.textbbox((0, 0), val, font=f_v)
        d.text((lx1 - 54 - (bb[2] - bb[0]), ry + 22), val, font=f_v, fill=(*col, 255))
        ry += 92

    # Learning reward box
    d.rounded_rectangle([lx0 + 32, ly0 + 448, lx1 - 32, ly1 - 32], radius=16, fill=(*C["success_bg"], 220), outline=(*C["success_border"], 255), width=2)
    canvas.alpha_composite(IC_MATERIAL, (lx0 + 56, ly0 + 492))
    d.text((lx0 + 106, ly0 + 468), "Thưởng học đã nhận: +80 vật liệu", font=get_font("display", 26, 750), fill=(*C["text_accent"], 255))
    d.text((lx0 + 106, ly0 + 506), "Em đã đạt 7/8 yêu cầu. Phần thưởng đã cộng vào đảo!", font=get_font("body", 18, 500), fill=(224, 250, 230, 255))

    # RIGHT CARD: KẾT QUẢ TRẬN (strictly separated)
    rx0, ry0, rx1, ry1 = 990, 200, 1750, 816
    draw_panel(canvas, (rx0, ry0, rx1, ry1), radius=26, alpha=246, gold_border=True, header_h=72)
    d.text((rx0 + 32, ry0 + 20), "KẾT QUẢ CHIẾN ĐẤU", font=get_font("display", 30, 800), fill=(*C["text_accent"], 255))
    draw_chip(canvas, (rx1 - 200, ry0 + 18, rx1 - 28, ry0 + 56), "Chiến thắng", icon_fn=lambda dr, x, y: ic_check(dr, x, y, C["success_border"]), bg_col=(*C["success_bg"], 255), border_col=(*C["success_border"], 255), font_size=16)

    # Victory badge + Base HP bar
    d.rounded_rectangle([rx0 + 32, ry0 + 96, rx1 - 32, ry0 + 266], radius=16, fill=(*C["panel_bg_deep"], 235), outline=(*C["border_gold"], 190), width=2)
    draw_text_centered(d, (rx0 + rx1) // 2, ry0 + 114, "BẢO VỆ NHÀ CHÍNH THÀNH CÔNG!", get_font("display", 27, 800), C["success_border"])
    d.text((rx0 + 56, ry0 + 162), "Máu căn cứ còn lại:", font=get_font("body", 19, 600), fill=(*C["text_muted"], 255))
    draw_progress_bar(canvas, (rx0 + 56, ry0 + 196, rx1 - 56, ry0 + 228), 0.80, C["success"], "Căn cứ 80 / 100", label_pos="inside")

    # Wave summary
    d.rounded_rectangle([rx0 + 32, ry0 + 286, rx1 - 32, ry0 + 428], radius=16, fill=(*C["panel_inset"], 235), outline=(*C["border_light"], 150), width=2)
    d.text((rx0 + 56, ry0 + 306), "Đợt quái vượt qua:  3 / 3 đợt", font=get_font("body", 21, 600), fill=(*C["text"], 255))
    d.text((rx0 + 56, ry0 + 346), "Đội quân triển khai:  4 robot (Xạ thủ, Pháo thủ, Pháp sư băng)", font=get_font("body", 19, 500), fill=(*C["text_muted"], 255))
    d.text((rx0 + 56, ry0 + 384), "Ghi chú: Thua trận không mất gì trên đảo của em.", font=get_font("body", 17, 500), fill=(*C["info"], 255))

    # Combat reward box
    d.rounded_rectangle([rx0 + 32, ry0 + 448, rx1 - 32, ry1 - 32], radius=16, fill=(*C["panel_inset"], 240), outline=(*C["border_gold"], 230), width=2)
    canvas.alpha_composite(IC_MATERIAL, (rx0 + 56, ry0 + 492))
    d.text((rx0 + 106, ry0 + 468), "Thưởng chiến đấu: +40 vật liệu", font=get_font("display", 26, 750), fill=(*C["text_accent"], 255))
    d.text((rx0 + 106, ry0 + 506), "Tổng nhận lượt này: +120 vật liệu", font=get_font("body", 18, 600), fill=(*C["text"], 255))

    # Bottom action buttons
    draw_button(canvas, (450, 864, 930, 944), "ÔN LẠI YÊU CẦU CHƯA ĐẠT (1)", style="secondary", font_size=24, icon_fn=ic_scroll, radius=18)
    draw_button(canvas, (990, 864, 1470, 944), "VỀ ĐẢO", style="primary", font_size=30, icon_fn=ic_play, radius=18)

    save_webp(canvas, "SCR-RESULT.webp")


# ==============================================================================
# 11. SCR-CONTEST.webp — Màn Contest lớp
# ==============================================================================
def render_scr_contest():
    canvas = load_scene_scrim("docs/art/concepts/brief/Q3-3-ban-do-16-dao.webp", blur=5, scrim_alpha=145)
    d = ImageDraw.Draw(canvas)

    # Top Bar
    draw_panel(canvas, (28, 20, 1892, 102), radius=20, alpha=244, gold_border=True)
    draw_button(canvas, (48, 34, 240, 88), "QUAY LẠI", style="secondary", font_size=21, icon_fn=ic_back, radius=14)
    canvas.alpha_composite(TROPHY_GOLD, (268, 42))
    d.text((318, 38), "CONTEST LỚP 7A1: ĐẤU TRƯỜNG VÒNG LẶP PYTHON", font=get_font("display", 30, 800), fill=(*C["text_accent"], 255))
    draw_chip(canvas, (1500, 34, 1704, 88), "Đang mở", icon_fn=lambda dr, x, y: ic_check(dr, x, y, C["success_border"]), bg_col=(*C["success_bg"], 255), border_col=(*C["success_border"], 255), font_size=19)
    draw_icon_btn(canvas, 1756, 61, 52, ic_sound)
    draw_icon_btn(canvas, 1824, 61, 52, ic_gear)

    # LEFT COLUMN: Timer, Scoring Rule, My Status, CTA
    lx0, ly0, lx1, ly1 = 44, 128, 860, 1040
    draw_panel(canvas, (lx0, ly0, lx1, ly1), radius=24, alpha=246, gold_border=True, header_h=64)
    d.text((lx0 + 28, ly0 + 18), "THÔNG TIN & CÁCH TÍNH ĐIỂM", font=get_font("display", 26, 800), fill=(*C["text_accent"], 255))

    # Server countdown clock
    d.rounded_rectangle([lx0 + 28, ly0 + 88, lx1 - 28, ly0 + 222], radius=18, fill=(*C["panel_bg_deep"], 245), outline=(*C["border_gold"], 230), width=2)
    draw_text_centered(d, (lx0 + lx1) // 2, ly0 + 104, "THỜI GIAN CÒN LẠI (ĐỒNG HỒ MÁY CHỦ)", get_font("body", 17, 600), C["text_muted"])
    draw_text_centered(d, (lx0 + lx1) // 2, ly0 + 134, "14 : 32", get_font("display", 58, 800), C["text_accent"])

    # Exact scoring formula from UX_SPEC §1.6
    d.rounded_rectangle([lx0 + 28, ly0 + 244, lx1 - 28, ly0 + 492], radius=18, fill=(*C["panel_inset"], 240), outline=(*C["border_light"], 180), width=2)
    d.text((lx0 + 50, ly0 + 262), "CÔNG THỨC TÍNH ĐIỂM CONTEST (MINH BẠCH)", font=get_font("display", 21, 750), fill=(*C["highlight"], 255))
    formula_lines = [
        "•  +10 điểm cho mỗi yêu cầu đạt ngay lần đầu",
        "•  +6 điểm cho mỗi yêu cầu đạt sau khi sửa",
        "•  +0 đến 10 điểm theo máu căn cứ (vd: 80/100 = 8 điểm)",
        "•  +20 điểm thưởng nếu thắng trận phòng thủ",
    ]
    fy = ly0 + 306
    for ln in formula_lines:
        d.text((lx0 + 50, fy), ln, font=get_font("body", 20, 600), fill=(*C["text"], 255))
        fy += 38
    d.text((lx0 + 50, ly0 + 456), "Không tính điểm tốc độ — em cứ đọc kỹ đề và làm chắc chắn nhé!", font=get_font("body", 16, 500), fill=(*C["success_border"], 255))

    # Top 3 rewards preview
    d.rounded_rectangle([lx0 + 28, ly0 + 514, lx1 - 28, ly0 + 642], radius=18, fill=(*C["panel_bg_deep"], 235), outline=(*C["border_light"], 150), width=2)
    d.text((lx0 + 50, ly0 + 528), "Phần thưởng chốt hạng (Top 3):", font=get_font("body", 18, 600), fill=(*C["text_muted"], 255))
    medals = [
        (TROPHY_GOLD, "Hạng 1", "+120 vật liệu", C["gold"]),
        (TROPHY_SILVER, "Hạng 2", "+90 vật liệu", C["silver"]),
        (TROPHY_BRONZE, "Hạng 3", "+70 vật liệu", C["bronze"]),
    ]
    mx = lx0 + 50
    for tr, rk, rw, col in medals:
        canvas.alpha_composite(tr, (mx, ly0 + 572))
        d.text((mx + 46, ly0 + 566), rk, font=get_font("display", 21, 750), fill=(*col, 255))
        d.text((mx + 46, ly0 + 596), rw, font=get_font("body", 17, 600), fill=(*C["text"], 255))
        mx += 242

    # My status + Start CTA
    d.rounded_rectangle([lx0 + 28, ly0 + 662, lx1 - 28, ly0 + 754], radius=16, fill=(*C["panel_row_me"], 240), outline=(*C["border_gold"], 210), width=2)
    d.text((lx0 + 50, ly0 + 678), "Trạng thái của em: Chưa nộp lượt (1 lượt tính điểm)", font=get_font("body", 20, 700), fill=(*C["text"], 255))
    d.text((lx0 + 50, ly0 + 714), "Hết giờ máy chủ sẽ tự đóng và chốt bảng xếp hạng.", font=get_font("body", 16, 500), fill=(*C["text_muted"], 255))

    draw_button(canvas, (lx0 + 28, ly1 - 114, lx1 - 28, ly1 - 34), "BẮT ĐẦU LƯỢT", style="primary", font_size=32, icon_fn=ic_play, radius=18)

    # RIGHT COLUMN: Contest Leaderboard
    rx0, ry0, rx1, ry1 = 892, 128, 1876, 1040
    draw_panel(canvas, (rx0, ry0, rx1, ry1), radius=24, alpha=246, gold_border=True, header_h=64)
    d.text((rx0 + 28, ry0 + 18), "BẢNG XẾP HẠNG CONTEST (CẬP NHẬT 3 GIÂY TRƯỚC)", font=get_font("display", 24, 800), fill=(*C["text_accent"], 255))

    board = [
        (1, "Trần Gia Huy", "Đảo Rồng", "8/8 yêu cầu · Thắng", "108 điểm", TROPHY_GOLD, False),
        (2, "Lê Thảo Vy", "Đảo Sao Biển", "7/8 yêu cầu · Thắng", "98 điểm", TROPHY_SILVER, False),
        (3, "Phạm Đức Anh", "Đảo Gạch Vàng", "7/8 yêu cầu · Thắng", "92 điểm", TROPHY_BRONZE, False),
        (4, "Vũ Ngọc Linh", "Đảo San Hô", "6/8 yêu cầu · Thắng", "84 điểm", None, False),
        (5, "Đỗ Hoàng Nam", "Đảo Hải Đăng", "6/8 yêu cầu · Thua", "64 điểm", None, False),
        (6, "Nguyễn Minh An (Em)", "Đảo của An", "Chưa nộp lượt", "—", None, True),
    ]
    by = ry0 + 88
    for rank, name, isl, stat, pts, trophy, is_me in board:
        bg = C["panel_row_me"] if is_me else C["panel_inset"]
        bd = C["border_gold"] if is_me else C["border_light"]
        d.rounded_rectangle([rx0 + 28, by, rx1 - 28, by + 114], radius=16, fill=(*bg, 245), outline=(*bd, 230 if is_me else 150), width=2)
        if trophy is not None:
            canvas.alpha_composite(trophy, (rx0 + 48, by + 20))
            d.text((rx0 + 44, by + 66), f"Hạng {rank}", font=get_font("display", 17, 750), fill=(*C["text_accent"], 255))
        else:
            d.text((rx0 + 54, by + 38), f"#{rank}", font=get_font("display", 28, 800), fill=(*C["text_muted"], 255))

        d.text((rx0 + 132, by + 20), name, font=get_font("display", 24, 750), fill=(*C["text"], 255))
        d.text((rx0 + 132, by + 56), f"{isl}  ·  {stat}", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))

        f_p = get_font("display", 28, 800)
        bb = d.textbbox((0, 0), pts, font=f_p)
        d.text((rx1 - 54 - (bb[2] - bb[0]), by + 38), pts, font=f_p, fill=(*C["text_accent"], 255))
        by += 132

    save_webp(canvas, "SCR-CONTEST.webp")


# ==============================================================================
# 12. OVL-REWARD.webp — Popup báo thưởng / huy hiệu (overlay trên SCR-RESULT)
# ==============================================================================
def render_ovl_reward():
    canvas = load_ui_bg("SCR-RESULT.webp", blur=4, scrim_alpha=165)

    # Radial golden glow behind modal
    glow = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    cx, cy = 960, 460
    for i in range(12):
        a0 = math.radians(i * 30)
        a1 = math.radians(i * 30 + 12)
        p1 = (cx + math.cos(a0) * 520, cy + math.sin(a0) * 520)
        p2 = (cx + math.cos(a1) * 520, cy + math.sin(a1) * 520)
        gd.polygon([(cx, cy), p1, p2], fill=(255, 213, 74, 42))
    glow = glow.filter(ImageFilter.GaussianBlur(8))
    canvas.alpha_composite(glow)

    d = ImageDraw.Draw(canvas)
    px0, py0, px1, py1 = 620, 178, 1300, 880
    draw_panel(canvas, (px0, py0, px1, py1), radius=28, alpha=248, gold_border=True, header_h=72)
    draw_text_centered(d, 960, py0 + 20, "PHẦN THƯỞNG MỚI!", get_font("display", 34, 800), C["text_accent"])

    # Trophy + Material showcase circle
    d.ellipse([856, 286, 1064, 494], fill=(24, 54, 108, 240), outline=(*C["border_gold"], 255), width=4)
    canvas.alpha_composite(TROPHY_GOLD_LG, (960 - TROPHY_GOLD_LG.size[0] // 2, 390 - TROPHY_GOLD_LG.size[1] // 2))
    canvas.alpha_composite(IC_MATERIAL_LG, (1000, 412))

    draw_text_centered(d, 960, 520, "+120 vật liệu", get_font("display", 56, 800), C["text_accent"], stroke_w=4, stroke_fill=C["on_primary"])
    draw_text_centered(d, 960, 602, "Huy hiệu Vàng — Hạng 1 contest!", get_font("display", 28, 750), C["text"])
    draw_text_centered(d, 960, 648, "Phần thưởng đã được máy chủ xác nhận và cộng vào kho đảo.", get_font("body", 19, 500), C["text_muted"])

    # Queue pill
    draw_chip(canvas, (840, 696, 1080, 734), "Phần thưởng 1 / 2", bg_col=(*C["panel_bg_deep"], 235), border_col=(*C["border_light"], 190), font_size=17)

    draw_button(canvas, (760, 766, 1160, 842), "TUYỆT!", style="primary", font_size=34, icon_fn=ic_check, radius=20)
    save_webp(canvas, "OVL-REWARD.webp")


# ==============================================================================
# 13. OVL-CONFIRM.webp — Modal xác nhận (Thoát nhiệm vụ, trên SCR-PVE)
# ==============================================================================
def render_ovl_confirm():
    canvas = load_ui_bg("SCR-PVE.webp", blur=3, scrim_alpha=165)
    d = ImageDraw.Draw(canvas)

    px0, py0, px1, py1 = 600, 320, 1320, 740
    draw_panel(canvas, (px0, py0, px1, py1), radius=26, alpha=248, gold_border=True, header_h=70)
    draw_text_centered(d, 960, py0 + 19, "THOÁT NHIỆM VỤ?", get_font("display", 32, 800), C["text_accent"])

    # Message from UX_SPEC §4.6 mission.quit_confirm
    draw_text_wrapped(
        d, px0 + 48, py0 + 108, (px1 - px0) - 96,
        "Câu đã nộp được giữ, em có thể quay lại tiếp tục sau. Em có chắc muốn tạm rời trận phòng thủ ngay lúc này không?",
        get_font("body", 22, 500), C["text"], line_spacing=10
    )

    d.rounded_rectangle([px0 + 48, py0 + 226, px1 - 48, py0 + 288], radius=14, fill=(*C["panel_bg_deep"], 230), outline=(*C["border_light"], 150), width=1)
    ic_info(d, px0 + 78, py0 + 257, C["info"])
    d.text((px0 + 104, py0 + 244), "Nhấn Esc hoặc Hủy để tiếp tục chơi.", font=get_font("body", 18, 500), fill=(*C["text_muted"], 255))

    # Secondary left, Primary right (UI_STYLE_GUIDE §5)
    draw_button(canvas, (px0 + 48, py1 - 100, px0 + 340, py1 - 32), "HỦY", style="ghost", font_size=26, radius=16)
    draw_button(canvas, (px0 + 368, py1 - 100, px1 - 48, py1 - 32), "ĐỒNG Ý THOÁT", style="primary", font_size=26, icon_fn=ic_exit, radius=16)
    save_webp(canvas, "OVL-CONFIRM.webp")


# ==============================================================================
# 14. OVL-TOAST.webp — Thông báo ngắn (tối đa 2 toast trên nền SCR-ISLAND)
# ==============================================================================
def render_ovl_toast():
    canvas = load_ui_bg("SCR-ISLAND.webp", blur=0, scrim_alpha=0)
    d = ImageDraw.Draw(canvas)

    # Toast 1 (Success, top-center, clear of BẢN ĐỒ button)
    t1 = (728, 28, 1364, 94)
    draw_shadow(canvas, t1, radius=33, offset=(0, 6), blur=12, alpha=130)
    d.rounded_rectangle(t1, radius=33, fill=(*C["panel_bg_deep"], 248), outline=(*C["success_border"], 255), width=3)
    d.ellipse([748, 42, 786, 80], fill=(*C["success"], 255))
    ic_check(d, 767, 61, C["text"])
    d.text((802, 46), "Đã xây Kho chứa cấp 1! (-80 vật liệu)", font=get_font("body", 21, 700), fill=(*C["text"], 255))

    # Toast 2 (Info, stacked below, max 2 per UI_STYLE_GUIDE §5)
    t2 = (766, 108, 1326, 170)
    draw_shadow(canvas, t2, radius=31, offset=(0, 6), blur=12, alpha=120)
    d.rounded_rectangle(t2, radius=31, fill=(*C["panel_bg_deep"], 245), outline=(*C["info"], 255), width=2)
    ic_info(d, 800, 139, C["highlight"])
    d.text((826, 125), "Đã kết nối lại. Mình chơi tiếp nhé!", font=get_font("body", 20, 600), fill=(*C["text"], 255))

    save_webp(canvas, "OVL-TOAST.webp")


# ==============================================================================
# 15. OVL-RECONNECT.webp — Mất mạng / kết nối lại (overlay trên SCR-PVE)
# ==============================================================================
def render_ovl_reconnect():
    canvas = load_ui_bg("SCR-PVE.webp", blur=4, scrim_alpha=180)
    d = ImageDraw.Draw(canvas)

    px0, py0, px1, py1 = 590, 268, 1330, 792
    draw_panel(canvas, (px0, py0, px1, py1), radius=28, alpha=248, gold_border=True, header_h=70)
    draw_text_centered(d, 960, py0 + 20, "MẤT KẾT NỐI MÁY CHỦ", get_font("display", 32, 800), C["warning"])

    # Disconnected icon circle
    d.ellipse([906, py0 + 98, 1014, py0 + 206], fill=(*C["panel_bg_deep"], 255), outline=(*C["warning"], 230), width=3)
    ic_wifi_off(d, 960, py0 + 152, C["warning"])

    draw_text_centered(d, 960, py0 + 226, "Đang kết nối lại…", get_font("display", 34, 800), C["text"])
    draw_text_centered(d, 960, py0 + 278, "Mất kết nối. Bài em đã nộp vẫn được giữ an toàn.", get_font("body", 21, 600), C["text_muted"])

    # Attempt status pill
    draw_chip(canvas, (704, py0 + 332, 1216, 332 + py0 + 46), "Lần thử thứ 2 · Tự động thử lại sau 3 giây", icon_fn=lambda dr, x, y: ic_spinner(dr, x, y, C["highlight"]), bg_col=(*C["panel_bg_deep"], 240), border_col=(*C["border_light"], 190), font_size=18)

    draw_button(canvas, (px0 + 48, py1 - 102, px0 + 330, py1 - 34), "THOÁT", style="ghost", font_size=24, icon_fn=ic_exit, radius=16)
    draw_button(canvas, (px0 + 356, py1 - 102, px1 - 48, py1 - 34), "THỬ NGAY", style="primary", font_size=28, icon_fn=ic_rotate, radius=16)
    save_webp(canvas, "OVL-RECONNECT.webp")


# ==============================================================================
# 16. OVL-SETTINGS.webp — Cài đặt (UX_SPEC §1.8, trên nền SCR-ISLAND)
# ==============================================================================
def render_ovl_settings():
    canvas = load_ui_bg("SCR-ISLAND.webp", blur=4, scrim_alpha=165)
    d = ImageDraw.Draw(canvas)

    px0, py0, px1, py1 = 340, 128, 1580, 952
    draw_panel(canvas, (px0, py0, px1, py1), radius=28, alpha=248, gold_border=True, header_h=72)
    d.text((px0 + 36, py0 + 20), "CÀI ĐẶT", font=get_font("display", 34, 800), fill=(*C["text_accent"], 255))
    draw_icon_btn(canvas, px1 - 42, py0 + 38, 44, ic_cross, bg=(*C["panel_bg_deep"], 240), border=(*C["border_gold"], 220))

    # Left Column: Audio & Accessibility
    lx0, lx1 = px0 + 36, px0 + 596
    d.text((lx0, py0 + 96), "ÂM THANH & TRỢ NĂNG", font=get_font("display", 23, 750), fill=(*C["highlight"], 255))

    # Music
    d.rounded_rectangle([lx0, py0 + 136, lx1, py0 + 244], radius=16, fill=(*C["panel_inset"], 235), outline=(*C["border_light"], 150), width=2)
    d.text((lx0 + 20, py0 + 150), "Âm nhạc nền", font=get_font("body", 21, 600), fill=(*C["text"], 255))
    d.text((lx1 - 150, py0 + 152), "75%", font=get_font("code", 19, 600), fill=(*C["text_accent"], 255))
    draw_toggle(d, lx1 - 88, py0 + 146, on=True)
    draw_slider(d, lx0 + 20, py0 + 206, lx1 - 24, 0.75)

    # SFX
    d.rounded_rectangle([lx0, py0 + 262, lx1, py0 + 370], radius=16, fill=(*C["panel_inset"], 235), outline=(*C["border_light"], 150), width=2)
    d.text((lx0 + 20, py0 + 276), "Hiệu ứng âm thanh", font=get_font("body", 21, 600), fill=(*C["text"], 255))
    d.text((lx1 - 150, py0 + 278), "85%", font=get_font("code", 19, 600), fill=(*C["text_accent"], 255))
    draw_toggle(d, lx1 - 88, py0 + 272, on=True)
    draw_slider(d, lx0 + 20, py0 + 332, lx1 - 24, 0.85)

    # Reduce motion
    d.rounded_rectangle([lx0, py0 + 388, lx1, py0 + 476], radius=16, fill=(*C["panel_inset"], 235), outline=(*C["border_light"], 150), width=2)
    d.text((lx0 + 20, py0 + 402), "Giảm hiệu ứng chuyển động", font=get_font("body", 20, 600), fill=(*C["text"], 255))
    d.text((lx0 + 20, py0 + 434), "Tắt rung camera, hạt và nhấp nháy", font=get_font("body", 15, 500), fill=(*C["text_muted"], 255))
    draw_toggle(d, lx1 - 88, py0 + 414, on=False)

    # Tutorial & Credits buttons
    d.text((lx0, py0 + 506), "HỖ TRỢ & THÔNG TIN", font=get_font("display", 23, 750), fill=(*C["highlight"], 255))
    draw_button(canvas, (lx0, py0 + 548, lx0 + 270, py0 + 612), "XEM HƯỚNG DẪN", style="secondary", font_size=20, icon_fn=ic_info, radius=14)
    draw_button(canvas, (lx0 + 290, py0 + 548, lx1, py0 + 612), "GHI CÔNG", style="secondary", font_size=20, icon_fn=ic_scroll, radius=14)

    # Right Column: Graphics & Account
    rx0, rx1 = px0 + 644, px1 - 36
    d.text((rx0, py0 + 96), "ĐỒ HỌA & HIỂN THỊ", font=get_font("display", 23, 750), fill=(*C["highlight"], 255))

    d.text((rx0, py0 + 142), "Chất lượng đồ họa (URP)", font=get_font("body", 19, 600), fill=(*C["text_muted"], 255))
    draw_dropdown(canvas, (rx0, py0 + 174, rx1, py0 + 228), "Cao (Khuyên dùng)")

    d.text((rx0, py0 + 246), "Độ phân giải màn hình", font=get_font("body", 19, 600), fill=(*C["text_muted"], 255))
    draw_dropdown(canvas, (rx0, py0 + 278, rx1, py0 + 332), "1920 × 1080 (16:9)")

    d.text((rx0, py0 + 350), "Chế độ cửa sổ", font=get_font("body", 19, 600), fill=(*C["text_muted"], 255))
    draw_dropdown(canvas, (rx0, py0 + 382, rx1, py0 + 436), "Toàn màn hình")

    # Account section
    d.text((rx0, py0 + 468), "TÀI KHOẢN", font=get_font("display", 23, 750), fill=(*C["highlight"], 255))
    d.rounded_rectangle([rx0, py0 + 506, rx1, py0 + 594], radius=16, fill=(*C["panel_bg_deep"], 240), outline=(*C["border_gold"], 180), width=2)
    d.text((rx0 + 22, py0 + 520), "Nguyễn Minh An", font=get_font("display", 24, 750), fill=(*C["text"], 255))
    d.text((rx0 + 22, py0 + 556), "Tên đăng nhập: an.nm.7a1  ·  Lớp 7A1", font=get_font("body", 17, 500), fill=(*C["text_muted"], 255))

    draw_button(canvas, (rx0, py0 + 616, rx0 + 266, py0 + 680), "ĐĂNG XUẤT", style="ghost", font_size=22, icon_fn=ic_exit, radius=14)
    draw_button(canvas, (rx0 + 286, py0 + 616, rx1, py0 + 680), "THOÁT GAME", style="ghost", font_size=22, icon_fn=ic_cross, radius=14)

    # Bottom note + Close
    d.text((px0 + 36, py1 - 62), "Thiết lập âm thanh & chất lượng được lưu ngay. Đổi độ phân giải có xác nhận 10 giây.", font=get_font("body", 17, 500), fill=(*C["text_muted"], 255))
    draw_button(canvas, (px1 - 240, py1 - 82, px1 - 36, py1 - 26), "ĐÓNG", style="primary", font_size=24, radius=14)

    save_webp(canvas, "OVL-SETTINGS.webp")


# ==============================================================================
# 17. OVL-CREDITS.webp — Ghi công asset & font (UX_SPEC §1.8b, trên SCR-ISLAND)
# ==============================================================================
def render_ovl_credits():
    canvas = load_ui_bg("SCR-ISLAND.webp", blur=4, scrim_alpha=170)
    d = ImageDraw.Draw(canvas)

    px0, py0, px1, py1 = 420, 128, 1500, 952
    draw_panel(canvas, (px0, py0, px1, py1), radius=28, alpha=248, gold_border=True, header_h=72)
    d.text((px0 + 36, py0 + 20), "GHI CÔNG TÀI NGUYÊN & PHÔNG CHỮ", font=get_font("display", 30, 800), fill=(*C["text_accent"], 255))
    draw_icon_btn(canvas, px1 - 42, py0 + 38, 44, ic_cross, bg=(*C["panel_bg_deep"], 240), border=(*C["border_gold"], 220))

    d.text((px0 + 36, py0 + 92), "Danh sách tài nguyên bên thứ ba và bộ font OFL được sử dụng trong Đảo Tri Thức v0.1:", font=get_font("body", 19, 500), fill=(*C["text_muted"], 255))

    credits = [
        ("Baloo 2 (Font tiêu đề & HUD)", "Ek Type", "fonts.google.com/specimen/Baloo+2", "SIL OFL 1.1", False),
        ("Be Vietnam Pro (Font nội dung tiếng Việt)", "BetterGUI / Gabriel Lam", "fonts.google.com/specimen/Be+Vietnam+Pro", "SIL OFL 1.1", False),
        ("JetBrains Mono (Font mã nguồn Python)", "JetBrains s.r.o.", "jetbrains.com/lp/mono", "SIL OFL 1.1", False),
        ("UI Pack (430 vector UI assets)", "Kenney.nl", "kenney.nl/assets/ui-pack", "CC0 1.0", True),
        ("Free Casual GUI", "Sky Den Games", "assetstore.unity.com/packages/2d/gui/free-casual-gui-332804", "Unity Asset Store EULA", True),
    ]

    cy = py0 + 132
    for title, author, url, lic, modified in credits:
        d.rounded_rectangle([px0 + 36, cy, px1 - 56, cy + 106], radius=14, fill=(*C["panel_inset"], 235), outline=(*C["border_light"], 150), width=2)
        d.text((px0 + 56, cy + 14), title, font=get_font("display", 22, 750), fill=(*C["text"], 255))
        d.text((px0 + 56, cy + 46), f"Tác giả: {author}   ·   Giấy phép: {lic}", font=get_font("body", 17, 600), fill=(*C["text_muted"], 255))
        d.text((px0 + 56, cy + 74), url, font=get_font("code", 15, 500), fill=(*C["info"], 255))
        if modified:
            draw_chip(canvas, (px1 - 210, cy + 16, px1 - 74, cy + 48), "Đã chỉnh sửa", bg_col=(*C["panel_bg_deep"], 240), border_col=(*C["border_gold"], 210), font_size=14)
        cy += 118

    # Scrollbar track + thumb on right edge
    sb_x = px1 - 36
    d.rounded_rectangle([sb_x, py0 + 132, sb_x + 12, py1 - 104], radius=6, fill=(*C["panel_bg_deep"], 230))
    d.rounded_rectangle([sb_x, py0 + 132, sb_x + 12, py0 + 390], radius=6, fill=(*C["border_light"], 220))

    draw_button(canvas, (px1 - 240, py1 - 84, px1 - 36, py1 - 26), "ĐÓNG", style="primary", font_size=24, radius=14)
    save_webp(canvas, "OVL-CREDITS.webp")


# ==============================================================================
# 18. OVL-TUTORIAL.webp — Hướng dẫn lần đầu (spotlight trên SCR-REGION)
# ==============================================================================
def render_ovl_tutorial():
    base = load_ui_bg("SCR-REGION.webp", blur=0, scrim_alpha=0)

    # Dark scrim with bright spotlight cutout around Đảo của An (center-bottom on SCR-REGION)
    scrim = Image.new("RGBA", (1920, 1080), (5, 11, 24, 175))
    mask = Image.new("L", (1920, 1080), 175)
    md = ImageDraw.Draw(mask)
    # Spotlight oval around An's island
    sx0, sy0, sx1, sy1 = 685, 485, 1225, 925
    md.ellipse([sx0, sy0, sx1, sy1], fill=0)
    mask = mask.filter(ImageFilter.GaussianBlur(18))
    scrim.putalpha(mask)
    base.alpha_composite(scrim)

    d = ImageDraw.Draw(base)
    # Bright cyan highlight ring around spotlight
    d.ellipse([sx0 + 8, sy0 + 8, sx1 - 8, sy1 - 8], outline=(*C["highlight"], 245), width=4)

    # Coach-mark pointer arrow from card down to spotlight
    d.polygon([(955, 488), (925, 444), (985, 444)], fill=(*C["border_gold"], 255))

    # Coach-mark card
    px0, py0, px1, py1 = 590, 134, 1330, 448
    draw_panel(base, (px0, py0, px1, py1), radius=26, alpha=248, gold_border=True, header_h=64)
    d.text((px0 + 30, py0 + 18), "HƯỚNG DẪN NHANH · ĐẢO CỦA EM", font=get_font("display", 26, 800), fill=(*C["text_accent"], 255))
    draw_chip(base, (px1 - 154, py0 + 14, px1 - 24, py0 + 50), "Bước 2 / 5", bg_col=(*C["panel_inset"], 255), border_col=(*C["highlight"], 230), font_size=16)

    draw_text_wrapped(
        d, px0 + 34, py0 + 88, (px1 - px0) - 68,
        "Đây là hòn đảo riêng của em trong vùng biển lớp 7A1. Nhấn vào đảo để xây dựng công trình, nâng cấp pháo đài và nhận nhiệm vụ ôn luyện Python!",
        get_font("body", 21, 500), C["text"], line_spacing=8
    )

    # 5 step dots
    dx = px0 + 36
    dy = py1 - 56
    for i in range(5):
        col = C["primary"] if i == 1 else (C["success_border"] if i < 1 else C["disabled_bg"])
        r = 9 if i == 1 else 7
        d.ellipse([dx - r, dy - r, dx + r, dy + r], fill=(*col, 255), outline=(*C["border_light"], 180), width=1)
        dx += 28

    draw_button(base, (px1 - 404, py1 - 86, px1 - 224, py1 - 26), "BỎ QUA", style="ghost", font_size=22, radius=14)
    draw_button(base, (px1 - 208, py1 - 86, px1 - 28, py1 - 26), "TIẾP THEO", style="primary", font_size=24, icon_fn=ic_play, radius=14)

    save_webp(base, "OVL-TUTORIAL.webp")


if __name__ == "__main__":
    render_scr_boot()
    render_scr_login()
    render_ovl_island_name()
    render_scr_visit()
    render_pnl_build()
    render_pnl_upgrade()
    render_scr_missions()
    render_scr_mission_preview()
    render_pnl_unit_upgrade()
    render_scr_result()
    render_scr_contest()
    render_ovl_reward()
    render_ovl_confirm()
    render_ovl_toast()
    render_ovl_reconnect()
    render_ovl_settings()
    render_ovl_credits()
    render_ovl_tutorial()
    print("ALL 18 LO 2 MOCKUPS RENDERED SUCCESSFULLY.")
