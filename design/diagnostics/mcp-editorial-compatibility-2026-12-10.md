# Compatibilidad editorial de Infinity Script MCP 1.9.1

## Causas

El constructor de parches comprobaba todos los diálogos contra `Characters` del documento. La comprobación rechazaba tanto los IDs válidos del elenco de CHEATGUYS! como referencias incompletas de una importación anterior. Una sola referencia que faltara bastaba para impedir un cambio independiente.

La edición estructural exigía retirar `SourceLines` en cada bloque Word afectado. La edición de texto las borraba incluso cuando podía conservar el encabezado del hablante, la acotación y el estilo. El exportador Word usa esas líneas cuando existen, por lo que dejarlas intactas tras cambiar el contenido también podía exportar texto anterior.

La entrada del MCP interpretaba `format: "entries"` como una consulta de una previa existente. Ahora acepta ese formato al crear la previa con operaciones y bases vigentes. Devuelve la primera página, el ID y el cursor en la misma respuesta. La consulta posterior exige el ID y conserva el requisito de revisar todas las páginas y presentar el recibo final.

## Cambios

- El mismo índice resuelve fichas locales, el elenco de proyecto y los IDs de Biblia Maestra incluidos en `app/Characters.json`. Respeta los alias registrados inequívocos y las variantes compatibles de IDs prefijados. Un ID `imported:` sin ficha necesita evidencia comprobable del importador en el propio guion. El importador nativo deriva su ID de una huella del nombre que figura en la indicación del hablante. Un prefijo por sí solo carece de valor probatorio.
- La validación compara los errores por bloque y por propiedades relacionadas antes y después. Las inconsistencias heredadas que persisten aparecen como advertencias con conteos y ejemplos. Una referencia nueva inválida, un alias que redirige implícitamente un parlamento o la pérdida de la única evidencia de un hablante bloquean el parche. Las colisiones de IDs de escena o bloque impiden resolver los anclajes con seguridad.
- Tanto las ediciones de texto como las estructurales actualizan los párrafos de origen que pueden localizar de forma inequívoca. Conservan las líneas compatibles. Si el texto y el formato ya no se pueden reconciliar, generan la salida desde las propiedades editadas y guardan la representación anterior completa. Los cambios de texto nuevos se consultan con `get_script_history` por ID y en páginas. Conservan el mismo autor y el mismo recibo durable que el cambio compartido.
- `validate_script` agrupa referencias locales, globales, de Biblia, heredadas y ausentes. Añade ejemplos acotados de ubicación, hallazgos de importación y orientación de reparación. Conserva `jsonFragment` y permite `format: "entries"`. `manage_script_characters` muestra el origen de las fichas y limita sus escrituras a fichas locales. La generación de Word resuelve el nombre del hablante en el mismo registro.
- El parche conserva los permisos, los hashes, el fingerprint, la comprobación del flujo editorial y el registro atómico en la sala. Una publicación fallida se recupera con `save_script`. Repetir la aplicación con el mismo `requestId` consulta el recibo durable y evita otra escritura editorial.

## Pruebas

El recorrido de aceptación usa D1 y Durable Objects locales bajo workerd, con Drive simulado. Reproduce nueve fichas locales, los IDs canónicos indicados en el informe de CheatSigned!, IDs de Biblia, un alias, un ID heredado reproducible y una referencia ausente. También incluye avisos de importación suficientes para probar varias páginas de diagnóstico.

Se probó la edición de un parlamento global con líneas de origen Word, el retiro de un bloque redundante, la fusión consecutiva, la separación de una acción incrustada, la inserción con un hablante de Biblia y el cambio de acotación. Se comprobó la conservación de los IDs de fichas, escenas y bloques supervivientes. Un parche de 126 operaciones pasó por la revisión paginada desde la primera respuesta. Se rechazaron la aplicación prematura, el recibo ausente y una referencia nueva inventada.

La prueba indujo un error en la publicación posterior al registro. Confirmó el estado pendiente, repitió el mismo ID sin nuevas subidas y recuperó la publicación con `save_script`. Verificó la huella del CGS descargado, los párrafos del Word y un solo asiento con el autor correcto. Las suites previas cubren el flujo editorial, los conflictos de base, la pérdida de respuesta y la recuperación de la pareja de Drive.

Pasaron 120 pruebas automatizadas, TypeScript y el empaquetado del Worker en seco.

Comandos desde `backend`

```sh
npm run types
npm run check
npm test
npm run test:integration -- /tmp/infinity-editorial-results
```

## Alcance pendiente

Las fichas que solo existen en un catálogo local de Windows siguen fuera del alcance del servidor. El catálogo externo disponible en este cambio es el del proyecto CHEATGUYS! versionado en el repositorio. Otras producciones pueden resolver sus fichas locales y sus referencias verificables del importador. La sincronización de catálogos de otros equipos requiere una fuente compartida autorizada.

La validación funcional se hizo sobre copias sintéticas y Drive simulado. La prueba de aceptación editorial sobre una copia autorizada de CheatSigned! queda pendiente del despliegue revisado. La versión incluye cambios en el catálogo MCP. Después de desplegar el Worker, hay que refrescar las acciones de ChatGPT y Work para usar los parámetros nuevos.
