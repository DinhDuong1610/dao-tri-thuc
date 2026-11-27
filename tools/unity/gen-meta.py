#!/usr/bin/env python3
"""Sinh file .meta cho file/thư mục tạo ngoài Unity Editor (T-013).

    python tools/unity/gen-meta.py [--dry-run] <path>...

- Chỉ nhận đường dẫn dưới unity/Assets (không gồm unity/Assets/ThirdParty).
- Thư mục: sinh .meta cho chính nó và mọi file/thư mục con còn thiếu.
- Tự sinh .meta cho thư mục cha còn thiếu tới unity/Assets (không gồm unity/Assets).
- Không ghi đè .meta đã có.
- Chỉ hỗ trợ file text (code, asmdef, UXML/USS, JSON...). File nhị phân (ảnh, model,
  font, âm thanh) phải nhập qua Unity Editor vì cài đặt importer quan trọng.

Mẫu importer lấy từ .meta do Unity 6000.0.85f1 sinh.
Mã thoát: 0 thành công, 2 tham số/đường dẫn không hợp lệ.
"""
import argparse
import sys
import uuid
from pathlib import Path

_TAIL = "  userData: \n  assetBundleName: \n  assetBundleVariant: \n"

_SIMPLE = "{importer}:\n  externalObjects: {{}}\n" + _TAIL

_TEMPLATES = {
    "mono": "MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n"
            "  executionOrder: 0\n  icon: {instanceID: 0}\n" + _TAIL,
    "asmdef": _SIMPLE.format(importer="AssemblyDefinitionImporter"),
    "asmref": _SIMPLE.format(importer="AssemblyDefinitionReferenceImporter"),
    "text": _SIMPLE.format(importer="TextScriptImporter"),
    "default": _SIMPLE.format(importer="DefaultImporter"),
    "prefab": _SIMPLE.format(importer="PrefabImporter"),
    "shader": "ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n" + _TAIL,
    "uxml": "ScriptedImporter:\n  internalIDToNameTable: []\n  externalObjects: {}\n  serializedVersion: 2\n" + _TAIL
            + "  script: {fileID: 13804, guid: 0000000000000000e000000000000000, type: 0}\n",
    "uss": "ScriptedImporter:\n  internalIDToNameTable: []\n  externalObjects: {}\n  serializedVersion: 2\n" + _TAIL
           + "  script: {fileID: 12385, guid: 0000000000000000e000000000000000, type: 0}\n  disableValidation: 0\n",
    "tss": "ScriptedImporter:\n  internalIDToNameTable: []\n  externalObjects: {}\n  serializedVersion: 2\n" + _TAIL
           + "  script: {fileID: 12388, guid: 0000000000000000e000000000000000, type: 0}\n  disableValidation: 0\n",
    "folder": "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n" + _TAIL,
}

_BY_EXT = {
    ".cs": "mono",
    ".asmdef": "asmdef",
    ".asmref": "asmref",
    ".uxml": "uxml",
    ".uss": "uss",
    ".tss": "tss",
    ".shader": "shader",
    ".prefab": "prefab",
    ".unity": "default",
    ".rsp": "default",
}
for _ext in (".json", ".txt", ".md", ".csv", ".xml", ".yaml", ".yml", ".bytes", ".html"):
    _BY_EXT[_ext] = "text"


class GenMetaError(Exception):
    pass


def _ignored(p: Path) -> bool:
    """Unity bỏ qua: file/thư mục ẩn, tên kết thúc bằng '~', .meta, file tạm."""
    n = p.name
    return n.startswith(".") or n.endswith("~") or n.endswith(".meta") or n.endswith(".tmp")


def find_assets_root(p: Path) -> Path:
    for anc in [p, *p.parents]:
        if anc.name == "Assets" and anc.parent.name == "unity":
            return anc
    raise GenMetaError(f"Không nằm dưới unity/Assets: {p}")


def template_for(p: Path) -> str:
    if p.is_dir():
        return _TEMPLATES["folder"]
    kind = _BY_EXT.get(p.suffix.lower())
    if kind is None:
        raise GenMetaError(
            f"Không hỗ trợ đuôi '{p.suffix}' ({p.name}): file nhị phân/đặc biệt phải nhập qua Unity Editor")
    return _TEMPLATES[kind]


def meta_text(p: Path) -> str:
    return f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n" + template_for(p)


def plan(paths):
    """Trả về danh sách đường dẫn (đã sắp) cần sinh .meta; ném GenMetaError nếu tham số sai."""
    todo = []
    seen = set()

    def add(q: Path):
        if q in seen or _ignored(q):
            return
        seen.add(q)
        if not Path(str(q) + ".meta").exists():
            template_for(q)  # kiểm đuôi trước khi ghi bất cứ gì
            todo.append(q)

    for raw in paths:
        p = Path(raw).resolve()
        if not p.exists():
            raise GenMetaError(f"Không tồn tại: {raw}")
        root = find_assets_root(p)
        if p == root:
            raise GenMetaError("Không sinh .meta cho chính unity/Assets")
        rel = p.relative_to(root)
        if rel.parts[0] == "ThirdParty":
            raise GenMetaError(f"Không sinh .meta trong unity/Assets/ThirdParty: {raw}")
        if any(_ignored(Path(part)) for part in rel.parts):
            raise GenMetaError(f"Đường dẫn bị Unity bỏ qua (ẩn hoặc kết thúc '~'): {raw}")
        for anc in reversed(p.parents):
            if anc != root and root in anc.parents:
                add(anc)
        add(p)
        if p.is_dir():
            for child in sorted(p.rglob("*")):
                if not any(_ignored(Path(part)) for part in child.relative_to(p).parts):
                    add(child)
    return sorted(todo, key=lambda q: (len(q.parts), str(q)))


def write_meta(p: Path) -> Path:
    meta = Path(str(p) + ".meta")
    with open(meta, "x", encoding="utf-8", newline="\n") as f:  # "x": không ghi đè
        f.write(meta_text(p))
    return meta


def main(argv=None) -> int:
    # Console Windows (cp1252) không in được "✗"/tiếng Việt → ép UTF-8, thay ký tự lỗi thay vì crash.
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")
    ap = argparse.ArgumentParser(description="Sinh .meta cho file/thư mục mới dưới unity/Assets")
    ap.add_argument("--dry-run", action="store_true", help="chỉ in danh sách, không ghi")
    ap.add_argument("paths", nargs="+")
    args = ap.parse_args(argv)
    try:
        todo = plan(args.paths)
    except GenMetaError as e:
        print(f"✗ {e}", file=sys.stderr)
        return 2
    for raw in args.paths:
        if Path(raw + ".meta").exists():
            print(f"= bỏ qua (đã có .meta): {raw}")
    if not todo:
        print("Không có gì để sinh (mọi .meta đã có)")
    for p in todo:
        if args.dry_run:
            print(f"[dry-run] {p}.meta")
        else:
            print(f"+ {write_meta(p)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
