# Fase C · Producción — Plan de implementación

**Objetivo.** Obtener las mismas cifras en las dos aplicaciones y el MCP, explicar qué cambió entre hitos y preparar el trabajo de cabina sin alterar el manuscrito.

**Base.** `feature/b-revision`, `bace123`, 18/12/2026. Referencias en `design/PLAN_ACTUALIZACION_1.11_2026-12-17.md` §§1–7, `design/plans/2026-12-17-fase-b-revision.md` y `CONTINUIDAD_INFINITY_SCRIPT.md` §§34–35. Rutas relativas a la raíz. Las firmas nuevas son propuestas. Todas las casillas están pendientes.

**Arquitectura.** El Worker TypeScript lee los documentos autorizados y los hitos de cada sala. WPF y MAUI comparten modelos, agregación y escritura CSV en Core. Solo hay dos implementaciones del recuento por documento, sujetas al mismo contrato de pruebas.

| Resultado | Responsable único salvo el recuento por documento | Consumidores |
|---|---|---|
| Cifras de un documento | ScriptStatistics en Core y su equivalente pequeño en `backend/src/script-statistics.ts` | Ficha, CSV y resúmenes de episodio |
| Resúmenes paginados | Worker sin estado, mismo recorrido para HTTP y MCP | Apps y character_usage_report |
| Totales de temporada, ausencias y parejas | SeasonUsage en Core | Windows y Android |
| Impacto, clave de interpretación y, opcionalmente, hoja de doblaje | TypeScript en la sala que conserva los hitos | Apps e informe MCP de impacto. La hoja solo llega a las apps |
| CSV de estadísticas, impacto y hoja | Escritor de Core | Windows y Android |

**Entrega base.** C1, C2 y C4 funcionan completos sin C3. El informe identifica cambios y deja la regrabación «sin confirmar» cuando falta evidencia. C3 añade la hoja, las marcas y su consulta desde el informe, sin cambiar el catálogo MCP.

## Inventario y desfases

- **C1 · M4, F5, X3.** `app/Core/ScriptModel.cs:8,147–163` ya excluye blancos, separa siete modalidades y cuenta palabras y escenas distintas solo para hablado, voz superpuesta, fuera de campo y teléfono. `app/StudioWorkspace.cs:56` usa ese cálculo. `app/Mobile/CharactersAndFiles.cs:45` cuenta cualquier Dialogue y muestra escenas de ficha. `app/ScriptExport.cs:128–135` ya protege celdas, escribe nueve columnas y BOM. `app/Mobile/WorkbenchPage.cs:226` ofrece CGS, Word y Markdown y desvía Final a entrega. Sigue faltando CSV móvil.
- B ya aporta `app/Core/SeasonSearch.cs:3–25`, `app/WorkflowAccount.cs:9–10`, `app/Client/WorkflowClient.cs:23–24`, `backend/src/index.ts:74–75` y `backend/src/editorial-search.ts:32–107`. Hay orden, tres documentos por tanda, límite de 5 MiB para Word y motivos de omisión. Las coincidencias de búsqueda son parciales y no sirven para sumar la temporada. WPF excluye Client (`app/CheatGuys.Script.csproj:9–10`), MAUI lo referencia (`app/Mobile/InfinityScript.Mobile.csproj:6`). Compartir DTO y paginación en Core.
- **C2 · X1.** `backend/src/scene-reviews.ts:76–109,146–160` ya compara por ID, detecta traslados y devuelve 40 escenas por página con etiquetas. `app/Core/SceneReviews.cs:18–43,73–88`, `app/SceneReviewWindow.cs:88` y `app/Mobile/SceneReviewPage.cs:64–71` ya comparan y permiten aprovechar el informe existente. Faltan el antes y después por bloque, el reparto afectado y la clasificación para cabina. Conservar compare y restore.
- **C3 · F2, X2.** `app/Core/ScriptModel.cs:26–36` contiene ID, personaje, modalidad, texto, acotación y cues. El CSV agrupa por personaje. No se localizó hoja por réplica ni estado de toma en las rutas examinadas. `backend/src/workflow.ts:16–23` y `backend/src/script-room.ts:48–58` ya autorizan reviews y difunden snapshot al aceptar cambios. Evitar esa difusión para marcas de cabina.
- **C4 · F7, X4.** `backend/src/mcp-reading.ts:1–53` ya implementa readScriptPage con presupuesto de 10 000 bytes y cursor ligado a revisión y rango. `backend/tests/mcp-reading.test.ts:5` prueba reconstrucción. `backend/src/mcp.ts:37,159–161,193–199,240–247,428` despacha comparación, búsqueda y lectura por escenas. Faltan el registro del lector por bytes y ambos informes. El §34 es anterior al §35. Frente al diseño, A+B ya ocupan Windows 1.11.0, Android 0.9.0 y MCP 1.17.0 preparado (`backend/src/mcp-structural-tools.ts:6`, `backend/tests/mcp.test.ts:66–68,84`, 55 herramientas). **C4 será 1.18.0**. La preparación no acredita publicación.

