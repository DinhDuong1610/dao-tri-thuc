"""Refresh the JSON fixtures embedded in pgTAP tests."""

import json
from pathlib import Path

backend = Path(__file__).resolve().parent
for suite, name in (("island", "costs"), ("contest", "contest")):
    source = backend.parent / "content" / "test-vectors" / f"{name}.json"
    target = backend / "supabase" / "tests" / f"{suite}.sql"
    marker = f"${name}$"
    before, _, after = target.read_text(encoding="utf-8").split(marker)
    fixture = source.read_text(encoding="utf-8").strip()
    json.loads(fixture)
    if marker in fixture:
        raise ValueError(f"Reserved SQL delimiter {marker} in {source}")
    target.write_text(marker.join((before, fixture, after)), encoding="utf-8", newline="\n")
