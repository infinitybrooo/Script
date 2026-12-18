# Traspaso de sesión · Infinity Script

18 de diciembre de 2026, tras publicar la 1.12. Para continuar en una sesión nueva sin el historial anterior.

## 01 · El objetivo

Actualizar Infinity Script en tres fases acordadas con Ramón:

- **A, fiabilidad, y B, revisión y coordinación:** publicadas como entrega 1.11.
- **C, producción:** publicada como entrega 1.12. Incluye estadísticas por personaje y por temporada, informe de cambios entre revisiones y tres consultas nuevas para ChatGPT y Claude.
- **C3, hoja de doblaje y modo grabación:** aplazada por Ramón («Déjala para después»). No hay plan nuevo.

Forma de trabajo pedida por Ramón: Codex implementa y Claude supervisa, es decir, encarga, lee el diff y repite las pruebas.

**Autorización vigente:** commits locales. Las uniones a `main`, los push y las publicaciones de la 1.11 y la 1.12 se hicieron por orden expresa y ya están hechos. Cualquier unión, push, despliegue o publicación nuevos necesitan una orden expresa nueva.

## 02 · Dónde está todo

| Qué | Dónde |
|---|---|
| Repositorio | `D:\InfinityScript`, remoto `infinitybrooo/Script` (privado) |
| Rama de trabajo | `main` en `9f058da`, igual que `origin/main` |
| Fases A, B y C | Unidas a `main`; `feature/b-revision` y `feature/c-produccion` quedan contenidas en ella |
| Ramas locales sin subir | `feature/a-cola-drive`, `feature/a-worker-cpu` y `feature/b-servidor` (las dos últimas con worktree en `D:\InfinityScript-a-worker` y `D:\InfinityScript-b-servidor`); revisar si siguen siendo útiles |
| Plan de la fase C | `design/plans/2026-12-18-fase-c-produccion.md` |
| Historial de entregas | `CONTINUIDAD_INFINITY_SCRIPT.md`: §36 (publicación 1.11), §38 (cierre de C), §39 (1.12 preparada) y §40 (1.12 publicada) |
| Entregas y sus scripts | `artifacts/release-1.11.0/` y `artifacts/release-1.12.0/` |
| Ensayo en emulador | `artifacts/qa-emulador/` |
| Instrucciones | `AGENTS.md` y `~/.claude/migracion-codex/InfinityScript.md` |

**Riesgo restante:** `artifacts/` no se guarda en Git. Los paquetes, los scripts de publicación y los recibos solo existen en este equipo.

En producción:

- Windows 1.12.0, publicación `26ee8734-02a4-4be2-be8c-32408c9cd998`.
- Android 0.10.0 (39), publicación `a1b7b1b7-25d5-480b-b0de-ce4b53aeb1e9`.
- Worker MCP 1.18.0, versión `2986a510-b3a9-4bfb-ac76-f17107718f55` y 58 herramientas.

Para volver atrás con el servidor: el Worker `8d279437` (MCP 1.17.0). Es compatible con los datos de la fase C, pero las pantallas nuevas de las aplicaciones 1.12 fallarían con 404 y 400 en `season/usage` e `impact`.

## 03 · Archivos que tocó la fase C

La fase C cambió 52 archivos desde `26f35bf`. Los principales:

- **Cálculo compartido:** `app/Core/ScriptModel.cs`, `SeasonUsage.cs`, `UsagePages.cs`, `ProductionCsv.cs`, `StatisticsCsv.cs`, `SceneReviews.cs`.
- **Windows:** `app/SceneReviewWindow.cs`, `app/SeasonSearchWindow.cs`, `app/WorkflowAccount.cs`, `app/StudioAccount.cs`.
- **Android:** `app/Mobile/SceneReviewPage.cs`, `SeasonSearchPage.cs`, `CharactersAndFiles.cs`, `WorkbenchPage.cs`, `app/Client/WorkflowClient.cs`.
- **Servidor:** `backend/src/season-usage.ts`, `production-impact.ts`, `scene-reviews.ts`, `script-statistics.ts`, `mcp-reading.ts`, `mcp.ts`.
- **Casos comunes a C# y TypeScript:** `tests/fixtures/script-statistics.json`. Si cambia el cálculo en un lado, debe cambiar en el otro.

