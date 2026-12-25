# Infinity Script — continuidad técnica y plan de próximas etapas

Actualizado: **14 de noviembre de 2026**, America/Mexico_City.

**Estado vigente:** P1 y P2 están implementadas y verificadas en fuente/ensayo local; todavía no desplegadas. Leer la sección 25 y `design/PRODUCCION_P1_P2_2026-11-14.md`. Las secciones previas conservan el contexto histórico de cada entrega.
Este documento permite continuar en otro chat sin depender del historial de conversación. Distingue lo implementado, lo verificado y lo pendiente. No contiene credenciales ni concede nuevas autorizaciones.

## 1. Leer primero y retomar con seguridad

1. El repositorio del producto es **https://github.com/infinitybrooo/Script**, privado. La web pública de CheatGuys es otro proyecto y no debe mezclarse.
2. Copia local de esta PC:
   `C:\Users\Ramon\.codex\.chatgpt-projects\g-p-6a64038040c48191a3da63551ebe7fa4\work\cheatguys-script`.
3. El directorio superior es un espejo del proyecto ChatGPT. **sources/ es solo lectura**: no editar, mover, renombrar ni eliminar sus archivos.
4. Revisar `git status`, `git log -5 --oneline` y cambios remotos antes de editar. No pisar trabajo ajeno ni hacer reset/force push para conseguir un árbol limpio.
5. El backend publicado había cambiado por API sin integrar esos cambios en main. **Se integró primero en d5fea06 y después se fusionó la rama original fix/mcp-read-write-persistence (d7b51c3)**, partiendo de 3d633df. La documentación y fusión se guardan en commits posteriores: comprobar el HEAD real.
6. Esta sesión **no desplegó una nueva versión remota ni publicó APK/instalador**: incorporó al repositorio el comportamiento que ya estaba activo y lo verificó. No confundir fuente actualizada con paquete nuevo instalado.
7. Antes de un próximo despliegue, consultar el Worker activo y comparar código/configuración. Si cambia otra vez por fuera de Git, integrar primero esa diferencia.
8. La orden actual pidió integración, revisión y documentación. El plan de interfaz/etapas **todavía no se implementó**. La siguiente sesión debe partir del alcance que solicite el usuario.
9. No programar apagados por leer referencias a «hora de dormir» en este archivo. Solo ante una orden vigente del usuario y cumpliendo la skill de cierre.

## 2. Producto y criterios del usuario

Infinity Script es el editor de guiones de **Infinity Brothers Studios**, usado para CheatGuys y preparado para otras producciones. Windows es la plataforma principal; Android permite trabajar con el mismo modelo y backend.

Prioridades expresas:
- Interfaz contemporánea con una composición útil para escribir; evitar una acumulación de formularios, botones y menús grises.
- Conservar herramientas existentes, especialmente el editor por bloques, escritura continua, vistas, personajes, modalidades y escenas.
- Personajes: encontrar primero **voz, personalidad y cómo actúan en escena**. Catálogo agrupado por jerarquía, color RGB y referencia visual editable.
- El logo es el del estudio: conservar el dibujo; generar variantes técnicas por tamaño/densidad, sin rediseñarlo.
- No tocar Word originales al importar. Convertir al editable en el destino elegido, con identidad y registro propios.
- Drive oficial **por API**. No usar Drive personal ni Google Drive para escritorio como almacenamiento de producción.
- Confirmar con claridad guardado local, colaboración y Drive; son estados distintos.
- Ante fallo, conservar texto y respaldos. No llamar «conflicto» a cualquier problema de sesión o Drive.
- Trabajar con autonomía; pedir intervención solo cuando sea realmente necesaria, especialmente para contraseña/verificación personal.
- Cambios locales, commits y respaldo en el repositorio; no atribuir a pruebas resultados que no se ejecutaron.

## 3. Versiones y despliegue de referencia

| Componente | Estado al cierre de esta integración |
|---|---|
| Windows descargable | 1.5.0, x64, instalador y OTA privado |
| Android descargable | 0.3.0, versionCode 24, paquete studio.infinitybrothers.script |
| Complemento MCP | 1.4.0, 11 herramientas |
| Documento nativo | SchemaVersion 5, extensión .cgs.json |
| Worker | infinity-script-api-staging |
| URL | https://infinity-script-api-staging.ramonhern11.workers.dev |
| /mcp | Misma URL + /mcp |
| Versión remota observada | 185b4495-0b55-4c0d-bd2c-134d0643b441, número 45 |
| Despliegue observado | c152ff4f-d20a-4186-9e0f-e2cbe1fe5e35 |
| D1 | infinity-script-staging; b2c4a5d0-15d0-4aed-8252-dadfa9c7f7a1 |
| Bucket R2 | infinity-script-updates-private, binding SCRIPT_UPDATES |

La fecha Cloudflare de esa versión es 2026-11-13T01:06:13.694089Z, equivalente al 12 de noviembre 19:06 local. Son referencias de esta revisión: consultar estado vivo antes de publicar, no asumir que nunca cambian.

El bundle remoto inspeccionado tuvo SHA-256 `2d2360928a988ad338ae5cdef7f3a91f428f9e70df2c592a27122d23730f8051`.
Los instaladores existentes no se sustituyeron por los paquetes de prueba compilados en esta sesión. Los enlaces de descarga siguen en README y downloads/SHA256SUMS.txt.

## 4. Arquitectura confirmada

| Capa | Tecnología y responsabilidades |
|---|---|
| Windows | C# / .NET 10 / WPF; WPF-UI 4.3.0; WebView2 para componentes concretos, no Electron/Tauri |
| Android | C# / .NET MAUI 10.0.120, net10.0-android; interfaz y ciclo de vida móviles |
| Núcleo | app/Core: documentos, identidad, formato, numeración, importación/exportación y recuperación |
| Cliente compartido | app/Client: API, colaboración, publicación y estado local; reutilizado por Android; Windows también integra servicios propios |
| Backend | TypeScript, Cloudflare Worker, D1 y Durable Objects, Google OAuth/Drive API |
| Colaboración | ScriptRoom: revisiones por elemento, conflictos optimistas e historial persistido en SQLite |
| Conector | MCP/OAuth, pasarela McpGateway; usa las mismas salas y guardado oficial |
| Actualizaciones | R2 privado y API autenticada; Windows añade manifiesto firmado/verificaciones propias |
| Herramientas | Node/npm, TypeScript, Wrangler, tsx, esbuild/Miniflare incluidos por Wrangler; .NET SDK y herramientas Android/Inno Setup |

No hay Yjs/Hocuspocus ni CRDT de caracteres implementado. No hay cursores remotos. La colaboración actual comparte bloques y estructura, rechaza una base obsoleta y permite resolver conservando versiones.

### Mapa de archivos

| Ruta | Función |
|---|---|
| app/Core/ScriptModel.cs | Modelo SchemaVersion 5 y recursos de guion |
| app/Core/SharedScript.cs | Representación compartida y fingerprint; comprobar nombre/ruta al buscar adaptadores relacionados |
| app/Core/SessionSafety.cs | Restricciones locales y vigencia de sesión |
| app/Core/PendingDriveQueue.cs, DriveSaveState.cs | Cola/recibos de guardado |
| app/Client/StudioClient.cs | Sesiones, proyectos, capítulos, descarga y publicación HTTP |
| app/Client/LiveSession.cs | Socket /live, ack/snapshot/history/drive, bases y conflictos |
| app/Client/DocumentWorkspace.cs | Estado y recuperación del documento |
| app/Client/ClosedDrivePublisher.cs | Pendientes de documentos cerrados |
| app/AutomaticDriveSave.cs, ClosedDriveQueue.cs | Integración Windows del guardado |
| app/NativeCollaboration.cs, ProfilePanel.cs | Colaboración e identidad en Windows |
| app/ConflictReviewWindow.cs | Comparación/resolución Windows |
| app/CharacterBrowser.cs, CharacterLibrary.cs | Fichas y catálogo Windows |
| app/Mobile/WorkbenchPage.cs | Editor Android |
| app/Mobile/StudioPages.cs, StudioDrive.cs | Cuenta/biblioteca/Drive Android |
| app/Mobile/DriveAutosave.cs, ClosedDriveQueue.cs, DriveQueuePage.cs | Guardado y pendientes Android |
| app/Mobile/ConflictReviewPage.cs, CharactersAndFiles.cs, ScriptCharacters.cs | Revisión y personajes Android |
| backend/src/worker.ts | Exports del Worker y Durable Objects |
| backend/src/index.ts | Autenticación y rutas HTTP |
| backend/src/security.ts, session.ts, mobile-auth.ts | Identidad, roles y sesiones |
| backend/src/profiles.ts | Perfil y acceso nativo /live |
| backend/src/script-room.ts | Estado colaborativo, revisiones, recibos e historial |
| backend/src/document-sync.ts, drive.ts, drive-checkpoint.ts | Publicación API, conexión central e integridad |
| backend/src/script-create.ts, script-import.ts | Creación/revisión con IDs e idempotencia |
| backend/src/mcp.ts, mcp-oauth.ts | Catálogo, operaciones y autorización MCP |
| backend/src/mcp-router.ts, mcp-gateway.ts | Pasarela MCP integrada |
| backend/src/mcp-documents.ts | Proyección, parches y Word del servidor |
| backend/src/project-storage.ts, project-covers.ts | Destinos oficiales e imágenes compartidas |
| backend/src/windows-releases.ts, android-releases.ts | Distribución privada |
| backend/wrangler.jsonc, migrations/ | Bindings e historial de migraciones; no son intercambiables con una descarga parcial del dashboard |
| skills/infinity-script-production/ | Guía distribuible de creación/edición desde IA |
| tools/ | Compilación, verificación y publicación; algunos operadores realizan escrituras reales, revisar antes de ejecutarlos |
| design/ | Planes, decisiones y evidencia por versión |

## 5. Documento y contrato de colaboración

Cada guion tiene `Id`; cada escena y bloque tienen su propio `Id`. La identidad de producción incluye `ProjectId, Category, Season, Episode`. No inventar un campo DocumentId dentro del JSON como sustituto de Id.

Categorías: Episode, Minisode, Special, Unnumbered, Film.
Tipos de bloque: Action, Dialogue, Hud, Subjective, Screen, ObjectText, Sound, Note, Imported, Transition, SequenceStart, SequenceEnd, Camera.
Modalidades: Spoken, VoiceOver, OffScreen, Phone, AudibleThought, Singing, Written.

CharacterId referencia Characters. O.S., V.O. y teléfono son modalidad, no un prefijo obligatorio dentro del texto. SourceLines/SourceHeading conservan material importado para exportación: al editar deben limpiarse/actualizarse, o puede reaparecer texto antiguo al exportar. No eliminar metadatos desconocidos sin comprobar su función.

La sala conserva:
- metadata: título, autoría, temporada, episodio y desplazamiento de numeración.
- layout: orden e IDs de escenas/bloques activos.
- scene:UUID y block:UUID: valor serializado y revisión.
- history: autor, cuenta, tipo y contenido del cambio.
- receipts: identidad/digest de operaciones para idempotencia.
- drive_checkpoint: hash, fingerprint y fecha del estado publicado.
- import_metadata: procedencia y catálogo de revisiones completas.

Snapshots nativos contienen values/history/drive; las ediciones envían opId y cambios con key/base/value. Se mantienen IDs y formato de mensajes. Un bloque eliminado puede seguir conservado como elemento inactivo para historial; layout decide lo activo.

