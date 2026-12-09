# Builds Psychology for one RimWorld version for an in-game test, and saves what changed since the last build that was
# in the game, for review after the test. Nothing is analysed here.
#
#   powershell -File Source/build-test.ps1               # RimWorld 1.6
#   powershell -File Source/build-test.ps1 -Version 1.7
#
# Writes Source/TestBuilds/<version>_<yyyy-MM-dd_HHmmss>/ (git-ignored):
#   decompiled.diff  the current DLL vs the one it replaced, both decompiled with ilspycmd (empty if nothing changed)
#   build.log        the build output
#   git.txt          HEAD, git status, and any uncommitted source changes
# The replaced DLL is the baseline (what you last ran), so the diff covers everything new in this test, committed or not.
# Only the version the installed game runs is blocked while RimWorld is open; the other builds normally.
param(
    [string]$Version = '1.6'
)

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path $PSScriptRoot -Parent
$rimWorldRoot = Split-Path (Split-Path $modRoot -Parent) -Parent
$dll = Join-Path $modRoot "$Version\Assemblies\Psychology.dll"

# The build uses the Krafs.Rimworld.Ref package (Directory.Build.props), not the installed game, so any version builds
# whatever the game is on. Decompile against the same package, so a 1.6 DLL isn't read against the 1.7 game binaries.
$refVersion = ([xml](Get-Content (Join-Path $PSScriptRoot 'Directory.Build.props'))).Project.PropertyGroup |
    Where-Object { $_.Condition -match "== '$([regex]::Escape($Version))'" } | ForEach-Object { $_.RimWorldRefVersion } |
    Select-Object -First 1
if (-not $refVersion) {
    Write-Host "No RimWorldRefVersion for $Version in Directory.Build.props." -ForegroundColor Red
    exit 1
}
$nugetRoot = ((dotnet nuget locals global-packages -l) -replace '^global-packages:\s*', '').Trim()
# Filled in by the restore; checked again before decompiling.
$managed = Get-ChildItem (Join-Path $nugetRoot "krafs.rimworld.ref\$($refVersion.ToLower())\ref") -Directory -ErrorAction SilentlyContinue |
    Select-Object -First 1 -ExpandProperty FullName

# The game only locks the DLLs of the version it runs (version.txt). 1.6 runs as RimWorldWin64, 1.7 as RimWorld.
$installed = if ((Get-Content (Join-Path $rimWorldRoot 'version.txt') -TotalCount 1) -match '^(\d+\.\d+)') { $Matches[1] }
if ($Version -eq $installed -and (Get-Process RimWorldWin64, RimWorld -ErrorAction SilentlyContinue)) {
    Write-Host "RimWorld $installed is running and has this version's DLL locked. Close it and run this again." -ForegroundColor Red
    exit 1
}
if (-not (Get-Command ilspycmd -ErrorAction SilentlyContinue)) {
    Write-Host 'ilspycmd not found (dotnet tool install -g ilspycmd).' -ForegroundColor Red
    exit 1
}

$out = Join-Path $PSScriptRoot ("TestBuilds\{0}_{1}" -f $Version, (Get-Date -Format 'yyyy-MM-dd_HHmmss'))
New-Item -ItemType Directory -Force $out | Out-Null
$work = Join-Path $out 'work'
New-Item -ItemType Directory -Force "$work\before", "$work\after" | Out-Null

# Baseline: the DLL that's about to be replaced.
$hasBaseline = Test-Path $dll
if ($hasBaseline) {
    # Same file name as the new DLL, so the decompiled projects line up in the diff.
    New-Item -ItemType Directory -Force "$work\baseline" | Out-Null
    Copy-Item $dll "$work\baseline\Psychology.dll"
}

& (Join-Path $PSScriptRoot 'build.ps1') -Versions $Version *>&1 | Tee-Object -FilePath (Join-Path $out 'build.log')
$buildFailed = $LASTEXITCODE -ne 0

& {
    "HEAD: $(git -C $modRoot log --oneline -1)"
    ''
    '=== git status ==='
    git -C $modRoot status --short
    ''
    '=== uncommitted source changes ==='
    git -C $modRoot diff -- Source Common
} | Out-File -Encoding utf8 (Join-Path $out 'git.txt')

if ($buildFailed) {
    Write-Host "Build failed; see $out\build.log" -ForegroundColor Red
    exit 1
}

if (-not $managed) {
    $managed = Get-ChildItem (Join-Path $nugetRoot "krafs.rimworld.ref\$($refVersion.ToLower())\ref") -Directory |
        Select-Object -First 1 -ExpandProperty FullName
}

if ($hasBaseline) {
    Write-Host 'Decompiling...' -ForegroundColor Cyan
    ilspycmd -p -o "$work\before" "$work\baseline\Psychology.dll" -r $managed | Out-Null
    ilspycmd -p -o "$work\after" $dll -r $managed | Out-Null
    # Paths relative to the work folder keep the diff headers short (a/before/... b/after/...).
    Push-Location $work
    try {
        git diff --no-index --stat=150 before after | Out-File -Encoding utf8 (Join-Path $out 'decompiled.diff')
        git diff --no-index before after | Out-File -Encoding utf8 -Append (Join-Path $out 'decompiled.diff')
    }
    finally {
        Pop-Location
    }
}
else {
    'No previous DLL to compare against.' | Out-File -Encoding utf8 (Join-Path $out 'decompiled.diff')
}
Remove-Item $work -Recurse -Force

Write-Host "Built RimWorld $Version. Saved to $out" -ForegroundColor Green
