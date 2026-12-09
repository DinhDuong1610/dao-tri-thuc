#!/usr/bin/env bash
# Giao việc cho GM-1 (Gemini trong Antigravity) bằng lệnh — không điều khiển màn hình (P-35).
# Dùng `agentapi` có sẵn của Antigravity (language_server.exe agentapi) nói chuyện với dịch vụ nền đang chạy.
#
#   tools/agents/agy-task.sh register <worktree> <projectId>     # một lần cho mỗi worktree (Project tạo trong Antigravity)
#   tools/agents/agy-task.sh register-last <worktree>            # như trên, lấy Project vừa tạo gần nhất trong Antigravity
#   tools/agents/agy-task.sh projects                           # liệt kê worktree đã đăng ký
#   tools/agents/agy-task.sh prepare <worktree> <T-id>           # chuyển worktree GM-1 sang nhánh art/<T-id> từ dev
#   tools/agents/agy-task.sh run <worktree> <T-id> [--no-wait]   # gửi docs/ai/tasks/<T-id>.md, chờ báo cáo
#   tools/agents/agy-task.sh send <conversationId> <tin nhắn>     # nhắn tiếp vào hội thoại (vd. yêu cầu sửa sau review)
#   tools/agents/agy-task.sh status <conversationId>             # metadata hội thoại
#
# "run": GM-1 làm task trong worktree, viết docs/ai/reports/<T-id>.md rồi tạo docs/ai/reports/<T-id>.done
# chứa "DONE" hoặc "BLOCKED <lý do>". Script chờ file .done (AGY_TIMEOUT giây, mặc định 10800).
#   AGY_NOTE="..." : ghi chú thêm vào cuối prompt (vd. lô nào của task).
# Mã thoát: 0 DONE · 3 BLOCKED · 2 lỗi tham số/môi trường (Antigravity chưa mở…) · 124 hết giờ.
# Model: AGY_MODEL (mặc định gemini-4-neon-medium, P-32). Bảng worktree→projectId: <git-common-dir>/agy-projects (cục bộ, không vào repo).
set -euo pipefail

agy_dir="${ANTIGRAVITY_HOME:-$HOME/.gemini/antigravity}"
ls_exe="${AGY_LS_EXE:-$LOCALAPPDATA/Programs/antigravity/resources/bin/language_server.exe}"
model="${AGY_MODEL:-gemini-4-neon-medium}"
timeout_s="${AGY_TIMEOUT:-10800}"
poll_s="${AGY_POLL:-20}"

die() { echo "$*" >&2; exit 2; }
to_unix() { if command -v cygpath >/dev/null 2>&1; then cygpath -u "$1"; else echo "$1"; fi; }
common_dir() { git rev-parse --path-format=absolute --git-common-dir; }
registry() { echo "$(common_dir)/agy-projects"; }
abs() { (cd "$1" && pwd -P); }

live_hub() {  # in "port token" của dịch vụ Antigravity đang chạy (mới nhất)
  local f pid port tok
  for f in $(ls -t "$agy_dir"/daemon/hub_*.json 2>/dev/null); do
    read -r pid port tok < <(python -c "import json,sys;d=json.load(open(sys.argv[1]));print(d['pid'],d['httpPort'],d['csrfToken'])" "$f") || continue
    if tasklist //FI "PID eq $pid" 2>/dev/null | grep -qi language_server; then echo "$port $tok"; return 0; fi
  done
  return 1
}

agentapi() {  # agentapi <args...> với biến môi trường của dịch vụ đang chạy
  local hub port tok
  hub="$(live_hub)" || die "Không thấy Antigravity đang chạy (mở Antigravity rồi chạy lại)."
  read -r port tok <<< "$hub"
  [ -f "$(to_unix "$ls_exe")" ] || die "Không thấy $ls_exe"
  local envs=(ANTIGRAVITY_LS_ADDRESS="127.0.0.1:$port" ANTIGRAVITY_CSRF_TOKEN="$tok")
  [ -n "${AGY_PROJECT_ID:-}" ] && envs+=(ANTIGRAVITY_PROJECT_ID="$AGY_PROJECT_ID")
  env "${envs[@]}" "$(to_unix "$ls_exe")" agentapi "$@"
}

project_of() {  # projectId đã đăng ký cho worktree $1
  local reg w; reg="$(registry)"; w="$(abs "$1")"
  [ -f "$reg" ] && awk -F'\t' -v w="$w" '$1 == w { print $2 }' "$reg" | tail -n1
}

