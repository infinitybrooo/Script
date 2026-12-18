# Fase B · Revisión y coordinación — Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Restaurar hitos compartidos como revisión nueva, asignar observaciones a cuentas reales con bandeja «Asignadas a mí», llevar la búsqueda de temporada y la continuidad de personaje a Windows y Android, y cerrar los dos pendientes de Android que dejó la fase A.

**Architecture:** El servidor (Codex) añade tres contratos sobre piezas existentes: la acción `restore` del tablero de revisiones en el Durable Object `ScriptRoom`, un espejo D1 de asignaciones con lista de miembros por producción, y rutas HTTP que reutilizan el escaneo puro de `mcp-editorial.ts`. Los modelos de cliente viven en `app/Core` para que Windows (pila propia) y Android (`app/Client`) los compartan; cada app aporta su interfaz (Claude).

**Tech Stack:** Cloudflare Worker (TypeScript, D1, Durable Objects SQLite), .NET 10 WPF, .NET MAUI Android, pruebas node:test, workerd local, Core/Client.Tests con `check(bool,string)`.

**Spec:** `design/PLAN_ACTUALIZACION_1.11_2026-12-17.md` (§4 Fase B, §5 reparto, §6 criterios) y CONTINUIDAD §33 (pendientes de la fase A).

## Global Constraints

- Rama `feature/b-revision` creada desde `feature/a-cola-drive` (873d59d); Codex trabaja en el worktree `D:\InfinityScript-b-servidor`, rama `feature/b-servidor`, también desde 873d59d.
- Unir `feature/b-servidor` en `feature/b-revision` requiere el permiso de Ramón.
- No publicar OTA ni desplegar el Worker; versión del MCP sigue 1.16.0 hasta la entrega (la numeración 1.17 la decide Ramón).
- Solo datos, catálogos y cuentas de ensayo; nunca capítulos del estudio. `sources/` es de solo lectura.
- Un conflicto nunca se resuelve solo: ambas versiones se respaldan antes de sobrescribir.
- Toda escritura compartida exige base vigente (`expectedFingerprint`) y `expectedWorkflowVersion`, e idempotencia por `requestId`, como `name_script_revision`.
- Conservar IDs de escenas y bloques, autoría (`m.name`, `m.sub`) y el historial.
- No cambiar la disposición del editor ni la fuente del manuscrito.
- Textos de interfaz y errores en español; códigos de error en inglés `snake_case`.
- Comprobar `checks.txt` además del código de salida.

## Review Focus

1. Restaurar por escenas cuando la escena ya no existe en la versión actual: debe volver en su posición relativa del hito, sin duplicar IDs.
2. Restaurar con alguien editando en vivo: la restauración entra como un cambio normal y los clientes conectados reciben el `snapshot`; la base obsoleta se rechaza con `review_base_changed`.
3. Asignar a una cuenta que pierde el acceso a la producción: la observación conserva el nombre visible, deja de contar en su bandeja y no rompe el tablero.
4. Búsqueda en temporada con un episodio cuyo Word/cgs falta o supera 5 MB: se omite con aviso en la página, no aborta toda la búsqueda.
5. Android con dos cuentas: el documento abierto de A nunca se publica con la sesión de B, ni siquiera si la sesión cambia mientras se prepara el Word.

---

## Reparto

| Tarea | Responsable | Rama |
|---|---|---|
| 1 · Restaurar hito (servidor) | Codex | feature/b-servidor |
| 2 · Asignaciones y miembros (servidor) | Codex | feature/b-servidor |
| 3 · Búsqueda y continuidad HTTP (servidor) | Codex | feature/b-servidor |
| 4 · Restaurar hito (Core + Windows + Android) | Claude | feature/b-revision |
| 5 · Observaciones asignadas (Core + apps) | Claude | feature/b-revision |
| 6 · Búsqueda y continuidad (Core + apps) | Claude | feature/b-revision |
| 7 · Android: resolver conflicto con Drive | Claude | feature/b-revision |
| 8 · Publicar el documento abierto con su autor | Claude | feature/b-revision |
| 9 · Verificación conjunta y revisión | Claude + Codex | feature/b-revision |

