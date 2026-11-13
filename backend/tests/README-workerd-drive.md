# Prueba local de publicación colaborativa en Drive

`workerd-drive-fixture.ts` es una entrada de ensayo independiente. No la despliegues ni la importes desde `src/worker.ts`. Solo atiende solicitudes loopback con `LOCAL_FIXTURE=only-localhost`. Usa identidades, tokens y cifrado ficticios y simula Google; no utiliza cuentas ni archivos reales.

Requiere una configuración Wrangler local con las clases SQLite `ScriptRoom`, `McpGateway` y el servicio simulado `MockDrive` de `tests/wrangler.mcp.jsonc`, D1 local vacío y los parámetros ficticios del ensayo. Iniciar `wrangler dev --local --ip 127.0.0.1 --port 8795 --persist-to <directorio de prueba nuevo>`. Ejecutar `node tests/run-workerd-drive.mjs <archivo de resultados>`. El runner inicializa las migraciones exclusivamente en ese D1 local y prueba WebSockets, RPC, publicación y descarga. No apuntar la configuración a recursos remotos.

La evidencia ejecutada está documentada en `design/GUARDADO_AUTOMATICO_0.1.8_1.3.8.md` del repositorio.

## Ejecución reproducible de la batería completa

Desde `backend/`, ejecuta `npm run test:integration`. El lanzador compila la entrada de ensayo y crea dos runtimes workerd/Miniflare independientes con D1/SQLite temporales, puertos loopback libres y Google/Drive simulados. Ejecuta los runners de Drive y MCP, y siempre libera el runtime. No requiere una configuración remota ni una sesión del estudio. Los resultados quedan en `artifacts/local-integrations/`.

Incluye una subclase local `McpGateway`, que reutiliza la clase de producción y sustituye solamente el transporte Google por un servicio `MockDrive` compartido entre aislamientos. La prueba comprueba encabezados, consultas por requestId, reintentos después de cambios nativos, IDs, historial, conflictos, publicación y recuperación de pares incompletos. La batería comprueba el 429 estructurado y reinicia solo su tabla local de rate limit entre grupos; no desactiva el limitador de producción.

La versión fijada de Miniflare incluida por Wrangler requiere `convertV4MiniflareOptions` para el formato de opciones usado en el ensayo. No utilizar aquí las rutas largas de persistencia de la carpeta espejo: en Windows pueden producir errores internos SQLite por longitud de ruta. El lanzador usa almacenamiento temporal automático.
