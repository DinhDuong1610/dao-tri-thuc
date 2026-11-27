"""Kiểm bộ đề schemaVersion 1, chỉ dùng thư viện chuẩn Python.

Schema walker cố ý chỉ hỗ trợ các keyword có trong schema đi kèm; không phải
trình JSON Schema tổng quát. Lỗi cấu trúc chặn bước ngữ nghĩa để tránh lỗi dây chuyền.
"""

import argparse
import json
from pathlib import Path
import sys
import unicodedata


ROOT = Path(__file__).resolve().parents[2]
SCHEMA_PATH = ROOT / "content/schema/question-set.schema.json"
DEFAULT_CONFIG = ROOT / "content/config/learning.json"


def read_json(path):
    def reject_constant(value):
        raise ValueError(f"Giá trị JSON không hợp lệ: {value}")

    return json.loads(Path(path).read_text(encoding="utf-8"),
                      parse_constant=reject_constant)


def schema_errors(value, schema, root=None, path=""):
    """Kiểm $ref, oneOf, if/then và toàn bộ keyword ràng buộc của schema này."""
    root = schema if root is None else root
    errors = []

    def add(message, at=path, code="SCHEMA"):
        errors.append({"path": at or "$", "code": code, "message": message})

    if "$ref" in schema:
        target = root
        for part in schema["$ref"].removeprefix("#/").split("/"):
            target = target[part]
        return schema_errors(value, target, root, path)
    types = {"object": lambda v: isinstance(v, dict),
             "array": lambda v: isinstance(v, list),
             "string": lambda v: isinstance(v, str),
             "integer": lambda v: (type(v) is int or
                                    (type(v) is float and v.is_integer())),
             "boolean": lambda v: type(v) is bool}
    if "type" in schema and not types[schema["type"]](value):
        add(f"Phải có kiểu {schema['type']}.")
        return errors
    # JSON true và số 1 phải khác nhau khi so sánh const/enum.
    def equal(left, right):
        if isinstance(left, bool) != isinstance(right, bool):
            return False
        return left == right

    if "const" in schema and not equal(value, schema["const"]):
        add("Giá trị không đúng hằng số quy định.")
    if "enum" in schema and not any(equal(value, x) for x in schema["enum"]):
        add("Giá trị không nằm trong danh sách cho phép.")
    if "oneOf" in schema:
        branches = [schema_errors(value, branch, root, path)
                    for branch in schema["oneOf"]]
        if sum(not branch for branch in branches) != 1:
            # Chọn nhánh theo kind để đường dẫn lỗi có ích khi soạn đề.
            matching = [branch for branch in schema["oneOf"]
                        if isinstance(value, dict) and value.get("kind") ==
                        branch.get("properties", {}).get("kind", {}).get("const")]
            if len(matching) == 1:
                errors.extend(schema_errors(value, matching[0], root, path))
            else:
                add("Câu hỏi phải khớp đúng một dạng câu được hỗ trợ.")
    if isinstance(value, dict):
        for key in schema.get("required", []):
            if key not in value:
                missing_approval = key == "approval" and value.get("status") == "approved"
                add(f"Thiếu trường bắt buộc {key}.", f"{path}.{key}".lstrip("."),
                    "APPROVAL_MISSING" if missing_approval else "SCHEMA")
        properties = schema.get("properties", {})
        for key, item in value.items():
            child_path = f"{path}.{key}".lstrip(".")
            if key in properties:
                errors.extend(schema_errors(item, properties[key], root, child_path))
            elif schema.get("additionalProperties") is False:
                add("Trường không được phép.", child_path)
        if "if" in schema and not schema_errors(value, schema["if"], root, path):
            errors.extend(schema_errors(value, schema.get("then", {}), root, path))
    if isinstance(value, list):
        if len(value) < schema.get("minItems", 0):
            add("Mảng không đủ phần tử.")
        for i, item in enumerate(value):
            if "items" in schema:
                errors.extend(schema_errors(item, schema["items"], root, f"{path}[{i}]"))
    if isinstance(value, str) and len(value) < schema.get("minLength", 0):
        add("Chuỗi không được rỗng.")
    if type(value) in (int, float) and "minimum" in schema and value < schema["minimum"]:
        add("Số nhỏ hơn giá trị tối thiểu.")
    return errors


