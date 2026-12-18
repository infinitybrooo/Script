# Edición estructural de Infinity Script MCP

El servidor presenta el catálogo nuevo en `initialize` y `tools/list`. La edición usa la sala colaborativa del documento y publica la pareja oficial `.cgs.json` y `.docx` con el mecanismo de Drive existente.

## Lectura e informes en MCP 1.18.0

El catálogo de 58 herramientas incorpora tres consultas de solo lectura con `scripts:read`.

- `read_script_page(projectId, documentId, startScene?, sceneCount?, cursor?)` lee de una a cinco escenas. Conserva el rango y pasa `nextCursor` como `cursor` hasta recibir nulo. Concatena los fragmentos de cada registro hasta `last` y decodifica el JSON. Si cambia la revisión, reinicia la lectura.
- `character_usage_report(projectId, season, cursor?)` devuelve cifras y fuentes por episodio. Sigue `next` como `cursor` hasta que sea nulo, incluso con páginas vacías. Suma por `characterId` exacto, separa los personajes locales por documento e informa de cada omisión de `skipped` y su motivo. Los totales con omisiones son parciales.
- `production_change_report(projectId, documentId, from, to, characterId?, cursor?, summary?)` compara dos hitos. Pide primero `summary:true` sin `cursor`. Devuelve en una página `total`, `facts`, `suggestions`, `characters` (characterId y count), `scenes` (number y count) y las mismas fuentes sin texto. Los traslados cuentan en ambas escenas. Se omiten primero las escenas con menos cambios y `omittedScenes` indica cuántas faltan. Si el reparto solo ya excede 9.900 bytes, filtra por personaje. Para el detalle omite summary. Usa `characterId` para limitar el informe a un personaje de cualquiera de las dos revisiones. El bloque posterior contiene los campos de interpretación y el anterior solo los que cambiaron. Una baja conserva todos los campos anteriores. Mantén el mismo filtro, conserva el orden de los hitos y sigue `next` como `cursor` hasta recibir nulo. Si una fila viene en fragmentos, concatena `fragment` hasta `last` y decodifica el JSON. Cita los ID y huellas de las fuentes. Distingue los cambios observados de las sugerencias. «Regrabación sin confirmar» no acredita una toma.

## Revisiones y observaciones del guion compartido

El candidato MCP 1.16.0 agrega cinco operaciones. Comprueba la disponibilidad con `tools/list`. El servidor nativo expone las mismas acciones mediante POST en `/v1/projects/{projectId}/documents/{documentId}/workflow/reviews`. La sala almacena hitos, fragmentos de instantánea, observaciones y eventos de forma aislada por documento. Estas acciones no publican archivos ni modifican el historial literario.

| Herramienta | Acción nativa | Alcance OAuth | Datos |
|---|---|---|---|
| `script_review_board` | `list` | scripts:read | Devuelve hitos, observaciones, permisos, fingerprint y workflowVersion. |
| `compare_script_revisions` | `compare` | scripts:read | from y to identifican los hitos. Devuelve escenas y categorías de cambio. |
| `name_script_revision` | `name` | scripts:write | name de hasta 100 caracteres. |
| `add_scene_note` | `add` | scripts:comment | sceneId y text de hasta 1500 caracteres. blockId y assignee son opcionales. |
| `update_scene_note` | `update` | scripts:comment | noteId, expectedVersion, status y assignee. |

Las lecturas admiten offset y devuelven next. Cada página contiene hasta 40 registros por colección. Las escrituras comprueban requestId, expectedFingerprint, permisos de etapa y expectedWorkflowVersion en documentos gestionados. Conserva los argumentos ante un reintento. Las observaciones usan un nombre visible de hasta 100 caracteres, estado open o resolved y versión incremental. Consulta la [guía de producción](../skills/infinity-script-production/SKILL.md) para los recorridos y la recuperación de conflictos.

## Flujo de trabajo

