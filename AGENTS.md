# AGENTS.md — Đảo Tri Thức

File chung cho **mọi** agent (Claude, Codex, Gemini). Codex đọc file này tự động; Claude qua `CLAUDE.md`; Gemini qua `GEMINI.md`.

## 1. Dự án trong 3 câu
Game Unity (Windows) giúp học sinh THCS ôn Python qua phòng thủ và xây đảo; mỗi lớp là một khu vực đại dương, mỗi em một đảo, thi đua bằng contest và bảng xếp hạng. Giáo viên dùng web để giao bài, mở contest, xem báo cáo. Máy chủ Supabase là nguồn sự thật cho chấm câu, thưởng và số dư.

## 2. Đọc theo thứ tự (chỉ đọc phần cần)
1. `docs/context/PROJECT_BRIEF.md` — sản phẩm, **bất biến (mục 6)**.
2. `docs/ai/DECISIONS.md` — đã chốt thì không bàn lại.
3. `docs/ai/ROLES.md` — bạn là ai, được làm gì.
4. `docs/ai/WORKFLOW.md` — quy trình worktree, giao việc, review.
5. Spec task được giao: `docs/ai/tasks/T-xxx.md` + skill ghi trong task.
6. Theo việc: `docs/tech/*` (kiến trúc, quy ước, test), `docs/art/*`, `docs/ux/*`, `docs/plan/*`.

## 3. Skill theo vai trò (đọc `SKILL.md` trước khi làm)

Skill nằm ở `.agents/skills/` (Codex, Gemini tự phát hiện; Claude đọc theo đường dẫn).

| Skill | Dùng khi | Ai |
| --- | --- | --- |
| `.agents/skills/dtt-lead/SKILL.md` | Lập kế hoạch, viết task, giao việc, ra quyết định | CL-1 |
| `.agents/skills/dtt-review/SKILL.md` | Review, commit, PR, merge | CL-2 (CL-1) |
| `.agents/skills/dtt-core-csharp/SKILL.md` | Domain/Application C#, sim, test `dotnet` | CX-1 |
| `.agents/skills/dtt-backend-web/SKILL.md` | Supabase, Edge Functions (CX-2); web giáo viên (CX-1 từ M5) | CX-2, CX-1 |
| `.agents/skills/dtt-unity-client/SKILL.md` | Unity presentation, UI binding, mạng, build, PlayMode test | CX-3 |
| `.agents/skills/dtt-art-ux/SKILL.md` | Art, asset, Blender, UI Toolkit, UX | GM-1 |
| `.agents/skills/dtt-asset-acquisition/SKILL.md` | Thêm/tải asset bằng tài khoản PM qua trình duyệt | CL-1 |
| `.agents/skills/dtt-unity-mcp/SKILL.md` | Điều khiển Unity Editor qua MCP | CL-2 (GM-1 chỉ ở phiên tương tác, worktree Unity riêng; worker headless không dùng MCP) |

## 4. Quy tắc bắt buộc
- Tiếng Việt khi trao đổi và trong tài liệu; code, tên định danh, commit message tiếng Anh.
- Mọi file text ghi **UTF-8** (`.cs` có BOM theo `.editorconfig`). Không sinh file qua pipe/console PowerShell (cp1252 biến chữ có dấu thành `?`); sinh bằng Python với `encoding="utf-8"` hoặc ghi file trực tiếp. Tạo xong file có tiếng Việt → kiểm không còn `?` giữa chữ.
- Chỉ làm trong **worktree và vùng file** của task. Không sửa `docs/ai/TASKS.md`, `HANDOFF.md`, `DECISIONS.md`, `docs/plan/*` trừ khi bạn là CL-1.
- **Codex và Gemini không commit, không push.** Kết thúc bằng báo cáo `docs/ai/reports/T-xxx.md` (mẫu trong `docs/ai/TASK_TEMPLATE.md`).
- Quy tắc trên **thay** mục "Trước khi dừng" trong hướng dẫn chung (`~/.ai-shared/GLOBAL.md`, `~/.codex*/AGENTS.md`, `~/.gemini/GEMINI.md`) đối với worker: không sửa `docs/ai/TASKS.md`/`HANDOFF.md`, chỉ viết báo cáo.
- File mới dưới `unity/Assets` tạo ngoài Unity Editor → sinh `.meta` ngay: `python tools/unity/gen-meta.py <path>`.
- Lệnh không chạy được trong sandbox (Supabase CLI, Unity batchmode): viết test, ghi lệnh trong báo cáo để CL-2 chạy.
- Không ai đụng nhánh `main`. Mọi thay đổi vào `dev` qua PR đã review, trừ file điều phối `docs/ai/**`, `docs/plan/**` do CL-1 commit thẳng (P-21).
- Không sửa file trong `unity/Assets/ThirdParty/**`, `Library/`, `Temp/`, `Logs/`, package cache. Đổi asset bên thứ ba bằng variant/material của dự án.
- Domain/Application C# không tham chiếu `UnityEngine`, không `DateTime.Now`, không `System.Random` trực tiếp.
- Không đưa bí mật (khóa `service_role`, mật khẩu, token) hay dữ liệu học sinh thật vào repo, log, ảnh.
- Asset: chỉ miễn phí, license rõ, ghi vào `docs/art/ASSET_REGISTER.csv`. Không mua; không thao tác trên tài khoản PM trừ CL-1 theo danh sách PM đã duyệt.
- Mơ hồ hoặc cần đổi quyết định: ghi câu hỏi trong báo cáo, làm tiếp phần độc lập; không tự mở rộng phạm vi.
- Không nói "đã chạy/đã kiểm" nếu chưa chạy thật; dán lệnh và kết quả.

## 5. Lệnh hay dùng
```bash
dotnet test sim/DaoTriThuc.Sim.sln
# backend: chỉ CI (job backend) chạy supabase test db + deno test; xem bằng `gh pr checks`
cd web && npm test
```
```powershell
tools/unity/run-tests.ps1 -ProjectPath unity -Platform EditMode   # script tạo ở T-013
```
Lần đầu clone/checkout tích hợp: `bash tools/agents/setup-git.sh`.
Đường dẫn máy: Unity `D:/6000.0.85f1/Editor/Unity.exe`; Blender `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`.

## 6. Trạng thái hiện tại
Xem `docs/ai/HANDOFF.md` và `docs/ai/TASKS.md`.
