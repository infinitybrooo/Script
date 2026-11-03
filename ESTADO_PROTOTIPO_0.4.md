# Estado 0.4 · 2 de noviembre de 2026

Se reemplaza el flujo de conversión de 0.3: el origen es una fuente de lectura, no un destino automático.

## Cambios

- Word con escenas reconocibles: Guardar como pide un destino explícito para exportar el proyecto .cgs.json. Después se revisan las clasificaciones dudosas; solo al confirmar se crea el archivo. Cancelar destino o revisión no guarda un proyecto parcial. No se generan editables, respaldos ni bloqueos en la carpeta de origen.
- Personajes fuera del catálogo, parlamentos huérfanos, encabezados inferidos y textos que podrían ser diálogo/acotación pasan por una ventana de revisión. El usuario elige la función; diálogo exige un personaje existente o uno nuevo. La fuente original y su huella se conservan.
- Se reconocen encabezados de escena numerados y los INT./EXT./I/E. habituales sin números. No toda convención de guion está cubierta. Un Word común o con tablas/imágenes pasa al visor de lectura.
- Visor de DOCX, DOC, DOCM, DOT, DOTX, DOTM, RTF y ODT mediante copia temporal y LibreOffice, representado en PDF mediante WebView2. TXT/MD/MARKDOWN como texto literal de solo lectura; PDF mediante el lector integrado. No se ejecutan macros ni HTML del texto. Los formatos protegidos, corruptos o no compatibles pueden fallar de forma explícita.
- Barra Archivo, Editar, Ver, Insertar, Guion, Herramientas y Ayuda. Comandos de guardar, copiar/cortar/pegar, seleccionar, deshacer/rehacer, buscar/reemplazar, insertar tipos de bloque, gestionar escenas, visualización y Drive. Atajos mostrados y documentados. Buscar/reemplazar trabaja en el texto de los bloques y se puede deshacer.
- Las funciones anteriores de pestañas, fichas, estadísticas, escenas, exportaciones, vistas, icono y carpeta de Drive permanecen. Abrir un proyecto ya convertido se hace con su .cgs.json; abrir el Word inicia una conversión nueva con destino elegido.

## Verificación

153 comprobaciones automatizadas aprobadas: 59 de modelo/importación/búsqueda/persistencia/contrato HTTP simulado; 24 de apertura/visor/menús; 32 de funciones previas adaptadas al nuevo flujo; 22 de capítulo/pestañas/OAuth local; 16 de integración del editor. Las cuatro suites de interfaz se ejecutaron sobre el portable Windows-0.4 publicado. Compilación sin advertencias ni errores.

La suite de apertura utiliza adaptadores controlados para elegir destino y clasificar, y motores reales para convertir/visualizar. Comprueba cancelación sin escritura, carpeta fuente sin archivos auxiliares, huellas intactas, clasificación de desconocidos/huérfanos, visor sin crear proyecto de guion y operaciones de menú. DOCX con tabla se representó en el lector real; DOC/DOCM/DOT/DOTX/DOTM/RTF/ODT se generaron y volvieron a representar a PDF. TXT y MD se abrieron como lectura literal. Las muestras DOCM/DOTM no incluyen macros; la ejecución de macros permanece desactivada.

CheatStart! completo conserva 62 escenas y 716 intervenciones. El DOCX exportado conserva los 2520 párrafos del cuerpo, incluidos saltos y tabulaciones. El Markdown conserva las 62 secciones y el texto del cuerpo completo con sus saltos. PDF de 82 páginas Carta sin páginas vacías ni caracteres fuera de página en la comprobación automática. No se afirma revisión visual página por página del Word/PDF del capítulo.

Capturas: revisión de clasificación, visor TXT/MD, menús/editor y página del lector PDF de un Word con tabla. La página PDF se capturó mediante la API de WebView2; las capturas WPF por sí solas no contienen la superficie nativa del navegador.

Fuente original de CheatStart!: SHA-256 `19C379F1DB80BE1CE20DA1A7B0F509122B30C174A870D1B06F31487CF420B602`, obtenida anteriormente del Drive conectado. Los archivos sincronizados bajo sources no se modificaron.

Evidencia: outputs/cheatguys-script/verification-0.4/core-checks.txt y carpetas release-opening, release-features, release-chapter, release-editor. Informes: opening-checks.txt, feature-checks.txt, chapter-checks.txt, ui-checks.txt, export-checks.json y markdown-checks.json. Los informes de intentos intermedios fallidos no forman parte del paquete entregado.

## Dependencias y límites

El visor de documentos Word necesita LibreOffice y Microsoft Edge WebView2 Runtime instalados, disponibles en el equipo de prueba. No se incluyen los motores completos en el ZIP. No se garantiza fidelidad idéntica con Microsoft Word ni compatibilidad universal con todos sus formatos históricos o documentos cifrados. TXT/MD no requieren esos motores para leer texto. No se verificó una impresión física.

La subida real de cambios a Drive continúa pendiente de prueba con la cuenta del usuario; solo se verifican guardado y cambios externos locales. El programa no actualiza el Word de origen al editar el proyecto. Las fichas son datos T1 disponibles con enlace a la fuente completa. Persisten los límites de tipografía japonesa/emojis en PDF, paginación idéntica entre motores, colaboración simultánea y pruebas en otros equipos/escalas DPI. El catálogo completo de funciones sigue siendo el plan, no una lista de funciones terminadas.

Referencias técnicas consultadas:

- https://help.libreoffice.org/latest/en-GB/text/shared/guide/start_parameters.html?System=WIN
- https://help.libreoffice.org/latest/en-US/text/shared/guide/pdf_params.html
- https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2environment.createasync
- https://raw.githubusercontent.com/LibreOffice/core/master/officecfg/registry/schema/org/openoffice/Office/Writer.xcs