El hash identifica bytes del editable publicado. El fingerprint identifica la estructura/contenido compartido activo. Las bases son revisiones por elemento. No son controles intercambiables, ni deben relajarse para «resolver» un conflicto.

## 6. Guardado y recuperación

1. El borrador se conserva localmente.
2. La colaboración confirma operaciones en ScriptRoom.
3. La pareja editable/Word se publica en Drive por la API oficial.
4. Solo la confirmación correspondiente permite mostrar Drive guardado.

Hay guardado tras pausa/intervalo y al salir del guion, guardado manual y recuperación de pendientes de capítulos cerrados mientras la aplicación sigue activa/al reabrir. Android puede suspender el proceso: no prometer publicación indefinida en segundo plano.

La cola conserva identidad, contenido y estado de reintento; un conflicto exige comparación. No borrar cachés o desinstalar para arreglar una sincronización sin conservar antes las copias.

El guardado compartido verifica que el CGS coincide con los elementos confirmados. Drive conserva revisiones inmutables y solo cambia el registro después de completar la pareja. La publicación repetida debe reanudar un intento, no fabricar otra edición.

### Destino oficial
Cuenta central: **infinitybrooothers@gmail.com**.
CheatGuys ProjectId: **c4ea7001-11f1-4111-8111-000000000001**; verificarlo con el servicio antes de una escritura.
Estructura habitual:
```text
CHEATGUYS!/
  Producción Script Editor/
    Temporada NN/
      Guiones editables/
        DocumentId__hash16/
          DocumentId.cgs.json
          DocumentId.docx
```
El backend decide la carpeta configurada. No deducir un episodio por su nombre ni reutilizar hashes de una entrega antigua. Descubrir documentId/temporada/categoría con la biblioteca/API. Biblias/material de apoyo no se registran como guiones. Conservar los Word originales y respetar la organización archivada por el usuario.

## 7. Autenticación y seguridad actuales

- Sesión del colaborador y autorización de Drive central son independientes.
- Inicio Google verificado, nonce/PKCE/retornos permitidos según flujo; la cuenta debe estar autorizada/activa.
- Roles globales: administrator, editor, commenter, reader. El rol efectivo de proyecto limita el global; un administrador conserva acceso administrativo.
- Sesiones nativas: hasta 8 horas. MCP: acceso corto con renovación revocable de hasta 30 días según implementación vigente. No imprimir ni extraer tokens para pruebas.
- Secrets centrales se mantienen en backend y protegidos fuera del repo; no pegarlos en chats, Markdown o fixtures.
- Cambiar permisos invalida sesiones y las salas vuelven a comprobar acceso. Mantener esa propiedad al añadir etapas.
- `ENFORCE_ACCESS=false` es una variable histórica; no demuestra acceso anónimo: las rutas nativas siguen pasando por userFor y permisos efectivos.
- El OAuth Google se pasó a producción durante el historial del proyecto para evitar la caducidad de pruebas. Esa configuración externa debe verificarse si hay incidentes; no es una garantía de que Google jamás revoque el acceso.
- Android ya tiene Cuenta/Drive del estudio para administración. No pedir la cuenta central a cada editor.
- No eludir Play Protect ni la confirmación del instalador Android. Mantener firma original, integridad y flujo permitido por el sistema.

## 8. Complemento MCP 1.4.0

| Herramienta | Uso |
|---|---|
| studio_status | Identidad y estado central; Drive detallado solo para administración |
| studio_projects | Proyectos autorizados y rol efectivo |
| studio_episodes | Inventario por proyecto con IDs |
| read_script | Escenas paginadas, bases, hash, fingerprint e historial |
| create_script | Capítulo nuevo completo SchemaVersion 5, requestId UUID |
| edit_script_blocks | Hasta 50 parches de Text/Parenthetical/Cue en bloques existentes |
| edit_scene_heading | Heading por sceneId/base/hash/fingerprint; limpia SourceHeading |
| import_script_revision | Revisión completa aprobada, hash/fingerprint y procedencia reales |
| script_request_status | Solicitud propia por UUID, incluso fuera de los 100 eventos recientes |
| save_script | Completar la publicación del mismo documento |
| comment_script_change | Comentario/nota sobre un cambio |

Conservar requestId y argumentos por operación lógica. Tras timeout, consultar script_request_status antes de repetir. Si changeRegistered=true y Drive falta, usar save_script; no crear/importar otra vez ni cambiar UUID para eludir un conflicto.

studio_episodes devuelve revisionDriveDisponible para la existencia de la pareja publicada y **guardadoDrive:null** porque el inventario no confirma la sala actual. read_script o save_script confirman el estado actual.
script_request_status devuelve información propia y guardadoDrive:null; su hash es el publicado actual, no prueba de guardado de esa operación.
Los errores incluyen correlationId/stage/nextAction. Una respuesta HTTP 200 MCP puede contener isError:true: revisar el resultado.

El limitador conserva 30 intentos/minuto por cuenta/grupo. Tras 429, esperar y reintentar la misma solicitud cuando proceda; no debilitar la seguridad para una batería de pruebas.

La pasarela usa MCP_GATEWAYS/McpGateway y distribuye por hash de la autorización; no reutiliza esa cadena como nombre legible. Fue introducida para sacar parsing/serialización/fingerprints/Word del Worker HTTP de entrada y evitar sus fallos de CPU en el plan gratuito. Conservar el reenvío en streaming: no añadir request.text/json ni clonar y leer guiones en el router. La autoridad de edición permanece en ScriptRoom. Las métricas históricas están en design/diagnostics/infinity-mcp-2026-11-12; no son mediciones nuevas de esta sesión. Las rutas /v1 nativas siguen usando su propio flujo.
Una skill solo guía al agente: no autentica ni concede acceso. El ZIP actualizado está en downloads/infinity-script-production.skill.zip; importar/refrescar en clientes según corresponda. No se afirma haber reinstalado skills en todos los clientes externos.

## 9. Cambios integrados en esta sesión

- Fuentes TypeScript originales incorporadas desde fix/mcp-read-write-persistence, con su historial, diagnóstico y pruebas, tras cotejarlas con el comportamiento remoto inspeccionado.
- Nueva pasarela y binding; migración **mcp-gateway-v1** añadida después de collaboration-lab-v1 y script-rooms-v1.
- Recibos patch-v1 comprueban el UUID/digest antes de reconstruir contra una versión más reciente: reintentar no pisa una edición nativa posterior.
- Consulta durable de solicitudes propias.
- Edición de encabezados con control completo de concurrencia.
- Lectura por proyección y clonación reducida; reutilización del estado en publish.
- Estado Drive con control de procedencia importada; errores correlacionables.
- Tipos regenerados, fixtures/catálogo/versiones esperadas actualizados.
- Nuevas pruebas de contrato y lanzador local reproducible; skill/ZIP y README actualizados.
- No hay nuevas dependencias instaladas, cambios de canon, guiones reales, cuentas o permisos.
- No se activaron etapas ni rediseño nuevo. No se publicó otra versión remota.

Detalle: design/BACKEND_INTEGRACION_2026-11-12.md.

## 10. Verificación ejecutada en esta sesión

| Verificación | Resultado |
|---|---|
| npm run check | Correcto |
| npm test | 106/106 |
| Integración workerd/Miniflare | 7 Drive + 29 MCP = 36/36 |
| Cliente compartido | 114/114 |
| Núcleo de guion | 126/126 |
| Windows Release | Compila, 0 errores/advertencias |
| Android Debug | Compila, 0 errores/advertencias |
| Wrangler deploy --dry-run | Compila y reconoce los tres Durable Objects, D1 y R2; no despliega |
| Skill | Validador correcto, ZIP leído y comparado con sus fuentes |

**382 comprobaciones** entre suites de backend, runtime, cliente y núcleo. No son 382 pruebas en dispositivos físicos.
Las pruebas workerd usan runtime/SQLite/WebSockets/RPC reales **con Google y Drive simulados**.
No se ejecutaron nuevos inicios Google reales, publicación en Drive real, pruebas visuales del plan, ensayo físico Android–Windows ni actualización OTA en esta sesión.

Los errores iniciales correspondieron al ensayo: rutas SQLite largas en Windows, opciones Miniflare incompatibles con su versión instalada, expectativas anteriores del catálogo/hash y límite real de peticiones. Se corrigió la infraestructura/prueba y se repitió con éxito; no se silenció el limitador de producción. La batería original incorporada verifica explícitamente el error 429 y reinicia solo su tabla local de ensayo entre grupos.

Evidencia local en artifacts/backend-integration-*; artifacts está ignorado. Los casos reproducibles están versionados en backend/tests y el resumen en design. No asumir que los logs locales viajan con un clone nuevo.

## 11. Cómo compilar y verificar

Requisitos confirmados: SDK .NET 10 (esta PC usa .tools/dotnet, SDK 10.0.403), MAUI/Android, Android SDK/JDK, Node 22 y npm; Wrangler 4.157.0 fijado en el lock. Conservar el lock y revisar actualizaciones de dependencias como tarea separada, no en mitad de una recuperación.

En un clone nuevo instalar dependencias mediante el lock cuando haga falta. Regenerar tipos de backend antes del chequeo: worker-configuration.d.ts está ignorado.

```powershell
# Desde la raíz, usando el dotnet disponible de la PC:
.\.tools\dotnet\dotnet.exe run --project app/Client.Tests/InfinityScript.Client.Tests.csproj
.\.tools\dotnet\dotnet.exe run --project app/Tests/CheatGuys.Script.Tests.csproj
.\.tools\dotnet\dotnet.exe build app/CheatGuys.Script.csproj -c Release

# Backend:
npm --prefix backend run types
npm --prefix backend run check
npm --prefix backend test
npm --prefix backend run test:integration
```

Android usa el SDK/JDK locales, habitualmente:
- %LOCALAPPDATA%/Android/Sdk
- %LOCALAPPDATA%/Android/jdk
Comprobar tools/Check-AndroidEnvironment.ps1 y la configuración existente antes de invocar MAUI. Esta sesión compiló Debug con AndroidSdkDirectory/JavaSdkDirectory explícitos.

tools/Build-AndroidPrivate.ps1 y Build-WindowsOta.ps1 producen paquetes de distribución y utilizan configuración/firma original. **No ejecutar operadores de publicación solo para verificar una compilación.**
No regenerar keystore o firma de manifiestos; rompería las actualizaciones instaladas.

Las pruebas de integración usan puertos loopback libres, un runtime temporal por suite y dispose al terminar. La batería original verifica el 429 y reinicia exclusivamente su tabla local de rate limit entre grupos. No se modifica el limitador de producción. No apuntar workerd-drive-fixture.ts a recursos remotos ni desplegarlo.

## 12. Plan visual pendiente

Referencia completa: design/plans/PLAN_VISUAL_Y_ETAPAS_2026-11-12.md y .html.
Últimas variantes seleccionadas: **Windows · Producción** y **Android · Escena continua**. No convertir una captura de maqueta en prueba de implementación.

### Pantallas
- Inicio/biblioteca: tarjetas centrales de proyecto con carátula, título, temporada/episodio, acceso claro a continuar y distinción de recientes/local/estudio. Jerarquía y tamaños adaptables.
- Producción Windows: tablero/lista por etapa, filtros útiles, responsables y solicitudes. Teléfono: chips/lista; tablet: paneles cuando haya espacio.
- Editor: superficie de escritura dominante; herramientas contextuales, modalidades, acotación, escenas y personajes al alcance. Conservar bloques y escritura continua, scroll, cursor, selección, IME y deshacer.
- Personajes: referencia visual equilibrada, voz/personalidad/actuación antes de datos administrativos; agrupación por tipo, RGB, búsqueda, favoritos y contexto de temporada. No inventar voz/canon para rellenar.
- Comparación: acciones finales fijas; texto largo siempre accesible; vista lateral en PC/tablet y vertical en teléfono.
- Cuenta y sincronización: perfil Google/rol/permisos y estado específico, sin cadena de confirmaciones redundantes. No ocultar errores reales.