1. Usa `studio_projects` y `studio_episodes` para obtener `projectId` y `documentId`. Lee el capítulo con `read_script`. Usa su `hash` y `fingerprint` como `expectedHash` y `expectedFingerprint`.
2. Llama a `preview_script_patch` con todas las operaciones de la intervención, o utiliza la herramienta especializada correspondiente. Recorre todas las páginas de la vista previa. Coteja especialmente IDs, texto literal, líneas de origen que saldrán de la estructura activa y referencias de personajes. La vista previa puede incluir IDs generados que se conservarán al aplicar.
3. Usa `apply_script_patch` con el `previewId` y un `requestId` UUID nuevo para la intervención. Si la solicitud del autor ya autoriza la corrección, esa autorización basta para ejecutar el parche dentro de su alcance. La actualización técnica no cambia el estado editorial.
4. Tras un timeout, consulta `batch_operation_status` con el mismo `requestId` o reenvía exactamente los mismos argumentos de aplicación. Tras `changeRegistered: true` y `guardadoDrive: false`, reintenta `save_script` sobre el mismo documento. Ante un conflicto de base, relee y crea una nueva vista previa. Las versiones canónicas y los archivos de origen se conservan.

El servidor comprueba el rol efectivo, el alcance OAuth `scripts:write` y la política de etapas de la sala. En capítulos incorporados, lee `workflow.workflow.version` desde `read_script` y envíalo como `expectedWorkflowVersion` al previsualizar. La aplicación vuelve a comprobar esa versión, los permisos y la base dentro de la transacción. Si cambia la etapa, prepara una nueva vista previa. En capítulos sin incorporar, omite ese campo o usa `null`. Un parche conserva la etapa de aprobación y avanza la revisión de contenido.

## Herramientas y argumentos

El prefijo común de las vistas previas es `projectId`, `documentId`, `expectedHash`, `expectedFingerprint` y, cuando corresponda, `expectedWorkflowVersion`. Los identificadores de escena y bloque son UUID. Los personajes conservan los identificadores de cadena del catálogo existente. Las posiciones son cero-indexadas dentro del documento o de la escena.