## Restricciones y reparto

- Mantener intacta la entrega B basada en servidor `2775661`. Iniciar los cambios futuros en una copia de desarrollo aislada de la entrega. Este plan no autoriza publicar, firmar, migrar producción ni tocar el paquete preparado. Solo cuentas, catálogos, guiones SchemaVersion 5 sintéticos y Drive simulado. `sources/` solo lectura.
- No cambiar formato CGS, IDs, historial, sincronización, disposición del editor ni fuente del manuscrito. Usar ventanas, páginas y menús existentes. Interfaz, errores visibles y exportaciones en español. Códigos de protocolo en snake_case.
- Mantener rutas, cuerpos, herramientas y respuestas de B. Solo acciones, rutas y tablas nuevas. **Cero columnas nuevas en tablas de sala existentes**. Los INSERT posicionales de `backend/src/scene-reviews.ts:214–225,232,251` fallarían al volver a 1.17. Mantener las tablas nuevas al retroceder. No incrementar protocolo mínimo.
- **Codex implementa y ejecuta las pruebas de cada tarea. Claude supervisa**, revisa contratos y resultados de cada grupo y reproduce la aceptación final. Ramón decide el alcance de cabina. Los números indican dependencias técnicas, sin implicar fechas ni cambios de rama.

| Tareas | Requisitos | Paralelo seguro |
|---|---|---|
| 1 → 2 · Ficha y CSV | Primero M4, después F5 | 7 y 9 trabajan en otros archivos y pueden empezar con 1 |
| 3 · Paridad | 2 | 7 y 9 si siguen en curso |
| 4 y 5 · Ruta y agregado | 3 y contrato de EpisodeUsage acordado | 4 y 5 en paralelo, servidor y Core |
| 6 · Bibliotecas | 4 + 5 | Con 9 o 10. En serie con 8 por el registro de Client.Tests |
| 7 → 8 · Impacto | 7 independiente. 8 requiere 7 + 2 | 8 puede ir con 3 o 5, que registran pruebas en Core y no en Client.Tests. Separar 4 y 8 por el escenario de integración |
| 9 → 10 · MCP | 9 independiente. 10 requiere 9 + 4 + 8 | 10 puede ir con 6. No espera cabina |
| 11 → 12 → 13 → 14 · C3 opcional | 11 requiere 8 y decisión de alcance. 12 requiere permisos acordados | Ejecutar aparte tras validar la base. Serializar cambios en reviews y pruebas compartidas |
| 15 · Aceptación | 6 + 8 + 10 | Primero sin C3. Si se incluye, repetir tras 14 |

Registrar las pruebas de Core en `app/Tests/Program.cs:5` mediante Check y las de cliente en `app/Client.Tests/Program.cs:150–154` junto a SceneReviewTests. Los registros se modifican en serie. Coordinar ejecuciones de la misma suite para distinguir el rojo de cada tarea y no compartir salidas de compilación simultáneas.

## Comandos de prueba

Desde la raíz en PowerShell. En cada tarea ejecutar el comando indicado al escribir la prueba y repetirlo tras implementar. El rojo esperado es la ausencia de la firma indicada o la aserción descrita. Un error de entorno no cuenta. Verde exige todas las aserciones y salida 0.

```powershell
# K
dotnet run --project app/Tests/CheatGuys.Script.Tests.csproj
# L
dotnet run --project app/Client.Tests/InfinityScript.Client.Tests.csproj
# W y A, respectivamente
dotnet build app/CheatGuys.Script.csproj -c Debug
dotnet build app/Mobile/InfinityScript.Mobile.csproj -c Release
# N
npm --prefix backend run check
npm --prefix backend test
# I
npm --prefix backend run test:integration
```

### 1 · C1 · Corregir la ficha de Android

- [ ] **Rojo K.** Modificar `app/Tests/Program.cs` y crear `app/Tests/ProductionTests.cs`. Cuatro diálogos hablados de dos palabras, uno de cada modalidad hablada en dos escenas, un pensamiento, un canto, un escrito, un blanco y una acción. Exigir (4,8,2,1,1,1) en el orden de CharacterStats después del nombre, ceros para personaje ausente y rótulo incidental conservado. En emulador la ficha actual suma también blancos y escritos.
- [ ] **Implementar** en `app/Core/ScriptModel.cs` la consulta `CharacterStats ScriptStatistics.ForCharacter(IReadOnlyList<CharacterStats> rows, Character character)` con fila cero si falta. En `app/Mobile/CharactersAndFiles.cs` calcular una vez con Doc y DisplayCast al refrescar, mostrar seis cifras y mantener aparte la navegación de CharacterDossier.Scenes.
- [ ] **Verde K, A.** Reabrir ficha tras cambiar hablado a escrito en ensayo. Ver tres hablados y dos mensajes, igual que WPF.

