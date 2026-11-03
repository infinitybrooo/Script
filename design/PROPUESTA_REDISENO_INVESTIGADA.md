# Propuesta de rediseño de CheatGuys Script

Estado: investigación y planificación; no es una implementación aprobada. Fecha: 2 de noviembre de 2026. La aplicación instalada permanece sin cambios. Esta propuesta reemplaza la dirección visual del prototipo 0.5 para su siguiente revisión; conserva los requisitos funcionales aceptados.

## 1. Decisión de producto

Diseñar un estudio de escritura editorial: el guion ocupa el centro, la estructura permite orientarse y los personajes aportan contexto cuando se consulta. El punto de partida será el acto de escribir y revisar escenas. La arquitectura visual debe reducir el trabajo de administrar controles.

La limpieza se medirá por jerarquía, facilidad para encontrar herramientas, continuidad de lectura y acciones necesarias para completar tareas. Una pantalla vacía con funciones difíciles de encontrar tampoco cumple este objetivo.

El rediseño tendrá cuatro espacios: Guion, Estructura, Personajes y Referencias. Inicio administra archivos. Importar y Exportar son flujos acotados. Los ajustes y reportes especializados se abren bajo demanda. Habrá una dirección visual principal y una variante de densidad para comparar; no tres productos diferentes que obliguen a elegir sin evidencia.

## 2. Investigación y alcance de las conclusiones

Se consultaron documentación y material visual oficiales. Se inspeccionaron los diagramas de las disposiciones Simplified y Classic de WriterDuet. No se instalaron ni probaron directamente Final Draft, Fade In o Scrivener durante esta investigación; sus comportamientos se describen según sus fuentes. Las recomendaciones para CheatGuys son decisiones de diseño propuestas, no resultados de un estudio de usabilidad ya realizado.

| Referencia | Patrón documentado | Aplicación propuesta |
|---|---|---|
| Final Draft | Navegación/planificación y Focus Mode que retira paneles. | Separar escritura y planificación; conservar una salida evidente de Concentración. |
| Fade In | Formato que cambia al escribir, autocompletado y navegador de escenas. | Escribir desde el teclado; contexto semántico dentro del documento. |
| WriterDuet | Disposiciones configurables, pestañas y paneles plegables. | Un espacio predeterminado sobrio y paneles que se recuerdan. |
| Scrivener | Editor, organización y un inspector contextual; tarjetas con sinopsis. | Separar estructura y consulta del contenido que se está escribiendo. |
| Microsoft / Fluent | Navegación consistente, jerarquía tipográfica y comandos contextuales. | Componentes coherentes, legibles y adaptables a Windows. |
| Nielsen Norman Group | Opciones esenciales primero y especializadas al solicitarlas. | Evitar que todos los ajustes ocupen simultáneamente la pantalla. |

