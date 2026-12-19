"""Nạp lớp 8A1 hư cấu vào Supabase dev. Xem docs/ops/DEMO.md."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import secrets
import sys
import tempfile

sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location("seed_dev", Path(__file__).with_name("seed-dev.py"))
dev = importlib.util.module_from_spec(spec)
spec.loader.exec_module(dev)
ROOT = dev.ROOT
ACCOUNTS = ROOT / ".env.demo-accounts"
TEACHER = "teacher@dtt-demo-8a1.dtt.invalid"
STUDENTS = {
    "an.nguyen": ("Nguyễn Minh An", "Đảo Hải Đăng"),
    "linh.tran": ("Trần Khánh Linh", "Đảo San Hô"),
    "minh.le": ("Lê Quang Minh", "Đảo Gió Lộng"),
    "vy.pham": ("Phạm Tường Vy", "Đảo Mây Trắng"),
    "khoa.vo": ("Võ Đăng Khoa", "Đảo Cánh Buồm"),
    "ngoc.do": ("Đỗ Bảo Ngọc", "Đảo Trăng Non"),
    "nam.bui": ("Bùi Hoài Nam", "Đảo Sóng Xanh"),
    "chi.hoang": ("Hoàng Mai Chi", "Đảo Sao Biển"),
    "huy.dang": ("Đặng Gia Huy", "Đảo Dừa"),
    "thao.vu": ("Vũ Phương Thảo", "Đảo Bình Minh"),
    "quan.phan": ("Phan Anh Quân", "Đảo Ngọc Trai"),
    "yen.mai": ("Mai Hải Yến", "Đảo Én Nhỏ"),
}


def credentials(ref):
    result = dict(SUPABASE_DEV_REF=ref, TEACHER_EMAIL=TEACHER,
                  TEACHER_PASSWORD=secrets.token_urlsafe(24))
    for name in STUDENTS:
        while True:
            pin = f"{secrets.randbelow(10000):04}"
            if (len(set(pin)) >= 3 and pin not in "0123456789012345"
                    and pin not in "9876543210987654" and pin not in result.values()):
                result[name] = pin
                break
    return result


def layout(index, config):
    catalog = {item["type"]: item for item in config["catalog"]}
    hall = config["starting"][0]
    cap = 2 if index % 3 == 0 else 3
    # Move the barracks off the perimeter. Docks face one of the two landing gaps.
    north = index % 2
    plan = [
        ("town_hall", cap, *hall["cell"]),
        ("barracks", 1 + index % cap, 2 + index % 3, 1),
        ("storage", 1 + (index + 1) % cap, 2, 7),
        ("library", 1 + (index // 2) % cap, 12 + index % 3, 5),
        ("workshop", 1 + (index // 3) % cap, 10, 2),
        ("house", 1, 18 + index % 3, 5),
        ("watchtower", 1, 5 + index % 2, 6),
        ("dock", 1, 18 if north else 8, 12 if north else 1),
    ]
    extras = [
        ("windmill", 1, 3, 10), ("forge", cap, 19, 2),
        ("tree", 1, 17, 4),
        ("dock_grand", 1, 20, 9) if north else ("fountain", 1, 13, 1),
    ]
    buildings = []
    for kind, level, x, y in plan + extras[:index % 5]:
        item = catalog[kind]
        costs = {step["level"]: step["cost"] for step in item["levels"]}
        start = item.get("startLevel", 0)
        if not start <= level <= cap or cap < item.get("minTownHallLevel", 1):
            raise ValueError("Cấp công trình không hợp lệ.")
        invested = sum(costs[n] for n in range(start + 1, level + 1))
        buildings.append(dict(type=kind, level=level, cell=[x, y], rotation=0,
                              invested=invested, starting=bool(start)))
    return buildings


def build_sql(accounts, pepper, reset=False):
    if not 2 <= len(pepper.encode()) <= 68 or "\0" in pepper:
        raise ValueError("Kiểm tra DTT_PIN_PEPPER (2–68 byte cho PIN 4 số).")
    if (accounts.get("TEACHER_EMAIL") != TEACHER
            or not re.fullmatch(r"[\w-]{32}", accounts.get("TEACHER_PASSWORD", ""))
            or any(not re.fullmatch("[0-9]{4}", accounts.get(n, "")) for n in STUDENTS)):
        raise ValueError("File tài khoản demo không hợp lệ.")
    demo = dev.read_json(ROOT / "content/demo/sets/python-8-review.json")
    if dev.validate(demo) or demo["status"] != "synthetic":
        raise ValueError("Bộ đề demo không hợp lệ.")
    digest = hashlib.sha256(json.dumps(demo, sort_keys=True, ensure_ascii=False,
                                       separators=(",", ":")).encode()).hexdigest()
    for requirement in demo["requirements"]:
        for q in requirement["questions"]:
            if q["kind"] == "singleChoice":
                q["answerDisplay"] = next(o["text"] for o in q["options"]
                                          if o["id"] == q["correctOptionId"])
            elif q["kind"] == "trueFalse":
                q["answerDisplay"] = "Đúng" if q["correctAnswer"] else "Sai"
            else:
                q.setdefault("answerDisplay", q["acceptedAnswers"][0])
    config = dev.read_json(ROOT / "content/config/island.json")
    roster = [dict(username=n, name=name, island=island, balance=1500 + (i * 365 % 1501),
                   buildings=layout(i, config)) for i, (n, (name, island)) in enumerate(STUDENTS.items())]
    data = dict(reset=reset, pepper=pepper, teacher=accounts["TEACHER_PASSWORD"],
                pins={n: accounts[n] for n in STUDENTS}, demo=demo, digest=digest,
                roster=roster, catalog=config["catalog"],
                combat=dev.read_json(ROOT / "content/config/combat.json"))
    payload = json.dumps(data, ensure_ascii=False).replace("$", r"\u0024")
    return Path(__file__).with_suffix(".sql").read_text(encoding="utf-8").replace("__PAYLOAD__", payload)


def seed(reset):
    env = dev.read_env(ROOT / ".env")
    ref = env["SUPABASE_DEV_REF"]
    if ACCOUNTS.exists() and not reset:
        accounts = dict(line.split("=", 1) for line in ACCOUNTS.read_text(encoding="utf-8").splitlines())
        if accounts["SUPABASE_DEV_REF"] != ref:
            raise ValueError("File tài khoản thuộc project khác.")
        dev.query(ref, build_sql(accounts, env["DTT_PIN_PEPPER"]))
        print("Đã kiểm tra lớp demo, giữ nguyên tài khoản và tiến độ.")
        return
    accounts = credentials(ref)
    sql = build_sql(accounts, env["DTT_PIN_PEPPER"], reset)
    with tempfile.NamedTemporaryFile(mode="w", encoding="utf-8", dir=ACCOUNTS.parent,
                                     prefix=".env.demo-accounts.", delete=False) as out:
        pending = Path(out.name)
    try:
        pending.write_text("".join(f"{k}={v}\n" for k, v in accounts.items()), encoding="utf-8")
        dev.query(ref, sql)
        pending.replace(ACCOUNTS)
    finally:
        pending.unlink(missing_ok=True)
    print("Đã lưu .env.demo-accounts. Giữ kín thông tin đăng nhập.")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--reset", action="store_true", help="Xóa tiến độ lớp demo và cấp lại tài khoản.")
    try:
        seed(parser.parse_args().reset)
    except (KeyError, ValueError, OSError):
        sys.exit("Seed demo thất bại. Kiểm tra cấu hình, tài khoản, CLI và migration theo docs/ops/DEMO.md.")
