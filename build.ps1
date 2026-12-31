# Builds DeskPods.exe and the real module DLLs with the .NET Framework 4 C# compiler that ships with Windows.
# Glide.exe is built from the pinned third_party\glide source (scripts\build-glide.ps1) when it is not already in modules\glide.
# DeskPods.exe is compiled first. Each DeskPods.<Module>.dll then references that exe.
# Usage:  powershell -ExecutionPolicy Bypass -File build.ps1            -> DeskPods.exe
#         powershell -ExecutionPolicy Bypass -File build.ps1 -Out X.exe -> custom output name
param([string]$Out = 'DeskPods.exe')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$w='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\'
$csc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$icoArg=@(); if(Test-Path .\deskpods.ico){ $icoArg=@('/win32icon:deskpods.ico') }
$resArg=@(); if(Test-Path .\assets\store){ $resArg=@(Get-ChildItem .\assets\store -Filter 'store.*.png' | ForEach-Object { '/resource:' + $_.FullName + ',' + $_.Name }) }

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
  @{ Dir = 'src\modules\gamemode';  Dll = 'modules\DeskPods.GameMode.dll' },
  @{ Dir = 'src\modules\glide';     Dll = 'modules\DeskPods.Glide.dll' }
)
foreach ($m in $mods) {
  $src = @(Get-ChildItem $m.Dir -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
  if ($src.Count -lt 1) { Write-Host "BUILD FAILED module $($m.Dll) (no sources)"; exit 1 }
  & $csc /nologo /target:library /optimize+ "/out:$($m.Dll)" "/r:$Out" @refs @src
  if ($LASTEXITCODE -ne 0) { Write-Host "BUILD FAILED module $($m.Dll) ($LASTEXITCODE)"; exit $LASTEXITCODE }
}

$glideExe = '.\modules\glide\Glide.exe'
if (-not (Test-Path $glideExe)) {
  powershell -ExecutionPolicy Bypass -File .\scripts\build-glide.ps1
  if ($LASTEXITCODE -ne 0) { Write-Host "BUILD FAILED Glide.exe ($LASTEXITCODE)"; exit $LASTEXITCODE }
}
if (-not (Test-Path $glideExe)) { Write-Host "BUILD FAILED Glide.exe missing"; exit 1 }
Copy-Item -LiteralPath .\LICENSE-Glide.txt -Destination .\LICENSE-Glide.txt -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path .\modules\glide | Out-Null
Copy-Item -LiteralPath .\LICENSE-Glide.txt -Destination .\modules\glide\LICENSE-Glide.txt -Force

Write-Host "Built $Out"
Get-Item $Out, .\modules\DeskPods.*.dll, $glideExe | ForEach-Object { Write-Host ("  {0}  {1} bytes" -f $_.Name, $_.Length) }
