param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
$taskRepo=Split-Path $PSScriptRoot -Parent
$taskSdk=Join-Path $env:LOCALAPPDATA 'Android/Sdk'
$taskJdk=Join-Path $env:LOCALAPPDATA 'Android/jdk'
$taskKeys=Join-Path $env:LOCALAPPDATA 'InfinityBrothersScriptEditor/AndroidSigning'
if(!$OutputDirectory){$OutputDirectory=Join-Path $taskRepo 'artifacts/android'}
New-Item -ItemType Directory -Path $taskKeys,$OutputDirectory -Force | Out-Null
$taskKeystore=Join-Path $taskKeys 'infinity-script-private.keystore'
$taskProtected=Join-Path $taskKeys 'signing-password.protected'
if((Test-Path $taskKeystore) -and !(Test-Path $taskProtected)){throw 'Existe la firma pero falta su contraseña protegida. Se requiere la recuperación del propietario.'}
if(!(Test-Path $taskProtected)){
 $taskBytes=New-Object byte[] 48
 [Security.Cryptography.RandomNumberGenerator]::Fill($taskBytes)
 $taskSecure=ConvertTo-SecureString ([Convert]::ToBase64String($taskBytes)) -AsPlainText -Force
 ConvertFrom-SecureString $taskSecure | Set-Content -LiteralPath $taskProtected
}
$taskSecure=Get-Content -LiteralPath $taskProtected | ConvertTo-SecureString
$taskCredential=New-Object System.Management.Automation.PSCredential('signing',$taskSecure)
$env:IBS_ANDROID_SIGN_PASS=$taskCredential.GetNetworkCredential().Password
try {
 if(!(Test-Path $taskKeystore)){
  & (Join-Path $taskJdk 'bin/keytool.exe') -genkeypair -keystore $taskKeystore -alias infinity-script -keyalg RSA -keysize 3072 -validity 10000 -dname 'CN=Infinity Brothers Script Editor' -storepass:env IBS_ANDROID_SIGN_PASS -keypass:env IBS_ANDROID_SIGN_PASS
  if($LASTEXITCODE){throw 'No se pudo crear la firma privada.'}
 }
 & (Join-Path $taskRepo '.tools/dotnet/dotnet.exe') publish (Join-Path $taskRepo 'app/Mobile/InfinityScript.Mobile.csproj') -c Release "-p:AndroidSdkDirectory=$taskSdk" "-p:JavaSdkDirectory=$taskJdk" -p:AndroidKeyStore=true "-p:AndroidSigningKeyStore=$taskKeystore" -p:AndroidSigningKeyAlias=infinity-script -p:AndroidSigningStorePass=env:IBS_ANDROID_SIGN_PASS -p:AndroidSigningKeyPass=env:IBS_ANDROID_SIGN_PASS -o $OutputDirectory --nologo -v:minimal
 if($LASTEXITCODE){throw 'No se completó la publicación Android.'}
} finally {Remove-Item Env:IBS_ANDROID_SIGN_PASS -ErrorAction SilentlyContinue}
Write-Output 'APK publicada. La firma y su contraseña protegida permanecen fuera de Git y Drive.'
