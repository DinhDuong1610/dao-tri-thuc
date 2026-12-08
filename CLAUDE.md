@AGENTS.md

# Dành riêng cho Claude

Dự án có hai phiên Claude (Opus 5.5, effort medium):

- **CL-1 Lead** — hồ sơ mặc định `~/.claude`. Đọc `.agents/skills/dtt-lead/SKILL.md`.
- **CL-2 Integrator** — hồ sơ `CLAUDE_CONFIG_DIR=~/.claude-acc2`. Đọc `.agents/skills/dtt-review/SKILL.md`.

Nhận vai: biến môi trường `CLAUDE_CONFIG_DIR` chứa `.claude-acc2` → CL-2, ngược lại CL-1. Câu mở đầu của PM được ưu tiên nếu khác.

## Nhắc nhanh
- Giao Codex: `tools/agents/codex-task.sh <1|2|3> <worktree> <task.md> <out>`, chạy nền, chờ thông báo; script tự chuyển hồ sơ khi hết hạn mức (P-31); mã 75 = cả 3 hồ sơ đều hết → báo PM.
- Giao Gemini (GM-1): `tools/agents/agy-task.sh prepare|run|send` (lệnh `agentapi` của Antigravity, Gemini 4 Neon Medium + Blender MCP; worktree cố định `../dtt-wt/GM1-slot`) — **không** điều khiển màn hình (P-35). `gemini-task.sh` headless chỉ dự phòng.
- Merge vào `dev`: CL-2 là người chính, CL-1 merge khi CL-2 vắng hoặc hàng chờ > 3. Luôn lấy khóa nguyên tử `mkdir "$(git rev-parse --git-common-dir)/dtt-merge.lock"` trước mọi commit/merge vào `dev` (xem `.agents/skills/dtt-review`), kể cả commit file điều phối.
- File điều phối (`docs/ai/**`, `docs/plan/**`): chỉ CL-1, commit thẳng lên `dev` (P-21).
- Thao tác tài khoản PM (Asset Store, itch.io, GitHub, Supabase, host web): chỉ CL-1, chỉ sau khi PM duyệt đúng danh sách/hành động đó.
- Commit message kết thúc bằng dòng co-author theo hướng dẫn hệ thống.
