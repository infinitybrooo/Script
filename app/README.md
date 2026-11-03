# CheatGuys Script 0.8

Editor nativo Windows x64, instalado por usuario mediante `CheatGuys-Script-0.8-Setup.exe`. Incluye .NET 10, accesos de Inicio/escritorio y desinstalador. El instalador no tiene firma digital.

La corrección de campos de texto, el selector RGB/HEX y la agrupación nativa del elenco se documentan en `../design/CORRECCIONES_0.8.md`. El tipo se puede ajustar en Editar datos, conservando la referencia original.

La revisión actual de fichas y navegación se documenta en `../design/FICHAS_Y_NAVEGACION_0.7.md`; la base de escritura, en `../design/ENTREGA_REDISENO_0.6.md`. La escritura continua funciona entre los elementos de una escena. Enter continúa, Mayús+Enter conserva un salto interno, Tab cambia el tipo y Ctrl+Mayús+P busca comandos. Personajes abre en voz, personalidad y actuación; cada apartado se edita por separado. Sus cambios pertenecen inicialmente al proyecto activo y no sustituyen la Biblia incorporada. Los proyectos nuevos usan esquema 5; se leen también los esquemas 1–4.

## Abrir documentos y convertir guiones

- Abrir un Word no lo edita ni genera un proyecto junto a él automáticamente.
- Si se detecta formato de guion, aparece Guardar como para elegir dónde exportar el proyecto .cgs.json. Puedes cancelar sin crear archivos. El destino inicial es tu carpeta de trabajo elegida o Documentos.
- Antes de guardar, los textos dudosos pasan por una revisión: se muestran la escena y el texto original. Debes indicar si corresponden a diálogo, acción, texto visible, acotación, encabezado de personaje, nota o texto sin clasificar. Un diálogo exige elegir un personaje o escribir uno nuevo. Cancelar la revisión no guarda un proyecto parcial.
- Se reconocen escenas numeradas de CheatGuys y encabezados INT./EXT./I/E. sin números. La detección no interpreta cualquier convención de guion. Los textos no reconocidos se conservan para revisión.
- Si el documento no contiene escenas reconocibles, se abre como visor de solo lectura. Los documentos con tablas o imágenes también se envían al visor para evitar perder su composición al convertirlos a bloques.
- Para continuar un trabajo ya convertido, abre su .cgs.json. Abrir el Word de nuevo inicia otra conversión con destino explícito; nunca recupera ni sobrescribe automáticamente un proyecto previo.
- El proyecto convertido es el archivo editable. El Word de origen permanece intacto. Exportar permite generar DOCX, PDF, CSV o Markdown actualizados en el destino que elijas.

## Visor

Formatos admitidos en el selector: DOCX, DOC, DOCM, DOT, DOTX, DOTM, RTF, ODT, MD, MARKDOWN, TXT y PDF. TXT/MD se muestran como texto literal, con selección y zoom; no se ejecuta su HTML. El visor no ofrece guardar cambios en la fuente.

Para representar documentos Word se necesita LibreOffice instalado. El PDF se muestra con Microsoft Edge WebView2 Runtime. Ambos están instalados en el equipo donde se verificó esta entrega; no se incluyen dentro del ZIP. El lector utiliza copias y un perfil temporal propio, sin ejecutar macros ni actualizar vínculos. La fuente no recibe archivos auxiliares. La composición de LibreOffice puede diferir de Microsoft Word. Documentos cifrados, dañados o formatos no compatibles muestran un error; no se garantiza compatibilidad universal con todos los formatos históricos de Word.

En el visor Word/PDF puedes buscar y cambiar zoom desde la barra del lector, imprimir o exportar una copia PDF. Para TXT/MD se puede seleccionar/copiar e imprimir; la exportación PDF directa está desactivada, pudiendo usar una impresora PDF desde Imprimir. No se verificó una impresión física.

Dependencias oficiales:

- LibreOffice: https://www.libreoffice.org/download/download-libreoffice/
- Microsoft Edge WebView2 Runtime: https://developer.microsoft.com/microsoft-edge/webview2/

## Barra superior y comandos

Archivo: inicio, nuevo, abrir, guardar proyecto, guardar copia, exportar, vista previa e impresión y cerrar pestaña.

Editar: deshacer, rehacer, cortar, copiar, pegar, seleccionar todo y buscar/reemplazar. La búsqueda recorre el texto de los bloques de todas las escenas y permite distinguir mayúsculas. Un doble clic lleva al resultado. Reemplazar todas es una operación que se puede deshacer; no está limitado a los 5000 resultados que muestra la lista. No modifica automáticamente encabezados de escena, nombres de personajes ni acotaciones por separado.

