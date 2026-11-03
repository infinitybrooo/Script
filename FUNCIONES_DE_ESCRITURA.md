# Elenco, plantillas y estadísticas de CheatGuys Script

Especificación funcional 0.1 · 2 de noviembre de 2026

Ampliación del plan 0.2. Requisitos solicitados por Ramón: personajes incorporados al escribir diálogo; plantillas y opciones para diálogos, momentos subjetivos, HUD de Akane y acciones; conteo de diálogos por personaje en cada guion. Este documento especifica funciones previstas; no afirma que ya estén implementadas en la maqueta o en una aplicación instalada.

## Referencias de programas profesionales

Se consultó documentación oficial. Los patrones siguientes son referencias de interacción; el comportamiento propuesto para CheatGuys se define en las secciones posteriores y no se atribuye íntegramente a esos productos.

| Referencia | Función documentada | Aplicación propuesta a CheatGuys |
|---|---|---|
| [Final Draft SmartType](https://kb.finaldraft.com/hc/en-us/articles/27750003388948-What-is-SmartType-and-how-do-I-use-it) | Listas y autocompletado de personajes, extensiones y encabezados; opciones de sugerencia del siguiente personaje. | Elenco precargado, búsqueda por nombre/alias y sugerencias que el autor confirma. |
| [Informes de Final Draft](https://kb.finaldraft.com/hc/en-us/articles/27782286973716-How-do-I-create-reports-on-my-scenes-locations-characters-and-other-script-statistics) | Informes de personajes, reparto y estadísticas del guion. | Resumen por personaje y acceso a sus intervenciones con ubicación de escena. |
| [Opciones de edición de WriterDuet](https://www.writerduet.com/article/117-customize-editing-options) | Cambios de tipo mediante Enter/Tab, sugerencias y comportamiento configurable. | Flujo de escritura con teclado y selector visible de bloque, adaptado al español. |
| [Tipos personalizados de WriterDuet](https://writerduet.helpscoutdocs.com/article/352-custom-line-types) | Tipos propios con formato y siguiente tipo configurables; reutilización mediante plantillas. | Bloques propios de CheatGuys y plantillas versionadas por temporada. |
| [Informes de WriterDuet](https://www.writerduet.com/article/215-reports-overview) | Filtros de diálogo, escenas por personaje y estadísticas del documento. | Vista de parlamentos de un personaje, conservando acceso al contexto. |
| [Funciones de Fade In](https://www.fadeinpro.com/dl/page.pl?content=features) | Formato automático, autocompletado, estilos personalizados y Dialogue Tuner para revisar el diálogo de un personaje. | Escritura fluida y revisión de voz por personaje desde un único documento. |

## Elenco incorporado

Cada proyecto de CheatGuys nace con un catálogo local del elenco, construido a partir de las fuentes aprobadas del proyecto, disponible sin internet. No se limita a descubrir nombres que ya hayan sido escritos. La carga inicial completa del catálogo será un trabajo verificable de implementación: no se considera completada porque esta especificación enumere algunos ejemplos.

El catálogo contiene personaje, nombre de presentación en el guion, nombre completo, alias aprobados, fuentes y fichas de voz con alcance temporal. Akane, Rika, Momo, Jun, Reiko, Mitsuki y el resto del reparto documentado estarán disponibles desde el comienzo. Jun y Junpei Sakamoto pueden apuntar a una misma identidad mediante un alias validado; no se fusionan nombres por parecido.

La identidad estable del personaje es independiente del encabezado visible. AKANE, AKANE (V.O.) y AKANE (O.S.) conservan la misma identidad; la modalidad se guarda aparte. Una voz deliberadamente anónima mantiene su identidad provisional hasta que el autor decida vincularla. Las facetas subjetivas conservan sus etiquetas y atribuciones documentadas; no se convierten automáticamente en personajes independientes ni se suman a Akane sin una relación explícita revisada.

Durante intercambios de cuerpos se distinguen quién habla y qué cuerpo ocupa. La voz y los informes siguen al hablante identificado, con presentación compatible con el guion; nunca se decide la atribución buscando solamente el nombre del cuerpo en el texto.

### Flujo de selección

1. Elegir Diálogo o acceder al bloque Personaje mediante teclado.
2. Mostrar una lista compacta junto al cursor con nombre, alias cuando ayude y un acceso a la ficha. Buscar escribiendo parte del nombre; flechas para recorrer, Enter para confirmar y Escape para cerrar.
3. Tras elegir personaje, pasar al texto del parlamento con su formato. La ficha de voz de la etapa se consulta en el inspector; no se inserta en el guion.
4. Ofrecer como sugerencias prioritarias personajes usados recientemente o marcados en esa escena. La sugerencia no confirma presencia física ni conocimiento de acontecimientos.
5. Permitir buscar todo el elenco, incluso personajes no usados todavía. Un aviso de etapa o continuidad informa de incompatibilidades sin bloquear una decisión deliberada del autor.

Los retratos, si existen y se autorizan, son ayudas opcionales del selector y ficha. Se usa una inicial como alternativa; no se genera arte ni se exige una imagen para escribir. La identidad no depende de un color.

Se distinguen catálogo de personajes, elenco asignado a la escena y hablantes detectados. Mencionar a alguien en una acción no lo convierte en hablante. Crear un personaje local de trabajo queda disponible, con estado pendiente y procedencia, sin canonizarlo por escribir su nombre.

## Flujo de teclado propuesto

Se adopta el patrón de elementos de guion de los productos consultados. Los detalles son decisiones de nuestro editor y serán configurables.

| Contexto | Enter | Tab | Shift+Enter |
|---|---|---|---|
| Encabezado de escena completo | Crear Acción | Abrir cambio de elemento cuando corresponda | Salto interno si se solicita expresamente |
| Acción | Crear otra Acción | Ir a Personaje desde el borde del bloque | Salto interno en el mismo bloque |
| Personaje con selector abierto | Confirmar selección y pasar a Diálogo | Cambiar a modalidad/acotación mediante el control correspondiente | Sin crear un hablante nuevo |
| Diálogo, al final | Crear Acción; opción para crear Personaje | Abrir elección de siguiente elemento | Nueva línea dentro del mismo parlamento |
| Acotación del parlamento | Volver al texto del Diálogo | Elegir otro elemento | Salto interno |

Las reglas de posición del cursor evitan convertir accidentalmente un párrafo completo al pulsar Tab dentro del texto. Los cambios de bloque conservan contenido y se pueden deshacer. Escape cierra menús sin borrar. Los atajos se comprobarán en teclado español y con entrada japonesa para no interferir con AltGr ni composición de texto.

## Plantillas y opciones de escritura

Habrá plantillas de documento, plantillas de recurso compuesto y tipos de bloque. La plantilla de documento define temporada, portada y estilos; una plantilla de recurso inserta una estructura editable dentro de la escena. No es una colección de frases prefabricadas que hable por los personajes.

| Opción visible | Datos que pide | Estructura que prepara |
|---|---|---|
| Diálogo | Personaje, modalidad y acotación opcional | Personaje + acotación opcional + parlamento. |
| Acción de personaje | Personajes vinculados opcionalmente y acción escrita por el autor | Acción en presente con estilo de acción. La vinculación no reescribe el texto. |
| Momento subjetivo | Propietario, clase de recurso y modalidad visual/sonora | Recurso subjetivo, desarrollo y cierre del perfil. Permite acciones y voces dentro del recurso. |
| HUD de Akane | Sobreimpresión o pantalla completa cuando corresponda, acción gráfica, contenido visible y sonido opcional | Encabezado del perfil, campos visibles y FIN DEL HUD; admite varios campos y acciones intermedias. |
| Mensaje o pantalla | Dispositivo, conversación/remitente y contenido | INSERTO DE PANTALLA, TEXTO VISIBLE y FIN DEL INSERTO. |
| Objeto escrito | Soporte y contenido | INSERTO DE OBJETO, texto visible y cierre. |
| Recuerdo o flashback | Propietario cuando sea subjetivo; regreso al presente | Apertura, contenido y cierre/regreso explícitos conforme al perfil. |
| Sonido o canto | Emisor, fuente y contenido establecidos | Bloque sonoro o intervención de canto, conservando idioma y atribución. |

Las clases de momento subjetivo pueden incluir imaginación, metáfora, recuerdo subjetivo o Consejo Mental cuando estén respaldadas. La etiqueta y el propietario no se deducen del estilo gráfico. Una memoria objetiva de montaje no se fuerza a tener dueño si la fuente no lo establece.

Todas las plantillas tienen versión y perfil aplicable; se preserva la etiqueta específica de T3. Reaplicar una plantilla no reemplaza texto existente sin una vista previa de cambios. Campos vacíos o marcadores de plantilla se señalan en preparación de entrega y no suman a estadísticas.

El selector rápido ofrece las opciones frecuentes sin abrir una ventana modal. Las opciones avanzadas viven en el inspector. El usuario podrá guardar estructuras reutilizables como plantillas personales, separadas de los estándares aprobados; su edición no cambia guiones anteriores.

## Conteo de diálogos por personaje y guion

Unidad principal propuesta: parlamento, es decir, una intervención atribuida a un personaje, con uno o varios párrafos y acotaciones internas. Se guarda con un ID propio para distinguirlo del número de líneas que ocupa en pantalla o al imprimir.

### Reglas de cómputo

- Un parlamento con varias frases, párrafos o acotaciones internas cuenta como una intervención mientras conserve su identidad estructural.
- Un salto de página, ajuste de línea, zoom o encabezado de continuación no crea una intervención nueva.
- Un nuevo turno después de otra intervención, o después de una acción que cierra el anterior y un nuevo encabezado de personaje, cuenta como otro parlamento. Unir o dividir intervenciones es una operación visible y reversible.
- El conteo principal de diálogo incluye habla audible establecida: presencial, teléfono, V.O., O.S., lectura en voz alta o voz reproducida atribuida. Un recuerdo auditivo entra con su modalidad propia; se puede excluir mediante filtro.
- Pensamiento audible se contabiliza en su categoría, fuera del total principal por defecto. Canto tiene su total separado. Un pensamiento sin voz, texto de HUD, chat escrito, rótulo, nota, acción o acotación nunca suma como diálogo hablado.
- Un mensaje leído en voz alta puede contener un texto visible y una intervención de lectura: cuenta una sola intervención audible, atribuida a quien lee; el remitente conserva la autoría del mensaje escrito, no un parlamento ficticio.
- Una intervención audible dentro del HUD sigue siendo una intervención; el contenedor no la duplica ni la silencia. La atribución y modalidad deben ser explícitas.
- Las llamadas o grabaciones no se incorporan como voz reproducida por el mero hecho de existir un archivo adjunto.
- Identificadores de personaje agrupan alias aprobados; las extensiones no crean hablantes distintos. Los casos sin resolver aparecen como Sin asignar y no se imputan a alguien por inferencia.
- Texto vacío, plantillas sin completar, comentarios, versiones anteriores, revisiones eliminadas y borradores alternativos no activos quedan fuera del cómputo corriente.
- Si hay diálogo simultáneo explícito, cada intervención tiene su emisor y cuenta una vez; no se duplica por el diseño de columnas. La edición visual a doble columna queda como ampliación posterior, no requisito añadido de la primera versión.

Las estadísticas se calculan desde la estructura guardada, no mediante búsquedas del nombre en el texto. Tras editar, deshacer o cambiar atribución/modalidad, se actualizan sobre la revisión activa; si el cálculo tarda, el panel muestra Actualizando en lugar de una cifra que parezca vigente.

### Informe del guion activo

Columnas iniciales: personaje, parlamentos hablados, palabras habladas, porcentaje de parlamentos asignados y escenas con al menos un parlamento hablado. Desgloses de pensamiento audible, canto y mensajes escritos en columnas opcionales o detalle del personaje. Se muestra también el elenco sin diálogo mediante un filtro; sus valores son cero, no apariciones inventadas.

El porcentaje usa como denominador los parlamentos hablados atribuidos a identidades resueltas dentro del alcance seleccionado. Se muestra ese denominador y, por separado, el número de intervenciones Sin asignar. Si el denominador es cero, se presenta —. Los filtros de escena y modalidad afectan numerador y denominador conjuntamente. No se presenta el porcentaje como importancia narrativa o calidad.

Las escenas con diálogo no equivalen a todas las escenas donde aparece el personaje. La presencia escénica se obtiene de asignaciones explícitas; una búsqueda de menciones no basta.

Palabras habladas excluyen nombres de encabezado, acotaciones y etiquetas técnicas. Antes de publicar esa métrica se documentará y probará la tokenización multilingüe, especialmente japonés sin espacios. Los sonidos sin palabras no se convierten artificialmente en palabras habladas.

Cada cifra abre la lista exacta de intervenciones que la componen. Desde allí se puede saltar a la escena, expandir contexto y editar el bloque fuente. La vista filtrada no es otra copia del guion. Exportar el informe genera una instantánea identificada por guion, revisión, fecha y filtros; editar ese archivo no modifica el original.

La vista por personaje se inspira en los informes y filtros citados y en Dialogue Tuner. Permite revisar consistencia de voz, sin generar automáticamente réplicas ni concluir que un personaje necesita más líneas por estar por debajo de otro.

## Modelo de datos adicional

Personaje: characterId, displayName, fullName, aliases, sources, stageRules y approvalStatus. Los cambios globales de nombre muestran vista previa; las menciones narrativas requieren revisión separada de los encabezados vinculados.

Parlamento: utteranceId, speakerId, modality, contenido y acotaciones, escena, estado activo y referencias de fuente. El cuerpo ocupado, si es relevante, se guarda como contexto distinto de speakerId. Los recursos visuales compuestos tienen su ID y pueden contener intervenciones sin convertirse ellos mismos en hablantes.

Texto visible: identidad del soporte/recurso, contenido literal y remitente/autor cuando esté establecido. Sus vínculos a una lectura audible son explícitos.

Estadísticas: cálculo derivado; cualquier caché lleva revisión y filtros. La fuente de verdad es el guion estructurado, no los totales almacenados. Las operaciones de edición y reasignación permiten deshacer y rehacer.

## Verificación necesaria para la primera versión

Casos de prueba con contenido de ensayo, sin introducir escenas al canon:

1. El catálogo se muestra en un guion vacío y permite elegir un personaje aún no usado.
2. Un alias aprobado y su nombre principal suman en una identidad; V.O. y O.S. no duplican personajes.
3. Un parlamento que cruza páginas o cambia de zoom mantiene el conteo. Insertar una acotación interna tampoco lo aumenta.
4. Un texto visible del HUD y un chat no aumentan el total hablado. Una lectura audible vinculada suma una vez para el lector.
5. Un intercambio de cuerpos mantiene las atribuciones explícitas del hablante y del cuerpo.
6. Cambiar de hablado a canto o pensamiento audible traslada la intervención a su categoría; deshacer restaura los totales anteriores.
7. Eliminar, pegar, duplicar, dividir, unir, reasignar y reabrir recalcula correctamente. Pegar una intervención nueva crea IDs nuevos.
8. No hay porcentaje inválido cuando no existen parlamentos asignados. Sin asignar siempre se muestra como incidencia aparte.
9. El listado de intervenciones reproduce los totales y navega al bloque original; un informe exportado identifica su revisión.
10. Campos vacíos, comentarios y texto retirado no cuentan. No hay pérdida de español, japonés ni emojis al usar las plantillas.

La maqueta de la planificación inicial todavía no representa este selector completo ni implementa estos contadores. La siguiente iteración de diseño debe añadir el selector de personajes y la vista de estadísticas con datos de ensayo identificados como tales; la prueba técnica verificará luego los conteos sobre guiones reales.
