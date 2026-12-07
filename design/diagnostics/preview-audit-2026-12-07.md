# Interrupción del cotejo de una previa estructural

## Evidencia de producción

El 7 de diciembre de 2026 a las 05:14:27.822 UTC, Workers Logs registró la correlación `9e9f0061-8b1f-4ddd-8fbb-22180e6385b6` en McpGateway, herramienta preview_script_patch, etapa validate. A las 05:14:27.887 registró mcp_failure con too_many_login_attempts. El fetch de McpGateway (requestId de Cloudflare `3b98f76f4ec17cf89bfd8e6ef66689ae`) terminó con HTTP 200. El 429 correspondía al error de herramienta encapsulado en JSON-RPC.

El módulo 1.8.0 descargado en modo lectura de Cloudflare y main en 468dcee contienen la misma llamada a limitAuthentication justo después de validar el bearer. Cada tools/call autenticada consumía un intento de D1 en auth_throttle, en el bucket SHA-256 de work-tools: más el identificador de usuario. El primer intento abre una ventana de 60 segundos. El intento 31 encuentra attempts=30 y recibe el error. Todas las herramientas de la cuenta compartían el límite. La comprobación OAuth del bearer consulta la concesión y la sesión vigentes en D1. La lectura de continuación consulta la previa en ScriptRoom y no requiere Drive.

En los 60 segundos que terminan en el error, la consulta por stage=validate devolvió 31 invocaciones de preview_script_patch y un fallo. La consulta independiente por nombre del Worker solo mostró /mcp entre los eventos con URL. Los registros carecen de offsets y de identificador de cuenta por página. Los 560 000 caracteres y 835 entradas son el punto de avance comunicado por el cliente. La telemetría no permite reconstruir ese prefijo ni atribuir cada evento de la ventana al mismo actor. El recorrido local con una sola sesión reproduce el fallo sin iniciar sesión, renovar ni enviar solicitudes concurrentes.

## Reparación y compatibilidad

- Las continuaciones de previas comprueban bearer, scopes, rol, documento, actor y caducidad. Se separó su lectura del límite de invocaciones generales y de la cuota de login. Un fallo interno al consultar D1 ya no solicita reautorización al cliente.
- El formato clásico conserva offset, jsonFragment y nextOffset. format=entries recorre exactamente el JSON almacenado por secciones y elementos completos, incluidas las operaciones, las posiciones, el catálogo, la procedencia, los IDs generados y las advertencias. El índice identifica rangos en los fragmentos originales. Un elemento grande puede exceder por sí solo el tamaño objetivo de una página.
- Los cursores identifican una sola previa inmutable. La sala mantiene el avance contiguo. En modo de entradas, apply_script_patch comprueba dentro de su transacción el recibo que solo se entrega en la última página tras el recorrido completo. En modo clásico, la aplicación explícita confirma el cotejo tras haber servido todos los fragmentos contiguos. El servidor acredita la entrega de páginas. La decisión editorial corresponde a quien las revisa.
- El lector programático admite una sesión compartida por concesión y guarda página y cursor mediante una única operación del cliente. Ante 429 hace hasta dos reintentos de la misma página y respeta Retry-After en segundos o fecha. Si la espera supera un minuto, devuelve el error con su cabecera para una reanudación posterior. La skill da las indicaciones equivalentes para el cliente alojado. ChatGPT administra la renovación de sus propias credenciales.
- Una previa caducada exige empezar un cotejo nuevo, aunque se genere a partir del mismo documento. Los hashes, fingerprints, revisiones de elementos, versión del flujo, bloqueo de publicación e idempotencia por requestId se siguen verificando al aplicar.
- Antes de guardar una previa de parche, se verifican los parlamentos del resultado contra su catálogo local. dialogue_missing_character incluye cada characterId ausente y sus blockIds. Los IDs y atribuciones se conservan.

## Reproducción aislada

Ejecutar en backend con las dependencias bloqueadas: npm ci, npm run types, npm run check, npm test y npm run test:integration. El ensayo usa workerd, Durable Objects con SQLite, D1 local y un Drive simulado. No necesita OAuth real. El runner tests/run-workerd-preview.mjs comprueba el recorrido del cliente y el servidor.

| Medición de la lectura con sesión ya válida | Antes, 1.8.0 | Después, candidato 1.8.1 |
|---|---:|---:|
| Solicitudes de página en la prueba principal | 31 | 48 |
| Páginas correctas | 30, interrupción en el offset 480000 | 47, cotejo completo por registros |
| Logins / renovaciones MCP | 0 / 0 | 0 / 0 |

La base sintética tiene 24 escenas y 1 589 bloques. El resultado tiene 10 escenas, 779 bloques y 383 parlamentos. El cotejo por registros coincide por igualdad profunda con la reconstrucción de 48 páginas clásicas. Incluye 838 entradas de comparación. La inyección HTTP 429 lleva Retry-After de un segundo. El cliente reanuda exactamente el cursor pendiente. La prueba comprueba hash, fingerprint e historial tras un intento prematuro, identidad de escenas y bloques supervivientes, rechazo de una previa caducada, conflicto de base y una única inscripción tras repetir la aplicación.

La reparación requiere revisar y desplegar el Worker y refrescar el catálogo MCP y la skill para usar las nuevas opciones desde ChatGPT. Los clientes clásicos se benefician de la reparación del contador con el despliegue del Worker.
