[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][ValidateSet('Development','Release')][string]$Config,
  [string]$ProjectPath,
  [Parameter(Mandatory = $true)][string]$Out,
  [ValidateRange(1, 120)][int]$TimeoutMinutes = 30
)

$ErrorActionPreference = 'Stop'
$log = $null
try {
  $unity = $env:DTT_UNITY_EXE
  if ([string]::IsNullOrWhiteSpace($unity)) { $unity = 'D:/6000.0.85f1/Editor/Unity.exe' }
  if (-not (Test-Path -LiteralPath $unity -PathType Leaf)) { throw "Không thấy Unity ($unity)." }
  if (!$ProjectPath) { $ProjectPath = Join-Path $PSScriptRoot '../../unity' }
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
  if (Get-ChildItem -LiteralPath $output -Force | Select-Object -First 1) {
    throw "Chọn thư mục trống để tránh lẫn bản build cũ."
  }
  $commit = git -C $project rev-parse HEAD
  if ($LASTEXITCODE -ne 0 -or $commit -notmatch '^[0-9a-f]{40}$') { throw 'Không đọc được commit.' }
  $Config = if ($Config -eq 'Release') { 'Release' } else { 'Development' }
  $log = Join-Path $output ('build-{0}.log' -f ([guid]::NewGuid().ToString('N')))
  $argList = @('-batchmode', '-quit', '-buildTarget', 'Win64', '-projectPath', ('"{0}"' -f $project),
    '-executeMethod', 'DaoTriThuc.EditorTools.GameBuild.Build',
    '-gameConfig', $Config, '-gameCommit', $commit, '-gameOut', ('"{0}"' -f (Join-Path $output '.')), '-logFile', ('"{0}"' -f $log))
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
  $exe = Join-Path $output 'DaoTriThuc.exe'
  if ($unityExit -ne 0 -or $logText -notmatch '(?m)^GAME_BUILD_SUCCEEDED\s*$' -or
      -not (Test-Path -LiteralPath $exe -PathType Leaf)) {
    Write-Host "Build thất bại (Unity $unityExit). Xem $log" -ForegroundColor Red
    exit 1
  }
  $version = Get-Content -LiteralPath (Join-Path $output 'version.json') -Raw | ConvertFrom-Json
  if ($version.commit -ne $commit -or !$version.version -or !$version.configVersion) { throw 'Sai version.json.' }
  if ($Config -eq 'Release') {
    & "$PSScriptRoot/check-release.ps1" -Out $output
  }
  Write-Host "Build thành công. $exe"
  exit 0
} catch {
  Write-Host $_.Exception.Message -ForegroundColor Red
  if ($log) { Write-Host "Log $log" }
  exit 2
}
