# Encargo para Codex · Importación barata de episodios completos en el MCP

> **Estado (2026-12-21): implementado y superado.** Codex lo publicó en MCP 1.19.0 (`d86c3ad`) y lo amplió en 1.20.0 (`51c5910`) con previas reutilizables: `dryRun` + `reusePreview` y confirmación con `previewId`, sin reenviar el maestro. Este documento queda como registro histórico del encargo. El procedimiento vigente está en `skills/infinity-script-production/SKILL.md`, `backend/MCP_CLAUDE.md` y `backend/README.md`. Sigue pendiente la paridad con `conv.py` sobre el maestro M011 (§ 2).

Fecha del análisis: 2026-12-21 · Base analizada: `feature/ui-comun` @ `2662383` (backend sin cambios respecto a `main` en `backend/src`) · `STRUCTURAL_VERSION = 1.18.0`

> **Antes de escribir código:** presenta a Ramón el plan y la lista exacta de archivos que vas a tocar, y espera su aprobación. Trabaja en una rama nueva creada desde `main` (por ejemplo `feature/mcp-import-markdown`), no en `feature/ui-comun`. No hagas commit, push ni despliegue sin que te lo pidan.

---

## 0. Contexto y objetivo

El MCP (`backend/src`, Cloudflare Worker + Durable Object `ScriptRoom`) se usa para integrar episodios completos a partir de un maestro Markdown aprobado. Hoy cuesta demasiados tokens:

| Vía actual | Por qué es cara | Coste aproximado |
|---|---|---|
| `preview_script_patch` + `apply_script_patch` | `apply` exige recorrer **todas** las páginas de la previa (`patch_review.fragment_next/record_next = -1`) antes de aceptar el `reviewReceipt` | ~8K tokens/página, ~560K/episodio |
| `import_script_revision` | El modelo arma y envía un JSON de ~230 KB con `Id`, `Identity`, `Title`, `Season`, `Episode`, `Authors`, `Mode`, `ExportStyle`, `Cue`… que el servidor ya conoce o podría generar | ~100K tokens (validado) |

**Meta:** ≤ 25K tokens por episodio. El suelo realista es el tamaño del propio Markdown (≈ 4 caracteres por token en español): el modelo solo debería enviar el texto del maestro y unos pocos identificadores, y recibir una respuesta de menos de 2 KB.

**Regla rectora:** todo lo nuevo debe pasar por el **mismo pipeline** que ya usa `import_script_revision` (y, por extensión, el editor Windows/Android): `validateImportedRevision` → `ScriptRoom.connectorImport` (workflow, receipts, historial) → `publish()` (pareja editable `.cgs.json` + Word en Drive, verificación en D1). **Prohibido** importar leyendo el Markdown directamente desde Drive.

### Prioridades

1. Nueva herramienta `import_script_markdown`.
2. Valores por defecto en el servidor para `import_script_revision`.
3. `preview_script_patch` con `format:"summary"`.
4. `read_script` / `script_outline` con opción para devolver `Authors` e `Identity` (y la base de concurrencia).

### Límites que no se negocian

- No tocar la lógica de **renumeración** (`episode-numbering.ts`, `episode-number-model.ts`, `this.numbering.*` en la sala), del **workflow** (`workflow*.ts`, `this.workflow.assert`) ni de **permisos** (`security.ts`, `canEdit`, `projectRole`, `scopeFor`). La única excepción admitida: registrar el nombre de la nueva herramienta en `legacyWriteTools` para que su ámbito sea `scripts:write`, como `import_script_revision`. No es un cambio de lógica.
- No cambiar el comportamiento de las herramientas existentes cuando reciben las entradas de hoy. Lo nuevo debe ser aditivo u opcional.
- No subir capítulos reales al repositorio (ver § 6.1).

---

## 1. Mapa del código relevante (verificado en fuentes)

