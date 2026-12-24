# Builds DeskPods.exe and the 8 real module DLLs with the .NET Framework 4 C# compiler that ships with Windows.
# DeskPods.exe is compiled first. Each DeskPods.<Module>.dll then references that exe.
# Usage:  powershell -ExecutionPolicy Bypass -File build.ps1            -> DeskPods.exe
#         powershell -ExecutionPolicy Bypass -File build.ps1 -Out X.exe -> custom output name
param([string]$Out = 'DeskPods.exe')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$w='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\'
$csc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$icoArg=@(); if(Test-Path .\deskpods.ico){ $icoArg=@('/win32icon:deskpods.ico') }
$resArg=@(); if(Test-Path .\assets\store){ $resArg=@(Get-ChildItem .\assets\store -Filter 'store.*.png' | ForEach-Object { '/resource:' + $_.FullName + ',' + $_.Name }) }   # store screenshots of the official widgets
foreach ($id in @('matanboo.crypto-trending','matanboo.github-repo','matanboo.world-clocks')) {   # Store build: these three packages ship inside the exe
  $file = Join-Path $PSScriptRoot ("community-repo\widgets\" + $id + "\widget.json")
  if (-not (Test-Path $file)) { Write-Host "MISSING BUNDLED WIDGET $file"; exit 1 }
  $resArg += '/resource:' + $file + ',bundled.' + $id + '.json'
}

$refs = @(
  "/r:${w}PresentationFramework.dll", "/r:${w}PresentationCore.dll", "/r:${w}WindowsBase.dll",
  '/r:System.Xaml.dll',
  '/r:C:\Windows\System32\WinMetadata\Windows.Media.winmd',
  '/r:C:\Windows\System32\WinMetadata\Windows.Foundation.winmd',
  '/r:C:\Windows\System32\WinMetadata\Windows.Storage.winmd',
  '/r:C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.dll',
  '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll',
  '/r:Microsoft.CSharp.dll', '/r:System.Core.dll', '/r:System.IO.Compression.dll'
)

$exeSrc = @(Get-ChildItem .\src\*.cs | Sort-Object Name | ForEach-Object { $_.FullName })
& $csc /nologo /target:winexe /optimize+ /win32manifest:app.manifest @icoArg @resArg "/out:$Out" @refs @exeSrc
if ($LASTEXITCODE -ne 0) { Write-Host "BUILD FAILED ($LASTEXITCODE)"; exit $LASTEXITCODE }

New-Item -ItemType Directory -Force -Path .\modules | Out-Null
$mods = @(
  @{ Dir = 'src\modules\folders';   Dll = 'modules\DeskPods.Folders.dll' },
  @{ Dir = 'src\modules\widgets';   Dll = 'modules\DeskPods.Widgets.dll' },
  @{ Dir = 'src\modules\games';     Dll = 'modules\DeskPods.Games.dll' },
  @{ Dir = 'src\modules\search';    Dll = 'modules\DeskPods.Search.dll' },
  @{ Dir = 'src\modules\locked';    Dll = 'modules\DeskPods.Locked.dll' },
  @{ Dir = 'src\modules\community'; Dll = 'modules\DeskPods.Community.dll' },
  @{ Dir = 'src\modules\recycle';   Dll = 'modules\DeskPods.Recycle.dll' },
  @{ Dir = 'src\modules\gamemode';  Dll = 'modules\DeskPods.GameMode.dll' }
)
foreach ($m in $mods) {
  $src = @(Get-ChildItem $m.Dir -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
  if ($src.Count -lt 1) { Write-Host "BUILD FAILED module $($m.Dll) (no sources)"; exit 1 }
  & $csc /nologo /target:library /optimize+ "/out:$($m.Dll)" "/r:$Out" @refs @src
  if ($LASTEXITCODE -ne 0) { Write-Host "BUILD FAILED module $($m.Dll) ($LASTEXITCODE)"; exit $LASTEXITCODE }
}

Write-Host "Built $Out"
Get-Item $Out, .\modules\DeskPods.*.dll | ForEach-Object { Write-Host ("  {0}  {1} bytes" -f $_.Name, $_.Length) }
