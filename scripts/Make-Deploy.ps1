# Build the Grasshopper plug-in (Release) and copy the files it needs into deploy\PachyTusk\.
# Copy those files into the Grasshopper Libraries folder, or add deploy\PachyTusk to Grasshopper's library folders
# (Rhino command GrasshopperDeveloperSettings).
#   powershell -ExecutionPolicy Bypass -File scripts\Make-Deploy.ps1 [-RhinoDir "<Rhino 7 folder>"]

param(
    [string]$RhinoDir = 'C:\Program Files\Rhino 7'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
if (-not (Test-Path (Join-Path $RhinoDir 'System\RhinoCommon.dll'))) {
    throw "Rhino 7 not found in '$RhinoDir'. Pass its folder with -RhinoDir."
}

$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$build = dotnet build src\Grasshopper\PachyTusk.GH.csproj -c Release "-p:RhinoDir=$RhinoDir" 2>&1
if ($LASTEXITCODE -ne 0) {
    $build | Select-String ' error ' | Select-Object -First 20 | ForEach-Object { $_.Line }
    throw 'Build failed'
}

$bin = 'src\Grasshopper\bin\Release\net48'
$dst = 'deploy\PachyTusk'
if (Test-Path $dst) { Remove-Item -Recurse -Force $dst }
New-Item -ItemType Directory -Force $dst | Out-Null
foreach ($f in 'PachyTusk.GH.gha', 'PachyTusk.Engine.dll') {
    Copy-Item (Join-Path $bin $f) $dst
}
Get-ChildItem $dst | Select-Object Name, Length, LastWriteTime | Format-Table -AutoSize
Write-Host "Deploy folder: $((Resolve-Path $dst).Path)"
