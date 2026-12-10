<#
.SYNOPSIS
  Đo PerfIsland theo P-34 rev 3 hoặc chạy lượt chẩn đoán và chụp ảnh.
.NOTES
  Mã 0 khi đủ dữ liệu, 1 khi có lượt lỗi, 2 khi không thể khởi tạo.
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$Exe,
  [Parameter(Mandatory = $true)][string]$Out,
  [ValidateSet('Benchmark', 'Profile', 'Capture')][string]$Mode = 'Benchmark'
)

$ErrorActionPreference = 'Stop'
$invariant = [System.Globalization.CultureInfo]::InvariantCulture
$utf8 = [System.Text.UTF8Encoding]::new($false)

function Format-Number($Value, [string]$Format = '0.00') {
  if ($null -eq $Value) { return '—' }
  return ([double]$Value).ToString($Format, $invariant)
}

function Get-Median($Values) {
  if ($Values.Count -ne 3 -or $Values -contains $null) { return $null }
  $sorted = @($Values | Sort-Object)
  return $sorted[1]
}

function Get-MachineState {
  $scheme = $ac = $clocks = $zones = $null
  try {
    $powercfg = & powercfg.exe /getactivescheme 2>$null
    if ($LASTEXITCODE -eq 0) { $scheme = $powercfg -join ' ' }
  } catch { }
  try {
    Add-Type -AssemblyName System.Windows.Forms
    $ac = [System.Windows.Forms.SystemInformation]::PowerStatus.PowerLineStatus.ToString()
  } catch { }
  try {
    $clocks = @(Get-CimInstance Win32_Processor -OperationTimeoutSec 5 |
      Select-Object DeviceID, CurrentClockSpeed, MaxClockSpeed)
  } catch { }
  try {
    $zones = @(Get-CimInstance -Namespace root/wmi -ClassName MSAcpi_ThermalZoneTemperature -OperationTimeoutSec 5 |
      Select-Object InstanceName, @{ Name = 'Celsius'; Expression = { [math]::Round($_.CurrentTemperature / 10 - 273.15, 1) } })
  } catch { }
  return @{
    time = [DateTimeOffset]::Now.ToString('o')
    powerPlan = $scheme
    powerLine = $ac
    cpuClockMHz = $clocks
    acpiThermalZones = $zones
  }
}

function New-Configuration($Quality, $Width, $Height, $Density, $Camera, $Variant = 'default') {
  return @{ Quality = $Quality; Width = $Width; Height = $Height; Density = $Density; Camera = $Camera; Variant = $Variant }
}

try {
  $exePath = (Resolve-Path -LiteralPath $Exe).Path
  if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) { throw "Không thấy player ($Exe)." }
  $output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
  [System.IO.Directory]::CreateDirectory($output) | Out-Null
} catch {
  Write-Host $_.Exception.Message -ForegroundColor Red
  exit 2
}

$repeats = 1
$seconds = 30
switch ($Mode) {
  'Benchmark' {
    $repeats = 3
    $runs = @(
      (New-Configuration High 1920 1080 1 battle)
      (New-Configuration High 1280 720 1 battle)
      (New-Configuration Low 1920 1080 1 battle)
      (New-Configuration Low 1280 720 1 battle)
      (New-Configuration High 1920 1080 2 overview)
    )
  }
  'Profile' {
    $runs = @(
      (New-Configuration High 1920 1080 1 battle)
      (New-Configuration High 1920 1080 1 battle always-animate)
      (New-Configuration High 1920 1080 1 battle no-shadows)
      (New-Configuration High 1920 1080 1 battle vsync)
      (New-Configuration High 1920 1080 1 overview)
    )
  }
  'Capture' {
    $runs = @(
      (New-Configuration High 1920 1080 1 battle)
      (New-Configuration High 1920 1080 1 overview)
      (New-Configuration Low 1280 720 1 overview)
      (New-Configuration Low 1280 720 1 overview original-low-uv)
      (New-Configuration Low 1280 720 1 overview no-shadows)
      (New-Configuration Low 1280 720 1 overview original-low-uv-no-shadows)
    )
  }
}

