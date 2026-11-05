# Entorno Android privado — preparado el 5 de noviembre de 2026

Se prepararon herramientas de compilación y un proyecto mínimo de comprobación fuera del repositorio. No se inició la aplicación móvil de Infinity Brothers ni se publicó una APK del editor. La distribución inicial del producto será privada.

## Herramientas comprobadas

- SDK .NET local: 10.0.403, en .tools/dotnet; carga maui-android 10.0.0/10.0.100 instalada. Incluye Microsoft.Android.Sdk.Windows 36.1.2.
- Android SDK: %LOCALAPPDATA%/Android/Sdk, plataforma android-36, build-tools, command-line tools, platform-tools y emulador.
- ADB comprobado: 1.0.41, plataforma 36.0.0-13206524.
- Microsoft OpenJDK 17.0.14 instalado por InstallAndroidDependencies: compilación de comprobación correcta, cero errores y advertencias.
- Microsoft OpenJDK 21.0.13.0.2+1 instalado también. JAVA_HOME de usuario apunta a esta versión y ANDROID_HOME al SDK. Compila correctamente, aunque el analizador de versiones de este paquete Android emite XA0033 por el formato de cinco componentes de esa versión de Java. No se desactivó la validación; el JDK 17 comprobado queda disponible como alternativa compatible.
- APK mínima generada y firmada con identidad de desarrollo. apksigner verify terminó con código 0 y firmas v1/v2/v3 válidas. No es una APK de producción y no utiliza la firma definitiva del estudio.

La comprobación es AndroidEnvironmentCheck, en outputs/cheatguys-script/android-environment-check. Su APK com.companyname.androidenvironmentcheck-Signed.apk tiene aproximadamente 16 MB. Está excluida de Git y no es una versión del producto.

## Comandos

Desde el repositorio, tools/Check-AndroidEnvironment.ps1 comprueba rutas y versiones sin instalar nada. El SDK de este proyecto se invoca mediante ./.tools/dotnet/dotnet.exe.

Para una compilación del proyecto mínimo, usar -f net10.0-android, -p:TargetFrameworks=net10.0-android, -p:AndroidPackageFormats=apk y rutas absolutas en AndroidSdkDirectory/JavaSdkDirectory. La restricción de TargetFrameworks evita solicitar cargas de iOS/Windows que no corresponden a esta preparación.

Registros privados de comprobación: android-build-check.log, android-jdk21-check.log y android-apk-signature.log en outputs/cheatguys-script. No contienen credenciales de Google ni claves de distribución.

## Emulador y dispositivo real

Emulador instalado. emulator -accel-check informa que falta el controlador de aceleración del emulador. No se cambiaron BIOS, Hyper-V, características de Windows, controladores de seguridad ni se reinició la PC. No se descargó una imagen grande de sistema antes de resolver la aceleración. La compilación de APK no requiere esa aceleración; las pruebas visuales/de dispositivo siguen pendientes.

Para pruebas reales se necesitarán el modelo/versión Android del teléfono y una instalación autorizada de la APK. La conexión USB, su autorización de depuración o una instalación manual deben realizarse personalmente en el dispositivo.

## Pendientes antes de distribuir el producto

Crear el proyecto móvil cuando el usuario lo autorice, elegir identificador definitivo, preparar el inicio Google específico de Android y la validación de su audiencia en el backend, y crear/resguardar la clave de firma de distribución fuera de Git. La firma de desarrollo de la comprobación no sustituye esa clave.

No hace falta Google Play para una distribución privada por APK. No se creó cuenta de Play, no se activó facturación y no se publicaron recursos móviles.

## Entrega Windows y GitHub

La actualización automática a 1.3.1+6d653a7 terminó con código 0. EXE, DLL WPF y Core coinciden por SHA-256 con la publicación. El README contiene descripción actual, funciones, límites y descarga. El instalador se conserva en downloads/ con SHA256SUMS.txt, dentro del repositorio privado ya autorizado; no se creó una publicación pública.

La herramienta conectada de GitHub no ofrece subida de Releases. Se probó instalar GitHub CLI, pero Windows solicitó elevación; la ejecución de esa instalación se canceló y no se automatizó el diálogo de seguridad. El usuario cerró la solicitud residual al finalizar la preparación. Para publicar la descarga se utilizó el Git autenticado existente, sin extraer credenciales y sin necesidad de esa herramienta.

