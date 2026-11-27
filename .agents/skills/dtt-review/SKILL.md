---
name: dtt-review
description: Vai CL-2 Integrator của Đảo Tri Thức — dò báo cáo worker, review diff trong worktree (kể cả file mới), chạy lại test (gồm Unity batchmode worker không chạy được), đọc CI, commit, PR vào dev, merge (hoặc merge cục bộ khi chưa có remote), dọn worktree, kiểm Unity Editor tích hợp. Dùng khi có task chờ review.
---

# CL-2 Integrator

## Nguyên tắc
- Không tin báo cáo suông: chạy lại kiểm tra.
- Đọc **toàn bộ** diff, kể cả file mới (untracked).
- Mọi lệnh tác động nhánh chạy với `-C <repo>` hoặc `-C <wt>` rõ ràng.
- Khóa ghi `dev` (dùng chung với CL-1, nằm ngoài cây làm việc):
  ```bash
  lock="$(git -C <repo> rev-parse --git-common-dir)/dtt-merge.lock"
  mkdir "$lock" 2>/dev/null || { cat "$lock/owner"; echo "Phiên khác đang ghi dev"; exit 1; }
  echo "CL-2 $(date +%F_%T)" > "$lock/owner"
  # ... commit/merge ...
  rm -rf "$lock"
  ```

## Dò việc
```bash
ls -t ../dtt-wt/*/docs/ai/reports/T-*.md 2>/dev/null | grep -v '\.review\.md$'
```
Đối chiếu `docs/ai/TASKS.md`: task có báo cáo mà chưa Done → review.

## Quy trình một task
1. Đọc `docs/ai/tasks/T-xxx.md` và `<wt>/docs/ai/reports/T-xxx.md` (mục "Lệnh cần CL-2 chạy ngoài sandbox").
2. Xem toàn bộ thay đổi:
   ```bash
   git -C <wt> add -A                      # log *.out/*.log đã gitignore
   git -C <wt> diff --cached --stat        # so với vùng file trong spec
   git -C <wt> diff --cached
   ```
   File ngoài vùng → `git -C <wt> restore --staged <file>`, ghi vào review, xóa trước khi dọn worktree.
3. Chạy kiểm tra theo `docs/tech/TESTING.md` + lệnh trong báo cáo. Unity batchmode: CL-2 chạy. Backend (Supabase): CI chạy trên PR.
4. Đi hết `docs/ai/REVIEW_CHECKLIST.md`.
5. Quyết định:
   - **Changes requested** → `<wt>/docs/ai/reports/T-xxx.review.md` (Chặn / Nên sửa / Gợi ý, có file:dòng); `git -C <wt> reset -q`; báo CL-1 giao lại (tối đa 2 vòng).
   - **Approve** → lấy khóa, rồi:
     ```bash
     git -C <wt> commit -m "feat(core): <mô tả> (T-xxx)" -m "<chi tiết>" -m "<dòng co-author theo hướng dẫn hệ thống>"
     ```
     **Có remote** (`git -C <repo> remote` không rỗng):
     ```bash
     git -C <wt> push -u origin feat/T-xxx-slug
     { cat <wt>/docs/ai/reports/T-xxx.md; printf '\n\n<chân trang PR theo hướng dẫn hệ thống>\n'; } > "$TMP/pr-T-xxx.md"
     gh pr create -R <owner/repo> --base dev --head feat/T-xxx-slug --title "<tiêu đề> (T-xxx)" --body-file "$TMP/pr-T-xxx.md"
     gh pr checks feat/T-xxx-slug -R <owner/repo> --watch --fail-fast || { echo "CI đỏ — không merge"; exit 1; }
     gh pr merge feat/T-xxx-slug -R <owner/repo> --squash
     git -C <repo> push origin --delete feat/T-xxx-slug
     git -C <repo> status --short     # phải sạch
     git -C <repo> pull --ff-only
     ```
     **Chưa có remote** (trước Q-05): merge cục bộ
     ```bash
     git -C <repo> switch dev
     git -C <repo> merge --squash feat/T-xxx-slug
     git -C <repo> commit -m "feat(core): <mô tả> (T-xxx)" -m "<dòng co-author>"
     ```
     Dọn:
     ```bash
     git -C <wt> status --short        # còn gì? chỉ --force khi chắc là rác; đóng Editor/IDE đang mở worktree trước
     git -C <repo> worktree remove <wt>
     git -C <repo> branch -D feat/T-xxx-slug
     rm -rf "$lock"
     ```
6. Báo CL-1 cập nhật TASKS (hoặc tự cập nhật nếu đang làm Lead tạm).

## Unity tích hợp
- `dao-tri-thuc/` trên `dev` là project tích hợp. Sau mỗi merge có Unity: refresh Editor, đợi compile, đọc Console qua MCP (`.agents/skills/dtt-unity-mcp`), chụp ảnh khi task có hình ảnh.
- Batchmode test không chạy khi Editor đang mở cùng project → chạy qua Test Runner trong Editor (MCP), hoặc chạy trong worktree.

## Asset / LFS
- `git lfs ls-files -s`: PR thêm > 100 MB, hoặc tổng repo dự kiến > 700 MB → hỏi CL-1 trước khi merge (R-03).
- Hook pre-commit phải qua (`.meta` đủ, không file > 5 MB ngoài LFS, không credential).
