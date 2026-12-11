<#
.SYNOPSIS
  Dựng cảnh S-06 và build Windows x64 Development.
.NOTES
  Mã thoát 0: build thành công. 1: lỗi biên dịch, dựng cảnh hoặc build.
  Mã thoát 2: lỗi môi trường. Đặt DTT_UNITY_EXE để chọn Unity.
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$ProjectPath,
  [Parameter(Mandatory = $true)][string]$Out,
  [ValidateRange(1, 120)][int]$TimeoutMinutes = 30,
  [switch]$Crowd
)

$ErrorActionPreference = 'Stop'
$log = $null
try {
  $unity = $env:DTT_UNITY_EXE
  if ([string]::IsNullOrWhiteSpace($unity)) { $unity = 'D:/6000.0.85f1/Editor/Unity.exe' }
  if (-not (Test-Path -LiteralPath $unity -PathType Leaf)) { throw "Không thấy Unity ($unity)." }
  $project = (Resolve-Path -LiteralPath $ProjectPath).Path
  if (-not (Test-Path -LiteralPath (Join-Path $project 'Assets') -PathType Container) -or
      -not (Test-Path -LiteralPath (Join-Path $project 'ProjectSettings') -PathType Container)) {
    throw "Không phải project Unity ($project)."
  }

  $lock = Join-Path $project 'Temp/UnityLockfile'
  if (Test-Path -LiteralPath $lock) {
    try {
      $stream = [System.IO.File]::Open($lock, 'Open', 'ReadWrite', 'None')
      $stream.Dispose()
    } catch {
      throw "Project đang mở trong Unity Editor ($lock)."
    }
  }

  $output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
  [System.IO.Directory]::CreateDirectory($output) | Out-Null
  $log = Join-Path $output ('build-perf-{0}.log' -f ([guid]::NewGuid().ToString('N')))
  $argList = @('-batchmode', '-quit', '-buildTarget', 'Win64', '-projectPath', ('"{0}"' -f $project),
    '-executeMethod', 'DaoTriThuc.Sandbox.Perf.Editor.PerfBuild.Build',
    '-perfBuildOut', ('"{0}"' -f (Join-Path $output '.')), '-logFile', ('"{0}"' -f $log))
  if ($Crowd) { $argList += '-perfBuildCrowd' }
  Write-Host "Unity build log $log"
  $proc = Start-Process -FilePath $unity -ArgumentList $argList -PassThru -WindowStyle Hidden
  $null = $proc.Handle
  if (-not $proc.WaitForExit($TimeoutMinutes * 60 * 1000)) {
    $proc.Kill()
    throw "Quá $TimeoutMinutes phút build."
  }
  $unityExit = $proc.ExitCode
  $proc.Dispose()
  if (-not (Test-Path -LiteralPath $log -PathType Leaf)) { throw "Unity thoát mã $unityExit và thiếu log." }
  $logText = Get-Content -LiteralPath $log -Raw -Encoding UTF8
  if ($unityExit -eq 2 -or $logText -match ('No valid Unity Editor license|License is not active|' +
      'No ULF license found|Unity has not been activated|another Unity instance is running with this project open')) {
    throw "Unity thiếu license hoặc môi trường build phù hợp. Xem $log"
  }
  $exeName = if ($Crowd) { 'PerfCrowd.exe' } else { 'PerfIsland.exe' }
  $exe = Join-Path $output $exeName
  if ($unityExit -ne 0 -or $logText -notmatch '(?m)^PERF_BUILD_SUCCEEDED\s*$' -or
      -not (Test-Path -LiteralPath $exe -PathType Leaf)) {
    Write-Host "Build thất bại (Unity $unityExit). Xem $log" -ForegroundColor Red
    exit 1
  }

  Write-Host "Build thành công. $exe"
  exit 0
} catch {
  Write-Host $_.Exception.Message -ForegroundColor Red
  if ($log) { Write-Host "Log $log" }
  exit 2
}