### 2 · C1 · Extraer CSV y compartirlo en Android

- [ ] **Rojo K** en `app/Tests/StatisticsCsvTests.cs` con registro en `app/Tests/Program.cs`. Comparar bytes contra el CSV WPF actual con comillas, coma, salto, ñ, emoji y prefijos = + - @ tabulador y retorno. Exigir BOM único, CRLF entre filas, nueve columnas, cifras de 1 y solo cabecera si vacío.
- [ ] **Crear** `app/Core/StatisticsCsv.cs` con `byte[] StatisticsCsv.Write(ScriptProject project,IEnumerable<Character> cast)` y `string Cell(string value)` y `byte[] WriteRows(string[] header,IEnumerable<string[]> rows)` común a los tres CSV. Mover la lógica de ScriptExport.Csv, conservar Publish en `app/ScriptExport.cs`. En `app/Mobile/WorkbenchPage.cs` y `app/Mobile/WritingToolbox.cs:25`, además de `app/Mobile/CharactersAndFiles.cs` añadir «Estadísticas CSV», Flush, clon, reparto capturado, archivo único de caché y ShareFileRequest. Mantener entrega Final intacta, ofrecer CSV de consulta desde la ficha, también en Final si permite lectura, sin registrar entrega.
- [ ] **Verde K, W, A.** En emulador compartir, cancelar y repetir. Comparar ambos archivos con `Get-FileHash -Path .\windows.csv,.\android.csv` desde la carpeta de ensayo. Mismo hash, ninguna escritura en Drive.

### 3 · C1 · Fijar la paridad por documento

- [ ] **Rojo K, N.** Crear un único archivo `tests/fixtures/script-statistics.json` con casos `{name,script,cast,expectedRows}` y resultados literales revisados, sin generarlos desde ninguna implementación. Leerlo en `app/Tests/ScriptStatisticsTests.cs` (registrar en Program.cs y enlazar como contenido de `app/Tests/CheatGuys.Script.Tests.csproj` con CopyToOutputDirectory, resolver desde AppContext.BaseDirectory) y en `backend/tests/script-statistics.test.ts` (new URL relativa a import.meta.url). Comparar listas completas en orden, incluidos ID, nombre y las seis cifras. K debe detectar cualquier diferencia de orden frente al contrato ordinal de abajo y N falla al importar el módulo pendiente. Usar en ambos lectores la misma proyección de campos (Id → characterId), sin ordenar en la prueba.
- [ ] **Vectores.** Cubrir Spoken, VoiceOver, OffScreen, Phone, AudibleThought, Singing y Written, escena repetida, acción, blanco, NBSP, U+0085 y U+FEFF. Incluir `l'amor d’Artagnan año-luz 東京 مرحبا 🎙️` (cinco palabras), guion doble, ñ descompuesta, dígitos no ASCII, letra suplementaria U+10400 y emoji entre palabras. Probar `Ana` y `ana` como ID distintos, personaje sin catálogo, incidental con rótulo, nulo y vacío. Forzar empates de Spoken con nombres acentuados, mayúsculas y nombres idénticos en orden de aparición inverso al ID.
- [ ] **Implementar** `calculateStatistics(doc:Script,cast:readonly {Id:string,Name:string}[]):CharacterStats[]` en `backend/src/script-statistics.ts` siguiendo `app/Core/ScriptModel.cs:150–162`. Usar Map por ID exacto, sin plegar mayúsculas, respetar la clave vacía y el nombre incidental. Replicar el filtro de blancos de .NET, que difiere de trim. Contrastar `/[\p{L}\p{N}]+(?:['’\-][\p{L}\p{N}]+)*/gu` con Regex de Core. Verificar categorías por unidad UTF-16 frente a punto de código y, si difieren, adaptar únicamente el puerto a los resultados de Core. No normalizar texto.
- [ ] **Verde K, N.** El ThenBy actual depende de la cultura. Fijar una comparación explícita compartida para el informe y el CSV con Spoken descendente, nombre ordinal UTF-16 ascendente y empate estable por aparición. Aplicarla en `app/Core/ScriptModel.cs` y `backend/src/script-statistics.ts`, sin usar localeCompare por defecto. Si cambia el orden de empates respecto a Windows, documentarlo y limitar la diferencia de la prueba 2 a esa ordenación. Ejecutar K y N con culturas distintas. Como control negativo cambiar temporalmente solo Phone o el desempate en cada lado por separado. Debe fallar su suite contra el mismo JSON y volver a verde al restaurar la regla. No actualizar el JSON automáticamente.

