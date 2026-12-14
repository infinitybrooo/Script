param(
 [string]$OutputDirectory,
 [string]$InputApk,
 [ValidatePattern('^[a-fA-F0-9]{64}$')][string]$ExpectedSha256
)
$ErrorActionPreference='Stop'
$taskRepo=Split-Path $PSScriptRoot -Parent
$taskSdk=Join-Path $env:LOCALAPPDATA 'Android/Sdk'
$taskJdk=Join-Path $env:LOCALAPPDATA 'Android/jdk'
$taskKeys=Join-Path $env:LOCALAPPDATA 'InfinityBrothersScriptEditor/AndroidSigning'
if(!$OutputDirectory){$OutputDirectory=Join-Path $taskRepo 'artifacts/android'}
if($InputApk){
 $InputApk=(Resolve-Path -LiteralPath $InputApk).Path
 if(!$ExpectedSha256 -or (Get-FileHash -LiteralPath $InputApk).Hash -ne $ExpectedSha256){throw 'El APK candidato no coincide con el SHA-256 de la compilación.'}
}
New-Item -ItemType Directory -Path $taskKeys,$OutputDirectory -Force | Out-Null
$taskKeystore=Join-Path $taskKeys 'infinity-script-private.keystore'
$taskProtected=Join-Path $taskKeys 'signing-password.protected'
if(!(Test-Path $taskKeystore) -or !(Test-Path $taskProtected)){throw 'Falta la firma original o su contraseña protegida. Se requiere la recuperación del propietario; no se genera otra firma.'}
$taskSecure=Get-Content -LiteralPath $taskProtected | ConvertTo-SecureString
$taskCredential=New-Object System.Management.Automation.PSCredential('signing',$taskSecure)
$env:IBS_ANDROID_SIGN_PASS=$taskCredential.GetNetworkCredential().Password
try {
 if(!$InputApk){
  & (Join-Path $taskRepo '.tools/dotnet/dotnet.exe') publish (Join-Path $taskRepo 'app/Mobile/InfinityScript.Mobile.csproj') -c Release "-p:AndroidSdkDirectory=$taskSdk" "-p:JavaSdkDirectory=$taskJdk" -p:AndroidKeyStore=true "-p:AndroidSigningKeyStore=$taskKeystore" -p:AndroidSigningKeyAlias=infinity-script -p:AndroidSigningStorePass=env:IBS_ANDROID_SIGN_PASS -p:AndroidSigningKeyPass=env:IBS_ANDROID_SIGN_PASS -o $OutputDirectory --nologo -v:minimal
  if($LASTEXITCODE){throw 'No se completó la compilación Android.'}
 }
 # Explicitly sign the final artifact: incremental MAUI builds may reuse a debug-signed output.
 $taskSigner=Join-Path $taskSdk 'build-tools/36.0.0/lib/apksigner.jar'
 $taskUnsigned=if($InputApk){$InputApk}else{Join-Path $OutputDirectory 'studio.infinitybrothers.script.apk'}
 $taskSigned=Join-Path $OutputDirectory 'studio.infinitybrothers.script-Signed.apk'
 & (Join-Path $taskJdk 'bin/java.exe') -jar $taskSigner sign --ks $taskKeystore --ks-key-alias infinity-script --ks-pass env:IBS_ANDROID_SIGN_PASS --key-pass env:IBS_ANDROID_SIGN_PASS --out $taskSigned $taskUnsigned
 if($LASTEXITCODE){throw 'No se pudo aplicar la firma original a la APK final.'}
 $taskPublicCertificate=& (Join-Path $taskJdk 'bin/java.exe') -jar $taskSigner verify --print-certs $taskSigned
 if($LASTEXITCODE -or !($taskPublicCertificate -match 'Signer #1 certificate SHA-256 digest: 5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218')){throw 'La APK final no tiene el certificado original. No se puede distribuir.'}
 $taskPublicCertificate | Write-Output
} finally {Remove-Item Env:IBS_ANDROID_SIGN_PASS -ErrorAction SilentlyContinue}
Write-Output 'APK firmado y verificado para la publicación OTA.'
