# Prueba local de publicación colaborativa en Drive

`workerd-drive-fixture.ts` es una entrada de ensayo independiente. No la despliegues ni la importes desde `src/worker.ts`. Solo atiende solicitudes loopback con `LOCAL_FIXTURE=only-localhost`. Usa identidades, tokens y cifrado ficticios y simula Google; no utiliza cuentas ni archivos reales.

Requiere una configuración Wrangler local con las clases SQLite `ScriptRoom`, `McpGateway` y el servicio simulado `MockDrive` de `tests/wrangler.mcp.jsonc`, D1 local vacío y los parámetros ficticios del ensayo. Iniciar `wrangler dev --local --ip 127.0.0.1 --port 8795 --persist-to <directorio de prueba nuevo>`. Ejecutar `node tests/run-workerd-drive.mjs <archivo de resultados>`. El runner inicializa las migraciones exclusivamente en ese D1 local y prueba WebSockets, RPC, publicación y descarga. No apuntar la configuración a recursos remotos.

La evidencia ejecutada está documentada en `design/GUARDADO_AUTOMATICO_0.1.8_1.3.8.md` del repositorio.
