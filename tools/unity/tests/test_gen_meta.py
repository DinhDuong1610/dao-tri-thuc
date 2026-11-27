import importlib.util
import io
import re
import tempfile
import unittest
from contextlib import redirect_stderr, redirect_stdout
from pathlib import Path

_SPEC = importlib.util.spec_from_file_location("gen_meta", Path(__file__).resolve().parents[1] / "gen-meta.py")
gen_meta = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(gen_meta)

GUID = re.compile(r"^guid: [0-9a-f]{32}$", re.M)


def run(*args):
    out, err = io.StringIO(), io.StringIO()
    with redirect_stdout(out), redirect_stderr(err):
        code = gen_meta.main(list(args))
    return code, out.getvalue(), err.getvalue()


class GenMetaTests(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.assets = Path(self._tmp.name) / "unity" / "Assets"
        self.assets.mkdir(parents=True)

    def tearDown(self):
        self._tmp.cleanup()

    def touch(self, rel, text="x"):
        p = self.assets / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(text, encoding="utf-8")
        return p

    def meta(self, rel):
        return (self.assets / (rel + ".meta")).read_bytes().decode("utf-8")

    def test_new_file_creates_meta_and_missing_parent_folders(self):
        self.touch("_Project/Scripts/Domain/Foo.cs")
        code, _, _ = run(str(self.assets / "_Project/Scripts/Domain/Foo.cs"))
        self.assertEqual(code, 0)
        m = self.meta("_Project/Scripts/Domain/Foo.cs")
        self.assertTrue(m.startswith("fileFormatVersion: 2\n"))
        self.assertRegex(m, GUID)
        self.assertIn("MonoImporter:", m)
        for folder in ("_Project", "_Project/Scripts", "_Project/Scripts/Domain"):
            fm = self.meta(folder)
            self.assertIn("folderAsset: yes", fm)
            self.assertRegex(fm, GUID)
        self.assertFalse((self.assets.parent / "Assets.meta").exists())

    def test_nested_directory_is_recursive(self):
        self.touch("UI/UXML/SCR-LOGIN.uxml")
        self.touch("UI/USS/tokens.uss")
        self.touch("UI/Data/vi.json", "{}")
        self.touch("UI/.hidden/skip.cs")
        self.touch("UI/Samples~/skip.cs")
        code, _, _ = run(str(self.assets / "UI"))
        self.assertEqual(code, 0)
        self.assertIn("fileID: 13804", self.meta("UI/UXML/SCR-LOGIN.uxml"))
        self.assertIn("fileID: 12385", self.meta("UI/USS/tokens.uss"))
        self.assertIn("TextScriptImporter:", self.meta("UI/Data/vi.json"))
        for folder in ("UI", "UI/UXML", "UI/USS", "UI/Data"):
            self.assertIn("folderAsset: yes", self.meta(folder))
        self.assertFalse((self.assets / "UI/.hidden.meta").exists())
        self.assertFalse((self.assets / "UI/Samples~.meta").exists())

    def test_asmdef_importer(self):
        self.touch("_Project/DaoTriThuc.Domain.asmdef", "{}")
        run(str(self.assets / "_Project/DaoTriThuc.Domain.asmdef"))
        self.assertIn("AssemblyDefinitionImporter:", self.meta("_Project/DaoTriThuc.Domain.asmdef"))

    def test_existing_meta_is_not_overwritten(self):
        self.touch("A.cs")
        existing = "fileFormatVersion: 2\nguid: 0123456789abcdef0123456789abcdef\n"
        (self.assets / "A.cs.meta").write_bytes(existing.encode("utf-8"))
        code, out, _ = run(str(self.assets / "A.cs"))
        self.assertEqual(code, 0)
        self.assertIn("bỏ qua", out)
        self.assertEqual(self.meta("A.cs"), existing)

    def test_guids_are_unique(self):
        for i in range(20):
            self.touch(f"Many/F{i}.cs")
        run(str(self.assets / "Many"))
        guids = {GUID.search(self.meta(f"Many/F{i}.cs")).group(0) for i in range(20)}
        self.assertEqual(len(guids), 20)

    def test_lf_no_bom(self):
        self.touch("B.cs")
        run(str(self.assets / "B.cs"))
        raw = (self.assets / "B.cs.meta").read_bytes()
        self.assertFalse(raw.startswith(b"\xef\xbb\xbf"))
        self.assertNotIn(b"\r\n", raw)

    def test_rejects_third_party(self):
        p = self.touch("ThirdParty/Vendor/Pack/X.cs")
        code, _, err = run(str(p))
        self.assertEqual(code, 2)
        self.assertIn("ThirdParty", err)
        self.assertFalse((self.assets / "ThirdParty/Vendor/Pack/X.cs.meta").exists())

    def test_rejects_outside_assets(self):
        outside = Path(self._tmp.name) / "unity" / "Packages" / "manifest.json"
        outside.parent.mkdir(parents=True)
        outside.write_text("{}", encoding="utf-8")
        code, _, _ = run(str(outside))
        self.assertEqual(code, 2)

    def test_rejects_missing_path(self):
        code, _, _ = run(str(self.assets / "nope.cs"))
        self.assertEqual(code, 2)

    def test_rejects_binary_without_writing_anything(self):
        self.touch("Art/a.cs")
        self.touch("Art/logo.png")
        code, _, err = run(str(self.assets / "Art"))
        self.assertEqual(code, 2)
        self.assertIn(".png", err)
        self.assertFalse((self.assets / "Art.meta").exists())
        self.assertFalse((self.assets / "Art/a.cs.meta").exists())

    def test_dry_run_writes_nothing(self):
        self.touch("C.cs")
        code, out, _ = run("--dry-run", str(self.assets / "C.cs"))
        self.assertEqual(code, 0)
        self.assertIn("[dry-run]", out)
        self.assertFalse((self.assets / "C.cs.meta").exists())


if __name__ == "__main__":
    unittest.main()
