# Fase A · Fiabilidad del guardado — Plan de implementación

> **Para agentes:** SUB-SKILL REQUERIDA: usar superpowers:subagent-driven-development o superpowers:executing-plans para implementar este plan tarea por tarea. Los pasos usan casillas (`- [ ]`).

**Objetivo:** que la cola de Drive distinga lo que puede reintentar sola de lo que necesita a una persona; que Android procese la cola en segundo plano; y que el Worker gaste menos CPU y menos escrituras de D1.

**Arquitectura:** las retenciones (`DriveHold`) se definen en Core, que comparten Windows y Android. WPF **no** referencia `app/Client`, porque tiene su propia pila de colaboración (`NativeCollaboration.cs`, `ApiProduction.cs`). Por eso la política común vive en Core y cada plataforma traduce sus propios errores de API a esa política. El backend recibe dos ajustes locales y acotados.

**Tecnología:** C# .NET 10 (Core, Client, WPF y MAUI), AndroidX WorkManager y TypeScript en Cloudflare Workers con D1 y Durable Objects.

**Especificación:** `design/PLAN_ACTUALIZACION_1.11_2026-12-17.md`, sección 4, fase A (A1–A4).

## Ajustes respecto al diseño tras leer el código

- **A2 se reduce.** El diseño proponía un coordinador único en `app/Client`, pero Windows no usa `app/Client`. Unificar las dos pilas sería una reescritura. En la 1.11 se comparte la *política*: retenciones, causas y reintentos, en Core. La unificación completa queda fuera.
- **M3 baja de prioridad.** El riesgo era un cierre de la app justo después de subir y antes de guardar el recibo. Android y la cola cerrada ya adoptan el recibo de Drive comparando el contenido. Windows, ante `document_conflict`, descarga y compara el resumen del contenido (`ApiProduction.cs:22`). No se añade un registro de fases. La tarea 3 incluye una prueba de ese caso.
- **La espera de Android tras `FlushLive` no diverge.** Lo indicó Codex, pero `LivePages.cs:12` ya espera hasta 100 × 100 ms dentro de `FlushLive`. No hace falta cambiarlo.

## Restricciones globales

- No se publica OTA ni se despliega el Worker. Solo se prepara y se verifica en local (`infinity-release` aparte, con orden expresa).
- Solo datos y cuentas de ensayo; nunca capítulos del estudio.
- Leer `checks.txt` además del código de salida en los verificadores WPF.
- SchemaVersion 5 sin cambios. Los `.queue.json` existentes deben seguir cargando.
- Textos de interfaz en español, con el tono actual («copia conservada», «se volverá a intentar»).
- No cambiar la disposición del editor ni la fuente del manuscrito.
- Backend: no leer el cuerpo de la petición en el router MCP (sin `request.text`/`json`), no ampliar permisos y no relajar las bases.
- Un conflicto **nunca** se resuelve solo: el reintento conserva siempre las dos versiones.

## Puntos de revisión

1. **El autor resuelve el conflicto** («Comparar con Drive» y elige una versión): la retención debe liberarse y el capítulo publicarse; no puede quedar bloqueado para siempre. Prueba en la tarea 3.
2. **Actualización desde 1.10** con archivos `.queue.json` sin los campos nuevos: deben cargar con `Hold=None`. Prueba en la tarea 1.
3. **La sesión caduca, la cola queda retenida por sesión y el autor vuelve a entrar:** debe reintentar enseguida, sin esperar 10 minutos. Prueba en la tarea 1 (`ReleaseSessionHolds`).
4. **En Android, el trabajador en segundo plano y la página procesan la cola a la vez:** solo una pasada debe publicar. Prueba en la tarea 4.
5. **Cambio de cuenta con trabajos retenidos:** otra cuenta no publica ni libera las retenciones ajenas. Prueba en la tarea 1.

## Reparto

| Tarea | Responsable | Rama/worktree |
|---|---|---|
| 1, 2, 3, 4 | Claude | `feature/a-cola-drive` |
| 5, 6 | Codex | `feature/a-worker-cpu` (worktree propio, archivos disjuntos) |
| 7 | Claude, más una revisión independiente de Codex | `feature/a-cola-drive`, tras fusionar la rama de Codex con permiso del autor |

---

### Tarea 1: retenciones tipificadas en la cola (Core)

**Archivos:**
- Crear: `app/Core/DriveHold.cs`
- Modificar: `app/Core/PendingDriveQueue.cs`, `app/Core/SyncDiagnostics.cs`
- Pruebas: `app/Client.Tests/PendingDriveTests.cs`

