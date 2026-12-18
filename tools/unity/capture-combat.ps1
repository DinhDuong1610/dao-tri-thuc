param(
    [string]$ProjectPath = "$PSScriptRoot/../../unity",
    [string]$Unity = 'D:/6000.0.85f1/Editor/Unity.exe',
    [string]$Out = "$PSScriptRoot/../../docs/ai/reports/T-407a",
    [switch]$SkipBuild,
    [switch]$MeasureOnly
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
$folder = (New-Item -ItemType Directory -Force -Path $Out).FullName
$player = (New-Item -ItemType Directory -Force -Path (Join-Path $project 'Builds/Combat')).FullName
$exe = Join-Path $player 'CombatPlayground.exe'

function Invoke-CombatProcess([string]$Program, [string[]]$Arguments, [string]$Log) {
    $Arguments += @('-logFile', $Log)
    $quoted = $Arguments | ForEach-Object { '"' + $_ + '"' }
    $process = Start-Process -FilePath $Program -ArgumentList $quoted -PassThru -WindowStyle Hidden
    if (-not $process.WaitForExit(900000)) {
        $process.Kill()
        throw "Timeout. See $Log"
    }
    if ($process.ExitCode -ne 0) { throw "Exit $($process.ExitCode). See $Log" }
}

function ConvertTo-CombatPng([string]$RawPath, [datetime]$Started) {
    $raw = Get-Item -LiteralPath $RawPath
    if ($raw.LastWriteTimeUtc -lt $Started -or $raw.Length -ne 1920*1080*3) {
        throw "Missing or incomplete frame: $RawPath"
    }
    $pixels = [IO.File]::ReadAllBytes($raw.FullName)
    $bitmap = [Windows.Media.Imaging.BitmapSource]::Create(
        1920, 1080, 96, 96, [Windows.Media.PixelFormats]::Rgb24, $null, $pixels, 1920*3)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create([IO.Path]::ChangeExtension($raw.FullName, '.png'))
    try { $encoder.Save($stream) }
    finally { $stream.Dispose() }
    Remove-Item -LiteralPath $raw.FullName
}

if (-not $SkipBuild) {
    Invoke-CombatProcess $Unity @('-batchmode','-quit','-projectPath',$project,
        '-executeMethod','DaoTriThuc.EditorTools.Combat.CombatBuilder.BuildPlayer',
        '-combatExe',$exe) (Join-Path $player 'build.log')
}
$flags = @('-batchmode','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080',
    '-force-d3d11','-combatOutput',$folder)
if (-not $MeasureOnly) {
    Add-Type -AssemblyName PresentationCore
    $start = [DateTime]::UtcNow
    Invoke-CombatProcess $exe $flags (Join-Path $folder 'capture.log')
    foreach ($wave in 1..3) {
        ConvertTo-CombatPng (Join-Path $folder "wave-$wave.rgb") $start
        $png = Get-Item -LiteralPath (Join-Path $folder "wave-$wave.png")
        if ($png.LastWriteTimeUtc -lt $start -or $png.Length -lt 1024) { throw "Missing frame $wave" }
        $bytes = [IO.File]::ReadAllBytes($png.FullName)
        if (($bytes[16..23] -join ',') -ne '0,0,7,128,0,0,4,56') { throw "Invalid resolution $wave" }
    }
    $lines = @(Get-Content -LiteralPath (Join-Path $folder 'hashes.txt') -Tail 3)
    if ($lines.Count -ne 3 -or ($lines -notmatch 'match=True')) { throw 'Replay failed' }
    $lines
}
$measureStart = [DateTime]::UtcNow
Invoke-CombatProcess $exe ($flags + '-combatMeasure') (Join-Path $folder 'measure.log')
$metrics = Get-Item -LiteralPath (Join-Path $folder 'fps.txt')
if ($metrics.LastWriteTimeUtc -lt $measureStart) { throw 'Missing current FPS sample' }
$fps = Get-Content -LiteralPath $metrics.FullName -Tail 1
if ($fps -notmatch 'match=True fps=') { throw 'Measurement failed' }
$fps
