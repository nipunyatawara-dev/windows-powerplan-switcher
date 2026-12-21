# PowerShell Build Script for Windows PowerPlan Switcher
$ErrorActionPreference = "Stop"

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "  BUILDING POWERPLAN SWITCHER PORTABLE APP" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$output = "PowerPlan Switcher.exe"
$manifest = "app.manifest"
$icon = "app.ico"
$srcDir = "src"

# 1. Verify compiler exists
if (-not (Test-Path $csc)) {
    Write-Error "C# Compiler (csc.exe) not found at: $csc. Please ensure .NET Framework 4.x is installed."
    exit 1
}

# 2. Verify source directory & gather all C# files
if (-not (Test-Path $srcDir)) {
    Write-Error "Source directory '$srcDir' not found!"
    exit 1
}

$sourceFiles = Get-ChildItem -Path $srcDir -Filter "*.cs" -Recurse | Sort-Object FullName | ForEach-Object { $_.FullName }
if (-not $sourceFiles -or $sourceFiles.Count -eq 0) {
    Write-Error "No .cs source files found under '$srcDir'!"
    exit 1
}

# 3. Validate AssemblyVersion matches app.manifest version
$assemblyInfoPath = Join-Path $srcDir "AssemblyInfo.cs"
$appVersion = "unknown"
if (Test-Path $assemblyInfoPath) {
    $asmText = Get-Content $assemblyInfoPath -Raw
    if ($asmText -match 'AssemblyVersion\("([^"]+)"\)') {
        $appVersion = $matches[1]
    }
}
if ((Test-Path $manifest) -and ($appVersion -ne "unknown")) {
    [xml]$manifestXml = Get-Content $manifest
    $manifestVer = $manifestXml.assembly.assemblyIdentity.version
    if ($manifestVer -and $manifestVer -ne $appVersion) {
        Write-Warning "Version drift detected: AssemblyInfo.cs is '$appVersion' but app.manifest is '$manifestVer'."
    }
}

# 4. Optional Icon Generator step (never deletes source files)
Write-Host "Step 1: Checking application icon..." -ForegroundColor Yellow
if ((Test-Path "IconGenerator.cs") -and (-not (Test-Path $icon))) {
    & $csc /nologo /target:exe /out:IconGenerator.exe /r:System.Drawing.dll /r:System.dll IconGenerator.cs
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path "IconGenerator.exe")) {
        Write-Error "Failed to compile IconGenerator.exe (exit code: $LASTEXITCODE)."
        exit 1
    }

    & .\IconGenerator.exe
    $genExit = $LASTEXITCODE
    Remove-Item "IconGenerator.exe" -Force -ErrorAction SilentlyContinue

    if ($genExit -ne 0 -or -not (Test-Path $icon)) {
        Write-Error "Failed to generate $icon (exit code: $genExit)."
        exit 1
    }

    Write-Host "-> Generated $icon successfully!" -ForegroundColor Green
} elseif (Test-Path $icon) {
    Write-Host "-> Using existing $icon." -ForegroundColor Gray
} else {
    Write-Warning "-> $icon not found; executable will use default Windows icon."
}

# 5. Compile the main application
Write-Host "`nStep 2: Compiling PowerPlan Switcher v$appVersion ($($sourceFiles.Count) source files)..." -ForegroundColor Yellow

# Remove stale binary so a failed compile can never masquerade as success
if (Test-Path $output) {
    Remove-Item $output -Force
}

$cscArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/debug-",
    "/warn:4",
    "/out:$output",
    "/r:System.Windows.Forms.dll",
    "/r:System.Drawing.dll",
    "/r:System.dll",
    "/r:System.Core.dll"
)

if (Test-Path $manifest) {
    Write-Host "-> Embedding DPI-aware $manifest..." -ForegroundColor Gray
    $cscArgs += "/win32manifest:$manifest"
}

if (Test-Path $icon) {
    Write-Host "-> Embedding application icon ($icon)..." -ForegroundColor Gray
    $cscArgs += "/win32icon:$icon"
}

# Embed custom transparent PNG plan icons as assembly manifest resources
Write-Host "-> Embedding plan PNG icons as manifest resources..." -ForegroundColor Gray
$planIcons = @(
    "power-saver.png",
    "balanced.png",
    "high-performance.png",
    "ultimate-performance.png"
)
foreach ($png in $planIcons) {
    $pngPath = Join-Path "icons" $png
    if (-not (Test-Path $pngPath)) {
        Write-Error "Required icon resource missing: $pngPath"
        exit 1
    }
    $cscArgs += "/resource:$pngPath,PowerPlanSwitcher.icons.$png"
}

$cscArgs += $sourceFiles

Write-Host "-> Compiling..." -ForegroundColor Gray
& $csc $cscArgs
$compileExit = $LASTEXITCODE

if ($compileExit -ne 0) {
    Write-Error "Compilation failed with exit code $compileExit!"
    exit $compileExit
}

if (-not (Test-Path $output)) {
    Write-Error "Compilation finished but '$output' was not created!"
    exit 1
}

$size = [math]::round((Get-Item $output).Length / 1KB, 1)

Write-Host "`n==========================================" -ForegroundColor Green
Write-Host "  SUCCESS! Portable App Compiled." -ForegroundColor Green
Write-Host "  Version     : $appVersion" -ForegroundColor Green
Write-Host "  Binary Name : $output" -ForegroundColor Green
Write-Host "  Binary Size : $size KB" -ForegroundColor Green
Write-Host "  Location    : $(Resolve-Path $output)" -ForegroundColor Green
Write-Host "==========================================" -ForegroundColor Green
