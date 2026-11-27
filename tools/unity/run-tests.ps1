<#
.SYNOPSIS
  Chạy test Unity (EditMode/PlayMode) bằng batchmode và tóm tắt kết quả (T-013).

.EXAMPLE
  tools/unity/run-tests.ps1 -ProjectPath D:\IT\TRAINING\UNITY\dtt-wt\T-004a-unity-skeleton\unity -Platform EditMode

.NOTES
  Mã thoát: 0 = mọi test pass; 1 = có test fail; 2 = lỗi môi trường
  (không thấy Unity, project không hợp lệ, project đang mở trong Editor, thiếu license, không có file kết quả).
  Đường dẫn Unity: $env:DTT_UNITY_EXE, mặc định D:/6000.0.85f1/Editor/Unity.exe.
  Không truyền -quit: Unity tự thoát sau -runTests.
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$ProjectPath,
  [Parameter(Mandatory = $true)][string]$Platform,
  [string]$ResultsPath,
  [string]$Filter,
  [int]$TimeoutMinutes = 30
)

$ErrorActionPreference = 'Stop'

function Exit-Env([string]$Message) {
  Write-Host "✗ $Message" -ForegroundColor Red
  exit 2
}

# 0. Tham số
if ($Platform -notin @('EditMode', 'PlayMode')) { Exit-Env "Platform phải là EditMode hoặc PlayMode, nhận: $Platform" }

# 1. Unity
$unity = $env:DTT_UNITY_EXE
if ([string]::IsNullOrWhiteSpace($unity)) { $unity = 'D:/6000.0.85f1/Editor/Unity.exe' }
if (-not (Test-Path -LiteralPath $unity -PathType Leaf)) { Exit-Env "Không thấy Unity: $unity (đặt `$env:DTT_UNITY_EXE)" }

# 2. Project
if (-not (Test-Path -LiteralPath $ProjectPath -PathType Container)) { Exit-Env "Project không tồn tại: $ProjectPath" }
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
if (-not (Test-Path -LiteralPath (Join-Path $project 'Assets')) -or -not (Test-Path -LiteralPath (Join-Path $project 'ProjectSettings'))) {
  Exit-Env "Không phải project Unity (thiếu Assets/ hoặc ProjectSettings/): $project"
}

# 3. Project đang mở trong Editor? Lockfile tồn tại và đang bị giữ.
$lock = Join-Path $project 'Temp/UnityLockfile'
if (Test-Path -LiteralPath $lock) {
  try {
    $fs = [System.IO.File]::Open($lock, 'Open', 'ReadWrite', 'None')
    $fs.Close()
  } catch {
    Exit-Env "Project đang mở trong Unity Editor ($lock). Đóng Editor rồi chạy lại."
  }
}

# 4. Đường dẫn kết quả
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
if ([string]::IsNullOrWhiteSpace($ResultsPath)) {
  $outDir = Join-Path (Split-Path $project -Parent) 'TestResults'
  $ResultsPath = Join-Path $outDir "$Platform-$stamp.xml"
}
$outDir = Split-Path $ResultsPath -Parent
if (-not [string]::IsNullOrWhiteSpace($outDir)) { New-Item -ItemType Directory -Force -Path $outDir | Out-Null }
$logPath = [System.IO.Path]::ChangeExtension($ResultsPath, '.log')
if (Test-Path -LiteralPath $ResultsPath) { Remove-Item -LiteralPath $ResultsPath -Force }

# 5. Chạy
$argList = @('-batchmode', '-nographics', '-projectPath', "`"$project`"", '-runTests', '-testPlatform', $Platform,
             '-testResults', "`"$ResultsPath`"", '-logFile', "`"$logPath`"")
if (-not [string]::IsNullOrWhiteSpace($Filter)) { $argList += @('-testFilter', "`"$Filter`"") }

Write-Host "Unity ${Platform}: $project"
Write-Host "  log:     $logPath"
Write-Host "  results: $ResultsPath"
$proc = Start-Process -FilePath $unity -ArgumentList $argList -PassThru -NoNewWindow
$null = $proc.Handle  # PowerShell 5.1: giữ handle để đọc được ExitCode sau khi thoát
if (-not $proc.WaitForExit($TimeoutMinutes * 60 * 1000)) {
  try { $proc.Kill() } catch { }
  Exit-Env "Quá $TimeoutMinutes phút, đã dừng Unity. Xem log: $logPath"
}
$unityExit = $proc.ExitCode

# 6. Không có kết quả → tìm nguyên nhân môi trường trong log (license, project bị mở ở nơi khác)
if (-not (Test-Path -LiteralPath $ResultsPath)) {
  $logText = ''
  if (Test-Path -LiteralPath $logPath) { $logText = Get-Content -LiteralPath $logPath -Raw -ErrorAction SilentlyContinue }
  # Chỉ các thông báo chặn hẳn Editor; log bình thường cũng có dòng "Licensing::... failed validation".
  $licensePatterns = @('No valid Unity Editor license', 'License is not active', 'No ULF license found', 'Unity has not been activated')
  foreach ($p in $licensePatterns) {
    if ($logText -match $p) { Exit-Env "Unity chưa có license hợp lệ ('$p'). Mở Unity Hub, đăng nhập và kích hoạt license. Log: $logPath" }
  }
  if ($logText -match 'another Unity instance is running with this project open') {
    Exit-Env "Project đang mở ở một Unity khác. Log: $logPath"
  }
  Write-Host "--- 30 dòng cuối log ---"
  if (Test-Path -LiteralPath $logPath) { Get-Content -LiteralPath $logPath -Tail 30 }
  Exit-Env "Unity thoát mã $unityExit nhưng không có file kết quả (lỗi biên dịch?). Log: $logPath"
}

# 7. Kết quả NUnit
[xml]$xml = Get-Content -LiteralPath $ResultsPath -Raw -Encoding UTF8
$run = $xml.'test-run'
if ($null -eq $run) { Exit-Env "File kết quả không đúng định dạng NUnit 3: $ResultsPath" }

$total = [int]$run.total; $passed = [int]$run.passed; $failed = [int]$run.failed
$skipped = [int]$run.skipped; $inconclusive = [int]$run.inconclusive
Write-Host ("Kết quả {0}: total {1}, passed {2}, failed {3}, skipped {4}, inconclusive {5} (Unity exit {6})" -f `
  $Platform, $total, $passed, $failed, $skipped, $inconclusive, $unityExit)

if ($failed -gt 0 -or $run.result -like 'Failed*') {
  $xml.SelectNodes("//test-case[@result='Failed']") | ForEach-Object {
    $msg = ''
    if ($_.failure -and $_.failure.message) { $msg = $_.failure.message.InnerText.Trim() }
    Write-Host "  ✗ $($_.fullname): $msg" -ForegroundColor Red
  }
  exit 1
}
if ($total -eq 0) { Write-Host "Cảnh báo: không có test nào chạy." -ForegroundColor Yellow }
exit 0