**Interfaces que produce:**
```csharp
public enum DriveHold { None, Session, Person }
public sealed class DriveHoldException(DriveHold hold, string code, string message) : IOException(message)
{ public DriveHold Hold => hold; public string Code => code; }
// Campos nuevos al final, con valores por defecto, para leer los JSON antiguos:
public sealed record PendingDriveJob(Guid DocumentId, Guid ProjectId, string? Owner, string Generation, int Attempts,
    DateTimeOffset RetryAt, string Status, DriveHold Hold = DriveHold.None, string? Code = null, DateTimeOffset? LastAttempt = null);
public static TimeSpan PendingDriveQueue.Backoff(int attempts, double jitter); // jitter ∈ [0.8, 1.2]
public static void PendingDriveQueue.ReleaseSessionHolds(IEnumerable<string> paths, string owner);
// Al final de SyncDiagnostics: DriveHold Hold = DriveHold.None
```

**Reglas:**
- `Person` → `RetryAt = DateTimeOffset.MaxValue`.
- `Session` → `ahora + 10 min`.
- Los demás fallos → `Backoff(attempts, Random.Shared.NextDouble()*0.4+0.8)`, que da `min(120 s, 5·2^(n−1)) × jitter`.
- `Retry(path)` y `Track(...)` (generación nueva) ponen `Hold=None`.
- Las excepciones propias de la cola pasan a ser `DriveHoldException(Person, …)` con estos códigos: `conflict` («Conflicto por revisar»), `local_missing` («No se encuentra la copia local») e `identity_changed` («La identidad local cambió; revisa el guion»).
- «Falta el recibo» y «Pendiente» siguen siendo transitorios.
- El `catch` captura también `DriveHoldException` y guarda `Hold`, `Code`, `LastAttempt=ahora` y `Status=mensaje`.

- [ ] **Paso 1: escribir las pruebas que deben fallar**, añadidas al final de `PendingDriveTests.Run` con el estilo `check(...)` actual:

```csharp
var held=New("held");File.WriteAllText(held.Path+".conflict","review");called=false;
await restarted.RunOne([held.Path],_=>false,owner,(p,j)=>{called=true;return Task.FromResult(true);},now);
await restarted.RunOne([held.Path],_=>false,owner,(p,j)=>{called=true;return Task.FromResult(true);},now.AddDays(3));
check(!called&&PendingDriveQueue.Read(held.Path) is {Hold:DriveHold.Person,Code:"conflict"} h&&h.RetryAt==DateTimeOffset.MaxValue,"A conflict is held for a person and never retried by time");
File.Delete(held.Path+".conflict");PendingDriveQueue.Retry(held.Path);
await restarted.RunOne([held.Path],_=>false,owner,(p,j)=>{Receipt(p);return Task.FromResult(true);},now);
check(!File.Exists(held.Path+".pending")&&PendingDriveQueue.Read(held.Path)==null,"Resolving the conflict and retrying releases the hold and publishes");

var session=New("session");await restarted.RunOne([session.Path],_=>false,owner,(p,j)=>throw new DriveHoldException(DriveHold.Session,"session","Inicia sesión de nuevo"),now);
check(PendingDriveQueue.Read(session.Path) is {Hold:DriveHold.Session} s&&s.RetryAt>=now.AddMinutes(10)&&s.LastAttempt!=null,"A session hold waits ten minutes instead of the short backoff");
PendingDriveQueue.ReleaseSessionHolds([session.Path],"other-account");check(PendingDriveQueue.Read(session.Path)!.Hold==DriveHold.Session,"Another account cannot release a held job");
PendingDriveQueue.ReleaseSessionHolds([session.Path],owner);check(PendingDriveQueue.Read(session.Path) is {Hold:DriveHold.None} r&&r.RetryAt==default,"Signing in again releases session holds immediately");

check(PendingDriveQueue.Backoff(1,1)==TimeSpan.FromSeconds(5)&&PendingDriveQueue.Backoff(10,1)==TimeSpan.FromSeconds(120)&&PendingDriveQueue.Backoff(3,0.8)==TimeSpan.FromSeconds(16)&&PendingDriveQueue.Backoff(3,1.2)==TimeSpan.FromSeconds(24),"Transient backoff is exponential, capped at 120 s and jittered within ±20%");

var legacy=New("legacy");File.WriteAllText(PendingDriveQueue.StatePath(legacy.Path),$$"""{"DocumentId":"{{legacy.Doc.Id}}","ProjectId":"{{project}}","Owner":"{{owner}}","Generation":"g","Attempts":2,"RetryAt":"0001-01-01T00:00:00+00:00","Status":"En cola para Drive"}""");
check(PendingDriveQueue.Read(legacy.Path) is {Hold:DriveHold.None,Code:null,Attempts:2},"Queue entries written by 1.10 load without the new fields");

var heldDiag=SyncDiagnostics.Inspect(held.Path,false,StudioSync.Unknown,null,null,null,0,PendingDriveQueue.Read(session.Path)! with{Hold=DriveHold.Person,RetryAt=DateTimeOffset.MaxValue});
check(heldDiag.Hold==DriveHold.Person&&heldDiag.RetryAt==null,"Diagnostics show a person hold without a misleading retry time");
```

