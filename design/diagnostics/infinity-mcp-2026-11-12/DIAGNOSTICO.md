# Infinity Script MCP: lectura, edición y persistencia

**Actualización 2026-11-13:** versión 1.4.0 desplegada con autorización del usuario. Ver [recibo y comprobaciones del despliegue](DESPLIEGUE_2026-11-13.md). Las secciones de preparación siguientes documentan el estado anterior a esa publicación.

Fecha: 2026-11-12. Versión final adaptada a Workers Free y edición de encabezados. Cambios locales preparados para revisión, sin despliegue.

## Alcance y referencia

Referencia principal: `CHEATGUYS_Reporte_para_Codex_Infinity_Script_2026-11-12.md`, adjunto del autor. Las correcciones narrativas enumeradas en ese reporte **no se ejecutaron**.

- Servicio inspeccionado: `infinity-script-api-staging.ramonhern11.workers.dev`, que sirve documentos reales del estudio a través de `/mcp`.
- Backend y catálogo MCP: `infinitybrooo/Script`, base `3d633dfb7afb69ca7691bcfb5dc50a88a94a26ad`.
- Rama local: `fix/mcp-read-write-persistence`.
- Versión desplegada observada en los eventos: `066c4ea0-8d14-40d2-85a9-df4027e8c5b3`; el código desplegado contiene el conector 1.3.0. El parche prepara 1.4.0.
- No se invocaron herramientas de edición/importación/creación/guardado sobre documentos reales. No se escribieron datos remotos ni se sobrescribieron revisiones.

## Causa raíz y alcance de la evidencia

**Se confirmó la terminación del Worker por exceso de CPU en `/mcp`.** Cloudflare devuelve HTTP 503 con `outcome=exceededCpu` y el mensaje `Worker exceeded CPU time limit`. La consulta de eventos entre 19:00 y 20:30 UTC devolvió 105 invocaciones con ese resultado, con registros de CPU entre 10 y 70 ms. Ejemplos:

| UTC | Ray ID | Request ID de Cloudflare | CPU | HTTP |
|---|---|---|---:|---:|
| 20:13:29.149 | a598328c2b388f43 | 28d9be36f828cb9a7781ac7d48d125b7 | 39 ms | 503 |
| 20:13:28.095 | a5983283cb1754d0 | 1bb36078e83880b86fe8e048d8b7692d | 20 ms | 503 |
| 20:08:58.775 | a5982bf1196ff39e | 066893ec20be003acad7e823e6bab12c | 70 ms | 503 |

La terminación por recursos ocurre en el runtime y puede impedir ejecutar el `catch` que construiría el resultado MCP. Por eso el cliente recibe un fallo interno sin los campos de aplicación. Un `catch` adicional por sí solo no repara esta causa.

La ruta de lectura descargaba y verificaba el CGS completo, reconstruía/clonaba todas las escenas y todos sus bloques, y **después** recortaba la página solicitada. La edición y `save_script` repetían la descarga y preparación al entrar a `publish`. Las lecturas de documentos creados mediante MCP también repetían la inicialización idempotente de la reserva aunque la sala ya estuviera abierta. Estos costes hacen que una página pequeña no sea una operación pequeña en CPU.

El backend confirma la edición mediante una transacción SQLite en la sala, y después transmite y publica la pareja de Drive. Una interrupción antes de la transacción deja la solicitud sin registrar; una interrupción posterior puede dejarla registrada sin respuesta o sin persistencia de Drive confirmada. Esta separación explica los dos resultados descritos en el reporte y se reproduce mediante fallos controlados en las pruebas locales.

**Límite de atribución:** el backend anterior no registraba el `requestId` lógico y la fase. Los Request ID de Cloudflare de la tabla no son los UUID de edición del reporte. No se puede atribuir cada una de esas 105 invocaciones a una edición concreta. La causa de terminación está probada para el servicio; la correlación individual de los dos UUID del reporte no está disponible en esas trazas. Tampoco se provocaron nuevas escrituras reales para reconstruirla.