| Pieza | Ubicación | Qué hace hoy |
|---|---|---|
| Catálogo de herramientas y despacho | `backend/src/mcp.ts` (`tools`, `catalog`, `callStudioTool`) | `import_script_revision` en línea 54 (esquema) y líneas 236-248 (handler) |
| Ámbitos OAuth | `mcp.ts:27-28` (`legacyWriteTools`, `scopeFor`) | `import_script_revision` → `scripts:write` |
| Validación de revisión completa | `backend/src/script-import.ts` `validateImportedRevision(raw, existing, project, document, creation, shared)` | Exige `SchemaVersion 5`, `Id`, `Identity`, `Title`, `Season`, `Episode`, `Authors` **idénticos**; `SourceFileName`/`SourceSha256` obligatorios fuera de la creación; `Status` y `ImportWarnings` obligatorios; cada bloque con `Id` UUID, `Kind`, `Mode`, `ExportStyle`, `Text`, `Cue` y `Parenthetical` válidos; `CharacterId` local, compartido o `incidental:` con `SpeakerCue` |
| Elementos colaborativos | `backend/src/mcp-documents.ts` `scriptElements`, `applyScript`, `readScenes`, `mergeImportMetadata` | Documento ↔ claves `metadata`, `layout`, `scene:<id>`, `block:<id>`, `characters` |
| Registro en la sala | `backend/src/script-room.ts:125-150` `connectorImport(m, opId, expectedFingerprint, values, metadata, initial)` | Comprueba rol y workflow, **receipt idempotente** `sub:work-import:opId` con digest `hash({values,metadata})`, conflicto por fingerprint, `numbering.assertIdentity`, escribe elementos, `import_metadata`, historial (fuente fija `'ChatGPT Work · importación Word'`) |
| Estado de solicitud | `script-room.ts:152` `connectorRequestStatus` | `changeRegistered` por `requestId` y `sub` |
| Publicación | `mcp.ts:82-108` `publish()` | Pareja `.cgs.json` + `.docx` vía `documentSync`, verificación en `api_documents`, `guardadoDrive` |
| Fichas del proyecto | `backend/src/project-characters.ts:262` `projectSpeakerProfiles(env, project)` | `Id`, `Name`, `FullName`, `ProfileFields.aliases` (JSON), `archived`, `incidental` |
| Resolución de hablantes | `backend/src/script-characters.ts` `characterResolver`, `availableProjectSpeakers` | Alias con clave `trim().normalize('NFC').toLowerCase()`; **un alias compartido por dos fichas no resuelve** (no adivina) |
| Incidentales | `backend/src/incidental-speaker.ts` | `CharacterId` con patrón `^incidental:[a-z0-9]+(?:-[a-z0-9]+)*$`, `SpeakerCue` obligatorio, sufijos de modalidad reconocidos |
| Estilos por tipo | `backend/src/script-patch.ts:47-52` `defaultStyles` (no exportado) | `Screen/ObjectText/Hud → VisibleText`, `Montage/Flashback/ReturnToPresent/SecondaryHeading/InsertShot/Intercut → ScreenHeader`, `Dialogue → Dialogue`… |
| Defaults de bloque nuevo | `script-patch.ts:148-170` `editedBlock`/`newBlock` y `script-create.ts` `parseCreation` | Precedente de relleno: `Mode 'Spoken'`, `Cue ''`, `Parenthetical ''`, `CharacterId null`, `SpeakerCue null`, `SourceLines null`, `ExportStyle` por tipo |
| Clasificadores visuales del backend | `backend/src/script-visuals.ts` | Puerto TypeScript de `app/Core/VisualImport.cs` (EN PANTALLA, INSERTO, ROTULO…) |
| Previa estructural | `script-room.ts` `makeStructuralPreview`, `readStructuralPreviewPage`, `applyStructuralPreview`; `backend/src/patch-storage.ts` `savePlan`, `reviewPage`, tablas `patch_review`, `patch_review_receipts` | El receipt se crea en la página 0 de `format=entries` y solo se entrega con la **última** página; `apply` exige `patch_review` completo |
| Lectura | `mcp.ts:249-276` (`script_outline`, `read_script`) | `script_outline` no devuelve `hash`/`fingerprint`/workflow; `read_script` sí, pero arrastra escenas e **historial completo** |
| Diferencias | `backend/src/mcp-editorial.ts` `compareRevision(before, after, offset)` | Compara **por clave de ID** (`scene:<id>`, `block:<id>`) y posición |
| Pruebas | `backend/tests/*.test.ts` (unitarias, `tsx --test`), `tests/run-workerd-mcp.mjs` y `run-workerd-workflow.mjs` (workerd + Drive simulado) | `tests/mcp.test.ts:67` fija `list.length === 58`; `studio-status.test.ts` y `run-workerd-mcp.mjs` fijan `'1.18.0'` |

> Nota sobre el estilo del código: el backend usa líneas largas y densas. Respeta ese estilo en los archivos existentes; en los módulos nuevos puedes escribir de forma legible, pero sin introducir dependencias nuevas.

---

## 2. Insumos que faltan en esta máquina (bloqueantes para la prueba de paridad)

No pude leer estos archivos: viven en los archivos del proyecto de Claude «Koru Metztli» (`/mnt/project-files/...`), que no están en este equipo. Pídeselos a Ramón y colócalos en una carpeta **ignorada por Git**:

| Insumo | Ruta local propuesta | Uso |
|---|---|---|
| `conv.py` (fuente original: `/mnt/project-files/edicion/herramientas/integracion/conv.py`) | `backend/tests/fixtures/private/conv.py` | Fuente **autoritativa** de las reglas. Porta su gramática; no la reinventes |
| Maestro Markdown aprobado de *La Llorona* T01E06 M011 | `backend/tests/fixtures/private/llorona-t01e06-m011.md` | Entrada de la prueba de paridad |
| Revisión ya integrada (25 escenas, 921 bloques), exportada como `.cgs.json` | `backend/tests/fixtures/private/llorona-t01e06-m011.cgs.json` | Resultado esperado y documento «vigente» |
| Fichas del proyecto (salida de `project_characters`, todas las páginas, `status:'all'`) | `backend/tests/fixtures/private/llorona-project-characters.json` | Resolución nombre → `CharacterId` sin D1 |

Añade `backend/tests/fixtures/private/` a `.gitignore` (`*.cgs.json` ya está ignorado). Si faltan los insumos, **no inventes la gramática**: implementa las reglas de § 3.3 tal como están descritas, marca la prueba de paridad como omitida y dilo en el informe final.

---

## 3. Cambio 1 · Herramienta `import_script_markdown`

### 3.1 Contrato

```jsonc
// inputSchema (additionalProperties:false)
{
  "projectId": "uuid",                    // requerido
  "documentId": "uuid",                   // requerido
  "requestId": "uuid",                    // requerido, idempotente
  "expectedHash": "^[a-f0-9]{64}$",       // requerido (hash de Drive vigente)
  "expectedFingerprint": "^[a-f0-9]{64}$",// requerido (fingerprint de la sala)
  "expectedWorkflowVersion": "integer≥1", // como en las demás escrituras
  "markdown": "string, maxLength 900000", // texto del maestro aprobado
  "sourceFileName": "string ≤250",        // opcional; por defecto "<documentId>.md"
  "dryRun": "boolean",                    // opcional (ver § 3.6); por defecto false
  "speakerMap": {"<RÓTULO>": "<characterId>|incidental"} // opcional (ver § 3.4)
}
```

