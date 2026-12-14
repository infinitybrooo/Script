param(
 [Parameter(Mandatory)][string]$Apk,
 [Parameter(Mandatory)][string]$Serial,
 [Parameter(Mandatory)][string]$EvidenceDirectory
)
$ErrorActionPreference='Stop'
if($Serial -notmatch '^emulator-\d+$'){throw 'Esta comprobación solo admite un emulador; no detiene aplicaciones en teléfonos reales.'}
$taskAdb=Join-Path $env:LOCALAPPDATA 'Android/Sdk/platform-tools/adb.exe'
$taskPackage='studio.infinitybrothers.script'
$taskActivity='crc64e08a06e44a41fcb7.MainActivity'
$taskApk=(Resolve-Path -LiteralPath $Apk).Path
New-Item -ItemType Directory -Path $EvidenceDirectory -Force | Out-Null
& $taskAdb -s $Serial get-state
if($LASTEXITCODE){throw 'El emulador no está disponible.'}
& $taskAdb -s $Serial shell am force-stop $taskPackage
& $taskAdb -s $Serial install --no-incremental -r $taskApk
if($LASTEXITCODE){throw 'La APK no se pudo instalar como actualización.'}
& $taskAdb -s $Serial logcat -c
& $taskAdb -s $Serial shell am start -W -n "$taskPackage/$taskActivity"
if($LASTEXITCODE){throw 'No se pudo iniciar la actividad.'}
Start-Sleep -Seconds 8
$taskPid=(& $taskAdb -s $Serial shell pidof $taskPackage).Trim()
$taskCrash=(& $taskAdb -s $Serial logcat -d -b crash) -join "`n"
$taskCrash | Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'crash-buffer.txt') -Encoding utf8NoBOM
if(!$taskPid -or $taskCrash.Contains("Process: $taskPackage")){throw 'La aplicación se cerró al arrancar; consulta crash-buffer.txt.'}
$taskReady=$false
for($taskTry=0;$taskTry -lt 5;$taskTry++){
 & $taskAdb -s $Serial shell uiautomator dump /sdcard/ibs-launch.xml | Out-Null
 $taskXml=(& $taskAdb -s $Serial shell cat /sdcard/ibs-launch.xml) -join "`n"
 $taskLibrary=$taskXml.Contains('Tu estudio de historias') -or $taskXml.Contains('Tu biblioteca')
 if($taskLibrary -and ($taskXml.Contains('Nuevo guion') -or $taskXml.Contains('Continuar escribiendo'))){$taskReady=$true;break}
 Start-Sleep -Seconds 1
}
if(!$taskReady){throw 'El proceso sigue abierto, pero no se verificó la biblioteca utilizable.'}
$taskXml | Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'launch.xml') -Encoding utf8NoBOM
& $taskAdb -s $Serial shell screencap -p /sdcard/ibs-launch.png
& $taskAdb -s $Serial pull /sdcard/ibs-launch.png (Join-Path $EvidenceDirectory 'launch.png')
[PSCustomObject]@{Serial=$Serial;Package=$taskPackage;Pid=$taskPid;Sha256=(Get-FileHash -LiteralPath $taskApk -Algorithm SHA256).Hash.ToLowerInvariant();Android=(& $taskAdb -s $Serial shell getprop ro.build.version.release).Trim();Result='PASS: instalación, arranque y biblioteca'} | ConvertTo-Json | Tee-Object -FilePath (Join-Path $EvidenceDirectory 'result.json')
