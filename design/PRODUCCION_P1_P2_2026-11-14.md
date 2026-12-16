# Producción P1–P2 · política y backend de ensayo

Estado histórico de P1/P2. El despliegue posterior y los clientes se documentan en [P3/P4](PRODUCCION_P3_P4_2026-11-15.md).

Implementado en fuente y verificado localmente el 14/11/2026. **No desplegado, sin migración remota, sin activar etapas de capítulos reales y sin nuevo paquete OTA.** La última entrega de esta conversación fue Windows 1.6.2 / Android 0.4.1; esta fase no la sustituye. P3–P6 siguen pendientes.

## Resultado

La etapa editorial ya tiene una política independiente de `ScriptProject.Status`. La autoridad está en la SQLite de cada `ScriptRoom`, junto a su revisión, comandos idempotentes, solicitudes e historial. D1 conserva proyecciones consultables y una barrera de publicación. No se pretende una transacción distribuida entre ambos almacenes.

| Etapa | Edición | Comentarios |
| --- | --- | --- |
| Borrador | Administración y editores efectivos del proyecto | Según rol base |
| Revisión | Igual que Borrador, sin limitar el tamaño de los cambios | Según rol base |
| Preliminar | Administración y editores asignados al capítulo | Todos los miembros autorizados, incluidos lectores |
| Final | Solo administración | Solo administración; los demás conservan lectura e historial existente |

Solo administración incorpora capítulos, cambia etapas y asigna editores. Los editores pueden solicitar un cambio incluso desde Final. La asignación exige una cuenta activa con edición efectiva en el proyecto; no otorga acceso a otros documentos ni permisos administrativos.

## Archivos principales

- `app/Core/ProductionWorkflow.cs`: modelo y política pura para los clientes posteriores; no cambia el formato CGS ni conecta todavía los controles de Windows/Android.
- `backend/src/workflow-policy.ts`: política equivalente del servidor.
- `backend/src/workflow-store.ts`: estado, revisión, solicitudes, decisiones, publicación temporal y salida durable hacia D1.
- `backend/src/workflow.ts`: API autenticada, incorporación explícita y activación administrativa para futuras creaciones.
- `backend/src/script-room.ts`: autorización al ejecutar cada operación y dentro de la transacción que modifica el guion.
- `backend/src/document-sync.ts`: permiso temporal, validación de la instantánea y comprobación antes de anunciar la pareja publicada.
- `backend/src/mcp.ts`: versión de etapa opcional para documentos antiguos, obligatoria para escribir documentos incorporados; aplica también antes de los atajos de guardado ya confirmado.
- `backend/migrations/0015_production_workflow.sql`: esquema aditivo, proyecciones y barreras de publicación; no incorpora capítulos existentes.

## Concurrencia y recuperación

Una transición compara `expectedWorkflowVersion`, revisión autoritativa de contenido y hash de la revisión de Drive. Las solicitudes conservan esos tres controles. Una aprobación sobre un texto posterior devuelve `workflow_request_stale`; no se aplica silenciosamente. Cambiar etapa o asignaciones incrementa la versión una sola vez y supera otras solicitudes pendientes. Cada comando requiere un UUID; repetir el mismo contenido, incluso con distinto orden de claves JSON, recupera el recibo sin duplicar el historial. Reutilizar el UUID con otro contenido se rechaza.

La transacción local reúne etapa, asignaciones, resolución de solicitudes y evento pendiente de proyección. Después se replica a D1 mediante operaciones idempotentes y secuencias crecientes. Un fallo devuelve `workflow_projection_pending`; la etapa local sigue protegida. La consulta informa `projectionPending=true`, y el reintento del mismo comando o una consulta posterior reanuda la proyección. No hay borrado de historia al recuperarse. Los clientes conectados reciben el cambio de etapa, incluyendo el estado de proyección pendiente cuando corresponde.

La publicación obtiene un permiso durable de cinco minutos, ligado a cuenta, sesión, versión y SHA-256. Mientras esté vigente no se permite una transición ni otra edición del contenido; los clientes deben conservar la propuesta local y reintentar. Los comentarios autorizados continúan disponibles. La autorización se comprueba de nuevo antes del commit. D1 valida en su propia transacción la versión, hash, caducidad, sesión activa, cuenta y permisos del proyecto. Un cargador caducado puede dejar archivos inmutables sin publicar, pero no puede convertirlos en la revisión vigente después de cambiar la etapa. Una interrupción libera el permiso o permite que caduque; no se fuerza el cierre de un editor.

