# Resolución selectiva de conflictos

Windows 1.4.8 y Android 0.2.11 (22).

La comparación permite elegir local o compartida por bloque, encabezado, metadatos y estructura. Exige una elección explícita para cada diferencia. La estructura se elige como una unidad: no se permiten combinaciones que dejen fuera un bloque seleccionado o requieran elementos inexistentes. Los IDs se conservan.

Las bases anteriores se capturan al comenzar una edición y se conservan en el sidecar colaborativo. Se muestran junto a local y compartida; en cambios antiguos sin base almacenada se indica que no está disponible, sin inventarla. La base se actualiza cuando una confirmación acepta una edición y hay pulsaciones posteriores todavía pendientes.

Ambas versiones se respaldan antes de aplicar. La selección se invalida si cambia la revisión local o la remota mientras está abierta. La resolución usa las revisiones compartidas actuales para una nueva propuesta atribuida a la cuenta autenticada; el servidor puede rechazarla si vuelve a cambiar el guion. Se mantienen los indicadores separados de colaboración y Drive. No hay fusión automática por carácter ni por campos de un mismo bloque.

Módulos: `SelectiveResolution.cs`, `SyncReview.cs`, `NativeCollaboration.cs`, `LiveSession.cs`, `ConflictReviewWindow.cs`, `ConflictReviewPage.cs`.

Verificación: 109 comprobaciones del cliente aprobadas, incluidas ocho nuevas: combinación, identidad, base visible y persistente, selección obligatoria, revisión obsoleta, estructura incompatible, escena nueva y propuesta pendiente. Windows compilado sin errores. La validación visual interactiva y las mediciones en teléfonos físicos no se sustituyen por estas pruebas. No se modificó el backend, su esquema ni capítulos de producción.

Distribución: ambos paquetes publicados en el canal OTA estable de R2 privado; descargas completas verificadas por tamaño y SHA-256, y manifiesto Windows firmado. APK con certificado original, ARM64/x86_64 y alineación de 16 KiB; instalada sobre la versión anterior y biblioteca utilizable comprobada en emulador Android 10. Núcleo: 126 pruebas aprobadas; cliente: 109. Total 235 comprobaciones. No se instaló la nueva versión sobre el editor Windows abierto del usuario.

