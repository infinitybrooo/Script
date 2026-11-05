# Verificacion de herramientas; no instala paquetes ni inicia una aplicacion movil.
$ErrorActionPreference = 'Stop'
$taskRepo = Split-Path $PSScriptRoot -Parent
$taskDotnet = Join-Path $taskRepo '.tools/dotnet/dotnet.exe'
$taskSdk = [Environment]::GetEnvironmentVariable('ANDROID_HOME','User')
$taskJdk = [Environment]::GetEnvironmentVariable('JAVA_HOME','User')
if (!(Test-Path $taskDotnet)) { throw 'Falta el SDK .NET local del proyecto.' }
if (!$taskSdk -or !(Test-Path (Join-Path $taskSdk 'platform-tools/adb.exe'))) { throw 'Falta configurar Android SDK y ADB.' }
if (!$taskJdk -or !(Test-Path (Join-Path $taskJdk 'bin/java.exe'))) { throw 'Falta configurar Java JDK.' }
$env:ANDROID_HOME = $taskSdk
$env:JAVA_HOME = $taskJdk
Write-Output "Android SDK: $taskSdk"
Write-Output "Java SDK: $taskJdk"
& $taskDotnet workload list
& (Join-Path $taskJdk 'bin/java.exe') -version
& (Join-Path $taskSdk 'platform-tools/adb.exe') version