Fuentes: [Final Draft](https://www.finaldraft.com/products/features/), [Focus Mode](https://kb.finaldraft.com/hc/en-us/articles/15573805633684-Does-Final-Draft-have-a-distraction-free-view-or-Focus-Mode), [Fade In](https://www.fadeinpro.com/page.pl?content=features), [WriterDuet: disposiciones y diagramas](https://www.writerduet.com/article/183-display-layouts), [personalización](https://www.writerduet.com/article/185-customize-your-workspace), [Scrivener: inspector](https://www.literatureandlatte.com/blog/get-to-know-the-scrivener-inspector), [tarjetas](https://www.literatureandlatte.com/blog/organize-your-scrivener-project-with-the-corkboard), [navegación Windows](https://learn.microsoft.com/windows/apps/design/basics/navigation-basics), [tipografía Fluent](https://fluent2.microsoft.design/typography/), [comandos contextuales](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/collection-commanding), [divulgación progresiva](https://www.nngroup.com/articles/progressive-disclosure/).

De WriterDuet se adopta el principio de paneles plegables y documento dominante. Su disposición Classic contiene numerosas herramientas y no es el objetivo de densidad de este rediseño. De Scrivener se toma la separación entre organización, contenido e inspector; no su aspecto de archivador como identidad visual literal.

## 3. Diagnóstico del prototipo a partir de las capturas del usuario

| Problema observado | Consecuencia | Sustitución propuesta |
|---|---|---|
| Marca grande, menús, pestañas, título, dos barras de controles y avisos antes del texto. | El trabajo empieza demasiado abajo. | Cabecera compacta y metadatos del episodio en Propiedades. |
| Cada acción o parlamento aparece dentro de un cuadro. | Se percibe un formulario y se fragmenta la lectura. | Documento continuo con elementos semánticos internos. |
| Selección de tipo/personaje/modalidad siempre visible. | Hay que administrar controles al redactar. | Tipo actual compacto, autocompletado y herramientas según contexto. |
| Menús con bordes gruesos alrededor de cada fila. | Ruido y poca jerarquía entre grupos. | Una superficie, grupos por separadores e interacción consistente. |
| Inspector con párrafos extensos, incluso al no escribir diálogo. | Información poco pertinente y espacio ocupado. | Inspector cerrado por defecto y resumen contextual al consultarlo. |
| Ficha canónica y ficha editable muestran grandes textos similares. | Difícil distinguir consulta y modificación. | Lectura estructurada, edición explícita y procedencia visible. |
| Varias áreas de desplazamiento dentro de una misma ficha. | Se pierde la posición y aparecen barreras a la lectura. | Una región principal de desplazamiento; pestañas por contenido. |
| Botones aislados para subir, quitar, editar y asignar imagen/color. | La acción principal de la ficha no es evidente. | Cabecera de identidad y un menú contextual para la referencia visual. |

Las capturas no permiten atribuir todo problema a DPI ni declarar mediciones exactas de contraste. Esos puntos requieren pruebas posteriores en la aplicación real.

## 4. Estructura general

### Inicio

Una biblioteca de trabajo con la sección Continuar y una lista de recientes. Mostrar nombre, temporada/episodio si existen, ubicación legible y última edición real. Alternativa de tarjetas para reconocer portadas; no inventar porcentajes de avance o datos de actividad.

Acciones principales: Nuevo guion y Abrir. La importación se explica al seleccionar un documento, no como un párrafo permanente. La ubicación completa aparece en detalles o al solicitarla. Estado vacío con un mensaje corto y esas dos acciones.

### Ventana de proyecto

- Barra de título de Windows compacta.
- Menú convencional: Archivo, Editar, Guion, Ver, Herramientas y Ayuda. Los comandos no pierden acceso por teclado.
- Fila de pestañas de archivos: nombre, cambio pendiente y cierre. Al existir muchos, ofrecer listado; no reducir títulos hasta hacerlos indistinguibles.
- Una barra de trabajo: Guion / Estructura / Personajes / Referencias, más las acciones pertinentes del espacio activo. Exportar será la acción destacada en el guion.
- Cuerpo de trabajo y estado discreto al pie: guardado local, ubicación accesible y zoom. Drive tendrá su propio detalle de estado, sin afirmar una subida que no se ha verificado.

El título del episodio, temporada y autores se modifican desde Propiedades del guion. El documento conserva su título en la pestaña, sin repetirlo como un encabezado gigante encima de cada escena.

## 5. Espacio Guion

### Documento

La superficie central presenta texto continuo con sangrías, nombres y encabezados de guion. No habrá un borde por cada bloque. La selección del elemento activo tendrá una indicación sutil en el margen y las herramientas relevantes podrán abrirse desde el teclado o un menú contextual.

Debe poder seleccionarse y copiarse texto atravesando varios parlamentos; desplazarse con cursores; usar inicio/fin de documento; pegar un fragmento conservando el contenido; y deshacer una edición sin saltos inesperados de foco. Estas capacidades forman parte del rediseño del editor, no de la decoración.

Escritura predeterminada: ancho editorial continuo y tema oscuro. La vista de producción mostrará composición de página cuando corresponda. Si la paginación de pantalla todavía difiere del exportador, se identificará como aproximada; no se dibujarán páginas decorativas para prometer una coincidencia inexistente.

### Entrada de guion

- Enter crea el siguiente elemento según el contexto. Tab permite cambiar de tipo o aceptar una sugerencia según el foco.
- Al comenzar un nombre de personaje, aparecen coincidencias con nombre, color e imagen pequeña cuando exista; no se insertará un nombre automáticamente por una coincidencia ambigua.
- V.O., O.S., acotación y otras modalidades se seleccionan en el contexto del diálogo.
- HUD, subjetividad y textos visibles se insertan como recursos completos. Sus límites se ven con etiquetas discretas al enfocarlos y se conservan en el modelo y en la entrega.
- El cambio de tipo de un elemento existente se distingue de insertar un elemento nuevo.
- Los atajos completos y la alternativa con ratón estarán documentados. Se comprobarán con español, japonés y composición IME antes de cerrar la especificación.

Las reglas exactas Enter/Tab por tipo se documentarán en una tabla de estados antes de programar. No se asumirá que la transición estándar cubre todos los recursos de CheatGuys.

### Navegación y contexto

Escenas: panel izquierdo plegable, con búsqueda, número, encabezado abreviado y estado de selección. Mover, fusionar y eliminar se agrupan en su menú contextual. Una herramienta Eliminar no quedará expuesta permanentemente junto al texto.

Inspector derecho: cerrado inicialmente. Al solicitarlo, muestra Personaje, Continuidad o Comentarios según la selección. Para un personaje: identidad, etapa, tres o cuatro datos documentados relevantes, enlace a ficha completa y participación. El resumen tendrá vínculo a su fuente y no inventará reglas o diagnósticos.

Concentración retira paneles y controles secundarios. Esc restaura la disposición previa. Los colores de personaje serán marcas laterales y acentos de identidad, nunca el único medio de reconocer quién habla.

## 6. Espacio Estructura

Vista de tarjetas de escenas con número, encabezado y sinopsis si existe. Una escena sin sinopsis se presenta como tal; no se genera un resumen narrativo ficticio para llenar una tarjeta.

Se puede seleccionar un intervalo, moverlo o fusionarlo. Antes de fusionar se muestran el intervalo y qué ocurrirá con los encabezados secundarios. La numeración se deriva de la estructura; deshacer restaura también el orden y la selección. Se conserva la posibilidad de operar por teclado.

No se llenará esta pantalla con reportes de personajes ni datos de exportación. El conteo detallado tiene su propia consulta dentro de Guion/Herramientas.

## 7. Espacio Personajes

### Explorar

Galería o lista con retrato/miniatura cuando exista, nombre y color de énfasis. Búsqueda identificable y filtros de etapa/participación documentados. Sin imagen: iniciales y una silueta neutra de interfaz; no se generará un retrato canónico ni se reservará una zona vacía de gran tamaño.

### Leer una ficha

Cabecera: imagen, nombre, nombre de diálogo, color y Editar. Debajo, pestañas: Resumen, Personalidad y voz, Relaciones, Continuidad, Referencias.

El contenido se presenta con subtítulos, datos breves y párrafos legibles. La sección larga de la biblia se conserva como documento fuente consultable. No se duplica todo el texto en otro campo editable debajo. Una única región principal maneja el desplazamiento del contenido visible.

Los datos conservan etapa y procedencia: edad inicial, cambio posterior y pendiente no se mezclan. Cuando la extracción no pueda separar un dato con confianza, se conserva la referencia sin rellenar un campo por inferencia.

### Editar

Editar abre un modo explícito para la sección elegida. Mostrar únicamente campos relacionados con esa tarea y una barra estable con Guardar cambios y Cancelar. Cambiar de personaje con cambios pendientes exige resolverlos; nunca se descartan silenciosamente.

Distinguir Aplicar a este guion de Actualizar biblioteca, con destino visible. La fuente de Drive permanece como referencia; una edición de trabajo no se presenta como actualización automática del canon.

Imagen: interacción sobre el retrato con Reemplazar, Ajustar encuadre y Quitar. Se propone encuadre no destructivo y una previsualización, sin deformar la imagen. Elegir color desde una muestra con paleta y valor opcional; mostrar una vista previa breve de cómo se distinguirá el diálogo antes de guardar.

La imagen, el color y los campos editables tendrán tratamiento de diseño común; no tres herramientas independientes colocadas donde haya espacio.

## 8. Importar, visualizar y exportar

Word con estructura de guion: Fuente y destino → Revisión → Confirmar conversión. Antes de avanzar se indica qué se ha reconocido. En revisión, fuente y clasificación tienen contexto vecino, progreso y acceso al original. La función y el personaje se preguntan cuando sean necesarios. Se puede guardar una conversión solo tras resolver o aceptar explícitamente los pendientes.

La selección del destino se pide al abrir una fuente reconocida como guion y se confirma al terminar. Cancelar no crea archivos. Se mantiene este requisito aceptado; el prototipo probará su claridad sin repetir el diálogo de archivo.

Documento común: abre un visor identificado como Solo lectura. No recibe herramientas que parezcan modificar el Word. Convertir a proyecto será una acción explícita cuando sea aplicable. No se crearán archivos en el origen automáticamente.

Exportar: formato, alcance y destino primero. Opciones avanzadas plegables. Perfil de guion y revisión visibles. Tras completar, Abrir archivo y Abrir carpeta. Guardado local, exportación y sincronización se comunican como operaciones distintas.

## 9. Sistema visual propuesto

Dirección: editorial contemporánea con identidad CheatGuys discreta. Tema oscuro grafito; acento violeta reservado a selección, foco y acciones principales. Colores de personajes subordinados al contenido. Evitar saturar todas las superficies con azul o violeta.

Valores iniciales a validar en maqueta, no especificaciones canónicas:

- Fondo #141518; panel #1C1D22; superficie de lectura #222329; texto #ECECF1; texto secundario #A7A8B2; acento #B79AF7. Contraste pendiente de medición por combinación/estado.
- Interfaz Segoe UI/Segoe UI Variable: cuerpo 14–16 DIP, etiquetas de apoyo 12–13 DIP, títulos 22–28 DIP. Courier o alternativa aprobada en el guion; la fuente de pantalla no modifica la salida.
- Espaciado sobre una escala de 4: 4, 8, 12, 16, 24 y 32 DIP. Separaciones por alineación y espacio, con bordes solo donde ayudan.
- Una familia de iconos vectoriales, peso y tamaño coherentes. Nombres accesibles, texto o ayudas para acciones poco obvias. Nada importante dependerá solo de pasar el ratón.
- Botones primario, secundario y de texto con funciones distintas. Destructivos dentro del contexto y con recuperación clara. Evitar bordear cada opción del menú.
- Foco de teclado, hover, pulsado, seleccionado, desactivado, error y cambios pendientes diseñados desde el principio.
- Animación breve y opcional; respetar reducción de movimiento y alto contraste. El confort de lectura tiene prioridad sobre materiales decorativos.

La jerarquía tipográfica y el sistema de comandos se apoyan en [Fluent](https://fluent2.microsoft.design/typography/) y en la [guía de menús de Windows](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/menus-and-context-menus). La paleta y las medidas específicas anteriores son propuestas propias.

## 10. Adaptación a ventanas y DPI

Dimensionar en DIP, no solo en píxeles físicos. Por ejemplo, 1366 píxeles al 125 % ofrecen aproximadamente 1093 DIP horizontales: no caben una página editorial completa y dos paneles amplios simultáneamente.

- Desde aproximadamente 1600 DIP: admitir escenas y contexto acoplados si el usuario los solicita.
- Entre 1280 y 1599 DIP: escenas plegables; contexto cerrado por defecto y abierto bajo demanda.
- Entre 960 y 1279 DIP: priorizar documento; navegación/contexto como panel temporal o espacio de consulta. No reducir toda la aplicación para hacer caber columnas.
- Controles secundarios pasan a Más opciones; los comandos principales conservan nombre y acceso por teclado.
- El ajuste al ancho y el zoom del guion no cambian la escala de menús y botones.

Son rangos de partida. Se validarán con el ancho mínimo del documento y los controles, no con una captura aislada. Referencias: [guía Windows](https://github.com/MicrosoftDocs/windows-dev-docs/blob/docs/hub/apps/get-started/best-practices.md) y [DPI/DIP](https://github.com/MicrosoftDocs/win32/blob/docs/desktop-src/LearnWin32/dpi-and-device-independent-pixels.md).

## 11. Decisiones técnicas que condicionan el diseño

El modelo semántico actual puede conservar IDs, escenas, recursos y conteos. La superficie de escritura actual basada en cuadros independientes requiere una sustitución o refactorización importante para ofrecer selección continua y edición coherente.

No se elegirá una biblioteca visual como sustituto del diseño. Después de validar la propuesta se hará una prueba técnica acotada del editor: selección entre elementos, Enter/Tab, autocompletado, copiar/pegar, deshacer/rehacer, IME y sincronización con el modelo.

Se evaluará conservar WPF con componentes coherentes y un editor documental adecuado. Migrar a WinUI u otro entorno solo se considerará si la prueba demuestra una limitación concreta y el beneficio compensa instalación, accesibilidad y mantenimiento. No se aprueba una migración completa en esta fase.

Paginación y exportación requieren pruebas de equivalencia aparte; el diseño visual de una hoja no las resuelve. Los proyectos existentes, imágenes, fichas, revisiones y operaciones de recuperación serán requisitos de compatibilidad durante cualquier cambio.

## 12. Plan de trabajo y entregables

1. Arquitectura y flujos: mapa de espacios, estados, prioridades y ubicación de cada comando. Entregable: esta propuesta más una matriz de comandos. Sin cambios en la instalación.
2. Wireframes: Guion normal/concentración, Personajes lectura/edición, Estructura e Importación. Mismo contenido y tareas para comparar una variante de densidad, no solo colores.
3. Diseño visual: maquetas de alta fidelidad con CheatStart! y Akane, menús desplegados, autocompletado, imágenes presentes/ausentes, error y cambios pendientes. Versión amplia y de portátil.
4. Prototipo navegable: abrir proyecto, escribir diálogo/HUD, consultar ficha, editar y guardar, fusionar, importar ambiguo y exportar. Las maquetas se identificarán como propuestas y los estados simulados no se presentarán como guardados reales.
5. Revisión contigo: registrar decisiones sobre lectura, densidad, navegación y personalidad. Ninguna nueva instalación hasta resolver la composición propuesta.
6. Prueba técnica del editor: validar interacciones que el prototipo visual no puede demostrar. Criterios de continuidad y recuperación antes de ampliar funciones.
7. Implementación incremental y comprobación visual real: componentes base, editor, personajes y flujos, con regresión funcional y revisión en varias escalas.

No se promete un plazo de reescritura sin evaluar primero el editor continuo. El primer alcance verificable es diseño y prototipo, no una versión nueva con una paleta distinta.

## 13. Criterios de aceptación

- El primer renglón editable comienza dentro de unos 180 DIP desde el borde superior de la ventana en el diseño de referencia; verificar en la maqueta, no asumirlo como medida ya conseguida.
- No hay un cuadro de formulario alrededor de cada acción o parlamento en la vista de escritura predeterminada.
- Se selecciona texto entre varios elementos, se escribe un diálogo completo y se continúa sin ir a los selectores superiores.
- El tipo de recurso y el personaje son accesibles con teclado y ratón; HUD y subjetividad mantienen su semántica.
- Se puede consultar el personaje activo y volver a la misma posición del guion, con foco y selección conservados.
- La ficha se entiende en lectura sin entrar a Editar y no duplica el mismo documento en dos cajas.
- Cambios pendientes de ficha se guardan, cancelan o resuelven al navegar. Se ve si afectan al guion, a la biblioteca o a ninguno.
- Los menús tienen una superficie coherente, agrupación clara y navegación completa por teclado.
- Las pantallas no requieren desplazamiento horizontal global a 960, 1280 y 1600 DIP. Los paneles se adaptan antes de empequeñecer la letra.
- Pruebas en 100 %, 125 %, 150 % y 200 % de Windows, combinaciones representativas de tamaño y DPI, foco/alto contraste y ausencia de imagen.
- Contraste objetivo: 4.5:1 para texto normal, 3:1 para texto grande y componentes/foco cuando corresponda; son objetivos a medir en la propuesta final. Los colores de personaje no sustituyen nombres o etiquetas.
- Ocho tareas de validación: continuar archivo, escribir diálogo/HUD, consultar voz, editar imagen/color, fusionar y deshacer, clasificar importación, exportar MD y resolver conflicto de guardado. El prototipo evalúa comprensión; la aplicación real evalúa persistencia y recuperación.
- Las pruebas automatizadas se complementan con inspección visual y tareas de uso. Un contador de pruebas aprobadas no demuestra calidad de diseño.

## 14. Qué se decide antes de programar

La dirección editorial oscura es la recomendación inicial. Quedan por contrastar en las maquetas: papel oscuro o claro dentro del entorno oscuro; densidad cómoda/compacta; comportamiento de consulta lateral; predominio de retrato o resumen en personajes; y disponibilidad del modo por bloques como herramienta avanzada.

Se conservarán los requisitos confirmados: Windows primero, múltiples guiones, fuentes originales intactas, destino explícito de conversión, revisión de ambigüedades, fichas con procedencia y temporalidad, imágenes, color de énfasis, herramientas de guion, exportación para IA y estado de Drive veraz. La siguiente decisión se tomará sobre pantallas y tareas concretas.

## 15. Ampliación solicitada: herramientas audiovisuales

La propuesta incluye el inventario de herramientas y el diseño de cortes/transiciones, montajes, intercalados, saltos temporales, voz, sonido y recursos CheatGuys descritos en [HERRAMIENTAS_GUION_Y_TRANSICIONES.md](HERRAMIENTAS_GUION_Y_TRANSICIONES.md). Se incorpora a la matriz de comandos, los prototipos y la prueba del editor, manteniendo separados el catálogo de recursos, su inserción contextual y los ajustes técnicos avanzados. No se modifica la aplicación instalada en esta fase.