### Iconos y movimiento
- Logo original con derivados adecuados: ICO 16/24/32/48/64/128/256, recursos UI por escala, launcher adaptativo Android y splash separado.
- Fluent WPF y Lucide Android, semántica compartida, nombre accesible y texto para acciones ambiguas.
- Animaciones breves 100–240 ms, carga real y movimiento reducido. No reconstruir/animar bloques mientras se escribe.
- Contraste, foco, teclado, Narrador/TalkBack, fuentes grandes y estados que no dependan solo del color.
- Ensayar Windows 100/150/200 %, teléfono pequeño, tablet, teclado/rotación/IME y conexiones intermitentes.
Dispositivos del usuario: Poco X7, Motorola G75 y Galaxy Tab S6 Lite. Android sigue limitado a 64 bits; soporte técnico minSdk/API 29 preserva su tablet, no se limita por año comercial del teléfono.

## 13. Herramienta de etapas — requisitos exactos, NO IMPLEMENTADOS

| Etapa | Quién edita | Resto de miembros autorizados |
|---|---|---|
| Borrador | Administradores y usuarios con edición efectiva del proyecto | Permisos de lectura/comentario según rol |
| Revisión | Mismos permisos que Borrador | Enfoque editorial de continuidad/detalle, sin límite artificial por tamaño de cambio |
| Preliminar | Administración y editores asignados explícitamente al capítulo | Lectura y comentarios |
| Final | Solo administración | Solo lectura |

- **Administración decide toda transición**, hacia delante o hacia atrás.
- Un editor solicita un cambio; no lo aprueba, no se autoasigna ni cambia directamente la etapa.
- Solicitud con UUID, etapa actual/objetivo, motivo, revisión del workflow y revisión del guion. Estados pending/approved/rejected/canceled/superseded.
- Decisión/solicitud trazable por cuenta y fecha. Solicitudes obsoletas deben pedir revisión, no aplicar una decisión sobre otra versión silenciosamente.
- La etapa es distinta de ScriptCategory, temporada, estado de Drive y el texto libre ScriptProject.Status.
- En Preliminar el requisito permite comentar a los demás miembros autorizados, incluso lectores. La política actual canComment(reader)=false debe adaptarse específicamente para esta etapa.
- En Final, noadministradores no agregan nuevos comentarios; los históricos se conservan internamente.
- Administración puede conservar notas internas, excluidas de la entrega.
- Crear un guion comienza en Borrador; la migración de existentes debe pasar por decisión administrativa, sin inferir Final de palabras del Status actual.

### Exportación Final
Word/PDF/MD para producción sin leyendas de borrador ni comentarios técnicos del programa, manteniendo el contenido cinematográfico, HUD, subjetivos, transiciones y modalidades.
No borrar frases del autor mediante regex de palabras como «borrador» o «inicio».
Mantener CGS, IDs, procedencia e historial internos. La limpieza debe aplicarse tanto a Exportar como al Word automático publicado en Drive.

**Punto crítico nuevo:** publish tiene atajos alreadySaved por hash/fingerprint. Si la etapa vive fuera del guion, cambiar a Final puede no alterar esos valores. Incorporar revisión de etapa y versión de perfil de exportación al recibo/clave de entrega, o regenerar explícitamente en la transición aprobada. No reutilizar un Word antiguo con marca de borrador.

### Autoridad del servidor
Aplicar la política a todas las entradas:
- Rutas HTTP de guardado/descarga según autorización y etapa.
- ScriptRoom: init/edit/comment y conexiones ya abiertas.
- MCP: create_script, edit_script_blocks, edit_scene_heading, import_script_revision, save_script y comentarios.
- Reintentos, cola de documentos cerrados y borradores sin conexión.
- Lecturas/request status autorizados sin convertirlos en permisos de escritura.

Comprobar permisos al ejecutar, no solo al abrir la pantalla. Si una etapa cambia durante una edición offline, conservar borrador y rechazar publicación no autorizada con explicación concreta; nunca descartar texto.
D1 y Durable Objects no ofrecen una transacción conjunta automática: diseñar coordinación/idempotencia y pruebas de carrera. No afirmar atomicidad entre ambos por compartir Worker.

## 14. Secuencia recomendada para la siguiente etapa

| Fase | Entrega | Criterio de salida |
|---|---|---|
| 0 — realizada | Repositorio alineado con MCP activo, rama original integrada y pruebas reproducibles | Este documento + integración/fusión en main |
| 1 — diseño | Maquetas de inicio/editor/fichas y producción ajustadas a variantes elegidas | Comparación visual real, rutas completas PC/teléfono/tablet |
| 2 — modelo/política | workflow versionado, asignados por documento, autorización central y migración explícita | Tests de roles/etapas, revocación y carreras; sin activar permisos por defecto sobre guiones existentes |
| 3 — solicitudes | API/bandeja de solicitud y decisión administrativa con historial | Idempotencia, estados obsoletos, no autoaprobación y trazabilidad |
| 4 — clientes | Tablero Windows, lista adaptable Android, permisos visibles y lectura/comentario correctos | Teclado/scroll/IME y offline preservados |
| 5 — entrega Final | Perfil limpio y regeneración de pareja Drive/recibo | Comparación Word/PDF/MD e identidad interna conservada |
| 6 — despliegue gradual | Backend compatible primero, luego clientes y skill/catálogo | Pruebas de versiones antiguas, dispositivos y OTA; rollback previsto |

El plan visual puede avanzar en paralelo lógico al diseño del modelo, pero no simular como funcional una etapa que el servidor aún no controla. Priorizar preservar escritura y guardado.

### Casos mínimos antes de activar etapas
- Editor no asignado pierde edición en Preliminar; asignado la mantiene; en Final ambos quedan en lectura.
- Administrador edita y cambia etapa; editor solo solicita.
- Lector comenta en Preliminar y no en Final, de acuerdo con el requisito.
- Cambio de etapa con socket abierto, subida en curso, solicitud concurrente y cola offline.
- Reintento tras timeout no crea otra solicitud/cambio ni pierde una edición posterior.
- Word limpio tras cambio a Final aunque el contenido/fingerprint no cambie.
- Exportaciones conservan voces, transiciones, HUD, subjetivos y texto literal.
- Migración de existentes no clasifica guiones sin decisión.
- Dos cuentas/dispositivos reales después de los ensayos aislados.

## 15. Pendientes y límites conocidos

- No se implementó aún la nueva herramienta de etapas ni el rediseño visual completo.
- El historial visible de la sala está limitado a los últimos 100 eventos, aunque script_request_status consulta toda la tabla para una solicitud propia. No confundir visibilidad con eliminación del historial.
- /health contiene collaboration:false estático: no es un diagnóstico de las salas. Mejorar health/capabilities y vincular versión/commit en otra tarea.
- No hay garantía de colaboración carácter a carácter; evitar describir el editor como Yjs.
- Una cuenta autorizada al estudio no obtiene automáticamente acceso al repositorio GitHub privado.
- No se puede instalar una APK en silencio en Android ordinario ni prometer ausencia permanente de avisos de Play Protect. Mantener firma, hash y permisos del sistema.
- Firmas/secretos/SDK están fuera de Git; una máquina nueva requiere configuración autorizada, no extraerlos del chat.
- Los logs, herramientas locales y tokens de esta PC no se transfieren con este Markdown.
- Futuro NAS: separar repositorio de almacenamiento de la lógica del editor, conservando identidad, recibos, permisos y publicaciones. Es una posibilidad futura, no una integración terminada.
- La fuente queda alineada con la versión observada; cambios remotos posteriores requieren otra comparación.

## 16. Publicación y rollback para el próximo chat

No desplegar la web de CheatGuys. Verificar nombre del Worker y cuenta antes de cualquier operación.
Conservar las tres clases y sus namespaces: CollaborationLab, ScriptRoom y McpGateway. No cambiar ni borrar tags de migraciones anteriores; no copiar una configuración descargada del dashboard como si recuperara el historial completo.
La versión remota citada sirve de referencia, no de rollback automático: comprobar compatibilidad de datos/migraciones antes de volver a una versión.

Orden de comprobación: árbol de Git → tipos/tests → workerd local → builds → revisión de cambios → publicación autorizada → lectura posterior de versión/contratos. Un dry-run no modifica Cloudflare ni acredita que un despliegue haya ocurrido.

No generar datos de prueba en la producción real para demostrar integraciones cuando bastan fixtures aislados. Si se necesita ensayo de cuentas/dispositivos, delimitar el documento técnico y conservar respaldos.

## 17. Documentos de apoyo

- README.md: instalación, descargas, capacidades y acceso de miembros.
- design/BACKEND_INTEGRACION_2026-11-12.md: esta integración y resultados.
- design/diagnostics/infinity-mcp-2026-11-12/: diagnóstico de CPU, entrega y evidencia histórica de la rama original.
- design/plans/PLAN_VISUAL_Y_ETAPAS_2026-11-12.md / .html: plan amplio y simulador de permisos.
- design/INTERFAZ_ESCRITURA_1.5.0_0.3.0.md: lo visual realmente entregado antes de este plan.
- design/ui-ux-2026-11/proposal-source/infinity-script-ui-proposal.html: propuesta Windows.
- design/android/infinity-script-android.html: propuesta Android.
- backend/CREATE_SCRIPT.md: creación de capítulos; sus cifras históricas describen su entrega original, no el catálogo vigente.
- backend/tests/README-workerd-drive.md: pruebas locales.
- skills/infinity-script-production/SKILL.md y references/conector.md: flujo de IA actual.
- design/WINDOWS_OTA.md y herramientas de Android: distribución privada.

## 18. Prompt breve para retomar

> Lee CONTINUIDAD_INFINITY_SCRIPT.md y revisa Git/Worker antes de modificar. La integración MCP 1.4.0 ya está en fuente y tiene pruebas; no pierdas MCP_GATEWAYS ni sus migraciones. Trabajaremos la siguiente fase del plan visual y de producción Borrador/Revisión/Preliminar/Final, que todavía no está implementada. Conserva IDs, protocolos y borradores; administración decide las etapas. Prioriza una interfaz útil para escribir y la exportación Final limpia, invalidando los atajos de guardado cuando cambie el perfil. Informa qué ejecutaste realmente y qué queda pendiente.

La instrucción concreta de la nueva sesión determina qué fase ejecutar; este prompt no autoriza por sí mismo despliegues, ampliaciones de acceso ni apagados.

## 19. Avance posterior: primer recorrido visual

Se inició la fase V1 en `design/ui-next-2026-11/`: ocho vistas navegables de inicio, biblioteca, escritura continua, personajes, producción, comparación, cuenta y sincronización; tamaños PC/teléfono/tablet; datos de muestra y sin acceso al estudio.

La auditoría, comprobaciones y el mapa de integración se documentan en `design/ui-next-2026-11/REVISION_VISUAL.md`. La evidencia del prototipo se conserva en `evidence/`. Se revisaron también las capturas nativas anteriores, identificándolas como referencias históricas.

