# Pruebas de conflictos y recuperación

11 de noviembre de 2026. Windows 1.4.9; Android 0.2.12 (23).

## Resultados ejecutados

| Área | Resultado |
| --- | --- |
| Cliente compartido | 113 comprobaciones aprobadas. Incluye pérdida de transporte al enviar, operación pendiente persistida con el mismo ID al reiniciar, revisión remota nueva y fallo de escritura local. |
| Ventana WPF real | 8 comprobaciones aprobadas: selección incompleta, cancelación, aplicación, dos respaldos legibles, identidad, formato de Work, permisos y respuesta 401 tardía. |
| Android QA en emulador Android 10 | 5 comprobaciones por accesibilidad y lectura de archivos: base/local/compartida, selección incompleta, aplicar compartida, dos respaldos, cancelar sin modificar el documento. |
| Integración con Worker/DO local y Drive simulado | 12 comprobaciones aprobadas entre dos clientes y Work por MCP. Conservación de cambios, autoría, editable/Word, conflicto real, lector, sesión caducada y reapertura. |

Total: **138 comprobaciones**, además de compilación y comprobación de paquetes. Los guiones son muestras técnicas aisladas; no se fabricaron cambios en capítulos de producción. La APK QA tiene otro identificador y no comparte datos ni credenciales con la aplicación normal.

En Windows se inspeccionó una captura real de la comparación a 620 × 450 con texto de 60 líneas: el contenido queda desplazable y las acciones permanecen visibles. No equivale a probar el escalado real del sistema a 150–200 %.

## Correcciones

1. Windows cerraba la comparación tras elegir una combinación incompatible, perdiendo el contexto de selección. Ahora valida dentro de la ventana y muestra el motivo sin cerrarla. La selección incompleta también se informa dentro de la pantalla.
2. Si fallaba el guardado al reemplazar el documento Android, la referencia en memoria podía quedar sustituida. `DocumentWorkspace.ReplaceRemote` restaura el documento y el estado Dirty anteriores si falla Flush; solo vacía deshacer/rehacer después del guardado correcto. Windows también restaura la referencia anterior cuando SaveSession informa del fallo. Los respaldos siguen disponibles.
3. Se aplicó el tema oscuro existente a la ventana de comparación WPF.

## Fallos de los verificadores y entorno

El primer ensayo de desconexión intentaba enviar sin haber establecido Ready; se corrigió para aceptar antes una instantánea de ensayo. El verificador WPF anterior pulsaba aplicar sin seleccionar la nueva opción obligatoria; se actualizó.

En Android fue necesario esperar la navegación y la escritura asíncronas. Un volcado fallido de accesibilidad podía dejar un XML anterior: el verificador elimina su archivo de salida propio antes de cada intento y exige una captura fresca. Los intentos fallidos no se cuentan como aprobados.

El Worker de ensayo produjo un error interno al usar un directorio de persistencia largo. Al repetir con una ruta temporal corta y una base nueva, la integración completa pasó. No se modificó el backend de producción para resolver un problema del entorno de pruebas.

## Distribución

R2 privado, canal estable. Las descargas completas autenticadas quedaron verificadas:

- Windows: release `ca30b292-6604-4e50-9f60-5e21b813b2b3`, 74.967.610 bytes, SHA-256 `f6686a2c604ed6a1543fdd055d1e705d822f57b523bbc3bc4a2efea839ac56a3`. Manifiesto firmado verificado.
- Android: release `d1a1aac3-fffe-4ef2-b4aa-1c00e2a263a1`, 65.037.746 bytes, SHA-256 `31f1ef47e07595f9b8e5a1cd1f5b21848368301c3177338a621b49b4c752ea5f`. Certificado original, ARM64/x86_64, mínimo API 29, objetivo 36, alineación ZIP/ELF de 16 KiB.

## Límites pendientes

No se probaron teléfonos físicos, tablet, teclado/IME real, escalado Windows 150–200 % ni cortes de energía entre dos escrituras distintas del proceso de resolución. El ensayo de envío interrumpido valida persistencia y reintento del cliente; no simula todos los comportamientos de una red móvil. No se interrumpió la aplicación Windows abierta del usuario para instalar la corrección.

![Windows con texto largo en ventana estrecha](evidence-conflict-qa/windows.png)

![Comparación Android QA](evidence-conflict-qa/android.png)

La APK Release 0.2.12 también se instaló sobre la anterior y abrió la biblioteca en el emulador Android 10; el proceso permaneció activo y el búfer de caídas no mostró un cierre de la aplicación.

