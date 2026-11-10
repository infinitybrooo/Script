# Recursos y resolución de bloques — Windows 1.4.3 / Android 0.2.5

- Al abrir un editable, se detecta texto importado sin función y diálogo/subjetiva sin personaje asignado. El asistente conserva el texto y los UUID. Resolver después conserva pendientes; en Windows conserva las decisiones ya confirmadas. No se reclasifican acciones conocidas por comenzar con signos de interrogación.
- Recursos de subjetiva, HUD, pantalla y objeto usan etiquetas fuera del cuerpo editable, borde y fondo. La vista continua de Windows no exige escribir cierres como contenido.
- La asignación explícita limpia SourceLines antiguos del bloque; Word, PDF y Markdown se generan desde su función. Las subjetivas nuevas generan SUBJETIVA DE personaje y REGRESO A LA ESCENA. Se conservan SourceLines de importaciones heredadas que todavía no hayan sido reclasificadas: no se reescribieron guiones de producción.
- Android muestra menú por bloque para subir, bajar, duplicar y eliminar. La duplicación crea UUID nuevo; eliminar requiere confirmación y permite deshacer. Resolver pendientes también está en Herramientas → Revisar.
- La revisión de apertura espera la conexión compartida cuando está disponible; Windows evita aplicar una revisión si el documento cambió durante el asistente.

Verificación ejecutada: 116 comprobaciones del núcleo, 69 del cliente, 68 del servidor, TypeScript sin errores y nueve comprobaciones de acceso de Windows. Compilaciones Release de Windows y Android correctas. Firma original de Android y alineación de 16 KB comprobadas. No se comprobó la nueva interfaz en el teléfono físico ni en un emulador durante esta entrega.

Windows 1.4.3 actualizado en la instalación existente. Worker independiente desplegado como 30564ad3-d6a1-4d57-9b03-935baa4b720e. El estado OTA se acredita con publish-result.json y ota-verification.json en outputs/cheatguys-script/android-private-0.2.5, fuera de Git.