Ver: bloques editables, lectura de la escena activa, estructura completa, zoom y fuente de visualización. Insertar: bloque, escena, diálogo, acción, HUD, subjetividad y demás tipos. Insertar un tipo añade un bloque, sin transformar el seleccionado. Guion: fusionar, eliminar, mover escenas, fichas y conteos. Herramientas: carpeta de Drive, resolver cambios externos y comandos.

Atajos:

- Ctrl+N: nuevo; Ctrl+O: abrir; Ctrl+S: guardar; Ctrl+W: cerrar pestaña; Ctrl+Tab: cambiar pestaña.
- Alt+Inicio: inicio. Ctrl+Inicio conserva su función habitual de navegación en el campo de texto.
- Ctrl+Z: deshacer; Ctrl+Y / Ctrl+Mayús+Z: rehacer.
- Ctrl+X/C/V: cortar/copiar/pegar; Ctrl+A: seleccionar texto.
- Ctrl+F / Ctrl+H: buscar y reemplazar; Ctrl+Enter: añadir bloque.
- Ctrl++ / Ctrl+−: zoom; Ctrl+0: restablecer al 100 %.

## Funciones conservadas

Inicio y recientes; pestañas con historiales independientes; editor por bloques; elenco de 30 registros T1 y personajes locales; fichas buscables con reglas disponibles y enlace a fuentes; conteos por personaje/modalidad; fusionar intervalos de escenas, eliminar y mover con numeración recalculada y deshacer; interfaz oscura, icono propio, tres vistas, zoom 60–180 % y cinco fuentes de pantalla. Las preferencias visuales no alteran la tipografía de exportación.

Los borradores, preferencias y recientes están en %LOCALAPPDATA%\CheatGuysScript\Prototype. Cada guardado conserva la revisión anterior como .bak. Los .lock impiden otra ventana local escribiendo en el mismo proyecto; no son un bloqueo entre equipos.

## Drive

Elige una carpeta sincronizada por Drive para escritorio y úsala como destino en Guardar como al convertir un Word. También puedes crear una copia del proyecto activo allí desde Google Drive. El programa guarda el .cgs.json y Drive sincroniza su carpeta. El Word de origen no se actualiza al editar el proyecto.

La detección de cambios externos recarga proyectos limpios o pide resolver cuando hay edición pendiente. Antes de cargar una versión externa, conserva una recuperación local. El estado real de subida se consulta en Drive para escritorio. Se probaron cambios locales simulados, no una propagación real entre cuentas/equipos. OAuth sigue como opción avanzada pendiente de credenciales. No hay colaboración simultánea garantizada.

## Exportaciones y límites

DOCX/PDF: Carta, Courier 12, margen izquierdo 1.5 pulgadas y demás márgenes 1 pulgada, portada y numeración del cuerpo. Markdown para IA: metadatos, estado del borrador, escenas, texto literal, recursos, estadísticas y referencias disponibles; notas editoriales excluidas. No reimporta cambios de IA automáticamente ni convierte un borrador en canon.

Las fichas incorporan los datos T1 disponibles, no todas las biografías ni todas las temporadas. La segmentación de palabras es alfanumérica y no lingüística para japonés. Quedan pendientes cobertura completa de japonés/emojis en PDF, paginación idéntica entre vista WPF/Word/PDF y validación en otros equipos/escalas DPI. El catálogo de 114 funciones continúa como alcance planificado.

## Desarrollo y evidencia

Ver ESTADO_PROTOTIPO_0.4.md y Verificacion. SDK .NET 10 en Windows:

    dotnet build app/CheatGuys.Script.csproj -c Release
    dotnet run --project app/Tests/CheatGuys.Script.Tests.csproj -c Release
    dotnet publish app/CheatGuys.Script.csproj -c Release -r win-x64 --self-contained true -o Windows-0.4

Modos de prueba: --verify-opening DOCX DIRECTORIO, --verify-features DOCX DIRECTORIO, --verify-chapter DOCX DIRECTORIO y --ui-self-test DIRECTORIO. Usar directorios nuevos y comprobar los informes; el código de salida por sí solo no demuestra éxito. Las pruebas de apertura eligen destinos y clasificaciones mediante adaptadores controlados, y ejecutan los motores reales de lectura. Las ventanas de prueba evitan tomar el foco al mostrarse.