Versiones actuales: `app/CheatGuys.Script.csproj` 1.12.0, `installer.iss` 1.12.0 y `app/Mobile/InfinityScript.Mobile.csproj` 0.10.0 (código 39). El MCP está en 1.18.0. La próxima entrega debe subir las tres por encima de estas.

## 04 · Qué cambió en la 1.12

- Las mismas cifras por personaje en Windows, Android y servidor, con CSV en ambas aplicaciones.
- Estadísticas de temporada con ausencias, parejas, guiones omitidos y diálogos sin personaje.
- Impacto entre dos hitos, con filtro por personaje y CSV.
- MCP 1.18.0 con 58 herramientas. Nuevas: `read_script_page`, `character_usage_report` y `production_change_report`, que admite `summary:true`.
- Sin migraciones, tablas ni columnas nuevas.

Comprobado antes de publicar:

| Prueba | Resultado |
|---|---|
| Núcleo / cliente | 231 / 214 correctas |
| Servidor / integración | 191 / 102 correctas |
| Vuelta al Worker 1.17 y regreso | Correcta, conserva los datos |
| Verificadores de Windows | Los seis pasan: `api-sync` 13, `sync-review` 8, `session-recovery` 22, `document-tabs` 23, `workflow` 12, `ui-refresh` 25 |
| Emulador Android 16 | Actualización 0.9.0 → 0.10.0 con los datos conservados y arranque sin fallos |

Comprobado después de publicar: las descargas por la ruta del actualizador coinciden en tamaño y SHA-256 con los paquetes, y el catálogo del Worker en producción coincide con el preparado.

Sin probar: una actualización real de Windows 1.11 a 1.12 y de Android 0.9 a 0.10 desde la propia aplicación, un teléfono físico, una temporada larga real, las pantallas nuevas de Windows usadas a mano y las aplicaciones nuevas conectadas directamente a un Worker 1.17. El ensayo del emulador no inició sesión con ninguna cuenta.

## 05 · Qué falló y por qué

### No repetir

- **FALLIDO · Primer plan de Codex para la fase C.** Llevaba .NET a WebAssembly dentro del Worker y añadía una tabla a D1. Complejidad innecesaria; se sustituyó por un cálculo pequeño en TypeScript con casos compartidos.
- **FALLIDO · Añadir columnas a `scene_notes`.** Rompía la vuelta al Worker 1.16, que inserta por posición. Las cuentas están en `scene_note_owners` con la vista `owned_notes`.
- **FALLIDO · Informe de impacto en páginas de 10 KB para las aplicaciones.** Cada página recalculaba todo: 100 peticiones con 1.000 diálogos. Ahora son 2, con un presupuesto de 500.000 bytes.
- **FALLIDO · Pedir por MCP el informe completo de un capítulo muy cambiado.** Ocupa 84 páginas y el límite es de 30 llamadas por minuto. Hay que pedir `summary:true` y después filtrar por `characterId`.

### Tropiezos de publicación

- **La 1.11 se detuvo tras desplegar el Worker** porque la propagación tardó más que la espera. En la 1.12 `publicar.ps1` espera hasta cinco minutos con reintentos cada 10 segundos, y no hizo falta: el catálogo coincidió a la primera.
- **El primer intento de la 1.11 no publicó nada** porque la sesión de administrador había caducado. El paso 0 de `publicar.ps1` de la 1.12 la comprueba antes de cambiar nada.
- **`publicar-reanudar.ps1` solo sirve si aún no se ha publicado ningún canal:** su paso 0 exige que producción siga en la versión anterior.

### Tropiezos del entorno

