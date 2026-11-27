---
name: dtt-backend-web
description: Backend Supabase của Đảo Tri Thức (migration SQL, RLS, RPC giao dịch nguyên tử, Edge Functions TypeScript cho chấm/attempt/contest/tài khoản, pgTAP, deno test) và web giáo viên React. Phần backend dùng cho CX-2, phần web dùng cho CX-1 từ M5.
---

# Backend (CX-2) & Web giáo viên (CX-1 từ M5)

## Đọc trước
`docs/tech/ARCHITECTURE.md` (mục 1, 2, 4–7 — **mục 6 Bảo mật là bắt buộc**), `docs/tech/API_CONTRACT.md`, `docs/tech/DATA_MODEL.md`, `docs/tech/CONVENTIONS.md`, `docs/tech/TESTING.md`; web: `docs/ux/UX_SPEC.md` phần web, `docs/ux/UI_STYLE_GUIDE.md` phần web.

## Backend — `backend/supabase/`
- `migrations/` chỉ thêm, không sửa migration đã merge.
- Mọi bảng: RLS + policy + pgTAP (ca được phép **và** ca bị chặn, gồm anon).
- `SECURITY DEFINER`: `SET search_path = ''`; `REVOKE EXECUTE ... FROM PUBLIC, anon, authenticated`; RPC **công khai** → `GRANT ... TO authenticated` + tự kiểm `auth.uid()`, vai trò, lớp, chủ sở hữu trong hàm; RPC **nội bộ** (chỉ Edge Function gọi) → chỉ `service_role`. Ghi loại trong API_CONTRACT.
- View công khai khu vực: `security_invoker = true`, chỉ cột công khai.
- Tiền/thưởng/xây: một transaction; `UNIQUE(user_id, idempotency_key)`; kiểm không âm; `SELECT … FOR UPDATE` khi cần.
- Đề trả client không kèm đáp án; chấm ở server, NFC + trim; dùng `content/test-vectors/grading.json`.
- Seed trận do server cấp; tiếp viện server tự tính từ câu đã chấm; lưu log lệnh (ARCHITECTURE mục 5; mức xác thực theo Q-23).
- Contest tự đóng/finalize bằng `pg_cron` (hoặc kiểm khi có request), idempotent khi job chạy lặp.
- Giờ = `now()` server; ngày luyện tập theo múi giờ lớp.
- Tài khoản học sinh: admin API trong Edge Function, sign-up công khai tắt; `auth-login` username + PIN + pepper, khóa sau N lần sai.
- Bí mật chỉ trong Supabase secrets / `.env.local`.

Kiểm tra: sandbox Codex và máy dev **không** chạy Supabase local (P-18) → viết test; **CI** (job backend trên PR) chạy, CL-2 đọc kết quả bằng `gh pr checks`. Lệnh trên runner:
```bash
cd backend && supabase start && supabase db reset && supabase test db && deno test --allow-read supabase/functions && supabase stop
```
Phần chạy được trong sandbox: `deno check`, `deno lint`, test thuần TS không cần DB (nếu `deno` có sẵn).

## Web — `web/`
- Vite + React + TS strict + Tailwind + shadcn/ui; dữ liệu qua `web/src/api/` duy nhất; chỉ anon key.
- Phạm vi 0.1 = web tối thiểu (UX_SPEC phần web, mục "Phạm vi 0.1"); không làm mục "Sau 0.1".
- CSV: UTF-8 **có BOM** (Excel đọc đúng tiếng Việt); `.xlsx` qua SheetJS bản community.
```bash
cd web && npm ci && npm run lint && npm test && npx playwright test
```

## Không làm
Không tạo tài khoản dịch vụ, không deploy môi trường thật nếu task không ghi và PM chưa duyệt; không commit.