Anotaciones: `readOnlyHint:false, destructiveHint:true, idempotentHint:true`. Añade el nombre a `legacyWriteTools` en `mcp.ts`.

Descripción (corta, en español, en la línea de las existentes): «Integra un maestro Markdown aprobado como revisión completa de un capítulo existente. El servidor convierte, conserva IDs reconocibles, resuelve hablantes con las fichas del proyecto y aplica el mismo registro, historial, workflow y guardado editable/Word que import_script_revision. Envía hash, fingerprint y expectedWorkflowVersion vigentes y un requestId UUID por importación; si guardadoDrive=false reintenta save_script. Devuelve solo conteos y advertencias.»

### 3.2 Arquitectura

```
markdown ──► convertMarkdownRevision()  (src/markdown-import.ts, puro, sin env)
               │  usa: current Script, ProjectSpeaker[], requestId
               ▼
          Script SchemaVersion 5 completo + warnings + stats
               │  JSON.stringify
               ▼
          validateImportedRevision(...)        ← mismo validador
               ▼
          importValidatedRevision(...)         ← helper extraído del handler actual
               ├─ comprobación expectedHash / connectorRequestStatus
               ├─ state.room.connectorImport(...) (workflow, receipt, historial)
               └─ publish(...)                 (Drive editable + Word, verificación D1)
```

1. **Módulo nuevo** `backend/src/markdown-import.ts`, función pura:

   ```ts
   export function convertMarkdownRevision(input:{
     markdown:string; current:Script; speakers:readonly ProjectSpeaker[];
     requestId:string; sourceFileName:string; sourceSha256:string;
     speakerMap?:Record<string,string>;
   }):{document:Script; warnings:ImportWarning[]; ambiguities:Ambiguity[]; stats:Stats}
   ```

   Sin acceso a `env`, D1, Drive ni reloj. Así se prueba con `tsx --test` y se compara con `conv.py`.

2. **Refactor mínimo** en `mcp.ts`: extrae el cuerpo de la rama `import_script_revision` (líneas 237-247) a `importValidatedRevision(state, revision, args, sourceLabel, …)` y haz que **ambas** herramientas lo usen. El comportamiento de `import_script_revision` debe quedar idéntico (lo cubren `run-workerd-mcp.mjs:241-273` y `run-workerd-workflow.mjs:75`).

3. **Etiqueta de historial**: `connectorImport` escribe `source:'ChatGPT Work · importación Word'` fijo. Añade un parámetro **opcional al final** (`source?:string`) con ese valor por defecto, y pasa `'Importación Markdown · MCP'` desde la nueva herramienta. No cambies nada más de `connectorImport`.

4. **Metadatos de origen**: el servidor calcula `SourceSha256 = sha256(markdown UTF-8)` con el `hash()` existente de `security.ts` y fija `SourceFileName = sourceFileName ?? documentId + '.md'`. `SourceParagraphs` = número de líneas no vacías del maestro. `Status` = el `Status` vigente (no se cambia la etapa ni el estado editorial). `ImportWarnings` = advertencias serializadas (como máximo 200 y 10.000 caracteres cada una, que es el límite del validador).

5. **Identidad**: `Id`, `Identity`, `Title`, `Season`, `Episode`, `Authors`, `SceneNumberOffset` y `SchemaVersion` se copian del documento vigente (`applyScript(state.source, state.values)`). Si el Markdown trae un título o número de episodio distinto, **no** lo apliques: emite la advertencia `identity_differs_ignored`.

6. **Personajes**: `Characters: []` en la revisión convertida. `validateImportedRevision` ya conserva los existentes. Nunca crees fichas: esa vía es `put_project_character`.

### 3.3 Reglas de conversión (portar desde `conv.py`)

`conv.py` es la autoridad. La tabla resume lo que Ramón pidió explícitamente y cómo encaja en el esquema. Si `conv.py` difiere en algún detalle, gana `conv.py`; anótalo en el informe.

| Marca en el maestro | Resultado (`Kind`) | Campos | `ExportStyle` |
|---|---|---|---|
| `EN PANTALLA (TELÉFONO)` (y variantes que reconozca `conv.py`) | `Screen` | `Cue: "Teléfono"`, `Text` = contenido visible | `VisibleText` |
| Carta | `InsertShot` (encabezado del inserto) **y** `ObjectText` (contenido) | `ObjectText.Cue: "Carta de <remitente>"` | `ScreenHeader` / `VisibleText` |
| `MONTAJE` | `Montage` | `Text` = línea literal | `ScreenHeader` |
| `FLASHBACK`, `FLASHES`, `FLASH:` | `Flashback` | `Text` literal | `ScreenHeader` |
| `REGRESO…` (al presente) | `ReturnToPresent` | `Text` literal | `ScreenHeader` |
| `BAJO EL AGUA`, `ESCENA POSTCRÉDITOS` | `SecondaryHeading` | `Text` literal | `ScreenHeader` |
| Encabezado de escena (`INT.`/`EXT.`… según `conv.py`) | Escena nueva | `Heading` | — |
| Rótulo de personaje + parlamento | `Dialogue` | `CharacterId`, `Mode`, `Parenthetical`, `SpeakerCue` (solo para incidental) | `Dialogue` |
| Acción | `Action` | `Text` | `Action` |
| Transición (`CORTE A:`…) | `Transition` | `Text` | `Transition` |

