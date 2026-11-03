# Plan del programa de guiones de CheatGuys

Versión 0.5 · 2 de noviembre de 2026

Estado: propuesta de producto y diseño. Plataforma confirmada por Ramón: Windows primero. Nombre de trabajo: CheatGuys Script; pendiente de nombre definitivo. Este documento no aprueba cambios de canon ni modifica fuentes de Drive.

## Objetivo

Crear una aplicación de escritorio para escribir, organizar y revisar guiones de CheatGuys con una interfaz atractiva y cómoda durante sesiones largas. Debe aplicar sus estándares de formato, conservar la voz de cada personaje por etapa y facilitar decisiones con fuentes verificables. El autor conserva el control creativo.

El producto debe sentirse como un estudio de escritura propio: navegación clara, identidad violeta y detalles de arcade discretos. La página de guion conserva su aspecto editorial y sus medidas reales al exportar. La interfaz puede cambiar de tema sin cambiar el formato del documento.

El [catálogo integral de funcionalidades](CATALOGO_FUNCIONAL.md) define el alcance profesional completo y sus prioridades de desarrollo. Amplía este plan sin afirmar que las funciones estén implementadas. Las especificaciones de escritura y Drive conservan sus definiciones detalladas. La composición Estudio es la referencia actualmente seleccionada durante la exploración visual; los ajustes de espaciado no modifican medidas de impresión.

## Base documental

Fuentes consultadas en Drive en esta conversación:

- [T1, estándar e índice](https://docs.google.com/document/d/1byXVz3QbzMkwb64WXEVCBODy4KzSrRQD/edit).
- [T2, estándar e índice](https://docs.google.com/document/d/18bky6KBlz_ztDYtfM2iUGSOnT2j55bJ3/edit).
- [T3, estándar e índice](https://docs.google.com/document/d/1rNds5ogCsHPhOva3p2HnUbRAKz3-cda1/edit).
- [Estándar audiovisual v01](https://docs.google.com/document/d/1k6EeWx9maP1A0fCBStnlp9WTpmJwjZqQF7TRYJZSwk4/edit).
- [Bitácora v12](https://docs.google.com/document/d/1e_Pz2ojUdVH32gteLwp9SkKi-CU-4OuN7Mq7kZPJ7lE/edit).
- [Revisión de comedia y voces](https://docs.google.com/document/d/1EnumhQ5nIBzpivqYvZ2Ggqucxpuimhmk/edit).
- [Revisión editorial T4, capítulos 01–10](https://drive.google.com/file/d/1W9WTTPjZLGvJcZMavGuo5ukq7KJDUFmn/view).

Las fuentes no tienen el mismo alcance ni estado de aprobación. Los registros históricos describen revisiones pasadas; una fecha nueva no convierte automáticamente una propuesta en canon. El programa deberá registrar autoridad, versión, alcance temporal y aprobación de cada regla. El índice parcial de T4 y su revisión posterior reflejan cortes distintos; no deben mezclarse como si describieran el mismo estado.

## Dirección visual propuesta

Concepto: estudio editorial contemporáneo con identidad CheatGuys.

- Violeta como acento principal; neutrales cálidos en modo claro y grafito con matiz violeta en modo oscuro. Los colores exactos de esta propuesta son de interfaz, no colores canónicos de personajes.
- Tipografía de interfaz limpia y legible, preferentemente la del sistema. Courier en el guion. Identidad expresiva concentrada en marca, selección y portada del proyecto.
- Hoja de escritura dominante, espacio generoso, bordes suaves, iconos consistentes y jerarquía de texto clara.
- Detalles arcade pequeños: marcador de escena activa, identidad tipográfica y un motivo geométrico discreto. Sin efectos CRT sobre la lectura ni audio automático.
- Transiciones breves al abrir paneles; respetar movimiento reducido. Colores y etiquetas juntos para los estados.
- Temas claro y oscuro, zoom, paneles plegables y modo concentración. La vista clara de producción se mantiene disponible aunque la interfaz sea oscura.
- Controles visibles al navegar con teclado; nombres accesibles; contraste objetivo WCAG AA, escalado de Windows y alto contraste contemplados.

La maqueta adjunta explora composición y navegación. Su contenido de muestra es una plantilla, no una escena ni una nueva regla de canon. No acredita medidas finales de impresión.

Alternativas para decidir: Estudio (editor con navegación e inspector laterales), Folio (hoja central con herramientas bajo demanda) y Producción (escenas e informes más visibles). Sus diferencias son de organización, además de apariencia. El [plan de interfaz, exportación y Drive](INTERFAZ_EXPORTACION_DRIVE.md) detalla alcance y condiciones de sincronización.

## Pantallas y navegación

### Biblioteca de proyectos

Proyectos recientes con nombre, ubicación y fecha real de edición. Crear, abrir y restaurar una copia. Acceso directo a continuar el último guion. Sin indicadores ficticios de calidad o progreso creativo.

### Espacio de escritura

Barra superior: proyecto, temporada, episodio, estado del documento y acciones de revisión/exportación. El estado de guardado distingue guardando, guardado y error real.

Navegador izquierdo plegable: episodios y minisodios en su orden aprobado; debajo, escenas del episodio. Los códigos editoriales se conservan aunque no sean consecutivos. Mover una escena será una operación explícita con actualización de referencias revisable.

Centro: guion con selector de tipo de bloque y atajos de escritura. Entrada de texto fluida, selección, copiar/pegar y deshacer/rehacer antes de añadir asistencia avanzada. Dos vistas del mismo contenido: escritura continua y previsualización paginada de producción.

Inspector derecho plegable: pestañas Contexto, Revisión e Historial. Contexto muestra reglas de etapa y fuentes; Revisión presenta incidencias vinculadas al bloque; Historial conserva versiones y decisiones. Solo un panel de detalle activo para proteger el espacio de escritura.

Modo concentración: oculta navegador e inspector, mantiene documento y acceso claro para salir. El cambio no altera el guion.

### Biblia y reglas

Consulta de personajes, lugares y estándares. Cada registro identifica fuente, etapa y estado. Una contradicción muestra ambos antecedentes y permite registrar la decisión del autor sin borrar el historial.

### Preparación de entrega

Vista de portada, perfil de formato, alcance de exportación y pendientes. Previsualización de páginas y resultado real de generación. Las notas editoriales se exportan separadamente cuando se soliciten.

## Reglas que se convierten en funciones

### Formato comprobable

- Carta vertical; márgenes 1.5 pulgadas a la izquierda y 1 en los otros lados.
- Familia Courier; cuerpo de 12 puntos, portada de 18 y encabezado de 10 según estándares T1–T3.
- Sangrías de diálogo de 1 pulgada a la izquierda y 1.5 a la derecha, respecto al área de texto. Nombre y acotación son bloques propios; sus medidas exactas adicionales se extraerán de los DOCX de referencia, pues la guía no las cuantifica todas.
- Encabezados de escena en mayúsculas y negrita; acción al margen y transiciones a la derecha.
- Numeración del cuerpo desde 1 después de portada; evitar separar nombre, acotación y primera línea de parlamento al pasar de página. El comportamiento de parlamentos largos necesita una prueba de maquetación antes de fijar el motor.
- Perfiles versionados: T1–T3 indican interlineado sencillo; el registro T4 describe 12 puntos y separación de 6 puntos en acciones y diálogos. No se impondrá una interpretación única sin cotejar sus documentos.
- Estilos de salida: Scene, Action, Character, Dialogue, Parenthetical, Transition, ScreenHeader, VisibleLabel, VisibleText y ScreenEnd. CoverInfo cuando corresponda.

### Bloques audiovisuales

Tipos propios para HUD, inserto de pantalla, inserto de objeto, rótulo, texto visible, sonido, recurso subjetivo, montaje y recuerdo. Asistentes insertan etiquetas y cierres del perfil activo sin generar hechos narrativos.

La estructura admite acciones y diálogos intermedios dentro de un recurso. El cierre de un bloque no provoca por sí solo una desaparición gráfica. La voz se registra expresamente; no se deduce de que algo sea pensamiento, mensaje o texto visible.

T3 conserva HUD DE AKANE - SOBREIMPRESIÓN SUBJETIVA. Los perfiles previos admiten sus etiquetas documentadas, incluido pantalla completa cuando la escena lo establece. No se reemplazarán automáticamente todas las variantes por una sola.

### Revisión narrativa asistida

Las reglas de voz consideran temporada, interlocutor y situación. El HUD es privado, sigue la conciencia de Akane y sus cifras no prueban intenciones ajenas. El conocimiento de los personajes depende de lo presenciado, leído u oído.

Separar tres tipos de hallazgo:

1. Formato verificable: cierre faltante, bloque vacío o etiqueta incorrecta. Puede ofrecer arreglo explícito.
2. Posible contradicción: fecha, objeto, conocimiento o relación incompatible con una fuente aplicable. Requiere revisar evidencia.
3. Observación editorial: repetición, voz o explicación excesiva. Es una sugerencia contextual, nunca una prohibición automática.

Cada hallazgo muestra ubicación, motivo, fuente, vigencia y propuesta. Permite aceptar, descartar o dejar pendiente. Las excepciones se guardan con alcance específico; no desactivan la regla en todo el proyecto.

La revisión no retira conversaciones profundas por etiquetarlas genéricamente como moralina, no añade chistes obligatorios y no recorta por número de páginas. Una revisión técnica no equivale a aprobación narrativa.

## Primera versión utilizable

Incluye:

- Crear y abrir proyectos locales; temporadas, episodios, minisodios y escenas.
- Editor por bloques, navegación con teclado, deshacer/rehacer y portapapeles.
- Búsqueda y reemplazo con vista previa y alcance, corrector español con diccionario del proyecto, marcadores y notas editoriales separadas.
- Elenco incorporado de CheatGuys, selección/autocompletado de personaje, alias y ficha de voz según etapa.
- Plantillas de diálogo, acción, subjetividad, HUD de Akane e insertos, con estructura audiovisual preservada.
- Conteo por personaje y por guion: parlamentos, palabras habladas y escenas con diálogo; desglose separado de canto, pensamiento audible y mensajes escritos.
- Vista de parlamentos de un personaje con navegación al contexto y recálculo tras cada edición confirmada.
- Temas claro/oscuro, concentración, paneles plegables y zoom.
- Guardado automático, copias recuperables y restauración comprobada.
- Perfiles documentados de formato y plantillas audiovisuales.
- Consulta local de fuentes importadas y hallazgos técnicos básicos.
- Exportación editable a DOCX y PDF con pruebas de conservación y revisión visual.
- Vista previa e impresión, gestión básica de escenas y guardado de borradores identificables.
- Exportación de paquete recuperable del proyecto e informe de diálogos en CSV.
- Conexión propia de la aplicación a Google Drive, elección de destino, subida y recuperación manual de instantáneas verificadas; publicación conjunta identificable de Word/PDF.

La primera versión se considera completa solo cuando exportar y recuperar archivos funciona. Incluye respaldo y recuperación manual desde Drive. La sincronización automática entre equipos, el retorno de cambios de Word/Google Docs, la IA generativa y la colaboración simultánea se desarrollarán por etapas diferenciadas. La consulta de fuentes y edición local no necesitan conexión.

Después del núcleo utilizable, el catálogo contempla escaletas y tarjetas, diálogo simultáneo, variantes, comparación de borradores, informes ampliados, continuidad estructurada, lectura en voz alta y herramientas de producción. Se incluyen en la visión completa y se implementan según las prioridades P1–P3 del catálogo.

## Arquitectura propuesta para Windows

Dirección inicial evaluada: C# y WinUI 3. La prueba 0.1 se implementó en C# y WPF, nativo Windows, para evaluar escritura por bloques y los controles de documentos/impresión disponibles. La selección para el producto completo se revisará con los resultados de guiones extensos y paginación; la implementación de prueba no acredita por sí sola todo el editor profesional.

Implementación actual: TextBox nativos por bloque, JSON estructurado con guardado transaccional y copia anterior, generador OOXML para DOCX, MigraDoc/PDFsharp para PDF y FlowDocument para previsualización exploratoria. La vista FlowDocument no es idéntica al motor final de exportación. SQLite y paquete completo siguen como decisiones pendientes. Ver [estado del prototipo](ESTADO_PROTOTIPO_0.1.md).

Separación en presentación, modelo de guion, reglas, persistencia e importación/exportación. La interfaz no decide el canon ni contiene el único ejemplar del contenido. El motor de formato y las reglas deben poder probarse sin abrir la ventana.

Persistencia propuesta: base SQLite por proyecto con guardado transaccional. Copias portátiles versionadas mediante un paquete que contiene un manifiesto, el guion estructurado, reglas y fuentes autorizadas. La extensión del paquete se decidirá antes de implementar y no se presentará aún como formato existente.

Objetos principales:

- Proyecto, temporada y entrega: identidad, orden de lectura, tipo y estado de aprobación.
- Escena: ID interno estable, código editorial visible, encabezado y bloques.
- Bloque: ID, tipo, texto, personaje/modalidad cuando corresponda y pertenencia a un recurso audiovisual.
- Personaje: ID estable, nombre, alias aprobados, presentación en guion, fuentes y reglas por etapa; independiente de cuántas veces aparece en el documento.
- Parlamento: ID estable que agrupa texto y acotaciones de una intervención; independiente de párrafos visuales y saltos de página.
- Fuente y regla: origen, versión, fecha, alcance, autoridad y estado.
- Hallazgo y decisión: bloques afectados, evidencia, propuesta, resolución e historial.

El ID interno no cambia al renumerar una escena. Los números U#### identifican las fuentes cuando corresponda; no se reinterpretan automáticamente como escenas.

Importación posterior de DOCX: trabajar sobre una copia, conservar el original e identificar estilos y párrafos. Los casos ambiguos pasan a una bandeja de revisión; no se aprueba una importación porque simplemente terminó de extraerse texto.

## Etapas y condiciones de avance

### Etapa A · Especificación y diseño

Entregar este plan, una maqueta navegable y un registro inicial de reglas con fuentes. Decidir composición visual y cotejar medidas todavía no cuantificadas con DOCX reales. Registrar qué reglas tienen alcance de temporada y cuáles son generales.

La [especificación de elenco, plantillas y estadísticas](FUNCIONES_DE_ESCRITURA.md) amplía esta planificación con referencias profesionales, comportamiento de teclado y reglas verificables de conteo. Estas funciones forman parte de la primera versión, sin depender de IA generativa.

### Etapa B · Prueba técnica de escritura y salida

Probar el editor nativo con un episodio representativo y un guion largo. Verificar español, caracteres japoneses, emojis, letras, selección, deshacer y salto de página. Producir DOCX/PDF de prueba con una sola fuente estructurada. Revisar portadas, sangrías, bloques extensos y glifos. Esta prueba decide el componente de edición antes de desarrollar todo el producto.

Probar también selección de personajes, alias, secuencia de teclado y conteo estable al insertar acotaciones, cambiar modalidad, deshacer, paginar y reabrir el guion.

### Etapa C · Aplicación local

Implementar biblioteca, editor, organización, temas, concentración, guardado y restauración. Prueba de cierre inesperado: recuperar la última transacción confirmada sin corromper el proyecto; informar con claridad cualquier texto no guardado. Implementar controles de error y ubicación de copias.

### Etapa D · Reglas y entrega

Añadir perfiles, recursos audiovisuales, revisión técnica y consulta de fuentes. Terminar exportación y preparar instalador de Windows. Aprobar la versión con casos reales de T1–T4, sin asumir que la maqueta acredita fidelidad de impresión.

Incluir autenticación propia para Drive y la prueba de subir, verificar y restaurar una instantánea. Probar reintento de carga, pérdida de conexión, cambio de cuenta y versiones divergentes antes de añadir sincronización automática. El conector de Drive de este chat no es la autenticación de la futura aplicación.

### Etapa E · Asistencia opcional

Describir escena → propuesta de guion; diálogos iniciales → propuesta de continuación; revisión contextual con evidencia. El autor ve y decide los cambios. Elegir proveedor, costes y contexto que se enviará antes de activar servicios externos. La edición local sigue disponible si el servicio falla.

No se asignan fechas ficticias: el esfuerzo de editor, importación y paginación se estimará después de la prueba técnica.

## Criterios de aceptación

- La escritura conserva texto, signos, japonés, emojis y modalidades audiovisuales al guardar y reabrir.
- El elenco está disponible antes del primer diálogo. Los alias del mismo personaje no duplican sus estadísticas y los personajes sin intervención no aparecen como hablantes.
- El conteo sigue las definiciones de FUNCIONES_DE_ESCRITURA.md y es independiente del ancho de ventana, zoom y paginación. Cada cifra permite localizar los parlamentos que la componen.
- El contenido exportado a DOCX/PDF coincide con el modelo de guion; las diferencias de presentación se inspeccionan visualmente.
- El PDF usa medidas del perfil y no contiene recortes ni páginas vacías accidentales. No se certifica por extracción textual solamente.
- Los códigos editoriales y minisodios conservan el orden definido. Renumerar no rompe enlaces internos.
- Los avisos narrativos siempre muestran fuente y requieren una decisión; aceptar formato no aprueba canon.
- Proyecto, escritura y consulta de fuentes funcionan sin internet.
- Se puede abrir una copia recuperable después de un fallo simulado.
- La UI permite completar las acciones principales con teclado y se verifica a 100%, 150% y 200% de escala de Windows. En ventanas estrechas, los paneles se recogen sin tapar el editor.
- Prueba de rendimiento con un episodio extenso y proyecto de varias temporadas; acordar un umbral medible sobre el equipo de destino tras establecer su configuración.

## Decisiones pendientes

Nombre definitivo; aprobación de dirección visual; versión mínima de Windows y equipo objetivo; medidas no cuantificadas de nombre/acotaciones; componente de edición y motor DOCX/PDF; archivos que se usarán como corpus de validación; prioridad de importación masiva; IA local/remota y eventual sincronización.

Siguiente paso propuesto: revisar la maqueta y convertir el estándar en un registro de reglas versionado; después ejecutar la prueba técnica del editor y la exportación.
