# Traspaso de sesión · Infinity Script

18 de diciembre de 2026. Para continuar en una sesión nueva sin el historial anterior.

## 01 · El objetivo

Actualizar Infinity Script en tres fases acordadas con Ramón:

- **A, fiabilidad, y B, revisión y coordinación:** publicadas hoy como entrega 1.11.
- **C, producción:** programada y comprobada, sin publicar. Incluye estadísticas por personaje y por temporada, informe de cambios entre revisiones y tres consultas nuevas para ChatGPT y Claude.
- **C3, hoja de doblaje y modo grabación:** aplazada por Ramón («Déjala para después»).

Forma de trabajo pedida por Ramón: Codex implementa y Claude supervisa, es decir, encarga, lee el diff y repite las pruebas.

**Autorización vigente:** commits locales. Para unir a `main`, hacer push, desplegar o publicar hace falta una orden expresa nueva.

## 02 · Dónde está todo

| Qué | Dónde |
|---|---|
| Repositorio | `D:\InfinityScript` |
| Rama actual | `feature/c-produccion`; la fase C termina en `d6aae37` |
| Fases A y B, código de la 1.11 | `feature/b-revision` (`26f35bf`), contenida en la rama actual |
| `main` | `fcfd55d`, igual que en GitHub y anterior a la 1.11 |
| Plan de la fase C | `design/plans/2026-12-18-fase-c-produccion.md` |
| Historial de entregas | `CONTINUIDAD_INFINITY_SCRIPT.md`, §36 (publicación 1.11) y §38 (cierre de C) |
| Entrega 1.11 y sus scripts | `artifacts/release-1.11.0/` |
| Ensayo en emulador | `artifacts/qa-emulador/` |
| Instrucciones | `AGENTS.md` y `~/.claude/migracion-codex/InfinityScript.md` |

**Riesgo:** las ramas `feature/b-revision` y `feature/c-produccion` solo existen en este equipo. El código de la versión publicada todavía no está en GitHub. `artifacts/` tampoco se guarda en Git.

En producción: Windows 1.11.0, Android 0.9.0 (38) y Worker con MCP 1.17.0.

## 03 · Archivos que toca

La fase C cambia 52 archivos desde `26f35bf`. Los principales:

- **Cálculo compartido:** `app/Core/ScriptModel.cs`, `SeasonUsage.cs`, `UsagePages.cs`, `ProductionCsv.cs`, `StatisticsCsv.cs`, `SceneReviews.cs`.
- **Windows:** `app/SceneReviewWindow.cs`, `app/SeasonSearchWindow.cs`, `app/WorkflowAccount.cs`, `app/StudioAccount.cs`.
- **Android:** `app/Mobile/SceneReviewPage.cs`, `SeasonSearchPage.cs`, `CharactersAndFiles.cs`, `WorkbenchPage.cs`, `app/Client/WorkflowClient.cs`.
- **Servidor:** `backend/src/season-usage.ts`, `production-impact.ts`, `scene-reviews.ts`, `script-statistics.ts`, `mcp-reading.ts`, `mcp.ts`.
- **Casos comunes a C# y TypeScript:** `tests/fixtures/script-statistics.json`. Si cambia el cálculo en un lado, debe cambiar en el otro.

La próxima entrega tocará `app/CheatGuys.Script.csproj` (1.11.0) y `app/Mobile/InfinityScript.Mobile.csproj` (0.9.0, código 38). El MCP ya está en 1.18.0.

## 04 · Qué cambió

- Las mismas cifras por personaje en Windows, Android y servidor, con CSV en ambas aplicaciones.
- Estadísticas de temporada con ausencias, parejas, guiones omitidos y diálogos sin personaje.
- Impacto entre dos hitos, con filtro por personaje y CSV.
- MCP 1.18.0 con 58 herramientas. Nuevas: `read_script_page`, `character_usage_report` y `production_change_report`, que admite `summary:true`.
- Sin migraciones, tablas ni columnas nuevas.

Comprobado sobre el código actual o el commit inmediatamente anterior:

| Prueba | Resultado |
|---|---|
| Núcleo / cliente | 231 / 214 correctas |
| Servidor / integración | 191 / 102 correctas |
| Vuelta al Worker 1.17 y regreso | Correcta, conserva los datos |
| Verificadores de Windows Release | 6 de 6 |
| Emulador Android 16 | Ficha, dos CSV, temporada e impacto, sin cierres |

El último commit solo cambió textos en singular; después de él se repitieron núcleo, cliente, verificadores y la ficha en el emulador.

