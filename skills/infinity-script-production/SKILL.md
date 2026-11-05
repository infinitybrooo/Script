---
name: infinity-script-production
description: Crear o revisar guiones de Infinity Brothers y entregar una pareja editable .cgs.json y Word en la carpeta de producción de la temporada, conservando identificadores compatibles con Script Editor. Usar en Codex y Work para guiones; no para fichas, biblias, índices o informes.
---

# Guiones de producción

Entrega siempre dos archivos del mismo guion: `.cgs.json` compatible con Script Editor y `.docx` para leer desde el teléfono. Usa el mismo nombre base con DocumentId en ambos. No confundas una ruta local o un enlace de descarga temporal con una entrega en Drive.

## Destino e identidad

Descubre la producción y la temporada en el Drive conectado. Dentro de la temporada usa la subcarpeta exacta **Guiones editables**; reutilízala si existe. No publiques en las carpetas Word originales. No asumas que dos carpetas CHEATGUYS! son la misma: verifica IDs y cuenta conectada. Actualmente el editor usa la carpeta compartida 1KFABia0Om9Ki0iJDPVS_6dsP2J4PaV1x; la cuenta oficial tiene otra copia distinta. No cambiar de una a otra sin indicación del usuario.

En Windows consulta `%LOCALAPPDATA%/InfinityBrothersScriptEditor/production-folders.json` para los destinos configurados. El ProjectId actual de CheatGuys es c4ea7001-11f1-4111-8111-000000000001. Para otra producción descubre su ProjectId, no reutilices este.

Al revisar conserva `Id` (DocumentId), Scene.Id y ScriptBlock.Id. Genera UUID nuevos solo para documentos, escenas o bloques nuevos. Usa `Identity.ProjectId`, `Identity.Season`, `Identity.Episode` y `Identity.Category` (Episode, Minisode, Special, Unnumbered o Film). Una renombrada no cambia la identidad. No declares un informe, borrador vacío, variante antigua o compilado duplicado como episodio principal.

## Formato editable

Lee `references/ejemplo.cgs.json` para la forma mínima válida; los UUID y el texto son ejemplos que debes sustituir. SchemaVersion=5. La identidad del archivo está en `Id`, no en un campo inventado DocumentId. Mantén IDs únicos dentro del documento. Los elementos son escenas con Heading y bloques con Kind, Text y, para diálogo, CharacterId, Mode y Parenthetical. Usa los IDs de personajes del catálogo de la producción; no atribuyas texto ambiguo a personajes por inferencia. Consérvalo como Imported y señala la revisión. Usa modalidades y recursos narrativos documentados por la producción. Si existe SourceLines en un bloque editado, actualízalo o elimínalo para no exportar el texto anterior.

En Codex Windows puedes validar con ProjectCodec/ProjectStore del repositorio work/cheatguys-script. En Work genera JSON con la misma estructura y valida UUID, pertenencia, escenas, bloques y enums antes de subir. No inventes campos para simular compatibilidad. Mantén el canon y la aprobación narrativa del autor.

## Word y entrega

Para un editable existente utiliza ScriptExport.Docx cuando esté disponible. En Work utiliza la herramienta de documentos disponible para Word: carta, Courier 12, encabezados de escena, personaje, parlamento y acotación diferenciados, respetando la maquetación de producción. Revisa la salida visual; no anuncies verificación visual que no hiciste.

Sube AMBOS archivos al destino de Drive y lee de vuelta sus metadatos (ID, nombre y padre). En una actualización conserva los IDs de Drive y revisa cambios remotos antes de reemplazar. Si falta acceso, entrega ambos archivos descargables y di que la subida está pendiente; no la declares completada. No necesitas pedir otra autorización para subir al destino ya solicitado por el usuario.

El programa Windows descubre automáticamente los .cgs.json con ProjectId correcto en las carpetas configuradas al volver a Inicio y genera el Word al cerrar el guion. Su escritura automática usa Google Drive para escritorio: sin conexión queda pendiente de sincronización, no es una confirmación de nube ni colaboración en tiempo real. Los Word originales, referencias y versiones archivadas no se deben sobrescribir.
