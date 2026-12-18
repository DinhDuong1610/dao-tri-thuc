"""Chuyển bảng tính CSV (một dòng một câu) thành file bộ đề JSON schemaVersion 1.

Chỉ dùng thư viện chuẩn. Sau khi chuyển, tự chạy validate.py và in lỗi nếu có.
Hướng dẫn cột và giá trị: content/README.md.
"""

import argparse
import csv
import importlib.util
import io
import json
from pathlib import Path
import re
import sys
import unicodedata


_SPEC = importlib.util.spec_from_file_location(
    "validate", Path(__file__).resolve().parent / "validate.py")
validate = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(validate)

COLUMNS = [
    "ma_yeu_cau", "ten_yeu_cau", "dot", "thu_tu", "ma_cau", "vai_tro", "dang_cau",
    "de_bai", "ma_python", "lua_chon_a", "lua_chon_b", "lua_chon_c", "lua_chon_d",
    "dap_an", "hien_thi_dap_an", "loi_giai", "bo_qua_hoa_thuong", "gop_khoang_trang",
]
REQUIRED_COLUMNS = {"ma_yeu_cau", "ma_cau", "vai_tro", "dang_cau", "de_bai", "dap_an", "loi_giai"}
IGNORED_PREFIX = "ghi_chu"

ROLES = {"goc": "original", "original": "original",
         "bienthe": "variant", "variant": "variant"}
KINDS = {"chon": "singleChoice", "chon1": "singleChoice", "chonmot": "singleChoice",
         "tracnghiem": "singleChoice", "singlechoice": "singleChoice",
         "dungsai": "trueFalse", "truefalse": "trueFalse",
         "ngan": "shortAnswer", "traloingan": "shortAnswer", "shortanswer": "shortAnswer"}
TRUE_FALSE = {"dung": True, "d": True, "true": True, "sai": False, "s": False, "false": False}
FLAGS = {"": False, "khong": False, "false": False, "0": False,
         "co": True, "x": True, "true": True, "1": True}


class CsvError(ValueError):
    """Lỗi ở bảng tính, kèm số dòng (tính cả dòng tiêu đề như Excel)."""


def key(text):
    """Bỏ dấu, khoảng trắng, gạch để so giá trị người dùng gõ: 'Biến thể' -> 'bienthe'."""
    text = unicodedata.normalize("NFD", text.strip().lower().replace("đ", "d"))
    text = "".join(c for c in text if not unicodedata.combining(c))
    return re.sub(r"[\s_/\-]+", "", text)


def clean(text):
    """NFC, bỏ khoảng trắng hai đầu, đổi xuống dòng Windows thành \\n."""
    return unicodedata.normalize("NFC", text.replace("\r\n", "\n").replace("\r", "\n")).strip()


def clean_code(text):
    """Giữ thụt lề Python; chỉ bỏ dòng trống đầu và khoảng trắng cuối."""
    text = unicodedata.normalize("NFC", text.replace("\r\n", "\n").replace("\r", "\n"))
    lines = [line.rstrip() for line in text.split("\n")]
    while lines and not lines[0]:
        lines.pop(0)
    return "\n".join(lines).rstrip()


def split_answers(text):
    """Tách đáp án ngắn bằng '|'; viết '\\|' khi đáp án chứa dấu '|'."""
    parts = re.split(r"(?<!\\)\|", text)
    return [clean(p.replace("\\|", "|")) for p in parts]


def read_rows(path):
    raw = Path(path).read_bytes()
    try:
        text = raw.decode("utf-8-sig")
    except UnicodeDecodeError as error:
        raise CsvError("File không phải UTF-8. Trong Excel chọn Lưu thành "
                       "'CSV UTF-8 (Comma delimited)'.") from error
    first = text.split("\n", 1)[0]
    # Excel máy đặt vùng Việt Nam có thể lưu CSV bằng dấu chấm phẩy.
    delimiter = ";" if first.count(";") > first.count(",") else ","
    reader = csv.DictReader(io.StringIO(text, newline=""), delimiter=delimiter)
    headers = [h.strip() for h in (reader.fieldnames or [])]
    reader.fieldnames = headers
    unknown = [h for h in headers if h and h not in COLUMNS and not h.startswith(IGNORED_PREFIX)]
    if unknown:
        raise CsvError(f"Dòng 1: cột lạ {', '.join(unknown)}. Cột hợp lệ: {', '.join(COLUMNS)} "
                       f"(cột bắt đầu bằng '{IGNORED_PREFIX}' được bỏ qua).")
    missing = sorted(REQUIRED_COLUMNS - set(headers))
    if missing:
        raise CsvError(f"Dòng 1: thiếu cột {', '.join(missing)}.")
    rows = []
    for number, row in enumerate(reader, start=2):
        values = {c: (row.get(c) or "") for c in COLUMNS}
        if any(v.strip() for v in values.values()):
            rows.append((number, values))
    if not rows:
        raise CsvError("Bảng tính không có câu nào.")
    return rows