Reglas complementarias:

- **Tipos válidos y estilos:** usa solo los de `kinds`/`modes`/`styles` de `script-import.ts`. Exporta `defaultStyles` desde `script-patch.ts` y úsalo; no dupliques la tabla. Valida cada bloque convertido con `semanticIssues` de `script-patch.ts` antes de devolverlo: un bloque con incidencias es un error de conversión, no una advertencia.
- **Coherencia con el editor:** donde `script-visuals.ts` ya clasifica un patrón (EN PANTALLA, INSERTO, ROTULO, cierres «FIN DEL…», «REGRESO A LA ESCENA»), reutiliza esas expresiones para no divergir del importador de Word (`app/Core/VisualImport.cs`, `ScriptStructure.cs`). «REGRESO A LA ESCENA» cierra un recurso visual; **no** es `ReturnToPresent`. Distingue ambos casos con las reglas de `conv.py`.
- **Modalidad (`Mode`)** a partir del sufijo del rótulo. Hipótesis que debes confirmar contra `conv.py` e `incidental-speaker.ts:modeSuffix`: `(V.O.)` → `VoiceOver`; `(O.S.)`/`(OFF)` → `OffScreen`; `(TELÉFONO)`/`(POR TELÉFONO)` → `Phone`; `(PENSAMIENTO…)` → `AudibleThought`; `(CANTANDO)`/`(CANTO)` → `Singing`; mensaje escrito → `Written`. Por defecto, `Spoken`.
- **Acotaciones:** la línea `( … )` entre rótulo y parlamento va a `Parenthetical` sin paréntesis exteriores. El formato exacto (con o sin paréntesis) debe coincidir con la revisión integrada.
- **`SourceLines: null`** en todos los bloques: son bloques nativos, como los que crea el editor.
- **Texto:** conserva el texto literal (sin reescribir, sin normalizar comillas ni guiones). Solo recorta espacios a los extremos y une las líneas de un mismo párrafo con `\n`, según `conv.py`. Rechaza caracteres de control con el mismo criterio que `blockChanges` (`mcp-documents.ts`).
- **Ruido del Markdown** (`#`, `**`, `_`, separadores `---`, comentarios `<!-- -->`, notas editoriales fuera del guion): elimínalo según `conv.py`. Lo que no reconozcas se convierte en `Action` con la advertencia `unrecognized_line` (con número de línea); nunca se descarta en silencio.

### 3.4 Resolución de hablantes

Entrada: `speakers = projectSpeakerProfiles(env, project)` y `current` (vigente).

1. **Rótulo base:** quita el sufijo de modalidad, `(CONT'D)`/`(CONT.)` y los espacios sobrantes. Clave: `trim().normalize('NFC').toLocaleLowerCase('es')`.
2. **Candidatos:** fichas **no archivadas** cuyo `Name`, `FullName` o alias (`ProfileFields.aliases`, arreglo JSON) coinciden con la clave. Incluye las fichas que ya usa el documento vigente aunque estén archivadas (`availableProjectSpeakers` hace lo mismo).
3. **Sin plegado de acentos por defecto.** Si ningún candidato coincide exactamente, puedes intentar plegar acentos **solo** si eso produce un candidato único, y debes registrar la advertencia `speaker_matched_without_accents`.
4. **Resultado:**
   - Un único candidato activo y no incidental → `CharacterId = ficha.Id`.
   - Ficha clasificada como **Incidental** que el documento vigente no usaba → trátala como incidental (paso siguiente). El validador la rechazaría porque no figura en `availableProjectSpeakers`.
   - Ningún candidato (FAMILIAR, VOZ DESCONOCIDA, GUARDIA…) → `CharacterId = 'incidental:' + slug(rótulo base)` con `SpeakerCue = rótulo base` (más el sufijo de modalidad si `conv.py` lo conserva). El slug va en minúsculas ASCII, sin acentos, y con `-` como separador; debe cumplir el patrón `^incidental:[a-z0-9]+(?:-[a-z0-9]+)*$`.
   - **Dos o más candidatos → ambigüedad.** No adivines. Regístrala en `ambiguities` con `{cue, candidates:[{id,name}], occurrences, firstScene}`.
5. **`speakerMap`** (opcional) resuelve ambigüedades o fuerza un rótulo: el valor es un `CharacterId` existente o `"incidental"`. Un ID que no existe en la ficha → error `invalid_speaker_map`.
6. **Política ante ambigüedades (decidida por Ramón el 2026-12-21: rechazar):** si al terminar quedan ambigüedades sin resolver y no es `dryRun`, **no escribas nada**: no llames a `connectorImport` ni a `publish` y no consumas el `requestId`. Devuelve un error 409 `ambiguous_speakers` con la lista compacta en `details` (`[{cue, candidates:[{id,name}], occurrences, firstScene}]`). El modelo reintenta con `speakerMap`, con el mismo `requestId` o con uno nuevo. Con `dryRun:true`, las ambigüedades se devuelven en la respuesta normal (`speakers.ambiguous`), sin error. **No** importes parlamentos ambiguos como incidentales.

### 3.5 Conservación de IDs

`compareRevision` y las notas de escena (`add_scene_note` admite `blockId`) dependen de los IDs. Si cada importación regenerara los 921 bloques, el historial mostraría 921 altas y 921 bajas y las notas ancladas quedarían huérfanas. Por eso:

