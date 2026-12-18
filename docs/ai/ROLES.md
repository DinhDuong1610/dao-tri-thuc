# Đội agent và phân vai

Cập nhật 28/11/2026. Quy trình phối hợp chi tiết: [WORKFLOW.md](WORKFLOW.md).

## 1. Đội hình

| Mã agent | Công cụ / hồ sơ | Model | Vai trò | Lane mặc định |
| --- | --- | --- | --- | --- |
| **CL-1 Lead** | Claude Code, `~/.claude` | Opus 5.5, effort medium | Quản lý, lập kế hoạch, quyết định kỹ thuật, giao việc, làm việc với PM, mua/tải asset qua trình duyệt | Lead |
| **CL-2 Integrator** | Claude Code, `CLAUDE_CONFIG_DIR=~/.claude-acc2` | Opus 5.5, effort medium | Review code, chạy test xác minh, commit, mở PR, merge vào `dev`, kiểm tra Unity Editor | Review/Release |
| **CX-1** | Codex CLI, `CODEX_HOME=~/.codex` | `gpt-6.3-astra`, reasoning medium (PM 18/12) | Code chính: domain C# (nội dung, tiến trình câu hỏi, PvE sim, kinh tế/đảo preview, contest) + test; từ M5: web giáo viên | Core → Web |
| **CX-2** | Codex CLI, `CODEX_HOME=~/.codex-2` | `gpt-6.3-astra`, reasoning medium (PM 18/12) | Backend Supabase (SQL, RLS, RPC, Edge Functions TS: chấm, thưởng, contest) + test | Backend |
| **CX-3** | Codex CLI, `CODEX_HOME=~/.codex-3` | `gpt-6.3-astra`, reasoning medium (PM 18/12) | Unity client: presentation, gắn UI với logic, mạng, PlayMode test, build | Client |
| **GM-1 Art/UX** | Gemini trong **Antigravity** + **Blender MCP** (P-32) | Gemini 4 Neon Medium | Art direction, tuyển chọn và xử lý asset, Blender, thiết kế UX, viết UI (UXML/USS), mockup | Art/UX |

Lane là **mặc định**, không phải tường cứng: CL-1 được giao chéo khi một lane rảnh hoặc hết hạn mức, nhưng phải ghi rõ vùng file sở hữu trong task.

**Subagent Codex trong dự án** (`.codex/agents/*.toml`, Codex tự nạp khi chạy trong repo): `cx_core`, `cx_backend`, `cx_client`, `cx_web` (vai theo lane), `cx_tester` (chỉ viết test, không sửa code sản phẩm), `cx_explorer` (chỉ đọc). Worker được gọi subagent trong phạm vi task của mình; mọi ràng buộc của task (vùng file, không commit) áp dụng cho subagent.

## 2. Quyền hạn

| Hành động | CL-1 | CL-2 | CX-* | GM-1 |
| --- | --- | --- | --- | --- |
| Sửa `docs/ai/DECISIONS.md`, `docs/plan/*`, `docs/ai/TASKS.md` | ✅ | đề xuất | ❌ | ❌ |
| Tạo task, giao việc, đổi ưu tiên | ✅ | ❌ | ❌ | ❌ |
| Viết code/asset trong worktree được giao | khi cần | sửa nhỏ khi review | ✅ | ✅ |
| `git commit` | ✅ | ✅ | ❌ | ❌ |
| Push nhánh, mở PR, merge vào `dev` | ✅ | ✅ (người chính) | ❌ | ❌ |
| Đụng `main` | ❌ (chỉ PM) | ❌ | ❌ | ❌ |
| Thao tác trên tài khoản của PM (Asset Store, itch.io, Supabase, GitHub) | ✅ sau khi PM duyệt danh sách/hành động | ❌ | ❌ | ❌ |
| Tải gói asset về máy, nhập vào Unity | ✅ (T-104) | ❌ | ❌ | ❌ (xử lý sau khi CL-1 nhập) |
| Chạy Blender (headless hoặc MCP) | – | – | – | ✅ |

## 3. Trách nhiệm cụ thể

### CL-1 Lead
- Nguồn sự thật về kế hoạch: `docs/plan/ROADMAP.md`, `docs/plan/BACKLOG.md`, bảng `docs/ai/TASKS.md`.
- Viết task spec (`docs/ai/tasks/T-xxx.md`) theo [mẫu](TASK_TEMPLATE.md): mục tiêu, phạm vi file, tiêu chí nghiệm thu, cách test.
- Tạo worktree, chạy lệnh giao việc (`tools/agents/codex-task.sh`, `tools/agents/gemini-task.sh`), theo dõi.
- Ra quyết định kỹ thuật có thể đảo ngược; ghi vào DECISIONS. Quyết định đụng phạm vi sản phẩm, chi phí, tài khoản PM, pipeline render: **trình PM**.
- Mua/tải asset miễn phí bằng trình duyệt đã đăng nhập tài khoản PM, **theo danh sách PM đã duyệt** ([ASSET_SOURCING.md](../art/ASSET_SOURCING.md)).
- Cập nhật `HANDOFF.md` cuối mỗi phiên.

