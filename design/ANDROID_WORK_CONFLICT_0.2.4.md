# Android 0.2.4: conflictos tras importar desde Work

LiveSession comparaba literalmente JSON compacto del conector y JSON nativo indentado: el mismo contenido podía aparecer como una edición pendiente. La huella de guardado también debía conservar la representación recibida del servidor. El dispositivo podía mantener el hash de Drive anterior a la importación.

Se compara contenido JSON con JsonElement.DeepEquals y se conserva la representación de elementos sin cambios para sus huellas y envíos. Un conflicto ficticio se limpia al refrescar únicamente si todo el contenido activo coincide, sin descartar una operación válida en vuelo. Los conflictos con cambios diferentes conservan ambas versiones.

El guardado automático comprueba una revisión ya publicada mediante descarga íntegra y comparación del documento completo, incluidos perfiles y metadatos, antes de actualizar el recibo local. El botón explica los conflictos reales y conserva la recuperación con respaldo previo.

69 comprobaciones del cliente aprobadas, incluyendo formato diferente, huella idéntica, edición real y conflicto ficticio persistido. APK 0.2.4 (15) compilada con firma original; arm64/x64, mínimo Android 10 y alineación ZIP/ELF de 16 KB comprobadas. No hubo emuladores conectados ni se comprobó el teléfono del usuario. No se modificó el guion de producción. La publicación OTA se acredita separadamente con su recibo del servidor.