- [ ] **Paso 2: comprobar que fallan**
  Ejecutar: `.\.tools\dotnet\dotnet.exe run --project app/Client.Tests`
  Esperado: error de compilación (`DriveHold` no existe).

- [ ] **Paso 3: implementar** `DriveHold.cs` y los cambios en `PendingDriveQueue` y `SyncDiagnostics` según las reglas anteriores.
  - `SyncDiagnostics.Inspect` copia `job.Hold` y devuelve `RetryAt=null` cuando `Hold==Person`.
  - `Details()` añade «requiere tu revisión» para `Person` y «esperando inicio de sesión» para `Session`.
  - Antes del `foreach`, `RunOne` salta los trabajos con `Hold==Person`, sin llegar a la red.

- [ ] **Paso 4: comprobar que pasan**
  Ejecutar: `.\.tools\dotnet\dotnet.exe run --project app/Client.Tests` y `.\.tools\dotnet\dotnet.exe run --project app/Tests`
  Esperado: todas las líneas `PASS`, sin excepción. Las pruebas anteriores de la cola siguen pasando.

- [ ] **Paso 5: commit** — `git commit -m "Retener en la cola de Drive los casos que requieren a una persona o una sesión"`

### Tarea 2: errores de API → retenciones en la cola cerrada (Client)

**Archivos:**
- Crear: `app/Client/DriveHolds.cs`
- Modificar: `app/Client/ClosedDrivePublisher.cs`
- Pruebas: `app/Client.Tests/PendingDriveTests.cs`

**Interfaces:**
- Consume: `DriveHold` y `DriveHoldException` (tarea 1).
- Produce: `public static Exception DriveHolds.FromApi(StudioApiException ex)`.

**Correspondencia:**

| Error de API | Retención | Código |
|---|---|---|
| `Status 401` | `Session` | `session` |
| `Code` `drive_reauthorization_required` o `drive_not_connected` | `Session` | `drive_admin` |
| `Status 409` + `Code=="document_conflict"` | `Person` | `conflict` |
| `Status 403` o `WorkflowMessages.IsWorkflow(Code)` | `Person` | `permission` |
| Cualquier otro | — | se devuelve la misma excepción |

En `Publish`:
- `throw new IOException("Tu cuenta no puede editar este proyecto")` y el caso `workflow_edit_forbidden` pasan a `DriveHoldException(Person,"permission",…)`.
- `link.Conflict` y el `catch` de `document_conflict` lanzan `DriveHoldException(Person,"conflict",…)`; se conserva la escritura de `.conflict`.
- Si cambia la identidad, se lanza `DriveHoldException(Person,"identity_changed",…)`.
- El resto de `StudioApiException` se envuelve con `throw DriveHolds.FromApi(ex)`.

- [ ] **Paso 1: prueba que debe fallar**
```csharp
check(DriveHolds.FromApi(new StudioApiException(401,"x")) is DriveHoldException{Hold:DriveHold.Session,Code:"session"}
 &&DriveHolds.FromApi(new StudioApiException(503,"x",code:"drive_reauthorization_required")) is DriveHoldException{Hold:DriveHold.Session,Code:"drive_admin"}
 &&DriveHolds.FromApi(new StudioApiException(409,"x",code:"document_conflict")) is DriveHoldException{Hold:DriveHold.Person,Code:"conflict"}
 &&DriveHolds.FromApi(new StudioApiException(403,"x")) is DriveHoldException{Hold:DriveHold.Person,Code:"permission"}
 &&DriveHolds.FromApi(new StudioApiException(503,"x")) is StudioApiException{Status:503},
 "Closed-queue API errors map to session, person or transient handling");
```
(Ajustar el constructor al real de `StudioApiException` en `app/Client/StudioClient.cs`.)

