# Mẫu task và báo cáo

Copy phần "Task" thành `docs/ai/tasks/T-xxx.md` (CL-1 commit lên `dev` trước khi tạo worktree). Worker viết phần "Báo cáo" thành `docs/ai/reports/T-xxx.md` trong worktree.

---

## Task

~~~markdown
# T-xxx — <tên ngắn>

- Lane / agent: CX-1 | CX-2 | CX-3 | GM-1      Mốc: M?   Cỡ: S/M
- Phụ thuộc (đã Done): T-...      Hợp đồng dùng: API_CONTRACT §.. / interface .. / Hợp đồng UI ..
- Worktree: D:/IT/TRAINING/UNITY/dtt-wt/T-xxx-<slug>  (code-only: có/không)   Nhánh: feat/T-xxx-<slug>
- Skill phải đọc: .agents/skills/dtt-<tên>/SKILL.md

## Bối cảnh
<2–5 dòng: vì sao làm; quyết định D-/P- liên quan; tài liệu cần đọc (đường dẫn + mục, không bắt đọc cả repo)>

## Mục tiêu
<kết quả cuối cùng, đo được>

## Phạm vi
- Được sửa/tạo: <glob file>
- Không được sửa: <glob> (luôn gồm docs/ai/TASKS.md, HANDOFF.md, DECISIONS.md, docs/plan/**, unity/Assets/ThirdParty/**)
- Ngoài phạm vi: <không làm trong task này>

## Hợp đồng giao diện tạo ra (nếu có)
<interface, DTO, tên RPC, tên phần tử UXML… mà lane khác sẽ dựa vào>

## Tiêu chí nghiệm thu
1. <input → output/hành vi mong đợi, ca lỗi mong đợi>
2. ...

## Môi trường
- Chạy được trong sandbox: <lệnh>
- **CL-2 chạy ngoài sandbox**: <lệnh Supabase/Unity/…> 
- File sinh bắt buộc: `.meta` cho mọi file/thư mục mới dưới `unity/Assets` (`python tools/unity/gen-meta.py <path>`)
- Đường dẫn máy: Unity `D:/6000.0.85f1/Editor/Unity.exe`, Python `python`, Blender `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`

## Cách kiểm tra
<lệnh chính xác; ảnh cần chụp; dữ liệu thử>

## Ghi chú / bẫy đã biết
~~~

---

## Báo cáo

~~~markdown
# Báo cáo T-xxx — <agent>, <YYYY-MM-DD>

## Kết quả
Done | Partial | Blocked — một câu.

## Đã làm
- ...

## File thay đổi
- `path` — mô tả ngắn

## Kiểm tra đã chạy
```
<lệnh>
<tóm tắt: X passed, Y failed>
```
Ảnh: `docs/ai/reports/T-xxx/*.png` (nếu có)

## Lệnh cần CL-2 chạy ngoài sandbox
```
<lệnh>  # kết quả mong đợi
```

## Giới hạn / nợ kỹ thuật
## Câu hỏi cho Lead/PM
~~~
