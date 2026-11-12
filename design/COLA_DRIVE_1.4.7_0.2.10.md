# Cola de guardado de capítulos cerrados

Windows 1.4.7 · Android 0.2.10 (21). Ampliación de la primera sesión de fiabilidad.

## Comportamiento

- Un guardado local de un capítulo vinculado conserva un pendiente durable. La cola guarda referencias, autor, generación, reintentos y estado; no contiene credenciales ni otra copia del guion.
- Windows permite cerrar la pestaña tras guardar el editable y Word locales y dejar pendiente su publicación. El capítulo se procesa sin sustituir el guion activo. Un capítulo que se reabre durante el envío recupera su sesión en memoria.
- Android procesa capítulos anteriores mediante un documento y enlace colaborativo independientes. Reabrir uno cancela su tarea de fondo y espera su salida antes de cargar el archivo actual, evitando una apertura de una copia anterior al envío.
- Los pendientes sobreviven al reinicio y usan espera creciente entre reintentos. Una cuenta distinta no publica silenciosamente la cola de otro autor. El servidor sigue comprobando permisos por operación y proyecto.
- La publicación usa las bases colaborativas y los controles de revisión existentes. Un conflicto conserva el editable local y la revisión compartida y requiere comparación; pulsar reintentar no lo resuelve automáticamente.
- Solo un recibo Drive válido para el contenido completo confirma el guardado. Una respuesta anterior no retira una generación nueva del pendiente.
- Android ofrece **Inicio → Guardado en Drive**. Windows utiliza **Inicio → Sincronización**, que incluye los pendientes de capítulos cerrados.

## Límites

La cola funciona mientras el proceso de la aplicación está ejecutándose. Android puede suspenderlo o terminarlo en segundo plano; al volver, recupera la cola. No se ha añadido un servicio permanente, WorkManager ni garantía de transferencia con la aplicación cerrada. Al salir completamente de Windows se espera una transferencia en curso y se conserva la cola restante para la siguiente apertura. Drive sigue necesitando su autorización oficial vigente; no se omiten verificaciones de Google.

No se implementó todavía combinación selectiva de conflictos por campo o bloque, ni edición CRDT. Las pruebas automatizadas entre clientes no sustituyen una prueba física en los teléfonos del estudio.

## Correcciones encontradas

1. El guardado manual/al cerrar en Windows calculaba una huella a partir de la serialización nativa en vez de conservar la representación compartida de Work. Eso podía producir `shared_document_changed` sin una diferencia semántica. Ahora usa `LiveWireElements`, igual que el guardado automático.
2. Al trasladar una copia al destino local de producción se deben conservar también sus bases, recibos y marcadores. Se copian los sidecars de sincronización antes de cambiar la ruta registrada.
3. La comprobación inicial de permisos del cliente compartido rechazaba una sesión ya caducada sin invalidarla localmente. Ahora limpia esa sesión para permitir recuperar el acceso.
4. Se evita serializar un guion largo para generar el identificador de cada entrada en cola; se usa un token de generación. Las comprobaciones de contenido e integridad permanecen en el recibo y en el guardado. El descubrimiento se limita a cada diez segundos en Windows y cinco en Android, con activación inmediata al cerrar una pestaña Windows.

## Módulos

- `app/Core/PendingDriveQueue.cs`: cola durable, dueño, exclusión, reintentos y recibo.
- `app/ClosedDriveQueue.cs`, `AutomaticDriveSave.cs`, `DocumentTabs.cs`, `ProductionCopies.cs`, `ApiProduction.cs`: integración Windows.
- `app/Client/ClosedDrivePublisher.cs`, `LiveSession.cs`, `StudioClient.cs`, `StudioAccessSnapshot.cs`: publicación sin cambiar el documento activo, cancelación y comprobación de acceso.
- `app/Mobile/ClosedDriveQueue.cs`, `DriveQueuePage.cs`, `DriveAutosave.cs`, `WorkbenchPage.cs`: integración Android y consulta de pendientes.
- `app/Client.Tests/PendingDriveTests.cs`, `tools/ClosedQueueVerification`, `DriveAutosaveVerification.cs`: verificaciones.

No se añadieron dependencias ni se modificó el esquema de guiones, D1, permisos del estudio o código del backend de producción.

## Evidencia ejecutada

- Cliente compartido: 101 comprobaciones aprobadas, incluidas diez nuevas de cola: reinicio, capítulo activo, cuenta distinta, recibo ausente, conflicto, generación nueva, exclusión, identidad alterada, estado dañado y documento ausente.
- Integración local con Worker y Durable Object reales: doce comprobaciones aprobadas. Dos clientes y Work por MCP modifican bloques distintos; el capítulo cerrado recupera los tres cambios, mantiene la autoría y entrega editable y DOCX. También se verifican un conflicto real, rol lector, sesión caducada y cancelación al reabrir.
- Windows WPF: ocho comprobaciones aprobadas, incluido cierre de pestaña con cola, publicación del capítulo cerrado y conservación de la pestaña activa.

El servidor de integración atiende únicamente loopback con identidades y credenciales ficticias y Google/Drive simulados. No se editaron capítulos de producción. Un primer ensayo tenía un fallo en la serialización de los argumentos MCP de prueba; otro omitía capturar la base de edición. Se corrigieron los verificadores y se repitieron. La prueba nativa posterior descubrió y verificó la corrección real de la huella de Work descrita arriba; los resultados fallidos no se cuentan como aprobados.

También pasaron las 126 comprobaciones existentes del núcleo. Total: **247 comprobaciones** entre núcleo, cliente, integración entre tres participantes y WPF.

La APK Release se instaló como actualización y abrió una biblioteca utilizable en el emulador Android 10. El primer `am start -W` agotó su espera durante el arranque frío del emulador; se comprobó después el proceso vivo, la biblioteca por accesibilidad, la captura y la ausencia de errores en el búfer de caídas. Se verificaron ARM64/x86_64, mínimo API 29, objetivo 36, certificado original y alineación ZIP/ELF de 16 KiB. No es una medición de rendimiento en un teléfono físico.

## Distribución comprobada

Ambos paquetes están publicados en R2 privado y activos en el canal estable, con descarga autenticada completa comprobada:

| Plataforma | Release | Tamaño | SHA-256 |
| --- | --- | --- | --- |
| Windows 1.4.7 | `7b0873cf-c43b-4f02-a072-83cc3db9f3f1` | 74.957.333 bytes | `5de11c199f3e439657d969156ca04ed45fffea6d333a795168642301174c7034` |
| Android 0.2.10 (21) | `0be78231-f0ea-401f-bb5c-7e24a21e2420` | 65.033.650 bytes | `90046762fe3d23820724e892b892bcd47f1aaccdc6200cd14c0b8ef08affa3bd` |

Windows verifica además el manifiesto firmado. Cuando el editor del usuario ya estaba cerrado, se ejecutó el ensayo aislado de OTA real **1.4.6 → 1.4.7**: el auxiliar registró PASS, el ejecutable instalado confirmó 1.4.7.0 y el editor volvió a iniciarse. Se conservan el inicio y el resultado en la evidencia local. El ensayo anterior 1.4.5 → 1.4.6 sigue documentado en `WINDOWS_OTA.md`.

![Biblioteca de la APK Release en emulador](evidence-closed-queue/android-biblioteca.png)

![Recibo Drive en la prueba nativa de Windows](evidence-closed-queue/windows-guardado.png)
