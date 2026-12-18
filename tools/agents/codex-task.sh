#!/usr/bin/env bash
# Giao một task cho Codex (CX-1/2/3). Claude (CL-1) chạy lệnh này ở chế độ nền.
#
#   tools/agents/codex-task.sh <hồ sơ ưu tiên 1|2|3> <worktree> <task.md> <file kết quả>
#
# Hồ sơ: 1 = ~/.codex (CX-1), 2 = ~/.codex-2 (CX-2), 3 = ~/.codex-3 (CX-3).
# Model gpt-6.3-astra ("astra6.3"), reasoning medium (P-31 rev, PM 18/12).
# Quyền (D-31, PM 19/12): mặc định CODEX_SANDBOX=full → danger-full-access, không sandbox Windows nên không hỏi UAC,
# Codex tự chạy được Unity batchmode/dotnet/npm. CODEX_SANDBOX=workspace → cách cũ (workspace-write, sandbox elevated, có thể hỏi UAC).
# Codex KHÔNG commit/push, không đọc .env, không gọi project Supabase thật — ràng buộc bằng lời dặn, không còn bằng sandbox.
# Tắt plugin trình duyệt / điều khiển máy và MCP node_repl, unityMCP cho phiên này:
# worker không được chạm tới Chrome đã đăng nhập tài khoản PM hay Unity Editor tích hợp.
#
# Hết hạn mức (P-31): tự chuyển sang hồ sơ kế tiếp (1→2→3→1), tiếp tục trong CÙNG worktree; hồ sơ hết hạn mức
# được đánh dấu CODEX_LIMIT_COOLDOWN_H giờ (mặc định 5) trong <git-common-dir>/codex-limit-<n> và bị bỏ qua.
# Cả 3 hồ sơ đều hết → thoát mã 75.
set -euo pipefail

preferred="${1:?hồ sơ 1|2|3}"
workdir="${2:?worktree}"
task_file="${3:?task.md}"
out_file="${4:?file kết quả}"
model="${CODEX_MODEL:-gpt-6.3-astra}"
effort="${CODEX_EFFORT:-medium}"
limit_seconds="${CODEX_TIMEOUT:-7200}"
cooldown_h="${CODEX_LIMIT_COOLDOWN_H:-5}"
codex_bin="${CODEX_BIN:-codex}"   # đổi được để kiểm thử script

case "$preferred" in 1|2|3) ;; *) echo "Hồ sơ không hợp lệ: $preferred" >&2; exit 2 ;; esac
home_of() { case "$1" in 1) echo "$HOME/.codex" ;; 2) echo "$HOME/.codex-2" ;; 3) echo "$HOME/.codex-3" ;; esac; }

git -C "$workdir" rev-parse --is-inside-work-tree >/dev/null 2>&1 || { echo "Không phải git worktree: $workdir" >&2; exit 2; }
[ -f "$task_file" ] || { echo "Không thấy task: $task_file" >&2; exit 2; }
branch="$(git -C "$workdir" rev-parse --abbrev-ref HEAD)"
case "$branch" in main|dev) echo "Từ chối: worktree đang ở nhánh $branch" >&2; exit 2 ;; esac
common_dir="$(git -C "$workdir" rev-parse --path-format=absolute --git-common-dir)"
nuget_dir="${NUGET_PACKAGES:-$HOME/.nuget/packages}"
dotnet_dir="${DOTNET_CLI_HOME:-$HOME}/.dotnet"
mkdir -p "$(dirname "$out_file")" "$nuget_dir" "$dotnet_dir"
before="$(git -C "$workdir" rev-parse HEAD)"

to_win() { if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else echo "$1"; fi; }
limited_recently() {  # hồ sơ $1 bị đánh dấu hết hạn mức trong cooldown?
  local f="$common_dir/codex-limit-$1"
  [ -f "$f" ] && [ $(( $(date +%s) - $(cat "$f") )) -lt $(( cooldown_h * 3600 )) ]
}

