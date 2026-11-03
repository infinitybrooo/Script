# Estado 0.3 · 2 de noviembre de 2026

Implementación nativa Windows x64, WPF/.NET 10. Cambios solicitados: Inicio, fichas de personajes, carpeta de Drive, Markdown para IA, operaciones de escenas, icono y herramientas de visualización.

## Entregado

- Inicio con abiertos, recientes, abrir Word/proyecto, guion nuevo y elección de carpeta de trabajo. Pestañas conservan documentos e historiales independientes.
- Fichas buscables de los 30 registros T1 existentes y personajes locales de importación: nombre, regla de voz disponible, conteos del guion y fuente. No se inventan biografías; se enlaza a las fichas completas de Drive.
- Abrir Word genera un editable estable junto al archivo, recuperado en aperturas posteriores. El Word permanece intacto. Si cambió después, se informa sin sobrescribir el editable.
- Ventana sencilla de carpeta de Drive sin OAuth, copia del editable a esa carpeta y continuidad de edición sobre la copia. Preferencia para guiones nuevos. Detección de cambios externos cada tres segundos, recarga si está limpio, bloqueo de escritura si hay conflicto y recuperación local antes de elegir la versión externa.
- Exportación .md para IA con metadatos, estado del borrador, escenas, texto literal, recursos técnicos, participación y reglas/fuentes disponibles. Notas editoriales excluidas. Sin reimportación automática desde IA.
- Eliminar, mover y fusionar intervalos consecutivos de escenas, con deshacer. Opción de conservar encabezados secundarios como acciones. Numeración dinámica, incluidos encabezados importados, en interfaz, DOCX/PDF/MD.
- Vistas de bloques editables, lectura de la escena activa y estructura completa. Zoom 60–180 % y cinco fuentes de visualización, con preferencias recordadas. No alteran la tipografía de exportación.
- Icono propio con siete tamaños (16 a 256 píxeles), incrustado en ejecutable y ventanas. Dibujado con formas vectoriales propias; fuente del generador incluida en tools/IconBuilder.

## Evidencia

Fuente del capítulo: CheatGuys_T1_E01_CheatStart.docx, descargado anteriormente del Drive conectado. SHA-256 `19C379F1DB80BE1CE20DA1A7B0F509122B30C174A870D1B06F31487CF420B602`. No se modificó el original.

- Compilación sin advertencias ni errores.
- 50 comprobaciones de modelo, persistencia, exportación MD, operaciones de escenas, guardado con huella y contrato HTTP de Drive simulado.
- 32 comprobaciones de funciones 0.3 con el capítulo completo, más 22 de capítulo/pestañas/OAuth local y 16 de integración del editor. Las tres suites de interfaz se ejecutaron sobre Windows-0.3/CheatGuys.Script.exe: 120 comprobaciones en total.
- CheatStart! completo: 62 escenas, 716 intervenciones habladas y 2520 párrafos de cuerpo. Akane 303, Rika 215, Reiko 170, agrupando variantes de voz/etapa.
- DOCX exportado: comparación independiente de los 2520 párrafos, incluidos saltos internos y tabulaciones. Markdown: sus 62 secciones recuperan el texto del cuerpo completo, incluidos los saltos internos.
- PDF: 82 páginas Carta, sin páginas vacías ni caracteres fuera de los límites físicos. No se afirma revisión visual página por página del Word/PDF.
- Capturas de Inicio, personajes, editor, lectura, estructura, fusión, conflicto y carpeta de Drive. Revisión adicional de la aplicación nativa en este equipo.

Evidencias locales: outputs/cheatguys-script/verification-0.3/core-checks.txt, final-features/feature-checks.txt, final-chapter/chapter-checks.txt, final-editor/ui-checks.txt, final-chapter/export-checks.json y final-features/markdown-checks.json. Los PNG son capturas del contenido real de ventanas WPF, no maquetas.

## Límites

La prueba de carpeta sincronizada usa cambios locales simulados. No se conectó una cuenta real ni se comprobó la propagación por Google Drive para escritorio; su estado de subida se consulta en esa aplicación. La comparación de huellas y la detección de cambios ayudan a conservar versiones, pero no sustituyen un sistema de colaboración simultánea ni eliminan todas las carreras entre clientes de sincronización.

El Word original no se actualiza al editar el proyecto: se exporta un Word nuevo cuando se necesita. Google Docs nativos requieren descarga a DOCX. La importación rechaza tablas/imágenes y documentos sin escenas reconocibles. Las fichas incorporadas contienen datos T1 disponibles, no el archivo completo de biografías. Lectura continua muestra la escena activa; Estructura incluye todas. No hay garantía de paginación idéntica entre vista WPF, Word y PDF ni cobertura total de japonés/emojis. Faltan pruebas en otros equipos y escalas DPI, instalador y firma. El catálogo de 114 funciones sigue siendo el plan, no un inventario de funciones terminadas.
