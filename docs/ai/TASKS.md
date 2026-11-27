# Bảng task

Chỉ CL-1 sửa (commit thẳng lên `dev` với khóa ghi, P-21). Nguồn: [BACKLOG](../plan/BACKLOG.md). Trạng thái: Backlog · Ready · Assigned · InProgress · Review · ChangesRequested · Blocked · Done.

## Đang mở

| ID | Việc | Agent | Worktree | Vùng file | Trạng thái | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- |
| T-001 | Kiểm kê đĩa, dời cache | PM + CL-1 | – | ngoài repo | Blocked | Báo cáo xong; PM dời việc dọn sang **29/11** (dự án khác đang chạy Docker). Đã `docker image prune -a` (~6.4 GB trong vhdx, chưa nén). Còn: `docker builder prune`, nén vhdx, Temp + Gradle (C:). Chỉ chặn T-004b |
| T-003 | Script agent | CL-1 | – | `tools/agents/**`, `.codex/agents/**` | Review | Chạy thật ở vòng thử đầu tiên |
| T-013 | `gen-meta.py` + `run-tests.ps1` | CL-1 (thay CL-2, PM yêu cầu) | `dtt-wt/T-013-unity-tools` | `tools/unity/**` | Review | PR #2; đã chạy thật Unity batchmode; báo cáo `docs/ai/reports/T-013.md` |
| T-010 | GAME_RULES chính thức + `content/config/*.json` | CL-1 | – | `docs/design/**`, `content/config/**` | Review | PM duyệt 28/11 (P-28); chờ CL-2 review + merge PR #1 |
| T-011 | DATA_MODEL + API_CONTRACT bản nháp | CL-1 + CX-2 | – | `docs/tech/**` | Review | Nháp v0.1 28/11; CX-2 rà khi S-01/T-301 (API_CONTRACT §11); đủ cho T-201, T-211 dựng mock |
| T-005 | Khung `sim/` | CX-1 | `dtt-wt/T-005-sim-harness` (`--code-only`) | xem spec | Ready | Spec `docs/ai/tasks/T-005.md`; giao khi T-013 merge |
| T-004a | Khung Unity viết tay (URP) | CX-3 | `dtt-wt/T-004a-unity-skeleton` | `unity/**` trừ vùng T-005 | Ready | Spec `docs/ai/tasks/T-004a.md`; giao khi T-005 merge |
| T-201 | Định dạng bộ đề (schema, validator, model C#) | CX-1 | `dtt-wt/T-201-content-format` (`--code-only`) | xem spec | Ready | Spec `docs/ai/tasks/T-201.md`; giao khi T-005 + PR #1 merge |
| T-211 | Cổng backend + DTO + mock tĩnh | CX-1 | `dtt-wt/T-211-backend-ports` (`--code-only`) | xem spec | Ready | Spec `docs/ai/tasks/T-211.md`; giao sau T-201 hoặc song song nếu CX-1 rảnh |

## Vòng thử đầu tiên (giao theo thứ tự khi hết "Còn chờ")

| Thứ tự | Agent | Task | Còn chờ |
| --- | --- | --- | --- |
| 1 | CL-2 | T-013 `gen-meta.py` + `run-tests.ps1` | – (làm ngay) |
| 2 | CL-1 | T-010 GAME_RULES, T-011 hợp đồng API/dữ liệu | PM duyệt 28/11; chờ merge PR #1 |
| 3 | CX-1 | T-005 `sim/` (`--code-only`) | T-013 merge |
| 4 | CX-3 | T-004a khung Unity → CL-2 T-004b | T-005, T-013; T-004b cần D ≥ 25 GB (A-01) |
| 5 | CL-2 | T-012 CI | – (remote đã có) |
| 6 | CX-2 | S-01 Supabase dev + CI backend | A-03 (PM tạo project), T-012 |
| 7 | GM-1 | T-101a rà soát asset môi trường | A-02 (đăng nhập Gemini CLI) hoặc phiên Antigravity |

## Done

| ID | Việc | Ngày |
| --- | --- | --- |
| G0a | PM trả lời Q-01…Q-06, Q-23 (Q-15 chưa chốt → P-27) | 28/11/2026 |
| T-002 | Git + GitHub: `dev` + remote `origin` (P-25) | 28/11/2026 |
| – | Bộ cấu hình agent, context, plan, skill ban đầu (rà soát 2 vòng: 5 + 3 reviewer, gồm Codex thật) | 28/11/2026 |
