# Integración del backend publicado — 12 de noviembre de 2026

Se recuperó en TypeScript el comportamiento del MCP 1.4.0 activo en Cloudflare, previamente ausente de main. Al actualizar las referencias apareció fix/mcp-read-write-persistence (d7b51c3), cuya fuente original, diagnóstico y pruebas se fusionaron preservando su historial. No se sustituyó la aplicación por el bundle compilado descargado.

## Procedencia
- Base anterior: 3d633dfb7afb69ca7691bcfb5dc50a88a94a26ad.
- Worker: infinity-script-api-staging; versión activa inspeccionada 185b4495-0b55-4c0d-bd2c-134d0643b441 (número 45).
- Despliegue: c152ff4f-d20a-4186-9e0f-e2cbe1fe5e35; Cloudflare registra 2026-11-13T01:06:13.694089Z (12 de noviembre 19:06 local).
- SHA-256 del bundle remoto inspeccionado: 2d2360928a988ad338ae5cdef7f3a91f428f9e70df2c592a27122d23730f8051.
- El bundle se inspeccionó en outputs, fuera del repositorio. La integración inicial reconstruyó el comportamiento; la fusión final utiliza las fuentes TypeScript originales de la rama, conserva sus módulos y añade las comprobaciones de compatibilidad. Se añadieron validaciones de tipos de entrada y de cuerpo HTTP nulo, sin cambiar el contrato nativo.

## Integrado
- McpGateway y forwardMcp; binding MCP_GATEWAYS y migración mcp-gateway-v1, preservando las migraciones anteriores, DB, ScriptRoom y R2.
- edit_scene_heading y script_request_status; 11 herramientas, MCP 1.4.0.
- Recibos patch-v1, deduplicación antes de reconstruir un parche y consulta del historial durable completo por cuenta.
- Lectura paginada sin clonar todas las escenas; applyScript evita clonar escenas que reconstruirá.
- Publicación con estado reutilizado, confirmación hash/fingerprint y control de procedencia de importación; errores trazables por correlationId/stage.
- Inventario MCP distingue revisionDriveDisponible y guardadoDrive:null.
- Documentación y skill distribuible actualizadas.

## Compatibilidad y verificación de esta integración
- TypeScript: comprobación correcta y tipos regenerados desde la configuración.
- Backend: 106/106 pruebas.
- workerd local: 7 comprobaciones nativas Drive y 29 MCP (36 en total), con D1/SQLite, WebSockets y RPC reales del runtime; Google/Drive simulados.
- Cliente compartido: 114/114 comprobaciones.
- Núcleo de guion: 126/126 comprobaciones.
- Windows Release: compilación correcta, cero advertencias y errores.
- Android Debug: compilación correcta, cero advertencias y errores.
- Wrangler deploy --dry-run: paquete y tres bindings Durable Object correctos; no publica.
- No se instalaron dependencias ni se cambiaron guiones, permisos, cuentas o almacenamiento de producción.
- No hubo un nuevo despliegue, instalador, APK ni publicación OTA: esta integración lleva el repositorio al comportamiento ya activo. Las versiones descargables siguen Windows 1.5.0 y Android 0.3.0 (24).
- No se repitieron inicios de sesión reales, escritura real de Drive ni edición entre dispositivos físicos. No se presenta una compilación como prueba visual.

## Errores del ensayo resueltos
El primer ensayo SQLite encontró un error interno en una ruta de persistencia larga del espejo de Windows. Se repitió con almacenamiento temporal. El nuevo lanzador Miniflare utiliza un runtime limpio por batería y convierte las opciones con la API disponible de la versión instalada. El ensayo ampliado alcanzó el límite de 30 peticiones por minuto: el ensayo inicial respetó la espera de 61 segundos; la batería original fusionada comprueba el 429 estructurado y reinicia únicamente su tabla de rate limit local entre grupos. No se desactivó el limitador del backend de producción.

Las pruebas anteriores esperaban versión MCP 1.3.0 y 9 herramientas y no tenían stub de MCP_GATEWAYS; se actualizaron esas expectativas y el fixture. El runner conserva y verifica el hash de la revisión más reciente tras el nuevo caso de edición nativa.

## Reproducción
Desde backend:
```powershell
npm run types
npm run check
npm test
npm run test:integration
npx --no-install wrangler deploy --dry-run --outdir ../artifacts/backend-check
```
Los ensayos de integración son exclusivamente loopback y cierran sus runtimes. El fixture no se importa desde src/worker.ts ni debe desplegarse.

## Antes de la herramienta de etapas
- Añadir autoridad de etapa tanto en rutas nativas como connectorPatch, encabezados, importación, creación, guardado y comentarios.
- Los permisos actuales son por rol global/proyecto, todavía no por Borrador/Revisión/Preliminar/Final.
- publish puede devolver alreadySaved por hash/fingerprint. Al cambiar a Final, invalidar también por versión del perfil de exportación y revisión de etapa; de otro modo podría reutilizar un Word de borrador.
- Conservar la migración mcp-gateway-v1 y el namespace existente; no recrear ni eliminar salas.
- Si otro chat cambia Cloudflare, volver a comparar despliegue y fuente antes de publicar.


La fusión añadió las pruebas originales de procesamiento MCP en Durable Objects, solicitudes anteriores a 100 eventos, recuperación de checkpoint sin subir otra pareja, procedencia importada con texto idéntico y lectura/publicación de 40 escenas con 2160 bloques ficticios. Las 36 comprobaciones de runtime se repitieron tras la fusión. Un export duplicado de McpGateway producido por la fusión fue detectado por TypeScript y corregido antes de verificar.
