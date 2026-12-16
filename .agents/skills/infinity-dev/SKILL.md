---
name: infinity-dev
description: Desarrolla y verifica cambios en el repositorio de Infinity Script para WPF, MAUI y Cloudflare. Usar al corregir fallos, ampliar el MCP o revisar la interfaz del editor.
---

Localiza la raíz por app/CheatGuys.Script.csproj y backend/package.json. Busca el símbolo, sus consumidores y una prueba representativa en codebase-memory; confirma las coincidencias con rg y el archivo fuente. Si falta el índice, desde la raíz usa `codebase-memory-mcp cli index_repository --repo-path RUTA_ABSOLUTA`.

- **Pestañas y guardado WPF.** Empieza en app/DocumentTabs.cs, MainWindow.xaml.cs y StudioLibrary.cs. Examina CloseSession, SaveSession y HideHome. Compila con `.\.tools\dotnet\dotnet.exe build app/CheatGuys.Script.csproj`. Para el fallo de última pestaña ejecuta el DLL de Debug con ese mismo host y `--verify-document-tabs CARPETA_NUEVA`. Lee checks.txt: algunos verificadores registran FAILED aunque el proceso termine con código cero.
- **Interfaz WPF.** Usa `--verify-ui-refresh CARPETA_NUEVA` sobre la compilación cambiada. Revisa las capturas compacta y normal. Conserva la disposición del editor y la fuente del manuscrito salvo petición expresa.
- **Android.** Comprueba el entorno con tools/Check-AndroidEnvironment.ps1. Revisa app/Mobile/VisualReviewFixture.cs y los escenarios de la APK Debug con sufijo .qa. Usa un emulador y datos de ensayo. tools/Test-AndroidLaunch.ps1 y tools/Test-AndroidLayouts.py documentan los recorridos existentes. Verifica tamaño compacto, teclado y regreso al documento. Identifica dispositivo, versión y capturas al reportar.
- **Backend/MCP.** En backend ejecuta `npm run check` y `npm test`. Para guardado, cambios de workflow o de herramienta ejecuta `npm run test:integration`; usa workerd local y Drive simulado. Sigue callStudioTool en src/mcp.ts, el estado colaborativo en script-room.ts, la pareja editable/Word en document-sync.ts y el escenario tests/run-workerd-mcp.mjs. Comprueba roles, revisiones obsoletas y reintento con el mismo requestId.
- **Antes de entregar.** Indica qué cliente y versión probaste, cómo reproducir el resultado y qué falta por comprobar. Ejecuta los verificadores apropiados para la superficie cambiada. Los casos oficiales de producción requieren un motivo independiente.