| Herramienta | Argumentos adicionales y resultado |
| --- | --- |
| `get_script_schema` | Sin argumentos. Devuelve los tipos, modalidades, estilos, campos, operaciones, reglas y límites del esquema nativo 5. |
| `edit_block_properties` | `operation: {"blockId":"UUID","fields":{"Kind":"Screen","ExportStyle":"VisibleText","Text":"CONTINUAR"},"clear":["SourceLines"]}`. `clear` es explícito al descartar líneas de origen, notas de voz o propiedades incompatibles. Se mantienen en la vista previa y el historial. Cambiar personaje o modalidad exige retirar o actualizar cualquier indicación de hablante explícita. |
| `insert_script_blocks` | `operation: {"anchorId":"UUID","position":"after","blocks":[{"Kind":"Action","Text":"La puerta se abre."}]}`. También admite `sceneId` con `start` o `end`, incluida una escena nueva. Se conservan los `Id` suministrados y se generan los ausentes. |
| `delete_script_blocks` | `operation: {"blockIds":["UUID"]}`. Identifica los bloques retirados con su contenido y posición originales. |
| `merge_script_blocks` | `operation: {"blockIds":["UUID A","UUID B"],"primaryId":"UUID A","separator":"\n","fields":{"Kind":"Screen","ExportStyle":"VisibleText"},"clear":["SourceLines"]}`. Acepta `text` **o** `separator`. Los bloques deben ser contiguos y estar indicados en su orden actual. |
| `split_script_block` | `operation: {"blockId":"UUID","offsets":[8,17]}` o `{"blockId":"UUID","parts":[{"fields":{"Text":"Primera."}},{"Id":"UUID nuevo","fields":{"Text":" Segunda."}}]}`. Los desplazamientos son índices UTF-16 estrictamente ascendentes. El primer fragmento conserva el ID original. Con fragmentos explícitos, declara `clear: ["SourceLines"]` en cada parte si el bloque tenía líneas de origen. |
| `move_script_blocks` | `operation: {"blockIds":["UUID"],"anchorId":"UUID","position":"before"}`. También admite `sceneId` y `start` o `end`. El orden de IDs indica el orden final. |
| `edit_script_scenes` | `operations` admite `createScene`, `editScene`, `moveScene`, `splitScene`, `mergeScenes` y `deleteScene`. `heading` cambia el encabezado. `displayNumber` controla la numeración visible y `null` restaura la numeración automática. `anchorSceneId` y `position` controlan el orden. La división usa `atBlockId` como primer bloque de la nueva escena. La fusión usa `sceneIds` contiguos y `primaryId`. Retirar una escena con bloques exige `deleteBlocks: true`. |
| `manage_script_characters` | Con solo los IDs consulta el catálogo. Con `operations` previsualiza `createCharacter`, `updateCharacter`, `reassignCharacter` y `mergeCharacters`. Campos nativos incluyen `Name`, `WorkingProfile` y `ProfileFields`. `aliases` se guarda como arreglo JSON en `ProfileFields.aliases`. La reasignación usa `fromId`, `toId` y `blockIds`. La unificación usa `fromId` y `toId`, conserva el perfil del destino y guarda los dos perfiles anteriores y los bloques afectados en el historial. |
| `preview_script_patch` | `operations` incluye uno o más objetos con `op` de las familias anteriores. La creación con `format: "entries"` devuelve la primera página. Continúa con los IDs del documento, `previewId`, el mismo formato y el `cursor` devuelto. El formato clásico sigue usando `offset`. |
| `apply_script_patch` | `projectId`, `documentId`, `previewId`, `requestId`. Aplica exactamente la vista previa de la misma cuenta. El mismo ID con otra vista previa se rechaza. |
| `validate_script` | `projectId` y `documentId` o `season`. Sigue `nextCursor` dentro del mismo capítulo y luego entre capítulos. Con `format: "entries"` devuelve hallazgos enteros en `findings`. Mantén el mismo formato al enviar el cursor. Los hallazgos traen severidad, código y evidencia. Las referencias por personaje se agrupan con conteos y ejemplos. Cuando se conoce la posición, se devuelve como `[escena, bloque]`. |
| `preview_import_normalization` | Base común, `sceneId` opcional y `labels: "keep"\|"simplify"\|"remove"`. Agrupa solo secuencias reconocibles. Conserva todas las etiquetas, deja una por grupo o retira únicamente las etiquetas exactas «TEXTO VISIBLE:». |
| `get_script_history` | IDs del documento y `offset` inicial 0. Opcionalmente, `changeId` para recibir el antes y después íntegros de un parche en páginas. Los eventos históricos anteriores conservan el detalle legado disponible y se marcan sin reversión automática. |
| `restore_script_change` | Base común y `changeId` recuperable. Prepara una reversión nueva. Verifica las revisiones de los elementos tocados, las referencias y la numeración. Los cambios posteriores en elementos ajenos se conservan. |
| `batch_operation_status` | `requests: [{"projectId":"UUID","documentId":"UUID","requestId":"UUID"}]`. Cada resultado incluye su índice, IDs y estado. No descarga archivos de Drive. |

## Ejemplo completo

Estos identificadores y huellas son de ejemplo. En una sesión real se toman de la lectura y del recibo anterior.

```json
{
  "projectId": "acab6bdf-f0dd-4790-a586-5f6a9a06e8ca",
  "documentId": "931a8f3c-4006-4cb9-adad-16790bea77b7",
  "expectedHash": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "expectedFingerprint": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "operations": [
    {
      "op": "editScene",
      "sceneId": "cf1c399d-08c2-4136-9f3e-3f37fac98ba0",
      "heading": "INT. SALA DE ENSAYO — DÍA",
      "displayNumber": "29.01A"
    },
    {
      "op": "editBlock",
      "blockId": "ff3f72d2-0053-4499-9b8a-e94ec34aee50",
      "fields": {"Kind":"Hud","ExportStyle":"VisibleText","Text":"PUNTOS\nCONTINUAR","VisualLabel":""},
      "clear": ["SourceLines"]
    }
  ]
}
```

Una vista previa devuelve `previewId`, `expiresAt`, las huellas base, `workflowVersion`, conteos y `jsonFragment`. El JSON reconstruido contiene `operations`, `entries`, `warnings`, `provenance` y `generatedIds`. Cada entrada trae `key`, `before`, `after`, `beforeRevision` y `afterRevision`, con posiciones en los elementos del guion. `before` y `after` contienen el valor JSON del elemento o `null` cuando está ausente.

