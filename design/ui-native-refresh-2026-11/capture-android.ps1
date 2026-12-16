param(
    [Parameter(Mandatory=$true)][string]$Apk,
    [Parameter(Mandatory=$true)][string]$Output,
    [string]$Serial="emulator-5554"
)
$ErrorActionPreference="Stop"
if($Serial -notmatch '^emulator-\d+$'){throw 'Visual fixtures require an emulator.'}
$adb=Join-Path $env:LOCALAPPDATA 'Android/Sdk/platform-tools/adb.exe'
$package='studio.infinitybrothers.script.qa'
New-Item -ItemType Directory -Force -Path $Output | Out-Null
& $adb -s $Serial install --no-incremental -r $Apk
if($LASTEXITCODE -ne 0){throw 'QA install failed'}
$component=(& $adb -s $Serial shell cmd package resolve-activity --brief $package | Select-Object -Last 1).Trim()
if(-not $component.StartsWith($package+'/')){throw 'Could not resolve QA activity'}
$checks=[Collections.Generic.List[string]]::new()
function Capture-Case([string]$Scenario,[string]$Name,[string]$Expected){
    & $adb -s $Serial shell am force-stop $package | Out-Null
    Start-Sleep -Seconds 1
    & $adb -s $Serial shell am start -W -n $component --es ibs-qa-scenario $Scenario | Out-Null
    $ready=$false
    for($attempt=0;$attempt -lt 6;$attempt++){
        Start-Sleep -Seconds 2
        & $adb -s $Serial shell uiautomator dump /sdcard/infinity-visual.xml 2>$null | Out-Null
        if($LASTEXITCODE -ne 0){continue}
        & $adb -s $Serial pull /sdcard/infinity-visual.xml (Join-Path $Output ($Name+'.xml')) 2>$null | Out-Null
        $xml=[IO.File]::ReadAllText((Join-Path $Output ($Name+'.xml')))
        if($xml.Contains($Expected)){$ready=$true;break}
    }
    if(-not $ready){throw ('Native screen not ready: '+$Scenario)}
    Start-Sleep -Seconds 1
    & $adb -s $Serial shell screencap -p /sdcard/infinity-visual.png
    & $adb -s $Serial pull /sdcard/infinity-visual.png (Join-Path $Output ($Name+'.png')) 2>$null | Out-Null
    if($LASTEXITCODE -ne 0){throw ('Screenshot failed: '+$Scenario)}
    $checks.Add('PASS '+$Scenario+' matches native accessibility tree')
}
try{
    & $adb -s $Serial shell wm size reset
    & $adb -s $Serial shell wm density reset
    Capture-Case 'visual-home' '09-inicio' 'CONTINUAR ESCRIBIENDO'
    Capture-Case 'visual-library' '10-biblioteca' 'En este dispositivo'
    Capture-Case 'visual-editor' '11-editor' 'Escena 01 / 01'
    Capture-Case 'visual-characters' '12-personajes' 'Bruno Vidal'
    & $adb -s $Serial shell am force-stop $package
    & $adb -s $Serial shell wm size 1600x1000
    & $adb -s $Serial shell wm density 200
    Capture-Case 'visual-home' '13-tablet' 'CONTINUAR ESCRIBIENDO'
    $checks.Add('PASS phone and wide layouts captured from the same QA fixtures')
}
finally{
    & $adb -s $Serial shell am force-stop $package
    & $adb -s $Serial shell wm size reset
    & $adb -s $Serial shell wm density reset
    $checks | Set-Content (Join-Path $Output 'checks.txt') -Encoding utf8
}
$checks

