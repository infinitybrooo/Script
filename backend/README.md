# API privada del editor — etapa 2 en curso

Este directorio es independiente de la página pública de CheatGuys. Su Wrangler solo define `infinity-script-api-staging`, D1 `infinity-script-staging` y almacenamiento local `.wrangler/`. No usa rutas, dominios, IDs ni bases de la web pública.

## Preparación local

```powershell
npm ci
npm run types
npm run check
npm test
npm run db:local
npm run dev
```

La API local escucha en `http://localhost:8791`. Worker y D1 de staging ya están creados de forma independiente. API: `https://infinity-script-api-staging.ramonhern11.workers.dev`. El ID de D1 en Wrangler pertenece exclusivamente a esta aplicación. No hay despliegues automáticos ni dominios/rutas de la web pública; `preview_urls` sigue desactivado.

## Estado implementado

- Comprobación de identidad Google mediante firma JWT, audiencia, emisor, vigencia, nonce y desafío de un solo uso.
- Sesiones opacas aleatorias, guardadas únicamente como SHA-256 en D1.
- Sesiones expiradas o usuarios bloqueados rechazados por el servidor.
- Roles y comprobación de administrador en endpoints de administración.
- Candidatos fundadores provisionados por un operador, sin endpoint público de bootstrap. Ninguna dirección está incluida en el código o en las migraciones.
- Listado/actualización de usuarios, revocación de sesiones y actividad administrativa.
- Protección SQL del último administrador activo.
- Autorizaciones por correo con vigencia, aceptación mediante identidad Google verificada y retirada desde WPF. No envía correos.
- Registro explícito de proyectos y asignaciones; permiso efectivo limitado también por el rol global. Administración e historial en transacciones.
- OAuth de Drive independiente con PKCE, cuenta oficial comprobada y tokens cifrados únicamente en el servidor. Exploración, vinculación de proyectos y creación revisada de carpetas; publicación y descarga de parejas CGS/Word mediante document-sync.ts y migración 0005_api_documents.sql (ver ../design/DRIVE_API_1.2.3.md).
- Asistente administrativo de almacenamiento: revisión persistida, raíz única por proyecto, reutilización de carpetas e inicialización de CheatGuys sobre su raíz existente. Creación en lotes de tres pasos con IDs previos, registro de progreso y reanudación sin duplicados. Migración `0004_project_storage.sql`; detalles y comprobaciones en `../design/PROYECTOS_Y_PANEL_1.2.0.md`.
- Comprobación de que existan exactamente dos fundadores distintos, verificados y activos antes de permitir restricciones en el cliente.

`ENFORCE_ACCESS=false` no permite acceso anónimo a esta API. Mantiene pendiente la activación de restricciones en el editor local; los endpoints privados siempre exigen una sesión. El cliente WPF usa esta API desde Cuenta y administración; la biblioteca documental local no se ha convertido en una biblioteca sincronizada.

## Pendiente antes de dar por completada la etapa 2

- Primera identidad fundadora verificada en la base real; falta Ángel. El usuario probará su cuenta después.
- Comprobación integral del panel WPF con cuentas reales y de los permisos antes de activar restricciones documentales.
- Cliente web de Drive creado con autorización y secretos configurados. Consentimiento real concedido por la cuenta oficial y exploración de CHEATGUYS! probada desde WPF. Faltan vinculación documental y sincronización con historial/conflictos.
- Recuperación administrativa preparada y probada localmente; véase `RECUPERACION_ADMINISTRATIVA.md`. No ejecutarla sin autorización específica.
- Política sin conexión y revocación de copias autorizadas.
- No promover staging a producción hasta completar las comprobaciones y contar con aprobación.

No guardar tokens ni credenciales en este repositorio. Las configuraciones locales privadas deben usar `.dev.vars` (ignorado); las remotas deberán usar secretos de Wrangler. La sesión OAuth existente de Wrangler se consulta con `whoami`, sin leer su archivo de credenciales.

La preparación privada del cliente de Drive utiliza `tools/prepare-drive-secrets.py` y produce `.wrangler/drive-secrets.local.json`, excluido de Git. No mostrar su contenido. Los nombres requeridos están declarados en Wrangler; los tipos se generan con `npm run types`. La clave AES debe conservarse: sustituirla sin migración impide descifrar la conexión guardada. `observability.redact_query_string=true` protege los códigos OAuth en URLs registradas.

