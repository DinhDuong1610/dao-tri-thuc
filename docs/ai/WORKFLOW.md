# Quy trình phối hợp đa agent

Áp dụng cho 6 agent trong [ROLES.md](ROLES.md). Mục tiêu: chạy song song tối đa nhưng **không ai ghi đè việc của ai**, mọi thay đổi code/asset vào `dev` đều đã được review và test.

## 1. Nguyên tắc

1. **Một task = một worktree = một nhánh = một agent.** Không hai agent ghi cùng một worktree.
2. **Vùng file sở hữu**: mỗi task ghi rõ glob file được sửa. Hai task chạy song song không được giao nhau về vùng file. Scene `.unity` và prefab dùng chung luôn chỉ có **một** chủ tại một thời điểm.
3. **Worker không commit.** Codex/Gemini làm xong, viết báo cáo; Claude review rồi mới commit. (Sandbox Codex cũng chặn ghi `.git` của worktree — đó là chủ ý.)
4. **File điều phối chỉ CL-1 ghi**: `docs/ai/TASKS.md`, `HANDOFF.md`, `DECISIONS.md`, `QUESTIONS.md`, `docs/ai/tasks/**`, `docs/plan/**`. CL-1 **commit thẳng lên `dev`** riêng cho các đường dẫn này (ngoại lệ duy nhất của luật "dev chỉ nhận PR"), commit message `docs(ai): ...`. Nhờ vậy worktree mới tạo từ `dev` luôn thấy spec và bảng mới nhất.
5. **Quy tắc này thay mục "Trước khi dừng" của hướng dẫn chung (`~/.ai-shared/GLOBAL.md`) đối với worker**: worker chỉ ghi `docs/ai/reports/T-xxx.md` trong worktree của mình, không sửa TASKS/HANDOFF.
6. **Bằng chứng hơn lời kể**: "xong" nghĩa là có lệnh test + kết quả, ảnh chụp (với hình ảnh/UI), hoặc đường dẫn file kiểm chứng.

## 2. Bố cục thư mục trên máy

```text
D:/IT/TRAINING/UNITY/
  dao-tri-thuc/            checkout tích hợp, nhánh dev — CL-1/CL-2; Unity Editor + MCP tích hợp mở ở đây
  dtt-wt/<T-id>-<slug>/    worktree của từng task
  dtt-asset-sources/<asset-id>/   gói asset gốc tải về — KHÔNG nằm trong repo
  dtt-cache/               cache Asset Store, npm, NuGet, Unity (dời khỏi C:, T-001)
```

Tạo worktree: `tools/agents/new-worktree.sh <T-id> <slug> [feat|fix|art|docs|chore] [--code-only]`. Xóa sau khi merge (dtt-review). Log của lệnh giao việc (`*.out`, `*.log`, `*.log.err`) nằm trong `docs/ai/reports/` nhưng đã gitignore.

### Worktree và đĩa (RISKS R-01)

