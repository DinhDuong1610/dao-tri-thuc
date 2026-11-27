import importlib.util
import io
import json
import tempfile
import unittest
import unicodedata
from contextlib import redirect_stderr, redirect_stdout
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
_SPEC = importlib.util.spec_from_file_location("validate", ROOT / "tools/content/validate.py")
validate = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(validate)

VECTORS = ROOT / "content/test-vectors/content-validation"
SCHEMA = ROOT / "content/schema/question-set.schema.json"
EXAMPLE = ROOT / "content/examples/sets/demo-python-operators.json"

# Bảng mã lỗi trong spec T-201 (hợp đồng dùng chung web/server).
ALL_CODES = {
    "SCHEMA", "NOT_NFC", "DUPLICATE_CODE", "ORIGINAL_COUNT", "TOO_FEW_VARIANTS",
    "WAVE_GROUP_SIZE", "THRESHOLD_RANGE", "MANDATORY_UNKNOWN", "OPTION_COUNT", "OPTION_ID",
    "CORRECT_OPTION", "DUPLICATE_OPTION_TEXT", "EMPTY_ACCEPTED", "EMPTY_EXPLANATION",
    "ORDER", "APPROVAL_MISSING",
}


def load(path):
    return json.loads(Path(path).read_text(encoding="utf-8"))


def codes_of(data):
    return {e["code"] for e in validate.validate(data)}


def run_cli(*args):
    out, err = io.StringIO(), io.StringIO()
    with redirect_stdout(out), redirect_stderr(err):
        code = validate.main(list(args))
    return code, out.getvalue(), err.getvalue()


class VectorTests(unittest.TestCase):
    def setUp(self):
        self.expected = load(VECTORS / "expected.json")

    def test_every_valid_vector_has_no_errors(self):
        files = sorted((VECTORS / "valid").glob("*.json"))
        self.assertGreaterEqual(len(files), 2)
        for f in files:
            with self.subTest(file=f.name):
                self.assertEqual(validate.validate(load(f)), [])

    def test_every_invalid_vector_gives_exactly_expected_codes(self):
        files = sorted((VECTORS / "invalid").glob("*.json"))
        for f in files:
            with self.subTest(file=f.name):
                self.assertIn(f.name, self.expected, "expected.json thiếu file này")
                self.assertEqual(codes_of(load(f)), set(self.expected[f.name]))

    def test_expected_json_has_no_stale_entries(self):
        names = {f.name for f in (VECTORS / "invalid").glob("*.json")}
        self.assertEqual(set(self.expected) - names, set())

    def test_every_error_code_has_a_vector(self):
        covered = {c for codes in self.expected.values() for c in codes}
        self.assertEqual(ALL_CODES - covered, set())

    def test_validator_emits_only_contract_codes(self):
        for f in (VECTORS / "invalid").glob("*.json"):
            self.assertLessEqual(codes_of(load(f)), ALL_CODES, f.name)


