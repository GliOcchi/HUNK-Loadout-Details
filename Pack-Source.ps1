param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference = 'Stop'
$output = [IO.Path]::GetFullPath($OutputDirectory)
[IO.Directory]::CreateDirectory($output) | Out-Null
$stage = Join-Path $PSScriptRoot ('work/source-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($stage) | Out-Null
$relativeFiles = @('README.md','CHANGELOG.md','LICENSE','manifest.json','icon.png','NuGet.Config','.gitignore','Build.ps1','Verify.ps1','Pack-Source.ps1')
foreach ($folder in 'src','tests','docs','tools') {
    $relativeFiles += Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot $folder) -File | ForEach-Object { $folder + '/' + $_.Name }
}
foreach ($file in $relativeFiles) {
    $target = Join-Path $stage $file
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $target
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = Join-Path $output 'HunkLoadoutDetails-0.1.0-sources.zip'
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip }
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$zip)
Write-Output "Source archive: $zip"