- `--code-only` cho task không cần Unity/asset (sim C#, backend, web): không tải LFS, bỏ `ThirdParty/`, `Art/`, `Audio/` khỏi checkout, không sinh `Library/`.
- Task cần Unity Editor: script chặn khi đã có **2 worktree Unity** (`MAX_UNITY_WT`). Một worktree Unity URP có asset tốn khoảng 3–6 GB. CL-1 xếp hàng task Unity.
- Không ai mở **cùng một** project Unity ở hai Editor. Batchmode test không chạy khi Editor đang mở project đó (khóa `Temp/UnityLockfile`).

## 3. Vòng đời task

```text
Backlog → Ready → Assigned → InProgress → Review → (ChangesRequested → InProgress) → Done
                                    ↘ Blocked (ghi lý do + ai gỡ)
```

| Bước | Ai | Việc |
| --- | --- | --- |
| Ready | CL-1 | Viết `docs/ai/tasks/T-xxx.md` theo [TASK_TEMPLATE](TASK_TEMPLATE.md), commit lên `dev`. Phụ thuộc đã Done hoặc có hợp đồng giao diện; vùng file không trùng task đang chạy. |
| Assigned | CL-1 | Tạo worktree (sau commit spec), cập nhật TASKS, chạy lệnh giao việc (spec được nhúng vào prompt — không chép file). |
| InProgress | worker | Làm, test, viết báo cáo `docs/ai/reports/T-xxx.md`. |
| Review | CL-2 (hoặc CL-1) | CL-2 tự dò báo cáo mới: `ls ../dtt-wt/*/docs/ai/reports/T-*.md`. Đọc diff (gồm file mới), chạy lại test, kiểm theo [REVIEW_CHECKLIST](REVIEW_CHECKLIST.md). |
| ChangesRequested | CL-2 | Ghi `docs/ai/reports/T-xxx.review.md` trong worktree, báo CL-1 giao lại cùng worker/worktree (tối đa 2 vòng; quá thì CL-1 xem lại spec). |
| Done | CL-2 | Commit, push, PR vào `dev`, merge, xóa worktree + nhánh; CL-1 cập nhật TASKS/HANDOFF trong ngày. |

## 4. Giao việc

### Codex (headless, mặc định)

```bash
tools/agents/codex-task.sh <1|2|3> ../dtt-wt/T-xxx-slug docs/ai/tasks/T-xxx.md ../dtt-wt/T-xxx-slug/docs/ai/reports/T-xxx.out
```

- Model `gpt-6.3-astra` medium (PM 18/12). Hồ sơ 1/2/3 = CX-1/CX-2/CX-3 (hồ sơ ưu tiên). Sandbox `workspace-write` trong worktree, **có mạng** (restore NuGet/npm), được ghi `~/.nuget`, `~/.dotnet`. Plugin trình duyệt/điều khiển máy và MCP `node_repl`, `unityMCP` bị tắt cho phiên worker.
- Lệnh ngoài sandbox: **Unity batchmode** → CL-2 chạy khi review và dán kết quả; **Supabase test** → CI chạy trên PR, CL-2 đọc kết quả (`gh pr checks`). Không chạy Codex với `danger-full-access` khi PM chưa duyệt.
- Claude chạy lệnh ở chế độ nền và nhận thông báo khi xong (tiến trình nền chết nếu phiên Claude đóng → ghi worktree đang chạy vào HANDOFF).
- Hết hạn mức: script **tự chuyển** sang hồ sơ kế tiếp (1→2→3→1) trong cùng worktree, đánh dấu hồ sơ hết hạn mức 5 giờ (P-31). Mã 75 = cả 3 hồ sơ đều hết → báo PM. Mã 124 = timeout.
- PM theo dõi bằng `tools/agents/ai-status.ps1` trong terminal riêng (không tốn token).

### Gemini

- **Mặc định: Antigravity qua lệnh `agentapi`** (P-35) — không điều khiển màn hình. PM chỉ cần mở Antigravity + Blender.
  - Worktree cố định của GM-1: `../dtt-wt/GM1-slot` (worktree Unity), gắn **một** Project Antigravity (tạo một lần, `agy-task.sh register-last`).
  - Mỗi task: commit spec lên `dev` → `tools/agents/agy-task.sh prepare ../dtt-wt/GM1-slot T-xxx` → `tools/agents/agy-task.sh run ../dtt-wt/GM1-slot T-xxx` (chạy nền; Gemini 4 Neon Medium; chờ file `docs/ai/reports/T-xxx.done`: `DONE` → mã 0, `BLOCKED …` → mã 3).
  - Sửa sau review: `tools/agents/agy-task.sh send <conversationId> "…"` (id in ra khi `run`, lưu ở `<git-common-dir>/agy-conversations`).
  - Merge xong: dọn worktree về sạch (commit đã vào PR) rồi `prepare` task sau. Không xóa worktree này.
- Kết quả: GM-1 viết báo cáo `docs/ai/reports/T-xxx.md` + ảnh trong worktree; CL-1 đọc file, không dựa vào lời tóm tắt trong chat.
- Dự phòng: `tools/agents/gemini-task.sh` (headless, cần đăng nhập Gemini CLI).

### Claude-2

PM mở phiên Claude Code thứ hai: `$env:CLAUDE_CONFIG_DIR="$HOME\.claude-acc2"; claude` trong `dao-tri-thuc/`, câu mở đầu: `Vai CL-2. Review các task có báo cáo mới.`

## 5. Song song hóa

- Tối đa cùng lúc: 3 task Codex (mỗi hồ sơ 1) + 1 task Gemini + review của CL-2. Hàng chờ review > 3 → CL-1 review thay.
- Ưu tiên xếp hàng: đường găng (ROADMAP) → task gỡ chặn lane khác → task độc lập.
- Khi hai lane phụ thuộc nhau, giao **hợp đồng** trước: interface C# (CX-1), [API_CONTRACT](../tech/API_CONTRACT.md) (RPC, DTO, mã lỗi), Hợp đồng UI trong [UI_STYLE_GUIDE](../ux/UI_STYLE_GUIDE.md) (tên phần tử UXML). Bên dùng làm việc trên mock theo hợp đồng.

## 6. Git

- `main`: chỉ PM. `dev`: tích hợp; nhận PR đã review + commit file điều phối của CL-1 (mục 1.4).
- Nhánh: `feat|fix|art|docs|chore/T-xxx-slug`.
- Commit tiếng Anh, Conventional Commits, có mã task: `feat(core): add requirement-based grading (T-201)`; kết thúc bằng dòng co-author theo hướng dẫn hệ thống của phiên Claude.
- PR: làm gì, bằng chứng test, ảnh (nếu có hình), giới hạn. Merge squash.
- Không commit: `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, `bin/`, build, gói asset gốc, bí mật.
- Unity: Force Text, Visible Meta, `UnityYAMLMerge` (cấu hình bằng `tools/agents/setup-git.sh`), LFS cho nhị phân, hook pre-commit kiểm `.meta`/kích thước/bí mật ([CONVENTIONS](../tech/CONVENTIONS.md)).
- Khóa ghi `dev` (chỉ một phiên Claude commit/merge vào `dev` một lúc, gồm cả commit file điều phối của CL-1): `lock="$(git rev-parse --git-common-dir)/dtt-merge.lock"; mkdir "$lock"` (nguyên tử, nằm ngoài cây làm việc; thất bại = phiên kia đang giữ, đọc `$lock/owner`), ghi `owner`, xóa sau khi push. CL-1 `git push origin dev` ngay sau mỗi commit `docs(ai)`.

## 7. Giao tiếp và trạng thái

| Kênh | Nội dung | Ai ghi |
| --- | --- | --- |
| `docs/ai/TASKS.md` | Bảng trạng thái task | CL-1 |
| `docs/ai/tasks/T-xxx.md` | Spec task | CL-1 |
| `docs/ai/reports/T-xxx.md` (trong worktree, vào PR) | Báo cáo worker | worker |
| `docs/ai/reports/T-xxx.review.md` | Nhận xét review | CL-2 |
| `docs/ai/HANDOFF.md` | Tóm tắt phiên, việc dở, lệnh chạy, worktree đang chạy | CL-1 (CL-2 khi làm Lead tạm) |
| `docs/ai/DECISIONS.md` | Quyết định | CL-1; PM duyệt mục `[PM]` |
| `docs/ai/QUESTIONS.md` | Câu hỏi chờ PM (gom theo lô, mục tiêu PM trả lời trong 24 giờ) | CL-1 |
| `docs/ai/RETRO.md` | Bài học sau mỗi mốc | CL-1 |

## 8. Hạn mức và sự cố

- Agent hết hạn mức giữa task: worktree giữ nguyên; agent cùng lane tiếp tục từ báo cáo dở. Không tự đổi tài khoản.
- Worktree hỏng: xóa và tạo lại từ `dev`, không sửa tay lịch sử.
- Xung đột YAML Unity: UnityYAMLMerge; không tự giải được → chọn một phía, giao lại task cho chủ vùng file.
- Agent vi phạm quy tắc (sửa ngoài vùng, commit, đụng `main`): loại phần vi phạm khi review, ghi vào RETRO, bổ sung skill.