Se preservó el logo original y se verificaron filtros, O.S., ficha breve, comparación, fusión/deshacer y el recorrido de solicitud/decisión de muestra. La simulación de teclado no es una prueba física de IME. No se cambiaron WPF/MAUI, Core/Client, backend, permisos ni guiones; no se publicó una versión remota ni paquetes. V1 tiene ahora una entrega visual revisable; V2 y P1–P6 no se consideran implementadas por este prototipo.

## 20. Renovación nativa local · 13/11/2026

Se trasladó el trabajo visual a WPF y MAUI: botones con jerarquía y estados, iconos coherentes, navegación con selección visible, resumen de biblioteca, tarjetas de producción, cabeceras más compactas, filas de episodios y acabado de fichas/cuenta. Android incorpora botones, tarjetas, cabeceras y navegación adaptada al ancho.

El editor conserva sus columnas y distribución; se renovaron superficies y controles. Las mediciones antes/después coinciden: escenas 224 px, barra lateral 72 px, hoja máxima 840 px y herramientas 135 px a 1440 × 920.

La comparación nativa se reconstruye desde dbb3a25 con los mismos fixtures aislados. El procedimiento está en design/ui-native-refresh-2026-11/README.md y el generador del paquete remoto es package-review.py. No se cambiaron Core/Client, backend, permisos, guiones ni canales de distribución. Las etapas de producción y sus controles de servidor siguen pendientes.

## 21. Aplicación instalada y entrada animada · 13/11/2026

Se generaron Windows 1.6.0 y Android 0.4.0 (25), incorporando el rediseño y una entrada nativa animada con el logo original. La composición tiene luz radial, aparición/acercamiento suave, título en secuencia y una salida hacia el contenido listo; respeta movimiento reducido y libera sus animaciones al retirarse.

Windows se instaló sobre la versión local 1.4.7.0, se comprobó el binario y se abrió la app instalada. La huella del catálogo se mantuvo durante la instalación. Se conservó el instalador previo. Android se compiló con la firma original y se comprobó su paquete/código/arquitecturas; el arranque se grabó en QA y se repitió con animaciones de sistema desactivadas.

Verificación detallada: design/INTERFAZ_INICIO_1.6.0_0.4.0.md. No se publicaron los paquetes en GitHub/R2/OTA ni se cambiaron backend, permisos o guiones existentes. Las etapas funcionales de producción siguen pendientes.

## 22. Publicación OTA estable · 13/11/2026

Por instrucción del usuario, se publicaron los mismos paquetes de la entrega anterior en R2 privado y en los catálogos estables, usando la API administradora normal. Windows 1.6.0 / código 1006000: f2574a2f-9d50-4875-80a9-bbb613efe848. Android 0.4.0 / código 25: 0f37a6f8-92e6-4a34-af46-6f45d0aaa25a.

Ambas descargas completas autenticadas coinciden en tamaño y SHA-256 con los archivos entregados. Windows verifica el manifiesto firmado con la clave original; Android conserva el certificado original y ARM64/x86_64. Los endpoints nuevos devuelven 401 sin sesión. Se conservaron los registros y paquetes anteriores; no hubo despliegue de backend, cambios de permisos ni publicación de archivos nuevos en GitHub.

Recibos sin credenciales en outputs/infinity-script-ota-1.6.0-0.4.0 del chat. El canal OTA ya está actualizado; los enlaces base de GitHub siguen en 1.5.0 / 0.3.0 y permiten actualizar posteriormente desde la aplicación.


## 23. Fichas de personajes y entrada revisada · 13/11/2026

La ficha mínima por personaje del capítulo ocultaba la referencia completa del catálogo. CharacterReferences recupera los datos por ID exacto, conservando overrides y apariencia locales sin modificar el documento al consultar. Android materializa los cambios solo al editar, dentro de Changed/deshacer. El selector WPF utiliza SelectedValuePath=Id. T1 mantiene su regla vocal específica; temporadas posteriores muestran el criterio general.

Windows 1.6.2 / 1006002 y Android 0.4.1 / 26 están publicados y descargados íntegramente por OTA. Release Windows 6efb9809-ea02-45d5-9eeb-cc16c3f5c5e0; Android e6c75eb2-7899-4b4e-9e55-154451276080. Windows 1.6.1 se revocó mediante API al detectar un recorte que ocultaba el logo; 1.6.2 verifica también el recorte visible. Conservadas las firmas originales.

Verificación: 136 Core, 7 sobre capítulo real, 12 de entrada WPF y 6 Android QA; arranque de APK Release y movimiento reducido en emulador. La instancia local Windows 1.6.0 del usuario permanece abierta; actualiza por OTA cuando guarde. No hubo despliegue de backend ni cambios de canon o permisos. Reporte: design/PERSONAJES_INICIO_1.6.2_0.4.1.md. Entrega del chat: outputs/infinity-script-1.6.2 y ZIP de capturas/animación. Fuentes sin commit, respaldadas en work.

## 24. Instalación local recuperada · 13/11/2026

El usuario informó que Windows no le permitía instalar la actualización. El paquete 1.6.2 estaba íntegro en la caché y la solicitud de las 22:47 existía sin result.json; no había procesos del editor ni del actualizador al revisar. No se aisló la causa original y no se modificó código del actualizador.

Se respaldaron Library y ProductionCache antes de ejecutar el mismo actualizador almacenado con la solicitud original. Completó normalmente la instalación y reinició la aplicación: result.json PASS 1.6.2 y FileVersion 1.6.2.0 en el ejecutable instalado. Se verificó la biblioteca utilizable mediante la UI. Los 88 archivos .cgs.json conservaron exactamente sus hashes; el único cambio del catálogo fue /0/Documents/85/SyncState por la sincronización normal al abrir. La aplicación queda abierta. Recibo en outputs/infinity-script-1.6.2/instalacion-windows-reparada.json del chat; respaldo en work/windows-update-repair-2026-11-13. No hubo publicación ni cambios de versiones adicionales.

## 25. P1 y P2 implementadas en ensayo local · 14/11/2026

Política independiente de Status en Core y backend: Borrador/Revisión mantienen roles; Preliminar reserva edición para administración/asignados y permite comentarios a lectores autorizados; Final deja solo a administración editar/comentar. Solo administración cambia etapas y asignaciones. Solicitudes desde Final, cancelación por autor, aprobación/rechazo con historial, idempotencia y control de revisión/hash/versiones.

ScriptRoom SQLite es autoridad; D1 recibe proyecciones mediante outbox durable y secuencia monotónica. Fallo de proyección devuelve pending sin abrir permisos. Guardado REST, WebSocket y MCP comprueban etapa/protocolo; publicación usa permiso temporal y una barrera D1 que vuelve a validar versión/hash/expiración/cuenta/sesión/proyecto dentro del commit. Se prueban subidas y transiciones concurrentes, sockets abiertos, imports/encabezados y atajos de guardado. Final no publica archivos oficiales hasta P5 (final_delivery_profile_pending); los cambios administrativos permanecen compartidos y conservados.

Migración aditiva 0015_production_workflow.sql NO aplicada remotamente: no incorpora existentes ni interpreta palabras de Status. Activación futura de nuevas creaciones por proyecto está apagada por defecto y no desprotege capítulos al desactivarla. Las nuevas creaciones nativas/MCP activadas comienzan en Borrador; una subida inicial incompleta conserva un editable registrado recuperable. No activar el piloto antes de clientes y perfil Final.

Validación: TypeScript, 115 tests backend, 152 Core, 114 Client y 55 escenarios workerd (7 Drive, 29 MCP, 19 workflow), build Windows Release y Worker dry-run. Todo local con identidades técnicas y Google/Drive simulado. Sin despliegue de Worker, migración real, cambios en guiones/permisos del estudio, OTA ni nueva instalación. P3/P4 interfaces y offline, P5 exportación limpia y P6 piloto/compatibilidad/despliegue siguen pendientes. Reporte de contrato, recuperación y operación: design/PRODUCCION_P1_P2_2026-11-14.md. Entrega en outputs/infinity-script-p1-p2-2026-11-14 del chat. Fuentes sin commit y con checkpoint recuperable; conservar los cambios anteriores de interfaz.

## 26. P3/P4 implementadas y backend desplegado · 15/11/2026

Windows: tablero adaptable, bandeja, detalle de etapa/permisos, solicitudes y decisiones administrativas. Android: lista/detalle en tablet, navegación de teléfono, motivo con teclado y actualización del tablero al decidir. Editor conserva disposición e incorpora indicador de etapa/acceso y bloqueos efectivos. Caché por cuenta/proyecto/documento; propuesta con versión de etapa y propietario persistidos, sin adopción automática de una base nueva al reconectar. Sala administrada vacía se inicia desde la revisión oficial, conservando la propuesta local. Ver design/PRODUCCION_P3_P4_2026-11-15.md.

Backend activo d90f05bf-c973-4c3e-9e86-d73cee3d3550. D1 respaldado en work/workflow-p3-p4/d1-before-workflow.sql del chat (no distribuir: contiene datos privados). Ocho objetos 0011/0013 ya existentes comparados íntegramente y ledger reconciliado; 0015 aplicada. Tres namespaces DO conservados. 89 parejas api_documents conservan exactamente hash/cgs_id/word_id; reservas sin publicar=0, workflow_documents=0, rollouts activados=0. No se incorporó ningún capítulo todavía.

Usuario autorizó explícitamente TODOS los capítulos como Borrador. La sesión administrativa nativa venció; confirmó «No puedo entrar ahora». NO volver a pedir autorización del lote; recuperar acceso cuando pueda. Operador tools/WorkflowOperator inventory/draft usa API administrativa normal, bases actuales, UUID y recibos; nunca D1 directo para etapas. Antes de incorporar verificar que las herramientas de Chat/Work incluyan expectedWorkflowVersion: servidor ya ofrece el esquema nuevo, pero el catálogo cargado en esta conversación era anterior.

Windows 1.7.0 y Android 0.5.0(27) preparados y firmados para OTA; objetos por hash en R2 privado, sin anunciar nuevos catálogos. OTA estable sigue 1.6.2/0.4.1. Windows 1.7.0 instalado normalmente (exit0, FileVersion1.7.0.0), con respaldo y 185 archivos CGS/Word locales de hash idéntico; verificación desde carpeta instalada PASS 6. Nueva APK instalada SOLO en emulador. Entrega en outputs/infinity-script-p3-p4 del chat, con manifiestos finales y ZIP de capturas. Reanudar publicación autenticada, descarga/verificación OTA y después lote Borrador. Mantener rollouts de futuras creaciones apagados hasta piloto. P5 Final limpio y P6 físico siguen pendientes.

Pruebas: backend115, Core152, Client128, runtime57 (7 Drive/29 MCP/21 workflow), UI Windows6, Android emulado teléfono/tablet/teclado/rotación/aprobación táctil/Release. Fuentes sin commit y con checkpoint; conservar los cambios previos de UI/P1/P2.

## 27. OTA P3/P4 publicadas y cierre de sesión · 15/11/2026

Autor recuperó sesión administrativa y pidió «solo sube los ota y a dormir». Se publicaron por los operadores autenticados normales: Windows1.7.0 release fe0953c1-42a0-4b87-bb41-f22a567677fd; Android0.5.0(27) release fbb5262f-602f-4d7d-90f3-d0b2b822913e. Descargas autenticadas completas PASS: Windows75021156 bytes SHA256 5fc0144b023117d4f73d8ef5ebeccba2536e524ba7795be260deb1c4e50fec6f; Android65107804 bytes SHA256 6b0c41cad7b2e64a6678a98ddccad0412fdd057d74c6a725145544ac47070ecf. Firma Windows verificada por WindowsUpdatePolicy; certificado Android original comprobado en APK descargada. Recibos en outputs/infinity-script-p3-p4 del chat.

