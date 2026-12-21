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

read_script devuelve escenas paginadas, claves/revisiones de bloque y fingerprint. No reconstruyas un guion grande solo con la primera página. En MCP 1.20.0, script_outline y read_script admiten includeMetadata. Para sustituir un capítulo desde un maestro Markdown aprobado usa import_script_markdown con las bases vigentes del índice y el texto literal. Ante ambiguous_speakers, revisa los candidatos y reintenta con speakerMap. Para Word, preview_script_revision e import_script_revision completan los campos ausentes de identidad y bloque. En preview_script_patch, format=summary emite un recibo válido solo para esa previa. Para auditar los registros usa el mismo previewId y format=entries. Si una escritura ya quedó registrada pero guardadoDrive es falso, usa save_script. El comando edit_script_blocks cambia solo los campos permitidos de los bloques leídos.

`edit_scene_heading` cambia `Heading` y limpia `SourceHeading`, sin cambiar IDs ni bloques. Envía el `sceneId`, su `base` y los `expectedHash`/`expectedFingerprint` leídos. Un conflicto exige releer; no reemplaces esas bases por valores inventados.

`studio_episodes` devuelve `revisionDriveDisponible` para distinguir la existencia de una pareja publicada de la sincronización actual. Su `guardadoDrive=null` no es éxito ni conflicto: usa `read_script`/`save_script` para confirmar. Los errores MCP añaden `correlationId`, `stage` y `nextAction`; comparte esos datos de diagnóstico sin incluir tokens ni texto privado.

## Formato y exportación

Tipos nativos de bloque: Action, Dialogue, Hud, Subjective, Screen, ObjectText, Sound, Note, Imported, Transition, SequenceStart, SequenceEnd, Camera, SecondaryHeading, Intercut, Montage, Flashback, ReturnToPresent, InsertShot. Conserva Cue, SpeakerCue y ExportStyle cuando correspondan; no elimines metadatos desconocidos de una revisión existente sin comprobar su función.

El servidor devuelve los enlaces de editable/Word. La generación Word del backend utiliza el formato de producción existente. Cuando se prepare un Word fuera del servidor, valida la maquetación con las herramientas de documentos y deja clara la diferencia entre entrega local y publicación registrada.

## Catálogo de producción (desde MCP 1.15; vigente en 1.20.0)

| Operación | Contrato |
| --- | --- |
| `project_characters` | Requiere `scripts:read` y acceso a la producción. Lista resúmenes por ID y revisión. Continúa con `after=next` o pide una ficha completa con `characterId`. Filtra con `classification` y `status=active|archived|all` en los listados. |
| `put_project_character` | Requiere `scripts:write` y permiso efectivo de edición del proyecto. `profile.Id` identifica la misma ficha en todas las operaciones. `expectedRevision=0` crea y una revisión positiva actualiza. El MCP conserva los campos omitidos y combina las claves de `ProfileFields`. `dossier` ofrece los campos de la ficha por nombre y conserva los valores omitidos. |
| `manage_project_characters` | Requiere `scripts:write` y edición efectiva del proyecto. Recibe `projectId`, `characterId`, `expectedRevision` y `action`. La acción `classify` requiere además `classification`. La clasificación Incidental retira la ficha del reparto activo y conserva su historial para mantenimiento. `delete` archiva la ficha y `restore` vuelve a activarla. |
| `recover_project_characters` | Requiere `scripts:write` y administración. Usa `projectId`, `documentId`, `expectedHash`, los `characterIds` aprobados y `apply=false` en la previsualización. Aplicar agrega los faltantes. `different_revision` conserva la ficha existente. |
| `create_script` | Vincula los bloques a las fichas del mismo proyecto mediante `CharacterId`. La ficha compartida permanece en el catálogo de producción. |

La ficha de producción se consulta desde todos los capítulos por su ID. Las ediciones del catálogo guardan una revisión de la ficha sin volver a publicar los episodios. Los CGS existentes conservan sus datos históricos. `character_revision_changed` requiere releer la ficha antes de editar de nuevo. `character_recovery_basis_changed` requiere verificar de nuevo el hash de la fuente. Los IDs incidentales se guardan en el diálogo. Usa `assign_speaker` para un bloque existente o `add_script_incidental` con `dialogue` para añadir uno al final de la escena.