### 4 · C1 · Servir resúmenes sin estado

- [ ] **Rojo N, I** en `backend/tests/season-usage.test.ts` y `backend/tests/run-workerd-mcp.mjs`. Cuatro documentos ordenados, segundo sin Word, tercero con cambios en sala. Esperar en la primera página los resúmenes del primero y tercero, skipped del segundo y next igual a `{documentOffset:3,matchOffset:0}`. Segunda página con el cuarto y next nulo. Repetir con tres omitidos iniciales, un documento sin diálogo y acceso revocado antes de continuar.
- [ ] **Implementar** en `backend/src/editorial-search.ts:29–107` la extracción del recorrido autorizado de seasonScan, conservando eligible, orden, máximo de tres documentos examinados, límites, getDocument, applyScript y motivos de omisión. Mantener intactos el corte por coincidencias y la reanudación interna de búsqueda. Crear `backend/src/season-usage.ts` con `usagePage(env:Env,user:User,token:string,project:string,args:UsageArgs,http:typeof fetch):Promise<UsagePage>`. En `backend/src/index.ts:74–75` añadir POST `/v1/projects/{p}/season/usage` con `{season,cursor?}`, temporada positiva y cursor de búsqueda con documentOffset entero no negativo y matchOffset cero. Revalidar permiso por petición.
- [ ] **Contrato de 4 y 5.** Respuesta `{totalDocuments,episodes,skipped,next}`. Cada EpisodeUsage contiene `{documentOffset,documentId,season,episode,fingerprint,rows,sceneSpeakers}`. rows usa 3 con el catálogo resuelto del documento y characterId exacto. sceneSpeakers contiene por escena su ID y los ID distintos con diálogo no vacío de cualquier modalidad. Sin textos, parejas ni totales de temporada. Identificar en las filas los ID de ámbito solo local para evitar confundirlos con el reparto compartido. Conservar `skipped:[{documentId,reason}]`. Reconstruir huecos por los offsets de las filas válidas y el tramo examinado. Cada página se calcula de nuevo, sin sesión, caché persistente, tabla ni migración. Usar las mismas huellas que read_script.
- [ ] **Verde N, I.** Repetir petición sobre datos iguales devuelve lo mismo. Un 403 aborta. Cada resumen coincide con el vector de 3. Probar un episodio grande y comprobar que el transporte no trunca filas silenciosamente. search_season y character_continuity mantienen sus páginas y resultados.

### 5 · C1 · Agregar exclusivamente en Core

- [ ] **Rojo K** en `app/Tests/SeasonUsageTests.cs`. A y B comparten dos escenas en E1 con varias réplicas, A aparece solo por escrito en E2, E3 está omitido y E4–E5 solo contienen B. Exigir dos escenas compartidas para A/B bajo una sola clave, dos episodios con presencia para A, uno con voz hablada y ausencia confirmada solo en E4–E5. Repetir un ID de escena entre documentos no fusiona escenas.
- [ ] **Crear** `app/Core/SeasonUsage.cs` con los DTO de 4, reutilizando SeasonCursor, SkippedDocument y CharacterStats con mapeo explícito de characterId a Id. Implementar `UsageReport SeasonUsage.Aggregate(IReadOnlyList<UsagePage> pages,int minGap=2)`. Ordenar por posición de documento, contar episodios distintos, sumar las seis cifras por ID exacto y deduplicar escenas por documento. Formar cada pareja una vez por escena, sin mezclar homónimos ni agrupar personajes sin ID. Restringir incidentales locales al documento. La presencia incluye escritos, la voz hablada sigue Spoken. Una omisión interrumpe la racha de ausencias. Mostrar umbral configurable de dos episodios por defecto.
- [ ] **Verde K.** Registrar en `app/Tests/Program.cs`. Probar hueco justo en el límite de página, pareja A/B repetida en distinto orden, temporada vacía, misma página recibida dos veces y documento repetido con huella distinta. Ignorar repetición idéntica, pedir reinicio ante posiciones contradictorias, total cambiante o huellas incompatibles. Informar que cada fuente refleja el momento en que se leyó.

### 6 · C1 · Mostrar el informe en ambas bibliotecas

- [ ] **Rojo L** en `app/Client.Tests/UsageTests.cs` y registro en Program.cs. Simular dos páginas, omisión, cancelación y cambio de producción. Esperar totales una vez, motivo visible, descarte de respuesta tardía y sin bucle si se repite cursor.
- [ ] **Crear** `app/Core/UsagePages.cs` con `Task<UsageReport> ReadAll(Func<SeasonCursor?,CancellationToken,Task<UsagePage>> fetch,CancellationToken ct)`. Añadir `Task<UsagePage> Usage(Guid project,int season,SeasonCursor? cursor,CancellationToken ct)` en `app/WorkflowAccount.cs` y `app/Client/WorkflowClient.cs` sobre Request y JsonRequest. En `app/SeasonSearchWindow.cs:11–29` y `app/Mobile/SeasonSearchPage.cs:8–33` seguir next hasta null aunque episodes esté vacío, llamar una vez a SeasonUsage.Aggregate y reutilizar el selector para añadir «Estadísticas de temporada», reparto, episodios, cifras, ausencias, parejas, fuentes y «Informe parcial» con motivos.
- [ ] **Verde L, W, A.** Con 1.17 mostrar «Estadísticas de temporada no disponibles» y mantener búsqueda. Contrastar 5 en ambas pantallas, con cancelación entre páginas.


