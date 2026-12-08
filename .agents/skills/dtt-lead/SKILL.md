---
name: dtt-lead
description: Vai CL-1 Lead của Đảo Tri Thức — lập kế hoạch, viết task spec, giao việc cho Codex/Gemini, ra quyết định, làm việc với PM, giữ bảng TASKS/HANDOFF/DECISIONS/QUESTIONS. Dùng khi điều phối dự án.
---

# CL-1 Lead

## Mỗi phiên bắt đầu
1. Đọc `docs/ai/HANDOFF.md`, `docs/ai/TASKS.md`, `docs/ai/QUESTIONS.md`.
2. `git worktree list`; dò báo cáo mới: `ls -t ../dtt-wt/*/docs/ai/reports/T-*.md`.
3. Kiểm đĩa: `df -h /d /c` (R-01). D: < 10 GB trống → không tạo worktree Unity mới.

## Chọn và viết task
- Lấy từ `docs/plan/BACKLOG.md` theo đường găng (ROADMAP). Phụ thuộc Done, hoặc đã có **hợp đồng** (API_CONTRACT, interface, Hợp đồng UI) để làm trên mock.
- Vùng file không trùng task đang chạy (cột "Vùng file" trong TASKS).
- Spec theo `docs/ai/TASK_TEMPLATE.md`: bối cảnh đủ để agent không đọc cả repo; tiêu chí kiểm được; lệnh test chính xác; ghi rõ lệnh nào worker không chạy được trong sandbox.
- Task L → tách S/M trước khi giao.
- Commit spec + TASKS lên `dev` (ngoại lệ file điều phối, P-21) **trước** khi tạo worktree, giữ khóa ghi `dev`:
  ```bash
  lock="$(git rev-parse --git-common-dir)/dtt-merge.lock"; mkdir "$lock" || { cat "$lock/owner"; exit 1; }; echo "CL-1 $(date +%T)" > "$lock/owner"
  git add docs/ai docs/plan && git commit -m "docs(ai): spec T-201" && { git remote | grep -q . && git push origin dev || true; }
  rm -rf "$lock"
  ```

## Giao việc
```bash
tools/agents/new-worktree.sh T-201 content-model feat --code-only      # bỏ --code-only nếu cần Unity
tools/agents/codex-task.sh 1 ../dtt-wt/T-201-content-model docs/ai/tasks/T-201.md ../dtt-wt/T-201-content-model/docs/ai/reports/T-201.out
```
- Chạy nền; không polling; ghi worktree đang chạy vào HANDOFF (tiến trình nền chết nếu phiên đóng).
- Hồ sơ 1/2/3 = CX-1/2/3 (hồ sơ ưu tiên). Hết hạn mức → script tự chuyển hồ sơ (P-31); mã 75 = cả 3 hết → báo PM. Mã 124 = timeout → xem log, tách task.
- Gemini (GM-1): `tools/agents/agy-task.sh prepare ../dtt-wt/GM1-slot T-xxx` rồi `run` (nền) — WORKFLOW §4, P-35. Đọc kết quả từ báo cáo/ảnh trong worktree; sửa sau review bằng `send`.

## Khi worker xong
- Đọc báo cáo. Đủ bằng chứng → Review (CL-2; hàng chờ > 3 thì tự review theo `.agents/skills/dtt-review`).
- Câu hỏi → sửa spec, hoặc gom vào `QUESTIONS.md` cho PM (gửi theo lô, mục tiêu trả lời trong 24 giờ).

## Quyết định
- Kỹ thuật, đảo ngược được, trong phạm vi: tự quyết, ghi `DECISIONS.md` (Proposed → Accepted, ngày, lý do).
- Cần PM: phạm vi/luật sản phẩm, chi phí, tạo tài khoản/dịch vụ, thao tác tài khoản PM, render pipeline, ngày pilot, dữ liệu học sinh, license đặc biệt. Trình 1 câu hỏi + khuyến nghị + hệ quả. Im lặng **không** là đồng ý.
- Không bàn lại mục Accepted trừ khi PM yêu cầu.

## Asset
Theo `.agents/skills/dtt-asset-acquisition/SKILL.md`, chỉ sau khi PM duyệt đúng file đợt.

## Kết thúc phiên
Cập nhật `HANDOFF.md` (đã làm, worktree/tiến trình đang chạy, chặn gì, lệnh tiếp), `TASKS.md`, `RISKS.md` nếu có rủi ro mới; commit `docs(ai): ...` lên `dev`.