class RuleTests(unittest.TestCase):
    """Đột biến bộ ví dụ hợp lệ để kiểm từng luật độc lập với vector."""

    def setUp(self):
        self.data = load(EXAMPLE)

    def test_example_is_valid_and_synthetic(self):
        self.assertEqual(codes_of(self.data), set())
        self.assertEqual(self.data["status"], "synthetic")
        self.assertEqual(len(self.data["requirements"]), 8)
        self.assertEqual(self.data["waveGroupSizes"], [3, 3, 2])

    def test_every_requirement_has_original_and_two_variants(self):
        for r in self.data["requirements"]:
            roles = [q["role"] for q in r["questions"]]
            self.assertEqual(roles.count("original"), 1, r["code"])
            self.assertGreaterEqual(roles.count("variant"), 2, r["code"])

    def test_content_files_keep_vietnamese_text(self):
        # Chặn lỗi mã hóa của worker (cp1252 thay chữ có dấu bằng '?'): không có '?' giữa chữ.
        import re
        files = [EXAMPLE, *sorted(VECTORS.glob("*/*.json")), SCHEMA]
        for f in files:
            text = f.read_text(encoding="utf-8")
            with self.subTest(file=f.name):
                self.assertIsNone(re.search(r"\w\?\w|\?\?", text))
        self.assertIn("Lệnh sau in ra giá trị nào?", EXAMPLE.read_text(encoding="utf-8"))

    def test_decomposed_unicode_is_rejected(self):
        title = self.data["requirements"][0]["title"]
        self.data["requirements"][0]["title"] = unicodedata.normalize("NFD", title + " ạ")
        self.assertIn("NOT_NFC", codes_of(self.data))

    def test_leading_space_in_prompt_is_rejected(self):
        self.data["requirements"][0]["questions"][0]["prompt"] = " " + self.data["requirements"][0]["questions"][0]["prompt"]
        self.assertIn("NOT_NFC", codes_of(self.data))

    def test_threshold_above_count_is_rejected(self):
        self.data["passThreshold"] = 9
        self.assertEqual(codes_of(self.data), {"THRESHOLD_RANGE"})

    def test_min_variants_comes_from_config(self):
        self.assertEqual(validate.validate(self.data, {"minVariantsPerRequirement": 2}), [])
        self.assertIn("TOO_FEW_VARIANTS", {e["code"] for e in validate.validate(self.data, {"minVariantsPerRequirement": 3})})

    def test_unknown_field_is_schema_error(self):
        self.data["extra"] = 1
        self.assertEqual(codes_of(self.data), {"SCHEMA"})

    def test_approved_without_approval_is_flagged(self):
        self.data["status"] = "approved"
        self.data.pop("approval", None)
        self.assertIn("APPROVAL_MISSING", codes_of(self.data))

    def test_errors_have_path_code_message(self):
        self.data["passThreshold"] = 0
        for e in validate.validate(self.data):
            self.assertEqual(set(e), {"path", "code", "message"})
            self.assertTrue(e["message"])


class SchemaTests(unittest.TestCase):
    def setUp(self):
        self.schema = load(SCHEMA)

    def test_schema_is_closed_at_top_level(self):
        self.assertIs(self.schema.get("additionalProperties"), False)
        for key in ("schemaVersion", "code", "rewardScopeId", "title", "passThreshold",
                    "waveGroupSizes", "requirements", "status"):
            self.assertIn(key, self.schema["required"])

    def test_valid_files_only_use_schema_properties(self):
        props = set(self.schema["properties"])
        for f in (VECTORS / "valid").glob("*.json"):
            with self.subTest(file=f.name):
                data = load(f)
                self.assertLessEqual(set(data), props)
                self.assertLessEqual(set(self.schema["required"]), set(data))

    def test_status_enum_matches_contract(self):
        self.assertEqual(set(self.schema["properties"]["status"]["enum"]), {"draft", "synthetic", "approved"})


class CliTests(unittest.TestCase):
    def test_valid_file_exit_0_json(self):
        code, out, _ = run_cli(str(EXAMPLE), "--json")
        self.assertEqual(code, 0)
        self.assertEqual(json.loads(out), {"valid": True, "errors": []})

    def test_invalid_file_exit_1(self):
        f = next((VECTORS / "invalid").glob("ORDER-*.json"))
        code, out, _ = run_cli(str(f), "--json")
        self.assertEqual(code, 1)
        self.assertFalse(json.loads(out)["valid"])

    def test_missing_or_broken_file_exit_2(self):
        code, _, _ = run_cli(str(ROOT / "khong-co.json"))
        self.assertEqual(code, 2)
        with tempfile.TemporaryDirectory() as d:
            bad = Path(d) / "bad.json"
            bad.write_text("{not json", encoding="utf-8")
            code, _, _ = run_cli(str(bad))
            self.assertEqual(code, 2)


if __name__ == "__main__":
    unittest.main()