La configuración desplegada no declaraba un presupuesto explícito de CPU. Tenía logs persistentes y trazas desactivadas. La documentación de Cloudflare distingue 10 ms en Workers Free y 30 s por defecto en Paid. La lectura de suscripciones fue rechazada por la conexión OAuth, que no cubre facturación: **no se afirma haber verificado el plan contratado ni se cambió la suscripción**.

Referencia: https://developers.cloudflare.com/workers/platform/limits/#cpu-time

## Estado real comprobado, sin escrituras

Los siguientes hashes se consultaron en D1 antes de leer T3E18 y se volvieron a comprobar al terminar. Coinciden con el reporte y no cambiaron entre ambas comprobaciones; las consultas finales informaron `rows_written=0`.

| Documento | DocumentId | SHA-256 vigente |
|---|---|---|
| T3E18 | 7f812f1f-cfb9-5671-9390-127d5fea876e | 7c8968c270f3a2b26bd220e9d995e9ce21b4807e2d9b5ff4edc3fe79fb8b7f9d |
| T3E19 | 81743ce0-13b9-564d-8a25-bdb8284562f8 | 8c24f09a0d0cb094601039a47d8c0ed458ab5c88f692fa9b9a478e7255a6e69f |
| T4E02 | ddf8a77a-e8fc-53bf-afd3-e1f90d29f946 | ccf10c7e97ef08924798157d8db3f1f08449f03c29bb23dc8ef3e65d6d14fb12 |

La única lectura de contenido real de esta fase fue T3E18, escena inicial:

- 40 escenas totales y 54 bloques en la primera.
- Fingerprint: `16f3939647a435656cf87501a5003d67b6a98600988c1dfd8d090926c0f98b76`, igual al del reporte.
- `history: []`; no aparece `fe18a1a3-74f4-45ae-9f4d-8d8a5d9e1812`.
- El checkpoint de Drive devuelve ese mismo hash/fingerprint.

Esto respalda que no hay cambio colaborativo visible pendiente respecto de la instantánea reportada. No sustituye una consulta directa del recibo de la operación antigua. La operación nueva de consulta de recibos queda preparada en código, sin desplegarse.

## Cambios de código

### Lectura y coste de CPU

`backend/src/mcp-documents.ts` añade una proyección que solo deserializa los bloques de las escenas solicitadas; devuelve además `key` y `base` de escena. La reconstrucción para exportación evita clonar las escenas antiguas que enseguida reemplaza.

`backend/src/mcp.ts` reutiliza el estado ya leído al publicar una edición, importación, creación o guardado. Una sala inicializada no vuelve a cargar y procesar el borrador reservado para cada lectura. Se conserva SHA-256 de los bytes descargados, identidad de documento y fingerprint completo del estado compartido; la optimización no sustituye ni debilita esas comprobaciones.

La versión final retira la propuesta anterior de `limits.cpu_ms=30000`. **No requiere contratar Workers Paid.** `backend/src/mcp-router.ts` reenvía la solicitud y la respuesta originales como flujos; el Worker de entrada no analiza ni vuelve a serializar el JSON de los guiones.

`backend/src/mcp-gateway.ts` añade un procesador Durable Object SQLite, disponible en Free, donde se ejecuta el manejador MCP completo: OAuth, límites de cuerpo, permisos, lectura, fingerprints y generación/publicación de CGS/Word. Las salas `ScriptRoom` existentes siguen siendo la autoridad de concurrencia y autoría. Se añade solo la clase/binding `MCP_GATEWAYS` y una migración de Wrangler; no se renombran ni migran los documentos o las salas existentes.

El procesador se selecciona mediante un hash del token; esa selección no concede acceso. La sesión y los scopes se vuelven a validar en cada llamada. El procesador no guarda sesiones ni documentos en campos de instancia. El historial y los recibos permanecen en las salas, por lo que un token nuevo no duplica una edición anterior.

