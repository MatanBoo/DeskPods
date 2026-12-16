# Builds DeskPods.exe with the .NET Framework 4.8 C# compiler that ships with Windows (no SDK / Visual Studio needed).
# Usage:  powershell -ExecutionPolicy Bypass -File build.ps1            -> DeskPods.exe
#         powershell -ExecutionPolicy Bypass -File build.ps1 -Out X.exe -> custom output name
param([string]$Out = 'DeskPods.exe')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$w='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\'
$icoArg=@(); if(Test-Path .\deskpods.ico){ $icoArg=@('/win32icon:deskpods.ico') }
$resArg=@(); if(Test-Path .\assets\store){ $resArg=@(Get-ChildItem .\assets\store -Filter 'store.*.png' | ForEach-Object { '/resource:' + $_.FullName + ',' + $_.Name }) }   # store screenshots of the official widgets
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /optimize+ /win32manifest:app.manifest @icoArg @resArg "/out:$Out" "/r:${w}PresentationFramework.dll" "/r:${w}PresentationCore.dll" "/r:${w}WindowsBase.dll" /r:System.Xaml.dll /r:C:\Windows\System32\WinMetadata\Windows.Media.winmd /r:C:\Windows\System32\WinMetadata\Windows.Foundation.winmd /r:C:\Windows\System32\WinMetadata\Windows.Storage.winmd /r:C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll /r:System.Core.dll /r:System.IO.Compression.dll src\DeskPods.cs src\Glass.cs src\Desktop1.cs src\Desktop2.cs src\SelfTest.cs src\Motion.cs src\DeskMouse.cs src\RealFolders.cs src\Lang.cs src\AppIcon.cs src\Updater.cs src\Welcome.cs src\DropPlace.cs src\WhatsNew.cs src\Features095.cs src\Games.cs src\GamesSelfTest.cs src\GamesUi.cs src\FolderScroll.cs src\Layout.cs src\MemProbe.cs src\GameMode.cs src\RecycleBin.cs src\LayoutSelfTest.cs src\LockedVault.cs src\LockedUi.cs src\LockedLang.cs src\LockedSelfTest.cs src\LockedDesk.cs src\Widgets.cs src\WidgetStocks.cs src\WidgetStocksWindow.cs src\WidgetMisc.cs src\WidgetsUi.cs src\WidgetLang.cs src\WidgetSelfTest.cs src\WidgetMore.cs src\HardExit.cs src\WidgetListen.cs src\WidgetCommunity.cs src\WidgetStoreUi.cs src\WidgetStoreApp.cs src\WidgetStorePages.cs src\WidgetShots.cs src\AutoGrid.cs src\WidgetWorldClock.cs src\Holidays.cs src\HolidayLang.cs src\LayoutAudit.cs
if ($LASTEXITCODE -ne 0) { Write-Host "BUILD FAILED ($LASTEXITCODE)"; exit $LASTEXITCODE }
Write-Host "Built $Out"
