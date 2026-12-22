# Builds DeskPods.exe with the .NET Framework 4.8 C# compiler that ships with Windows (no SDK / Visual Studio needed).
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

# Real module DLLs. The core loads one only when the file is present and the module is on.
New-Item -ItemType Directory -Force -Path .\modules | Out-Null
$mods = @(
  @{ Src = 'src\modules\FoldersModule.cs';   Dll = 'modules\DeskPods.Folders.dll';   Res = 'module.folders' },
  @{ Src = 'src\modules\WidgetsModule.cs';   Dll = 'modules\DeskPods.Widgets.dll';   Res = 'module.widgets' },
  @{ Src = 'src\modules\GamesModule.cs';     Dll = 'modules\DeskPods.Games.dll';     Res = 'module.games' },
  @{ Src = 'src\modules\SearchModule.cs';    Dll = 'modules\DeskPods.Search.dll';    Res = 'module.search' },
  @{ Src = 'src\modules\LockedModule.cs';    Dll = 'modules\DeskPods.Locked.dll';    Res = 'module.locked' },
  @{ Src = 'src\modules\CommunityModule.cs'; Dll = 'modules\DeskPods.Community.dll'; Res = 'module.community' },
  @{ Src = 'src\modules\RecycleModule.cs';   Dll = 'modules\DeskPods.Recycle.dll';   Res = 'module.recycle' },
  @{ Src = 'src\modules\GameModeModule.cs';  Dll = 'modules\DeskPods.GameMode.dll';  Res = 'module.gamemode' }
)
foreach ($m in $mods) {
  & $csc /nologo /target:library /optimize+ "/out:$($m.Dll)" $m.Src
  if ($LASTEXITCODE -ne 0) { Write-Host "BUILD FAILED module $($m.Dll) ($LASTEXITCODE)"; exit $LASTEXITCODE }
  $resArg += ('/resource:' + (Resolve-Path $m.Dll).Path + ',' + $m.Res)
}

& $csc /nologo /target:winexe /optimize+ /win32manifest:app.manifest @icoArg @resArg "/out:$Out" "/r:${w}PresentationFramework.dll" "/r:${w}PresentationCore.dll" "/r:${w}WindowsBase.dll" /r:System.Xaml.dll /r:C:\Windows\System32\WinMetadata\Windows.Media.winmd /r:C:\Windows\System32\WinMetadata\Windows.Foundation.winmd /r:C:\Windows\System32\WinMetadata\Windows.Storage.winmd /r:C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll /r:System.Core.dll /r:System.IO.Compression.dll src\DeskPods.cs src\Glass.cs src\Desktop1.cs src\Desktop2.cs src\SelfTest.cs src\Motion.cs src\DeskMouse.cs src\RealFolders.cs src\Lang.cs src\AppIcon.cs src\Updater.cs src\About.cs src\Welcome.cs src\DropPlace.cs src\WhatsNew.cs src\Features095.cs src\Games.cs src\GamesSelfTest.cs src\GamesUi.cs src\FolderScroll.cs src\Layout.cs src\MemProbe.cs src\GameMode.cs src\RecycleBin.cs src\LayoutSelfTest.cs src\LockedVault.cs src\LockedUi.cs src\LockedLang.cs src\LockedSelfTest.cs src\LockedDesk.cs src\Widgets.cs src\WidgetStocks.cs src\WidgetStocksWindow.cs src\WidgetMisc.cs src\WidgetsUi.cs src\WidgetLang.cs src\StoreLang.cs src\WidgetSelfTest.cs src\WidgetMore.cs src\HardExit.cs src\WidgetListen.cs src\WidgetCommunity.cs src\OwnerWidgets.cs src\WidgetStoreUi.cs src\WidgetStoreApp.cs src\WidgetStorePages.cs src\WidgetShots.cs src\AutoGrid.cs src\WidgetWorldClock.cs src\Holidays.cs src\HolidayLang.cs src\WidgetCamMic.cs src\CamMicLang.cs src\WidgetSteam.cs src\SteamLang.cs src\SteamFriends.cs src\SteamFriendsSelfTest.cs src\WidgetsV14Data.cs src\RadioPlay.cs src\WidgetsV14.cs src\WidgetsV14Ui.cs src\V14Lang.cs src\VersionPicker.cs src\WidgetShotsV14.cs src\V14SelfTest.cs src\StarPrompt.cs src\StarSelfTest.cs src\LayoutAudit.cs src\InAppSearch.cs src\SearchUi.cs src\SearchSelfTest.cs src\SettingsTree.cs src\Modules.cs src\ModulesLang.cs src\ModulesUi.cs src\ModulesSelfTest.cs src\Verify.cs src\WidgetNet.cs

if ($LASTEXITCODE -ne 0) { Write-Host "BUILD FAILED ($LASTEXITCODE)"; exit $LASTEXITCODE }
Write-Host "Built $Out"