### 7 · C2 · Calcular impacto y clave en la sala

- [ ] **Rojo N** en `backend/tests/production-impact.test.ts`. Dos hitos con una escena nueva, una eliminada, traslado sin edición, cambio de A a B y cambio de acotación. Exigir IDs estables, traslado único, A y B afectados, baja sin nueva toma y texto anterior y posterior exactos. Igualdad de hitos produce cero cambios. Cambiar solo la posición conserva la clave, cambiar indicación o modalidad la altera.
- [ ] **Implementar** en `backend/src/production-impact.ts` las funciones `performanceKey(block:Record<string,unknown>):Promise<string>` y `productionImpact(before:Elements,after:Elements,scenes:AffectedScene[],evidence?:TakeEvidence[]):Promise<ImpactReport>`. En `backend/src/scene-reviews.ts:76–109` reutilizar index y compareScenes, pasando sus resultados sin crear dependencias circulares. Comparar los bloques activos por ID global, también en escenas retiradas. Distinguir alta, baja, traslado, modificación y cambios hacia o desde Dialogue. Calcular SHA-256 sobre una tupla JSON UTF-8 de Kind, CharacterId, SpeakerCue, Mode, Text, Parenthetical y Cue, con valores ausentes tratados de forma estable. Excluir posición, número y revisión.
- [ ] **Verde N.** Incluir hechos, personajes afectados, fuente y sugerencia en campos distintos. Si cambia una voz y no hay evidencia devolver «Regrabación sin confirmar». Un traslado intacto no pide regrabar. Alta o intérprete nuevo requiere grabación y pasar a escrito retira la voz. Verificar que funciona sin importar módulos de C3 ni consultar tablas de cabina.

### 8 · C2 · Exponer el informe y exportar en ambas aplicaciones

- [ ] **Rojo N, I, L.** Extender `backend/tests/run-workerd-mcp.mjs:116,233` y `app/Client.Tests/SceneReviewTests.cs`. Exigir 41 escenas, bloque grande sin truncar, hito ajeno o inexistente 404, revocación 403 y misma huella e historial antes y después. La prueba de cliente recibe filas ya clasificadas y verifica ambos lados del filtro de actor y CSV con comillas, saltos y fórmulas.
- [ ] **Servidor.** En `backend/src/scene-reviews.ts:146–163` añadir `impactPage(sql:SqlStorage,from:string,to:string,cursor?:string):Promise<ImpactPage>` como acción impact antes de leer la base viva. Usar load para ambos hitos y 7 sobre el conjunto completo. Devolver `{from,to,sources,changes,characters,next}` con IDs y huellas, fragmentos ordenados si una fila excede el presupuesto y cursor ligado a la pareja de hitos. Mantener compare y restore. Sin C3 omitir evidence.
- [ ] **Clientes.** Añadir `Task<ImpactReport> Impact(NamedRevision from,NamedRevision to)` en `app/Core/SceneReviews.cs` usando send hasta agotar next. Crear `app/Core/ProductionCsv.cs` con `byte[] Impact(ImpactReport report,string? characterId=null)` usando el escritor de 2. Exportar ambos hitos, huellas, escena, bloque, personajes, cambio, evidencia y sugerencia recibidos. En `app/SceneReviewWindow.cs` y `app/Mobile/SceneReviewPage.cs` ofrecer «Impacto de producción» y exportación completa o por actor. Ninguna app recalcula el impacto ni la clave.
- [ ] **Verde N, I, L, W, A.** Comparar ambos CSV, invertir los hitos y comprobar «sin confirmar» sin C3. En 1.17 mantener comparación y restauración disponibles. Distinguir falta de función de acceso denegado.

### 9 · C4 · Conectar F7 sin romper read_script