Codex no puede escribir el índice git del worktree ni abrir puertos locales: entrega el diff; Claude ejecuta `npm run test:integration`, revisa y hace los commits. Las tareas 4–6 empiezan por sus modelos y pruebas de Core contra el contrato; su integración real espera a la unión de la rama de Codex.

---

### Task 1: Restaurar un hito como revisión nueva (servidor)

**Files:**
- Modify: `backend/src/scene-reviews.ts` (función pura y acción)
- Modify: `backend/src/script-room.ts` (`sceneReviews` despacha `restore`; método de aplicación)
- Modify: `backend/src/mcp.ts`, `backend/src/mcp-structural-tools.ts` (herramienta `restore_script_revision`)
- Test: `backend/tests/scene-restore.test.ts` (nuevo), `backend/tests/run-workerd-mcp.mjs`

**Interfaces:**
- Produces: `export function restoredElements(current:Elements,milestone:Elements,sceneIds:readonly string[]|null):Elements` en `scene-reviews.ts`.
- Produces: acción `restore` en `POST /v1/projects/{p}/documents/{d}/workflow/reviews` con cuerpo `{action:'restore',milestoneId:string,sceneIds?:string[],expectedFingerprint:string,expectedWorkflowVersion:number,requestId:string}` → `{status:'accepted'|'duplicate',fingerprint:string,backupMilestoneId:string,restoredScenes:number}`.
- Produces: herramienta MCP `restore_script_revision` (write, ámbito `scripts:write`) con los mismos campos.
- Errores: `milestone_missing` 404, `review_base_changed` 409, `editor_required`/`workflow_edit_forbidden` 403, `review_request_reused` 409, `restore_scene_missing` 422 (escena pedida que no está en el hito).

- [ ] **Step 1: Write the failing unit tests** en `scene-restore.test.ts`:
  - `restoredElements(current, milestone, null)` devuelve exactamente los elementos activos del hito.
  - Con `sceneIds:['s2']` solo cambian `s2` y sus bloques; `s1` y `s3` quedan como en `current`.
  - Una escena del hito ausente en `current` vuelve tras la escena anterior que sí existe (o al principio si ninguna); ningún ID aparece dos veces.
  - Una escena pedida que no existe en el hito lanza `restore_scene_missing`.
- [ ] **Step 2: Run** `cd backend && node --test tests/scene-restore.test.ts` (o el runner de `npm test`). Expected: FAIL, `restoredElements` no exportada.
- [ ] **Step 3: Implement `restoredElements`** reutilizando `activeElements` y el orden de escenas/bloques del modelo (`script-model.ts`); los elementos sustituidos conservan su clave y suben `revision`.
- [ ] **Step 4: Implement la acción `restore`** en `ScriptRoom.sceneReviews`: `workflow.assert(...,'edit',expectedWorkflowVersion)`, misma comprobación de base que la acción `name` (`review_base_changed`), idempotencia por `requestId` en `review_events`, crea antes un hito automático «Antes de restaurar «{nombre}»», escribe los elementos cambiados como en `structuralApply` (`script-room.ts:360-366`) con fila de `history` (`m.name`, `m.sub`, kind `'change'`, detalle «Restauración de «{nombre}» · N escenas»), llama `this.workflow.changed()` y difunde `{type:'snapshot'}`.
- [ ] **Step 5: Add integración** en `run-workerd-mcp.mjs`: restaurar completo y por escena, rechazo por base obsoleta, repetición con el mismo `requestId` → `duplicate`, lector → `editor_required`, existe el hito previo y la historia muestra al autor.
- [ ] **Step 6: Run** `npm run check && npm test && npm run test:integration`. Expected: sin fallos; las líneas nuevas aparecen como PASS.
- [ ] **Step 7: Commit** «Restaurar un hito compartido como revisión nueva».

### Task 2: Observaciones asignadas a cuentas (servidor)