cmd="${1:-}"; shift || true
case "$cmd" in
  register)
    wt="${1:?worktree}"; pid="${2:?projectId (xem: agy-task.sh status <conversationId> → projectId)}"
    git -C "$wt" rev-parse --is-inside-work-tree >/dev/null 2>&1 || die "Không phải git worktree: $wt"
    printf '%s\t%s\n' "$(abs "$wt")" "$pid" >> "$(registry)"
    echo "Đã đăng ký $(abs "$wt") → $pid"
    ;;
  projects)
    [ -f "$(registry)" ] && cat "$(registry)" || echo "(chưa có)"
    ;;
  register-last)  # đăng ký worktree với Project vừa tạo gần nhất trong Antigravity (lastCreatedProjectId)
    wt="${1:?worktree}"
    store="$(to_unix "${APPDATA}")/Antigravity/app_storage.json"
    pid="$(python -c "import json,sys;print(json.load(open(sys.argv[1],encoding='utf-8')).get('lastCreatedProjectId',''))" "$store")"
    [ -n "$pid" ] || die "Không đọc được lastCreatedProjectId trong $store"
    "$0" register "$wt" "$pid"
    ;;
  prepare)  # đưa worktree cố định của GM-1 sang nhánh art/<T-id> mới từ dev
    wt="${1:?worktree}"; tid="${2:?T-id}"
    [ -z "$(git -C "$wt" status --porcelain)" ] || die "Worktree còn thay đổi chưa commit/dọn: $wt"
    git -C "$wt" switch -q -C "art/$tid" dev
    echo "$(abs "$wt") → nhánh art/$tid (từ dev $(git -C "$wt" rev-parse --short HEAD))"
    ;;
  status)
    agentapi get-conversation-metadata "${1:?conversationId}"
    ;;
  send)
    cid="${1:?conversationId}"; shift; msg="${*:?tin nhắn}"
    agentapi send-message --title="CL-1" "$cid" "[CL-1 Lead -> GM-1] $msg"
    ;;
  run)
    wt="${1:?worktree}"; tid="${2:?T-id}"; nowait="${3:-}"
    git -C "$wt" rev-parse --is-inside-work-tree >/dev/null 2>&1 || die "Không phải git worktree: $wt"
    branch="$(git -C "$wt" rev-parse --abbrev-ref HEAD)"
    case "$branch" in main|dev) die "Từ chối: worktree đang ở nhánh $branch (GM-1 phải làm trên nhánh task)." ;; esac
    [ -f "$wt/docs/ai/tasks/$tid.md" ] || die "Worktree chưa có docs/ai/tasks/$tid.md (commit spec lên dev rồi cập nhật worktree)."
    pid="$(project_of "$wt")"; [ -n "$pid" ] || die "Worktree chưa đăng ký Project Antigravity: agy-task.sh register $wt <projectId>"
    done_file="$wt/docs/ai/reports/$tid.done"; rm -f "$done_file"
    wt_win="$(abs "$wt")"; command -v cygpath >/dev/null 2>&1 && wt_win="$(cygpath -w "$wt_win")"
    prompt="[CL-1 Lead -> GM-1] Task $tid. Workspace la worktree $wt_win (nhanh $branch).
Doc GEMINI.md, .agents/skills/dtt-art-ux/SKILL.md, roi lam docs/ai/tasks/$tid.md. Chi sua file trong vung cua task. Khong git commit/push.
Khi xong: viet bao cao docs/ai/reports/$tid.md theo docs/ai/TASK_TEMPLATE.md (anh dat trong docs/ai/reports/$tid/), sau cung tao file docs/ai/reports/$tid.done chi chua mot dong: DONE, hoac BLOCKED <ly do> neu khong lam tiep duoc."
    [ -n "${AGY_NOTE:-}" ] && prompt="$prompt
Ghi chu cua CL-1: $AGY_NOTE"
    out="$(AGY_PROJECT_ID="$pid" agentapi new-conversation --model="$model" --title="$tid" "$prompt")"
    cid="$(printf '%s' "$out" | python -c "import json,sys;print(json.load(sys.stdin)['response']['newConversation']['conversationId'])" 2>/dev/null)" \
      || die "agentapi lỗi: $out"
    echo "conversation=$cid project=$pid task=$tid"
    printf '%s\t%s\t%s\n' "$(date +%FT%T)" "$tid" "$cid" >> "$(common_dir)/agy-conversations"
    [ "$nowait" = "--no-wait" ] && exit 0
    waited=0
    while [ ! -s "$done_file" ]; do
      [ "$waited" -ge "$timeout_s" ] && { echo "TIMEOUT: chưa có $done_file sau ${timeout_s}s (conversation $cid)." >&2; exit 124; }
      sleep "$poll_s"; waited=$((waited + poll_s))
    done
    result="$(head -n1 "$done_file" | tr -d '\r')"
    echo "GM-1: $result (sau ~${waited}s) · báo cáo: $wt/docs/ai/reports/$tid.md · conversation $cid"
    case "$result" in DONE*) exit 0 ;; *) exit 3 ;; esac
    ;;
  *)
    sed -n '2,14p' "$0"; exit 2 ;;
esac