**Escenas.** Alinea la secuencia de escenas convertidas con la vigente mediante LCS sobre el encabezado normalizado: mayúsculas NFC, espacios colapsados y sin número de escena inicial si `conv.py` lo admite. Esto resuelve encabezados repetidos (dos `INT. CASA - NOCHE`) por orden.
- Coincidencia → conserva `Id` y `DisplayNumber`. Conserva también `SourceHeading` solo si el `Heading` es idéntico; si cambió, déjalo en `null` (mismo criterio que `edit_scene_heading`, porque un `SourceHeading` obsoleto tiene prioridad en la exportación Word).
- Sin coincidencia → UUID nuevo determinista (ver abajo), sin `DisplayNumber`.
- No toques `SceneNumberOffset` ni la renumeración.

**Bloques** (recomendado: el encargo pide generar UUID, y esto lo amplía para conservar los existentes). Dentro de cada escena emparejada:
1. Haz un LCS por la clave `(Kind, CharacterId, Text)` y conserva el `Id` en las coincidencias exactas.
2. En cada hueco entre coincidencias donde la secuencia de `Kind` vieja y la nueva coincidan 1:1, conserva el `Id` por posición: es una edición de texto, no un bloque nuevo.
3. El resto recibe un UUID nuevo determinista.

Los bloques que cambian de escena reciben un ID nuevo.

**UUID deterministas (imprescindible para la idempotencia).** El receipt de `connectorImport` compara `hash({values, metadata})`. Con `crypto.randomUUID()`, un reintento con el mismo `requestId` produciría otro digest y fallaría con `operation_id_reused`. Deriva cada ID nuevo así: `sha256(requestId + ':' + documentId + ':' + sceneOrdinal + ':' + blockOrdinal)`, formateado como UUID con nibble de versión `4` y variante `8–b`. Si colisiona con un ID existente o ya asignado, añade `':' + n` y repite. Tampoco metas en `warnings` nada que dependa del reloj o del orden de iteración de un `Map` no determinista.

### 3.6 `dryRun` (recomendado, opcional)

Con `dryRun:true` se ejecuta la conversión y `validateImportedRevision`, y se devuelve la misma respuesta compacta más `wouldChange` (conteos de `compareRevision`). No llama a `connectorImport` ni a `publish`, y no exige `requestId` nuevo. Sustituye la paginación de `preview_script_revision` (25 cambios por página) por una sola llamada barata. Puede ejecutarlo cualquier editor del proyecto.

### 3.7 Flujo del handler (orden exacto)

1. Valida argumentos (`id()`, patrones de hash, longitud de `markdown`, claves permitidas).
2. `getDocument` → `state`; `state.member.workflowVersion = args.expectedWorkflowVersion`.
3. `if(!canEdit(state.role)) throw 403 editor_required` (igual que hoy).
4. **Atajo de reintento:** si `connectorRequestStatus(requestId).changeRegistered`:
   - si `importMetadata.SourceSha256 === sha256(markdown)` → no conviertas otra vez; ejecuta `publish()` (idempotente) y devuelve la respuesta compacta con `duplicate:true`;
   - si no → 409 `operation_id_reused`.
5. Si `state.row.hash !== expectedHash` → 409 `document_changed_read_again` (mismo código que `import_script_revision`).
6. `before = applyScript(...)`; `speakers = projectSpeakerProfiles(...)`; `shared = availableProjectSpeakers(before, speakers)` → conjunto de IDs.
7. `convertMarkdownRevision(...)` → si hay ambigüedades sin resolver y no es `dryRun`, lanza 409 `ambiguous_speakers` (§ 3.4.6) **antes** de validar o registrar nada.
8. `validateImportedRevision(JSON.stringify(document), before, project, documentId, false, shared)`.
9. Si `dryRun` → devuelve el resumen.
10. `importValidatedRevision(...)` → `connectorImport` (el fingerprint esperado lo compara la sala; un conflicto devuelve `revision_conflict_read_again`) → `publish`.
11. Ante un error de Drive después del registro: `{changeRegistered:true, guardadoDrive:false, nextAction:'save_script'}`, como hoy.

### 3.8 Respuesta compacta (objetivo < 2 KB)

```jsonc
{
  "changeRegistered": true, "duplicate": false, "requestId": "…", "documentId": "…",
  "scenes": 25, "blocks": 921,
  "ids": {"scenesKept": 25, "scenesNew": 0, "scenesRetired": 0, "blocksKept": 921, "blocksNew": 0, "blocksRetired": 0},
  "speakers": {"resolved": 14, "incidental": [{"cue": "FAMILIAR", "id": "incidental:familiar", "count": 3}], "ambiguous": []},
  "warnings": {"total": 2, "byCode": [{"code": "unrecognized_line", "count": 2, "examples": [{"line": 812}]}]},
  "sourceSha256": "…", "hash": "…", "fingerprint": "…", "workflowVersion": 3,
  "guardadoDrive": true, "editable": "https://drive…", "word": "https://drive…"
}
```

No incluyas texto del guion, escenas ni el JSON convertido. Agrupa las advertencias por código, con un máximo de 5 ejemplos por código y solo números de línea o IDs.

### 3.9 Otros puntos de integración

- **Rate limit:** sin excepción; cuenta como una invocación normal.
- **Mensajes de error** (`mcp.ts:472`): el `nextAction` genérico ya cubre `changeRegistered → save_script` y `script_request_status_before_retry`. Añade `ambiguous_speakers → 'retry_with_speakerMap'`.
- **Instrucciones del servidor** (`initialize`, `mcp.ts:455`) y `skills/infinity-script-production`: añade una frase que indique preferir `import_script_markdown` para sustituir el contenido completo a partir de un maestro Markdown aprobado. La cadena aparece duplicada en la configuración del conector; cambia solo la del código.
- **Versión:** sube `STRUCTURAL_VERSION` a `1.19.0` y actualiza las aserciones (`tests/studio-status.test.ts:6`, `tests/run-workerd-mcp.mjs:30,118`) y el conteo `tests/mcp.test.ts:67` (58 → 59).
- **Documentación:** `backend/MCP_CLAUDE.md` y `backend/README.md` (sección de herramientas).