**Files:**
- Create: `backend/migrations/0020_review_assignments.sql`
- Modify: `backend/src/scene-reviews.ts`, `backend/src/administration.ts` (ruta de miembros), `backend/src/index.ts`, `backend/src/mcp.ts`
- Test: `backend/tests/review-assignments.test.ts` (nuevo), `backend/tests/run-workerd-mcp.mjs`

**Interfaces:**
- Produces: `GET /v1/projects/{p}/members` → `[{sub:string,name:string,role:string}] (los mismos roles que `project_permissions`)`, visible para cualquier miembro con lectura de esa producción (no solo administración).
- Produces: `scene_notes` gana `assignee_sub TEXT` (columna añadida de forma idempotente en el SQLite del DO). Las acciones `add` y `update` aceptan `assigneeSub?:string|null`; el servidor valida que tenga al menos rol de comentario en la producción (`review_assignee_invalid` 422) y guarda también su nombre visible en `assignee`.
- Produces: D1 `review_assignments(project_id,document_id,note_id,assignee_sub,status,updated_at, PRIMARY KEY(project_id,document_id,note_id))`, actualizada en cada `add`/`update` desde el DO.
- Produces: `GET /v1/projects/{p}/assignments?mine=1` → `{items:[{documentId,noteId,anchor,text,status,updatedAt}],byDocument:{[documentId]:number}}` (solo abiertas; excluye documentos sin lectura).
- Produces: `list` del tablero devuelve `assigneeSub` en cada nota y `mine` (abiertas asignadas al actor).
- MCP: `add_scene_note`/`update_scene_note` aceptan `assigneeSub`; nueva herramienta de lectura `review_assignments`.

- [ ] **Step 1: Write failing tests**: la migración crea la tabla; `add` con `assigneeSub` de un miembro guarda sub y nombre; con un sub ajeno → `review_assignee_invalid`; `update` con `assigneeSub:null` quita el responsable y sale de la bandeja; resolver la nota la saca de `mine`; una nota antigua sin `assignee_sub` sigue listándose.
- [ ] **Step 2: Run** `npm test`. Expected: FAIL.
- [ ] **Step 3: Implement** migración, columna idempotente, validación y espejo D1 (el DO escribe en D1 tras confirmar la nota; un fallo de D1 no deshace la nota y se reintenta en la siguiente escritura de esa nota).
- [ ] **Step 4: Implement** `/members` y `/assignments` con los permisos de `administration.ts`.
- [ ] **Step 5: Integración**: editor asigna a un comentarista; el comentarista ve la nota en `/assignments?mine=1` con su contador; un lector no puede asignar.
- [ ] **Step 6: Run** `npm run check && npm test && npm run test:integration`. Expected: sin fallos.
- [ ] **Step 7: Commit** «Asignar observaciones a cuentas del estudio».

### Task 3: Búsqueda en la temporada y continuidad por HTTP (servidor)

**Files:**
- Create: `backend/src/editorial-search.ts`
- Modify: `backend/src/mcp.ts` (usa la nueva función), `backend/src/index.ts`
- Test: `backend/tests/editorial-search.test.ts` (nuevo), `backend/tests/mcp-editorial.test.ts`

