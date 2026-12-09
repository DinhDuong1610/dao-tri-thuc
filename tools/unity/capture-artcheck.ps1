<#
.SYNOPSIS
  Tạo scene ArtCheck và chụp ảnh FBX bằng Unity batchmode.
.NOTES
  Mã thoát 0 khi thành công, 1 khi dựng scene hoặc chụp thất bại,
  2 khi môi trường không chạy được Unity.
  DTT_UNITY_EXE có thể chỉ định đường dẫn Unity.exe.
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$ProjectPath,
  [string]$ArtFolder = 'Assets/_Project/Art/Models',
  [string]$Out
)

$ErrorActionPreference = 'Stop'

function Stop-Environment([string]$Message) {
  Write-Host $Message -ForegroundColor Red
  exit 2
}

function Quote-Argument([string]$Value) {
  if ($Value.Contains('"')) { Stop-Environment 'Tham số đường dẫn chứa dấu ngoặc kép.' }
  # Windows cần nhân đôi các dấu gạch chéo ngược ngay trước dấu đóng ngoặc.
  return '"' + ($Value -replace '(\\+)$', '$1$1') + '"'
}

function Invoke-ArtCheck([string]$Method, [string]$LogPath, [string[]]$Options, [string]$SuccessMessage) {
  $argList = @('-batchmode', '-quit', '-projectPath', (Quote-Argument $project),
               '-executeMethod', "DaoTriThuc.EditorTools.Art.$Method", '-logFile', (Quote-Argument $LogPath)) + $Options
  Write-Host "Unity $Method. Log ở $LogPath"
  try {
    $proc = Start-Process -FilePath $unity -ArgumentList $argList -PassThru -WindowStyle Hidden
    try {
      $null = $proc.Handle
      if (-not $proc.WaitForExit(30 * 60 * 1000)) {
        try { $proc.Kill() } catch { }
        Stop-Environment "Quá 30 phút. Xem log $LogPath"
      }
      $unityExit = $proc.ExitCode
    } finally {
      $proc.Dispose()
    }
  } catch {
    Stop-Environment "Không chạy được Unity. $_"
  }

  if (-not (Test-Path -LiteralPath $LogPath -PathType Leaf)) {
    Stop-Environment "Unity thoát mã $unityExit và thiếu log $LogPath"
  }
  $log = [string](Get-Content -LiteralPath $LogPath -Raw)
  if ($log -match 'No valid Unity Editor license|License is not active|No ULF license found|Unity has not been activated|another Unity instance is running with this project open|Failed to initialize (graphics|D3D|Direct3D)|ArtCheck requires a graphics device') {
    Stop-Environment "Unity gặp lỗi môi trường. Xem log $LogPath"
  }
  if ($unityExit -ne 0 -or -not $log.Contains($SuccessMessage)) {
    Get-Content -LiteralPath $LogPath -Tail 30
    Write-Host "ArtCheck thất bại ở $Method. Unity thoát mã $unityExit. Xem log $LogPath" -ForegroundColor Red
    exit 1
  }
}

$unity = $env:DTT_UNITY_EXE
if ([string]::IsNullOrWhiteSpace($unity)) { $unity = 'D:/6000.0.85f1/Editor/Unity.exe' }
if (-not (Test-Path -LiteralPath $unity -PathType Leaf)) { Stop-Environment "Không thấy Unity tại $unity" }
if (-not (Test-Path -LiteralPath $ProjectPath -PathType Container)) { Stop-Environment "Project không tồn tại tại $ProjectPath" }
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
if (-not (Test-Path -LiteralPath (Join-Path $project 'Assets') -PathType Container) -or
    -not (Test-Path -LiteralPath (Join-Path $project 'ProjectSettings') -PathType Container)) {
  Stop-Environment "Project Unity thiếu Assets hoặc ProjectSettings tại $project"
}

$lock = Join-Path $project 'Temp/UnityLockfile'
if (Test-Path -LiteralPath $lock) {
  try {
    $stream = [System.IO.File]::Open($lock, 'Open', 'ReadWrite', 'None')
    $stream.Close()
  } catch {
    Stop-Environment "Project đang mở trong Unity Editor. Lockfile ở $lock"
  }
}

try {
  if ([string]::IsNullOrWhiteSpace($Out)) { $Out = Join-Path (Split-Path $project -Parent) 'TestResults/artcheck' }
  $outDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
  [System.IO.Directory]::CreateDirectory($outDir) | Out-Null
} catch {
  Stop-Environment "Không tạo được thư mục kết quả. $_"
}

$runId = [Guid]::NewGuid().ToString('N')
$buildLog = Join-Path $outDir "build-$runId.log"
$captureLog = Join-Path $outDir "capture-$runId.log"
Invoke-ArtCheck -Method 'ArtCheckSceneBuilder.Build' -LogPath $buildLog -Options @('-nographics') -SuccessMessage 'ArtCheck scene ready'
$captureOptions = @('-artFolder', (Quote-Argument $ArtFolder), '-out', (Quote-Argument $outDir))
Invoke-ArtCheck -Method 'ArtCheckCapture.Run' -LogPath $captureLog -Options $captureOptions -SuccessMessage 'ArtCheck capture complete'
if (-not (Test-Path -LiteralPath (Join-Path $outDir 'stats.json') -PathType Leaf)) {
  Write-Host "Thiếu stats.json tại $outDir" -ForegroundColor Red
  exit 1
}
Write-Host "Ảnh và số liệu ArtCheck ở $outDir"
exit 0
