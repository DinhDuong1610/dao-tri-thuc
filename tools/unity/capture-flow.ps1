param(
    [string]$ProjectPath = "$PSScriptRoot/../../unity",
    [string]$Unity = 'D:/6000.0.85f1/Editor/Unity.exe',
    [string]$Out = "$PSScriptRoot/../../docs/ai/reports/T-401",
    [switch]$SkipBuild
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
$folder = (New-Item -ItemType Directory -Force -Path $Out).FullName
$player = (New-Item -ItemType Directory -Force -Path (Join-Path $project 'Builds/Flow')).FullName
$exe = Join-Path $player 'DaoTriThuc.exe'

function Invoke-FlowProcess([string]$Program, [string[]]$Arguments, [string]$Log, [string]$Window = 'Hidden') {
    $Arguments += @('-logFile', $Log)
    $quoted = $Arguments | ForEach-Object { '"' + $_ + '"' }
    $process = Start-Process -FilePath $Program -ArgumentList $quoted -PassThru -WindowStyle $Window
    if (-not $process.WaitForExit(900000)) {
        $process.Kill()
        throw "Timeout. See $Log"
    }
    if ($process.ExitCode -ne 0) { throw "Exit $($process.ExitCode). See $Log" }
}

function ConvertTo-FlowPng([string]$RawPath, [datetime]$Started) {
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
    Invoke-FlowProcess $Unity @('-batchmode','-quit','-projectPath',$project,
        '-executeMethod','DaoTriThuc.EditorTools.Combat.FlowBuilder.BuildPlayer',
        '-flowExe',$exe) (Join-Path $player 'build.log')
}
Add-Type -AssemblyName PresentationCore
$start = [DateTime]::UtcNow
Invoke-FlowProcess $exe @('-screen-fullscreen','0','-screen-width','1920','-screen-height','1080',
    '-force-d3d11','-captureFlow',$folder) (Join-Path $player 'capture.log') 'Normal'
foreach ($screen in 'Login','Region','Island','Missions','Question','Deploy','Battle','Result','Repair') {
    ConvertTo-FlowPng (Join-Path $folder "$screen.rgb") $start
    $png = Get-Item -LiteralPath (Join-Path $folder "$screen.png")
    if ($png.LastWriteTimeUtc -lt $start -or $png.Length -lt 1024) { throw "Missing frame $screen" }
    Write-Output $png.FullName
}
