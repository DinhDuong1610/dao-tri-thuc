# Bảng task

Chỉ CL-1 sửa (commit thẳng lên `dev` với khóa ghi, P-21). Nguồn: [BACKLOG](../plan/BACKLOG.md). Trạng thái: Backlog · Ready · Assigned · InProgress · Review · ChangesRequested · Blocked · Done.

## Đang mở

| ID | Việc | Agent | Worktree | Vùng file | Trạng thái | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- |
| G0a | PM trả lời Q-01…Q-06, Q-15 | PM | – | – | Blocked | Chờ PM |
| T-001 | Kiểm kê đĩa, dời cache | PM + CL-1 | – | ngoài repo | Blocked | Chờ Q-01 |
| T-002 | Git + GitHub | CL-1 | – | root | InProgress | Nhánh `dev` có commit đầu 28/11 (chưa tạo `main` — để PM); remote chờ Q-05 |
| T-003 | Script agent | CL-1 | – | `tools/agents/**` | Review | `bash -n` + hook đã thử; chạy thật ở vòng thử đầu tiên |

## Vòng thử đầu tiên (giao theo thứ tự khi hết "Còn chờ")

| Thứ tự | Agent | Task | Còn chờ |
| --- | --- | --- | --- |
| 1 | CL-2 | T-013 `gen-meta.py` + `run-tests.ps1` | – (làm ngay) |
| 2 | CL-1 | T-010 GAME_RULES, T-011 hợp đồng API/dữ liệu | G0a |
| 3 | CX-1 | T-005 `sim/` (`--code-only`) | T-013 |
| 4 | CX-3 | T-004a khung Unity → CL-2 T-004b | T-005, T-013, Q-02 |
| 5 | CL-2 | T-012 CI | Q-05 (remote) |
| 6 | CX-2 | S-01 Supabase dev + CI backend | Q-03 (PM tạo project), Q-05, T-012 |
| 7 | GM-1 | T-101a rà soát asset môi trường | Q-04 (model Gemini) |

## Done

| ID | Việc | Ngày |
| --- | --- | --- |
| – | Bộ cấu hình agent, context, plan, skill ban đầu (rà soát 2 vòng: 5 + 3 reviewer, gồm Codex thật) | 28/11/2026 |
