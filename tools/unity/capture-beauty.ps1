<#
.SYNOPSIS
  Build and capture the G1 Beauty scene, v2 battle or island-v2 in graphics batchmode.
.NOTES
  Requires Unity, a graphics device, and Python with Pillow. Set DTT_UNITY_EXE to override Unity.exe.
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$ProjectPath,
  [Parameter(Mandatory = $true)][string]$Out,
  [ValidateSet('g1', 'v2', 'island-v2')][string]$Variant = 'g1'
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
if ($Variant -eq 'g1') {
  foreach ($key in @('KEY-ISLAND', 'KEY-BATTLE')) {
    if (-not (Test-Path -LiteralPath (Join-Path $concepts "$key.webp") -PathType Leaf)) {
      throw "Missing reference $key.webp in $concepts"
    }
  }
}
& python -c 'from PIL import Image, ImageOps'
if ($LASTEXITCODE -ne 0) { throw 'Python with Pillow is required to verify the PNGs.' }

$outDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
[System.IO.Directory]::CreateDirectory($outDir) | Out-Null
$log = Join-Path $outDir ('capture-beauty-' + [Guid]::NewGuid().ToString('N') + '.log')
$arguments = @('-batchmode', '-quit', '-projectPath', (Quote-Argument $project),
  '-executeMethod', 'DaoTriThuc.EditorTools.Beauty.BeautyCapture.Run',
  '-beautyVariant', $Variant, '-beautyOut', (Quote-Argument $outDir), '-logFile', (Quote-Argument $log))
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

$verifyImages = @'
import sys
from pathlib import Path
from PIL import Image, ImageOps

output, concepts = map(Path, sys.argv[1:3])
variant = sys.argv[3].lower()
panel = (1920, 1080)
shots = {
    "v2": (("v2", None), ("v2-overview", None)),
    "g1": (("island", "KEY-ISLAND"), ("battle", "KEY-BATTLE")),
    "island-v2": (("island-v2", None), ("island-v2-close", None)),
}[variant]
for shot, key in shots:
    for quality, size in (("low", (1280, 720)), ("high", panel)):
        with Image.open(output / f"{shot}-{quality}-{size[0]}x{size[1]}.png") as image:
            if image.size != size:
                raise ValueError(f"Unexpected {quality} resolution for {shot}: {image.size}")
            image.verify()
    if key is not None:
        with Image.open(concepts / f"{key}.webp") as concept, Image.open(output / f"{shot}-high-1920x1080.png") as capture:
            montage = Image.new("RGB", (panel[0] * 2, panel[1]), (24, 24, 24))
            left = ImageOps.pad(concept.convert("RGB"), panel, Image.Resampling.LANCZOS, color=(24, 24, 24))
            montage.paste(left, (0, 0))
            montage.paste(capture.convert("RGB"), (panel[0], 0))
            montage.save(output / f"{shot}-concept-vs-unity.png")
'@
# Pass the source on stdin so Windows PowerShell preserves the path arguments.
$verifyImages | & python - $outDir $concepts $Variant
if ($LASTEXITCODE -ne 0) { throw "Could not verify Beauty captures in $outDir" }
Write-Host "Beauty $Variant captures are in $outDir"
