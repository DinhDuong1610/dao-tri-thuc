# Hợp đồng API

Trạng thái: **khung — viết ở T-011 (M0)** bởi CL-1 + CX-2. Bên dùng (CX-1 mock backend, CX-3 client, CX-1 web) bám file này.

Mỗi endpoint ghi: tên (RPC/Edge Function), vai trò được gọi, request DTO, response DTO, mã lỗi, idempotency, ví dụ JSON (được test ở cả TS và C#).

Nhóm dự kiến: `auth-login`, `accounts-*`, `content-import`, `assignment-*`, `attempt-start`, `answer-submit`, `wave-checkpoint`, `combat-complete`, `island-*`, `contest-*`, `region-feed`, `leaderboard`, `client-error`, `app-config`.
