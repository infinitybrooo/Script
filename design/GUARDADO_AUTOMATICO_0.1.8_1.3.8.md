# Guardado automático en Drive — Android 0.1.8 / Windows 1.3.8

## Comportamiento

Para guiones ya vinculados al estudio, ambas aplicaciones intentan publicar el editable CGS y su Word después de 5 segundos sin escribir. Si se sigue escribiendo, se intenta publicar al llegar a 30 segundos desde el primer cambio pendiente. El intervalo programa un intento: la confirmación depende de la conexión, los permisos, la sesión y la respuesta de Drive.

Al salir del guion en Android, volver a la biblioteca o abrir otro documento se espera el guardado. Si no se confirma, se ofrece seguir editando o continuar con la copia local conservada. Windows espera las subidas pendientes antes de cerrar la pestaña y mantiene abierto el guion cuando falla la confirmación. Android intenta guardar también al pasar a segundo plano y al reanudar la aplicación. Un cierre forzado del proceso o una pérdida de internet no permiten garantizar una subida; la copia local sigue disponible.

El guardado manual continúa disponible como **Guardar en Drive ahora**, en el historial del guion. Los documentos independientes permanecen locales hasta que se elige su proyecto de destino.

## Confirmación visible

- `Guardando en Drive…`: subida en curso.
- `✓ Guardado en Drive · HH:mm:ss`: respuesta confirmada del servidor; la hora corresponde a la revisión guardada.
- `Cambios por guardar · último Drive…`: existen cambios posteriores a esa revisión.
- `Drive pendiente · …`: conexión, sesión, conflicto u otro fallo por resolver.

El estado aparece en el editor y el historial. En Android también se muestra en la tarjeta de continuación de la biblioteca. Se eliminó el texto fijo «Drive por publicar», que podía permanecer incluso después de una subida correcta. Un acuse de colaboración por WebSocket no cuenta como guardado en Drive.

## Integridad y colaboración

El cliente toma una copia del documento para cada subida. Un recibo tardío confirma esa copia y conserva como pendientes las ediciones posteriores. Solo se ejecuta una subida por documento; los fallos se reintentan con esperas de 5 a 60 segundos.

El servidor conserva el bloqueo por documento y la comparación de versiones de los clientes anteriores. Los clientes nuevos pueden avanzar una base de Drive antigua únicamente si el CGS enviado coincide con los elementos actuales de la sala compartida. La comprobación incluye el contenido enviado, la identidad del documento, el permiso de edición y la huella compartida. Una huella válida acompañada de contenido alterado se rechaza.

El recibo compartido se registra y difunde después de completar CGS, Word y el registro de la revisión. No se publica una pareja incompleta como guardada. Las revisiones se conservan en el árbol existente `Producción Script Editor / Temporada NN / Guiones editables / identificador__huella`. Los Word originales permanecen fuera de ese árbol.

La colaboración sigue coordinando elementos del guion en tiempo real; Drive conserva las entregas CGS/Word. No se cambió el motor a un CRDT ni se añadieron cursores remotos.

## Archivos principales

- `app/Core/DriveSaveState.cs`: tiempos, reintentos, cambios pendientes y confirmación.
- `app/Mobile/DriveAutosave.cs`: guardado, salida y estado móvil.
- `app/AutomaticDriveSave.cs`: guardado de las pestañas Windows.
- `app/Client/LiveSession.cs`, `app/NativeCollaboration.cs`: recibos compartidos y reconexión.
- `backend/src/drive-checkpoint.ts`, `script-room.ts`, `document-sync.ts`: verificación del documento y recibos de Drive.

No se instalaron nuevas dependencias ni se ejecutaron migraciones D1. La sala crea una tabla adicional de recibos en su propio SQLite. El Worker exclusivo del editor se actualizó a `a82ce68d-9e1c-4328-9a39-fa36ad1c53ad`.

## Verificaciones ejecutadas

- 105 comprobaciones del núcleo y 59 del cliente compartido: correctas. Incluyen pausa de 5 segundos, límite de 30 segundos, reintento, exclusión de subidas simultáneas y confirmación tardía.
- TypeScript y 57 pruebas del backend: correctas.
- 7 comprobaciones con workerd, D1 y Durable Objects reales locales y Google API simulada: WebSocket, fallo del segundo archivo sin recibo, RPC, descarga con SHA-256, rechazo de contenido alterado y actualización segura desde una base antigua. El Word de esta prueba del servidor es un archivo técnico simulado; el cliente compartido prueba aparte la estructura DOCX.
- Compilaciones Release Windows y Android correctas; firma Android original comprobada.
- Regresión nativa de recuperación y biblioteca Windows: 16 comprobaciones correctas. Regresión de presentación y carga: correcta.
- Observación del editor Windows instalado con sesión real: indicador de Drive confirmado visible y cierre de la pestaña CheatLeader! completado. No se editó su contenido durante esta comprobación.
- Instalación como actualización, arranque y biblioteca de la APK en emuladores Android 10 / API 29 y Android 16 / API 36: correctos. El primer intento API 36 encontró un ANR de System UI; se recuperó el emulador y la repetición pasó sin errores de la aplicación.
- Publicación OTA privada R2 y descarga completa autenticada verificadas: `6dd6dc38-875d-4205-810e-49e5f99b404d`.
- Copia APK subida y verificada por metadatos en el Drive oficial: [Android 0.1.8](https://drive.google.com/file/d/14OgYhKXTka9BT5ymCeKzuu-T2W83vkt3/view).

### Límites de las comprobaciones

La revisión automática bloqueó el arranque de `--verify-drive-autosave` con cuentas ficticias locales, sin un motivo detallado. Sus cinco comprobaciones específicas de Windows quedaron sin ejecutar; no se cuentan como aprobadas. Las demás pruebas nativas y la observación con sesión real sí se realizaron. No se repitió una sesión simultánea entre dos teléfonos físicos ni una medición de los intervalos sobre un teléfono real.

La autorización de Drive del estudio sigue dependiendo del consentimiento OAuth existente. Si Google exige renovarlo, la aplicación conserva los cambios y muestra el estado pendiente. No guarda en un Drive personal ni requiere Drive para escritorio.

## Artefacto Android

- Paquete: `studio.infinitybrothers.script`; versión `0.1.8`; código `9`.
- Tamaño: `64612888` bytes.
- SHA-256: `b8fc31fd96d33196ec89d5450d1ade67aef516fcb24d6ae1da28a7ff2839b4a7`.
- Certificado: `5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218`.
- R2 privado, servido mediante Worker autenticado; Drive contiene una copia de entrega.
