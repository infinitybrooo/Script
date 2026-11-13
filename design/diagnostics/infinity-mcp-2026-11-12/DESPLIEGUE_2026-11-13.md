# Despliegue autorizado de Infinity Script 1.4.0

Publicado el 13 de noviembre de 2026 a las 01:06:13 UTC, después de la autorización expresa del usuario en este chat.

## Versión activa

- Worker: `infinity-script-api-staging`.
- Servicio: https://infinity-script-api-staging.ramonhern11.workers.dev
- Versión: `185b4495-0b55-4c0d-bd2c-134d0643b441`.
- Deployment: `c152ff4f-d20a-4186-9e0f-e2cbe1fe5e35`, con 100 % del tráfico.
- Migración aplicada: `mcp-gateway-v1`; nueva clase SQLite `McpGateway`.
- SHA-256 del módulo publicado: `2d2360928a988ad338ae5cdef7f3a91f428f9e70df2c592a27122d23730f8051`.

Se conservaron los namespace IDs de `ScriptRoom` y `CollaborationLab`, la base D1, el bucket R2, las variables y los dos secretos existentes. Se añadió `MCP_GATEWAYS` y se habilitaron trazas. No se añadió `limits.cpu_ms`, no se modificó la suscripción y no se contrató un plan Paid.

## Comprobaciones posteriores

- `initialize` por HTTPS devuelve Infinity Script `1.4.0`.
- `tools/list` devuelve 11 herramientas e incluye `edit_scene_heading` y `script_request_status`.
- El encabezado exige `projectId`, `documentId`, `requestId`, `sceneId`, `base`, `heading`, `expectedHash` y `expectedFingerprint`, con scope `scripts:write`.
- `/health` devuelve HTTP 200.
- `studio_projects` funciona mediante la conexión MCP autenticada.
- Siete lecturas autenticadas respondieron correctamente: cinco de T3E18 (escenas inicial, 21 y final, con repeticiones de la inicial), una de T3E19 y una de T4E02.
- Las respuestas incluyen las nuevas claves/bases de escena y `guardadoDrive:true`.
- Los hashes de T3E18, T3E19 y T4E02 coinciden con la lectura D1 previa al despliegue. El fingerprint de T3E18 sigue siendo `16f3939647a435656cf87501a5003d67b6a98600988c1dfd8d090926c0f98b76`.

La muestra de telemetría consultada después de publicar registró 22 invocaciones MCP en el Worker de entrada con 0–3 ms de CPU y resultado `ok`; `McpGateway` registró hasta 65 ms, también con resultado `ok`. Esto confirma que el trabajo pesado se ejecuta en Durable Objects. Las métricas tienen demora de ingestión; representan una muestra inicial, no una garantía de ausencia de incidencias futuras.

La primera comprobación HTTPS con el User-Agent por defecto de Python fue rechazada por Cloudflare con 403/1010. La comprobación con User-Agent de navegador respondió correctamente. No se modificaron reglas de seguridad ni se confundió ese rechazo con un fallo del Worker.

## Integridad y límites

No se invocaron herramientas de edición, creación, importación o guardado sobre guiones reales para comprobar el despliegue. No se cambiaron textos, fechas, IDs o revisiones de CHEATGUYS!.

Las escrituras de encabezados y la recuperación de guardado se comprobaron previamente con 100 pruebas unitarias y 36 comprobaciones de integración locales, usando datos ficticios. En producción se verificaron el catálogo y lecturas; no se provocaron escrituras ni fallos de Drive sobre documentos reales.

El editor de Windows/Android mantiene su protocolo y formato CGS. No se generó ni distribuyó una nueva aplicación instalada. El complemento debe refrescar su catálogo si todavía muestra las herramientas antiguas; el servidor ya publica la herramienta de encabezados.

`deployment-2026-11-13.json` conserva el recibo, la muestra de CPU y los hashes comprobados. `pre-deploy-2026-11-13.json` conserva la configuración y versión previas, sin valores de secretos. La nueva migración crea un namespace: cualquier reversión posterior debe conservar esa clase/namespace; no se deben borrar salas ni datos para revertir código.