- [ ] **Paso 2: comprobar que falla** — `.\.tools\dotnet\dotnet.exe run --project app/Client.Tests` → no compila.
- [ ] **Paso 3: implementar** `DriveHolds.FromApi` y los cambios en `Publish`.
- [ ] **Paso 4: comprobar que pasa** — mismo comando, todas las líneas `PASS`.
- [ ] **Paso 5: commit** — `git commit -m "Traducir los errores del estudio a retenciones en la cola cerrada"`

### Tarea 3: retenciones en el documento abierto (Windows y Android)

**Archivos:**
- Modificar: `app/Core/DriveSaveState.cs`, `app/AutomaticDriveSave.cs`, `app/Mobile/DriveAutosave.cs`
- Modificar (llamadas de inicio de sesión y de «Sincronizar y reintentar»): localizar con `rg -n "PendingDriveQueue.Retry|ProcessClosedDrive\(true" app`
- Pruebas: `app/Tests/DriveChecks.cs`

**Interfaces:**
- Consume: `DriveHold`, `PendingDriveQueue.ReleaseSessionHolds` (tarea 1).
- Produce:
  - `public DriveHold Hold {get;}`
  - `public void DriveSaveState.Held(DriveHold hold, string reason, DateTimeOffset now)`
  - `public void DriveSaveState.Release()`

**Comportamiento:**
- `Held(Person,…)` → `RetryAt=MaxValue` y `Error=reason`.
- `Held(Session,…)` → `RetryAt=ahora+10 min`.
- `Release()` y `Confirm()` ponen `Hold=None` y `RetryAt=default`.
- `Due(now, force:true)` sigue permitiendo «Guardar en Drive ahora»; el guardado manual libera la retención.
- `Describe` muestra «Drive pendiente · requiere tu revisión: …» cuando `Hold==Person`.

**Windows** (`SaveAutomaticDrive`, `catch`):
- `live.Conflict` o «El guion cambió en Drive…» → `Held(Person,"conflicto; conserva ambas versiones")`.
- `WorkflowApiException` → `Held(Person, mensaje)`.
- «Inicia sesión…» → `Held(Session,"inicia sesión de nuevo")`.
- Lo demás → `Failed`, como ahora.

**Android** (`AutoPublish`, `catch`):
- `401` → `Session`.
- `drive_reauthorization_required` o `drive_not_connected` → `Session`.
- `409` con un código distinto de `shared_document_changed` → `Person`.
- `live.Conflict` → `Person`.

**En ambos clientes:**
- Tras un inicio de sesión correcto, llamar a `PendingDriveQueue.ReleaseSessionHolds(workspacePaths, sub)` y a `Release()` en los estados retenidos por sesión.
- Al resolver un conflicto (ventana o página de comparación, cuando se borra `.conflict`), llamar a `PendingDriveQueue.Retry(path)` y a `Release()`.

- [ ] **Paso 1: pruebas que deben fallar** en `DriveChecks.Run`:
```csharp
var t0=DateTimeOffset.UtcNow;
var held=new DriveSaveState();held.Observe("a",t0);held.Held(DriveHold.Person,"conflicto",t0);
check(!held.Due(t0.AddDays(2))&&held.Due(t0,force:true)&&held.Label.Contains("requiere tu revisión"),"Open-document conflicts wait for a person but manual save stays available");
held.Release();check(held.Hold==DriveHold.None&&held.Due(t0.AddMinutes(1)),"Releasing a hold makes the document due again");
var session=new DriveSaveState();session.Observe("b",t0);session.Held(DriveHold.Session,"inicia sesión",t0);
check(!session.Due(t0.AddMinutes(9))&&session.Due(t0.AddMinutes(10).AddSeconds(1)),"A session hold retries after ten minutes");
session.Confirm("b",t0);check(session.Hold==DriveHold.None&&!session.Pending,"A confirmed receipt clears any hold");
```
- [ ] **Paso 2: comprobar que fallan** — `.\.tools\dotnet\dotnet.exe run --project app/Tests` → no compila.
- [ ] **Paso 3: implementar** `DriveSaveState` y después los dos `catch`, el inicio de sesión y la resolución de conflictos.
- [ ] **Paso 4: verificar**
  - `.\.tools\dotnet\dotnet.exe run --project app/Tests` y `… app/Client.Tests` → todas las líneas `PASS`.
  - `.\.tools\dotnet\dotnet.exe build app/CheatGuys.Script.csproj -c Debug` → 0 errores.
  - Verificadores: DLL Debug con `--verify-document-tabs <carpeta nueva>` y `--verify-ui-refresh <carpeta nueva>` → leer `checks.txt` de cada carpeta: ninguna línea `FAILED`. Revisar las capturas compacta y normal.
  - `.\.tools\dotnet\dotnet.exe build app/Mobile -f net10.0-android -c Debug` → 0 errores.