Google Drive API está habilitada únicamente en `infinity-brothers-script`. La cuenta oficial se añadió como tester, con autorización expresa. La app OAuth sigue en Prueba: sus tokens de renovación de Drive tienen la limitación de siete días descrita por Google. No anunciar acceso permanente de producción ni sincronización completa.

## Administración web

Abre `/admin` en el navegador. El panel permite editar nombres de usuarios y proyectos, cambiar roles y estados, crear proyectos con sus carpetas en el Drive oficial, asignar y retirar permisos, administrar invitaciones y consultar la actividad y el estado de Drive. Los proyectos registrados sin Drive se pueden configurar desde su ficha. Si la creación de carpetas se interrumpe, usa **Reanudar configuración**. Las invitaciones autorizan el acceso al correo indicado durante 30 días. Se comparten manualmente.

La sección **Producción** separa los capítulos, sus solicitudes y la política de Borrador automático por proyecto. El panel también permite renovar la autorización del Drive oficial. Desde Windows, abre **Administración del estudio** y elige **Abrir administración web**. En Android, abre **Mi cuenta** y elige **Administración del estudio**.

En el MCP, solo un administrador con `scripts:write` puede preparar y crear un proyecto. Usa `preview_project_storage`, conserva el identificador del proyecto y llama a `create_project` con el mismo `planId` hasta que el almacenamiento indique `ready`. Si el plan vence después de iniciar el trabajo, llama a la revisión con `resume: true` y el mismo identificador. El servicio usa la plantilla de carpetas del editor.

El acceso reutiliza el cliente web de Google y el retorno OAuth registrado del Worker. Para iniciar sesión con Google, abre la página en el mismo origen HTTPS que recibe ese retorno. `http://localhost:8791/admin` sirve para revisar la interfaz. Las pruebas locales usan Google simulado y una base aislada. La página carga la sesión de la pestaña del navegador y las operaciones se autorizan en el backend.

## Numeración de temporadas

El editor de Windows y el complemento comparten el servicio de [renumeración y recuperación](EPISODE_NUMBERING.md). El despliegue requiere la migración D1 0017 antes de habilitar el nuevo Worker.

## Catálogo de personajes de una producción

Las migraciones aditivas `0018_project_characters.sql` y `0019_project_character_archive.sql` crean perfiles, historial y estado de archivo por proyecto e ID de personaje. Se aplican antes de habilitar el Worker que usa las tablas.

- `GET /v1/projects/{projectId}/catalog/characters` lista ID, nombres y revisión. `after` continúa con el cursor `next`. `id` devuelve una ficha completa. El listado acepta `status=active|archived|all` y `classification`.
- `PUT /v1/projects/{projectId}/catalog/characters` recibe `{expectedRevision, profile}`. REST envía la ficha completa. El MCP `put_project_character` aplica los campos enviados y conserva claves existentes de `ProfileFields`. Un editor con acceso al proyecto puede crear con revisión 0 y actualizar con la revisión vigente. Las colisiones devuelven `409 character_revision_changed`.
- Los bloques de una producción comparten el catálogo mediante `CharacterId`. El MCP reserva las fichas confirmadas de guiones nuevos en el catálogo y conserva los perfiles históricos dentro de los CGS ya publicados.
- Al publicar una pareja nueva, el servidor proyecta fichas explícitas de `Characters` que todavía faltan. El catálogo existente conserva sus revisiones. El reparto preinstalado de CheatGuys!, las voces incidentales y los IDs generados por el importador no se trasladan automáticamente a otra producción.
- `create_script` materializa en la reserva las fichas del mismo proyecto referenciadas por un diálogo o subjetivo que todavía no figuren en el editable. El CGS conserva SchemaVersion 5 y se puede abrir sin consultar el catálogo. Las revisiones completas mantienen sus fichas explícitas y sus bases de edición.
- `recover_project_characters` ofrece recuperación de fichas antiguas desde un CGS publicado. Administración verifica previamente el conjunto de fuentes con `tools/Plan-ProjectCharacterRecovery.mjs` y revisa los resultados sin aplicar. La escritura acepta hasta 100 IDs confirmados del documento y se condiciona al hash publicado. Las fichas existentes quedan intactas.
- `manage_project_characters` organiza el catálogo con `classify`, retira una ficha con `delete` y la vuelve a activar con `restore`. Requiere la revisión vigente y permisos de edición. El borrado es un archivo reversible con historial. Los episodios publicados conservan identidad, perfiles locales y diálogos. Una publicación o recuperación no puede reactivar una ficha archivada.
- Desde MCP 1.13, `put_project_character.dossier` y `updateCharacter.dossier` en las operaciones de un guion editan los campos nativos en forma parcial. `get_script_schema` enumera las claves. `null` retira la versión editable de una sección. `notes` actúa sobre las notas del catálogo o del episodio según la herramienta.
- Las pruebas de integración se ejecutan con `npm run test:integration`. Para este flujo se puede seleccionar el escenario `catalog` pasando la carpeta de evidencia y el escenario después de `--`.

