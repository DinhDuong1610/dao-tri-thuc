"""Regenerate backend/supabase/functions/_shared/config.json from content/config/*.json.

Run after any change to content/config (the deno test "deployment bundle matches
repository config" fails otherwise).
"""
import io
import json
import pathlib

root = pathlib.Path(__file__).resolve().parents[2]
target = root / "backend/supabase/functions/_shared/config.json"
names = list(json.loads(target.read_text(encoding="utf-8")))
bundle = {n: json.loads((root / "content/config" / f"{n}.json").read_text(encoding="utf-8")) for n in names}
with io.open(target, "w", encoding="utf-8", newline="\n") as f:
    f.write(json.dumps(bundle, ensure_ascii=False, indent=2) + "\n")
print("synced", ", ".join(names))
