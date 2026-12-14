param(
 [Parameter(Mandatory)][ValidatePattern('^\d{1,3}\.\d{1,3}\.\d{1,3}$')][string]$Version,
 [string]$OutputRoot,
 [string]$DotnetPath,
 [string]$InnoCompiler
)
$ErrorActionPreference='Stop'
$taskRepo=Split-Path $PSScriptRoot -Parent
$taskDotnet=if($DotnetPath){$DotnetPath}else{Join-Path $taskRepo '.tools/dotnet/dotnet.exe'}
if(!$InnoCompiler){$InnoCompiler=Join-Path $taskRepo '.tools/inno/compiler/ISCC.exe'}
if (!$OutputRoot) {
 $repoParent = (Get-Item -LiteralPath $taskRepo).Parent
 $outputBase = $taskRepo
 if ($repoParent -and $repoParent.Name -eq 'work' -and $repoParent.Parent) {
  $outputBase = $repoParent.Parent.FullName
 }
 $OutputRoot = Join-Path $outputBase 'outputs/cheatguys-script'
}
$OutputRoot = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputRoot)
$taskOutput=Join-Path $OutputRoot ('Windows-'+$Version)
$installerOutput=Join-Path $OutputRoot 'Installer'
$taskHelper=Join-Path $OutputRoot 'WindowsUpdater'
& $taskDotnet publish (Join-Path $taskRepo 'tools/WindowsUpdater/WindowsUpdater.csproj') -c Release -o $taskHelper --nologo
if($LASTEXITCODE){throw 'No se compiló el actualizador.'}
& $taskDotnet publish (Join-Path $taskRepo 'app/CheatGuys.Script.csproj') -c Release -r win-x64 --self-contained true "-p:Version=$Version" -o $taskOutput --nologo
if($LASTEXITCODE){throw 'No se compiló el editor.'}
Copy-Item -LiteralPath (Join-Path $taskHelper 'InfinityScript.Updater.exe') -Destination (Join-Path $taskOutput 'InfinityScript.Updater.exe')
& $InnoCompiler "/O$installerOutput" "/DAppVersion=$Version" "/DPublishDirectory=$taskOutput" (Join-Path $taskRepo 'installer.iss')
if($LASTEXITCODE){throw 'No se generó el instalador.'}
Write-Output 'Paquete Windows preparado. La firma del manifiesto y su publicación se ejecutan con WindowsReleaseOperator.'
