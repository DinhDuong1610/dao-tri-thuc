"""Mirror the validator and its local dependencies for Supabase bundling."""
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "web/src/content"
TARGET = ROOT / "backend/supabase/functions/_shared/content"
HEADER = "// GENERATED from web/src/content — do not edit; run tools/backend/sync-content-validator.py\n"
DATA = {
    ROOT / "content/schema/question-set.schema.json",
    ROOT / "content/config/learning.json",
}
# Static imports, re-exports and literal dynamic imports.
MODULE = re.compile(r"""\b(?:from\s*|import\s*(?:\(\s*)?)['"`]([^'"`\n]+)['"`]""")


def collect(path: Path, files: dict[Path, str]) -> None:
    path = path.resolve()
    if path in files:
        return
    if path in DATA:
        files[path] = path.read_text(encoding="utf-8")
        return
    if not path.is_relative_to(SOURCE) or path.suffix != ".ts":
        raise ValueError(f"Unsupported validator dependency: {path}")
    source = path.read_text(encoding="utf-8")
    files[path] = HEADER + source
    for specifier in MODULE.findall(source):
        if not specifier.startswith(("./", "../")):
            raise ValueError(f"Expected a relative import in {path}: {specifier}")
        collect(path.parent / specifier, files)


def main() -> None:
    files = {}
    for entry in ("validate.ts", "canonical.ts"):
        collect(SOURCE / entry, files)
    # Preserve repository-relative paths so the original JSON imports still work.
    for path, text in files.items():
        relative = path.relative_to(ROOT)
        output = TARGET / relative
        output.parent.mkdir(parents=True, exist_ok=True)
        output.write_bytes(text.encode("utf-8"))
        print("synced", relative)


if __name__ == "__main__":
    main()
