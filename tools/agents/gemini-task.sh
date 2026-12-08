#!/usr/bin/env bash
# DỰ PHÒNG (P-32): GM-1 mặc định chạy trong Antigravity. Script này giao task chỉ sửa file cho Gemini CLI headless.
#
#   tools/agents/gemini-task.sh <worktree> <task.md> <file kết quả>
#
# --skip-trust: worktree trong dtt-wt/ chưa được trust thì auto_edit bị hạ về default và mọi edit bị từ chối.
# auto_edit: Gemini sửa file; lệnh shell cần duyệt → headless bị từ chối (chủ ý).
# Việc cần Blender/Unity/xem nhiều ảnh: PM mở phiên Gemini tương tác trong worktree (docs/ai/WORKFLOW.md).
# Model headless mặc định gemini-2.5-pro (P-26); `neon` chỉ dùng trong Antigravity tương tác. Model không có trong CLI → script dừng (không treo ở trang đăng nhập).
set -euo pipefail

workdir="${1:?worktree}"
task_file="${2:?task.md}"
out_file="${3:?file kết quả}"
model="${GEMINI_MODEL:-gemini-2.5-pro}"
limit_seconds="${GEMINI_TIMEOUT:-3600}"

git -C "$workdir" rev-parse --is-inside-work-tree >/dev/null 2>&1 || { echo "Không phải git worktree: $workdir" >&2; exit 2; }
[ -f "$task_file" ] || { echo "Không thấy task: $task_file" >&2; exit 2; }
branch="$(git -C "$workdir" rev-parse --abbrev-ref HEAD)"
case "$branch" in main|dev) echo "Từ chối: worktree đang ở nhánh $branch" >&2; exit 2 ;; esac

if ! timeout 60 gemini --list-models </dev/null 2>/dev/null | grep -qE "(^|[ (])$model([ )]|$)"; then
  echo "Model '$model' không có trong 'gemini --list-models'. Đặt GEMINI_MODEL=<model> hoặc chạy phiên tương tác (Antigravity)." >&2
  exit 2
fi

mkdir -p "$(dirname "$out_file")"
task_abs="$(cd "$(dirname "$task_file")" && pwd)/$(basename "$task_file")"
out_abs="$(cd "$(dirname "$out_file")" && pwd)/$(basename "$out_file")"
log="${out_abs%.*}.log"

prompt="Bạn là GM-1 (Art/UX) của dự án Đảo Tri Thức. Đọc GEMINI.md, skill .agents/skills/dtt-art-ux/SKILL.md, rồi làm task sau.
Không git commit/push. Quy tắc dự án thay mục 'Trước khi dừng' của hướng dẫn chung: KHÔNG sửa docs/ai/TASKS.md hay HANDOFF.md;
chỉ viết báo cáo docs/ai/reports/<task-id>.md theo docs/ai/TASK_TEMPLATE.md.

----- TASK -----
$(cat "$task_abs")"

set +e
( cd "$workdir" && timeout "$limit_seconds" gemini --skip-trust -m "$model" --approval-mode auto_edit -o text -p "$prompt" < /dev/null ) > "$out_abs" 2> "$log"
code=$?
set -e
if [ "$code" -eq 124 ]; then echo "TIMEOUT: Gemini quá ${limit_seconds}s (xem $log)." >&2; exit 124; fi
if [ "$code" -ne 0 ]; then
  if tail -n 40 "$log" | grep -qiE "quota|rate limit|resource exhausted|429"; then
    echo "LIMIT_REACHED: Gemini hết hạn mức (xem $log)." >&2; exit 75
  fi
  echo "Gemini lỗi (mã $code), xem $log" >&2; exit "$code"
fi
echo "Xong. Kết quả: $out_abs · log: $log"