NO ejecutar el lote Borrador en este cierre: última instrucción lo aplaza. Continúan pendientes ese lote, renovación de esquema MCP antes de incorporar, P5 y piloto P6. Clip Studio fue identificado por el autor como una prueba de interfaz; no requería rescatar un dibujo. Cierre con informe Markdown local y copia verificada en Drive del estudio, seguido de apagado120seg únicamente tras las comprobaciones finales. Consultar recibo del informe para el resultado real del cierre; esta nota no afirma apagado antes de ejecutarlo.

## 28. Borrador y P5 completadas, OTA y avance P6 · 16/11/2026

La sesión administrativa se renovó por el autor. El lote pendiente se completó por WorkflowOperator: 90 capítulos Borrador, hashes y revisiones de contenido preservados. Tras el piloto se verifican los mismos 90 hashes originales; solo la pareja del documento técnico cambia de IDs por su entrega oficial y vuelve a Borrador v3. No repetir el lote ni interpretar Status como etapa.

P5 desplegada: migración0016, Worker09bf692a-486e-47fc-9056-69864379dd57; perfil limpio compartido, Word automático Final generado por servidor, PDF con fuentes Noto y Markdown, historial inmutable, base/revisión/hash y archivos Drive comprobados. Publicación pura no aumenta la revisión del contenido. Piloto real en VERIFICACIÓN COLABORATIVA · NO CANON PASS, con Word/PDF/MD descargados y vuelta a Borrador; ficción intacta.

Windows1.8.0 release96d6d722-7e77-4c8f-b4dd-60e044a71e2e, Android0.6.0(28) release3e102c46-347d-4e5f-9b7b-1c42221bf7f5: publicadas y descargas autenticadas completas, SHA256 y firmas originales comprobadas. Windows instalado1.7.0 permanece abierto; no se forzó cierre ni instalación. APK nueva instalada en emulador solamente. Evidencia y paquetes: outputs/infinity-script-p5-2026-11-16 del chat.

P6 parcial: MCP directo1.5.0/lectura real y skill actualizados; la copia antigua del plugin en ChatGPT aún requiere renovar esquema expectedWorkflowVersion. Faltan cuentas/dispositivos físicos en simultáneo. No debilitar controles para el esquema antiguo. Rollouts de futuras creaciones siguen apagados. Detalle y operación en design/PRODUCCION_P5_P6_2026-11-16.md. Pruebas backend121/Core152/Client131/runtime65/WPF8. Fuentes sin commit, checkpoint completo; sin apagado en esta continuación.

## 29. Texto sin clasificar resuelto · 16/11/2026

Usuario pidió revisar e incorporar texto ambiguo con los identificadores existentes. Se inventariaron 89 capítulos reales de CheatGuys!, sin editar el proyecto técnico. 7,338 bloques Sin clasificar en 76 capítulos, con planes/contexto y validación de todos los párrafos/IDs. Se conservaron escenas y catálogos; se separaron 80 fragmentos sin eliminar IDs originales. Otros 13 guiones conservan exactamente el hash oficial.

El autor pidió el panorama de Cheats and Dragons! T1E12 escena9 y confirmó «si, es akane». Bloque7e2aec7d-7561-40ce-bc87-d65dc7c1aad4 quedó Dialogue/akane/AKANE, con el parlamento íntegro y el encabezado duplicado corregido. Word descargado confirma una sola aparición bajo AKANE.

El plan Free agotó escrituras DO: 33 publicados, CheatManager! registrado pendiente, 42 intactos. Falló incluso SELECT en el constructor. El intento de arranque sin DDL se probó localmente pero no restauró la lectura real; se revirtió a Worker09bf692a-486e-47fc-9056-69864379dd57 y fuentes originales P5. El usuario primero eligió esperar, después activó Workers Paid. Lectura y escritura recuperadas. Se publicó CheatManager! sin repetir la edición y se completaron los 42. NO queda lote pendiente ni esperar a la fecha de reinicio de cuota.

Resultado final PASS: 76 parejas CGS/Word publicadas, descargadas íntegramente y verificadas; inventario final coincide con sus hashes. Cero Sin clasificar en los editables guardados. Etapa Borrador y versión de etapa conservadas en todos los modificados. MCP confirma guardadoDrive=true en los ejemplos posteriores. Informe design/REVISION_TEXTO_AMBIGUO_2026-11-16.md; entrega outputs/infinity-script-revision-ambiguos-2026-11-16 del chat. Trabajo recuperable en work/ambiguous-text-2026-11-16, pending-resume.json ahora COMPLETE.

Operador tools/ScriptReviewOperator: audit <folder>; apply <folder> [documentId]; resume-publication <folder> <documentId>. Usa sesión nativa y APIs normales; los planes y bases pertenecen a esta intervención y NO se deben aplicar otra vez. Ante una futura revisión, leer bases nuevas y respetar cambios posteriores del usuario. Fuentes nuevas de operador sin commit; no se publicó nueva OTA ni se alteró el diseño del editor. P6 físico y renovación del esquema antiguo de ChatGPT siguen siendo asuntos separados del plan previo.

## 30. Ramas unificadas en main · 16/12/2026

`main` reúne la línea Windows 1.9.9 / Android 0.7.7, el conector MCP de Claude, el mantenimiento con QA aislado y lo que solo existía en la carpeta local (instrucciones, informes, herramientas de operador y pruebas). Las ramas de trabajo anteriores se retiran; queda una copia completa en un bundle de Git fuera del repositorio.

Se corrigió que el servidor rechazaba los tipos de estructura que el editor ya produce (encabezado secundario, intercorte, montaje, flashback, regreso al presente e inserto) y se conservó el filtro que no marca como ambiguos los rótulos importados con estilo visual exacto. `backend/src/mcp-reading.ts` queda probado pero sin registrar como herramienta MCP.

Las ejecuciones automáticas de Maintenance y QA quedan desactivadas; ambos flujos se inician a mano. Unificar no despliega el Worker ni publica OTA.

Comprobado: 151 pruebas unitarias y 8 suites de integración del servidor, 186 comprobaciones del modelo, 154 del cliente, compilación Release de Windows con sus verificadores locales y compilación Debug de Android. No se probó en un dispositivo ni contra servicios reales.

## 31. Entrega 1.10.0 preparada · 16/12/2026

Preparados y sin publicar: Worker MCP 1.16.0, Windows 1.10.0 y Android 0.8.0 (37), en `artifacts/release-1.10.0/` (incluye `publicar.ps1`). Producción seguía en MCP 1.15.0, Windows 1.9.9 y Android 0.7.7. No hay migraciones de base pendientes y la publicación del Worker no retira herramientas.

Comprobado: verificadores del editor empaquetado y, en emulador con Android 16, actualización desde 0.6.0 con arranque hasta la biblioteca.

## 32. Entrega 1.10.0 publicada · 16/12/2026

Publicados en el canal estable: Worker MCP 1.16.0 (versión de Cloudflare `bf00339e`), Windows 1.10.0 y Android 0.8.0 (37). Versión anterior del Worker para revertir: `734da525` (MCP 1.15.0). Sin migraciones de base.

Verificado: catálogo público igual al de las pruebas locales, sin herramientas retiradas; ambas descargas del canal coinciden en SHA-256 con lo compilado. Falta comprobar la actualización desde la propia app en los equipos de uso y refrescar el conector en ChatGPT y Claude.

## 33. Actualización 1.11, fase A (fiabilidad) · 17/12/2026

Rama `feature/a-cola-drive`, sin publicar. Diseño en `design/PLAN_ACTUALIZACION_1.11_2026-12-17.md` y plan en `design/plans/2026-12-17-fase-a-fiabilidad.md`. Trabajo conjunto: Claude hizo las tareas 1 a 4 y Codex las tareas 5 y 6 (rama `feature/a-worker-cpu`, ya unida).

- Cola de Drive con retenciones tipificadas (`DriveHold`). Requieren a una persona solo `document_conflict`, `workflow_edit_forbidden`, los errores de entrega y el 403 (`DriveHoldPolicy`). La sesión caducada se reintenta con cualquier nuevo inicio de sesión de su autor. Los avisos de ocupado, pendiente, caducado u obsoleto siguen el reintento escalonado (máximo 120 s).
- Documento abierto en Windows y Android con la misma política. Un conflicto en vivo que el otro autor deja igualado reanuda el guardado automático; un conflicto con Drive sigue esperando revisión.
- Android procesa la cola con WorkManager (`Xamarin.AndroidX.Work.Runtime` 2.10.2.1; la 2.12 choca con AndroidX de MAUI) solo mientras el proceso sigue vivo. Hay una sola pasada de cola por proceso.
- Worker: la sala colaborativa serializa cada mensaje una vez y el limitador ya no borra la tabla en cada petición.

Comprobado: 152 pruebas unitarias y 98 comprobaciones de integración del servidor, pruebas del modelo sin fallos, 167 comprobaciones del cliente, Windows Debug y Release sin avisos con los verificadores api-sync, sync-review, session-recovery, document-tabs y ui-refresh, y Android Release compilado. En emulador con Android 16 (APK `.qa`) se comprobaron el trabajo periódico, la espera sin red y la recreación de la ventana, sin cierres.

Pendiente: publicar un capítulo real desde segundo plano con sesión y backend de pruebas; en Android, resolver conflictos con Drive y publicar el documento abierto con la cuenta de su autor (fase B). Volver a 1.10 deja las retenciones por persona sin reintento automático hasta pulsar Reintentar, lo que conviene anotar en las notas de versión.

## 34. Actualización 1.11, fase B (revisión y coordinación) · 18/12/2026

Rama local `feature/b-revision`, con el servidor de `feature/b-servidor` ya unido. Sin publicar ni desplegar. Plan en `design/plans/2026-12-17-fase-b-revision.md`. Claude hizo las tareas de Windows y Android; Codex, las del servidor.

- Restaurar desde la comparación de revisiones: escenas elegidas o el guion completo. Antes se guarda un hito con la versión actual. Nunca cambia temporada ni episodio, y un bloque trasladado después del hito no se pierde.
- Observaciones asignadas a cuentas del estudio, filtro «Asignadas a mí» y contador por episodio. Los lectores no aparecen como responsables. El índice de D1 se repara al volver a abrir la bandeja.
- Búsqueda en la temporada y continuidad de personaje. Los episodios que no se pueden leer se enumeran con su motivo, también en el MCP (`skipped`).
- Android resuelve conflictos: por bloques si el capítulo tiene sala y por versión completa si no la tiene. Ambas versiones quedan respaldadas.
- Un guardado pendiente conserva a su autor. Ninguna vía de Windows o Android lo publica con otra cuenta conocida.

Orden de publicación: primero la migración `0020_review_assignments.sql`, después el Worker y al final las aplicaciones. La versión MCP sigue en 1.16.0 hasta la entrega.

Comprobado sobre la rama unida: 174 pruebas unitarias y 101 comprobaciones de integración del servidor, pruebas del modelo sin fallos, 204 comprobaciones del cliente, Windows Debug y Release sin avisos con los seis verificadores (api-sync, sync-review, session-recovery, document-tabs, workflow y ui-refresh) y Android Release compilado. Dos revisiones independientes de solo lectura; sus hallazgos importantes quedaron corregidos.

