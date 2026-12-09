#!/usr/bin/env python3
"""Kiểm tra bảng chuỗi tiếng Việt vi.json và đối chiếu với TUTORIAL, UX_SPEC, API_CONTRACT, UXML.

Chạy từ thư mục gốc repo:
    python tools/ui/strings/check_strings.py

Mã thoát:
    0 — Tất cả kiểm tra đạt (0 lỗi)
    1 — Có lỗi cần sửa
"""

from __future__ import annotations

import glob
import json
import os
import re
import sys
import unicodedata
import xml.etree.ElementTree as ET
from pathlib import Path

# Bảo đảm in tiếng Việt UTF-8 trên Windows console
for _stream in (sys.stdout, sys.stderr):
    if hasattr(_stream, "reconfigure"):
        _stream.reconfigure(encoding="utf-8", errors="replace")

REPO_ROOT = Path(__file__).resolve().parents[3]
VI_JSON_PATH = REPO_ROOT / "unity/Assets/_Project/Data/Localization/vi.json"
TUTORIAL_PATH = REPO_ROOT / "docs/ux/TUTORIAL.md"
UX_SPEC_PATH = REPO_ROOT / "docs/ux/UX_SPEC.md"
API_CONTRACT_PATH = REPO_ROOT / "docs/tech/API_CONTRACT.md"
UXML_ROOT = REPO_ROOT / "unity/Assets/_Project/UI/UXML"

# Bảng giới hạn độ dài hiển thị chép từ docs/ux/UX_SPEC.md §4.4
LENGTH_LIMITS = {
    "primary_button": 18,          # Nút chính (vd "TIẾP TỤC BỐ TRÍ")
    "secondary_button_or_tab": 14, # Nút phụ / tab
    "island_name_tag": 20,         # Name tag đảo (tên HS), 1 dòng
    "island_name": 24,             # Tên đảo
    "toast": 60,                   # Toast, 1–2 dòng
    "question_prompt": 200,        # Đề câu hỏi (dài hơn cuộn)
    "answer_option": 60,           # Đáp án A–D, tối đa 2 dòng
    "explanation": 240,            # Giải thích
}

PRIMARY_BUTTON_KEYS = {
    "cmp-mission-card.btn-open.continue",
    "cmp-mission-card.btn-open.practice",
    "cmp-mission-card.btn-open.start",
    "cmp-mission-hud.btn-resume.label",
    "ovl-confirm.btn-confirm.label",
    "ovl-confirm.btn-relogin.label",
    "ovl-island-name.btn-save-name.label",
    "ovl-reconnect.btn-retry-now.label",
    "ovl-reward.btn-reward-ok.label",
    "pnl-build.btn-confirm-build.label",
    "pnl-unit-upgrade.btn-unit-upgrade.label",
    "pnl-upgrade.btn-upgrade.label",
    "scr-boot.btn-retry.label",
    "scr-contest.btn-start-attempt.label",
    "scr-island.btn-save-layout.label",
    "scr-login.btn-login.label",
    "scr-login.btn-login.pending",
    "scr-mission-preview.btn-start.continue",
    "scr-mission-preview.btn-start.label",
    "scr-pve.btn-continue.label",
    "scr-pve.btn-start-wave.label",
    "scr-pve.btn-submit-answer.label",
    "scr-region.btn-open-contest.label",
    "scr-result.btn-home.label",
    "tutorial.btn-finish.label",
    "tutorial.btn-next.label",
}