La implementación usa las [transacciones SQLite de Durable Objects](https://developers.cloudflare.com/durable-objects/api/sqlite-storage-api/) y separa el trabajo síncrono de las llamadas externas siguiendo las reglas de [concurrencia de Durable Objects](https://developers.cloudflare.com/durable-objects/api/state/). La salida durable y la barrera D1 son decisiones propias de esta integración.

## Contrato para P3 y P4

Prefijo: `/v1/projects/{projectId}/documents/{documentId}/workflow`.

| Método y sufijo | Resultado |
| --- | --- |
| `GET` | `managed`, `workflow {stage,version,editors}`, `revision`, `hash`, capacidades efectivas, `minimumProtocol` y `projectionPending` |
| `GET /requests` | Pendientes primero y recientes después; administración ve todas y cada solicitante solo las propias |
| `GET /events` | Auditoría administrativa |
| `POST /enroll` | Incorporación administrativa, exclusivamente como `draft` |
| `POST /transition` | Cambio administrativo directo o actualización de asignaciones |
| `POST /request` | Solicitud del editor con etapa objetivo, motivo y nota editorial opcional |
| `POST /approve` | Decisión administrativa sobre una solicitud y bases vigentes |
| `POST /reject` | Rechazo administrativo con motivo |
| `POST /cancel` | Cancelación por el propio solicitante |

Los POST usan `requestId`. Incorporación, transición, solicitud y aprobación comparan `expectedWorkflowVersion`, `expectedRevision` y `expectedHash`. Las transiciones/aprobaciones envían `stage` y `editors`; los identificadores de cuenta son permanentes. Rechazo y cancelación identifican la solicitud mediante `request`. Las listas devuelven hasta 200 entradas; todos los pendientes caben porque hay un máximo de 100 simultáneos por capítulo. El historial durable completo se conserva; la paginación de la interfaz se resolverá en P3.

En WebSocket, `init`, `edit` y `comment` llevan `workflowVersion`. En guardado REST se usa `X-Workflow-Version`. En las herramientas MCP de edición, importación, comentarios y `save_script` se usa `expectedWorkflowVersion`, leído del bloque `workflow` de `read_script`. Un cliente antiguo puede leer, pero no escribir un capítulo incorporado omitiendo esa versión. Los rechazos usan códigos específicos como `workflow_edit_forbidden`, `workflow_comment_forbidden`, `workflow_changed`, `workflow_protocol_required`, `workflow_publication_busy` y `workflow_publication_expired`. Un rechazo de etapa no se presenta como conflicto de texto.

## Migración y nuevas creaciones

La migración deja vacíos `workflow_documents` y `workflow_project_rollout`. Las reservas anteriores tienen `workflow_generation=0`. No se interpreta «Final» ni otra palabra del Status como una aprobación.

`GET/POST /v1/admin/projects/{projectId}/workflow-rollout`, con `newDocuments: true/false`, controla únicamente las creaciones futuras del proyecto y registra a administración en auditoría. Está desactivado por defecto. Desactivarlo no quita la protección de capítulos incorporados. No se debe activar antes de completar los clientes y el piloto de P6.

Cuando se active, las nuevas creaciones MCP y nativas comienzan como Borrador. El guardado nativo inicial requiere el protocolo nuevo y registra primero un editable recuperable; una subida fallida puede abrirse desde `/live` y reintentarse con la misma identidad. Se utiliza la validación completa de creación existente, incluido su límite de 1.800.000 bytes. Ese límite debe mostrarse en el flujo de creación de los futuros clientes.

## Final y fases pendientes

Administración puede editar el contenido de un Final sin cambiar su etapa. La entrega oficial Final está **bloqueada deliberadamente** con `final_delivery_profile_pending` hasta implementar P5. `read_script` no etiqueta el Word anterior como entrega Final confirmada. No se fabricó un exportador limpio parcial ni se borraron notas del CGS.

- P3: tablero y bandeja de administración Windows; lectura del protocolo y capacidades, solicitud/decisión y detalle de permisos.
- P4: integración Android, errores comprensibles, conservación de propuestas offline y pruebas de teclado/dispositivos.
- P5: perfil limpio, recibo ligado a etapa/perfil y regeneración de Word/PDF/MD y pareja Drive.
- P6: compatibilidad MCP/skill, migración administrativa, dos cuentas/dispositivos reales, despliegue y OTA gradual.

## Verificación ejecutada

| Comprobación | Resultado |
| --- | --- |
| TypeScript | Sin errores |
| Backend unitario | 115 pruebas, todas pasan |
| Core .NET | 152 comprobaciones, incluidas 16 de política de producción |
| Client .NET | 114 comprobaciones existentes, todas pasan |
| Integración workerd + D1 + SQLite + RPC + WebSocket | 55 escenarios: 7 Drive, 29 MCP y 19 workflow |
| Compilación Windows Release | Sin errores ni advertencias |
| Empaquetado Worker `--dry-run` | Correcto; ninguna subida/despliegue |
| `git diff --check` | Correcto |

Los escenarios nuevos cubren incorporación explícita, creación Borrador, lector en Preliminar, Final, asignación, aprobación idempotente, aprobación obsoleta, privacidad de solicitudes, sockets abiertos, edición de encabezado/importación MCP, atajos de guardado, publicación concurrente, caducidad, fallo de proyección, recuperación y revocación. La migración se probó sobre datos anteriores y conservó las revisiones y reservas sin clasificarlas.

La suite usa cuentas técnicas y Google/Drive simulados, con runtime real local. No equivale a una prueba contra el Drive del estudio ni a un piloto físico Windows–Android. No se instaló una nueva app ni se cambiaron permisos remotos. Los cambios de fuentes permanecen sin commit; el respaldo de entrega conserva el trabajo previo de interfaz y el parche actual.

## Preparación del despliegue posterior

1. Volver a comparar fuente/configuración con el Worker activo antes de publicar.
2. Respaldar D1 y aplicar la migración 0015 antes del código que la necesita; conservar los tags existentes de Durable Objects y sus tres clases.
3. Completar P3/P4/P5 y compatibilidad del complemento, manteniendo desactivada la incorporación masiva.
4. Probar en un capítulo técnico con dos cuentas y después acordar la incorporación piloto.
5. Una vez incorporados capítulos, una reversión debe conservar esta política. No volver a un backend anterior que ignore etapas; desactivar nuevas incorporaciones o aplicar una corrección compatible.

Evidencia reproducible: `npm run check`, `npm test` y `npm run test:integration` en backend. `INFINITY_TEST_SUITE=workflow` permite repetir solo los escenarios nuevos en loopback. Los registros y el informe se entregan en `outputs/infinity-script-p1-p2-2026-11-14` del chat.
