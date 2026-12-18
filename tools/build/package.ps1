[CmdletBinding()]
param(
  [Parameter(Mandatory)][string]$Build,
  [Parameter(Mandatory)][string]$Out
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$source = (Get-Item -LiteralPath $Build).FullName
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
$metadata = Get-Content -LiteralPath (Join-Path $source 'version.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($metadata.version -cnotmatch '\A[0-9]+\.[0-9]+\.[0-9]+\z' -or
    !$metadata.configVersion -or $metadata.commit -notmatch '^[a-f0-9]{40}$') {
  throw 'Invalid Release version.json.'
}
& "$PSScriptRoot/check-release.ps1" -Out $source

function Find-InnoCompiler {
  $command = Get-Command ISCC.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($command) { return $command.Source }
  foreach ($root in "${env:ProgramFiles(x86)}", $env:ProgramFiles, "$env:LOCALAPPDATA/Programs") {
    if (!$root) { continue }
    $compiler = Get-ChildItem -Path "$root/Inno Setup */ISCC.exe" -File -ErrorAction SilentlyContinue |
      Sort-Object FullName -Descending | Select-Object -First 1
    if ($compiler) { return $compiler.FullName }
  }
}

function Write-Checksum([string]$Path) {
  $hash = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
  [IO.File]::WriteAllText("$Path.sha256", "$hash  $([IO.Path]::GetFileName($Path))`n", [Text.Encoding]::ASCII)
  Write-Host "$Path  SHA256 $hash"
}

function Copy-RuntimeTree([string]$From, [string]$To) {
  if ((Get-Item -LiteralPath $From -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
    throw "Linked directory in player: $From"
  }
  [void][IO.Directory]::CreateDirectory($To)
  foreach ($item in Get-ChildItem -LiteralPath $From -Force) {
    if ($item.Name -match '^(\.env($|\.)|supabase(\..*)?\.json$)|\.(log|pdb)$') { continue }
    $target = Join-Path $To $item.Name
    if ($item.PSIsContainer) {
      Copy-RuntimeTree $item.FullName $target
    } elseif ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
      throw "Linked file in player: $($item.FullName)"
    } else {
      [IO.File]::Copy($item.FullName, $target)
    }
  }
}

$name = "DaoTriThuc-$($metadata.version)-win64"
$zip = Join-Path $output "$name.zip"
$setup = Join-Path $output "$name-setup.exe"
$compiler = Find-InnoCompiler
foreach ($path in $zip, "$zip.sha256", $setup, "$setup.sha256") {
  if (Test-Path -LiteralPath $path) { throw "Output already exists: $path" }
}
$trees = 'DaoTriThuc_Data', 'MonoBleedingEdge'
if (Test-Path -LiteralPath (Join-Path $source 'D3D12') -PathType Container) { $trees += 'D3D12' }
foreach ($tree in $trees) {
  $dir = Join-Path $source $tree
  if (($output + '\').StartsWith(($dir + '\'), [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Use an output folder outside the player data.'
  }
}
[void][IO.Directory]::CreateDirectory($output)
$stage = Join-Path $output ('.package-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stage)
try {
  # Only ship Windows Mono runtime files. Leave build logs and local settings behind.
  foreach ($file in 'DaoTriThuc.exe', 'UnityPlayer.dll', 'UnityCrashHandler64.exe', 'version.json') {
    [IO.File]::Copy((Join-Path $source $file), (Join-Path $stage $file))
  }
  foreach ($tree in $trees) {
    Copy-RuntimeTree (Join-Path $source $tree) (Join-Path $stage $tree)
  }
  foreach ($file in 'DaoTriThuc_Data/boot.config', 'DaoTriThuc_Data/globalgamemanagers',
      'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $stage $file) -PathType Leaf)) {
      throw ('Incomplete player: ' + $file)
    }
  }
  Copy-Item -LiteralPath "$PSScriptRoot/installer/HUONG-DAN.txt" -Destination $stage
  [IO.File]::WriteAllText((Join-Path $stage 'supabase.example.json'),
    '{"url":"https://project.example.invalid","anonKey":"replace-with-public-anon-key"}')
  [IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)
  Write-Checksum $zip
  if ($compiler) {
    & $compiler "/DPlayerDir=$stage" "/DClientVersion=$($metadata.version)" "/O$output" "/F$name-setup" "$PSScriptRoot/installer/DaoTriThuc.iss"
    if ($LASTEXITCODE -ne 0) { throw "ISCC failed ($LASTEXITCODE)." }
    Write-Checksum $setup
  } else {
    Write-Host 'ISCC.exe not found. Skipping optional Inno Setup installer.'
  }
} finally {
  Remove-Item -LiteralPath $stage -Recurse -Force
}
