param(
    [string]$ProjectPath = "$PSScriptRoot/../../unity",
    [string]$Unity = 'D:/6000.0.85f1/Editor/Unity.exe',
    [string]$Out = "$PSScriptRoot/../../docs/ai/reports/T-433",
    [switch]$RegionOnly,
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
    if (Select-String -LiteralPath $Log -SimpleMatch 'ReadPixels was called to read pixels from system frame buffer' -Quiet) {
        throw "Unity did not render the requested frames. See $Log"
    }
    if ($process.ExitCode -ne 0) { throw "Exit $($process.ExitCode). See $Log" }
}

function ConvertTo-FlowPng([string]$RawPath, [datetime]$Started, [int]$Width, [int]$Height) {
    $raw = Get-Item -LiteralPath $RawPath
    if ($raw.LastWriteTimeUtc -lt $Started -or $raw.Length -ne $Width*$Height*3) {
        throw "Missing or incomplete frame: $RawPath"
    }
    $pixels = [IO.File]::ReadAllBytes($raw.FullName)
    $bitmap = [Windows.Media.Imaging.BitmapSource]::Create(
        $Width, $Height, 96, 96, [Windows.Media.PixelFormats]::Rgb24, $null, $pixels, $Width*3)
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
foreach ($size in '1920x1080','1366x768','1440x900','1280x1024','1280x720') {
    $width, $height = [int[]]($size -split 'x')
    $target = (New-Item -ItemType Directory -Force -Path (Join-Path $folder $size)).FullName
    $start = [DateTime]::UtcNow
    $arguments = @('-screen-fullscreen','0','-screen-width',"$width",'-screen-height',"$height",
        '-force-d3d11','-captureFlow',$target)
    if ($RegionOnly) { $arguments += '-regionOnly' }
    Invoke-FlowProcess $exe $arguments (Join-Path $player "capture-$size.log") 'Normal'
    $screens = @('Login','LoginError','Tutorial1','Tutorial3','Settings','Credits','Visit','RegionLoading','Region','RegionFar','RegionZoom','RegionHover','IslandRotated','IslandZoomClose','BattleOverview','Island','Hover','Selected','DragValid','DragInvalid','PlaceNew','BuildPortraits','MissionsEmpty','Missions','Preview','Reconnect','Question','QuestionShort','QuestionCode','FeedbackCorrect','FeedbackWrong','DeployPads','BoatsArriving','BoatsLanded','BoatsDisembarking','GateEntry','LandingGap','HallSiege','SquadChase','TopDownGrid','BattleHud','BaseHit','WaveBanner','Deploy','Archers','Battle','Battle2','Result','ResultLose','ResultWin','Reward','Repair','Contest','ContestOpen','ContestPreview','ContestOverview','ContestBattle','ContestSiege','ContestClosed','RegionUpgraded','IslandGroupB','BuildGroupB')
    if ($RegionOnly) {
        $screens = @('RegionLoading')
        foreach ($suffix in '', '6', '16') {
            foreach ($name in 'Region','RegionFar','RegionZoom','RegionHover') { $screens += "$name$suffix" }
        }
    }
    foreach ($screen in $screens) {
        ConvertTo-FlowPng (Join-Path $target "$screen.rgb") $start $width $height
        $png = Get-Item -LiteralPath (Join-Path $target "$screen.png")
        if ($png.LastWriteTimeUtc -lt $start -or $png.Length -lt 1024) { throw "Missing frame $screen" }
        Write-Output $png.FullName
    }
}