SECONDARY_OR_TAB_KEYS = {
    "cmp-hud.btn-back.label",
    "cmp-mission-hud.btn-pause-settings.label",
    "ovl-confirm.btn-cancel.label",
    "ovl-reconnect.btn-quit.label",
    "ovl-settings.btn-credits.label",
    "ovl-settings.btn-logout.label",
    "ovl-settings.btn-quit.label",
    "ovl-settings.btn-replay-tutorial.label",
    "pnl-build.btn-cancel-build.label",
    "pnl-build.btn-rotate.label",
    "scr-contest.btn-back.label",
    "scr-island.btn-cancel-layout.label",
    "scr-island.btn-menu-build.label",
    "scr-island.btn-menu-contest.label",
    "scr-island.btn-menu-missions.label",
    "scr-island.btn-store-item.label",
    "scr-login.btn-toggle-password.hide",
    "scr-login.btn-toggle-password.show",
    "scr-mission-preview.btn-back.label",
    "scr-missions.btn-back.label",
    "scr-missions.tab-done.format",
    "scr-missions.tab-open.format",
    "scr-region.tab-activity.label",
    "scr-region.tab-leaderboard.label",
    "scr-result.btn-review.format",
    "scr-visit.btn-back.label",
    "tutorial.btn-skip.label",
}

# Dữ liệu mẫu động trong UXML (tên HS, tên bài, tên công trình/quân, số liệu, code mẫu...)
# không phải chuỗi cố định nên không cần khóa riêng.
UXML_DYNAMIC_SAMPLES = {
    # Số liệu / dữ liệu mẫu thuần
    "3", "6", "10", "12", "120", "160",
    # Tên HS, tên đảo, tên bài, tên quân/công trình mẫu
    "Nguyễn Minh An", "Trần Gia Huy", "Đảo của An", "Đảo Rồng",
    "Kho chứa", "Xưởng máy", "Xạ thủ",
    "Bài 3: Vòng lặp for trong Python",
    # Dữ liệu mẫu trong CreditRow
    "Baloo 2 Font Family", "OFL 1.1", "https://fonts.google.com/specimen/Baloo+2",
    # Nội dung câu hỏi / code / giải thích mẫu trong SCR-PVE
    "Đoạn lệnh sau in ra kết quả nào?",
    "1  tong = 0\n2  for i in range(1, 4):\n3      tong = tong + i\n4  print(tong)",
    "range(1, 4) sinh ra 1, 2, 3 nên tổng là 1 + 2 + 3 = 6.",
    # Tác dụng công trình mẫu trong PNL-UPGRADE
    "+15% vật liệu thưởng từ nhiệm vụ và tăng độ bền phòng thủ.",
    # Huy hiệu mẫu trong SCR-VISIT
    "Hạng 1 Contest", "Chuyên cần",
}

# Placeholder cũ trong UXML đã được rút gọn trong vi.json để đạt giới hạn độ dài §4.4
UXML_RENAMED_PLACEHOLDERS = {
    "ÔN YÊU CẦU (1)": "scr-result.btn-review.format",
}


def load_vi_json(path: Path) -> tuple[dict[str, str], list[str]]:
    errors: list[str] = []
    raw_bytes = path.read_bytes()
    if raw_bytes.startswith(b"\xef\xbb\xbf"):
        errors.append("vi.json có UTF-8 BOM (quy ước UTF-8 không BOM).")
    try:
        raw_text = raw_bytes.decode("utf-8")
    except UnicodeDecodeError as exc:
        return {}, [f"vi.json không phải UTF-8 hợp lệ: {exc}"]

    duplicates: list[str] = []

    def check_dups(pairs: list[tuple[str, object]]) -> dict[str, object]:
        seen: set[str] = set()
        out: dict[str, object] = {}
        for k, v in pairs:
            if k in seen:
                duplicates.append(k)
            seen.add(k)
            out[k] = v
        return out

    try:
        data = json.loads(raw_text, object_pairs_hook=check_dups)
    except json.JSONDecodeError as exc:
        return {}, [f"vi.json không phải JSON hợp lệ: {exc}"]

    if duplicates:
        errors.append(f"Có khóa trùng trong vi.json: {', '.join(sorted(set(duplicates)))}")

    if not isinstance(data, dict):
        return {}, ["vi.json phải là JSON object phẳng (key -> string)."]

    typed: dict[str, str] = {}
    keys_order = list(data.keys())
    if keys_order != sorted(keys_order):
        errors.append("Các khóa trong vi.json chưa được sắp xếp theo thứ tự bảng chữ cái.")

    for k, v in data.items():
        if not isinstance(k, str) or not k.strip():
            errors.append(f"Khóa rỗng hoặc không hợp lệ: {k!r}")
            continue
        if not isinstance(v, str):
            errors.append(f"Giá trị của '{k}' phải là chuỗi (không lồng object/array), gặp {type(v).__name__}.")
            continue
        if not v.strip():
            errors.append(f"Chuỗi rỗng ở khóa '{k}'.")
        if unicodedata.normalize("NFC", k) != k:
            errors.append(f"Khóa không ở dạng Unicode NFC: '{k}'.")
        if unicodedata.normalize("NFC", v) != v:
            errors.append(f"Giá trị không ở dạng Unicode NFC ở khóa '{k}'.")
        # Kiểm tra ký tự '?' kẹt giữa chữ (dấu hiệu lỗi mã hóa cp1252)
        if re.search(r"[A-Za-zÀ-ỹ]\?[A-Za-zÀ-ỹ]", v):
            errors.append(f"Nghi ngờ lỗi mã hóa tiếng Việt ('?' giữa chữ) ở khóa '{k}': {v!r}")
        typed[k] = v

    return typed, errors


