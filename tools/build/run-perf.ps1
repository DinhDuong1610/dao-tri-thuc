<#
.SYNOPSIS
  Đo 5 tổ hợp S-06, xuất JSON, player log và summary.md.
.NOTES
  Mã 0 khi thu đủ dữ liệu, kể cả khi FPS thấp hơn ngưỡng.
  Mã 1 khi có lượt chạy lỗi. Mã 2 khi không thể khởi tạo bộ đo.
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$Exe,
  [Parameter(Mandatory = $true)][string]$Out
)

$ErrorActionPreference = 'Stop'
$invariant = [System.Globalization.CultureInfo]::InvariantCulture
$utf8 = [System.Text.UTF8Encoding]::new($false)

function Format-Number($Value, [string]$Format = '0.00') {
  if ($null -eq $Value) { return '—' }
  return ([double]$Value).ToString($Format, $invariant)
}

function Verdict([bool]$Fails, [bool]$Missing) {
  if ($Fails) { return 'Không đạt' }
  if ($Missing) { return 'Chưa đủ dữ liệu' }
  return 'Đạt'
}

try {
  $exePath = (Resolve-Path -LiteralPath $Exe).Path
  if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) { throw "Không thấy player ($Exe)." }
  $output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
  [System.IO.Directory]::CreateDirectory($output) | Out-Null
  $summary = Join-Path $output 'summary.md'
} catch {
  Write-Host $_.Exception.Message -ForegroundColor Red
  exit 2
}

$runs = @(
  @{ Quality = 'High'; Width = 1920; Height = 1080; Density = 1; Gate = $true },
  @{ Quality = 'High'; Width = 1280; Height = 720; Density = 1; Gate = $false },
  @{ Quality = 'Low'; Width = 1920; Height = 1080; Density = 1; Gate = $false },
  @{ Quality = 'Low'; Width = 1280; Height = 720; Density = 1; Gate = $true },
  @{ Quality = 'High'; Width = 1920; Height = 1080; Density = 2; Gate = $false }
)

