import contextlib
import importlib.util
import io
import json
from pathlib import Path
import runpy
import shutil
import subprocess
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location("seed_demo", Path(__file__).with_name("seed-demo.py"))
demo = importlib.util.module_from_spec(spec)
spec.loader.exec_module(demo)
REF = "x" * 20


def payload(sql):
    return json.loads(sql.split("$input$")[1])


class DemoTests(unittest.TestCase):
    def setUp(self):
        self.sql = demo.build_sql(demo.credentials(REF), "fake$input$$seed$")
        self.data = payload(self.sql)

    def test_roster_and_targets(self):
        self.assertEqual(self.sql.count("$input$"), 2)
        self.assertEqual(self.sql.count("$seed$"), 2)
        self.assertNotIn("dtt-dev-8a", self.sql)
        self.assertIn("values(job,'scheduled',15)", self.sql)
        self.assertIn("interval '7 days'", self.sql)
        self.assertIn("perform app.finalize_contest(prior,false)", self.sql)
        self.assertIn("perform app.check_layout", self.sql)
        roster = self.data["roster"]
        self.assertEqual(len(roster), 12)
        for field in ("username", "name", "island"):
            self.assertEqual(len({s[field] for s in roster}), 12)
        self.assertEqual(len(set(self.data["pins"].values())), 12)
        for i, student in enumerate(roster, 1):
            name = student["username"]
            self.assertRegex(name, r"^[a-z]+\.[a-z]+$")
            self.assertRegex(self.data["pins"][name], r"^[0-9]{4}$")
            self.assertTrue(1500 <= student["balance"] <= (2970 if 3 <= i <= 5 else 3000))

    def test_layout_against_migration_mask_and_catalog(self):
        migrations = demo.ROOT / "backend/supabase/migrations"
        source = next(migrations.glob("*_island_group_b.sql")).read_text(encoding="utf-8")
        config = json.loads(source.split("$catalog$")[1])
        self.assertEqual(config["catalog"], self.data["catalog"])
        catalog = {item["type"]: item for item in config["catalog"]}
        standard = next(m for m in self.data["combat"]["layouts"] if m["id"] == "standard")
        gaps = [p["cell"] for p in standard["spawnPoints"] if p["kind"] == "landing"]
        blocked = set(map(tuple, config["blocked"] + standard["wallCells"]))
        blocked.update(tuple(p["cell"]) for p in standard["spawnPoints"] + standard["rallyPoints"])
        scores = set()
        for student in self.data["roster"]:
            buildings = student["buildings"]
            self.assertTrue(6 <= len(buildings) <= 12)
            occupied = set()
            placed = {}
            hall = buildings[0]
            self.assertEqual(hall["cell"], config["starting"][0]["cell"])
            self.assertEqual(hall["type"], "town_hall")
            for b in buildings:
                item = catalog[b["type"]]
                self.assertLessEqual(sum(o["type"] == b["type"] for o in buildings), item["max"])
                self.assertTrue(1 <= b["level"] <= hall["level"] <= 3)
                self.assertGreaterEqual(hall["level"], item.get("minTownHallLevel", 1))
                self.assertEqual(b["invested"], sum(step["cost"] for step in item["levels"]
                                                    if step["level"] <= b["level"]))
                x, y = b["cell"]
                w, h = item["footprint"]
                self.assertEqual(b["rotation"], 0)
                self.assertTrue(0 <= x <= config["grid"]["cols"] - w)
                self.assertTrue(0 <= y <= config["grid"]["rows"] - h)
                cells = {(i, j) for i in range(x, x+w) for j in range(y, y+h)}
                self.assertFalse(occupied & cells)
                occupied.update(cells)
                placed[b["type"]] = cells
                if required := item.get("requiresAdjacentBuilding"):
                    self.assertTrue(any(abs(a-i)+abs(c-j) == 1
                                        for a, c in placed[required] for i, j in cells))
                if b is not hall:
                    self.assertFalse(blocked & cells, (b, blocked & cells))
                if item.get("edgeOnly"):
                    self.assertTrue(any(abs(a-i)+abs(c-j) == 1 for a, c in gaps for i, j in cells))
            scores.add(sum(b["invested"] for b in buildings))
        self.assertGreater(len(scores), 6)

    @unittest.skipUnless(shutil.which("node"), "Cần Node hỗ trợ TypeScript")
    def test_server_snapshot_and_ts_validator(self):
        script = """
            import {snapshot} from './backend/supabase/functions/_shared/combat.ts';
            import {validateQuestionSet} from './web/src/content/validate.ts';
            import fs from 'node:fs';
            const file = JSON.parse(fs.readFileSync('content/demo/sets/python-8-review.json','utf8'));
            const issues = validateQuestionSet(file);
            if (issues.length) throw Error(JSON.stringify(issues));
            for (const layout of JSON.parse(fs.readFileSync(0,'utf8'))) {
                snapshot(layout.map((b,i)=>({...b,id:String(i),status:'intact',stored:false})),false);
            }
        """
        subprocess.run(["node", "--input-type=module", "-e", script], cwd=demo.ROOT,
                       input=json.dumps([s["buildings"] for s in self.data["roster"]]),
                       text=True, check=True)

    def test_csv_matches_json(self):
        converter = runpy.run_path(str(demo.ROOT / "tools/content/csv_to_set.py"))
        path = demo.ROOT / "content/demo/sets/python-8-review.csv"
        generated = converter["build_set"](converter["read_rows"](path), code=path.stem,
                                           title="Ôn tập Python lớp 8", grade=8,
                                           pass_threshold=6, status="synthetic")
        self.assertEqual(generated, demo.dev.read_json(path.with_suffix(".json")))

    def test_questions(self):
        requirements = self.data["demo"]["requirements"]
        self.assertEqual(len(requirements), 8)
        for r in requirements:
            self.assertEqual(len(r["questions"]), 4)
            self.assertEqual({q["kind"] for q in r["questions"]},
                             {"shortAnswer", "trueFalse", "singleChoice"})
            self.assertTrue(all(q["answerDisplay"] and q["codeBlock"] for q in r["questions"]))

    def test_repeat_reset_and_failed_cli(self):
        env = {"SUPABASE_DEV_REF": REF, "DTT_PIN_PEPPER": "fake-pepper"}
        with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as folder, \
                patch.object(demo, "ACCOUNTS", Path(folder) / "accounts.txt"), \
                patch.object(demo.dev, "read_env", return_value=env), \
                patch.object(demo.dev, "query") as query, \
                contextlib.redirect_stdout(io.StringIO()) as output:
            demo.seed(False)
            original = demo.ACCOUNTS.read_bytes()
            first = query.call_args.args[1]
            demo.seed(False)
            self.assertTrue(first == query.call_args.args[1])
            self.assertFalse(payload(first)["reset"])
            self.assertLess(first.index("return;"), first.index("delete from"))
            query.side_effect = ValueError("fake failure")
            with self.assertRaises(ValueError):
                demo.seed(True)
            self.assertTrue(original == demo.ACCOUNTS.read_bytes())
            self.assertEqual(list(Path(folder).iterdir()), [demo.ACCOUNTS])
            query.side_effect = None
            demo.seed(True)
            last = payload(query.call_args.args[1])
            self.assertTrue(last["reset"])
            self.assertTrue(last["teacher"] != payload(first)["teacher"])
            for call in query.call_args_list:
                data = payload(call.args[1])
                for value in [data["teacher"], data["pepper"], *data["pins"].values()]:
                    self.assertFalse(value in output.getvalue())


if __name__ == "__main__":
    unittest.main()
