# Đảo Tri Thức

Game Unity giúp học sinh ôn kiến thức (bản thử: Python THCS) qua phòng thủ đảo, xây dựng và thi đua trong khu vực lớp. Giáo viên quản lý lớp, giao bài/contest và xem báo cáo trên web; hai ứng dụng dùng chung dữ liệu qua máy chủ Supabase.

**Trạng thái (28/11/2026):** đã có context, cấu hình đội agent, kế hoạch và skill (rà soát 2 vòng). Chưa có code. Bước tiếp theo: gate **G0a** — PM trả lời [câu hỏi](docs/ai/QUESTIONS.md).

## Đọc theo vai

| Bạn là | Đọc |
| --- | --- |
| PM | [PROJECT_BRIEF](docs/context/PROJECT_BRIEF.md) → [ROADMAP](docs/plan/ROADMAP.md) → [QUESTIONS](docs/ai/QUESTIONS.md) |
| Mọi agent | [AGENTS.md](AGENTS.md) → [ROLES](docs/ai/ROLES.md) → [WORKFLOW](docs/ai/WORKFLOW.md) → skill trong [.agents/skills](.agents/skills) |
| Claude | [CLAUDE.md](CLAUDE.md) |
| Gemini | [GEMINI.md](GEMINI.md) |

## Cấu trúc

```text
AGENTS.md CLAUDE.md GEMINI.md     cấu hình agent
.agents/skills/                   skill theo vai trò
docs/context/                     sản phẩm (nguồn sự thật)
docs/ai/                          vai trò, quy trình, quyết định, câu hỏi, bảng task, mẫu, checklist
docs/plan/                        lộ trình, backlog, rủi ro, DoD
docs/tech/                        kiến trúc, quy ước, test
docs/art/  docs/ux/               art bible, nguồn asset, Blender, UX spec, style guide
docs/sources/                     báo cáo v03, ảnh concept, tài liệu bản cũ (tham khảo)
tools/agents/ tools/git-hooks/    script giao việc, theo dõi, cấu hình git, hook
```

## Bắt đầu trên máy

```bash
bash tools/agents/setup-git.sh                  # một lần: LFS, UnityYAMLMerge, hook
powershell -ExecutionPolicy Bypass -File tools/agents/ai-status.ps1   # bảng theo dõi đội agent
```

Dự án cũ (tham khảo): `D:/IT/TRAINING/UNITY/island-of-knowledge`.