Recorrido en emulador (Android 16, 720 × 1280, APK `.qa`, workerd local y Drive simulado): búsqueda, asignación, restauración de una escena retirada, guardado pendiente con cambio de cuenta y conflicto por bloques. Sin cierres. Capturas locales en `outputs/fase-b-emulador/`.

Pendiente: probar en el emulador la resolución por versión completa, la búsqueda con resultados en varios episodios y los capítulos con etapa; medir la búsqueda con una temporada real. La biblioteca de Android actualiza el contador solo al reabrir la página, y en Windows «Publicar la versión de este equipo» aún no envía la versión de etapa. Los pendientes sin autor registrado los adopta la siguiente cuenta que entra.

## 35. Entrega 1.11.0 preparada · 18/12/2026

Preparados y sin publicar, con las fases A y B: Worker MCP 1.17.0, Windows 1.11.0 y Android 0.9.0 (38), en `artifacts/release-1.11.0/`. Producción sigue en MCP 1.16.0, Windows 1.10.0 y Android 0.8.0 (37). La rama `feature/b-revision` no se ha unido a `main` ni se ha subido.

`publicar.ps1` aplica la migración D1 `0020_review_assignments.sql`, despliega el Worker, comprueba su catálogo, sube los paquetes a R2, publica el canal y verifica ambas descargas. Se detiene si el servidor no coincide con el commit preparado `2775661` o si hay otra migración pendiente. Requiere sesión de administrador en el editor.

- Windows: 75199626 bytes, SHA-256 `676be0fd00a6d91e184dc06b67c5ba055825bd47935ffac77f243edeee2f62ad`.
- Android: 66794350 bytes, SHA-256 `e0a8b142a1f4ddaa334ef537dfd1a96a24b799325a64eb908c78af91dc8424ba`, certificado original.

Volver al Worker 1.16: las cuentas responsables se guardan en `scene_note_owners`, aparte de `scene_notes`, para que la versión anterior pueda seguir escribiendo observaciones. La migración no se deshace ni hace falta.

Comprobado: 175 pruebas unitarias y 101 de integración del servidor; seis verificadores sobre el editor empaquetado; en emulador con Android 16, actualización de 0.8.0 a 0.9.0 con un borrador local conservado. El catálogo MCP agrega `restore_script_revision` y `review_assignments`, sin retirar herramientas.

Pendiente: instalar 1.11.0 sobre una 1.10.0 real en Windows y, tras publicar, refrescar el conector en ChatGPT y Claude. Si se vuelve a las aplicaciones 1.10, los guardados retenidos por persona no se reintentan solos hasta pulsar Reintentar.

## 36. Entrega 1.11.0 publicada · 18/12/2026

Por orden de Ramón se publicó la entrega preparada en §35. Migración `0020` aplicada en D1. Worker MCP 1.17.0 activo, versión `8d279437-ef48-486e-8c08-f9a6d07b0159` (anterior: `bf00339e`). Canal estable: Windows 1.11.0, publicación `4a204b0a-ef83-45be-975d-3768184eb8ca`, y Android 0.9.0 (38), publicación `5df5e5f3-ad67-4f82-a346-ada82ae063a6`. Las descargas por la ruta del actualizador coinciden en tamaño y SHA-256 con los paquetes preparados.

`publicar.ps1` se detuvo tras desplegar el Worker porque la propagación superó su espera. Con el catálogo ya estable, `publicar-reanudar.ps1` completó los pasos 3 a 5 sin repetir el despliegue. Conviene ampliar esa espera en la próxima entrega.

Pendiente: actualizar un Windows 1.10.0 y un Android 0.8.0 reales desde la propia aplicación y refrescar el conector en ChatGPT y Claude. La rama sigue sin unirse a `main` ni subirse.

Fase C: plan en `design/plans/2026-12-18-fase-c-produccion.md`. Ramón aplazó la hoja de doblaje y el modo grabación (C3).

## 37. Fase C en pausa · 18/12/2026

Rama local `feature/c-produccion`, sin unir, subir ni publicar. Producción sigue en la entrega 1.11.0 (§36). Implementadas por Codex y revisadas las tareas 1–10 del plan `design/plans/2026-12-18-fase-c-produccion.md`: estadísticas iguales en Windows, Android y servidor, CSV en Android, estadísticas de temporada, impacto entre hitos con CSV y MCP 1.18.0 con 58 herramientas. Sin migraciones ni tablas nuevas. C3 (cabina) aplazada.

Comprobado: Core 226, cliente 214, servidor 190 e integración 102, sin fallos. WPF compila; Android Release compiló en el entorno de Codex. Un capítulo con 1.000 diálogos modificados ocupa 2 páginas en las aplicaciones.

Para retomar:

1. Leer el diff de las correcciones de pantalla del último bloque (`SceneReviewWindow.cs`, `SceneReviewPage.cs`, `SeasonSearchWindow.cs`, `SeasonSearchPage.cs`); solo se han pasado sus pruebas.
2. Recorrer en emulador la ficha de personaje, el CSV, las estadísticas de temporada y el impacto, y los verificadores WPF en Release.
3. Tarea 15: ida y vuelta C → Worker 1.17 → C sobre el mismo almacenamiento, y aplicaciones nuevas contra un servidor 1.17 real.
4. `production_change_report` sin filtro ocupa 84 páginas en ese capítulo y supera las 30 llamadas por minuto; con `characterId`, 17. Decidir si basta o conviene un resumen previo.
5. Los nombres con acento inicial quedan después de la Z en los empates de las estadísticas.
6. Numeración y preparación de la siguiente entrega.

## 38. Fase C terminada en desarrollo · 18/12/2026

Cierra los pendientes 1–5 de §37. Rama local `feature/c-produccion`, sin unir, subir ni publicar. Producción sigue en 1.11.0 y MCP 1.17.0 (§36). C3 (cabina) aplazada.

Añadido sobre §37: respuestas tardías descartadas al cambiar de cuenta, guion, filtro o pantalla; CSV de Android con nombre legible; estadísticas en lotes de 50; empates por nombre sin diacríticos, iguales en Core y servidor; `production_change_report` con `summary:true`, que resume el informe en una sola consulta para después filtrar por `characterId`; singulares en las cifras nuevas.

Comprobado: Core 231, cliente 214, servidor 191, integración 102 y `npm run test:rollback` (C → Worker 1.17, commit 2775661 → C sobre el mismo almacenamiento) con identificadores, autoría, responsable, hitos, restauración, impacto y estadísticas. El Worker 1.17 responde 404 `not_found` a `season/usage` y 400 `invalid_review_action` a `impact`. Seis verificadores WPF Release sin fallos; requieren `DOTNET_ROOT` apuntando a `.tools/dotnet`. Emulador Android 16 con estudio local de ensayo: ficha, ambos CSV, estadísticas de temporada parciales e impacto con filtro, sin cierres.

Sin comprobar: aplicaciones nuevas conectadas de extremo a extremo a un servidor 1.17 (sus respuestas y su interpretación se probaron por separado); pantallas con temporadas largas reales; teléfono físico; interacción manual de las pantallas nuevas de Windows.

Siguiente paso, solo con orden expresa: numerar y preparar la entrega. No hay migraciones de D1. El Worker 1.18 debe publicarse antes que las aplicaciones.

## 39. Entrega 1.12.0 preparada · 18/12/2026

Paquetes de la fase C preparados en `artifacts/release-1.12.0/`. La entrega **NO está publicada** y la rama `feature/c-produccion` **NO se ha unido a `main`**. Producción sigue en Windows 1.11.0, Android 0.9.0 (38) y Worker MCP 1.17.0 según §36.

Windows y Android incorporan estadísticas por personaje y temporada, comparación de impacto entre hitos y exportación CSV. El catálogo local MCP 1.18.0 contiene 58 herramientas y coincide con el de integración.

- Windows 1.12.0 x64, 75216174 bytes, SHA-256 `b19172f234c1b75023f4859f1467df2374a1f295e17f7a7c8943f68edaa2f3f1`.
- Android 0.10.0 (39), 66843502 bytes, SHA-256 `8712273e92069def10cad547f38e5f3bd89a3a53657ef79948e3488bc6cca8ec`. El coordinador firmó el APK y confirmó el certificado original, SHA-256 `5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218`.

Comprobado por Codex en el entorno aislado. Core 231 y cliente 214 correctas, sin fallos. TypeScript sin errores. Servidor 190 correctas y 1 fallida por la restricción de red en la prueba 123. Fuera del entorno aislado, el coordinador confirmó servidor 191 de 191, integración 102 correctas y 0 fallidas, y vuelta C → Worker 1.17 → C correcta.

`publicar.ps1` comprueba la sesión de administrador, las versiones estables de partida y los paquetes. Aborta si hay migraciones pendientes. Despliega primero el Worker y espera hasta cinco minutos por el catálogo antes de subir los paquetes a R2, publicar ambos canales y comprobar las descargas. Si la propagación tarda más, `publicar-reanudar.ps1` repite las comprobaciones y continúa desde R2 sin desplegar de nuevo. Solo se ha analizado la sintaxis de ambos scripts.

Comprobado después por el coordinador sobre los paquetes de esta entrega:

- Manifiesto de Windows firmado con la clave original (`windows-manifest.signed.json`): el contenido firmado es 1.12.0, código 1012000, con el SHA-256 y el tamaño de arriba.
- APK: paquete `studio.infinitybrothers.script`, versionCode 39, versionName 0.10.0, alineado a 16 KB y con el certificado original.
- Seis verificadores WPF sobre el editor 1.12.0 empaquetado, con `DOTNET_ROOT` definido: `api-sync` 13, `sync-review` 8, `session-recovery` 22, `document-tabs` 23, `workflow` 12 y `ui-refresh` 25 comprobaciones, todas correctas. `api-sync` escribe `sync-checks.txt` en lugar de `checks.txt`.
- Emulador Android 16 (`InfinityScriptAPI36`): actualización de 0.9.0 (38) a 0.10.0 (39) con `install -r` y la firma original. Se conservaron `firstInstallTime` y un fichero marcado en los datos privados; la app arrancó hasta su pantalla de carga sin fallos en el buffer de errores. No se inició sesión con ninguna cuenta, así que las pantallas nuevas no se recorrieron en este ensayo.

Sin comprobar: el paso 0 de `publicar.ps1` (compila un proyecto auxiliar que lee la sesión de administrador por reflexión; falla antes de cualquier cambio si algo no cuadra), instalar 1.12.0 sobre una 1.11.0 real en Windows, las aplicaciones nuevas contra un servidor 1.17 real, una temporada larga real y un teléfono físico. `publicar-reanudar.ps1` solo sirve si aún no se ha publicado ningún canal: su paso 0 exige que producción siga en 1.11.0 / 0.9.0 (38).

`publicar.ps1` y los paquetes están en `artifacts/`, que Git ignora: no tienen copia en el repositorio. La publicación, el marcador `__COMMIT_PREPARADO__` (se sustituye tras el commit de esta entrega) y los recibos de descarga quedan pendientes de la orden expresa de Ramón.

## 40. Entrega 1.12.0 publicada · 18/12/2026

Por orden expresa de Ramón se publicó la entrega preparada en §39 con `artifacts/release-1.12.0/publicar.ps1`, sin detenciones ni reanudación. Sin migraciones de D1. Worker MCP 1.18.0 activo, versión `2986a510-b3a9-4bfb-ac76-f17107718f55` (anterior: `8d279437`, MCP 1.17.0). Canal estable: Windows 1.12.0, publicación `26ee8734-02a4-4be2-be8c-32408c9cd998`, y Android 0.10.0 (39), publicación `a1b7b1b7-25d5-480b-b0de-ce4b53aeb1e9`.

