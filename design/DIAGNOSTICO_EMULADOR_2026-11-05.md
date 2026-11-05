# Reintento del emulador Android — 5 de noviembre de 2026

## Actualización posterior: aceleración habilitada y pruebas completadas

El propietario habilitó SVM y Windows Hypervisor Platform. `emulator -accel-check` confirmó WHPX disponible (código 0). Arrancaron AVD Android 10/API 29 y Android 16/API 36 con aceleración y ADB. Se reprodujo el cierre del APK 0.1.0 y se verificó su corrección en el APK Release 0.1.1 en ambos sistemas. Véanse [la evidencia nativa y sus límites](ANDROID_PRIVADO_0.1.1.md).

Los apartados siguientes conservan el diagnóstico previo a esa intervención; la ausencia de dispositivos y el bloqueo de arranque descritos abajo ya no son el estado actual.

## Resultado

No se consiguió iniciar Android ni instalar la APK en un dispositivo emulado. Los fallos ocurren en QEMU antes de cargar el sistema; esta prueba no ejecutó el código de Infinity Script. La APK distribuida y los documentos de producción permanecen sin cambios.

## Evidencia comprobada en esta PC

- CPU: AMD Ryzen 5 2600; placa ASUS ROG STRIX B450-F GAMING.
- `Win32_Processor.VirtualizationFirmwareEnabled=False`.
- `Win32_ComputerSystem.HypervisorPresent=False`.
- `HypervisorPlatform`, `VirtualMachinePlatform` y `Microsoft-Hyper-V-All`: `InstallState=2` (desactivadas).
- `emulator -accel-check`: código 6, sin controlador de hipervisor del emulador.
- Aproximadamente 18 GB de RAM y memoria comprometible disponibles al comprobar; más de 140 GB de disco libre.
- El registro Aplicación de Windows confirma fallos de `crashpad_handler.exe` con `0x80000003`, y fallos de QEMU con `0xc0000005`.

La ausencia de aceleración está confirmada. No se demuestra que sea la causa única de la excepción de acceso a memoria; los intentos por software tampoco lograron sortearla.

## Intentos

1. AVD nuevo `InfinityScriptSoftware`, API 29 Google APIs x86-64, en un directorio propio de Infinity Brothers fuera del AVD anterior. Una CPU, arranque frío, sin snapshots, 720×1280.
2. Emulador 37.2.13: SwiftShader, Vulkan desactivado, ejecución sin ventana y variante de ventana oculta. Sin arranque de Android.
3. `-crash-report-mode disabled` evitó que el registrador de fallos ocultase el error principal: QEMU terminó con acceso a memoria inválido.
4. Se descargó el emulador oficial estable 36.3.10, build 14472402, en una carpeta aparte. El tamaño del ZIP coincidió con los 447 454 873 bytes publicados en el archivo oficial. No se reemplazó el SDK actual.
5. Emulador 36.3.10: SwiftShader indirecto y renderizador de la GPU del host, sin Vulkan; CPU por defecto, `max` y `qemu64`; prueba explícita con TCG en un hilo. Persistió `0xc0000005`.
6. Para revelar el error de QEMU en la versión anterior se utilizó `ANDROID_EMU_DISABLE_CRASHHANDLER=1` únicamente en el proceso de prueba. No se leyeron claves de gRPC ni se desactivó su autenticación.
7. Se instaló la imagen Google APIs API 29 x86 y se creó `InfinityScriptSoftware32`. Tampoco arrancó. Esta es una imagen de espacio de usuario de 32 bits; incluye kernel de 64 bits y no constituye una prueba independiente de todo el motor QEMU de 64 bits.

La alternativa ARM64 solicitó una licencia distinta del SDK; el instalador no la aceptó ni instaló esa imagen. No se usaron servicios externos de emulación ni se subió la APK a terceros para estas pruebas.

## Estado al terminar

ADB no enumera dispositivos; no quedan procesos QEMU de estos intentos en ejecución. No se reinició la PC, no se modificó BIOS, no se habilitaron características de Windows ni se instaló un hipervisor.

Herramientas de prueba conservadas en `%LOCALAPPDATA%/InfinityBrothersScriptEditor/EmulatorTools/36.3.10`. AVD nuevos en `%LOCALAPPDATA%/InfinityBrothersScriptEditor/Emulator`. Registros locales en `outputs/cheatguys-script/android-emulator-*.log`, fuera de Git.

## Siguiente paso con intervención del propietario

Probar la ruta acelerada requiere habilitar virtualización AMD/SVM en el firmware y un hipervisor compatible de Windows. Se recomienda Windows Hypervisor Platform según la documentación de Android y Microsoft.

En la placa ASUS identificada, la ruta documentada es: reiniciar, entrar a BIOS con Supr/Del, modo avanzado F7, `Advanced → CPU Configuration → SVM Mode → Enabled`, guardar y reiniciar. La ubicación exacta puede variar con la versión de BIOS. Después, habilitar **Plataforma de hipervisor de Windows** en las características de Windows y completar el reinicio que solicite. Esta configuración aún no se ha realizado.

Tras esos pasos: comprobar de nuevo firmware/hipervisor, ejecutar `emulator -accel-check`, arrancar el AVD con aceleración y solo entonces instalar la APK y verificar editor, teclado, fichas y guardado con capturas reales.

Fuentes primarias consultadas:

- [ASUS: habilitar virtualización en BIOS](https://www.asus.com/us/support/faq/1045141/).
- [Manual oficial ROG STRIX B450-F GAMING, apartado SVM](https://dlcdnets.asus.com/pub/ASUS/mb/SocketAM4/ROG_STRIX_B450_F_GAMING/E14401_ROG_STRIX_B450-F_GAMING_UM_WEB.pdf).
- [Android: aceleración del emulador](https://developer.android.com/studio/run/emulator-acceleration).
- [Microsoft: aceleración de Android para MAUI](https://learn.microsoft.com/dotnet/maui/android/emulator/hardware-acceleration).
- [Android: archivo oficial de versiones](https://developer.android.com/studio/emulator_archive).
