# Conector y recuperación

MCP: `https://infinity-script-api-staging.ramonhern11.workers.dev/mcp`.

El complemento aplica los mismos roles y permisos del estudio. El usuario inicia sesión con su cuenta autorizada; el Drive central lo administra la cuenta oficial. Ninguna herramienta necesita credenciales pegadas en el chat.

## Qué significa cada estado

- `studio_status.account`: cuenta y rol actuales. Para administradores, `drive` comprueba la conexión central; para otros roles puede indicar que se necesita un administrador.
- `drive_reauthorization_required`: Google pide renovar Drive del estudio. No es un conflicto entre capítulos ni motivo para cerrar la sesión del colaborador.
- `drive_temporarily_unavailable`: fallo temporal de red/Google. Conserva el cambio registrado y reintenta el guardado.
- `document_conflict`, revisión o fingerprint obsoletos: vuelve a leer y comparar. No fuerces otra base ni borres la versión local.
- `guardadoDrive=false`: no presentes el archivo como publicado aunque exista en la colaboración.

## Reintentos

Conserva el mismo requestId y contenido al reintentar una creación o edición cuyo resultado se perdió. Cambiar el UUID crearía otra operación lógica. Consulta primero `script_request_status(projectId, documentId, requestId)`: busca solicitudes propias en todo el historial durable, no solo los últimos 100 cambios. Si confirma `changeRegistered=true`, completa con `save_script`; `hash` y `guardadoDrive=null` en esa consulta no confirman la publicación de esa solicitud. Si no hay registro, relee antes de reintentar los mismos argumentos y UUID. Ante 429 respeta la espera; no cambies de identidad ni generes otra operación para eludir el límite.

read_script devuelve escenas paginadas, claves/revisiones de bloque y fingerprint. No reconstruyas un guion grande solo con la primera página. import_script_revision reemplaza el contenido completo aprobado; edit_script_blocks cambia solo los campos permitidos de los bloques leídos.

`edit_scene_heading` cambia `Heading` y limpia `SourceHeading`, sin cambiar IDs ni bloques. Envía el `sceneId`, su `base` y los `expectedHash`/`expectedFingerprint` leídos. Un conflicto exige releer; no reemplaces esas bases por valores inventados.

`studio_episodes` devuelve `revisionDriveDisponible` para distinguir la existencia de una pareja publicada de la sincronización actual. Su `guardadoDrive=null` no es éxito ni conflicto: usa `read_script`/`save_script` para confirmar. Los errores MCP añaden `correlationId`, `stage` y `nextAction`; comparte esos datos de diagnóstico sin incluir tokens ni texto privado.

## Formato y exportación

Tipos nativos de bloque: Action, Dialogue, Hud, Subjective, Screen, ObjectText, Sound, Note, Imported, Transition, SequenceStart, SequenceEnd, Camera. Conserva Cue, SpeakerCue y ExportStyle cuando correspondan; no elimines metadatos desconocidos de una revisión existente sin comprobar su función.

El servidor devuelve los enlaces de editable/Word. La generación Word del backend utiliza el formato de producción existente. Cuando se prepare un Word fuera del servidor, valida la maquetación con las herramientas de documentos y deja clara la diferencia entre entrega local y publicación registrada.
