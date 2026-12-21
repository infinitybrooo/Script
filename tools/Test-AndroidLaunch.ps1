param(
 [Parameter(Mandatory)][string]$Apk,
 [Parameter(Mandatory)][string]$Serial,
 [Parameter(Mandatory)][string]$EvidenceDirectory,
 [ValidatePattern('^\w+(\.\w+)+$')][string]$Package='studio.infinitybrothers.script.qa',
 [ValidatePattern('^[\w.]+$')][string]$Activity
)
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Path $EvidenceDirectory -Force | Out-Null
$checks=Join-Path $EvidenceDirectory 'checks.txt'
try {
 if($Serial -notmatch '^emulator-\d+$'){throw 'Solo se admite un emulador.'}
 $sdk=Join-Path $env:LOCALAPPDATA 'Android/Sdk'
 $taskAdb=Join-Path $sdk 'platform-tools/adb.exe'
 $taskApk=(Resolve-Path -LiteralPath $Apk).Path
 $aapt=Get-ChildItem (Join-Path $sdk 'build-tools/*/aapt.exe') | Sort-Object FullName -Descending | Select-Object -First 1
 if(!$aapt){throw 'Falta aapt en Android SDK.'}
 $badging=& $aapt.FullName dump badging $taskApk
 if($LASTEXITCODE -or $badging[0] -cnotmatch "^package: name='([^']+)'" -or $Matches[1] -cne $Package){
  throw "La APK no corresponde a $Package."
 }
 function Invoke-EmulatorCommand {
  $result=& $taskAdb -s $Serial @args
  if($LASTEXITCODE){throw "Fallo de adb en $($args[0])."}
  return ($result -join "`n").Trim()
 }
 Invoke-EmulatorCommand get-state | Out-Null
 Invoke-EmulatorCommand install --no-incremental -r $taskApk | Out-Null
 if(!$Activity){
  $component=(Invoke-EmulatorCommand shell cmd package resolve-activity --brief $Package).Split("`n")[-1]
  if($component -cnotmatch ('^'+[regex]::Escape($Package)+'/([\w.]+)$')){throw 'No se pudo resolver la actividad.'}
  $Activity=$Matches[1]
 }
 Invoke-EmulatorCommand shell am force-stop $Package | Out-Null
 Invoke-EmulatorCommand logcat -c | Out-Null
 $extra=if($Package.EndsWith('.qa')){@('--es','ibs-qa-scenario','signed-out')}
 $start=Invoke-EmulatorCommand shell am start -W -n "$Package/$Activity" @extra
 if($start -match 'Error'){throw $start}
 $ready=$false
 for($attempt=0;$attempt -lt 10;$attempt++){
  Start-Sleep -Seconds 1
  $dump=Invoke-EmulatorCommand shell uiautomator dump /sdcard/ibs-launch.xml
  if($dump -notmatch 'dumped to'){continue}
  Invoke-EmulatorCommand pull /sdcard/ibs-launch.xml (Join-Path $EvidenceDirectory 'launch.xml') | Out-Null
  $xml=[xml][IO.File]::ReadAllText((Join-Path $EvidenceDirectory 'launch.xml'))
  $ready=$true
  # Published packages carry no ibs_ identifiers: use the visible text and descriptions.
  $visible=@{ibs_home="@text='Tu estudio de historias'";ibs_nav_home="@content-desc='Inicio'";ibs_nav_studio="@content-desc='Producciones del estudio'";ibs_nav_account="@content-desc='Cuenta'"}
  $ids=if($Package.EndsWith('.qa')){'ibs_home','ibs_navigation','ibs_nav_home','ibs_nav_studio','ibs_nav_account'}else{'ibs_home','ibs_nav_home','ibs_nav_studio','ibs_nav_account'}
  foreach($id in $ids){
   $match=if($Package.EndsWith('.qa')){"(@resource-id='$id' or @resource-id='$($Package):id/$id')"}else{$visible[$id]}
   $nodes=$xml.SelectNodes("//node[@package='$Package' and $match]")
   if($nodes.Count -ne 1 -or ($id.StartsWith('ibs_nav_') -and ($nodes[0].enabled -ne 'true' -or $nodes[0].clickable -ne 'true'))){$ready=$false;break}
  }
  if($ready){break}
 }
 Invoke-EmulatorCommand shell screencap -p /sdcard/ibs-launch.png | Out-Null
 Invoke-EmulatorCommand pull /sdcard/ibs-launch.png (Join-Path $EvidenceDirectory 'launch.png') | Out-Null
 $crash=Invoke-EmulatorCommand logcat -d -b crash
 $crash | Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'crash-buffer.txt') -Encoding utf8
 $taskPid=Invoke-EmulatorCommand shell pidof $Package
 if(!$taskPid -or $crash.Contains("Process: $Package,")){throw 'La app falló al arrancar.'}
 if(!$ready){throw 'No se pudo verificar Inicio y su barra de botones.'}
 [PSCustomObject]@{Serial=$Serial;Package=$Package;Activity=$Activity;Pid=$taskPid;Sha256=(Get-FileHash -LiteralPath $taskApk -Algorithm SHA256).Hash.ToLowerInvariant();Android=(Invoke-EmulatorCommand shell getprop ro.build.version.release);Result='PASS'} | ConvertTo-Json | Tee-Object -FilePath (Join-Path $EvidenceDirectory 'result.json')
 "PASS $Package/$Activity Inicio" | Set-Content -LiteralPath $checks -Encoding utf8
} catch {
 ("FAILED "+($_.Exception.Message -replace '[\r\n]+',' ')) | Set-Content -LiteralPath $checks -Encoding utf8
 throw
}