def to_int(text, number, column):
    try:
        return int(clean(text))
    except ValueError as error:
        raise CsvError(f"Dòng {number}, cột {column}: phải là số nguyên, đang là '{text}'.") from error


def build_question(number, row):
    def need(column):
        value = clean(row[column])
        if not value:
            raise CsvError(f"Dòng {number}: cột {column} không được để trống.")
        return value

    role = ROLES.get(key(row["vai_tro"]))
    if role is None:
        raise CsvError(f"Dòng {number}, cột vai_tro: dùng 'gốc' hoặc 'biến thể'.")
    kind = KINDS.get(key(row["dang_cau"]))
    if kind is None:
        raise CsvError(f"Dòng {number}, cột dang_cau: dùng 'chọn', 'đúng sai' hoặc 'ngắn'.")
    question = {"code": need("ma_cau"), "role": role, "kind": kind, "prompt": need("de_bai")}
    code_block = clean_code(row["ma_python"])
    if code_block:
        question["codeBlock"] = code_block
    answer = need("dap_an")
    if kind == "singleChoice":
        question["options"] = [{"id": letter, "text": clean(row[f"lua_chon_{letter}"])}
                               for letter in "abcd" if clean(row[f"lua_chon_{letter}"])]
        question["correctOptionId"] = answer.lower()
    elif kind == "trueFalse":
        value = TRUE_FALSE.get(key(answer))
        if value is None:
            raise CsvError(f"Dòng {number}, cột dap_an: câu đúng/sai chỉ ghi 'Đúng' hoặc 'Sai'.")
        question["correctAnswer"] = value
    else:
        flags = {}
        for column in ("bo_qua_hoa_thuong", "gop_khoang_trang"):
            flag = FLAGS.get(key(row[column]))
            if flag is None:
                raise CsvError(f"Dòng {number}, cột {column}: để trống hoặc ghi 'có'.")
            flags[column] = flag
        question["acceptedAnswers"] = split_answers(row["dap_an"])
        question["trimEdges"] = True
        question["ignoreCase"] = flags["bo_qua_hoa_thuong"]
        question["collapseSpaces"] = flags["gop_khoang_trang"]
    display = clean(row["hien_thi_dap_an"])
    if display:
        question["answerDisplay"] = display
    question["explanation"] = need("loi_giai")
    return question


def build_requirements(rows, lines=None):
    """lines (nếu có) nhận ánh xạ (i yêu cầu, j câu) -> số dòng CSV để báo lỗi theo dòng."""
    requirements = []
    current = None
    for number, row in rows:
        code = clean(row["ma_yeu_cau"])
        if code and (current is None or code != current["code"]):
            if any(r["code"] == code for r in requirements):
                raise CsvError(f"Dòng {number}: yêu cầu '{code}' đã xuất hiện ở trên; "
                               "các câu của một yêu cầu phải nằm liền nhau.")
            current = {"code": code, "title": clean(row["ten_yeu_cau"]),
                       "waveGroup": to_int(row["dot"], number, "dot"),
                       "order": to_int(row["thu_tu"], number, "thu_tu"), "questions": []}
            if not current["title"]:
                raise CsvError(f"Dòng {number}: dòng đầu của yêu cầu phải có ten_yeu_cau.")
            requirements.append(current)
        elif current is None:
            raise CsvError(f"Dòng {number}: dòng đầu tiên phải có ma_yeu_cau.")
        else:
            # Dòng sau của cùng yêu cầu được để trống tên/đợt/thứ tự; nếu ghi thì phải khớp.
            for column, field in (("ten_yeu_cau", "title"), ("dot", "waveGroup"),
                                  ("thu_tu", "order")):
                text = clean(row[column])
                if text and str(current[field]) != text:
                    raise CsvError(f"Dòng {number}, cột {column}: khác dòng đầu của yêu cầu "
                                   f"'{current['code']}'. Để trống hoặc ghi giống.")
        if lines is not None:
            lines[(len(requirements) - 1, len(current["questions"]))] = number
        current["questions"].append(build_question(number, row))
    return requirements


