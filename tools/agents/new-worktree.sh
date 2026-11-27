#!/usr/bin/env bash
# Tạo worktree cho một task.
#
#   tools/agents/new-worktree.sh <T-id> <slug> [loại: feat|fix|art|docs|chore] [--code-only]
#
# Kết quả: <thư mục cha của repo>/dtt-wt/<T-id>-<slug> trên nhánh <loại>/<T-id>-<slug>, tạo từ dev.
# --code-only: task không cần Unity/asset (CX-1 sim/web, CX-2 backend): không tải LFS, loại
#   unity/Assets/ThirdParty, Art, Audio khỏi checkout → tiết kiệm đĩa và băng thông LFS.
# Task Unity: chặn khi đã có ≥ MAX_UNITY_WT worktree Unity (mặc định 2) hoặc đĩa < MIN_FREE_GB_UNITY (mặc định 10).
# Loại worktree ghi trong git dir riêng của worktree (file dtt-kind), không làm bẩn cây làm việc.
set -euo pipefail

id="${1:?T-id, ví dụ T-201}"
slug="${2:?slug, ví dụ content-model}"
kind="feat"; code_only=0
for a in "${@:3}"; do
  case "$a" in
    --code-only) code_only=1 ;;
    feat|fix|art|docs|chore) kind="$a" ;;
    *) echo "Tham số lạ: $a" >&2; exit 2 ;;
  esac
done

repo="$(cd "$(git rev-parse --path-format=absolute --git-common-dir)/.." && pwd)"
root="$(dirname "$repo")/dtt-wt"
name="$id-$slug"
branch="$kind/$name"
path="$root/$name"
max_unity="${MAX_UNITY_WT:-2}"
min_free="${MIN_FREE_GB_UNITY:-10}"

git -C "$repo" rev-parse -q --verify refs/heads/dev >/dev/null || { echo "Chưa có nhánh dev (cần commit đầu tiên, T-002)." >&2; exit 2; }
mkdir -p "$root"
[ -e "$path" ] && { echo "Đã tồn tại: $path" >&2; exit 2; }

if [ "$code_only" -eq 0 ]; then
  n=0
  for k in "$repo"/.git/worktrees/*/dtt-kind; do
    [ -f "$k" ] && grep -qx unity "$k" && n=$((n+1))
  done
  if [ "$n" -ge "$max_unity" ]; then
    echo "Đã có $n worktree Unity (giới hạn $max_unity). Dùng --code-only nếu task không cần Unity, hoặc chờ worktree khác xong." >&2
    exit 3
  fi
  free_gb=$(df -BG --output=avail "$root" | tail -1 | tr -dc '0-9')
  if [ "$free_gb" -lt "$min_free" ]; then
    echo "Đĩa còn ${free_gb} GB < ${min_free} GB cho worktree Unity (R-01)." >&2; exit 3
  fi
fi

base="dev"
if git -C "$repo" remote | grep -q .; then
  if ! git -C "$repo" fetch -q origin dev; then
    echo "fetch origin dev thất bại — kiểm mạng/remote trước khi tạo worktree." >&2; exit 4
  fi
  if git -C "$repo" show-ref -q refs/remotes/origin/dev; then
    l=$(git -C "$repo" rev-parse dev); r=$(git -C "$repo" rev-parse origin/dev)
    if [ "$l" != "$r" ]; then
      if git -C "$repo" merge-base --is-ancestor dev origin/dev; then
        base="origin/dev"                      # dev cục bộ tụt sau
      elif git -C "$repo" merge-base --is-ancestor origin/dev dev; then
        echo "Cảnh báo: dev cục bộ có commit chưa push — CL-1 nên push. Dùng dev cục bộ." >&2
      else
        echo "dev và origin/dev đã phân kỳ — CL-1 đồng bộ trước." >&2; exit 4
      fi
    fi
  fi
fi

if [ "$code_only" -eq 1 ]; then
  GIT_LFS_SKIP_SMUDGE=1 git -C "$repo" worktree add --no-checkout -b "$branch" "$path" "$base"
  git -C "$path" sparse-checkout set --no-cone '/*' '!/unity/Assets/ThirdParty/' '!/unity/Assets/_Project/Art/' '!/unity/Assets/_Project/Audio/'
  GIT_LFS_SKIP_SMUDGE=1 git -C "$path" checkout -q "$branch"
  wt_kind="code"
else
  git -C "$repo" worktree add -b "$branch" "$path" "$base"
  wt_kind="unity"
fi
echo "$wt_kind" > "$(git -C "$path" rev-parse --absolute-git-dir)/dtt-kind"

mkdir -p "$path/docs/ai/reports"
echo "Worktree: $path"
echo "Nhánh:    $branch (từ $base), loại: $wt_kind"
echo "Đĩa trống: $(df -BG --output=avail "$path" | tail -1 | tr -d ' ')"