- [ ] **Paso 5: commit** — `git commit -m "Retener el guardado del documento abierto ante conflicto o sesion caducada"`

### Tarea 4: cola de Drive en segundo plano en Android (WorkManager)

**Archivos:**
- Crear: `app/Mobile/ClosedDriveRunner.cs` (lógica independiente de la página), `app/Mobile/Platforms/Android/DriveQueueWorker.cs`
- Modificar: `app/Mobile/ClosedDriveQueue.cs` (delegar en el runner), el `.csproj` de Mobile (paquete `Xamarin.AndroidX.Work.Runtime`, la versión estable compatible con net10.0-android que resuelva NuGet), `App`/`MainApplication` (programar el trabajo), `app/Mobile/VisualReviewFixture.cs` si hace falta un escenario QA.
- Pruebas: `app/Client.Tests/PendingDriveTests.cs` (concurrencia), emulador con la APK Debug `.qa`.

**Interfaces:**
- Consume: `PendingDriveQueue`, `ClosedDrivePublisher`, `DriveHolds` (tareas 1 y 2).
- Produce:
  - `static class ClosedDriveRunner`
  - `public static PendingDriveQueue Queue { get; }`: instancia **única** del proceso, para que la página y el trabajador compartan el semáforo.
  - `public static Task<bool> RunOnce(StudioClient api, DocumentWorkspace workspace, Func<ScriptProject, IReadOnlyList<Character>?> cast, Func<string,bool> active, CancellationToken token)`

**Reglas:**
- El trabajador solo actúa con una sesión restaurable desde SecureStorage y no caducada. Nunca muestra una interfaz ni pide credenciales.
- Restricción: `NetworkType.Connected`.
- `PeriodicWorkRequest` de 15 min, con nombre único y `ExistingPeriodicWorkPolicy.Keep`. Además, un `OneTimeWorkRequest` al pasar la app a segundo plano (`OnSleep`), con nombre único y `ExistingWorkPolicy.Replace`.
- **Reparto:** `PublicationCast` depende del estado de la página. Si `cast` devuelve `null` (catálogo de la producción no disponible en caché), el trabajador **omite** ese trabajo y lo deja pendiente. Nunca publica un Word sin el reparto completo. La página sigue publicando como ahora.
- El documento abierto en el editor se trata como `active` y no se toca.
- Resultado del trabajo: `Success` siempre; los fallos ya quedan en el `.queue.json`. No se usa `Retry` de WorkManager, para no apilar dos políticas de reintento.

- [ ] **Paso 1: prueba de concurrencia que debe fallar** (`ClosedDriveRunner.Queue` se define en Mobile; la prueba de Client usa la misma garantía con una instancia compartida):
```csharp
var shared=new PendingDriveQueue();var job=New("worker-and-page");var gate=new TaskCompletionSource();int publishes=0;
var page=shared.RunOne([job.Path],_=>false,owner,async(p,j)=>{Interlocked.Increment(ref publishes);await gate.Task;Receipt(p);return true;},now);
var worker=await shared.RunOne([job.Path],_=>false,owner,(p,j)=>{Interlocked.Increment(ref publishes);return Task.FromResult(true);},now);
gate.SetResult();await page;
check(!worker&&publishes==1&&!File.Exists(job.Path+".pending"),"Background worker and page share one queue pass per process");
```
- [ ] **Paso 2: ejecutar.** `.\.tools\dotnet\dotnet.exe run --project app/Client.Tests`. Esta garantía ya existe en `PendingDriveQueue`; la prueba fija el contrato antes de mover el código y debe pasar.
- [ ] **Paso 3: implementar** `ClosedDriveRunner`, trasladando el cuerpo de `ProcessClosedDrive`. Después, `DriveQueueWorker : Worker` (`DoWork` ejecuta `RunOnce` de forma síncrona con un tiempo límite de 9 min) y la programación del trabajo.
- [ ] **Paso 4: verificar**
  - `tools/Check-AndroidEnvironment.ps1` → entorno correcto.
  - Compilar la APK Debug `.qa` e instalarla en el emulador con datos de ensayo.
  - Recorrido: dejar un capítulo de ensayo pendiente, cerrar el editor, mandar la app a segundo plano, cortar la red y restaurarla.
  - Comprobar con `adb shell dumpsys jobscheduler | findstr DriveQueue` que el trabajo existe.
  - Al ejecutarse, comprobar que el `.pending` desaparece o que el `.queue.json` registra el motivo.
  - Repetir con un conflicto: el trabajo debe quedar `Hold=Person` sin intentos nuevos.
  - Anotar el dispositivo, la versión de Android y las capturas.
