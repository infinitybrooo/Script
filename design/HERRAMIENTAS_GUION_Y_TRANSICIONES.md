# Herramientas de guion, cortes y transiciones

Complemento de PROPUESTA_REDISENO_INVESTIGADA.md. Estado: catálogo propuesto para diseño y priorización, no funcionalidades ya implementadas ni reglas canónicas nuevas. Fecha de consulta: 2 de noviembre de 2026.

## Hallazgo y alcance

Final Draft trata las transiciones como un elemento del guion. Sus guías actuales recomiendan usarlas con intención y moderación. Por tanto, ofrecer un catálogo no significa insertar CORTE A entre todas las escenas ni exigir un fundido al comienzo/final de cada archivo. [Elementos](https://kb.finaldraft.com/hc/en-us/articles/27646947570196-What-are-script-elements), [criterio de uso](https://www.finaldraft.com/blog/what-are-transitions-and-how-to-use-them).

En 0.5 el código conserva un estilo Transition en texto importado, pero el selector principal no tiene un tipo Transición dedicado. Es una carencia concreta de autoría. La nueva propuesta debe resolver inserción, edición, relaciones, exportación y revisión, no añadir solo una lista de palabras.

Los textos españoles siguientes son etiquetas propuestas de interfaz. Su texto exportado y alineación deberán ajustarse al perfil aprobado de CheatGuys. No se traducirán ni sustituirán automáticamente las indicaciones originales importadas.

## Catálogo de cortes y transiciones

| Recurso | Intención | Tratamiento propuesto |
|---|---|---|
| Corte a / CUT TO | Paso directo a otra imagen. | Transición textual opcional. El cambio de escena no la inserta automáticamente. |
| Corte brusco / SMASH CUT | Cambio enfático o contrastante. | Tipo diferenciado, explicación breve y texto editable. |
| Corte por correspondencia / MATCH CUT | Relación visual o de acción entre imágenes. | Permitir vincular origen/destino y anotar qué se relaciona. |
| Corte con salto / JUMP CUT | Discontinuidad perceptible. | Disponible aunque los puntos estén dentro de la misma escena. |
| Encadenado / DISSOLVE | Superposición gradual de imágenes. | Se distingue de pasar por negro. |
| Fundido de entrada / FADE IN | Aparición progresiva desde un fondo. | Preset con posición y formato según perfil. |
| Fundido de salida / FADE OUT | Desaparición progresiva de la imagen. | Sin obligación de añadirlo al final de todo guion. |
| Fundido a negro / FADE TO BLACK | Llevar la imagen a negro. | Destino definido; diferente de cortar instantáneamente a negro. |
| Corte a negro | Cambio inmediato a negro. | Entrada propia en búsqueda; no sinónimo automático de fundido. |
| Barrido / WIPE | Sustitución mediante un límite que recorre la imagen. | Catálogo avanzado, pertinente según el lenguaje de animación elegido. |
| Iris de entrada/salida | Apertura o cierre de una máscara circular. | Catálogo avanzado; no se añade como recurso cómico por defecto. |
| Transición personalizada | Una indicación propia del proyecto. | Texto libre con tipo, alcance y perfil, sin perderla al exportar. |

La terminología se contrasta con el [glosario de Final Draft](https://kb.finaldraft.com/hc/en-us/articles/15575065049492-Glossary-of-Screenwriting-Terms) y sus [guías de transiciones](https://www.finaldraft.com/blog/everything-screenwriters-need-to-know-about-transitions). La elección, traducción y presentación para CheatGuys quedan sujetas al perfil editorial y a revisión del autor.

### Continuidad de sonido

J-cut: se anticipa audio de la imagen siguiente. L-cut: continúa audio de la imagen anterior. Son relaciones de audio/imagen, no efectos visuales equivalentes a un encadenado. [Adobe](https://helpx.adobe.com/uk/premiere/desktop/edit-projects/trim-clips/perform-j-cuts-and-l-cuts.html), [Apple](https://support.apple.com/en-au/guide/final-cut-pro/ver1632d82c/mac).

En CheatGuys se proponen como indicaciones opcionales: audio que entra antes, audio que continúa y puente musical. Se identifica su fuente y el tramo al que pertenecen. La duración exacta o un código de tiempo se muestran solo si se trabaja en un contexto técnico que los requiera. El programa de guion registra la intención; no corta clips ni convierte la pantalla principal en un editor de video.

## Tipos que requieren herramientas diferentes

| Grupo | Herramientas propuestas | Prioridad de rediseño |
|---|---|---|
| Elementos básicos | Escena, acción, personaje, acotación, diálogo, transición y nota editorial. | P0 |
| Escritura | Enter/Tab semánticos, autocompletar, cambio de tipo, pegar conservando/normalizando, deshacer coherente. | P0 |
| Diálogo | V.O., O.S., teléfono, interrupción/continuación, pensamiento audible y canto según el perfil. | P0 |
| Diálogo simultáneo | Vincular intervenciones explícitamente simultáneas y ofrecer columnas de salida. | P1 |
| Escenas | Insertar, dividir, mover, duplicar, fusionar, retirar/restaurar, búsqueda y renumeración. | P0 |
| Numeración de producción | Bloqueo y códigos para inserciones en un corte ya distribuido. | P2 |
| Transiciones | Catálogo, búsqueda, favoritos y texto personalizado; enlace al punto pertinente. | P0 para básicas; P1 avanzadas |
| Secuencias compuestas | Montaje, serie de planos e intercalado entre situaciones. | P1 |
| Tiempo narrativo | Flashback, avance temporal y regreso; distinguir recuerdo subjetivo de escena histórica. | P1 |
| CheatGuys | HUD de Akane, subjetividad, Consejo Mental cuando proceda, texto visible, pantalla/chat y objeto escrito. | P0 |
| Sonido y música | Fuente, emisor, ambiente, efecto, canción/canto y continuidad entre imágenes. | P0 básicas; P1 puentes |
| Criterio de plano | Plano/ángulo, congelado, pantalla dividida y anotaciones de cámara cuando sean necesarios. | P1; detalle técnico P2 |
| Personajes | Ficha por etapa, alias, presencia/voz/mención, imagen/color y consulta de parlamentos. | P0 esenciales; P1 relaciones detalladas |
| Revisión | Buscar/reemplazar con alcance, ortografía, diccionario propio, comentarios, variantes y revisión por personaje. | P0 esenciales; P1 variantes |
| Continuidad | Recurso abierto/cerrado, atribución, etapa, objetos y restricciones documentadas. | P0 avisos estructurales; P1 registro ampliado |
| Paginación | Encabezado y comienzo de diálogo unidos; continuaciones y cortes de página según perfil. | P0 de entrega |
| Producción | Revisiones identificadas, escenas/páginas bloqueadas, cambios y exportación de páginas revisadas. | P2 |
| Entrega | Portada, perfil de temporada, DOCX/PDF/MD, estadísticas y notas separadas. | P0 |
| Intercambio | Mapeo a FDX/Fountain con advertencia de pérdidas en recursos propios. | P2 |
| Recuperación | Autoguardado, copias, conflictos y restauración. | P0 |

P0 significa condición de una experiencia básica completa de escritura/entrega; no implica implementar todo simultáneamente ni que todo se encuentre disponible hoy. P1 amplía la escritura especializada. P2 cubre el trabajo técnico avanzado y requiere convenciones de producción acordadas.

Esta priorización se debe reconciliar con el catálogo anterior de 114 funciones antes de desarrollo, manteniendo sus IDs. No se descartan requisitos anteriores: se agrupan por tarea y se hace visible qué fase los cumple.

## Montaje, flashback e intercalado

Un montaje no se reduce a un corte aislado. Tiene un tramo de contenido y una salida identificable. Un intercalado vincula situaciones que alternan; un diálogo simultáneo relaciona intervenciones que coinciden. No son botones intercambiables.

La propuesta debe permitir seleccionar un tramo existente y convertirlo en una secuencia compuesta con vista previa, sin aplanar sus parlamentos ni duplicar conteos. Un recuerdo subjetivo exige propietario cuando esté establecido; un flashback objetivo no lo adquiere por el simple uso del recurso.

Se tomarán ejemplos de las [guías de Final Draft](https://www.finaldraft.com/learn/how-to-write-a-screenplay-complete-guide), de la [Writers Guild Foundation sobre montajes](https://www.wgfoundation.org/blog/2021/1/26/writing-your-screenplay-while-social-distancing-montage-and-series-of-shots) y de [WriterDuet para diálogo simultáneo](https://www.writerduet.com/article/16-dual-dialogue), ajustados después al estándar CheatGuys. Esas referencias no establecen por sí solas una única forma válida para todas las situaciones.

## Cómo aparecen en una interfaz limpia

### Acceso estable

Guion → Insertar → Elemento / Transición / Secuencia / Recurso CheatGuys / Sonido y música.

Una paleta de comandos permite buscar por español, término inglés o alias, por ejemplo corte, encadenado o dissolve. Mostrar el término exportado y una frase breve de intención. Las opciones frecuentes pueden fijarse; el catálogo completo permanece disponible por búsqueda. Los atajos se acordarán y comprobarán en teclado español sin sustituir los comandos estándar de Windows ni interferir con AltGr/IME.

### Al insertar una transición

1. Cursor o selección define la ubicación.
2. Elegir Transición desde menú, paleta o acción contextual.
3. Buscar el recurso. Mostrar una previsualización textual situada entre el contenido vecino.
4. Insertar con el estilo y etiqueta del perfil vigente.
5. Si hacen falta relaciones adicionales, ofrecerlas desde Propiedades. Una transición básica no abre un formulario de diez campos.

Duración, destino, correspondencia visual y origen de sonido no aparecen todos para todos los tipos. Los favoritos son acceso adicional, no sustituto de una ruta estable.

### Apariencia en el documento

En escritura, la indicación se lee como parte del guion y muestra su función mediante formato y un marcador discreto cuando está activa. Al seleccionar se ofrecen Cambiar tipo, Editar texto y Quitar, con deshacer. No se dibuja una tarjeta permanente por transición.

La alineación no se aplica indiscriminadamente a todas las etiquetas. El perfil y las excepciones de cada tipo controlan presentación y exportación. Se conserva siempre el texto original importado hasta que el usuario acepte una normalización.

### Seleccionar escenas

El menú contextual ofrece operaciones estructurales. Fusionar escenas reúne contenido; insertar una transición describe la relación entre imágenes. El diseño debe impedir confundir ambas acciones. En producción, omitir una escena puede conservar su referencia; en un borrador editable, eliminarla puede renumerar. Elegir el modo tiene consecuencias visibles y recuperación.

## Modelo y exportación

Una transición debe tener ID propio, tipo, texto visible, ubicación y, cuando corresponda, vínculos a elementos origen/destino. No se presupone que una transición solo existe entre escenas: puede operar entre planos dentro de una misma escena.

Las secuencias compuestas tienen límites y contenido ordenado. Audio y texto visible mantienen su atribución. Los enlaces a IDs permiten detectar referencias rotas al mover o eliminar elementos. La copia de una escena decide cómo duplicar o conservar esos enlaces, sin vincular accidentalmente dos secuencias distintas.

DOCX: estilo semántico conforme al perfil. PDF: composición equivalente a la revisión de entrega. MD: tipo e intención legibles para IA, con límites y vínculos comprensibles. Al importar/exportar formatos externos se muestra lo que no puede mapearse y se preserva texto, no se elimina silenciosamente.

Las transiciones, acotaciones, HUD escrito y textos visibles no cuentan como parlamentos hablados. Un diálogo audible dentro de un montaje conserva su identidad y se cuenta una vez.

## Comprobaciones y avisos

- Transición importada desconocida: pedir clasificación o conservar literal con aviso.
- Correspondencia o vínculo a un elemento retirado: señalarlo sin inventar un destino.
- Inicio/cierre inconsistente de una secuencia: navegación a ambos extremos y reparación revisable.
- Modalidad de voz sin personaje y diálogo simultáneo incompleto: revisión explícita.
- Movimiento/fusión: mostrar y actualizar las relaciones afectadas, conservar IDs útiles y permitir deshacer.
- Advertencia por uso repetitivo de transiciones solo como ayuda editorial configurable. No impedir una decisión de estilo del autor.
- No generar duraciones, planos, efectos, diagnósticos narrativos ni reglas de canon a partir de suposiciones.

## Escenarios que deben estar en el prototipo

1. Insertar CORTE A en un punto del guion y deshacerlo.
2. Elegir encadenado y comprender que no implica pasar por negro.
3. Vincular un match cut y ver qué ocurre al mover la escena destino.
4. Crear un montaje con diálogos, cerrarlo y comprobar el conteo.
5. Marcar un recuerdo subjetivo y regresar al presente.
6. Registrar audio anticipado sin abrir una línea de tiempo de video.
7. Resolver una transición importada desconocida sin cambiar la fuente.
8. Exportar el mismo recurso a DOCX/PDF/MD y comprobar conservación de texto y función.

Estas tareas se añaden a las de Guion y Personajes de la propuesta principal. El resultado de la fase de diseño será una interfaz que permita completarlas, no una barra con todos los nombres del catálogo.