Comprobado después de publicar: las descargas por la ruta del actualizador coinciden en tamaño y SHA-256 con los paquetes preparados (Windows 75216174 bytes, `b19172f2…f3f1`; Android 66843502 bytes, `8712273e…a8ec`), y el catálogo del Worker en producción coincide con `worker-discovery.json` (58 herramientas). El paso 0 del script, que se había quedado sin ejecutar, funcionó: la sesión de administrador era válida y producción partía de 1.11.0 / 0.9.0 (38). La espera de propagación de cinco minutos no hizo falta; el catálogo coincidió en la primera comprobación.

Para volver atrás: el Worker `8d279437` (MCP 1.17.0) sigue siendo compatible con los datos de la fase C (`npm run test:rollback`). Las aplicaciones 1.12 contra un servidor 1.17 no se probaron de extremo a extremo: sus pantallas nuevas fallarían con 404 o 400 en `season/usage` e `impact`.

Pendiente de Ramón: actualizar Windows y Android desde la propia aplicación a la 1.12 (sigue sin probarse una actualización real en Windows y en un teléfono físico) y refrescar el conector de Infinity Script en ChatGPT y Claude para que vean las tres herramientas nuevas.

Por orden expresa de Ramón, `feature/c-produccion` se unió a `main` por avance rápido (36 commits, de `fcfd55d` a `9f058da`) y `main` se subió a GitHub (`infinitybrooo/Script`, repositorio privado). `feature/b-revision` y `feature/c-produccion` quedan contenidas en `main`. No se subieron `feature/a-cola-drive`, `feature/a-worker-cpu` ni `feature/b-servidor`. `artifacts/` (paquetes, scripts de publicación y recibos de `release-1.11.0` y `release-1.12.0`) sigue ignorado por Git y solo existe en este equipo.

## 41. Windows 1.12.1 publicada · 21/12/2026

Por orden expresa de Ramón se publicó Windows 1.12.1 en el canal estable (código 1012001, publicación `93aa6a53-0a36-47c4-a48c-155576a4bb8e`), desde `4ad6dba` en `main`. Android sigue en 0.10.0 (39) y el Worker no cambia. Sin migraciones.

Corrige pérdida de texto en la vista de bloques. Tras confirmar un guardado en Drive, `AutomaticDriveSave.cs` sustituye `session.Project` sin redibujar y las tarjetas seguían escribiendo en los bloques anteriores (código presente desde `6d3fdd8`, 6/11/2026). `BlockEditor.cs` busca ahora el bloque vigente por Id en cada edición. La prueba está en `--verify-blocks`: falla sin la corrección y pasa con ella.

Comprobado: la descarga por la ruta del actualizador coincide en tamaño y SHA-256 con el instalador (75213559 bytes, `74135672…790e`). app/Tests 231 y Client.Tests 209 sin fallos; blocks, inputs, redesign, studio, chapter, document-tabs, session-recovery y workflow sin fallos en una copia con la cuenta aislada. `--verify-features` se detiene, como en 1.12.0, en la renumeración de encabezados importados. Recibos en `artifacts/release-1.12.1/` (fuera de Git).

Sin comprobar: un guardado real en Drive seguido de escritura y la actualización real desde 1.12.0. Los verificadores de `main` abren la identidad guardada del usuario: no ejecutarlos desde `main` hasta unir `feature/ui-windows`, que ya los aísla.

## 42. Entrega 1.13.0 publicada · 21/12/2026

Corrección del 21/12/2026: esta entrega NO contiene el rediseño de pantallas aprobado en `maquetas/project`. Lleva tema, énfasis, arranque, diálogos y correcciones; las disposiciones de Biblioteca, Etapas, Búsqueda y Revisiones de Windows, y las de Android y buena parte del panel, siguen siendo las anteriores.

Por orden expresa de Ramón se unió el rediseño a `main` (`013ceb5`, avance rápido desde `5a324f8`), se subió a GitHub y se publicó con `artifacts/release-1.13.0/publicar.ps1`. Sin migraciones y sin cambios en el catálogo MCP (1.20.0, 59 herramientas). Worker activo: versión `7cd1242c-1d02-4c01-8467-40f3363b6382` (anterior: `6f323580-0c1b-4dd3-87aa-07edee1b6277`). Canal estable: Windows 1.13.0 (código 1013000), publicación `d9d07d76-5a53-4acb-bb2e-fa46f1c4d502`, y Android 0.11.0 (40), publicación `b0d40656-ed88-468e-ab90-2a415dd0f768`.

Contiene: tema Sistema/Oscuro/Claro y cinco énfasis en Windows, Android, panel y páginas web; pantalla de inicio «Cinta infinita»; panel reorganizado; diálogos propios; numeración de episodio en capítulos importados de Word; escritura y búsqueda más rápidas en Windows.

Corrige en el editor de Windows: el cursor saltaba al encabezado tras Ctrl+Z o un cambio remoto; Enter con selección duplicaba texto; una lista sacaba párrafos del guion; volver a Bloques tras editar en la vista continua pisaba lo escrito; borrar en el borde de un campo lo unía con el vecino; editar una escena con pantalla, HUD u otro recurso añadía un bloque de acción con un espacio (desde 1.0.0). La versión nueva no elimina los bloques vacíos que ya existan en los guiones. Pruebas en `--verify-text-safety` (146); ejecutarla sola, porque su comprobación de foco puede fallar junto a otras ventanas de prueba.

Comprobado: descargas por la ruta del actualizador idénticas a lo compilado (Windows 75298704 bytes, `8440de8d…cae1`; Android 66904942 bytes, `1629df3a…3d27`); catálogo y archivos públicos del panel iguales al repositorio; app/Tests 283, Client.Tests 230, backend 216, panel 138 e integración sin fallos; catorce baterías de Windows, arranque y tecleo sin fallos; Android en 320, 360, 840 dp y apaisado; actualización 0.10.0 → 0.11.0 en emulador API 36 con la firma original.

Sin comprobar: actualización real de Windows desde 1.12.1, guardado real en Drive y colaboración real tras los cambios del editor, teclado físico e IME, teléfono físico, Android 10, TalkBack, y las páginas de Android que exigen cuenta (conflictos, Drive del estudio, revisión de entrega).

Pendiente para otra entrega: en la vista continua un diálogo vacío solo se elimina desde Bloques; fusionar o eliminar escena va por índice y podría afectar a otra si llega una escena remota con la pregunta abierta; una sola escena de 1.000 bloques sigue por encima de 50 ms por tecla; en Android, componentes, retoques de biblioteca y tablero, formularios y accesibilidad (paquetes A2–A5) y los selectores del sistema, que no siguen el énfasis y dicen «Cancel».

Para volver atrás: `wrangler rollback 6f323580-0c1b-4dd3-87aa-07edee1b6277` restaura servidor y panel; las aplicaciones no cambian contratos con el servidor.

## 43. Entrega 1.14.0 publicada · 22/12/2026

Por orden expresa de Ramón se unió el rediseño a `main` (`cc2b6aa`), se subió a GitHub y se publicó con `artifacts/release-1.14.0/publicar.ps1`. Sin migraciones y sin cambios en el catálogo MCP. Worker activo: versión `d28d96aa-0df2-4f22-8d4b-aa34d2a68273` (anterior: `7cd1242c-1d02-4c01-8467-40f3363b6382`). Canal estable: Windows 1.14.0 (código 1014000), publicación `4ebafe43-e258-4d96-b7de-142482b5f584`, y Android 0.12.0 (41), publicación `1a7737d4-18fc-484c-8fe1-e2cbf7a19c55`.

Contiene las disposiciones de las maquetas aprobadas: Biblioteca, Gestión de etapas, Buscar y Revisiones en Windows; Inicio, tablero, aprobación, observaciones, Apariencia y diálogos en Android, cuyo arranque y barra de estado ya siguen el tema; Gestión de etapas, estados y vista móvil del panel; página pública, consentimiento y retornos. En Android, lo que Inicio no muestra está en «Más».

Comprobado: descargas por la ruta del actualizador idénticas a lo compilado (Windows 75335061 bytes, `ee094402…1b61`; Android 67076836 bytes, `500c3c55…78d8`); catálogo y archivos públicos del panel iguales al repositorio; app/Tests 283, Client.Tests 230, actualizador 22, backend 216 (1 omitida por insumos privados), integración 118 y panel 143 sin fallos; nueve verificadores de Windows; Android en 320, 360, 390, 800 y 1067 dp y apaisado; actualización 0.11.0 → 0.12.0 en emulador API 36 con la firma original. Ramón probó los paquetes antes de publicar y dio el visto bueno.

Sin comprobar por el equipo de desarrollo: actualización de Windows desde 1.13.0 por el propio programa, TalkBack, DPI altos y Android 10.

Pendiente de decisión: botones «Volver» e «Intentar de nuevo» en las páginas de retorno, y mostrar en el historial los cambios directos de etapa (exige ampliar la API).

Para volver atrás: `wrangler rollback 7cd1242c-1d02-4c01-8467-40f3363b6382` restaura servidor, panel y webs; las aplicaciones no cambian contratos con el servidor.

## 44. Entrega 1.14.1 publicada · 22/12/2026

Por orden expresa de Ramón se subió `main` (`45904ae`) y se publicó con `artifacts/release-1.14.1/publicar.ps1`. Sin migraciones, sin cambios en el catálogo MCP y sin versión nueva de Android (sigue la 0.12.0). Worker activo: `f04be6aa-3313-4bd8-a88a-0966ea68bfb0` (anterior: `d28d96aa-0df2-4f22-8d4b-aa34d2a68273`). Canal estable de Windows: 1.14.1, publicación `0d639741-af59-442b-8a13-1853a8b913b1`, 75358423 bytes, SHA-256 `732af03b…e4a3`, descargada por la ruta del actualizador e idéntica a la compilada.

- **Carátula:** la 1.14.0 se quedó sin responder al cambiarla. El informe de Windows (AppHangXProc) indica una espera a otro proceso con el selector de archivos y sus complementos ya cargados; no identifica cuál. El selector, la lectura de la imagen y la consulta de permisos salen del hilo de la interfaz (`app/Exterior/ProductionCover.cs`). Ramón confirmó en su equipo que la carátula funciona.
- **Retornos:** en Windows, «Intentar de nuevo» y «Volver a la app», atendidos por el servidor local del acceso (`StudioAccount.ServeReturn`, clave aleatoria, 30 minutos). En el móvil, «Volver a la app» cuando la solicitud caducó. En Drive, «Intentar desde el panel».

Comprobado: app/Tests 283, Client.Tests 230, actualizador 22, backend 216 (1 omitida por insumos privados), panel 143 y cinco verificadores sobre el programa final. Estas pruebas unitarias son ejecutables: se lanzan con `dotnet run`; `dotnet test` termina con código 0 sin ejecutar ninguna.

Sin comprobar: los botones de Windows con un fallo real de Google. Si Android ya cerró la aplicación, el enlace del móvil no la abre.

Pendiente: `RequireStudioProject` síncrono puede detener la ventana hasta 12 s con red lenta al abrir guiones y entrar en algunas secciones; existe `RequireStudioProjectAsync`. Pospuesto por Ramón: mostrar en el historial los cambios directos de etapa (exige ampliar la API).

Para volver atrás: `wrangler rollback d28d96aa-0df2-4f22-8d4b-aa34d2a68273` restaura servidor y webs.

## 45. Entrega 1.14.2 publicada · 22/12/2026