- [ ] **Paso 5: commit** — `git commit -m "Procesar la cola de Drive en segundo plano en Android con WorkManager"`

### Tarea 5 (Codex): serializar una sola vez en `sendAll`

**Archivos:**
- Modificar: `backend/src/script-room.ts` (`sendAll`, línea 393)
- Pruebas: `backend/tests/collaboration.test.ts`

**Contrato:** `const text=JSON.stringify(value)` se calcula una vez, fuera del bucle. Se mantiene por cada socket la comprobación `await this.role(...)`, `send(text)` o `close(1008,'Access revoked')`, y el `catch` que aísla cada socket.

- [ ] **Paso 1: prueba.** Con tres sockets simulados (dos autorizados y uno revocado), los dos autorizados reciben **la misma cadena** (`===`) y el revocado se cierra con `1008`.
- [ ] **Paso 2:** `cd backend && npm test`. La prueba de comportamiento puede pasar antes del cambio; el cambio no debe romperla.
- [ ] **Paso 3: implementar.**
- [ ] **Paso 4:** `npm run check`, `npm test` y `npm run test:integration` → 0 fallos.
- [ ] **Paso 5: commit** — `git commit -m "Serializar una sola vez los mensajes de la sala colaborativa"`

### Tarea 6 (Codex): limitador sin un DELETE global por petición

**Archivos:**
- Modificar: `backend/src/auth-throttle.ts`
- Pruebas: `backend/tests/mobile-auth.test.ts` (ampliar la prueba existente de la línea 26)

**Contrato:**
```ts
async function limitBucket(env:Env,key:string,code:string,random:()=>number=Math.random)
```
- La ventana caducada se reinicia en la misma sentencia:
  `INSERT ... VALUES(?,1,?) ON CONFLICT(bucket) DO UPDATE SET attempts=CASE WHEN expires_at<=?now THEN 1 ELSE attempts+1 END, expires_at=CASE WHEN expires_at<=?now THEN ?now+60 ELSE expires_at END WHERE attempts<30 OR expires_at<=?now RETURNING attempts`
- El `DELETE ... WHERE expires_at<=?` global solo se ejecuta cuando `random()<0.02`.
- Se mantienen el límite (30 por 60 s), el código `429` y el hash del bucket, sin guardar la IP literal.

- [ ] **Paso 1: pruebas**
  - Se admiten 30 peticiones y la 31.ª da `429`.
  - Al avanzar el reloj más de 60 s vuelve a admitirse una petición, con `attempts==1`.
  - Con `random=()=>0.5` no se ejecuta el `DELETE`; con `random=()=>0` sí.
- [ ] **Paso 2:** `npm test` → las pruebas nuevas fallan.
- [ ] **Paso 3: implementar.**
- [ ] **Paso 4:** `npm run check`, `npm test` y `npm run test:integration` → 0 fallos.
- [ ] **Paso 5: commit** — `git commit -m "Reiniciar la ventana del limitador sin borrar toda la tabla en cada peticion"`

### Tarea 7: verificación conjunta y revisión

- [ ] Fusionar `feature/a-worker-cpu` en `feature/a-cola-drive`, **solo con el permiso del autor**.
- [ ] Backend: `npm run check`, `npm test` y `npm run test:integration` → 0 fallos.
- [ ] Clientes: `app/Tests` y `app/Client.Tests` → todas las líneas `PASS`. Build Release de Windows y verificadores con `checks.txt` limpio. Build de Android y recorrido de la tarea 4 en el emulador.
- [ ] Revisión independiente: perfil `infinity-regression-reviewer` sobre el diff completo, más una segunda pasada de Codex (`codex:rescue`, solo lectura).
- [ ] Actualizar `CONTINUIDAD_INFINITY_SCRIPT.md` con una sección 33: qué se probó, en qué cliente y versión, y qué falta (piloto físico).
- [ ] No publicar. Preparar la entrega es un paso aparte (`infinity-release`).