- [ ] **Rojo N** en `backend/tests/mcp.test.ts` y `backend/tests/mcp-reading.test.ts`. Invocar por tools/call `read_script_page` con encabezado enorme, escena vacía, comillas, saltos y emojis. Falta la herramienta. Exigir reconstrucción exacta de key, base y contenido, avance hasta nextCursor nulo, sin dividir pares sustitutos. Medir bytes de la página serializada con el escape del transporte.
- [ ] **Modificar** `backend/src/mcp.ts` para registrar `read_script_page({projectId,documentId,startScene?,sceneCount?,cursor?})` con los mismos límites de rango que read_script y esquema cerrado. Tras getDocument usar `readScriptPage(state.values,start,start+count,await fingerprintElements(state.values),args.cursor)`. Actualizar comentario de `backend/src/mcp-reading.ts`. No cambiar read_script, nextScene ni su respuesta. Ajustar provisionalmente ambas cuentas de catálogo a 56 en la rama de desarrollo.
- [ ] **Verde N.** Rango distinto o cursor malformado 400, huella cambiada 409 document_changed_read_again. Probar con scripts:read y sin permiso de proyecto. No aceptar campos de escritura.


### 10 · C4 · Informes de solo lectura y MCP 1.18.0

- [ ] **Rojo N, I.** En `backend/tests/mcp.test.ts:66–68,84`, `backend/tests/studio-status.test.ts:6` y `backend/tests/run-workerd-mcp.mjs` exigir 1.18.0 en initialize y studio_status, 58 nombres únicos (55 de B + lector de 9 + dos informes), iguales con o sin C3. Comprobar scopes, hints, 401 sin token, 403 sin acceso, paridad de cada página con HTTP y descripción de la continuación.
- [ ] **Implementar** en `backend/src/mcp.ts:26–37,159–161,193–199` y cambiar `backend/src/mcp-structural-tools.ts:6` a 1.18.0. Registrar `character_usage_report({projectId,season,cursor?})` antes de exigir documentId. Delegar en usagePage de 4, con las cifras por episodio de esa página, fuentes, skipped y next. Descripción obligatoria «Sigue next como cursor hasta que sea nulo, incluso si la página está vacía. Suma las cifras por characterId respetando mayúsculas y minúsculas. Mantén separados los ID locales de cada documento. Informa de todos los documentos de skipped y sus motivos. Si hay omisiones, los totales son parciales». No calcular rachas, parejas ni totales de temporada en el Worker.
- [ ] **Registrar** `production_change_report({projectId,documentId,from,to,cursor?})` mediante reviewTool y acción impact de 8. Ampliar explícitamente readOnlyHint de `mcp.ts:32` para impact. Ambas herramientas con esquema cerrado y validación de argumentos en tools/call. Las tres nuevas exigen scripts:read y readOnlyHint true. Separar hechos de inferencias con fuentes por ID y huella. No exponer identidad de cabina ni acciones para marcar tomas.
- [ ] **Verde N, I.** Seguir dos páginas, una íntegramente omitida. Verificar que la suma de ensayo de las cifras recibidas coincide con 5 para la misma muestra y que la respuesta conserva los motivos de omisión. Comparar el impacto con 8 sin C3, incluida regrabación sin confirmar. Probar cursor inválido y revocación entre páginas. Contenido, historial, etapa y llamadas de publicación intactos.

## C3 · Grupo opcional de cabina

La aceptación de la base puede pasar directamente de 10 a 15. Las tareas siguientes solo se incorporan si Ramón confirma el alcance. No obligan a actualizar clientes antiguos ni a añadir herramientas MCP.

### 11 · C3 · Construir la hoja en la sala

- [ ] **Rojo N, I** en `backend/tests/dubbing-sheet.test.ts` y `backend/tests/run-workerd-mcp.mjs`. B, acción, A, mensaje y C en una escena, A solo en otra. Exigir B y C como contexto de A y extremos vacíos sin cruzar escena. Separar pensamiento, canto y mensaje sin toma. Probar homónimos, actor sin líneas y dos hitos con el mismo bloque modificado.
- [ ] **Implementar** `dubbingSheet(values:Elements,characterId:string):Promise<DubbingLine[]>` en `backend/src/dubbing-sheet.ts` y acción `sheet{milestoneId,characterId,cursor?}` en `backend/src/scene-reviews.ts`. Cargar el hito autorizado, recorrer réplicas de voz no vacías antes de filtrar actor, usar performanceKey de 7 y paginar con el mecanismo de 8. Incluir hito, huella, escena, bloque, modalidad, personaje, indicaciones, texto literal, contexto, posibilidad de marcar y estado inicial pendiente. Escritos aparte como referencia. Excluir notas internas.
- [ ] **Verde N, I.** Comprobar orden, continuidad del contexto entre páginas y aislamiento por hito, sin cambiar sala ni guion.

### 12 · C3 · Persistir marcas con concurrencia y autoría