Una ficha archivada conserva el ID, la revisión, el perfil y el historial. Queda fuera del reparto activo y de la incorporación automática en guiones nuevos. Una publicación o recuperación histórica no la restaura. Las copias de los perfiles dentro de guiones ya existentes mantienen sus referencias y datos.

### Editar las secciones de la ficha

Lee la ficha con `project_characters(projectId, characterId)` y usa la revisión devuelta. Ejemplo de argumentos para `put_project_character`:

```json
{
  "projectId": "11111111-1111-4111-8111-111111111111",
  "expectedRevision": 3,
  "profile": {"Id": "personaje-de-ensayo"},
  "dossier": {
    "voice": "Frases breves y pausadas.",
    "personality": "Prefiere observar antes de actuar.",
    "motivation": "Encontrar la salida.",
    "continuity": "Conserva el cuaderno después del encuentro."
  }
}
```

`get_script_schema` enumera las claves. Un valor omitido conserva el campo. Una cadena vacía guarda un texto vacío. `null` elimina la versión editable y permite que el lector muestre su referencia, si existe. En `notes`, `null` vacía las notas. Edita un campo una sola vez por solicitud, mediante `dossier` o su campo equivalente en `profile`.

Para cambiar el personaje de un parlamento usa `assign_speaker` o una reasignación estructural. Si la ficha necesita cambios, edita la del catálogo de producción con `put_project_character`.

### Simulación reutilizable de Markdown

1. Consulta `script_outline` con `includeMetadata: true`. Para simular en `import_script_markdown`, envía el maestro aprobado una sola vez junto con las bases vigentes, `dryRun: true` y `reusePreview: true`. Conserva el `previewId` y revisa conteos, advertencias y hablantes. Esta opción guarda temporalmente el maestro y la conversión en la sala privada durante 30 minutos. Admite cuatro previas activas por cuenta y capítulo.
2. Si hay ambigüedades, confirma las fichas con el autor. Envía a la misma herramienta solo projectId, documentId, previewId, un requestId nuevo, `dryRun: true` y speakerMap. La nueva previa sustituye a la anterior. Revisa su resultado.
3. Con autorización y `readyToImport: true`, confirma enviando solo projectId, documentId, el último previewId y otro requestId UUID. No repitas el Markdown. Si se pierde una respuesta reintenta esa operación con los mismos argumentos y UUID. Ante una previa vencida o cambios del catálogo, documento o workflow, relee y vuelve a simular. Si el registro se completó y falta Drive, usa `save_script`.

La simulación con solo `dryRun: true` sigue disponible, pero no devuelve un `previewId` confirmable. Si `workflowVersion` es nulo, omite `expectedWorkflowVersion`.

| Error de `import_script_markdown` | Acción |
| --- | --- |
| `ambiguous_speakers` | Revisa los candidatos con el autor y reintenta con `speakerMap` (sobre la previa, sin reenviar el maestro) |
| `invalid_speaker_map` | Comprueba los ID de ficha con `project_characters` |
| `preview_missing_or_expired` | Relee las bases con `script_outline` y vuelve a simular |
| `preview_integrity_failed` | Descarta la previa y vuelve a simular |
| `preview_catalog_changed` | Revisa las fichas y vuelve a simular |
| `preview_basis_changed`, `document_changed_read_again`, `revision_conflict_read_again` | Relee el documento y compara antes de volver a simular |
| `preview_already_applied` | Consulta `script_request_status` con el requestId original; no confirmes otra vez |
| `preview_not_ready` | Resuelve las incidencias de la previa (p. ej., ambigüedades) |
| `too_many_active_previews` | Reutiliza la previa vigente o espera su caducidad (30 min) |
| `operation_id_reused` | El UUID ya se usó con otros argumentos: comprueba la operación original |
