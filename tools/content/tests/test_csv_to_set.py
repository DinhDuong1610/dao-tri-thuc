import importlib.util
import io
import json
import re
import tempfile
import unittest
from contextlib import redirect_stderr, redirect_stdout
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
_SPEC = importlib.util.spec_from_file_location("csv_to_set", ROOT / "tools/content/csv_to_set.py")
conv = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(conv)

TEMPLATE = ROOT / "content/examples/template/question-set-template.csv"
WALKTHROUGH = ROOT / "content/examples/template/vi-du-5-cau.csv"
LISTS_CSV = ROOT / "content/examples/sets/demo-python-lists.csv"
LISTS_JSON = ROOT / "content/examples/sets/demo-python-lists.json"

HEADER = ",".join(conv.COLUMNS)


def run_cli(*args):
    out, err = io.StringIO(), io.StringIO()
    with redirect_stdout(out), redirect_stderr(err):
        code = conv.main(list(args))
    return code, out.getvalue(), err.getvalue()


class ConvertTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.dir = Path(self.tmp.name)

    def tearDown(self):
        self.tmp.cleanup()

    def write_csv(self, text, encoding="utf-8-sig"):
        path = self.dir / "in.csv"
        path.write_bytes(text.encode(encoding))
        return path

    def convert(self, csv_path, *extra):
        out = self.dir / "out.json"
        code, stdout, stderr = run_cli(str(csv_path), "--out", str(out), "--code", "demo",
                                       "--title", "Thử", "--grade", "8",
                                       "--pass-threshold", "1", *extra)
        data = json.loads(out.read_text(encoding="utf-8")) if out.exists() else None
        return code, stdout, stderr, data

    def rows(self, *lines):
        return "\n".join([HEADER, *lines]) + "\n"

    def test_lists_example_matches_its_csv_source(self):
        code, _, _, data = self.convert(
            LISTS_CSV, "--code", "py-lists", "--title", "Danh sách (list) trong Python",
            "--pass-threshold", "4", "--status", "synthetic")
        self.assertEqual(code, 0)
        self.assertEqual(data, json.loads(LISTS_JSON.read_text(encoding="utf-8")))
        self.assertEqual(data["waveGroupSizes"], [2, 2, 1])
        self.assertEqual(len(data["requirements"]), 5)

    def test_template_and_walkthrough_are_valid(self):
        for path in (TEMPLATE, WALKTHROUGH):
            with self.subTest(file=path.name):
                code, stdout, _, data = self.convert(path)
                self.assertEqual(code, 0, stdout)
                self.assertEqual(data["status"], "draft")
                self.assertEqual(data["rewardScopeId"], "demo")
        _, _, _, data = self.convert(WALKTHROUGH)
        self.assertEqual(len(data["requirements"][0]["questions"]), 5)

    def test_template_has_bom_and_expected_header(self):
        raw = TEMPLATE.read_bytes()
        self.assertTrue(raw.startswith(b"\xef\xbb\xbf"))
        header = raw.decode("utf-8-sig").splitlines()[0]
        self.assertEqual(header, HEADER)

    def test_new_files_keep_vietnamese_text(self):
        for path in (TEMPLATE, WALKTHROUGH, LISTS_CSV, LISTS_JSON, ROOT / "content/README.md"):
            text = path.read_text(encoding="utf-8-sig")
            with self.subTest(file=path.name):
                self.assertIsNone(re.search(r"\w\?\w|\?\?", text))
                self.assertIn("ư", text)

    def test_semicolon_delimiter_and_aliases(self):
        text = self.rows(
            "r1,Yêu cầu,1,1,q1,Gốc,Trả lời ngắn,Đề?,,,,,,ABC,,Giải.,có,có",
            "r1,,,,q2,Biến thể,singleChoice,Đề 2?,,x,y,,,A,,Giải.,,",
            ",,,,q3,variant,Đúng / Sai,Đề 3?,,,,,,sai,,Giải.,,",
        ).replace(",", ";")
        code, stdout, _, data = self.convert(self.write_csv(text))
        self.assertEqual(code, 0, stdout)
        q1, q2, q3 = data["requirements"][0]["questions"]
        self.assertEqual((q1["kind"], q1["ignoreCase"], q1["collapseSpaces"], q1["trimEdges"]),
                         ("shortAnswer", True, True, True))
        self.assertEqual((q2["kind"], q2["correctOptionId"]), ("singleChoice", "a"))
        self.assertEqual([o["id"] for o in q2["options"]], ["a", "b"])
        self.assertEqual((q3["kind"], q3["correctAnswer"]), ("trueFalse", False))

    def test_code_block_keeps_indent_and_normalizes_newlines(self):
        text = self.rows(
            'r1,Y,1,1,q1,gốc,ngắn,Đề?,"for x in a:\r\n    print(x)  \r\n",,,,,1,,Giải.,,',
            "r1,,,,q2,biến thể,đúng sai,Đề?,,,,,,đúng,,Giải.,,",
            "r1,,,,q3,biến thể,đúng sai,Đề?,,,,,,Đúng,,Giải.,,")
        _, _, _, data = self.convert(self.write_csv(text))
        self.assertEqual(data["requirements"][0]["questions"][0]["codeBlock"],
                         "for x in a:\n    print(x)")

    def test_multiple_answers_and_escaped_pipe(self):
        self.assertEqual(conv.split_answers("[1, 2] | [1,2]"), ["[1, 2]", "[1,2]"])
        self.assertEqual(conv.split_answers(r"a \| b|c"), ["a | b", "c"])

    def test_validation_errors_point_to_csv_line(self):
        text = self.rows("r1,Y,1,1,q1,gốc,ngắn,Đề?,,,,,,1,,Giải.,,",
                         "r1,,,,q2,biến thể,chọn,Đề?,,x,y,,,c,,Giải.,,")
        code, stdout, _, _ = self.convert(self.write_csv(text))
        self.assertEqual(code, 1)
        self.assertIn("TOO_FEW_VARIANTS", stdout)
        self.assertIn("(dòng 3): CORRECT_OPTION", stdout)

    def test_sheet_errors_exit_2_with_line(self):
        cases = {
            "cột lạ": self.rows().replace("loi_giai", "loi_giai,cot_sai"),
            "vai_tro": self.rows("r1,Y,1,1,q1,chính,ngắn,Đề?,,,,,,1,,Giải.,,"),
            "Đúng' hoặc 'Sai": self.rows("r1,Y,1,1,q1,gốc,đúng sai,Đề?,,,,,,có lẽ,,Giải.,,"),
            "loi_giai không được để trống": self.rows("r1,Y,1,1,q1,gốc,ngắn,Đề?,,,,,,1,,,,"),
            "dot: phải là số": self.rows("r1,Y,một,1,q1,gốc,ngắn,Đề?,,,,,,1,,G.,,"),
            "liền nhau": self.rows("r1,Y,1,1,q1,gốc,ngắn,Đề?,,,,,,1,,G.,,",
                                    "r2,Z,1,2,q2,gốc,ngắn,Đề?,,,,,,1,,G.,,",
                                    "r1,Y,1,1,q3,biến thể,ngắn,Đề?,,,,,,1,,G.,,"),
            "khác dòng đầu": self.rows("r1,Y,1,1,q1,gốc,ngắn,Đề?,,,,,,1,,G.,,",
                                       "r1,Y,2,1,q2,biến thể,ngắn,Đề?,,,,,,1,,G.,,"),
            "không có câu": self.rows(",,,,,,,,,,,,,,,,,"),
            "thiếu đợt 1": self.rows("r1,Y,2,1,q1,gốc,ngắn,Đề?,,,,,,1,,G.,,"),
            "dot phải từ 1": self.rows("r1,Y,0,1,q1,gốc,ngắn,Đề?,,,,,,1,,G.,,"),
        }
        for needle, text in cases.items():
            with self.subTest(case=needle):
                code, _, stderr, data = self.convert(self.write_csv(text))
                self.assertEqual(code, 2)
                self.assertIn(needle, stderr)
                self.assertIsNone(data)
        code, _, stderr, _ = self.convert(self.write_csv(self.rows("r1,Yêu"), "cp1258"))
        self.assertEqual(code, 2)
        self.assertIn("CSV UTF-8", stderr)

    def test_approved_set_carries_approval(self):
        _, _, _, data = self.convert(TEMPLATE, "--status", "approved", "--approved-by", "PM",
                                     "--approved-at", "2026-12-19")
        self.assertEqual(data["approval"], {"approvedBy": "PM", "approvedAt": "2026-12-19"})
        code, stdout, _, _ = self.convert(TEMPLATE, "--status", "approved")
        self.assertEqual(code, 1)
        self.assertIn("APPROVAL_MISSING", stdout)


if __name__ == "__main__":
    unittest.main()
