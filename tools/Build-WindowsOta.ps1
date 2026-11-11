param([Parameter(Mandatory)][ValidatePattern('^\d{1,3}\.\d{1,3}\.\d{1,3}$')][string]$Version)
$ErrorActionPreference='Stop'
$taskRepo=Split-Path $PSScriptRoot -Parent
$taskDotnet=Join-Path $taskRepo '.tools/dotnet/dotnet.exe'
$taskOutput=Join-Path (Split-Path (Split-Path $taskRepo -Parent) -Parent) ('outputs/cheatguys-script/Windows-'+$Version)
$taskHelper=Join-Path $taskRepo 'artifacts/windows-updater'
& $taskDotnet publish (Join-Path $taskRepo 'tools/WindowsUpdater/WindowsUpdater.csproj') -c Release -o $taskHelper --nologo
if($LASTEXITCODE){throw 'No se compiló el actualizador.'}
& $taskDotnet publish (Join-Path $taskRepo 'app/CheatGuys.Script.csproj') -c Release -r win-x64 --self-contained true "-p:Version=$Version" -o $taskOutput --nologo
if($LASTEXITCODE){throw 'No se compiló el editor.'}
Copy-Item -LiteralPath (Join-Path $taskHelper 'InfinityScript.Updater.exe') -Destination (Join-Path $taskOutput 'InfinityScript.Updater.exe')
& (Join-Path $taskRepo '.tools/inno/compiler/ISCC.exe') "/DAppVersion=$Version" "/DPublishDirectory=$taskOutput" (Join-Path $taskRepo 'installer.iss')
if($LASTEXITCODE){throw 'No se generó el instalador.'}
Write-Output 'Paquete Windows preparado. La firma del manifiesto y su publicación se ejecutan con WindowsReleaseOperator.'