```json
{
  "projectId": "acab6bdf-f0dd-4790-a586-5f6a9a06e8ca",
  "documentId": "931a8f3c-4006-4cb9-adad-16790bea77b7",
  "previewId": "9e00dba8-9e78-46b4-b3dd-5eb5dec81bba",
  "requestId": "440db6c1-9868-4c0a-9d9a-8fbefa73fb8a"
}
```

Ejemplo de respuesta cuando el parche quedó registrado y la publicación está pendiente:

```json
{
  "documentId":"931a8f3c-4006-4cb9-adad-16790bea77b7",
  "requestId":"440db6c1-9868-4c0a-9d9a-8fbefa73fb8a",
  "changeRegistered":true,
  "guardadoDrive":false,
  "error":"drive_save_failed",
  "nextAction":"save_script"
}
```

Cuando Drive confirma la pareja, la respuesta puede incluir `hash`, `fingerprint`, `editable` y `word`. El estado durable puede ser `not_registered`, `registered`, `pending_save`, `saved_verified`, `conflict`, `retryable_error` o `error`. `superseded: true` indica que el parche sí se registró, pero se verificó una revisión posterior en Drive con otra huella. `saved_verified` se refiere a la huella exacta de esa operación.

## Formatos y límites

- El máximo es de 500 operaciones por parche, 5.000 elementos activos, 1.800.000 bytes de operaciones y 5 MiB para el editable. El lote de estado admite hasta 20 solicitudes. El documento puede requerir más de una intervención dentro de estos límites.
- Las vistas previas duran 30 minutos, con hasta cuatro vigentes por cuenta y documento. El historial de los parches aplicados permanece en la sala. El historial de eventos pagina 20 entradas. Los fragmentos de detalle, catálogo y auditoría tienen hasta 16.000 unidades UTF-16. Concatena `jsonFragment` antes de interpretar el arreglo u objeto. Para una temporada, concatena por documento y empieza otro arreglo cuando cambie `documentIndex`.
- Usa el `nextOffset` o `nextCursor` devuelto literalmente. Tras una limitación HTTP/MCP 429, espera a que se reinicie la cuota y reanuda con el mismo cursor. Si el hash o el fingerprint de un documento auditado cambia entre sus páginas, reinicia el recorrido de ese capítulo.
- Word y CGS comparten los tipos nativos de HUD, subjetiva, pantalla, objeto e inicio/fin de secuencia. `VisualHeader`, `VisualEnd` y `VisualLabel` preservan la rotulación al editar; en etiquetas, una cadena vacía suprime la etiqueta. `SourceLines` conserva el formato de origen mientras siga vigente. Una subjetiva mixta mantiene aparte sus acciones y diálogos. Las secuencias ambiguas conservan texto, contexto y motivo de revisión.
- La atomicidad se aplica a un documento. El historial conserva contenido anterior y posterior y la identidad autenticada que ejecutó la intervención a través de MCP. El registro identifica el canal y conserva la autoría editorial previa. Se puede revertir un parche cuando los elementos que cambió conservan su base posterior; para cambios posteriores en esos elementos se necesita un parche nuevo y selectivo.

## Puesta en servicio

El workflow [Infinity Script CI](../.github/workflows/infinity-script-ci.yml) verifica los PR y los cambios en `main`. Ejecuta las pruebas del backend y de los clientes, usa workerd local con Drive simulado y compila el paquete del Worker en modo de prueba. Esta etapa funciona con los permisos de lectura del repositorio.

Ejecuta `npm ci`, `npm run types`, `npm run check`, `npm test` y `npm run test:integration` desde `backend/`. La última usa workerd, SQLite y Drive simulado en loopback. Las tablas nuevas se crean al iniciar cada sala SQLite existente. Para verificar el importador, ejecuta `dotnet run --project app/Tests/CheatGuys.Script.Tests.csproj` y las pruebas en `app/Client.Tests`.

