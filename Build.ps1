param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src/HunkLoadoutDetails.csproj'
& dotnet restore $project --locked-mode
if ($LASTEXITCODE -ne 0) { throw 'Dependency restore failed.' }
& dotnet build $project -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
$output = [IO.Path]::GetFullPath($OutputDirectory)
[IO.Directory]::CreateDirectory($output) | Out-Null
$stage = Join-Path $PSScriptRoot ('work/package-' + [Guid]::NewGuid().ToString('N'))
$pluginDir = Join-Path $stage 'plugins/HunkLoadoutDetails'
[IO.Directory]::CreateDirectory($pluginDir) | Out-Null
$files = 'manifest.json','README.md','CHANGELOG.md','LICENSE','icon.png'
foreach ($name in $files) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $stage }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'src/bin/Release/netstandard2.1/HunkLoadoutDetails.dll') -Destination $pluginDir
$manifest = Get-Content -LiteralPath (Join-Path $stage 'manifest.json') -Raw | ConvertFrom-Json
if ($manifest.name -notmatch '^[a-zA-Z0-9_]{1,128}$' -or $manifest.description.Length -gt 250 -or $manifest.version_number -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid manifest.' }
$imageBytes = [IO.File]::ReadAllBytes((Join-Path $stage 'icon.png'))
if ([BitConverter]::ToString($imageBytes[0..7]) -ne '89-50-4E-47-0D-0A-1A-0A' -or
    [BitConverter]::ToString($imageBytes[16..23]) -ne '00-00-01-00-00-00-01-00') { throw 'Icon must be a 256x256 PNG.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = Join-Path $output ('HunkLoadoutDetails-' + $manifest.version_number + '.zip')
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip }
[IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entries = @($archive.Entries | ForEach-Object { $_.FullName.Replace('\','/') })
    foreach ($name in $files) { if ($entries -cnotcontains $name) { throw "Missing root entry: $name" } }
    if (($entries | Where-Object { $_ -like '*.dll' }).Count -ne 1 -or $entries -cnotcontains 'plugins/HunkLoadoutDetails/HunkLoadoutDetails.dll') { throw 'Unexpected DLL payload.' }
} finally { $archive.Dispose() }
Write-Output "Validated Thunderstore structure: $zip"