$results = @{}
$machine = $null
$failed = $false
$first = $true
for ($round = 1; $round -le $repeats; $round++) {
  foreach ($run in $runs) {
    if (-not $first -and $Mode -ne 'Capture') {
      Write-Host 'Nghỉ 60 giây trước lượt tiếp theo.'
      Start-Sleep -Seconds 60
    }
    $first = $false
    $key = 'perf-{0}-{1}x{2}-d{3}-{4}-{5}' -f $run.Quality.ToLowerInvariant(),
      $run.Width, $run.Height, $run.Density, $run.Camera, $run.Variant
    $stem = "$key-r$round"
    $json = Join-Path $output "$stem.json"
    $log = Join-Path $output "$stem.log"
    $raw = Join-Path $output "$stem.raw"
    $shots = Join-Path $output $stem
    if (-not $results.ContainsKey($key)) { $results[$key] = [System.Collections.Generic.List[object]]::new() }
    Write-Host "Đang chạy $stem"
    $before = Get-MachineState
    try {
      [System.IO.File]::Delete($json)
      [System.IO.File]::Delete($log)
      $playerArgs = @('-perfQuality', $run.Quality, '-perfDensity', $run.Density, '-perfCamera', $run.Camera,
        '-perfVariant', $run.Variant, '-perfSeconds', $seconds, '-perfWarmup', 5, '-perfOut', ('"{0}"' -f $json),
        '-screen-width', $run.Width, '-screen-height', $run.Height, '-screen-fullscreen', 0, '-logFile', ('"{0}"' -f $log))
      if ($Mode -eq 'Profile') {
        [System.IO.File]::Delete($raw)
        $playerArgs += @('-perfProfile', ('"{0}"' -f $raw))
      }
      if ($Mode -eq 'Capture') {
        [System.IO.Directory]::CreateDirectory($shots) | Out-Null
        $shot = Join-Path $shots ('shot-{0}-{1}x{2}-d{3}-1.bmp' -f $run.Quality.ToLowerInvariant(),
          $run.Width, $run.Height, $run.Density)
        [System.IO.File]::Delete($shot)
        $playerArgs += @('-perfShots', ('"{0}"' -f $shots))
      }
      $proc = Start-Process -FilePath $exePath -ArgumentList $playerArgs -PassThru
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
      $after = Get-MachineState
      $data = Get-Content -LiteralPath $json -Raw -Encoding UTF8 | ConvertFrom-Json
      if ($data.quality -cne $run.Quality -or $data.density -ne $run.Density -or
          $data.camera -cne $run.Camera -or $data.variant -cne $run.Variant -or
          $data.resolution.width -ne $run.Width -or $data.resolution.height -ne $run.Height -or
          $data.frames -le 0 -or $data.seconds -lt $seconds -or $data.fpsAvg -le 0 -or $data.fps1Low -le 0) {
        throw "JSON sai tổ hợp, độ phân giải hoặc thời lượng ($json)."
      }
      if ($Mode -eq 'Profile' -and (Get-Item -LiteralPath $raw).Length -le 0) {
        throw "Profiler ghi file rỗng ($raw)."
      }
      if ($Mode -eq 'Capture' -and (Get-Item -LiteralPath $shot).Length -le 54) {
        throw "Ảnh BMP không hợp lệ ($shot)."
      }
      if ($null -eq $machine) {
        $machine = '- Máy đo **{0}** · {1} · RAM {2} MiB' -f $data.gpu, $data.cpu, $data.ram
      }
      $results[$key].Add(@{ Stem = $stem; Data = $data; Error = $null })
    } catch {
      $after = Get-MachineState
      $failed = $true
      $results[$key].Add(@{ Stem = $stem; Data = $null; Error = $_.Exception.Message })
      Write-Host $_.Exception.Message -ForegroundColor Red
    }
    $telemetry = @{ before = $before; after = $after } | ConvertTo-Json -Depth 6
    [System.IO.File]::WriteAllText((Join-Path $output "$stem-machine.json"), $telemetry, $utf8)
  }
}