Integra el cambio con la fuente exacta del Worker desplegado y verifica un entorno aislado antes de publicar. Después, refresca y publica el catálogo de acciones de Infinity Script en el cliente MCP. Actualiza también Windows y Android para que entiendan los atributos nuevos y el catálogo colaborativo. Las sesiones anteriores conservan la lectura de los campos que ya conocen. El servidor rechaza escrituras antiguas que quitarían atributos estructurales, y una publicación de un documento con un parche estructural exige fingerprint colaborativo.

### Verificación local del catálogo y del paquete

Ejecuta desde `backend/`. El ensayo local genera el catálogo con workerd y Drive simulado. Usa una carpeta nueva para el paquete.

```sh
npm run test:integration -- ./artifacts/mcp-check mcp
node scripts/deploy-mcp.mjs check ./artifacts/mcp-check/mcp-discovery.json
node scripts/package-mcp-release.mjs --candidate ./artifacts/mcp-check/mcp-discovery.json ./artifacts/mcp-candidate
```

La comprobación consulta `initialize` y `tools/list`, muestra las versiones y señala las herramientas agregadas, retiradas o modificadas. El código de salida es **0** si coinciden, **2** si hay diferencias y **1** si la comprobación falla. El paquete local contiene la skill, la referencia probada, las notas y los SHA-256. Las consultas remotas de estos dos comandos se limitan al descubrimiento público y funcionan sin credenciales de despliegue.

### Despliegue desde GitHub Actions

El workflow **Deploy Infinity Script MCP** se ejecuta desde **Actions → Run workflow**. La opción **Publish to the studio Worker** viene desactivada. En ese modo ejecuta las pruebas aisladas, compila el Worker y compara el catálogo candidato con el catálogo activo. También ensaya estos pasos en los PR que afectan al backend o al workflow.

Para publicar, elige la rama `main` y activa la opción. En **Settings → Secrets and variables → Actions** del repositorio, configura `CLOUDFLARE_ACCOUNT_ID` como variable y `CLOUDFLARE_API_TOKEN` como secreto. El token debe poder leer, cargar y promover versiones del Worker del estudio en Cloudflare. Guarda el valor directamente en GitHub.

El workflow carga una versión con los bindings existentes, verifica la configuración antes de enviarle tráfico y comprueba `initialize` y `tools/list` contra el resultado de las pruebas aisladas. Si falla esa comprobación y el candidato sigue activo, restaura la versión anterior. La reversión abarca el código y la configuración del Worker. Los cambios de esquema de D1 y las migraciones de Durable Objects se gestionan por separado.

El resumen de la ejecución indica si se agregaron, retiraron o actualizaron acciones. Cuando haya cambios de catálogo, un administrador revisa y publica las acciones en cada espacio de trabajo de ChatGPT. La publicación de este workflow no modifica directamente el catálogo guardado en ChatGPT.

### Paquete de actualización para ChatGPT

El workflow **Package Infinity Script MCP** prepara un GitHub Release cuando se sube una etiqueta `mcp-vX.Y.Z` desde un commit que ya está en `main`. La etiqueta debe coincidir con la versión anunciada por el MCP en las pruebas. En los PR genera el mismo paquete como artefacto de ensayo.

El ZIP incluye la skill de producción, las notas, el catálogo verificado y sumas SHA-256. Las notas comparan el catálogo con el último GitHub Release MCP anterior. Si es el primero, se usa el catálogo activo como referencia. También se compara por separado con el Worker activo al empaquetar para saber si hace falta refrescar ChatGPT después de publicar el Worker.

El paquete se descarga desde **Releases** del repositorio. Para publicar el Worker en Cloudflare, usa el flujo manual descrito arriba.


## Diálogos incidentales

Usa `CharacterId` con un identificador como `incidental:guardia-1` y `SpeakerCue` con el rótulo `GUARDIA 1`. Un incidental es un bloque `Dialogue` y se identifica por esos campos del bloque. La modalidad sigue en `Mode`. El catálogo de personajes conserva únicamente las fichas.

Para añadirlo, envía ambos campos en `insert_script_blocks` o en una operación equivalente de `preview_script_patch`. Para asignarlo a un bloque existente con `assign_speaker`, usa `characterId` y `speakerCue`. El diagnosticador cuenta los incidentales válidos por separado. Reutiliza el identificador dentro del capítulo cuando corresponda al mismo papel.
