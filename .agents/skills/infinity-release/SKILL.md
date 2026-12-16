---
name: infinity-release
description: Prepara, publica cuando se solicita y comprueba actualizaciones OTA de Infinity Script para Windows y Android. Usar para empaquetado, publicación de canal y diagnóstico de actualizaciones.
---

Parte de la raíz de Infinity Script. Identifica plataforma y versión del canal y verifica que la nueva sea superior. Usa salidas nuevas para distinguir los artefactos que acabas de construir. No incluyas material de firma en ZIP de soporte.

1. **Windows.** Revisa app/CheatGuys.Script.csproj e installer.iss. Ejecuta `tools/Build-WindowsOta.ps1 -Version X.Y.Z` con el SDK y el compilador Inno que espera el script. Comprueba ProductVersion y arquitectura. Calcula tamaño y SHA-256 del instalador final.
2. **Android.** Revisa ApplicationDisplayVersion y ApplicationVersion en app/Mobile/InfinityScript.Mobile.csproj. Para una actualización existente, confirma que están disponibles el almacén de firma original y su protección local antes de ejecutar tools/Build-AndroidPrivate.ps1 -OutputDirectory. Si falta la firma histórica, limita la entrega a preparación sin reemplazarla. Comprueba el APK con apksigner y compara el certificado con la última versión aceptada.
3. **Publicación solicitada.** Reutiliza el flujo de R2 privado y los operadores en tools/WindowsReleaseOperator y tools/AndroidReleaseOperator. Lee sus argumentos en Program.cs y los manifiestos de la entrega anterior. Windows firma el manifiesto; Android valida el certificado del APK. Ejecuta la publicación usando la sesión autorizada y verifica por la ruta normal del actualizador. No cambies D1 directamente para simular publicación.
4. **Recibo.** Descarga el paquete publicado a una carpeta nueva y compara versión, tamaño y SHA-256 con el artefacto construido. Guarda identificador de release y resultado de firma, sin credenciales. Distingue paquete preparado, publicado y descargado/verificado. Si solo se pidió preparar, termina en el artefacto local y deja sus datos de comprobación.