def validate(data, config=None):
    config = read_json(DEFAULT_CONFIG) if config is None else config
    minimum = config.get("minVariantsPerRequirement") if isinstance(config, dict) else None
    if type(minimum) is not int or minimum < 0:
        raise ValueError("Cấu hình minVariantsPerRequirement phải là số nguyên không âm.")
    errors = schema_errors(data, read_json(SCHEMA_PATH))
    if any(error["code"] == "SCHEMA" for error in errors):
        return errors

    def add(path, code, message):
        errors.append({"path": path, "code": code, "message": message})

    def strings(value, path="", trim=False):
        if isinstance(value, str):
            if not unicodedata.is_normalized("NFC", value) or (trim and value != value.strip()):
                add(path, "NOT_NFC", "Chuỗi phải chuẩn NFC và không có khoảng trắng đầu/cuối.")
        elif isinstance(value, dict):
            for key, item in value.items():
                strings(item, f"{path}.{key}".lstrip("."),
                        key in {"title", "prompt", "explanation", "text", "answerDisplay",
                                "acceptedAnswers", "correctOptionId"})
        elif isinstance(value, list):
            for i, item in enumerate(value):
                strings(item, f"{path}[{i}]", trim)

    strings(data)
    requirements = data["requirements"]
    codes = set()
    question_codes = set()
    for i, requirement in enumerate(requirements):
        path = f"requirements[{i}]"
        if requirement["code"] in codes:
            add(f"{path}.code", "DUPLICATE_CODE", "Mã yêu cầu bị trùng trong bộ đề.")
        codes.add(requirement["code"])
        questions = requirement["questions"]
        if sum(q["role"] == "original" for q in questions) != 1:
            add(f"{path}.questions", "ORIGINAL_COUNT", "Mỗi yêu cầu phải có đúng một câu gốc.")
        if sum(q["role"] == "variant" for q in questions) < minimum:
            add(f"{path}.questions", "TOO_FEW_VARIANTS", f"Cần ít nhất {minimum} biến thể.")
        for j, question in enumerate(questions):
            qpath = f"{path}.questions[{j}]"
            if question["code"] in question_codes:
                add(f"{qpath}.code", "DUPLICATE_CODE", "Mã câu bị trùng trong bộ đề.")
            question_codes.add(question["code"])
            if not question["explanation"].strip():
                add(f"{qpath}.explanation", "EMPTY_EXPLANATION", "Lời giải không được rỗng.")
            if question["kind"] == "singleChoice":
                options = question["options"]
                if not 2 <= len(options) <= 4:
                    add(f"{qpath}.options", "OPTION_COUNT", "Cần từ 2 đến 4 lựa chọn.")
                ids = [o["id"] for o in options]
                if len(set(ids)) != len(ids) or any(x not in ("a", "b", "c", "d") for x in ids):
                    add(f"{qpath}.options", "OPTION_ID", "Mã lựa chọn phải khác nhau và thuộc a–d.")
                if question["correctOptionId"] not in ids:
                    add(f"{qpath}.correctOptionId", "CORRECT_OPTION", "Đáp án đúng phải thuộc các lựa chọn.")
                texts = [unicodedata.normalize("NFC", o["text"]).strip() for o in options]
                if len(set(texts)) != len(texts):
                    add(f"{qpath}.options", "DUPLICATE_OPTION_TEXT", "Các lựa chọn không được trùng chữ.")
            if question["kind"] == "shortAnswer":
                answers = question["acceptedAnswers"]
                if not answers or any(not answer.strip() for answer in answers):
                    add(f"{qpath}.acceptedAnswers", "EMPTY_ACCEPTED", "Phải có đáp án và mọi đáp án phải khác rỗng.")
    sizes = data["waveGroupSizes"]
    if (any(not 1 <= r["waveGroup"] <= len(sizes) for r in requirements) or
            any(sum(r["waveGroup"] == i for r in requirements) != size
                for i, size in enumerate(sizes, 1))):
        add("waveGroupSizes", "WAVE_GROUP_SIZE", "Số yêu cầu mỗi đợt không khớp khai báo.")
    if not 1 <= data["passThreshold"] <= len(requirements):
        add("passThreshold", "THRESHOLD_RANGE", "Ngưỡng đạt phải từ 1 đến số yêu cầu.")
    for i, code in enumerate(data["mandatoryRequirementCodes"]):
        if code not in codes:
            add(f"mandatoryRequirementCodes[{i}]", "MANDATORY_UNKNOWN", "Mã yêu cầu bắt buộc không tồn tại.")
    if sorted(r["order"] for r in requirements) != list(range(1, len(requirements) + 1)):
        add("requirements", "ORDER", "Thứ tự phải khác nhau và liên tục từ 1 đến số yêu cầu.")
    return errors


def main(argv=None):
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description="Kiểm định file bộ đề.")
    parser.add_argument("file")
    parser.add_argument("--json", action="store_true")
    parser.add_argument("--config", default=DEFAULT_CONFIG)
    args = parser.parse_args(argv)
    try:
        errors = validate(read_json(args.file), read_json(args.config))
    except (OSError, ValueError, RecursionError) as error:
        print(f"Không đọc/kiểm được dữ liệu: {error}", file=sys.stderr)
        return 2
    if args.json:
        print(json.dumps({"valid": not errors, "errors": errors}, ensure_ascii=False))
    elif errors:
        for error in errors:
            print(f"{error['path']}: {error['code']}: {error['message']}")
    else:
        print("Bộ đề hợp lệ.")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