$lines = [System.Collections.Generic.List[string]]::new()
$lines.Add("# S-06b — $Mode")
$lines.Add('')
if ($machine) { $lines.Add($machine); $lines.Add('') }
if ($Mode -eq 'Benchmark') {
  $lines.Add('Warmup 5 s, đo 30 s/lượt, nghỉ 60 s giữa mọi lượt. FPS và P99 dùng trung vị 3 lượt. Trần tam giác và batch xét theo đỉnh lớn nhất của 3 lượt.')
  $lines.Add('')
  $lines.Add('| Cấu hình | FPS TB | FPS 1% thấp | P99 ms | Tam giác đỉnh | Batch đỉnh | P-34 rev 3 |')
  $lines.Add('| --- | ---: | ---: | ---: | ---: | ---: | --- |')
  foreach ($run in $runs) {
    $key = 'perf-{0}-{1}x{2}-d{3}-{4}-{5}' -f $run.Quality.ToLowerInvariant(),
      $run.Width, $run.Height, $run.Density, $run.Camera, $run.Variant
    $valid = @($results[$key] | Where-Object { $null -ne $_.Data } | ForEach-Object { $_.Data })
    $avg = Get-Median @($valid | ForEach-Object { $_.fpsAvg })
    $low = Get-Median @($valid | ForEach-Object { $_.fps1Low })
    $p99 = Get-Median @($valid | ForEach-Object { $_.frameMsP99 })
    $tris = $batches = $null
    if ($valid.Count -eq 3 -and @($valid | Where-Object { $null -eq $_.trisMax }).Count -eq 0) {
      $tris = ($valid.trisMax | Measure-Object -Maximum).Maximum
    }
    if ($valid.Count -eq 3 -and @($valid | Where-Object { $null -eq $_.batchesMax }).Count -eq 0) {
      $batches = ($valid.batchesMax | Measure-Object -Maximum).Maximum
    }
    $gate = $run.Camera -eq 'battle' -and (($run.Quality -eq 'High' -and $run.Height -eq 1080) -or
      ($run.Quality -eq 'Low' -and $run.Height -eq 720))
    $verdict = 'Tham chiếu'
    if ($gate) {
      $high = $run.Quality -eq 'High'
      $fpsFloor = if ($high) { 60 } else { 30 }
      $triCeiling = if ($high) { 900000 } else { 500000 }
      $batchCeiling = if ($high) { 450 } else { 300 }
      $verdict = if (($null -ne $avg -and ($avg -lt $fpsFloor -or ($high -and $low -lt 45))) -or
        ($null -ne $tris -and $tris -gt $triCeiling) -or ($null -ne $batches -and $batches -gt $batchCeiling)) {
        'Không đạt'
      } elseif ($null -eq $avg -or $null -eq $tris -or $null -eq $batches) {
        'Chưa đủ dữ liệu'
      } else { 'Đạt' }
    }
    $name = "$($run.Quality) $($run.Width)×$($run.Height) ×$($run.Density) $($run.Camera)"
    $lines.Add("| $name | $(Format-Number $avg) | $(Format-Number $low) | $(Format-Number $p99) | " +
      "$(Format-Number $tris '0') | $(Format-Number $batches '0') | $verdict |")
  }
  $lines.Add('')
}
$lines.Add('| Lượt | FPS TB | FPS 1% thấp | P99 ms | Log | Máy trước/sau | Trace / ảnh |')
$lines.Add('| --- | ---: | ---: | ---: | --- | --- | --- |')
foreach ($key in ($results.Keys | Sort-Object)) {
  foreach ($item in $results[$key]) {
    $stem = $item.Stem
    $data = $item.Data
    $artifact = '—'
    if ($data -and $Mode -eq 'Profile') { $artifact = "[raw]($stem.raw)" }
    if ($data -and $Mode -eq 'Capture') { $artifact = "[BMP]($stem/)" }
    $name = if ($data) { "[$stem]($stem.json)" } else { $stem }
    $lines.Add("| $name | $(Format-Number $data.fpsAvg) | $(Format-Number $data.fps1Low) | " +
      "$(Format-Number $data.frameMsP99) | [log]($stem.log) | [máy]($stem-machine.json) | $artifact |")
  }
}
$lines.Add('')
foreach ($items in $results.Values) {
  foreach ($item in $items) {
    if ($item.Error) { $lines.Add("- $($item.Stem) · $($item.Error)") }
  }
}

try {
  $summary = Join-Path $output 'summary.md'
  [System.IO.File]::WriteAllLines($summary, $lines, $utf8)
} catch {
  Write-Host $_.Exception.Message -ForegroundColor Red
  exit 2
}
Write-Host "Bảng kết quả $summary"
if ($failed) { exit 1 }
exit 0
