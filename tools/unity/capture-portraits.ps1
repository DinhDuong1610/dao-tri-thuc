[CmdletBinding()]
param(
  [string]$ProjectPath = 'unity',
  [string]$Out = 'TestResults/T-116-portraits',
  [switch]$Verify,
  [ValidateRange(1, 120)]
  [int]$TimeoutMinutes = 30
)

$ErrorActionPreference = 'Stop'
$unity = $env:DTT_UNITY_EXE
if ([string]::IsNullOrWhiteSpace($unity)) { $unity = 'D:/6000.0.85f1/Editor/Unity.exe' }
if (-not (Test-Path -LiteralPath $unity -PathType Leaf)) { throw "Unity executable not found: $unity" }

$project = (Resolve-Path -LiteralPath $ProjectPath).Path
if (-not (Test-Path -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt'))) {
  throw "ProjectPath must point to a Unity project: $project"
}
$outDir = (New-Item -ItemType Directory -Force -Path $Out).FullName

function Invoke-PortraitUnity([string[]]$EditorArguments, [string]$Log) {
  $arguments = @('-batchmode', '-projectPath', "`"$project`"", '-logFile', "`"$Log`"") + $EditorArguments
  $process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -WindowStyle Hidden
  try {
    $null = $process.Handle
    if (-not $process.WaitForExit($TimeoutMinutes * 60 * 1000)) {
      $process.Kill()
      throw "Unity timed out. See $Log"
    }
    if ($process.ExitCode -ne 0) { throw "Unity returned $($process.ExitCode). See $Log" }
  } finally {
    $process.Dispose()
  }
}

function Export-PortraitSheet([System.IO.FileInfo[]]$Images, [string]$Path) {
  $sheet = [Drawing.Bitmap]::new(1140, (60 + 208 * [Math]::Ceiling($Images.Count / 5) + 74 * [Math]::Ceiling($Images.Count / 15)))
  $graphics = [Drawing.Graphics]::FromImage($sheet)
  $font = [Drawing.Font]::new('Segoe UI', 11)
  $light = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#E5E9F2'))
  $dark = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#AFBAD0'))
  $navy = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#13254A'))
  try {
    $graphics.Clear([Drawing.Color]::FromArgb(246, 248, 252))
    $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    for ($index = 0; $index -lt $Images.Count; $index++) {
      $x = 26 + ($index % 5) * 224
      $y = 20 + [Math]::Floor($index / 5) * 208
      for ($row = 0; $row -lt 11; $row++) {
        for ($column = 0; $column -lt 11; $column++) {
          $brush = if (($row + $column) % 2 -eq 0) { $light } else { $dark }
          $graphics.FillRectangle($brush, [int]($x + $column * 16), [int]($y + $row * 16), 16, 16)
        }
      }

      $image = [Drawing.Image]::FromFile($Images[$index].FullName)
      try {
        if ($image.Width -ne 256 -or $image.Height -ne 256) { throw "Unexpected size: $($Images[$index].FullName)" }
        $graphics.DrawImage($image, [int]$x, [int]$y, 176, 176)
        $graphics.DrawString($Images[$index].BaseName, $font, $navy, [single]$x, [single]($y + 178))

        $navyX = 19 + ($index % 15) * 74
        $navyY = [int](38 + 208 * [Math]::Ceiling($Images.Count / 5) + 74 * [Math]::Floor($index / 15))
        $graphics.FillRectangle($navy, $navyX, $navyY, 74, 74)
        $graphics.DrawImage($image, ($navyX + 3), ($navyY + 3), 68, 68)
      } finally {
        $image.Dispose()
      }
    }
    $sheet.Save($Path, [Drawing.Imaging.ImageFormat]::Png)
  } finally {
    $navy.Dispose()
    $dark.Dispose()
    $light.Dispose()
    $font.Dispose()
    $graphics.Dispose()
    $sheet.Dispose()
  }
}

$captureLog = Join-Path $outDir 'capture.log'
if (Test-Path -LiteralPath $captureLog) { Remove-Item -LiteralPath $captureLog }
Invoke-PortraitUnity -Log $captureLog -EditorArguments @(
  '-quit', '-executeMethod', 'DaoTriThuc.EditorTools.Portrait.PortraitCapture.CaptureAll'
)
if (-not (Select-String -LiteralPath $captureLog -SimpleMatch 'Portrait capture complete (38 sprites).' -Quiet)) {
  throw "Unity did not report a complete catalog. See $captureLog"
}

$spriteDir = Join-Path $project 'Assets/_Project/UI/Sprites'
$images = @(
  Get-ChildItem -LiteralPath (Join-Path $spriteDir 'Portraits') -File -Filter 'PT_Robot_*.png' | Sort-Object Name
  Get-ChildItem -LiteralPath (Join-Path $spriteDir 'Portraits') -File -Filter 'PT_Tower_*.png' | Sort-Object Name
  Get-ChildItem -LiteralPath (Join-Path $spriteDir 'Portraits') -File -Filter 'PT_Monster_*.png' | Sort-Object Name
  Get-ChildItem -LiteralPath (Join-Path $spriteDir 'Portraits') -File -Filter 'PT_Building_*.png' | Sort-Object Name
  Get-ChildItem -LiteralPath (Join-Path $spriteDir 'Avatars') -File -Filter 'AV_Robot_*.png' | Sort-Object Name
)
if ($images.Count -ne 38) { throw "Expected 38 portraits, found $($images.Count)." }

Add-Type -AssemblyName System.Drawing
$sheetPath = Join-Path $outDir 'portraits-sheet.png'
Export-PortraitSheet -Images $images -Path $sheetPath
Write-Host "Portrait sheet: $sheetPath"

if ($Verify) {
  $resultsPath = Join-Path $outDir 'EditMode-graphics.xml'
  if (Test-Path -LiteralPath $resultsPath) { Remove-Item -LiteralPath $resultsPath }
  Invoke-PortraitUnity -Log (Join-Path $outDir 'EditMode-graphics.log') -EditorArguments @(
    '-runTests', '-testPlatform', 'EditMode', '-testResults', "`"$resultsPath`""
  )
  [xml]$results = Get-Content -LiteralPath $resultsPath -Raw
  $run = $results.'test-run'
  $idempotence = $results.SelectSingleNode("//test-case[@methodname='CaptureAll_SecondRunPreservesFiles']")
  if ($run.result -ne 'Passed' -or $idempotence.result -ne 'Passed') {
    throw "Graphics EditMode tests did not pass. See $resultsPath"
  }
  Write-Host "Graphics EditMode: $($run.passed) passed, $($run.skipped) skipped. Results: $resultsPath"
}
