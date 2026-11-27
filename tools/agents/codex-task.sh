#!/usr/bin/env bash
# Giao một task cho Codex (CX-1/2/3). Claude (CL-1) chạy lệnh này ở chế độ nền.
#
#   tools/agents/codex-task.sh <hồ sơ 1|2|3> <worktree> <task.md> <file kết quả>
#
# Hồ sơ: 1 = ~/.codex (CX-1 Core + Web), 2 = ~/.codex-2 (CX-2 Backend), 3 = ~/.codex-3 (CX-3 Unity client).
# Model gpt-6.1-sol, reasoning medium. Sandbox workspace-write trong worktree, có mạng (restore NuGet/npm),
# được ghi thêm thư mục NuGet ($NUGET_PACKAGES) và ~/.dotnet. Codex KHÔNG commit (sandbox cũng chặn ghi .git của worktree).
# Tắt plugin trình duyệt / điều khiển máy và MCP node_repl, unityMCP cho phiên này:
# worker không được chạm tới Chrome đã đăng nhập tài khoản PM hay Unity Editor tích hợp.
# Hết hạn mức → thoát mã 75; không tự đổi hồ sơ (người dùng quyết định).
set -euo pipefail

profile="${1:?hồ sơ 1|2|3}"
workdir="${2:?worktree}"
task_file="${3:?task.md}"
out_file="${4:?file kết quả}"
model="${CODEX_MODEL:-gpt-6.1-sol}"
effort="${CODEX_EFFORT:-medium}"
limit_seconds="${CODEX_TIMEOUT:-7200}"

case "$profile" in
  1) home="$HOME/.codex" ;;
  2) home="$HOME/.codex-2" ;;
  3) home="$HOME/.codex-3" ;;
  *) echo "Hồ sơ không hợp lệ: $profile" >&2; exit 2 ;;
esac

git -C "$workdir" rev-parse --is-inside-work-tree >/dev/null 2>&1 || { echo "Không phải git worktree: $workdir" >&2; exit 2; }
[ -f "$task_file" ] || { echo "Không thấy task: $task_file" >&2; exit 2; }
branch="$(git -C "$workdir" rev-parse --abbrev-ref HEAD)"
case "$branch" in main|dev) echo "Từ chối: worktree đang ở nhánh $branch" >&2; exit 2 ;; esac
nuget_dir="${NUGET_PACKAGES:-$HOME/.nuget/packages}"   # T-001 có thể dời sang D:/IT/TRAINING/UNITY/dtt-cache/nuget
dotnet_dir="${DOTNET_CLI_HOME:-$HOME}/.dotnet"
mkdir -p "$(dirname "$out_file")" "$nuget_dir" "$dotnet_dir"
before="$(git -C "$workdir" rev-parse HEAD)"

prompt_file="$(mktemp)"
trap 'rm -f "$prompt_file"' EXIT
{
  echo "Bạn là agent CX-$profile của dự án Đảo Tri Thức. Đọc AGENTS.md, rồi skill ghi trong task, rồi làm task dưới đây."
  echo "Chỉ sửa file trong vùng được phép. Không git commit/push (sandbox chặn ghi .git — đó là chủ ý, đừng tìm cách vượt)."
  echo "Quy tắc dự án thay mục 'Trước khi dừng' của hướng dẫn chung: KHÔNG sửa docs/ai/TASKS.md hay HANDOFF.md;"
  echo "chỉ viết báo cáo docs/ai/reports/<task-id>.md theo docs/ai/TASK_TEMPLATE.md."
  echo "Lệnh không chạy được trong sandbox (supabase, Unity batchmode…) thì ghi rõ trong báo cáo để CL-2 chạy."
  echo
  echo "----- TASK -----"
  cat "$task_file"
} > "$prompt_file"

to_win() { if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else echo "$1"; fi; }

log="${out_file%.*}.log"
# Windows console mặc định cp1252: Python/PowerShell của worker ghi chữ có dấu thành '?' (gặp ở T-201).
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
set +e
CODEX_HOME="$home" timeout "$limit_seconds" codex exec \
  -m "$model" -c model_reasoning_effort="$effort" \
  -s workspace-write -c sandbox_workspace_write.network_access=true \
  --add-dir "$(to_win "$nuget_dir")" --add-dir "$(to_win "$dotnet_dir")" \
  -c 'plugins."chrome@openai-bundled".enabled=false' \
  -c 'plugins."browser@openai-bundled".enabled=false' \
  -c 'plugins."computer-use@openai-bundled".enabled=false' \
  -c 'plugins."unified-computer-use@openai-bundled".enabled=false' \
  -c 'mcp_servers.node_repl.enabled=false' \
  -c 'mcp_servers.unityMCP.enabled=false' \
  -C "$workdir" \
  --output-last-message "$out_file" \
  - < "$prompt_file" > "$log" 2> "$log.err"
code=$?
set -e

if [ "$code" -eq 124 ]; then
  echo "TIMEOUT: Codex chạy quá ${limit_seconds}s (xem $log)." >&2; exit 124
fi
if tail -n 40 "$log.err" | grep -qiE "usage limit|hit your limit|quota exceeded|rate limit reached"; then
  echo "LIMIT_REACHED: hồ sơ Codex $profile đã hết hạn mức (xem $log.err)." >&2
  exit 75
fi
if [ "$code" -ne 0 ] || [ ! -s "$out_file" ]; then
  echo "Codex lỗi (mã $code), xem $log và $log.err" >&2
  exit "${code/#0/1}"
fi
if [ "$(git -C "$workdir" rev-parse HEAD)" != "$before" ]; then
  echo "CẢNH BÁO: worktree có commit mới — Codex không được commit. Kiểm tra trước khi review." >&2
fi
echo "Xong. Kết quả: $out_file · log: $log"
