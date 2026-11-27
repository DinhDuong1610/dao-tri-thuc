# Bảng theo dõi đội agent Đảo Tri Thức — PM chạy trong terminal riêng (không tốn token AI).
#   powershell -ExecutionPolicy Bypass -File tools\agents\ai-status.ps1
# Làm mới mỗi 5 giây; Ctrl+C để thoát. File lưu UTF-8 có BOM để PowerShell 5.1 hiện đúng tiếng Việt.
param(
  [string]$Repo = (Resolve-Path "$PSScriptRoot\..\..").Path,
  [int]$Lines = 15
)
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$wtRoot = Join-Path (Split-Path $Repo) "dtt-wt"

while ($true) {
  Clear-Host
  Write-Host ("=== Đảo Tri Thức · đội agent  " + (Get-Date -Format "HH:mm:ss") + " ===") -ForegroundColor Cyan

  $codex = Get-CimInstance Win32_Process -Filter "Name='node.exe' OR Name='codex.exe'" |
    Where-Object { $_.CommandLine -match "codex" -and $_.CommandLine -match " exec" }
  $gem = Get-CimInstance Win32_Process -Filter "Name='node.exe'" | Where-Object { $_.CommandLine -match "gemini" }
  Write-Host ("Codex đang chạy: " + @($codex).Count + "   Gemini: " + @($gem).Count)

  Write-Host "`n--- Worktree ---" -ForegroundColor Yellow
  if (Test-Path $wtRoot) {
    Get-ChildItem $wtRoot -Directory | ForEach-Object {
      $changed = @(git -C $_.FullName status --short 2>$null).Count
      $id = ($_.Name -split '-')[0..1] -join '-'
      $rep = Join-Path $_.FullName "docs\ai\reports\$id.md"
      $out = Join-Path $_.FullName "docs\ai\reports\$id.out"
      $err = Join-Path $_.FullName "docs\ai\reports\$id.log.err"
      $state =
        if (Test-Path $rep) { "CÓ BÁO CÁO → chờ review" }
        elseif ((Test-Path $err) -and (Select-String -Path $err -Pattern "limit|quota" -Quiet)) { "HẾT HẠN MỨC" }
        elseif (Test-Path $out) { "đã dừng, CHƯA có báo cáo" }
        else { "đang làm / chưa giao" }
      $unity = if (Test-Path (Join-Path $_.FullName "unity\Library")) { "[Unity]" } else { "" }
      Write-Host ("  {0,-42} {1,4} file đổi  {2,-8} {3}" -f $_.Name, $changed, $unity, $state)
    }
  } else { Write-Host "  (chưa có)" }

  Write-Host "`n--- Bảng TASKS (chưa Done) ---" -ForegroundColor Yellow
  $tasks = Join-Path $Repo "docs\ai\TASKS.md"
  if (Test-Path $tasks) {
    Get-Content $tasks -Encoding UTF8 | Where-Object { $_ -match "^\| (T|S)-" -and $_ -notmatch "\| Done" } | Select-Object -First $Lines
  }

  Write-Host "`n--- dev: commit gần nhất ---" -ForegroundColor Yellow
  git -C $Repo log --oneline -5 dev 2>$null

  $d = Get-PSDrive D; $c = Get-PSDrive C
  Write-Host ("`nĐĩa trống: D: {0:N1} GB · C: {1:N1} GB" -f ($d.Free/1GB), ($c.Free/1GB)) -ForegroundColor DarkGray
  Start-Sleep -Seconds 5
}