---

## 4. Cambio 2 · Valores por defecto en `import_script_revision`

**Objetivo:** que el modelo pueda enviar un JSON mínimo (escenas, bloques con `Kind`/`Text`/`CharacterId`, `SourceFileName`, `SourceSha256`) sin perder la validación estricta de lo que sí envía.

1. Nueva función en `script-import.ts`:
   `export function fillRevisionDefaults(d:Script, existing:Script, requestId?:string):Script`
   - Solo rellena claves **ausentes** (`=== undefined`). Un valor presente, aunque sea `null` o inválido, se deja tal cual para que el validador lo rechace como hoy.
   - Documento: `SchemaVersion ?? 5`, `Id ?? existing.Id`, `Identity ?? structuredClone(existing.Identity)`, `Title`, `Season`, `Episode`, `Authors` desde `existing`; `Characters ?? []`, `Status ?? existing.Status ?? ''`, `ImportWarnings ?? []`.
   - Escena: `Id` ausente → reutiliza el matcher de encabezados de § 3.5 contra `existing`; si no coincide, usa un UUID determinista (con `requestId`) o `crypto.randomUUID()` en la previa.
   - Bloque: `Id` ausente → UUID determinista (§ 3.5); `Mode ?? 'Spoken'`, `ExportStyle ?? defaultStyles[Kind] ?? 'Action'`, `Cue ?? ''`, `Parenthetical ?? ''`, `CharacterId ?? null`, `SpeakerCue ?? null`, `SourceLines ?? null`.
   - `SourceFileName` y `SourceSha256` **siguen siendo obligatorios**: identifican el Word aprobado y el servidor no puede calcularlos.
2. Llama a `fillRevisionDefaults` en `import_script_revision` **y** en `preview_script_revision`, para que la previa acepte lo mismo que la importación. Haz parse → relleno → `JSON.stringify` → `validateImportedRevision`, después de comprobar el tamaño del texto original (1,8 MB). **No** la llames desde `create_script` (`parseCreation` tiene su propio relleno).
3. Garantía de compatibilidad: si el JSON ya trae todo, el relleno no hace nada y el resultado es idéntico byte a byte. Pruébalo.
4. El `requestId` determinista importa aquí por la misma razón que en § 3.5: un reintento con el mismo `requestId` y el mismo JSON incompleto debe producir los mismos IDs.
5. Actualiza la descripción de la herramienta: «Los campos de identidad y los valores por defecto de bloque pueden omitirse; si se envían deben coincidir».

---

## 5. Cambio 3 · `preview_script_patch` con `format:"summary"`

**Objetivo:** una sola página con conteos, advertencias y `reviewReceipt`, sin dejar de exigir que ese recibo corresponda a esa previa. La previa completa sigue disponible para auditarla con `previewId` y `format:'entries'`.

1. **Esquema** (`mcp-structural-tools.ts:68`): `format: {type:'string', enum:['entries','summary']}` (hoy es `const:'entries'`). Actualiza la descripción.
2. **Validaciones en `mcp.ts`:** línea 349 (continuación con `previewId`) y línea 383 (creación). Acepta `'summary'` y rechaza `summary` combinado con `cursor` u `offset` (`invalid_pagination`).
3. **Almacenamiento** (`patch-storage.ts`):
   - Tabla nueva en `setupPatchStorage`: `CREATE TABLE IF NOT EXISTS patch_summary_review(id TEXT PRIMARY KEY, digest TEXT NOT NULL)`.
   - `summaryPage(sql, id)`:
     - calcula `digest = sha256(cuerpo completo del plan, unión de patch_chunks)`;
     - `INSERT OR IGNORE INTO patch_review_receipts VALUES(id, randomUUID())`, de modo que si después se audita con `entries` se reutilice **el mismo** receipt;
     - `INSERT OR IGNORE INTO patch_summary_review VALUES(id, digest)`;
     - devuelve `{reviewReceipt, summary, warnings, affectedScenes, audit:{previewId, format:'entries'}}`.
   - Añade `patch_summary_review` a la lista de limpieza de expirados en `savePlan`.
   - `summary` reutiliza los conteos que ya calcula `savePlan` (`changedElements`, `added`, `removed`, `positionChanges`, `generatedIds`, `warningCount`). `affectedScenes`: IDs de escena con el número de entradas, máximo 100, más `affectedScenesTotal`. `warnings`: todas si caben en `patchLimits.pageCharacters`; si no, agrupadas por código con su conteo (los conteos cubren siempre el total) y `warningsGrouped:true`.
4. **Aplicación** (`script-room.ts:applyStructuralPreview`): la puerta actual exige `patch_review` completo. Amplíala con un **OR**: existe una fila en `patch_summary_review` para ese `previewId` **y** su `digest` coincide con el del plan almacenado. La comprobación del receipt (`ack.receipt !== reviewReceipt → 409 preview_review_receipt_required`) no cambia: el receipt de resumen se guarda en la misma tabla `patch_review_receipts`. Un receipt de otra previa no sirve porque es un UUID por `previewId`.
5. **Sala:** `makeStructuralPreview` pasa hoy `args.format==='entries'` a `savePlan`. Añade la rama `summary`: crea el plan igual y, después, `summaryPage` dentro de la misma `transactionSync`.
6. **Rate limit:** la continuación `previewId + format:'summary'` puede entrar en la exención existente (`mcp.ts:468-469`), porque solo proyecta un plan inmutable.
7. **Sin cambios:** `format:'entries'`, `offset` (formato UTF-16 heredado) y la regla de que una previa caducada exige un cotejo nuevo.