- [ ] **Rojo N, I** en `backend/tests/recording.test.ts` y `backend/tests/run-workerd-mcp.mjs`. Dos editores parten de versión 0. Solo uno registra la toma. Mismo requestId y cuerpo devuelve duplicate, otro cuerpo 409, versión vieja 409, lector 403. Verificar persistencia al reabrir y aislamiento por sala e hito.
- [ ] **Crear** `backend/src/recording.ts` con `readTakes(sql:SqlStorage,milestoneId:string):TakeEvidence[]` y `setTake(sql:SqlStorage,actor:Actor,input:TakeCommand):TakeResult`. Crear con IF NOT EXISTS únicamente tablas laterales de sala `recording_takes(milestone_id,block_id,performance_key,state,version,author_sub,author_name,at)` con PK compuesta hito/bloque y `recording_events(request_id,actor_sub,digest,result,at)` con PK request_id. INSERT con columnas explícitas. Evento con transición y autor, sin copiar guion.
- [ ] **Integrar** en `backend/src/scene-reviews.ts` y `backend/src/script-room.ts` acciones de reviews `sheet{milestoneId,characterId,cursor?}` y `set_take{milestoneId,blockId,state,expectedVersion,expectedFingerprint,expectedWorkflowVersion,requestId}`. En `backend/src/production-impact.ts` usar evidencia por hito, bloque y clave de 7. Sugerir «Revisar regrabación» si cambió la interpretación grabada y falta una toma vigente en destino. Invalidar cursores de hoja e impacto si cambia la versión de las marcas. Validar miembro, lectura, rol de edición y política de etapa vigente para escritura. Distinguir huella de base viva del tablero y hito inmutable elegido. Releer bloque del hito, rechazar escrito o ajeno. Comprobar repetición autorizada antes de conflictos de versión, validar y escribir atómicamente sin esperas entre comprobación final y escritura. Responder `{takeStatus,version,state}` sin activar el snapshot de cambios del guion.
- [ ] **Verde N, I.** Estados pending, recorded, retake con pendiente inicial virtual. Verificar la misma evidencia en 8, 10 y 11, sin exponer autor en MCP. Grabar A, editar en B, comprobar aviso, grabar B y comprobar que desaparece sin alterar A. No heredar marcas por coincidencia de ID. Rechazar etapa obsoleta y revocación, sin modificar workflow, history, fingerprint ni Drive.

### 13 · C3 · Contrato de cabina compartido

- [ ] **Rojo L** en `app/Client.Tests/SceneReviewTests.cs`. Simular hoja paginada, respuesta perdida, reintento idéntico, conflicto y cambio de cuenta. Comprobar CSV de hoja con comillas, saltos, fórmula y contexto literal. Exigir mismo UUID solo al repetir el mismo comando, ninguna confirmación local prematura y recarga explícita en conflicto.
- [ ] **Modificar** `app/Core/SceneReviews.cs` con `Task<DubbingLine[]> Sheet(NamedRevision revision,string characterId)` y `Task<TakeResult> SetTake(ReviewBoard board,NamedRevision revision,DubbingLine line,TakeState state,Guid requestId)`. Añadir `byte[] Sheet(IEnumerable<DubbingLine> lines)` en `app/Core/ProductionCsv.cs` sobre el escritor de 2, respetando orden, modalidad, contexto y marcas recibidos. Usar el delegado existente de ambas pilas, comprobar hito y versión, cancelar al cambiar identidad y no encolar marcas en la cola de publicación.
- [ ] **Verde L.** Ante 1.17 conservar comparación y mostrar indisponibilidad. Ante 409 releer sin sobrescribir.

### 14 · C3 · Modo grabación en las dos aplicaciones

- [ ] **Rojo W, A y recorrido local.** En `app/VisualRefreshVerification.cs:15–59` ampliar la prueba aislada para abrir «Hoja de doblaje», seleccionar hito y actor, comprobar contexto, estados y botones de solo lectura. En emulador repetir el recorrido. Al inicio falta el acceso.
- [ ] **Modificar** `app/SceneReviewWindow.cs` y `app/Mobile/SceneReviewPage.cs` con `Task ShowRecording(NamedRevision revision,string characterId)`. Abrir vista secundaria, exportar hoja, filtrar modalidad y estado, avanzar por pendientes y mostrar «Pendiente», «Grabada», «Por repetir» y avisos de 12. Desactivar durante envío y al perder permiso. Sin captura de audio ni cambios en tipografía.
- [ ] **Verde W, A y verificador ui-refresh de 15.** Grabar desde Windows, refrescar Android, marcar repetición, volver a abrir Windows y comparar hoja. Cambiar de hito durante una respuesta lenta no contamina el nuevo listado.

## Cierre de la entrega

### 15 · Aceptación conjunta y retroceso