def build_set(rows, *, code, title, grade, pass_threshold, version=1, reward_scope_id=None,
              status="draft", mandatory=(), approved_by=None, approved_at=None, lines=None):
    requirements = build_requirements(rows, lines)
    groups = max(r["waveGroup"] for r in requirements)
    used = {r["waveGroup"] for r in requirements}
    gaps = [g for g in range(1, groups + 1) if g not in used]
    if min(used) < 1:
        raise CsvError("Cột dot phải từ 1 trở lên.")
    if gaps:
        raise CsvError("Cột dot phải đánh số liên tục từ 1 (1, 2, 3…); "
                       f"đang thiếu đợt {', '.join(map(str, gaps))}.")
    data = {
        "schemaVersion": 1,
        "code": code,
        "rewardScopeId": reward_scope_id or code,
        "title": unicodedata.normalize("NFC", title).strip(),
        "subject": "python",
        "grade": grade,
        "version": version,
        "passThreshold": pass_threshold,
        "waveGroupSizes": [sum(r["waveGroup"] == g for r in requirements)
                           for g in range(1, groups + 1)],
        "mandatoryRequirementCodes": list(mandatory),
        "status": status,
    }
    if approved_by or approved_at:
        data["approval"] = {"approvedBy": approved_by or "", "approvedAt": approved_at or ""}
    data["requirements"] = requirements
    return data


def csv_line(path, lines):
    """Đổi đường dẫn lỗi 'requirements[i].questions[j]...' thành số dòng CSV."""
    match = re.match(r"requirements\[(\d+)\](?:\.questions\[(\d+)\])?", path)
    if not match:
        return None
    i, j = int(match.group(1)), int(match.group(2) or 0)
    return lines.get((i, j))


def main(argv=None):
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description="Chuyển CSV soạn đề thành file bộ đề JSON.")
    parser.add_argument("csv", help="File CSV UTF-8 theo mẫu content/examples/template.")
    parser.add_argument("--out", required=True, help="Đường dẫn file JSON sẽ ghi.")
    parser.add_argument("--code", required=True, help="Mã bộ đề, ví dụ py-lists.")
    parser.add_argument("--title", required=True, help="Tên bộ đề hiển thị.")
    parser.add_argument("--grade", required=True, type=int, help="Khối lớp, ví dụ 8.")
    parser.add_argument("--pass-threshold", required=True, type=int,
                        help="Số yêu cầu cần đạt để qua bộ đề.")
    parser.add_argument("--version", type=int, default=1)
    parser.add_argument("--reward-scope-id", help="Mặc định bằng --code.")
    parser.add_argument("--status", choices=["draft", "synthetic", "approved"], default="draft")
    parser.add_argument("--mandatory", default="",
                        help="Mã yêu cầu bắt buộc, cách nhau bằng dấu phẩy.")
    parser.add_argument("--approved-by")
    parser.add_argument("--approved-at", help="Ngày duyệt YYYY-MM-DD.")
    args = parser.parse_args(argv)
    lines = {}
    try:
        data = build_set(
            read_rows(args.csv), code=args.code, title=args.title, grade=args.grade,
            pass_threshold=args.pass_threshold, version=args.version,
            reward_scope_id=args.reward_scope_id, status=args.status,
            mandatory=[m.strip() for m in args.mandatory.split(",") if m.strip()],
            approved_by=args.approved_by, approved_at=args.approved_at, lines=lines)
    except (OSError, CsvError) as error:
        print(f"Lỗi bảng tính: {error}", file=sys.stderr)
        return 2
    Path(args.out).write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n",
                              encoding="utf-8")
    errors = validate.validate(data)
    for error in errors:
        line = csv_line(error["path"], lines)
        where = f" (dòng {line})" if line else ""
        print(f"{error['path']}{where}: {error['code']}: {error['message']}")
    if errors:
        print(f"Đã ghi {args.out} nhưng bộ đề CHƯA hợp lệ ({len(errors)} lỗi).")
        return 1
    print(f"Đã ghi {args.out}. Bộ đề hợp lệ.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