- **Codex falló al cambiar de cuenta** porque su proceso compartido conservaba las credenciales antiguas. Hay que reiniciar ese proceso después de cada cambio. No cambiar de cuenta mientras trabaja. La cuenta confirmada por Ramón es `kesadara23@outlook.com`.
- **Límites del sandbox de Codex:**
  - No abre puertos locales: un test del servidor falla con `fetch failed` y hay que repetirlo fuera.
  - No usa `adb`.
  - No descifra DPAPI, así que no puede firmar el APK: `Build-AndroidPrivate.ps1` lo ejecuta Claude.
  - No restaura NuGet sin caché.
  - La integración, la vuelta al Worker y el emulador los ejecuta Claude.
- **`/codex:setup` con `loggedIn:false` y `ENOENT` en el pipe** solo indica que el proceso compartido aún no ha arrancado; el primer encargo lo levanta.
- **Los verificadores de Windows se quedan colgados** si falta `DOTNET_ROOT=D:\InfinityScript\.tools\dotnet`. No es un fallo de la aplicación.
- **`api-sync` escribe `sync-checks.txt`**, no `checks.txt`. Los demás verificadores escriben `checks.txt`.
- **El emulador mostró «No se completó la operación»** por usar el testigo `a` con la cuenta `work-editor`. El correcto es `d`.

## 06 · Próximo paso

Sin tarea abierta. Le corresponde a Ramón:

- Actualizar Windows y Android desde la propia aplicación a la 1.12.
- Refrescar el conector de Infinity Script en ChatGPT y Claude para que vean las tres herramientas nuevas.
- Decidir si se retiran o se suben las ramas locales `feature/a-cola-drive`, `feature/a-worker-cpu` y `feature/b-servidor`.
- Decidir si se retoma C3 (hoja de doblaje y modo grabación).

Para una entrega nueva, seguir el patrón de `artifacts/release-1.12.0/`: subir las versiones, repetir todas las pruebas, generar paquetes con la firma existente (nunca regenerar la clave de Android ni incluir claves en los paquetes), preparar `publicar.ps1` y detenerse a pedir la orden de publicar. Usar la skill `infinity-release`.

### Comandos

Desde `D:\InfinityScript`, en PowerShell:

```powershell
.\.tools\dotnet\dotnet.exe run --project app/Tests
.\.tools\dotnet\dotnet.exe run --project app/Client.Tests
npm --prefix backend run check
npm --prefix backend test
npm --prefix backend run test:integration
npm --prefix backend run test:rollback
```

Verificadores de Windows: con `DOTNET_ROOT` definido, `CheatGuys.Script.exe --verify-<nombre> <carpeta nueva>` para `api-sync`, `sync-review`, `session-recovery`, `document-tabs`, `workflow` y `ui-refresh`. Leer cada `checks.txt` (o `sync-checks.txt` en `api-sync`) además del código de salida.

Ensayo en emulador (AVD `InfinityScriptAPI36`, puerto 5554):

1. Crear una copia desechable con `git worktree add --detach D:/InfinityScript-qa HEAD` y aplicar `python artifacts/qa-emulador/preparar.py D:/InfinityScript-qa`.
2. Compilar en ella Android Debug con `-p:InfinityMaintenanceQa=true -p:RuntimeIdentifier=android-x64 -p:EmbedAssembliesIntoApk=true` e instalar la APK `.qa`.
3. Arrancar `node artifacts/qa-emulador/serve.mjs`, esperar `READY` y ejecutar `adb reverse tcp:8799 tcp:8799`.
4. Abrir con `python artifacts/qa-emulador/ui.py launch d work-editor editor show`.
5. Al terminar, cerrar el emulador y el servidor y retirar la copia.

Prueba de actualización de Android: instalar el APK anterior, escribir un fichero marcado en `/data/data/studio.infinitybrothers.script/files` con `adb root`, actualizar con `adb install -r` y comprobar que la marca y `firstInstallTime` se conservan.
