# Drive API — 1.2.3

## Destino y almacenamiento

Proyecto c4ea7001-11f1-4111-8111-000000000001. Raíz oficial de CHEATGUYS!: 1UYBuzfhs_XOYcD370S3_0bsxVC7iWsWN, cuenta infinitybrooothers@gmail.com. La copia personal anterior se conserva, pero no se utiliza para publicar guiones.

Producción Script Editor / Temporada NN / Guiones editables / DocumentId__hash16 / contiene DocumentId.cgs.json y DocumentId.docx. Cada revisión es una pareja nueva e inmutable; D1 señala la última pareja completa. Este árbol independiente evita las carpetas de temporada duplicadas de los originales.

La caché local se configura en production-folders.json, Mode=api. Los archivos bajo ProductionCache y Library/api-cache son caché de trabajo; G: y Drive para escritorio no intervienen. Los 15 materiales/variantes conservan sus vínculos antiguos, separados de los guiones.

## Flujo

- Al cerrar pestaña o aplicación, SaveSession conserva el editable local; SaveProductionCopy genera Word y publica ambos mediante StudioAccount.PublishDocument.
- El servidor verifica sesión, permisos, manifiesto de identidad, límites y SHA-256. Los clientes validan el esquema completo del CGS antes de publicar y después de descargar. El servidor almacena el cuerpo opaco para mantenerse dentro del presupuesto de CPU gratuito.
- Un registro de intento conserva IDs de Drive antes de subir. Si falla el Word, el editable no se publica como pareja completa. Los reintentos reutilizan IDs y comprueban tamaño/MD5 de archivos parciales existentes.
- D1 actualiza el manifiesto solo tras confirmar ambos archivos. La misma huella es idempotente. Las escrituras requieren el hash base; una versión obsoleta devuelve 409 y conserva la copia local.
- Al iniciar, ReconcileApiProduction reintenta pendientes y descarga versiones registradas. Verifica hash e identidad; nunca sustituye una versión local modificada por otra remota distinta.
- Sin internet la caché sigue disponible. Si no puede confirmar la subida, se impide cerrar el guion y queda marcador pending para reintentar. Inicio → Sincronización permite reintentar y resolver conflictos eligiendo local o Drive, con respaldo de ambas copias.

## API y módulos

GET /v1/projects lista proyectos autorizados; GET /v1/projects/{id}/documents; POST /v1/projects/{id}/documents/{DocumentId}; GET /v1/projects/{id}/documents/{DocumentId}/cgs o /word, con hash esperado opcional.

app/ApiProduction.cs: publicación, caché, descarga, auditoría. app/ApiSyncWindow.cs: reintento y resolución con respaldo. app/ProductionCopies.cs: Word y cierre. app/MainWindow.xaml.cs: arranque. app/Core/StudioCatalog.cs: estado. backend/src/document-sync.ts: permisos, arrendamientos, versiones y Drive. Migración 0005_api_documents.sql aplicada únicamente a infinity-script-staging. Backup previo ignorado por Git en .wrangler/backups.

## Límites actuales

5 MiB por archivo, 12 MiB por solicitud; usuarios autenticados y permisos por proyecto. No hay edición simultánea ni CRDT, sincronización continua entre equipos, limpieza de versiones, sincronización de fichas/carátulas. La descarga se realiza al iniciar o desde Sincronización; los documentos abiertos se conservan. La publicación muestra progreso cancelable. Los proyectos registrados con raíz de Drive lista obtienen caché automática separada; los proyectos locales no se publican. La organización de revisiones utiliza Producción Script Editor dentro de la raíz elegida.

La aplicación OAuth sigue en Testing y puede requerir renovar autorización de Drive. No se activaron facturación ni recursos de la página pública. ENFORCE_ACCESS continúa desactivado para la aplicación local; los endpoints privados siempre verifican sesión y permisos. Ángel y Ramón ya completaron el inicio; ambos fundadores están verificados en el servidor.

Los archivos que Work suba directamente con un conector de Drive no se registran solos en el manifiesto. La skill entrega una pareja compatible y exige publicación por el backend o incorporación desde el editor, sin prometer integración inexistente.