Sin probar: las pantallas nuevas de Windows usadas a mano, un teléfono físico, una temporada larga real y las aplicaciones nuevas conectadas directamente a un Worker 1.17.

## 05 · Qué falló + por qué

### No repetir

- **FALLIDO · Primer plan de Codex para la fase C.** Llevaba .NET a WebAssembly dentro del Worker y añadía una tabla a D1. Complejidad innecesaria; se sustituyó por un cálculo pequeño en TypeScript con casos compartidos.
- **FALLIDO · Añadir columnas a `scene_notes`.** Rompía la vuelta al Worker 1.16, que inserta por posición. Las cuentas están en `scene_note_owners` con la vista `owned_notes`.
- **FALLIDO · Informe de impacto en páginas de 10 KB para las aplicaciones.** Cada página recalculaba todo: 100 peticiones con 1.000 diálogos. Ahora son 2, con un presupuesto de 500.000 bytes.
- **FALLIDO · Pedir por MCP el informe completo de un capítulo muy cambiado.** Ocupa 84 páginas y el límite es de 30 llamadas por minuto. Hay que pedir `summary:true` y después filtrar por `characterId`.

### Tropiezos de publicación

- **`publicar.ps1` se detuvo tras desplegar el Worker.** La propagación tardó más que la espera prevista. Se completó con `publicar-reanudar.ps1`. Hay que ampliar esa espera en la próxima entrega.
- **El primer intento no publicó nada** porque la sesión de administrador había caducado. Comprobarla con `verify` antes de empezar.

### Tropiezos del entorno

- **Codex falló al cambiar de cuenta** porque su proceso compartido conservaba las credenciales antiguas. Hay que reiniciar ese proceso después de cada cambio. No cambiar de cuenta mientras trabaja.
- **Codex no puede usar `127.0.0.1` ni `adb`.** La integración, la prueba de vuelta y el emulador los ejecuta Claude.
- **Los verificadores de Windows se quedaron colgados** por faltar `DOTNET_ROOT=D:\InfinityScript\.tools\dotnet`. No era un fallo de la aplicación.
- **El emulador mostró «No se completó la operación»** por usar el testigo `a` con la cuenta `work-editor`. El correcto es `d`.

## 06 · Próximo paso

**Pendiente de respuesta de Ramón: ¿preparar la entrega 1.12 con la fase C, sin publicarla?**

Si responde que sí:

1. Comprobar que la rama es `feature/c-produccion` y está limpia. Leer §36 y §38 de la continuidad y usar la skill `infinity-release`.
2. Subir las versiones de Windows y Android por encima de las publicadas.
3. Generar paquetes nuevos con la firma existente. Nunca regenerar la clave de Android ni incluir claves en los paquetes.
4. Repetir todas las pruebas y verificar los paquetes, incluida la actualización en el emulador.
5. Preparar el script de publicación: primero el Worker 1.18, después las aplicaciones, con una espera de propagación más larga.
6. Detenerse ahí y pedir la orden de publicar.

Decisión aparte para Ramón: unir las ramas a `main` y subirlas a GitHub, para que el código publicado tenga respaldo.

Le corresponde a Ramón: actualizar Windows y Android desde la aplicación a la 1.11 y refrescar el conector de Infinity Script en ChatGPT y Claude, si aún no lo ha hecho.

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

Verificadores de Windows: con `DOTNET_ROOT` definido, `CheatGuys.Script.exe --verify-<nombre> <carpeta nueva>` para `api-sync`, `sync-review`, `session-recovery`, `document-tabs`, `workflow` y `ui-refresh`. Leer cada `checks.txt` además del código de salida.

Ensayo en emulador (AVD `InfinityScriptAPI36`, puerto 5554):

1. Crear una copia desechable con `git worktree add --detach D:/InfinityScript-qa HEAD` y aplicar `python artifacts/qa-emulador/preparar.py D:/InfinityScript-qa`.
2. Compilar en ella Android Debug con `-p:InfinityMaintenanceQa=true -p:RuntimeIdentifier=android-x64 -p:EmbedAssembliesIntoApk=true` e instalar la APK `.qa`.
3. Arrancar `node artifacts/qa-emulador/serve.mjs`, esperar `READY` y ejecutar `adb reverse tcp:8799 tcp:8799`.
4. Abrir con `python artifacts/qa-emulador/ui.py launch d work-editor editor show`.
5. Al terminar, cerrar el emulador y el servidor y retirar la copia.