---

## 6. Cambio 4 · Metadatos en `read_script` y `script_outline`

1. Propiedad opcional `includeMetadata:{type:'boolean'}` en ambos esquemas (`mcp.ts:58-69`).
2. Con `includeMetadata:true` añade:
   ```jsonc
   "metadata": {
     "title": "…", "authors": "…", "season": 1, "episode": "6",
     "identity": {"ProjectId": "…", "Category": "Episode", "Season": 1, "Episode": "6"},
     "sceneNumberOffset": 0, "status": "…",
     "sourceFileName": "…", "sourceSha256": "…"
   }
   ```
   `title/authors/season/episode/sceneNumberOffset` salen de `values.metadata` (fuente colaborativa vigente). `identity` sale de `applyScript(...).Identity` para respetar la sincronización de temporada y episodio. Las claves `source*` y `status` salen de `importMetadata`, o en su defecto de `state.source`.
3. **`script_outline` también devuelve la base** (`hash`, `fingerprint`, `workflowVersion`) cuando `includeMetadata:true`. Así queda como la lectura barata previa a `import_script_markdown`: hoy hay que usar `read_script`, que arrastra escenas e historial completo. Sin la opción, la respuesta de ambas herramientas no cambia.

---

## 7. Pruebas

### 7.1 Datos de prueba y privacidad

`AGENTS.md` exige pruebas con documentos de ensayo y que los capítulos queden fuera del repositorio. Por eso:

- **Fixture sintético (se sube al repositorio):** `backend/tests/fixtures/markdown/ensayo-maestro.md` + `ensayo-esperado.cgs.json` + `ensayo-personajes.json`. Cubre cada regla de § 3.3, incluidas las ambigüedades, y usa nombres inventados. Nota: `*.cgs.json` está en `.gitignore`; usa otra extensión (`ensayo-esperado.revision.json`) o una excepción `!backend/tests/fixtures/markdown/*.cgs.json`.
- **Paridad real (privada):** los insumos de § 2 en `tests/fixtures/private/`. La prueba usa `test.skip` si faltan y lo anuncia en la salida.

### 7.2 Unitarias (`backend/tests/markdown-import.test.ts`, `tsx --test`)

1. **Reglas:** cada marca de § 3.3 produce el `Kind`, `Cue`, `Mode` y `ExportStyle` esperados; todos los bloques pasan `semanticIssues` sin incidencias.
2. **Hablantes:** nombre exacto, alias, `FullName`, ficha archivada excluida (salvo que ya se use), alias compartido → ambigüedad, desconocido → `incidental:<slug>` + `SpeakerCue`, sufijos → `Mode`, `speakerMap` válido e inválido.
3. **IDs:** escenas con encabezado repetido, escena renombrada (`SourceHeading` en `null`), bloques conservados por LCS, edición en un hueco 1:1, bloque movido entre escenas (ID nuevo).
4. **Determinismo:** misma entrada y mismo `requestId` → `deepStrictEqual`; otro `requestId` → solo cambian los IDs nuevos.
5. **Paridad M011 (privada):** `convertMarkdownRevision(maestro, current = revisión integrada, speakers)` → 25 escenas, 921 bloques y `compareRevision(integrada, convertida, 0).total === 0`. Además, una proyección de contenido sin IDs (`Kind, Text, CharacterId, Mode, Cue, Parenthetical, SpeakerCue, ExportStyle` + `Heading`) idéntica. **Si hay diferencias, no edites el fixture esperado para que pase:** lístalas en el informe con escena, bloque, campo y valor, y propón la corrección de la regla.
6. **Paridad con `conv.py` (si está disponible):** script auxiliar `backend/tests/fixtures/private/parity.mjs`, que no se sube. Ejecuta `python -I conv.py` sobre el maestro y compara su salida con el puerto TypeScript ignorando IDs. Sirve para depurar reglas; no forma parte de `npm test`.
7. **Defaults (§ 4):** JSON mínimo aceptado; JSON completo → resultado idéntico con y sin relleno; `Title` explícito distinto → `revision_identity_mismatch`; `Mode` explícito inválido o `null` → `invalid_blocks`; falta `SourceSha256` → `invalid_revision`.
8. **Resumen (§ 5):** creación con `format:'summary'` → receipt; `apply` con ese receipt → aceptado; receipt equivocado → `preview_review_receipt_required`; receipt de otra previa → rechazado; auditoría `entries` posterior → mismo receipt; plan sin resumen ni revisión completa → `preview_review_incomplete` (sin cambios); limpieza de expirados borra `patch_summary_review`. Usa como modelo `tests/script-patch.test.ts` y `scene-restore.test.ts`.

### 7.3 Integración (`tests/run-workerd-mcp.mjs`, workerd + Drive simulado)

Añade un bloque con el fixture sintético, siguiendo el patrón de las líneas 241-273:

9. Rol lector → `editor_required`. `expectedWorkflowVersion` obsoleta → el mismo error de workflow que `import_script_revision` (ver `run-workerd-workflow.mjs:75`; añade allí el caso equivalente).
10. **Rechazo por hash:** `expectedHash` distinto → `document_changed_read_again`; después, `script_request_status` → `changeRegistered:false`, y el documento no cambia.
11. Fingerprint distinto → `revision_conflict_read_again`.
12. **Camino feliz:** `guardadoDrive:true`; `get_script_history` muestra una entrada con la fuente `'Importación Markdown · MCP'`; `read_script` refleja el contenido; `JSON.stringify(respuesta).length < 2048`.
13. **Idempotencia:** mismo `requestId` y mismo Markdown → `duplicate:true`, mismo `hash`, ninguna entrada nueva en el historial. Mismo `requestId` con otro Markdown → `operation_id_reused`.
14. Fallo simulado de Drive → `changeRegistered:true, guardadoDrive:false`; `save_script` completa el guardado sin duplicar la revisión.
15. `dryRun:true` → no hay historial ni cambia el hash.
16. Ambigüedad sin `speakerMap` → 409 `ambiguous_speakers`; `script_request_status` con ese `requestId` → `changeRegistered:false`, el hash no cambia; reintento con `speakerMap` y el mismo `requestId` → importa. Con `dryRun:true` la ambigüedad aparece en `speakers.ambiguous` sin error.
17. `import_script_revision` con JSON mínimo → importa; con JSON completo → mismo comportamiento que antes (las aserciones existentes no se tocan).
18. `script_outline` y `read_script` con `includeMetadata` → `authors`, `identity`, `hash`, `fingerprint`; sin la opción → la respuesta de antes.
19. `preview_script_patch` `summary` → `apply_script_patch` de extremo a extremo con `guardadoDrive:true`.

### 7.4 Comandos (desde `backend/`)

```powershell
npm run check
```
```powershell
npm test
```
```powershell
npm run test:integration
```

Las tres deben pasar. Las suites `run-workerd-*` imprimen líneas `PASS …`: revisa que aparezcan los escenarios nuevos y que no haya ninguna omisión inesperada, además del código de salida. Pide la revisión independiente con el perfil `infinity-regression-reviewer` sobre el diff.

---

## 8. Archivos previstos (para presentarlos en el plan)

| Archivo | Cambio |
|---|---|
| `backend/src/markdown-import.ts` | **Nuevo.** Conversor puro, matcher de escenas y bloques, resolución de hablantes, UUID deterministas |
| `backend/src/mcp.ts` | Esquema y handler de `import_script_markdown`; extracción de `importValidatedRevision`; `fillRevisionDefaults` en `import`/`preview_script_revision`; `includeMetadata`; validaciones de `format:'summary'`; `legacyWriteTools`; instrucciones de `initialize`; `nextAction` |
| `backend/src/script-import.ts` | `fillRevisionDefaults` (validador intacto) |
| `backend/src/script-patch.ts` | Exportar `defaultStyles` (sin cambiar su contenido) |
| `backend/src/script-room.ts` | Parámetro opcional `source` en `connectorImport`; rama `summary` en `makeStructuralPreview`; OR de la puerta en `applyStructuralPreview` |
| `backend/src/patch-storage.ts` | Tabla `patch_summary_review`, `summaryPage`, limpieza |
| `backend/src/mcp-structural-tools.ts` | `format` enum + descripción; `STRUCTURAL_VERSION = '1.19.0'` |
| `backend/tests/markdown-import.test.ts` | **Nuevo** |
| `backend/tests/fixtures/markdown/*` | **Nuevo**, sintético |
| `backend/tests/script-patch.test.ts`, `mcp.test.ts`, `studio-status.test.ts`, `run-workerd-mcp.mjs`, `run-workerd-workflow.mjs` | Casos nuevos y conteo/versión |
| `.gitignore` | `backend/tests/fixtures/private/` |
| `backend/MCP_CLAUDE.md`, `backend/README.md`, `skills/infinity-script-production/…` | Documentación del flujo barato |

**No se tocan:** `episode-numbering.ts`, `episode-number-model.ts`, `workflow*.ts`, `security.ts`, `document-sync.ts`, `drive*.ts`, la app WPF/MAUI.

---

## 9. Flujo de uso esperado tras el cambio (≈ 25K tokens)

1. `script_outline {includeMetadata:true, startScene:0}` → base (`hash`, `fingerprint`, `workflowVersion`) e identidad. Menos de 3K tokens.
2. Opcional: `import_script_markdown {dryRun:true, …}` → conteos y ambigüedades. Coste: el Markdown más ~0,5K.
3. `import_script_markdown {…, requestId}` → respuesta compacta. Coste: el Markdown más ~0,5K.
4. Si `guardadoDrive:false` → `save_script`.

El coste dominante es enviar el Markdown una vez, o dos con `dryRun`. Si se usa `dryRun` de forma habitual, conviene que el cliente lo omita cuando el maestro ya fue validado.

---

## 10. Criterio de terminado

- Las cuatro piezas implementadas según este documento y el plan aprobado por Ramón.
- `npm run check`, `npm test` y `npm run test:integration` en verde, con los casos nuevos visibles en la salida.
- Prueba de paridad M011 ejecutada con 0 diferencias, o, si no se pudo, indicado claramente que se omitió y por qué; si hubo diferencias, la lista completa.
- Ninguna aserción existente debilitada (solo el conteo de herramientas y la versión, de forma explícita).
- Informe final con:
  1. qué cambió, por archivo;
  2. cómo probarlo, con los comandos de § 7.4 y una llamada de ejemplo a `import_script_markdown`;
  3. qué queda pendiente: despliegue (separado; no lo hagas), prueba con el conector real y medición real de tokens.