**Interfaces:**
- Produces: `export async function seasonQuery(env:Env,user:User,token:string,project:string,args:SeasonArgs,http:Fetcher):Promise<SeasonPage>` con el bucle que hoy vive en `mcp.ts:171-189` (3 documentos por llamada, 20 resultados, cursor `{documentOffset,matchOffset}`).
- Produces: `POST /v1/projects/{p}/season/search` con `{mode:'search'|'continuity',query?:string,characterId?:string,season:number,throughEpisode?:number,cursor?:{documentOffset:number,matchOffset:number}}` (como las herramientas MCP: en `search` `query` es obligatorio y `characterId` filtra; en `continuity` `characterId` y `throughEpisode` son obligatorios; `skipped.reason` ∈ `document_too_large`, `document_missing`, `hash_mismatch`` → `{hits:[{documentId,season,episode,title,sceneId,blockId,anchor,speaker,text,modality}],skipped:[{documentId,reason}],next:cursor|null}`.
- `search_season` y `character_continuity` del MCP devuelven lo mismo que antes (sus pruebas no cambian).

- [ ] **Step 1: Write failing tests**: la ruta devuelve los mismos resultados que la herramienta MCP para el mismo fixture; paginación estable; un documento ausente o mayor de 5 MB aparece en `skipped` y la búsqueda sigue; sin lectura de la producción → 403.
- [ ] **Step 2: Run** `npm test`. Expected: FAIL.
- [ ] **Step 3: Implement** la extracción a `editorial-search.ts` sin cambiar el comportamiento MCP; añadir `skipped` en lugar de abortar.
- [ ] **Step 4: Run** `npm run check && npm test && npm run test:integration`. Expected: sin fallos, incluidas las pruebas existentes de `mcp-editorial.test.ts`.
- [ ] **Step 5: Commit** «Exponer la búsqueda de temporada y la continuidad a las apps».

### Task 4: Restaurar un hito desde Windows y Android

**Files:**
- Modify: `app/Core/SceneReviews.cs` (método `Restore`)
- Modify: `app/SceneReviewWindow.cs`, `app/Mobile/SceneReviewPage.cs`
- Test: `app/Client.Tests/SceneReviewTests.cs`

**Interfaces:**
- Consumes: acción `restore` de la Task 1.
- Produces: `public Task<RestoreResult> Restore(ReviewBoard board,NamedRevision milestone,IReadOnlyList<string>? sceneIds)` y `public sealed record RestoreResult(string Status,string Fingerprint,string BackupMilestoneId,int RestoredScenes)` en `SceneReviews.cs`, con el mismo reuso de `requestId` que `Change`.

- [ ] **Step 1: Write failing tests** en `SceneReviewTests.cs` con el `send` simulado: el cuerpo enviado lleva `action:"restore"`, `milestoneId`, `sceneIds` (o lo omite si es completo), `expectedFingerprint` y `expectedWorkflowVersion` del tablero; reintentar tras un error reutiliza el `requestId`; `review_base_changed` se traduce al mensaje «La versión cambió; actualiza la bandeja y vuelve a comparar».
- [ ] **Step 2: Run** `.\.tools\dotnet\dotnet.exe run --project app/Client.Tests`. Expected: error de compilación (`Restore` no existe).
- [ ] **Step 3: Implement** `Restore`.
- [ ] **Step 4: Windows:** en la comparación de revisiones, botones «Restaurar esta revisión» y «Restaurar escenas seleccionadas», solo si `canName`; confirmación que dice que se creará un hito previo; tras aceptar, recargar el tablero.
- [ ] **Step 5: Android:** las mismas dos acciones en `SceneReviewPage` con selección de escenas por casillas.
- [ ] **Step 6: Run** Client.Tests, compilación WPF y Android, y `--verify-ui-refresh` y `--verify-workflow`. Expected: sin fallos; captura de la ventana de revisiones intacta.
- [ ] **Step 7: Commit** «Restaurar hitos desde Windows y Android».

### Task 5: Observaciones asignadas en las apps

**Files:**
- Modify: `app/Core/SceneReviews.cs` (`SceneNote.AssigneeSub`, `ReviewBoard.Mine`, `Add`/`Update` con `assigneeSub`)
- Create: `app/Core/ReviewAssignments.cs` (records `StudioMember`, `AssignmentPage`)
- Modify: `app/WorkflowAccount.cs`, `app/Client/WorkflowClient.cs` (métodos `Members` y `Assignments`)
- Modify: `app/SceneReviewWindow.cs`, `app/Mobile/SceneReviewPage.cs`, listas de episodios en Windows (`ApiProduction`/biblioteca) y Android (`StudioLibrary.cs`)
- Test: `app/Client.Tests/SceneReviewTests.cs`

**Interfaces:**
- Consumes: `/members`, `/assignments?mine=1` y `assigneeSub` de la Task 2.
- Produces: `public sealed record StudioMember(string Sub,string Name,string Role)`; `public sealed record AssignmentPage(IReadOnlyList<AssignedNote> Items,IReadOnlyDictionary<Guid,int> ByDocument)`.

- [ ] **Step 1: Write failing tests**: JSON de 1.10 sin `assigneeSub` sigue leyéndose; `Add` envía `assigneeSub`; `Update` con responsable vacío envía `null`; `AssignmentPage` agrega el contador por documento.
- [ ] **Step 2: Run** Client.Tests. Expected: FAIL.
- [ ] **Step 3: Implement** modelos y clientes.
- [ ] **Step 4: Interfaz:** el responsable se elige de la lista de miembros (con «Sin responsable»); filtro «Asignadas a mí» en el tablero; contador por episodio en la lista de episodios de ambas apps.
- [ ] **Step 5: Run** Client.Tests, compilaciones y verificadores `--verify-ui-refresh`, `--verify-workflow`; Android en emulador con cuentas de ensayo. Expected: sin fallos.
- [ ] **Step 6: Commit** «Bandeja de observaciones asignadas en Windows y Android».

### Task 6: Búsqueda en la temporada y continuidad en las apps

**Files:**
- Create: `app/Core/SeasonSearch.cs` (records y paginación)
- Modify: `app/ApiProduction.cs` (Windows), `app/Client/StudioClient.cs` (Android)
- Create: `app/SeasonSearchWindow.cs`, `app/Mobile/SeasonSearchPage.cs`
- Test: `app/Client.Tests/SeasonSearchTests.cs` (nuevo, registrado en `Program.cs`)

**Interfaces:**
- Consumes: `POST /season/search` de la Task 3.
- Produces: `public sealed record SeasonHit(Guid DocumentId,int Season,string Episode,string Title,string SceneId,string BlockId,string Anchor,string? Speaker,string Text,string? Modality)`; `public sealed record SeasonPage(IReadOnlyList<SeasonHit> Hits,IReadOnlyList<SkippedDocument> Skipped,SeasonCursor? Next)`.

- [ ] **Step 1: Write failing tests**: decodificar una página con `skipped`; pedir la siguiente página reenvía el cursor tal cual; el modo continuidad exige personaje.
- [ ] **Step 2: Run** Client.Tests. Expected: FAIL.
- [ ] **Step 3: Implement** modelos y llamadas.
- [ ] **Step 4: Interfaz:** «Buscar en la temporada» y «Continuidad del personaje» desde la producción; cada resultado abre el episodio en su escena y bloque; los documentos omitidos se listan con su motivo.
- [ ] **Step 5: Run** Client.Tests, compilaciones, `--verify-ui-refresh`; emulador. Expected: sin fallos.
- [ ] **Step 6: Commit** «Buscar en la temporada y seguir la continuidad desde las apps».

### Task 7: Android · resolver un conflicto con Drive

**Files:**
- Create: `app/Client/DriveConflictResolver.cs`
- Create: `app/Mobile/DriveConflictPage.cs`
- Modify: `app/Mobile/DriveQueuePage.cs` (los `.conflict` muestran «Resolver versiones»)
- Test: `app/Client.Tests/PendingDriveTests.cs`

**Interfaces:**
- Consumes: `StudioClient.Documents`, `Download`, `DownloadWord`, `Publish`; `PendingDriveQueue.Complete`.
- Produces: `public sealed class DriveConflictResolver(StudioClient api,Func<ScriptProject,IReadOnlyList<Character>> cast)` con `Task<DriveConflictView> Inspect(string path,CancellationToken ct)` y `Task Resolve(string path,DriveConflictView view,bool keepLocal,string backupRoot,CancellationToken ct)`.

- [ ] **Step 1: Write failing tests** (HTTP simulado como en `Program.cs`): `Resolve(keepLocal:true)` respalda `local.cgs.json`, `drive.cgs.json` y `drive.docx`, publica con `baseHash` = hash remoto y limpia `.pending`, `.conflict`, `.drive.json` y la cola; `keepLocal:false` sustituye la copia local por la de Drive tras respaldar; si la copia local cambió entre `Inspect` y `Resolve`, falla sin tocar nada; si la identidad o el hash de Drive no coinciden, falla sin tocar nada.
- [ ] **Step 2: Run** Client.Tests. Expected: FAIL.
- [ ] **Step 3: Implement** siguiendo `ApiSyncWindow.ResolveApiConflict` (Windows) paso a paso.
- [ ] **Step 4: Interfaz** con «Publicar la versión de este dispositivo», «Continuar con la versión de Drive» y «Decidir después»; tras resolver, la retención del documento abierto se reconstruye desde el recibo nuevo (como la corrección F5 de Windows).
- [ ] **Step 5: Run** Client.Tests, compilación Android y recorrido en emulador con un conflicto de ensayo. Expected: sin fallos; capturas.
- [ ] **Step 6: Commit** «Resolver en Android un conflicto entre la copia local y Drive».

### Task 8: Publicar el documento abierto solo con la cuenta de su autor

**Files:**
- Modify: `app/Client/StudioClient.cs` (`Publish` y `Send` con `expectedSub`)
- Modify: `app/Mobile/DriveAutosave.cs`, `app/AutomaticDriveSave.cs`, `app/ApiProduction.cs`
- Test: `app/Client.Tests/PendingDriveTests.cs`

**Interfaces:**
- Produces: parámetro opcional `string? expectedSub=null` en `StudioClient.Publish(...)`; `Send` lo compara con la instantánea `used` antes de la petición y lanza `DriveHoldException(DriveHold.Session,"account_changed","La cuenta cambió; pendiente para su autor")`.

- [ ] **Step 1: Write failing tests**: `Publish` con `expectedSub` distinto de la sesión no envía ninguna petición y lanza la retención; cambiar `Session` entre la preparación y el envío también la lanza; con `expectedSub` igual publica.
- [ ] **Step 2: Run** Client.Tests. Expected: FAIL.
- [ ] **Step 3: Implement** en `StudioClient`.
- [ ] **Step 4: Android:** `AutoPublish` toma el autor de `PendingDriveQueue.Read(path)?.Owner` (o la sesión actual si no hay trabajo) y lo pasa como `expectedSub`; si ya es otra cuenta, retiene por sesión sin preparar el Word. **Windows:** antes de `PublishDocument` usar `PendingDriveQueue.BelongsTo(session.Path, owner)` además de `session.QueueOwner`, y repetir la comparación justo antes del envío en `ApiProduction`.
- [ ] **Step 5: Run** Client.Tests, Core, compilaciones, `--verify-api-sync` y `--verify-session-recovery`. Expected: sin fallos.
- [ ] **Step 6: Commit** «Publicar el documento abierto solo con la cuenta de su autor».

### Task 9: Verificación conjunta y revisión

- [ ] **Step 1:** Con el permiso de Ramón, unir `feature/b-servidor` en `feature/b-revision`.
- [ ] **Step 2: Run** backend `npm run check`, `npm test`, `npm run test:integration`; `app/Tests`; `app/Client.Tests`; WPF Debug y Release con `--verify-workflow`, `--verify-ui-refresh`, `--verify-api-sync`, `--verify-sync-review`, `--verify-session-recovery`, `--verify-document-tabs`; Android Release. Expected: sin fallos y `checks.txt` sin FAILED.
- [ ] **Step 3:** Recorrido en emulador (APK `.qa`) contra workerd local con cuentas de ensayo: restaurar por escena, asignar y ver «Asignadas a mí», buscar en la temporada, resolver un conflicto con Drive, cambiar de cuenta con un documento pendiente. Registrar dispositivo, versión y capturas.
- [ ] **Step 4:** Revisión de toda la rama con `infinity-regression-reviewer` y segunda pasada de solo lectura de Codex, ambas con el Review Focus de este plan.
- [ ] **Step 5:** Sección 34 en `CONTINUIDAD_INFINITY_SCRIPT.md`. No publicar.
