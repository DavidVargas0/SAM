<#
.SYNOPSIS
    Builds SAM.sln, packs SAM.Rhino.nuspec and adds the package to the local NuGet feed.

.DESCRIPTION
    1. Builds SAM.sln (Release by default) with the newest Visual Studio MSBuild. Output goes to .\build\.
    2. Checks that every file listed in SAM.Rhino.nuspec exists.
    3. Packs SAM.Rhino.<version>.nupkg into .\nupkg\.
    4. Runs "nuget add", which writes the hierarchical layout (.nupkg, .nupkg.sha512, .nuspec)
       that Visual Studio expects in a local folder feed.

    If -Version is not given, the script uses the <version> in SAM.Rhino.nuspec when it is newer than
    everything in the feed; otherwise it bumps the patch number of the highest version in the feed
    (3.0.0 -> 3.0.1). A new version every time avoids the NuGet global cache
    (%USERPROFILE%\.nuget\packages) serving an old copy of the same version.

    files\resources is packed as contentFiles, so projects referencing the package get
    <output>\resources\... next to the SAM DLLs, which is where SAM.Core looks for them.

.EXAMPLE
    .\Pack-SamRhino.ps1
    Build, pack the next patch version and add it to C:\DLR_Libraries\local-nugets.

.EXAMPLE
    .\Pack-SamRhino.ps1 -Version 2.1.0 -NoAdd
    Build and pack 2.1.0 into .\nupkg without touching the feed.
#>
[CmdletBinding()]
param(
    [string]$Version,
    [string]$Configuration = 'Release',
    [string]$Feed = 'C:\DLR_Libraries\local-nugets',
    [string]$NuGetExe = 'C:\Program Files (x86)\NuGet\nuget.exe',
    [switch]$NoBuild,
    [switch]$NoAdd
)

$ErrorActionPreference = 'Stop'

$repoRoot  = $PSScriptRoot
$solution  = Join-Path $repoRoot 'SAM.sln'
$nuspec    = Join-Path $repoRoot 'SAM.Rhino.nuspec'
$outputDir = Join-Path $repoRoot 'nupkg'
$packageId = 'SAM.Rhino'

function Write-Step([string]$message) {
    Write-Host ''
    Write-Host "==> $message" -ForegroundColor Cyan
}

# --- Tools -------------------------------------------------------------------

if (-not (Test-Path $NuGetExe)) {
    $command = Get-Command nuget.exe -ErrorAction SilentlyContinue
    if (-not $command) { throw "nuget.exe not found at '$NuGetExe' or on PATH." }
    $NuGetExe = $command.Source
}

# --- Version -----------------------------------------------------------------

$feedPackageDir = Join-Path $Feed $packageId.ToLowerInvariant()

if (-not $Version) {
    # 1. The version written in SAM.Rhino.nuspec, if it is a plain number newer than anything in the feed.
    # 2. Otherwise the highest version in the feed with the patch number bumped.
    $latest = $null
    if (Test-Path $feedPackageDir) {
        $latest = Get-ChildItem $feedPackageDir -Directory |
            ForEach-Object { $parsed = $null; if ([version]::TryParse($_.Name, [ref]$parsed)) { $parsed } } |
            Sort-Object -Descending |
            Select-Object -First 1
    }

    [xml]$nuspecForVersion = Get-Content $nuspec -Raw
    $nuspecVersion = $null
    [void][version]::TryParse([string]$nuspecForVersion.package.metadata.version, [ref]$nuspecVersion)

    if ($nuspecVersion -and (-not $latest -or $nuspecVersion -gt $latest)) {
        $Version = [string]$nuspecForVersion.package.metadata.version
    }
    elseif ($latest) {
        $Version = '{0}.{1}.{2}' -f $latest.Major, $latest.Minor, ([Math]::Max($latest.Build, 0) + 1)
    }
    else {
        $Version = '1.0.0'
    }
}

if (Test-Path (Join-Path $feedPackageDir $Version.ToLowerInvariant())) {
    throw "$packageId $Version is already in $Feed. Pass a higher -Version."
}

Write-Host "$packageId version: $Version"

# --- Build -------------------------------------------------------------------

if (-not $NoBuild) {
    Write-Step "Building SAM.sln ($Configuration)"

    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (-not (Test-Path $vswhere)) { throw "vswhere.exe not found at '$vswhere'. Is Visual Studio installed?" }

    $msbuild = & $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild `
        -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
    if (-not $msbuild) { throw 'MSBuild.exe not found.' }

    & $msbuild $solution -restore -m -nologo -verbosity:minimal "-p:Configuration=$Configuration"
    if ($LASTEXITCODE -ne 0) { throw "Build failed (exit code $LASTEXITCODE). Nothing was packed." }
}

# --- Check package contents --------------------------------------------------

Write-Step 'Checking files listed in SAM.Rhino.nuspec'

[xml]$nuspecXml = Get-Content $nuspec -Raw
$missing = @()
foreach ($file in $nuspecXml.package.files.file) {
    $path = Join-Path $repoRoot $file.src

    if ($file.src -match '\*') {
        # Wildcard entry such as files\resources\**\* : count the files under its base folder.
        $baseDir = Join-Path $repoRoot ($file.src -replace '\\?\*.*$', '')
        $count = 0
        if (Test-Path $baseDir) { $count = @(Get-ChildItem $baseDir -Recurse -File).Count }
        if ($count -eq 0) { $missing += $file.src; continue }
        Write-Host ('  {0,-16}  {1}  ->  {2}' -f "$count files", $file.src, $file.target)
        continue
    }

    if (Test-Path $path) {
        $item = Get-Item $path
        Write-Host ('  {0:yyyy-MM-dd HH:mm}  {1}' -f $item.LastWriteTime, $file.src)
    }
    else {
        $missing += $file.src
    }
}

if ($missing.Count -gt 0) {
    throw "Missing files:`n  $($missing -join "`n  ")"
}

# --- Pack --------------------------------------------------------------------

Write-Step "Packing $packageId $Version"

New-Item -ItemType Directory -Force -Path $outputDir | Out-Null

& $NuGetExe pack $nuspec -Version $Version -Properties "version=$Version" `
    -BasePath $repoRoot -OutputDirectory $outputDir -NoDefaultExcludes -NonInteractive
if ($LASTEXITCODE -ne 0) { throw "nuget pack failed (exit code $LASTEXITCODE)." }

$package = Join-Path $outputDir "$packageId.$Version.nupkg"
if (-not (Test-Path $package)) { throw "Expected package not found: $package" }

# --- Add to feed -------------------------------------------------------------

if ($NoAdd) {
    Write-Step 'Skipping feed (-NoAdd)'
    Write-Host "Package: $package"
    return
}

Write-Step "Adding to $Feed"

& $NuGetExe add $package -Source $Feed -NonInteractive
if ($LASTEXITCODE -ne 0) { throw "nuget add failed (exit code $LASTEXITCODE)." }

Write-Host ''
Write-Host "Done. Added $packageId $Version to $Feed." -ForegroundColor Green
Write-Host "Next: set <PackageReference Include=""$packageId"" Version=""$Version"" /> in DLR_GH_ARC.csproj and rebuild."
