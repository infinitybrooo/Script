# Fichas de escritura y navegación · 0.7

La prioridad confirmada por Ramón es encontrar primero voz, personalidad y actuación en escena. Esta revisión organiza el programa alrededor de esa consulta, conserva las herramientas de guion y cambia la edición de fichas por apartados.

## Problemas de la versión 0.6

La ficha empezaba por datos biográficos y párrafos largos, aunque la tarea inmediata era escribir un diálogo. Varias pestañas dependían de búsquedas de palabras y podían parecer vacías aun teniendo una ficha completa. La cabecera dejaba mucho espacio sin una función clara. Los personajes aparecían como una lista de nombres; no había filtro de elenco, favoritos ni acceso desde una ficha a sus escenas. Salir y volver podía perder el apartado que se estaba leyendo.

## Referencias y decisiones de diseño

Se consultaron las guías oficiales; no se instalaron ni se probaron exhaustivamente estos programas.

- [Ulysses: biblioteca, lista y editor](https://help.ulysses.app/en_US/getting-started/first-steps-library-editor): separación entre navegación y trabajo principal. Aplicación: barra lateral persistente y biblioteca del elenco independiente de la ficha.
- [Campfire: módulo de personajes](https://www.campfirewriting.com/learn/characters-tutorial): retrato, atributos y apartados de consulta separados. Aplicación: identidad visual, datos legibles y edición de un apartado a la vez.
- [Milanote: perfiles de personajes](https://milanote.com/guide/characters): consulta visual que relaciona referencia, rasgos y motivaciones. Aplicación: composición por contenidos y no una pantalla de formularios.

La prioridad y los nombres de los apartados de CheatGuys se decidieron con la respuesta del usuario, no se copiaron como una plantilla genérica de caracterización.

## Cambios concretos

1. Barra lateral con Guion, Escenas, Personajes y Fuentes, iconos y rótulos. Las herramientas de menú, pestañas y exportación siguen disponibles.
2. Biblioteca con miniaturas o iniciales, nombre y jerarquía documentada. Búsqueda por nombre, filtro de personajes con parlamento en este guion y favoritos.
3. Identidad compacta: retrato editable, función documentada, nombre de diálogo, afiliación y edad expresamente rotulada como referencia. No se calcula una edad actual con datos de otra etapa.
4. La ficha abre en **En escena**. Primero aparecen **Cómo habla**, **Personalidad**, **Cómo actúa en escena** y **Motivación**. El texto se toma de los apartados literales de la Biblia o de la versión de trabajo guardada por el usuario. Leer completo expande el texto; Copiar permite usarlo directamente.
5. Editar abre solamente el apartado elegido en su posición de consulta. Guardar y Cancelar permanecen junto a la edición. El alcance inicial es este guion; compartir con la biblioteca requiere marcar la opción correspondiente.
6. Se puede recuperar el texto de la Biblia para un apartado personalizado. El texto de referencia y la voz T1 incorporada se conservan separados de los cambios de trabajo.
7. Relaciones documentadas con enlaces a personajes reconocidos por su nombre completo; los nombres sin correspondencia exacta se muestran sin inventar una identidad. Botón de regreso al personaje anterior.
8. Apariencia reúne imagen, color, referencia física, vestuario y variantes. Cargar o arrastrar una referencia prepara una edición; no se aplica hasta guardar.
9. Escenas del guion muestra encabezado, primer parlamento literal y número de intervenciones de ese personaje. Ir al guion devuelve el editor al parlamento.
10. Continuidad y Referencia mantienen accesible el material completo. Los apartados que no encajan en la consulta rápida no se borran ni se convierten en datos inventados.
11. Al alternar entre guion y fichas se conserva personaje, apartado y desplazamiento durante la sesión. Abrir ficha desde el contexto del guion prioriza al personaje activo y su consulta de escritura.
12. El panel junto al guion consulta la voz y la personalidad de la misma ficha, incluidas las correcciones de trabajo. Markdown identifica los criterios de trabajo y excluye las notas personales.

## Compatibilidad y comprobación

La versión 0.7 lee proyectos de esquemas 1–4 y escribe esquema 5 para conservar apartados editables y favoritos. La ficha de trabajo antigua y las imágenes existentes se mantienen. Los `.bak` siguen disponibles. Las versiones antiguas no deben usarse para editar los proyectos nuevos.

Se comprobaron edición, guardado, descarte, cancelación de navegación, recuperación de referencia, separación del alcance local y biblioteca, continuidad de consulta y conservación del capítulo. CheatStart! mantiene 62 escenas y 716 parlamentos, incluido el texto original completo. La huella del Word de origen permanece idéntica.

La evidencia está en `outputs/cheatguys-script/verification-0.7/`. Incluye capturas de las fichas y de la edición de voz, relaciones, escenas, imagen/color y consulta junto al guion. Las comprobaciones funcionales acompañan la revisión visual; no sustituyen la valoración de comodidad y diseño por los autores.

Se verificó también el recorrido en la instalación: abrir Personajes, consultar Relaciones, abrir a Reiko desde Akane, volver a Akane y entrar al parlamento «P-perdón…» desde Escenas del guion. La revisión del núcleo reúne 70 comprobaciones; las suites del capítulo, funciones existentes y edición conservan su cobertura. La copia instalada tiene su evidencia en `installed-final/`, y las huellas de sus binarios se comparan con la compilación entregada.

No se generaron retratos ni se inventaron rasgos, relaciones o reglas de interpretación. Cuando falta una imagen se ofrece añadirla. La referencia general puede incluir etapas posteriores: permanece identificada como tal. La sincronización remota de Drive no se ha verificado en esta revisión.