def check_placeholders(data: dict[str, str]) -> list[str]:
    errors: list[str] = []
    valid_name = re.compile(r"^[a-z][a-z0-9_]*$")
    for k, v in data.items():
        depth = 0
        buf: list[str] = []
        for ch in v:
            if ch == "{":
                if depth > 0:
                    errors.append(f"Dấu '{{' lồng nhau ở khóa '{k}': {v!r}")
                    break
                depth = 1
                buf = []
            elif ch == "}":
                if depth == 0:
                    errors.append(f"Dấu '}}' thừa không có '{{' ở khóa '{k}': {v!r}")
                    break
                name = "".join(buf)
                if not valid_name.match(name):
                    errors.append(f"Tên tham số '{{{name}}}' không hợp lệ ở khóa '{k}' (chỉ dùng snake_case chữ thường).")
                depth = 0
            elif depth == 1:
                buf.append(ch)
        if depth != 0:
            errors.append(f"Dấu '{{' chưa đóng ở khóa '{k}': {v!r}")
    return errors


def _sample_rendered_len(text: str) -> int:
    # Thay tham số bằng giá trị đại diện ngắn (2 ký tự) để kiểm giới hạn độ dài thực tế
    rendered = re.sub(r"\{[a-z][a-z0-9_]*\}", "99", text)
    return len(rendered)


def check_lengths(data: dict[str, str]) -> list[str]:
    errors: list[str] = []
    for k, v in data.items():
        if k in PRIMARY_BUTTON_KEYS:
            limit = LENGTH_LIMITS["primary_button"]
            if _sample_rendered_len(v) > limit:
                errors.append(f"Nút chính '{k}' vượt {limit} ký tự (§4.4): {v!r} ({_sample_rendered_len(v)})")
        elif k in SECONDARY_OR_TAB_KEYS:
            limit = LENGTH_LIMITS["secondary_button_or_tab"]
            if _sample_rendered_len(v) > limit:
                errors.append(f"Nút phụ/tab '{k}' vượt {limit} ký tự (§4.4): {v!r} ({_sample_rendered_len(v)})")
        elif ".toast." in k or k.startswith("cmp-toast."):
            limit = LENGTH_LIMITS["toast"]
            if _sample_rendered_len(v) > limit:
                errors.append(f"Toast '{k}' vượt {limit} ký tự (§4.4): {v!r} ({_sample_rendered_len(v)})")
        elif k == "ovl-island-name.txt-island-name.default":
            limit = LENGTH_LIMITS["island_name"]
            if _sample_rendered_len(v) > limit:
                errors.append(f"Tên đảo mặc định '{k}' vượt {limit} ký tự (§4.4): {v!r}")
        elif k.startswith("cmp-answer-option."):
            limit = LENGTH_LIMITS["answer_option"]
            if _sample_rendered_len(v) > limit:
                errors.append(f"Đáp án '{k}' vượt {limit} ký tự (§4.4): {v!r}")
    return errors


