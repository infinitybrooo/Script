---
name: infinity-script-production
description: Crear o revisar guiones de Infinity Brothers y entregar una pareja editable .cgs.json y Word en la carpeta de producción de la temporada, conservando identificadores compatibles con Script Editor. Usar en Codex y Work para guiones; no para fichas, biblias, índices o informes.
---

# Guiones de producción

Entrega siempre dos archivos del mismo guion: `.cgs.json` compatible con Script Editor y `.docx` para leer desde el teléfono. Usa el mismo nombre base con DocumentId en ambos. No confundas una ruta local o un enlace de descarga temporal con una entrega en Drive.

## Destino e identidad

El destino de CheatGuys es exclusivamente el Drive oficial de infinitybrooothers@gmail.com, raíz 1UYBuzfhs_XOYcD370S3_0bsxVC7iWsWN. La antigua raíz 1KFABia0Om9Ki0iJDPVS_6dsP2J4PaV1x corresponde a otra copia y no es destino de producción. Verifica cuenta e ID; si el conector solo accede al Drive personal, deja pendiente la publicación en vez de sustituir el destino. No sobrescribas Word originales.

En Windows consulta `%LOCALAPPDATA%/InfinityBrothersScriptEditor/production-folders.json` para los destinos configurados. El ProjectId actual de CheatGuys es c4ea7001-11f1-4111-8111-000000000001. Para otra producción descubre su ProjectId, no reutilices este.

Al revisar conserva `Id` (DocumentId), Scene.Id y ScriptBlock.Id. Genera UUID nuevos solo para documentos, escenas o bloques nuevos. Usa `Identity.ProjectId`, `Identity.Season`, `Identity.Episode` y `Identity.Category` (Episode, Minisode, Special, Unnumbered o Film). Una renombrada no cambia la identidad. No declares un informe, borrador vacío, variante antigua o compilado duplicado como episodio principal.

## Formato editable

Lee `references/ejemplo.cgs.json` para la forma mínima válida; los UUID y el texto son ejemplos que debes sustituir. SchemaVersion=5. La identidad del archivo está en `Id`, no en un campo inventado DocumentId. Mantén IDs únicos dentro del documento. Los elementos son escenas con Heading y bloques con Kind, Text y, para diálogo, CharacterId, Mode y Parenthetical. Usa los IDs de personajes del catálogo de la producción; no atribuyas texto ambiguo a personajes por inferencia. Consérvalo como Imported y señala la revisión. Usa modalidades y recursos narrativos documentados por la producción. Si existe SourceLines en un bloque editado, actualízalo o elimínalo para no exportar el texto anterior.

En Codex Windows puedes validar con ProjectCodec/ProjectStore del repositorio work/cheatguys-script. En Work genera JSON con la misma estructura y valida UUID, pertenencia, escenas, bloques y enums antes de subir. No inventes campos para simular compatibilidad. Mantén el canon y la aprobación narrativa del autor.

## Word y entrega

Para un editable existente utiliza ScriptExport.Docx cuando esté disponible. En Work utiliza la herramienta de documentos disponible para Word: carta, Courier 12, encabezados de escena, personaje, parlamento y acotación diferenciados, respetando la maquetación de producción. Revisa la salida visual; no anuncies verificación visual que no hiciste.

Publica AMBOS archivos por la API autenticada del editor, que registra DocumentId, ProjectId y hash en su manifiesto. La ruta es CHEATGUYS! / Producción Script Editor / Temporada NN / Guiones editables / DocumentId__hash16 /. Cada revisión conserva la pareja anterior. Para actualizar usa el hash confirmado como base; un conflicto requiere revisión, no forzar reemplazo. La confirmación exige respuesta de publicación y lectura posterior de metadatos o descarga.

En Codex Windows incorpora el editable a la biblioteca del proyecto y usa el guardado del programa; su conexión usa la cuenta oficial del servidor, aunque el administrador inicie sesión con Ramón. Nunca extraigas tokens del almacén protegido ni uses G: para simular publicación. Al cerrar se genera Word y se confirma la pareja por API. Si la subida falla, se conserva la caché y el programa impide cerrar ese guion hasta resolverla.

En Work genera y valida la misma pareja. Si hay una herramienta autenticada del backend del editor, úsala para publicar y registrar el manifiesto. Un conector Drive ordinario no registra por sí solo un guion en el manifiesto: no prometas descubrimiento automático por subir un JSON suelto. Si esa herramienta todavía no está disponible, entrega ambos descargables para incorporación desde el editor y declara pendiente la publicación. No solicites ni copies credenciales del usuario.

Al iniciar, el programa recupera por API los guiones registrados para el proyecto, verifica identidad y hash y conserva cambios locales en conflicto. Es sincronización de archivos, no colaboración simultánea. Las referencias y versiones archivadas no se convierten en episodios.