### CL-2 Integrator
- Review mọi diff trước khi commit theo [REVIEW_CHECKLIST.md](REVIEW_CHECKLIST.md); chạy lại test (không tin báo cáo suông).
- Commit theo chuẩn (mục 6 WORKFLOW), push, PR vào `dev`, merge, xóa worktree.
- Giữ khóa ghi `dev` (`.git/dtt-merge.lock`) khi merge; CL-1 cũng lấy khóa này khi commit file điều phối.
- Chủ sở hữu checkout tích hợp `dao-tri-thuc/` (nhánh `dev`) và Unity Editor tích hợp + Unity MCP; chụp ảnh bằng chứng.
- Khi CL-1 vắng/hết hạn mức: tạm làm Lead nhưng **không** đổi DECISIONS đã chốt.

### CX-1 / CX-2 / CX-3 (Codex)
- Chỉ làm trong worktree và vùng file ghi trong task. Không commit, không push, không sửa `docs/ai/TASKS.md`, `DECISIONS.md`.
- Viết test cùng lúc với code; chạy test trước khi báo xong.
- Kết thúc bằng báo cáo `docs/ai/reports/T-xxx.md` theo mẫu (đã làm, file đã đổi, lệnh test + kết quả, giới hạn, câu hỏi).
- Gặp chỗ mơ hồ hoặc cần đổi quyết định: dừng phần đó, ghi câu hỏi trong báo cáo, làm tiếp phần độc lập.

### GM-1 Art/UX (Gemini)
- Sở hữu [ART_BIBLE](../art/ART_BIBLE.md), [UI_STYLE_GUIDE](../ux/UI_STYLE_GUIDE.md), [UX_SPEC](../ux/UX_SPEC.md), sổ asset.
- Tìm kiếm asset **rộng** theo danh sách nguồn bắt buộc, lập shortlist có ảnh + license + điểm phù hợp; **không** tự thêm vào tài khoản PM (việc của CL-1 sau khi PM duyệt).
- Sau khi gói được nhập: tạo prefab variant, material dự án, đổi màu, chuẩn hóa tỉ lệ/pivot; dùng Blender khi cần (ưu tiên script headless).
- Viết UI bằng UI Toolkit (UXML/USS) theo style guide; CX-3 nối logic qua controller.
- Tự tạo model mới **chỉ khi** không có asset phù hợp và CL-1 đồng ý (tốn token).
- Không commit; báo cáo như Codex.

## 4. Kiểm tra trước khi dùng (một lần)

| Việc | Ai làm | Trạng thái |
| --- | --- | --- |
| Model Gemini `neon`: `gemini --list-models` hiện chỉ có `gemini-2.5-pro`, `gemini-3.5-flash`, `gemini-3.1-flash-lite`. Chạy `gemini -m neon` thì CLI mở trang đăng nhập. Cần PM xác nhận `neon` chạy ở đâu (Antigravity hay Gemini CLI) và đăng nhập lại Gemini CLI. | PM | Đã chốt P-26 (28/11): `neon` = Antigravity tương tác; PM còn phải đăng nhập lại Gemini CLI cho headless |
| Codex 3 hồ sơ đã đăng nhập, model `gpt-6.1-sol` + medium trong `config.toml` | CL-1 | Đã thấy cấu hình 28/11 |
| Claude hồ sơ 2 (`~/.claude-acc2`) đặt Opus 5.5 medium | CL-1 | Đã thấy cấu hình 28/11 |
| Unity 6000.0.85f1 tại `D:/6000.0.85f1/Editor/Unity.exe` | CL-1 | Đã thấy |
| Blender 5.3 tại `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe` | GM-1 | Đã thấy |
| Giải phóng đĩa: D: còn ~16 GB, C: còn ~7.5 GB (xem [RISKS](../plan/RISKS.md) R-01, task T-001) | PM + CL-1 | **Chặn M0** |
| `~/.codex-2/config.toml` và `~/.codex-3/config.toml`: mục `[mcp_servers.node_repl.env]` có `CODEX_HOME` trỏ về `~/.codex` (chép từ hồ sơ 1). `codex-task.sh` đã tắt `node_repl` cho worker nên không ảnh hưởng dự án; PM tự sửa nếu dùng Codex tương tác. | PM | Ghi nhận |
| Skill `unity-mcp-orchestrator` chỉ có ở `~/.codex/skills/`; CX-3 dùng `~/.codex-3` → không có. Dự án dùng `.agents/skills/dtt-unity-mcp` và không cho worker gọi Unity MCP (Editor tích hợp thuộc CL-2). | CL-1 | Ghi nhận |
| Gemini: thư mục home đang `DO_NOT_TRUST`; script headless dùng `--skip-trust`. Phiên tương tác: PM chọn "Trust folder" cho `D:/IT/TRAINING/UNITY/dtt-wt` khi được hỏi. | PM | Khi dùng |

Skill nằm ở `.agents/skills/` (Codex và Gemini tự phát hiện ở thư mục này; Claude đọc qua đường dẫn ghi trong `CLAUDE.md`/`AGENTS.md`).