- [ ] **Rojo primero.** Preparar en `backend/tests/run-workerd-mcp.mjs` un escenario repetible con modos `C-before`, `B` y `C-after`, y en `backend/tests/run-local-integrations.mjs` permitir arrancar cada versión local sobre el mismo directorio de persistencia aislado sin reinicializarlo. Antes de C faltan informes. Como control negativo usar una copia de ensayo con una columna extra en milestones y comprobar que el INSERT de B falla. Descartar solo esa copia de prueba.
- [ ] **Implementar** en el runner indicado la secuencia `runRollbackScenario(before,legacy,after)` con comprobación de que las tres fases usan el mismo almacenamiento.
- [ ] **Verde I.** Ejecutar el escenario con el runner de C y dos compilaciones locales, C → Worker 1.17 de B → C. En la primera crear hito, nota y, si procede, toma. En B nombrar otro hito, comentar y restaurar para ejercer también milestone_parts, review_events e history. En C comprobar ambas escrituras, IDs, autoría y toma intacta. Mantener las tablas laterales si están presentes. La fase no requiere migración D1. Probar Windows 1.11 y Android 0.9 frente a C, y apps C frente a B con funciones nuevas inhabilitadas y guardado normal. No usar el publicador.
- [ ] **Repetir K, L, N, I, A** y estos comandos de WPF desde la raíz en entorno de ensayo, sin credenciales reales. Comprobar también los informes auxiliares de cada verificador.

```powershell
foreach ($config in 'Debug','Release') {
    dotnet build app/CheatGuys.Script.csproj -c $config
    if ($LASTEXITCODE) { throw "Compilación $config" }
    $exe = (Resolve-Path "app/bin/$config/net10.0-windows/CheatGuys.Script.exe").Path
    foreach ($name in 'api-sync','sync-review','session-recovery','document-tabs','workflow','ui-refresh') {
        $dir = Join-Path $env:TEMP ("Infinity-C-" + $name + "-" + [guid]::NewGuid())
        New-Item -ItemType Directory -Path $dir | Out-Null
        $process = Start-Process -FilePath $exe -ArgumentList "--verify-$name `"$dir`"" -Wait -PassThru -WindowStyle Hidden
        $logs = @(Get-ChildItem $dir -Recurse -Filter '*checks.txt')
        if ($process.ExitCode -or !$logs.Count -or ($logs | Where-Object Length -eq 0) -or
            ($logs | Select-String -Pattern 'FAILED')) { throw "$config $name $dir" }
    }
}
```

- [ ] **Aceptación del §6.** Exigir compilaciones limpias, PASS y evidencia por plataforma. Usar la misma pareja de hitos y temporada sintética para contrastar cifras por episodio, omisiones y sugerencias contra MCP. Comparar CSV y agregados de temporada entre las dos apps. Probar actualización desde 1.10.0 y 0.8.0 pasando por B, apertura de SchemaVersion 5 y borrador conservado. Interrumpir cada fase de publicación simulada y reanudar sin duplicados ni cambio de autor. Corte de red reintenta, conflicto espera acción visible. Restauración con base vieja falla, con base válida conserva IDs y crea respaldo. Repetir en Windows y Android físico con cambio de etapa y revocación a mitad de la edición. Registrar emulador, dispositivo y pendientes por separado. Claude revisa resultados y diferencias de disposición y fuente antes de dar por cerrada la fase.

## Focos de revisión

1. **Divergencia entre Core y TypeScript.** En 3 comparar fila por fila el JSON único, incluidos blancos Unicode, grafías, mayúsculas de ID y empates. Alterar una regla en un solo lado debe dejar una suite roja.
2. **Pérdida de episodios o ausencias inventadas.** En 4–6 y 10 empezar por tres omitidos, continuar hasta next nulo, repetir página y cruzar una omisión entre dos ausencias. Exigir sumas sin duplicados, aviso parcial y racha interrumpida.
3. **Regrabación incorrecta o dependencia accidental de C3.** En 7, 8 y 10 trasladar, reasignar y retirar una réplica sin tablas de cabina. Conservar ambos personajes y dejar la regrabación sin confirmar. En 12 repetir con evidencia y verificar que la toma nueva resuelve el aviso.
4. **Lectura incompleta o no autorizada.** En 9–10 reconstruir el bloque Unicode al límite de bytes, verificar 55 + 1 + 2 herramientas y revocar el acceso entre páginas. Rechazar la continuación sin devolver datos.
5. **Incompatibilidad de salas o marcas perdidas.** En 15 comprobar escrituras de 1.17 sobre el mismo almacenamiento. Con C3 añadir la carrera y el reintento de 12–13. Una sola transición aceptada y ningún INSERT roto.

## Decisiones de Ramón

- **C3 queda aplazada** (18/12/2026). Esta fase entrega las tareas 1–10 y 15. Las tareas 11–14 no se implementan ahora. Quién puede marcar tomas y en qué etapas se decidirá al retomarla.

El alcance de 1.11 y la numeración MCP ya están resueltos para este plan. La numeración de las próximas apps y el gasto de Authenticode pertenecen a la preparación de otra entrega. No bloquean la implementación.