def check_tutorial_refs(data: dict[str, str]) -> tuple[int, list[str]]:
    errors: list[str] = []
    text = TUTORIAL_PATH.read_text(encoding="utf-8")
    # Tìm các khóa vi.json cụ thể được nhắc trong backtick (loại mẫu có {1..5})
    candidates = sorted(set(re.findall(r"`([a-z][a-z0-9-]+(?:\.[a-z0-9_-]+)+)`", text)))
    checked = 0
    for key in candidates:
        if key.endswith((".md", ".uxml", ".json", ".csv")):
            continue
        # Bỏ các ID bước rút gọn (tutorial.step1..5) vốn chỉ là ID bước, khóa thật là .title/.body
        if re.fullmatch(r"tutorial\.step[1-5]", key):
            for suffix in (".title", ".body"):
                full = key + suffix
                checked += 1
                if full not in data:
                    errors.append(f"Khóa '{full}' (từ {key} trong TUTORIAL.md) không có trong vi.json.")
            continue
        checked += 1
        if key not in data:
            errors.append(f"Khóa '{key}' dùng trong docs/ux/TUTORIAL.md không có trong vi.json.")
    return checked, errors


def check_ux_spec_46(data: dict[str, str]) -> tuple[int, list[str]]:
    errors: list[str] = []
    text = UX_SPEC_PATH.read_text(encoding="utf-8")
    m = re.search(r"### 4\.6 .*?\n(.*?)(?:\n\n|\Z)", text, re.S)
    if not m:
        return 0, ["Không tìm thấy mục 4.6 trong docs/ux/UX_SPEC.md."]
    section = m.group(1)
    count = 0
    for line in section.splitlines():
        row = re.match(r"^\|\s*`([^`]+)`\s*\|\s*(.+?)\s*\|$", line.strip())
        if not row:
            continue
        k, expected = row.group(1), unicodedata.normalize("NFC", row.group(2))
        count += 1
        if k not in data:
            errors.append(f"Thiếu khóa §4.6 trong vi.json: '{k}'")
        elif data[k] != expected:
            errors.append(f"Khóa §4.6 '{k}' khác nội dung UX_SPEC:\n  vi.json: {data[k]!r}\n  UX_SPEC: {expected!r}")
    return count, errors


def check_api_errors(data: dict[str, str]) -> tuple[int, list[str]]:
    errors: list[str] = []
    text = API_CONTRACT_PATH.read_text(encoding="utf-8")
    codes = sorted(set(re.findall(r"`([A-Z][A-Z0-9_]{2,})`", text)))
    for code in codes:
        k = f"error.{code}"
        if k not in data:
            errors.append(f"Thiếu khóa mã lỗi API_CONTRACT: '{k}'")
    return len(codes), errors


def _template_to_regex(template: str) -> re.Pattern[str]:
    parts = re.split(r"(\{[a-z][a-z0-9_]*\})", template)
    pattern = "".join(r".+" if p.startswith("{") and p.endswith("}") else re.escape(p) for p in parts)
    return re.compile(f"^{pattern}$", re.S)


