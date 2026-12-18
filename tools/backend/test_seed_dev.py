import contextlib
import importlib.util
import io
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location("seed_dev", Path(__file__).with_name("seed-dev.py"))
dev = importlib.util.module_from_spec(spec)
spec.loader.exec_module(dev)
REF = "x" * 20


class SeedTests(unittest.TestCase):
    def test_sql_payload(self):
        pepper = "'$input$\\$seed$;--"
        accounts = dev.credentials(REF)
        sql = dev.build_sql(accounts, pepper, True)
        self.assertEqual(sql.count("$seed$"), 2)
        self.assertEqual(sql.count("$input$"), 2)
        data = json.loads(sql.split("$input$")[1])
        self.assertEqual(data["pepper"], pepper)
        self.assertTrue(data["reset"])
        self.assertEqual(len(data["pins"]), 6)
        self.assertEqual(data["balance"], 0)
        self.assertEqual(len(data["buildings"]), 3)
        self.assertIn("now()+interval '2 hours'", sql)
        self.assertNotIn("service_role", sql)
        questions = [q for r in data["demo"]["requirements"] for q in r["questions"]]
        self.assertEqual(len(questions), 24)
        self.assertTrue(all(q["answerDisplay"] for q in questions))
        self.assertEqual([q["answerDisplay"] for q in questions[:3]], ["6", "8", "Đúng"])

    def test_invalid_target_and_password(self):
        with self.assertRaises(ValueError):
            dev.query("", "")
        with self.assertRaises(ValueError):
            dev.build_sql(dev.credentials(REF), "a" * 67)

    def test_account_lifecycle(self):
        with tempfile.TemporaryDirectory() as tmp, patch.object(dev, "ROOT", Path(tmp)), \
                patch.object(dev, "ACCOUNTS", Path(tmp) / ".env.dev-accounts"), \
                patch.object(dev, "build_sql", return_value="fake sql"), \
                patch.object(dev.shutil, "which", return_value="npx"), \
                patch.object(dev.subprocess, "run") as run, \
                contextlib.redirect_stdout(io.StringIO()) as output:
            (dev.ROOT / ".env").write_text(f"SUPABASE_DEV_REF={REF}\nDTT_PIN_PEPPER='a=b'\n",
                                           encoding="utf-8")
            paths = []

            def execute(args, **kwargs):
                self.assertIn("--remote=" + REF, args)
                self.assertTrue(kwargs["capture_output"])
                path = Path(args[-1])
                paths.append(path)
                self.assertEqual(path.read_text(encoding="utf-8"), "fake sql")
                return dev.subprocess.CompletedProcess(args, 0)

            run.side_effect = execute
            dev.seed(False)
            accounts = dev.read_env(dev.ACCOUNTS)
            for name in dev.STUDENTS:
                self.assertRegex(accounts[name], r"^[0-9]{6}$")
                self.assertIn(name + " " + accounts[name], output.getvalue())
            output.seek(0)
            output.truncate()
            dev.seed(False)
            self.assertNotIn("hs01", output.getvalue())
            self.assertEqual(accounts, dev.read_env(dev.ACCOUNTS))
            run.side_effect = None
            run.return_value = dev.subprocess.CompletedProcess([], 1, stderr=b"sensitive")
            with self.assertRaisesRegex(ValueError, "Seed"):
                dev.seed(True)
            self.assertEqual(accounts, dev.read_env(dev.ACCOUNTS))
            self.assertFalse(Path(run.call_args.args[0][-1]).exists())
            run.side_effect = execute
            dev.seed(True)
            self.assertNotEqual(accounts, dev.read_env(dev.ACCOUNTS))
            self.assertTrue(all(not p.exists() for p in paths))


if __name__ == "__main__":
    unittest.main()