## Herramientas MCP 1.20.0

El catálogo incluye 59 herramientas. Para un maestro Markdown aprobado de un capítulo existente usa `script_outline` con `includeMetadata: true` y luego `import_script_markdown`. La lectura devuelve la identidad y la base de concurrencia. `read_script` admite la misma opción. Ejemplo con los valores de la lectura y un UUID nuevo para la solicitud en el cliente JavaScript.

```js
const args = {
  projectId: outline.projectId, documentId: outline.documentId,
  requestId: crypto.randomUUID(), expectedHash: outline.hash,
  expectedFingerprint: outline.fingerprint,
  expectedWorkflowVersion: outline.workflowVersion ?? undefined,
  sourceFileName: 'ensayo.md', markdown: 'INT. TALLER - DÍA\n\nUna brújula gira.',
  dryRun: true
};
```

La simulación convencional no reserva el UUID. Para evitar una segunda transmisión activa también `reusePreview` y sigue el flujo de confirmación por ID. El servidor admite hasta 900 000 caracteres de entrada, sujeto a los límites de la revisión expandida. Ante ambigüedades, confirma las fichas y completa `speakerMap`. El valor `"incidental"` fuerza un rótulo incidental. Si changeRegistered es verdadero y guardadoDrive es falso, usa `save_script`.

Para JSON, `preview_script_revision` e `import_script_revision` rellenan solo campos omitidos. Conserva SourceFileName, SourceSha256 e IDs conocidos. Para parches, `preview_script_patch` admite `format: "summary"` sin cursor ni offset. Revisa los conteos y advertencias y envía el reviewReceipt con el mismo previewId a `apply_script_patch`. La auditoría detallada con entries permanece disponible hasta la caducidad.

Desde backend ejecuta `npm run check`, `npm test` y `npm run test:integration`. Los ensayos de Markdown usan material sintético y Drive simulado.

### Simulación reutilizable de Markdown

1. Consulta `script_outline` con `includeMetadata: true`. Para simular en `import_script_markdown`, envía el maestro aprobado una sola vez junto con las bases vigentes, `dryRun: true` y `reusePreview: true`. Conserva el `previewId` y revisa conteos, advertencias y hablantes. Esta opción guarda temporalmente el maestro y la conversión en la sala privada durante 30 minutos. Admite cuatro previas activas por cuenta y capítulo.
2. Si hay ambigüedades, confirma las fichas con el autor. Envía a la misma herramienta solo projectId, documentId, previewId, un requestId nuevo, `dryRun: true` y speakerMap. La nueva previa sustituye a la anterior. Revisa su resultado.
3. Con autorización y `readyToImport: true`, confirma enviando solo projectId, documentId, el último previewId y otro requestId UUID. No repitas el Markdown. Si se pierde una respuesta reintenta esa operación con los mismos argumentos y UUID. Ante una previa vencida o cambios del catálogo, documento o workflow, relee y vuelve a simular. Si el registro se completó y falta Drive, usa `save_script`.

Desde backend, la prueba `npm run test:integration -- ../artifacts/mcp-120-markdown-preview` genera la captura sintética de El laboratorio de cobre. Para medir los argumentos y respuestas JSON sin incluir el contexto ni la facturación del modelo ejecuta `uv run --no-project --with tiktoken==0.14.0 python scripts/measure-markdown-tokens.py ../artifacts/mcp-120-markdown-preview/markdown-measure.json`.
