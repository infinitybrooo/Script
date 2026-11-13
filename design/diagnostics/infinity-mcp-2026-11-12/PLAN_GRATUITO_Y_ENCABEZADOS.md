# Procesamiento MCP en Free y edición directa de encabezados

**Actualización 2026-11-13:** versión 1.4.0 desplegada con autorización del usuario. Ver [recibo y comprobaciones del despliegue](DESPLIEGUE_2026-11-13.md). Las secciones de preparación siguientes documentan el estado anterior a esa publicación.

Implementado localmente el 12 de noviembre de 2026, sobre la rama `fix/mcp-read-write-persistence`. Sustituye la propuesta anterior de ampliar el presupuesto mediante Workers Paid. No se desplegó ni se modificó la suscripción.

## Comportamiento implementado

La entrada `/mcp` del Worker reenvía la solicitud original a `McpGateway`, un Durable Object SQLite. Devuelve también su respuesta como flujo, sin leer, analizar o serializar cuerpos de guion en el Worker de entrada. Dentro del procesador se ejecutan la autenticación, validación, proyección de escenas, fingerprints, exportación y publicación de CGS/Word. Las salas actuales conservan la transacción de edición, las bases y los recibos de `requestId`.

Esto evita trasladar grandes instantáneas hacia el Worker de entrada después de la operación. También mueve al procesador el análisis del JSON exterior de MCP, importante para `create_script` e `import_script_revision`, que admiten contenido de hasta 1,8 MB.

El mismo token selecciona un procesador estable; el nombre contiene un SHA-256, no el token. Las solicitudes sin token o con formato inválido usan una instancia de descubrimiento. El acceso a datos siempre pasa por la validación habitual de OAuth, sesión activa, proyecto, rol y scope. El procesador no guarda documentos o sesiones en memoria entre llamadas. Un token nuevo utiliza los mismos recibos de la sala del documento y no permite repetir una edición.

Se eliminó `limits.cpu_ms=30000`. Se añadió `MCP_GATEWAYS` y la migración SQLite `mcp-gateway-v1`, sin modificar las vinculaciones o identidades de las salas existentes. No se requiere una migración de D1 para esta adaptación.

Durable Objects SQLite está disponible en Workers Free. Cloudflare documenta 30 segundos de CPU por invocación de Durable Objects. El uso sigue sujeto a las cuotas gratuitas de solicitudes, duración y almacenamiento. La prueba local verifica dónde se ejecuta el código; no sustituye una medición del consumo en el servicio desplegado.

- https://developers.cloudflare.com/durable-objects/platform/limits/
- https://developers.cloudflare.com/changelog/post/2025-04-07-durable-objects-free-tier/

## Encabezados desde el complemento

El catálogo MCP expone `edit_scene_heading`. El flujo es:

1. Leer la escena mediante `read_script`.
2. Tomar `scene.Id`, `scene.base`, `hash` y `fingerprint` de esa lectura.
3. Enviar `projectId`, `documentId`, un `requestId` nuevo, `sceneId`, `base`, `heading`, `expectedHash` y `expectedFingerprint`.
4. Comprobar `changeRegistered` y `guardadoDrive`. Si se registró y falta Drive, usar `save_script`; ante respuesta perdida, consultar `script_request_status` antes de repetir.

La operación cambia `Heading` y elimina el `SourceHeading` anterior para que Word no siga mostrando el encabezado viejo. Conserva el ID de escena y todos los IDs, textos y bases de sus bloques. Una base, hash o fingerprint obsoleto produce un conflicto. El mismo `requestId` y argumentos no generan otra intervención. Requiere rol de edición y scope `scripts:write`.

El guardado conserva la pareja CGS/Word, las revisiones inmutables y la autoría de la cuenta. No se aplicaron las fechas o diálogos pendientes de CHEATGUYS! durante estas pruebas.

## Archivos principales

| Archivo | Responsabilidad |
|---|---|
| `backend/src/mcp-router.ts` | Entrada MCP que reenvía flujos |
| `backend/src/mcp-gateway.ts` | Procesador MCP en Durable Objects |
| `backend/src/index.ts` | Enruta `/mcp` al procesador |
| `backend/src/worker.ts` | Exporta la nueva clase para Cloudflare |
| `backend/wrangler.jsonc` | Binding y migración SQLite; sin presupuesto Paid |
| `backend/src/mcp.ts` | Catálogo, encabezados y flujo de guardado |
| `backend/src/script-room.ts` | Concurrencia y recibos idempotentes |

## Validación

- 100 pruebas unitarias correctas, 0 fallos.
- 29 comprobaciones MCP correctas en workerd con procesador Durable Object real y Drive simulado.
- 7 comprobaciones existentes de persistencia nativa correctas.
- TypeScript y empaquetado `wrangler deploy --dry-run` correctos.
- Prueba de 40 escenas y 2.160 bloques ficticios: creación, lecturas paginadas y guardado repetido con hash estable.
- Encabezados: catálogo y permisos, rechazo de base/hash/fingerprint obsoletos, Word actualizado, bloques íntegros y reintento sin duplicación.
- Enrutamiento: entrada de 1,8 MB y respuesta de 1 MB reenviadas sin analizar sus cuerpos en el Worker; límites de cuerpo y origen comprobados dentro del procesador.
- Dos sesiones del mismo autor reconocen un mismo recibo y conservan una sola edición en el historial.

La simulación de Drive vive en un servicio de prueba separado, compartido por las instancias locales. Evita depender de memoria global compartida entre el Worker y los Durable Objects. Ese servicio no forma parte del Worker de producción.

Los resultados están en `unit-tests.txt`, `mcp-integration.txt` y `drive-integration.txt`, junto a este archivo.

## Activación pendiente de revisión

La implementación está en el código y en el parche actualizado. El complemento activo conserva la versión desplegada hasta que se revise y publique esta versión. La publicación debe incluir la nueva clase y su migración de Wrangler; después, refrescar el catálogo MCP para que aparezca `edit_scene_heading`.

En la revisión no hace falta cambiar de plan. La verificación posterior debe comenzar por lecturas y observación de CPU; cualquier prueba de escritura debe usar un documento técnico aislado. En esta fase no se realizaron operaciones sobre documentos reales.
