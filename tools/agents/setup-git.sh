#!/usr/bin/env bash
# Cấu hình Git một lần cho mỗi clone (worktree dùng chung cấu hình). Chạy lại an toàn.
#   tools/agents/setup-git.sh [đường dẫn Unity.exe]
set -euo pipefail
unity="${1:-${UNITY_EDITOR:-D:/6000.0.85f1/Editor/Unity.exe}}"
merge="$(dirname "$unity")/Data/Tools/UnityYAMLMerge.exe"
[ -f "$merge" ] || { echo "Không thấy UnityYAMLMerge: $merge" >&2; exit 2; }
# hooksPath trước: hook LFS (pre-push, post-checkout, post-commit, post-merge) nằm sẵn trong tools/git-hooks
git config core.hooksPath tools/git-hooks
git lfs install --local --skip-repo >/dev/null
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'$merge' merge -h -p --force %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
git config core.autocrlf false
git config pull.ff only
git config core.longpaths true
for h in pre-push post-checkout post-commit post-merge pre-commit; do
  [ -x "tools/git-hooks/$h" ] || { echo "Thiếu hook tools/git-hooks/$h" >&2; exit 2; }
done
echo "OK: UnityYAMLMerge=$merge · hooksPath=tools/git-hooks (pre-commit + LFS) · autocrlf=false"