prompt_file="$(mktemp)"
trap 'rm -f "$prompt_file"' EXIT
log="${out_file%.*}.log"
# Windows console mặc định cp1252: Python/PowerShell của worker ghi chữ có dấu thành '?' (gặp ở T-201).
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8

order=("$preferred" $(( preferred % 3 + 1 )) $(( (preferred + 1) % 3 + 1 )))
attempt=0
for profile in "${order[@]}"; do
  if limited_recently "$profile"; then echo "Bỏ qua hồ sơ $profile (hết hạn mức gần đây)." >&2; continue; fi
  attempt=$((attempt + 1))
  {
    echo "Bạn là agent CX-$profile của dự án Đảo Tri Thức. Đọc AGENTS.md, rồi skill ghi trong task, rồi làm task dưới đây."
    echo "Chỉ sửa file trong vùng được phép (worktree của task). TUYỆT ĐỐI không git commit/push/merge/checkout/stash/reset, không sửa .git."
    echo "Không đọc hay in file .env, .env.* hay khóa bí mật; không chạy lệnh tới project Supabase thật (db push, functions deploy, secrets, db query --linked)."
    echo "Không xóa file ngoài worktree. Được chạy Unity batchmode trong worktree này (tools/unity/*.ps1, tools/build/build.ps1) để tự kiểm."
    echo "Quy tắc dự án thay mục 'Trước khi dừng' của hướng dẫn chung: KHÔNG sửa docs/ai/TASKS.md hay HANDOFF.md;"
    echo "chỉ viết báo cáo docs/ai/reports/<task-id>.md theo docs/ai/TASK_TEMPLATE.md."
    echo "Lệnh không chạy được (thiếu license Unity, cần Supabase thật…) thì ghi rõ trong báo cáo để CL-1/CL-2 chạy."
    if [ "$attempt" -gt 1 ]; then
      echo "LƯU Ý: một phiên Codex trước đã làm task này rồi dừng vì hết hạn mức. Xem 'git status' trong worktree,"
      echo "giữ phần đã làm đúng, làm tiếp phần còn thiếu; ghi trong báo cáo là task được tiếp nối."
    fi
    echo
    echo "----- TASK -----"
    cat "$task_file"
  } > "$prompt_file"

  if [ "${CODEX_SANDBOX:-full}" = "workspace" ]; then
    sandbox_args=(-s workspace-write -c sandbox_workspace_write.network_access=true
      --add-dir "$(to_win "$nuget_dir")" --add-dir "$(to_win "$dotnet_dir")")
  else
    sandbox_args=(-s danger-full-access -c approval_policy=never)
  fi
  echo "Chạy hồ sơ $profile (model $model, effort $effort, sandbox ${CODEX_SANDBOX:-full})…" >&2
  set +e
  CODEX_HOME="$(home_of "$profile")" timeout "$limit_seconds" "$codex_bin" exec \
    -m "$model" -c model_reasoning_effort="$effort" \
    "${sandbox_args[@]}" \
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
    date +%s > "$common_dir/codex-limit-$profile"
    cp "$log.err" "$log.p$profile.err" 2>/dev/null || true
    echo "LIMIT_REACHED: hồ sơ $profile hết hạn mức → thử hồ sơ kế tiếp." >&2
    continue
  fi
  if [ "$code" -ne 0 ] || [ ! -s "$out_file" ]; then
    echo "Codex lỗi (mã $code, hồ sơ $profile), xem $log và $log.err" >&2
    exit "${code/#0/1}"
  fi
  if [ "$(git -C "$workdir" rev-parse HEAD)" != "$before" ]; then
    echo "CẢNH BÁO: worktree có commit mới — Codex không được commit. Kiểm tra trước khi review." >&2
  fi
  echo "Xong (hồ sơ $profile). Kết quả: $out_file · log: $log"
  exit 0
done

echo "LIMIT_REACHED: cả 3 hồ sơ Codex đều hết hạn mức (cooldown ${cooldown_h}h). Báo PM." >&2
exit 75