Cloudflare documenta 30 segundos por invocación de Durable Objects. Siguen aplicando las cuotas de uso y almacenamiento de Free; la prueba local no mide el consumo de CPU de producción. Se conserva el guardado automático de pareja y la recuperación idempotente, sin declarar Drive actualizado antes de su confirmación.

Referencia: https://developers.cloudflare.com/durable-objects/platform/limits/

```mermaid
flowchart LR
  A[Complemento MCP] --> B[Worker: reenvío de flujos]
  B --> C[McpGateway: procesamiento]
  C --> D[ScriptRoom: bases, historial y recibos]
  C --> E[Drive: pareja CGS y Word]
```

Detalle de la adaptación: [PLAN_GRATUITO_Y_ENCABEZADOS.md](PLAN_GRATUITO_Y_ENCABEZADOS.md).

### Errores, recuperación y sincronización

- Cada llamada MCP registra fases y un `correlationId`, con nombre de herramienta y UUID validado de solicitud. No registra cuerpos, diálogos, tokens ni credenciales.
- Los errores capturables incluyen código, estado, fase, correlación y estado de registro desconocido cuando corresponde. El límite de solicitudes entra en este mismo límite de manejo de errores y devuelve un error MCP estructurado.
- Las ediciones aceptadas cuyo guardado falla siguen devolviendo `changeRegistered:true`, `guardadoDrive:false` y la instrucción de usar `save_script`.
- `script_request_status` consulta el historial durable completo por UUID y autor, sin descargar el guion de Drive. Funciona aunque fallen esas descargas y aunque el cambio haya salido de la ventana de los últimos 100 registros. No presenta el hash actual del manifiesto como prueba de que esa solicitud se guardó: devuelve `guardadoDrive:null`.
- Si la pareja ya se publicó pero se perdió el checkpoint de la sala, `save_script` recupera la confirmación del mismo hash. No incrementa de nuevo `Revision` ni sube otra pareja. La recuperación distingue una importación con procedencia nueva aunque sus escenas no cambien.
- `read_script.guardadoDrive` compara hash y fingerprint actuales con el checkpoint. `studio_episodes` devuelve `revisionDriveDisponible` para la existencia de una pareja; su `guardadoDrive:null` indica que el listado no certifica la sincronización de la sala. **Este cambio de contrato debe revisarse en consumidores del catálogo.**

Las carpetas de revisión siguen siendo inmutables. No se cambia el mecanismo de locks, la validación del fingerprint en la sala ni la publicación del manifiesto solo después de completar la pareja CGS/Word.

### Idempotencia

La implementación anterior calculaba el digest sobre el bloque expandido con los valores actuales. Tras un cambio de otro campo, los mismos argumentos podían producir otro digest y un falso `operation_id_reused`.

La nueva ruta firma los parches originales con un orden de propiedades estable y un marcador `patch-v1`. Comprueba el recibo antes de expandir el bloque actual. Un reintento devuelve `duplicate` sin volver a aplicar la edición; otro contenido con el mismo UUID se rechaza. Las bases siguen comprobándose en la transacción. Se conservan los recibos anteriores y su validación; un recibo legado que no pueda reconocerse conservadoramente se consulta con `script_request_status` y se recupera con `save_script`, sin cambiar su UUID ni forzar una edición.

Las importaciones repetidas consultan también el registro durable en lugar de depender solo del historial paginado para reconocer solicitudes antiguas.

### Encabezados de escena

`edit_scene_heading` recibe `projectId`, `documentId`, `requestId`, `sceneId`, `base`, `heading`, `expectedHash` y `expectedFingerprint`. Exige permiso y scope de escritura. Cambia únicamente `Heading` y limpia `SourceHeading`, que de otro modo tendría precedencia al exportar Word. Usa el mismo historial, concurrencia, recibos idempotentes y guardado de pareja. Conserva los IDs y todos los bloques.

