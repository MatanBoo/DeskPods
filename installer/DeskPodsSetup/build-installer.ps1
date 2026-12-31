# Builds DeskPods-Setup.exe: a one-file, per-user installer with DeskPods.exe embedded (GZip + SHA-256).
# Uses the C# compiler that ships with Windows (.NET Framework 4.8) - no SDK needed, same as build.ps1 for DeskPods.exe.
# Usage:  powershell -ExecutionPolicy Bypass -File installer\DeskPodsSetup\build-installer.ps1 -Exe .\DeskPods.exe [-Version 0.10.0-beta] [-Out DeskPods-Setup.exe]
param(
  [Parameter(Mandatory=$true)][string]$Exe,
  [string]$Version = '',
  [string]$Out = 'DeskPods-Setup.exe'
)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = (Resolve-Path (Join-Path $here '..\..')).Path
$Exe = (Resolve-Path $Exe).Path
if (-not [IO.Path]::IsPathRooted($Out)) { $Out = Join-Path (Get-Location).Path $Out }
if (-not $Version) {
  $m = Select-String -Path (Join-Path $root 'src\DeskPods.cs') -Pattern 'AssemblyInformationalVersion\("([^"]+)"\)' | Select-Object -First 1
  $Version = $m.Matches[0].Groups[1].Value
}
$v4 = (($Version -replace '-.*$','') + '.0')
$obj = Join-Path $here 'obj'
if (Test-Path $obj) { Remove-Item $obj -Recurse -Force }
New-Item -ItemType Directory -Force -Path $obj | Out-Null

# payload: DeskPods.exe (GZip) + its SHA-256, checked by the installer before anything is written
$gz = Join-Path $obj 'DeskPods.exe.gz'
$inS = [IO.File]::OpenRead($Exe); $outS = [IO.File]::Create($gz)
$z = New-Object IO.Compression.GZipStream($outS, [IO.Compression.CompressionLevel]::Optimal)
$inS.CopyTo($z); $z.Dispose(); $outS.Dispose(); $inS.Dispose()
$sha = (Get-FileHash $Exe -Algorithm SHA256).Hash.ToLower()
[IO.File]::WriteAllText((Join-Path $obj 'payload.sha256'), $sha, [Text.Encoding]::ASCII)
[IO.File]::WriteAllText((Join-Path $obj 'version.txt'), $Version, [Text.Encoding]::ASCII)
$modDir = Join-Path (Split-Path $Exe) 'modules'
if (-not (Test-Path $modDir)) { $modDir = Join-Path $root 'modules' }
$modNames = @('DeskPods.Folders.dll','DeskPods.Widgets.dll','DeskPods.Games.dll','DeskPods.Search.dll','DeskPods.Locked.dll','DeskPods.Community.dll','DeskPods.Recycle.dll','DeskPods.GameMode.dll','DeskPods.Glide.dll')
$modRes = @()
foreach ($n in $modNames) {
  $srcMod = Join-Path $modDir $n
  if (-not (Test-Path $srcMod)) { throw "missing module $srcMod (run build.ps1 first)" }
  $gzMod = Join-Path $obj ($n + '.gz')
  $inM = [IO.File]::OpenRead($srcMod); $outM = [IO.File]::Create($gzMod)
  $zm = New-Object IO.Compression.GZipStream($outM, [IO.Compression.CompressionLevel]::Optimal)
  $inM.CopyTo($zm); $zm.Dispose(); $outM.Dispose(); $inM.Dispose()
  $modRes += ('/resource:' + $gzMod + ',' + $n + '.gz')
}
foreach ($extra in @('Glide.exe', 'LICENSE-Glide.txt')) {
  $srcExtra = Join-Path (Join-Path $modDir 'glide') $extra
  if (-not (Test-Path $srcExtra) -and $extra -eq 'LICENSE-Glide.txt') { $srcExtra = Join-Path $root 'LICENSE-Glide.txt' }
  if (-not (Test-Path $srcExtra)) { throw "missing $extra (run scripts\build-glide.ps1 first)" }
  $gzExtra = Join-Path $obj ($extra + '.gz')
  $inE = [IO.File]::OpenRead($srcExtra); $outE = [IO.File]::Create($gzExtra)
  $ze = New-Object IO.Compression.GZipStream($outE, [IO.Compression.CompressionLevel]::Optimal)
  $inE.CopyTo($ze); $ze.Dispose(); $outE.Dispose(); $inE.Dispose()
  $modRes += ('/resource:' + $gzExtra + ',' + $extra + '.gz')
}
$ai = Join-Path $obj 'AssemblyInfo.g.cs'
[IO.File]::WriteAllText($ai, ("using System.Reflection;" + [Environment]::NewLine +
  "[assembly: AssemblyTitle(""DeskPods Setup"")]" + [Environment]::NewLine +
  "[assembly: AssemblyProduct(""DeskPods"")]" + [Environment]::NewLine +
  "[assembly: AssemblyCompany(""MatanBoo"")]" + [Environment]::NewLine +
  "[assembly: AssemblyDescription(""DeskPods installer - Your desktop, finally clean."")]" + [Environment]::NewLine +
  "[assembly: AssemblyVersion(""$v4"")]" + [Environment]::NewLine +
  "[assembly: AssemblyFileVersion(""$v4"")]" + [Environment]::NewLine +
  "[assembly: AssemblyInformationalVersion(""$Version"")]" + [Environment]::NewLine), [Text.Encoding]::UTF8)

$w = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\'
$ico = Join-Path $root 'deskpods.ico'
$csArgs = @('/nologo','/target:winexe','/optimize+',
  ('/win32manifest:' + (Join-Path $here 'app.manifest')), ('/win32icon:' + $ico), ('/out:' + $Out),
  ('/r:' + $w + 'PresentationFramework.dll'), ('/r:' + $w + 'PresentationCore.dll'), ('/r:' + $w + 'WindowsBase.dll'),
  '/r:System.Xaml.dll','/r:System.Core.dll',
  ('/resource:' + $gz + ',DeskPods.exe.gz'), ('/resource:' + (Join-Path $obj 'payload.sha256') + ',payload.sha256'),
  ('/resource:' + (Join-Path $obj 'version.txt') + ',version.txt'), ('/resource:' + $ico + ',deskpods.ico')) + $modRes + @(
  (Join-Path $here 'Setup.cs'), $ai)
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe @csArgs
if ($LASTEXITCODE -ne 0) { Write-Host "INSTALLER BUILD FAILED ($LASTEXITCODE)"; exit $LASTEXITCODE }
Remove-Item $obj -Recurse -Force
$f = Get-Item $Out
Write-Host ("Built {0}  ({1:N0} bytes)  payload DeskPods.exe SHA256 {2}" -f $f.FullName, $f.Length, $sha)
