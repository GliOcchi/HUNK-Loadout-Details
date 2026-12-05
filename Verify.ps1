param(
    [Parameter(Mandatory=$true)][string]$HunkDll,
    [Parameter(Mandatory=$true)][string]$LookingGlassDll
)
$ErrorActionPreference = 'Stop'
$hunk = (Resolve-Path -LiteralPath $HunkDll).Path
$glass = (Resolve-Path -LiteralPath $LookingGlassDll).Path
if ((Get-FileHash -LiteralPath $hunk -Algorithm SHA256).Hash -ne '09BB1932D6BFD0BAF2D57094DE485D2D1C63C8536D2E8E9F971A8FB120FBE8EA') { throw 'HUNK DLL differs from audited official package.' }
if ((Get-FileHash -LiteralPath $glass -Algorithm SHA256).Hash -ne 'C6E03938F5F5C76E05326477DA5413D77794CF12597F8DF8901F7580108DEB7A') { throw 'LookingGlass DLL differs from audited official package.' }
foreach ($project in 'src/HunkLoadoutDetails.csproj','tests/Verification.csproj') {
    & dotnet restore (Join-Path $PSScriptRoot $project) --locked-mode
    if ($LASTEXITCODE -ne 0) { throw "Restore failed: $project" }
    & dotnet build (Join-Path $PSScriptRoot $project) -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $project" }
}
& dotnet (Join-Path $PSScriptRoot 'tests/bin/Release/net8.0/Verification.dll') $hunk $glass (Join-Path $PSScriptRoot 'src/bin/Release/netstandard2.1/HunkLoadoutDetails.dll')
if ($LASTEXITCODE -ne 0) { throw 'Static verification failed.' }
