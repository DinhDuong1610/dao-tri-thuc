[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$ProjectPath,
  [string]$Out = 'TestResults/T-111-vfx',
  [switch]$BuildOnly
)

$ErrorActionPreference = 'Stop'

function Quote-Argument([string]$Value) {
  if ($Value.Contains('"')) { throw 'A path contains a double quote.' }
  return '"' + ($Value -replace '(\\+)$', '$1$1') + '"'
}

$unity = $env:DTT_UNITY_EXE
if ([string]::IsNullOrWhiteSpace($unity)) { $unity = 'D:/6000.0.85f1/Editor/Unity.exe' }
if (-not (Test-Path -LiteralPath $unity -PathType Leaf)) { throw "Unity was not found at $unity." }
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
if (-not (Test-Path -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -PathType Leaf)) {
  throw "Invalid Unity project at $project."
}
$outDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
[System.IO.Directory]::CreateDirectory($outDir) | Out-Null
$log = Join-Path $outDir ('unity-vfx-' + [Guid]::NewGuid().ToString('N') + '.log')
$method = 'FxPreviewCapture.Run'
$success = 'FX preview capture complete'
if ($BuildOnly) {
  $method = 'FxCatalogBuilder.BuildAll'
  $success = 'FX catalog built with'
}
$argList = @('-batchmode', '-quit', '-projectPath', (Quote-Argument $project),
  '-executeMethod', "DaoTriThuc.EditorTools.Vfx.$method", '-logFile', (Quote-Argument $log),
  '-vfxOut', (Quote-Argument $outDir))
Write-Host "Unity $method. Log $log"
$proc = Start-Process -FilePath $unity -ArgumentList $argList -PassThru -WindowStyle Hidden
try {
  $null = $proc.Handle
  if (-not $proc.WaitForExit(30 * 60 * 1000)) {
    try { $proc.Kill() } catch { }
    throw "Unity timed out. See $log."
  }
  if ($proc.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $log -PathType Leaf) -or
      -not ([string](Get-Content -LiteralPath $log -Raw)).Contains($success)) {
    if (Test-Path -LiteralPath $log -PathType Leaf) { Get-Content -LiteralPath $log -Tail 30 }
    throw "Unity failed with exit code $($proc.ExitCode). See $log."
  }
} finally {
  $proc.Dispose()
}
if ($BuildOnly) { return }

Add-Type -AssemblyName System.Drawing
$frames = @(Import-Csv -LiteralPath (Join-Path $outDir 'frames.tsv') -Delimiter "`t")
$peaks = @($frames | Where-Object Phase -eq 'Peak')
$laterById = @{}
foreach ($frame in $frames | Where-Object Phase -eq 'Later') {
  $laterById.Add($frame.Id, $frame)
}
if ($frames.Count -ne 24 -or $peaks.Count -ne 12 -or $laterById.Count -ne 12) {
  throw "Expected 12 pairs of VFX frames, got $($frames.Count) frames."
}
$columns = 4
$size = 512
$labelHeight = 44
$rows = 2 * [int][Math]::Ceiling($peaks.Count / $columns)
$sheet = [System.Drawing.Bitmap]::new(($columns * $size), ($rows * ($size + $labelHeight)))
try {
  $graphics = [System.Drawing.Graphics]::FromImage($sheet)
  try {
    $graphics.Clear([System.Drawing.Color]::FromArgb(18, 26, 38))
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $font = [System.Drawing.Font]::new('Segoe UI', 17, [System.Drawing.FontStyle]::Bold)
    try {
      for ($i = 0; $i -lt $peaks.Count; $i++) {
        $peak = $peaks[$i]
        $later = $laterById[$peak.Id]
        if ($null -eq $later) { throw "Missing later frame for $($peak.Id)." }
        $x = ($i % $columns) * $size
        $row = 2 * [int][Math]::Floor($i / $columns)
        foreach ($frame in $peak, $later) {
          $y = $row * ($size + $labelHeight)
          $suffix = if ($frame.Phase -eq 'Later') { '-later' } else { '' }
          $image = [System.Drawing.Image]::FromFile((Join-Path $outDir ($frame.Id + $suffix + '.png')))
          try {
            if ($image.Width -ne $size -or $image.Height -ne $size) { throw "Invalid image size for $($frame.Id)." }
            $graphics.DrawImageUnscaled($image, $x, $y)
          } finally {
            $image.Dispose()
          }
          $phaseLabel = if ($frame.Phase -eq 'Later') { ' (+0.30 s)' } else { '' }
          $graphics.DrawString("$($frame.Id)  $($frame.Seconds) s$phaseLabel", $font,
            [System.Drawing.Brushes]::White, [single]($x + 12), [single]($y + $size + 7))
          $row++
        }
      }
    } finally {
      $font.Dispose()
    }
  } finally {
    $graphics.Dispose()
  }
  $sheet.Save((Join-Path $outDir 'vfx-sheet.png'), [System.Drawing.Imaging.ImageFormat]::Png)
} finally {
  $sheet.Dispose()
}
Write-Host "VFX contact sheet and frame times saved in $outDir."
