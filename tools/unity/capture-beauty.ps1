<#
.SYNOPSIS
  Build Beauty.unity and capture the island and battle cameras in graphics batchmode.
.NOTES
  Requires Unity, a graphics device, and Python with Pillow. Set DTT_UNITY_EXE to override Unity.exe.
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$ProjectPath,
  [Parameter(Mandatory = $true)][string]$Out
)

$ErrorActionPreference = 'Stop'

function Quote-Argument([string]$Value) {
  if ($Value.Contains('"')) { throw 'Paths must not contain double quotes.' }
  return '"' + ($Value -replace '(\\+)$', '$1$1') + '"'
}

$unity = $env:DTT_UNITY_EXE
if ([string]::IsNullOrWhiteSpace($unity)) { $unity = 'D:/6000.0.85f1/Editor/Unity.exe' }
if (-not (Test-Path -LiteralPath $unity -PathType Leaf)) { throw "Unity.exe not found at $unity" }
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
if (-not (Test-Path -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -PathType Leaf) -or
    -not (Test-Path -LiteralPath (Join-Path $project 'Assets/_Project') -PathType Container)) {
  throw "Expected the Dao Tri Thuc Unity project at $project"
}

$concepts = Join-Path (Split-Path $project -Parent) 'docs/art/concepts/3d/KEY'
foreach ($key in @('KEY-ISLAND', 'KEY-BATTLE')) {
  if (-not (Test-Path -LiteralPath (Join-Path $concepts "$key.webp") -PathType Leaf)) {
    throw "Missing reference $key.webp in $concepts"
  }
}
& python -c 'from PIL import Image, ImageOps'
if ($LASTEXITCODE -ne 0) { throw 'Python with Pillow is required to assemble the comparison PNGs.' }

$outDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
[System.IO.Directory]::CreateDirectory($outDir) | Out-Null
$log = Join-Path $outDir ('capture-beauty-' + [Guid]::NewGuid().ToString('N') + '.log')
$arguments = @('-batchmode', '-quit', '-projectPath', (Quote-Argument $project),
  '-executeMethod', 'DaoTriThuc.EditorTools.Beauty.BeautyCapture.Run',
  '-beautyOut', (Quote-Argument $outDir), '-logFile', (Quote-Argument $log))
Write-Host "Unity Beauty capture. Log at $log"
$process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -WindowStyle Hidden
try {
  $null = $process.Handle
  if (-not $process.WaitForExit(30 * 60 * 1000)) {
    $process.Kill()
    throw "Unity timed out. See $log"
  }
  $unityExit = $process.ExitCode
} finally {
  $process.Dispose()
}

if (-not (Test-Path -LiteralPath $log -PathType Leaf)) { throw "Unity exited with code $unityExit without a log at $log" }
if ($unityExit -ne 0 -or -not (Select-String -LiteralPath $log -SimpleMatch 'Beauty capture complete' -Quiet)) {
  Get-Content -LiteralPath $log -Tail 30
  throw "Beauty capture failed with Unity exit code $unityExit. See $log"
}

$montage = @'
import sys
from pathlib import Path
from PIL import Image, ImageOps

output, concepts = map(Path, sys.argv[1:])
panel = (1920, 1080)
for shot, key in (("island", "KEY-ISLAND"), ("battle", "KEY-BATTLE")):
    with Image.open(output / f"{shot}-low-1280x720.png") as low:
        if low.size != (1280, 720):
            raise ValueError(f"Unexpected Low resolution for {shot}: {low.size}")
        low.verify()
    with Image.open(concepts / f"{key}.webp") as concept, Image.open(output / f"{shot}-high-1920x1080.png") as capture:
        if capture.size != panel:
            raise ValueError(f"Unexpected High resolution for {shot}: {capture.size}")
        montage = Image.new("RGB", (panel[0] * 2, panel[1]), (24, 24, 24))
        left = ImageOps.pad(concept.convert("RGB"), panel, Image.Resampling.LANCZOS, color=(24, 24, 24))
        montage.paste(left, (0, 0))
        montage.paste(capture.convert("RGB"), (panel[0], 0))
        montage.save(output / f"{shot}-concept-vs-unity.png")
'@
# Pass the source on stdin so Windows PowerShell preserves the path arguments.
$montage | & python - $outDir $concepts
if ($LASTEXITCODE -ne 0) { throw "Could not assemble Beauty comparisons in $outDir" }
Write-Host "Beauty captures and comparisons are in $outDir"
