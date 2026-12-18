param([Parameter(Mandatory = $true)][string]$Out)

$ErrorActionPreference = 'Stop'
$data = Join-Path $Out 'DaoTriThuc_Data'
$managed = Join-Path $data 'Managed'
$assets = Join-Path $data 'StreamingAssets'
foreach ($file in 'config/combat.json','config/island.json') {
    if (!(Test-Path -LiteralPath (Join-Path $assets $file) -PathType Leaf)) { throw "Thiếu $file" }
}
foreach ($file in 'mock','supabase.local.json','supabase.json') {
    if (Test-Path -LiteralPath (Join-Path $assets $file)) { throw "Release chứa $file" }
}
$forbidden = 'Infrastructure\.Mock|Sandbox\.Perf|CaptureShots|CaptureBmp|FullMockBackend|StaticMockBackend|MockBackendBase|FlowDriver|GamePerfProbe|BeginCapture|AbortCapture|CaptureFrame|captureFlow|captureCombat|PlayThrough'
$presentation = $false
foreach ($dll in Get-ChildItem -LiteralPath $managed -Filter 'DaoTriThuc*.dll' -File) {
    $bytes = [IO.File]::ReadAllBytes($dll.FullName)
    # CLR identifiers are UTF-8, user strings are UTF-16LE (possibly unaligned).
    $strings = [Text.Encoding]::ASCII.GetString($bytes).Replace([string][char]0, '')
    if ($dll.Name -match $forbidden -or $strings -cmatch $forbidden) {
        throw "Release chứa mã thử nghiệm trong $($dll.Name) ($($Matches[0]))."
    }
    if ($dll.Name -eq 'DaoTriThuc.Presentation.dll') {
        $presentation = $strings.Contains('SupabaseBackendClient')
    }
}
if (!$presentation) { throw 'Thiếu Presentation hoặc SupabaseBackendClient.' }
Write-Host 'Release verified.'
