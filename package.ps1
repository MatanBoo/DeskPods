# Packages the DeskPods release files into one folder: DeskPods.exe, DeskPods-Setup.exe, the portable
# DeskPods-v<version>.zip (same layout as the Releases page) and SHA256SUMS.txt (sha256sum format, so `sha256sum -c` works).
# Used by the GitHub Actions build (unsigned) and by the SignPath signing job (signed). Windows PowerShell 5.1 compatible.
# Usage:  powershell -ExecutionPolicy Bypass -File package.ps1 -Exe .\DeskPods.exe -Setup .\DeskPods-Setup.exe [-OutDir release] [-Version 0.10.0-beta]
param(
  [Parameter(Mandatory=$true)][string]$Exe,
  [Parameter(Mandatory=$true)][string]$Setup,
  [string]$OutDir = 'release',
  [string]$Version = ''
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$Exe = (Resolve-Path $Exe).Path
$Setup = (Resolve-Path $Setup).Path
if (-not [IO.Path]::IsPathRooted($OutDir)) { $OutDir = Join-Path (Get-Location).Path $OutDir }
$OutDir = [IO.Path]::GetFullPath($OutDir)
foreach ($p in @($Exe, $Setup)) {
  if ($p.StartsWith($OutDir.TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw "$p is inside -OutDir $OutDir, which is emptied first" }
}
if (-not $Version) {
  $m = Select-String -Path (Join-Path $root 'src\DeskPods.cs') -Pattern 'AssemblyInformationalVersion\("([^"]+)"\)' | Select-Object -First 1
  if (-not $m) { throw 'AssemblyInformationalVersion not found in src\DeskPods.cs' }
  $Version = $m.Matches[0].Groups[1].Value
}

if (Test-Path $OutDir) { Remove-Item $OutDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
Copy-Item -LiteralPath $Exe -Destination (Join-Path $OutDir 'DeskPods.exe')
Copy-Item -LiteralPath $Setup -Destination (Join-Path $OutDir 'DeskPods-Setup.exe')

# portable ZIP: the updater (src\Updater.cs) takes DeskPods.exe + deskpods.ico from a release asset named DeskPods-*.zip
$stage = Join-Path ([IO.Path]::GetTempPath()) ('deskpods-pkg-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $stage | Out-Null
try {
  Copy-Item -LiteralPath $Exe -Destination (Join-Path $stage 'DeskPods.exe')
  foreach ($f in @('deskpods.ico', 'README.md', 'LICENSE', 'LICENSE-Glide.txt', 'SECURITY.md', 'CODE_SIGNING_POLICY.md', 'DeskPods RESTORE desktop.bat')) {
    Copy-Item -LiteralPath (Join-Path $root $f) -Destination $stage
  }
  $modSrc = Join-Path $root 'modules'
  if (Test-Path $modSrc) {
    $modDst = Join-Path $stage 'modules'
    New-Item -ItemType Directory -Force -Path $modDst | Out-Null
    Get-ChildItem $modSrc -Filter 'DeskPods.*.dll' | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $modDst }
    $glideSrc = Join-Path $modSrc 'glide'
    if (Test-Path $glideSrc) {
      $glideDst = Join-Path $modDst 'glide'
      New-Item -ItemType Directory -Force -Path $glideDst | Out-Null
      foreach ($g in @('Glide.exe', 'LICENSE-Glide.txt')) {
        $gp = Join-Path $glideSrc $g
        if (-not (Test-Path $gp)) { throw "missing $gp (run scripts\build-glide.ps1 first)" }
        Copy-Item -LiteralPath $gp -Destination $glideDst
      }
    }
  }
  $zipName = "DeskPods-v$Version.zip"
  $zip = Join-Path $OutDir $zipName
  Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force

  $check = Join-Path $stage '_check'
  Expand-Archive -LiteralPath $zip -DestinationPath $check -Force
  if ((Get-FileHash (Join-Path $check 'DeskPods.exe') -Algorithm SHA256).Hash -ne (Get-FileHash $Exe -Algorithm SHA256).Hash) { throw "DeskPods.exe inside $zipName does not match $Exe" }
} finally {
  Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
}

# Install from GitHub and Verify download these exact release asset names:
#   SHA256SUMS.txt
#   DeskPods.Folders.dll DeskPods.Widgets.dll DeskPods.Games.dll DeskPods.Search.dll
#   DeskPods.Locked.dll DeskPods.Community.dll DeskPods.Recycle.dll DeskPods.GameMode.dll DeskPods.Glide.dll
#   Glide.exe (built from the pinned Glide source, never a third-party binary)
# Repair of DeskPods.exe downloads DeskPods-v<version>.zip. The DLL names are the bare file names, not a modules/ path.
$wantMods = @(
  'DeskPods.Folders.dll', 'DeskPods.Widgets.dll', 'DeskPods.Games.dll', 'DeskPods.Search.dll',
  'DeskPods.Locked.dll', 'DeskPods.Community.dll', 'DeskPods.Recycle.dll', 'DeskPods.GameMode.dll',
  'DeskPods.Glide.dll'
)
$modOut = Join-Path $OutDir 'modules'
New-Item -ItemType Directory -Force -Path $modOut | Out-Null
$modNames = @()
foreach ($n in $wantMods) {
  $src = Join-Path (Join-Path $root 'modules') $n
  if (-not (Test-Path $src)) { throw "missing module $n (run build.ps1 first)" }
  Copy-Item -LiteralPath $src -Destination $modOut
  Copy-Item -LiteralPath $src -Destination $OutDir
  $modNames += $n
}
$glideExe = Join-Path $root 'modules\glide\Glide.exe'
if (-not (Test-Path $glideExe)) { throw 'missing modules\glide\Glide.exe (run scripts\build-glide.ps1 first)' }
Copy-Item -LiteralPath $glideExe -Destination (Join-Path $OutDir 'Glide.exe')
Copy-Item -LiteralPath $glideExe -Destination (Join-Path $modOut 'Glide.exe')
$glideLic = Join-Path $root 'LICENSE-Glide.txt'
Copy-Item -LiteralPath $glideLic -Destination (Join-Path $OutDir 'LICENSE-Glide.txt')
$names = @('DeskPods-Setup.exe', $zipName, 'DeskPods.exe', 'Glide.exe') + $modNames
$lines = foreach ($n in $names) {
  $p = Join-Path $OutDir $n
  if (-not (Test-Path $p)) { $p = Join-Path $modOut $n }
  '{0}  {1}' -f (Get-FileHash $p -Algorithm SHA256).Hash.ToLowerInvariant(), $n
}
[IO.File]::WriteAllText((Join-Path $OutDir 'SHA256SUMS.txt'), (($lines -join "`n") + "`n"), [Text.Encoding]::ASCII)

Write-Host "Packaged DeskPods v$Version into $OutDir"
$lines | ForEach-Object { Write-Host "  $_" }
