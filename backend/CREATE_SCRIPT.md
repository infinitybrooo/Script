# Crear guiones desde el complemento

`create_script` incorpora un capítulo nuevo mediante el mismo almacenamiento oficial y el historial nativo del editor. Requiere una cuenta autorizada, permiso de edición sobre el proyecto y el alcance OAuth `scripts:write`.

## Entrada

```json
{
  "projectId": "UUID del proyecto autorizado",
  "requestId": "UUID nuevo de la operación",
  "scriptJson": "JSON completo del documento nativo con SchemaVersion 5"
}
```

`scriptJson` es una cadena JSON, limitada a 1.800.000 bytes UTF-8 y 32 niveles de profundidad. Debe contener la identidad del proyecto, título, temporada, episodio, categoría, escenas y bloques. Las referencias de personaje deben resolverse dentro de su catálogo `Characters`; esta operación no inventa ni importa automáticamente la biblia del proyecto.

Se conservan los identificadores proporcionados y se generan los ausentes. Los UUID deben estar en su representación canónica en minúsculas y ser distintos del UUID vacío. Se reutiliza la validación de revisiones importadas para tipos de bloque, modalidades, referencias y estructura nativa. La creación sin Word de origen admite procedencia nula.

## Duplicados y reintentos

La migración `0013_script_creations.sql` reserva de manera atómica documento y combinación proyecto/temporada/categoría/episodio. La comparación de episodios elimina espacios extremos, equipara números con ceros iniciales y normaliza mayúsculas ASCII. También protege las publicaciones nativas que compitan por una identidad reservada. La renumeración publicada actualiza la reserva del documento.

Conservar el mismo `requestId` y contenido en los reintentos devuelve el mismo documento, incluidos sus IDs generados. El orden de las propiedades y el espacio de formato del JSON no cambian la identidad de la solicitud. Reutilizar el UUID con otra cuenta o contenido devuelve `operation_id_reused`; una identidad de episodio ocupada devuelve `script_identity_exists`.

## Historial y Drive

La reserva conserva el documento, la cuenta autorizada y la fecha. ScriptRoom registra una sola intervención de creación con procedencia `ChatGPT Work · creación de guion`. Reejecutar la operación no reemplaza las ediciones posteriores de la sala.

El capítulo queda disponible en `studio_episodes` y `read_script` aunque Drive falle. Se reutiliza la publicación existente del par `.cgs.json` y `.docx` en el destino oficial configurado del proyecto, con verificación de ambos archivos y control de concurrencia.

El resultado incluye `documentId`, `hash`, `fingerprint`, `editable`, `word`, `guardadoDrive` y `requestId`. Si la publicación falla, devuelve `changeRegistered: true`, `guardadoDrive: false` y la indicación de ejecutar `save_script` con el mismo documento. No debe iniciarse otra creación. Hasta completar la publicación, los enlaces de Drive son nulos.

## Verificación

- TypeScript: `npm --prefix backend run check`.
- 74 pruebas unitarias aprobadas, incluidas validaciones, reservas concurrentes e interacción con publicación nativa.
- 18 comprobaciones de integración workerd aprobadas, incluidas biblioteca/lectura, historial, reintentos, duplicados concurrentes y recuperación tras fallar la subida del segundo archivo.
- Desplegado en el Worker independiente `infinity-script-api-staging`; catálogo MCP 1.2.0 con ocho herramientas. La llamada anónima a creación devuelve 401.
- La comprobación remota conservó los 83 documentos existentes y cero registros de creación nuevos. No se incorporaron capítulos de prueba al proyecto real.

Si ChatGPT mantiene el catálogo anterior, actualizar las herramientas de Infinity Script antes de usar `create_script`.