$lines = [System.Collections.Generic.List[string]]::new()
$lines.AddRange([string[]]@(
  '# S-06 — Kết quả đo PerfIsland',
  '',
  'Warmup 5 s, đo 30 s. FPS xét theo trung bình, tam giác và batch xét theo đỉnh.',
  '',
  'Ngưỡng High ≥ 45 FPS (mục tiêu ≥ 60), ≤ 500.000 tam giác. Ngưỡng Low ≥ 30 FPS, ≤ 250.000 tam giác. Cả hai ≤ 250 batch.',
  'Hai dòng G1a dùng độ phân giải và mật độ chuẩn. Ba dòng Tham chiếu dùng cùng ngưỡng theo chất lượng.',
  '',
  '| Chất lượng | Độ phân giải | Mật độ | Mốc | FPS TB | FPS 1% thấp | ms TB / P50 / P95 / P99 | Tam giác TB / Max | Batch TB / Max | SetPass TB / Max | Gfx MiB | FPS | Tam giác | Batch | Tổng |',
  '| --- | --- | ---: | --- | ---: | ---: | --- | --- | --- | --- | ---: | --- | --- | --- | --- |'
))
$details = [System.Collections.Generic.List[string]]::new()
$machine = $null
$failed = $false
foreach ($run in $runs) {
  $dimensions = '{0}×{1}' -f $run.Width, $run.Height
  $stem = 'perf-{0}-{1}x{2}-d{3}' -f $run.Quality.ToLowerInvariant(), $run.Width, $run.Height, $run.Density
  $json = Join-Path $output "$stem.json"
  $log = Join-Path $output "$stem.log"
  $gate = if ($run.Gate) { 'G1a' } else { 'Tham chiếu' }
  $row = "| $($run.Quality) | $dimensions | $($run.Density) | $gate |"
  Write-Host "Đang đo $stem"
  try {
    [System.IO.File]::Delete($json)
    [System.IO.File]::Delete($log)
    $argsForPlayer = @('-perfQuality', $run.Quality, '-perfDensity', $run.Density, '-perfSeconds', 30,
      '-perfWarmup', 5, '-perfOut', ('"{0}"' -f $json), '-perfShots', ('"{0}"' -f (Join-Path $output 'shots')), '-screen-width', $run.Width,
      '-screen-height', $run.Height, '-screen-fullscreen', 0, '-logFile', ('"{0}"' -f $log))
    $proc = Start-Process -FilePath $exePath -ArgumentList $argsForPlayer -PassThru
    try {
      $null = $proc.Handle
      if (-not $proc.WaitForExit(180000)) {
        $proc.Kill()
        throw 'Quá 180 giây.'
      }
      if ($proc.ExitCode -ne 0) { throw "Player thoát mã $($proc.ExitCode)." }
    } finally {
      $proc.Dispose()
    }
    $data = Get-Content -LiteralPath $json -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($data.quality -cne $run.Quality -or $data.density -ne $run.Density -or
        $data.resolution.width -ne $run.Width -or $data.resolution.height -ne $run.Height -or
        $data.frames -le 0 -or $data.seconds -lt 30 -or $data.fpsAvg -le 0) {
      throw "JSON sai tổ hợp, độ phân giải hoặc thời lượng đo ($json)."
    }
    if ($null -eq $machine) {
      $machine = '- Máy đo **{0}** · {1} · RAM {2} MiB' -f $data.gpu, $data.cpu, $data.ram
    }
    $fpsMin = if ($run.Quality -eq 'High') { 45 } else { 30 }
    $triMax = if ($run.Quality -eq 'High') { 500000 } else { 250000 }
    $fpsBad = $data.fpsAvg -lt $fpsMin
    $triBad = $null -ne $data.trisMax -and $data.trisMax -gt $triMax
    $batchBad = $null -ne $data.batchesMax -and $data.batchesMax -gt 250
    $fpsStatus = Verdict $fpsBad $false
    if ($run.Quality -eq 'High' -and $data.fpsAvg -ge 60) { $fpsStatus = 'Đạt mục tiêu' }
    $triStatus = Verdict $triBad ($null -eq $data.trisMax)
    $batchStatus = Verdict $batchBad ($null -eq $data.batchesMax)
    $overall = Verdict ($fpsBad -or $triBad -or $batchBad) ($null -eq $data.trisMax -or $null -eq $data.batchesMax)
    $times = @($data.frameMsAvg, $data.frameMsP50, $data.frameMsP95, $data.frameMsP99) |
      ForEach-Object { Format-Number $_ }
    $triangles = "$(Format-Number $data.trisAvg '0') / $(Format-Number $data.trisMax '0')"
    $batches = "$(Format-Number $data.batchesAvg '0') / $(Format-Number $data.batchesMax '0')"
    $setPass = "$(Format-Number $data.setPassAvg '0') / $(Format-Number $data.setPassMax '0')"
    $lines.Add("$row $(Format-Number $data.fpsAvg) | $(Format-Number $data.fps1Low) | $($times -join ' / ') | " +
      "$triangles | $batches | $setPass | $(Format-Number $data.gfxMemMB) | $fpsStatus | $triStatus | $batchStatus | $overall |")
    foreach ($counter in $data.unavailableCounters.PSObject.Properties) {
      $details.Add(('- [{0}.json]({0}.json) · {1} · {2}' -f $stem, $counter.Name, $counter.Value))
    }
  } catch {
    $failed = $true
    $lines.Add("$row — | — | — | — | — | — | — | — | — | — | Lỗi lượt đo |")
    $details.Add(('- [{0}.log]({0}.log) · {1}' -f $stem, $_.Exception.Message))
    Write-Host $_.Exception.Message -ForegroundColor Red
  }
}

if ($machine) { $details.Insert(0, $machine) }
if ($details.Count -gt 0) {
  $lines.Add('')
  $lines.AddRange($details)
}
try {
  [System.IO.File]::WriteAllLines($summary, $lines, $utf8)
} catch {
  Write-Host $_.Exception.Message -ForegroundColor Red
  exit 2
}
Write-Host "Bảng kết quả $summary"
if ($failed) { exit 1 }
exit 0
