# Handoff

## 28/11/2026 — CL-1: bộ cấu hình + kế hoạch ban đầu

**Đã làm**
- Kiểm môi trường: Codex 3 hồ sơ (`gpt-6.1-sol` medium), Claude 2 hồ sơ (Opus 5.5 medium), Unity 6000.0.85f1 + 2022.3.62f3, Blender 5.3, Antigravity, git-lfs, gh (đăng nhập `DinhDuong1610`).
- Viết cấu hình agent (AGENTS/CLAUDE/GEMINI, ROLES, WORKFLOW, mẫu task, checklist review), 8 skill trong `.agents/skills/`, script `tools/agents/*`, hook git, kiến trúc/quy ước/test, art bible, nguồn asset, Blender, UX spec, style guide, roadmap, backlog (~90 task), rủi ro, DoD, câu hỏi PM.
- Rà soát vòng 1: 5 agent (sản phẩm, vận hành đa agent, kỹ thuật, art/UX/license, kế hoạch) → ~100 phát hiện, đã sửa.
- Rà soát vòng 2: nhất quán chéo, mô phỏng worker nhận việc, và **Codex CLI thật** (read-only) → ~60 phát hiện, đã sửa (tách T-004a/b, khóa ghi `dev` ngoài cây làm việc, hook kiểm index, LFS hook, `.gitattributes` sai cú pháp, C# 9 `record`, bảo mật RPC, xác thực trận đưa thành Q-23).
- Đã kiểm thật: `bash -n` mọi script, hook pre-commit (chặn thiếu `.meta`/khóa giả, cho qua ca đúng), `setup-git.sh`, `new-worktree.sh --code-only` (tạo/xóa), Codex `exec` read-only với cờ tắt plugin.
- Commit đầu `a857e86` trên nhánh `dev` (chưa có `main` — PM tạo khi muốn; chưa có remote).

**Phát hiện quan trọng về môi trường**
- Đĩa: D: ~14 GB, C: ~7.5 GB trống → chặn M0 (R-01, Q-01).
- Gemini CLI không liệt kê model `neon` và đòi đăng nhập lại; home đang `DO_NOT_TRUST` (Q-04).
- Cả 3 hồ sơ Codex bật plugin Chrome/computer-use; `codex-task.sh` đã tắt chúng cho phiên worker. `~/.codex-2`, `~/.codex-3` có `node_repl.env.CODEX_HOME` trỏ về `~/.codex` (PM tự sửa nếu cần).

**Còn lại / bước tiếp**
- PM trả lời G0a (`docs/ai/QUESTIONS.md`: Q-01…Q-06, Q-15) và Q-23.
- CL-2 làm ngay T-013 (không chờ G0a). Thứ tự vòng thử ở `docs/ai/TASKS.md`.
- Sau G0a: giao vòng thử đầu tiên (TASKS.md mục "Sẵn sàng giao ngay").

**Lệnh**
```bash
bash tools/agents/setup-git.sh
tools/agents/new-worktree.sh T-005 sim-harness feat --code-only
tools/agents/codex-task.sh 1 ../dtt-wt/T-005-sim-harness docs/ai/tasks/T-005.md ../dtt-wt/T-005-sim-harness/docs/ai/reports/T-005.out
```