Esta herramienta está implementada y probada; **todavía no está disponible en el complemento activo**. Tras un eventual despliegue revisado habrá que refrescar el catálogo MCP. No se utilizó para aplicar las fechas o diálogos pendientes del reporte.

## Pruebas y resultados

Todos los ensayos de escritura usaron identidades ficticias, D1/SQLite local y un Drive simulado. La entrada de fixture está separada de `src/worker.ts` y exige modo local y host loopback.

| Validación | Resultado |
|---|---|
| `npm test` | 100 pruebas; 100 correctas, 0 fallos |
| `npm run check` | TypeScript correcto |
| Runner MCP en workerd local | 29 comprobaciones correctas |
| Runner Drive existente en workerd local | 7 comprobaciones correctas |
| `wrangler deploy --dry-run` | Compilación/empaquetado correcto; sin despliegue |
| `git diff --check` | Correcto |

Las regresiones incluyen: lectura paginada que no accede a bloques de otras escenas; edición registrada con fallo del segundo archivo; reintento de guardado; reintento de parches después de editar otro campo; rechazo de bases y fingerprints obsoletos; consulta de solicitudes con Drive caído; historial de más de 100 registros; reintentos de importación antigua; recuperación del checkpoint sin nuevas subidas; procedencia de importación con escenas iguales; permisos; error MCP de rate limit; encabezado coherente en CGS/Word y conservación íntegra de bloques. Se ejercitó además un guion sintético de **40 escenas y 2.160 bloques**, con creación, lecturas paginadas y guardado repetido sin cambio de hash.

Se verificó además que solicitudes de 1,8 MB y respuestas de 1 MB cruzan la entrada sin materializarse allí; el flujo completo ejecuta el manejador dentro de un Durable Object. Una segunda sesión del mismo autor recupera el mismo recibo sin duplicar la edición.

Evidencia: `unit-tests.txt`, `mcp-integration.txt` y `drive-integration.txt`, junto a este documento.

### Reproducción local

Desde `backend/`, instalar con `npm ci`, generar tipos con `npm run types`, y ejecutar `npm test` y `npm run check`.

Para MCP, iniciar en una terminal:

```sh
WRANGLER_SEND_METRICS=false npx wrangler dev --config tests/wrangler.mcp.jsonc --local --ip 127.0.0.1 --port 8796 --persist-to /tmp/infinity-mcp-test-NUEVO --types false
```

En otra terminal:

```sh
node tests/run-workerd-mcp.mjs /tmp/infinity-mcp-results.txt
```

El runner siembra una base nueva: usar una ruta de persistencia vacía para cada ejecución. Para el runner Drive, iniciar otra instancia local en el puerto 8795, con otro directorio vacío, y ejecutar `node tests/run-workerd-drive.mjs /tmp/infinity-drive-results.txt`. No usar `--remote` ni desplegar el fixture.

## Estado de entrega y revisión necesaria

Se entregan código, pruebas, configuración propuesta y este diagnóstico en la rama local. No se subió una versión del Worker ni se publicaron cambios en el repositorio remoto. La prueba local no certifica el presupuesto de CPU ni el comportamiento del servicio activo después de un despliegue que aún no ocurrió.

Antes de publicar: revisar el diff, el contrato triestado de `guardadoDrive`, la nueva migración `mcp-gateway-v1` y la vinculación `MCP_GATEWAYS`. Mantener el plan Free y sus cuotas; no hay cambios de suscripción. Después de una publicación autorizada: refrescar el catálogo y verificar lecturas repetidas y consumo de CPU; probar escrituras solo sobre un documento técnico aislado. Las ediciones narrativas de T3E18 y los demás encabezados continúan pendientes y requieren su propia intervención autorizada con bases vigentes.
