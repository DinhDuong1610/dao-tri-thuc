"""Nạp lớp giả vào Supabase dev bằng CLI đã đăng nhập."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import secrets
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT / "tools/content"))
from validate import read_json, validate

STUDENTS = tuple(f"hs{i:02}" for i in range(1, 7))
ACCOUNTS = ROOT / ".env.dev-accounts"


def read_env(path):
    result = {}
    for line in path.read_text(encoding="utf-8-sig").splitlines():
        key, sep, value = line.strip().partition("=")
        if not sep or key.strip() not in (*STUDENTS, "SUPABASE_DEV_REF", "DTT_PIN_PEPPER", "TEACHER_PASSWORD"):
            continue
        value = value.strip()
        if value.startswith(("'", '"')):
            if len(value) < 2 or value[-1] != value[0]:
                raise ValueError("Dấu nháy trong file môi trường không khớp.")
            value = value[1:-1]
        result[key.strip()] = value
    return result


def credentials(ref):
    return {"SUPABASE_DEV_REF": ref, "TEACHER_PASSWORD": secrets.token_urlsafe(24),
            **{name: f"{secrets.randbelow(1000000):06}" for name in STUDENTS}}


def build_sql(accounts, pepper, reset=False):
    if not pepper or len(pepper.encode()) > 66 or "\0" in pepper:
        raise ValueError("Kiểm tra DTT_PIN_PEPPER (1–66 byte cho bcrypt).")
    if not accounts.get("TEACHER_PASSWORD") or any(
            not re.fullmatch("[0-9]{6}", accounts.get(n, "")) for n in STUDENTS):
        raise ValueError("File tài khoản không hợp lệ.")
    demo = read_json(ROOT / "content/examples/sets/demo-python-operators.json")
    if validate(demo) or demo["status"] != "synthetic":
        raise ValueError("Bộ đề thử không hợp lệ.")
    digest = hashlib.sha256(json.dumps(demo, sort_keys=True, ensure_ascii=False,
                                       separators=(",", ":")).encode()).hexdigest()
    for requirement in demo["requirements"]:
        for q in requirement["questions"]:
            if q["kind"] == "singleChoice":
                q["answerDisplay"] = next(o["text"] for o in q["options"]
                                          if o["id"] == q["correctOptionId"])
            elif q["kind"] == "trueFalse":
                q["answerDisplay"] = "Đúng" if q["correctAnswer"] else "Sai"
    config = ROOT / "content/config"
    data = dict(reset=reset, pepper=pepper, teacher=accounts["TEACHER_PASSWORD"],
                pins={n: accounts[n] for n in STUDENTS}, demo=demo, digest=digest,
                buildings=read_json(config / "island.json")["starting"],
                balance=read_json(config / "economy.json")["walletMin"],
                duration=read_json(config / "contest.json")["durationMinutes"]["max"])
    payload = json.dumps(data, ensure_ascii=False).replace("$", r"\u0024")
    template = Path(__file__).with_name("seed-dev.sql").read_text(encoding="utf-8")
    return template.replace("__PAYLOAD__", payload)


def query(ref, sql):
    if not re.fullmatch("[a-z0-9]{20}", ref):
        raise ValueError("SUPABASE_DEV_REF không hợp lệ.")
    npx = shutil.which("npx.cmd" if os.name == "nt" else "npx")
    if not npx:
        raise ValueError("Thiếu npx.")
    with tempfile.TemporaryDirectory(prefix="dtt-seed-") as directory:
        path = Path(directory) / "seed.sql"
        path.write_text(sql, encoding="utf-8")
        # CLI diagnostics may echo SQL. Never forward them to logs.
        result = subprocess.run([npx, "supabase", "db", "query", f"--remote={ref}",
                                 "--yes", "--workdir", "backend", "-f", str(path)],
                                cwd=ROOT, capture_output=True)
        if result.returncode:
            raise ValueError("Seed thất bại. Kiểm tra CLI, migration, lớp và file tài khoản theo DEV_ENV.md.")


def seed(reset):
    env = read_env(ROOT / ".env")
    ref = env["SUPABASE_DEV_REF"]
    fresh = reset or not ACCOUNTS.exists()
    accounts = credentials(ref) if fresh else read_env(ACCOUNTS)
    if accounts["SUPABASE_DEV_REF"] != ref:
        raise ValueError("File tài khoản thuộc project khác.")
    sql = build_sql(accounts, env["DTT_PIN_PEPPER"], reset)
    if not fresh:
        query(ref, sql)
        print("Đã kiểm tra lớp thử, giữ nguyên PIN.")
        return
    with tempfile.NamedTemporaryFile(mode="w", encoding="utf-8", dir=ROOT,
                                     prefix=".env.dev-accounts.", delete=False) as out:
        pending = Path(out.name)
        for key, value in accounts.items():
            out.write(f"{key}={value}\n")
    try:
        query(ref, sql)
        pending.replace(ACCOUNTS)
    finally:
        pending.unlink(missing_ok=True)
    print("Đã lưu .env.dev-accounts. Không chia sẻ hoặc ghi log PIN.")
    for name in STUDENTS:
        print(name, accounts[name])


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--reset-class", action="store_true", help="Xóa tiến độ lớp thử và cấp lại PIN.")
    try:
        seed(parser.parse_args().reset_class)
    except (KeyError, ValueError, OSError) as exc:
        sys.exit(str(exc) if isinstance(exc, ValueError) else "Kiểm tra .env, file tài khoản và quyền chạy CLI.")