Por orden expresa de Ramón, que probó el instalador, se subió `main` (`317efe6`) y se publicó solo Windows con `artifacts/release-1.14.2/publicar.ps1`. Servidor (`f04be6aa`) y Android (0.12.0) no cambian. Publicación `4690e1ae-1671-48d5-8a57-22d7bdba9f4a`, 75355886 bytes, SHA-256 `e841d869…b165`, descargada por la ruta del actualizador e idéntica a la compilada. Anterior: 1.14.1, `0d639741-af59-442b-8a13-1853a8b913b1`.

- **Acceso sin detener la ventana:** resuelve el pendiente de §44. `RequireStudioProject` espera 0,4 s y, si el servidor no ha contestado, abre `app/AccessWaitWindow.cs`, que mantiene viva la interfaz y bloquea el resto. El límite sigue en 12 s. Cancelar no retira permisos conocidos; al volver a Inicio y al recuperar pestañas no se puede cancelar.
- **Permiso reutilizado:** una confirmación del servidor vale 5 s para la misma cuenta y sesión (`AccessReuse`). Una retirada de acceso en ese intervalo se nota al terminarlo.
- **Archivo cambiado durante la espera:** `OpenProject` vuelve a leerlo antes de abrirlo.

Comprobado: app/Tests 283, Client.Tests 230, actualizador 22, `ui-refresh` 144 (Debug) y seis verificadores sobre el programa final. `--verify-studio-access` cubre red lenta, servidor mudo, cancelación, revocación y cambio de sesión; pausa máxima 0,47 s.

Pospuesto por Ramón: mostrar en el historial los cambios directos de etapa (exige ampliar la API).

Para corregir Windows hace falta publicar una versión superior.

## 46. Entrega Android 0.12.1 publicada · 22/12/2026

Por orden expresa de Ramón, que probó en su Poco X7 un APK de prueba con el mismo código, se subió `main` (`54378c2`) y se publicó solo Android con `artifacts/release-android-0.12.1/publicar.ps1`. Servidor y Windows (1.14.2) no cambian. Android 0.12.1 (42), publicación `95bafab7-9c3b-4acc-a304-61d3424570df`, 35336296 bytes, SHA-256 `4b0b6ef6…5612`, descargada por la ruta del actualizador e idéntica a la compilada. Anterior: 0.12.0 (41), `1a7737d4-18fc-484c-8fe1-e2cbf7a19c55`.

- **Causa del «no responde»:** cada mensaje de colaboración comparaba, guardaba y redibujaba el capítulo entero en el hilo de la pantalla. Ahora pasa por `LiveSession.AcceptInBackground`, `FlushInBackground` y `CaptureInBackground`, y lo tecleado mientras tanto conserva la revisión que el autor tenía delante. Windows sigue con la vía síncrona.
- **Editor:** `app/Mobile/LazyBlocks.cs` crea solo los bloques cercanos a la pantalla y conserva la posición de lectura. `RefreshEditor` sustituye solo lo que cambia.
- **Biblioteca:** `ProductionLibraryCache` comprueba cada descarga por su huella, sin interpretar el capítulo. `ReadDocument` lo valida al abrirlo.
- **Ensayo con sesión:** `LiveJourney.cs` y `PerformanceJourney.cs` solo entran en compilaciones QA (`InfinityMaintenanceQa`).
- **Compilar siempre desde cero** (`dotnet clean -c Release`): el empaquetado incremental produjo un APK que se cerraba al arrancar.

Comprobado: app/Tests 283, Client.Tests 270; recorridos QA en Android 14 y 15 y ancho de tableta; actualización 0.12.0 → 0.12.1 en Android 14 con un guion local conservado. Sin comprobar por el equipo de desarrollo: la instalación desde el actualizador de la propia app.

Las ramas de trabajo, ya contenidas en `main`, se eliminaron.

## 47. Entrega Windows 1.15.0 y Android 0.13.0 publicada · 24/12/2026

Por orden expresa de Ramón, que probó el ensayo, se subió `main` (`bafe8a1`) y se publicó con `artifacts/release-1.15.0/publicar.ps1`. El servidor (`f04be6aa`) no cambia y el formato del guion tampoco.

- **Windows 1.15.0:** publicación `871269b1-8c24-4456-acf4-a149c3fedc06`, 75420444 bytes, SHA-256 `9d77f614…2e7b`. Anterior: 1.14.2, `4690e1ae-1671-48d5-8a57-22d7bdba9f4a`.
- **Android 0.13.0 (43):** publicación `67edbca0-7f50-483c-b309-b6b0dbc580de`, 36434229 bytes, SHA-256 `91d2f1b3…434f`. Anterior: 0.12.1 (42), `95bafab7-9c3b-4acc-a304-61d3424570df`.

Ambas se descargaron por la ruta del actualizador y son idénticas a las compiladas.

- **Formatos:** importar y exportar Final Draft (`FdxReader`, `ScreenplayExport`) y Fountain (`FountainReader`).
- **Estadísticas:** duración estimada con ritmo calibrable (`ScriptTiming`), mapa del capítulo y color por personaje (`CharacterPalette`). El temporal nunca se guarda en la ficha; el lavanda inicial `#BCA9DC` cuenta como «sin color».
- **Exportación y lectura:** solo las líneas de los personajes elegidos (`ScriptExtract`) y lectura continua con resaltar o aislar.

Comprobado: app/Tests y Client.Tests (275) sin fallos, actualizador 22; `ui-refresh` 144 (Debug) y seis verificadores sobre el programa final; actualización 0.12.1 → 0.13.0 en emulador con la firma original.

Sin comprobar por el equipo de desarrollo: abrir un FDX exportado en Final Draft real, la instalación desde el actualizador de cada app, las funciones nuevas en un capítulo compartido con cuenta y TalkBack. Una pasada de `--verify-insights` avisó una vez de que el guion de ensayo había cambiado; no se repitió y la comprobación anota ahora la diferencia.

Aplazado por Ramón: modo de grabación y hoja de doblaje.

## 48. Entrega Windows 1.15.1 publicada · 24/12/2026

Por orden expresa de Ramón, que probó el acceso real con Google, se publicó con `artifacts/release-1.15.1/publicar.ps1` desde el commit local `85f0c78` de `feature/acceso-windows`. Al publicarse, `main` en GitHub no incluía todavía este código. Android sigue en 0.13.0.

- **Windows 1.15.1:** publicación `1c4fdbe4-d88f-4696-9af0-3c8ecc58e939`, 75412772 bytes, SHA-256 `f7b702fd…1e20`, descargada por la ruta del actualizador e idéntica a la compilada. Anterior: 1.15.0, `871269b1-8c24-4456-acf4-a149c3fedc06`.
- **Servidor:** `2d929ac4-0472-4c95-ad6f-ffdef6f1a7d5`, desplegado antes desde `e297fb5`. Anterior: `f04be6aa-3313-4bd8-a88a-0966ea68bfb0`. Volver a la anterior impide iniciar sesión en Windows 1.15.1. Sin migraciones.
- **Acceso:** Windows entra con Google mediante `/v1/mobile/*` con `returnToWindows` (`WindowsSignIn`), sin importar el JSON del cliente OAuth. El retorno local lleva un ticket de un solo uso. `/v1/auth/challenge` y `/v1/session` se conservan para las versiones anteriores.

Comprobado: servidor 220 y 1 omitida, integración 118, Client.Tests 291, app/Tests 361, actualizador 22; sobre el programa final, `identity` 25, `session-recovery` 22, `document-tabs` 23 y `studio-access` 23.

Sin comprobar por el equipo de desarrollo: la instalación desde el actualizador de la app y el primer acceso en una PC sin datos previos. El README enlaza ya este instalador, guardado en `downloads/`.

## 49. Entrega Windows 1.15.2, Android 0.13.1 y servidor publicada · 25/12/2026

Por orden expresa de Ramón, que probó el instalador, se subió `main` (`169e418`) y se publicó con `artifacts/release-1.15.2/publicar.ps1`. Sin migraciones ni cambios en el catálogo MCP (1.20.0).

- **Servidor y MCP:** `74827814-1595-448d-ad62-2cc38bc18514`, desplegado antes desde `e7688ad`; su código no cambia hasta `169e418`. Anterior: `2d929ac4-0472-4c95-ad6f-ffdef6f1a7d5`. Volver a ella recupera el 409 en capítulos con fichas compartidas.
- **Windows 1.15.2:** publicación `e287ee13-3724-4bab-883a-abef91ca34fa`, 75420672 bytes, SHA-256 `0a140e94…78fc`. Anterior: 1.15.1, `1c4fdbe4-d88f-4696-9af0-3c8ecc58e939`. Se compiló antes del commit, por eso su ProductVersion cita `e7688ad`; el código del programa es el de `e79e77a`.
- **Android 0.13.1 (44):** publicación `58820c46-8af3-4b80-8fde-e8ce1d0aee29`, 36454709 bytes, SHA-256 `f78c9082…4805`. Anterior: 0.13.0 (43), `67edbca0-7f50-483c-b309-b6b0dbc580de`.

Ambas se descargaron por la ruta del actualizador y son idénticas a las compiladas.

- **Huella unificada:** la huella del guion compartido incluye las fichas en servidor, Windows y Android. El servidor acepta también la de versiones anteriores si el documento entero coincide.
- **Edición sin conexión:** al reconectar, Core `SharedScript.OfflineBases` decide por clave en ambas aplicaciones; el texto pendiente se conserva aunque se retire el permiso.

Comprobado: servidor 234 y 1 omitida, integración en 8 suites, Client.Tests 416, app/Tests sin fallos; ocho verificadores de Windows (433) y cuatro sobre el programa final; recorrido en vivo en Android 14 y actualización 0.13.0 → 0.13.1 con la firma original. En producción, una ficha creada por el MCP en el capítulo técnico `236a0067` (NO CANON) se guardó en Drive.

Sin comprobar por el equipo de desarrollo: el corte de conexión en un teléfono real y la instalación desde el actualizador de cada app. Límite conocido: un cierre brusco entre guardar el documento y su estado, seguido de volver a escribir sin conexión exactamente el texto anterior, puede tomar la versión de la sala.

## 50. Servidor: fichas originales al restaurar un hito · 25/12/2026

Por orden de Ramón se desplegó `fa1d5156-690e-4fb1-ac11-e3c535ac1aba` desde `68af786`. Anterior: `74827814-1595-448d-ad62-2cc38bc18514`. Sin migraciones, sin cambios en el catálogo MCP (1.20.0) ni en Windows o Android.

- **Causa:** un hito anterior a la primera edición de fichas no guarda `characters`. Al restaurarlo entero, la sala borraba las suyas y quedaban a la vista las del documento publicado, que ya eran las nuevas.
- **Arreglo:** `castBefore` (`patch-storage.ts`) toma las fichas previas de la primera edición registrada después del hito. Sirve para hitos ya existentes. Sin registro, se conservan las vigentes y el historial anota «fichas sin cambios». Restaurar solo algunas escenas no toca las fichas.

Comprobado: servidor 235 y 1 omitida, ocho suites de integración con Drive simulado y `npm run test:rollback`. Tras el despliegue, solo lecturas: salud, sesión del MCP, Drive y dos capítulos técnicos en `saved`. No se restauró ningún hito en producción.

Límite: si el servidor anterior ya había restaurado un hito así, puede faltar el registro de algún tramo y se conservan las fichas vigentes.

Para volver atrás: `wrangler rollback 74827814-1595-448d-ad62-2cc38bc18514`; solo recupera el defecto anterior.