def check_uxml_coverage(data: dict[str, str]) -> tuple[dict[str, int], list[tuple[str, str, str]]]:
    exact_values = set(data.values())
    template_regexes = [_template_to_regex(v) for v in data.values() if "{" in v]

    stats = {"files": 0, "total": 0, "exact": 0, "template": 0, "dynamic_sample": 0, "uncovered": 0}
    uncovered: list[tuple[str, str, str]] = []

    uxml_files = sorted(glob.glob(str(UXML_ROOT / "**" / "*.uxml"), recursive=True))
    stats["files"] = len(uxml_files)

    for fpath in uxml_files:
        rel = os.path.relpath(fpath, UXML_ROOT).replace("\\", "/")
        tree = ET.parse(fpath)
        root = tree.getroot()
        for elem in root.iter():
            tag = elem.tag.split("}")[-1]
            name = elem.attrib.get("name", "")
            for attr in ("text", "label", "value", "placeholder-text", "tooltip"):
                val = elem.attrib.get(attr)
                if val is None or not val.strip():
                    continue
                if tag in ("Toggle", "Slider", "ProgressBar") and attr == "value":
                    continue
                # UXML có thể chứa literal '\n' (2 ký tự) hoặc newline thật
                norm_val = unicodedata.normalize("NFC", val.replace("\\n", "\n"))
                stats["total"] += 1

                if norm_val in exact_values:
                    stats["exact"] += 1
                elif norm_val in UXML_RENAMED_PLACEHOLDERS:
                    stats["template"] += 1
                elif norm_val in UXML_DYNAMIC_SAMPLES:
                    stats["dynamic_sample"] += 1
                elif any(rx.match(norm_val) for rx in template_regexes):
                    stats["template"] += 1
                else:
                    stats["uncovered"] += 1
                    uncovered.append((rel, f"{tag}({name or 'unnamed'})[{attr}]", norm_val))

    return stats, uncovered


def main() -> int:
    all_errors: list[str] = []

    data, load_errs = load_vi_json(VI_JSON_PATH)
    all_errors.extend(load_errs)
    if not data:
        for e in all_errors:
            print(f"[FAIL] {e}")
        return 1

    all_errors.extend(check_placeholders(data))
    all_errors.extend(check_lengths(data))

    tut_count, tut_errs = check_tutorial_refs(data)
    all_errors.extend(tut_errs)

    ux46_count, ux46_errs = check_ux_spec_46(data)
    all_errors.extend(ux46_errs)

    api_count, api_errs = check_api_errors(data)
    all_errors.extend(api_errs)

    uxml_stats, uncovered = check_uxml_coverage(data)

    print("=== KẾT QUẢ KIỂM TRA BẢNG CHUỖI (vi.json) ===")
    print(f"- Tổng số khóa vi.json      : {len(data)}")
    print(f"- Đối chiếu TUTORIAL.md     : {tut_count} khóa kiểm tra ({len(tut_errs)} lỗi)")
    print(f"- Đối chiếu UX_SPEC §4.6    : {ux46_count} khóa kiểm tra ({len(ux46_errs)} lỗi)")
    print(f"- Đối chiếu API_CONTRACT    : {api_count} mã lỗi kiểm tra ({len(api_errs)} lỗi)")
    print(
        f"- Quét UXML ({uxml_stats['files']} file)   : {uxml_stats['total']} chuỗi "
        f"(khớp trực tiếp: {uxml_stats['exact']}, khớp mẫu {{x}}: {uxml_stats['template']}, "
        f"dữ liệu mẫu động: {uxml_stats['dynamic_sample']}, chưa có khóa: {uxml_stats['uncovered']})"
    )

    if uncovered:
        print("\n=== CHỮ TRONG UXML CHƯA CÓ KHÓA ===")
        for rel, elem_desc, val in uncovered:
            print(f"  - {rel} :: {elem_desc} = {val!r}")
        all_errors.append(f"Còn {len(uncovered)} chuỗi trong UXML chưa có khóa trong vi.json.")

    if all_errors:
        print(f"\n=== PHÁT HIỆN {len(all_errors)} LỖI ===")
        for e in all_errors:
            print(f"[FAIL] {e}")
        return 1

    print("\n[PASS] Tất cả kiểm tra vi.json, TUTORIAL.md, UX_SPEC §4.6, API_CONTRACT và UXML đều đạt!")
    return 0


if __name__ == "__main__":
    sys.exit(main())
