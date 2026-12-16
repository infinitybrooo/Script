# Infinity Script en el trabajo diario del estudio

Revisión funcional del 17 de noviembre de 2026. Windows 1.9.2, Android 0.7.0 (29), servidor MCP 1.7.0 y copia de desarrollo en `D:\InfinityScript`.

**Decisión propuesta.** Usaría Infinity Script para la escritura y la revisión supervisada del estudio. Antes de pasar a mantenimiento cerraría el guardado de capítulos grandes, la revisión previa a la entrega, el alta de nuevos capítulos y la recuperación en condiciones reales. El editor actual permite hacer el trabajo. Las incidencias importantes aparecen al compartirlo, recuperarlo o ponerlo en manos del siguiente departamento.

## Qué puede hacer el equipo hoy

| Trabajo del estudio | Evidencia y alcance |
|---|---|
| Administración da acceso a una producción | La cuenta editora del POCO pasó de cero proyectos a abrir el capítulo técnico tras recibir el permiso de ese proyecto. Windows comprobó la asignación. El rol general y la asignación de producción son dos pasos distintos. [Piloto con dos cuentas](plans/PLAN_VISUAL_Y_ETAPAS_2026-11-12.md) |
| Guionistas escriben e importan | Hay importación Word con revisión de bloques ambiguos, escenas, diálogos con identidad y modalidad, fichas de personaje, HUD, texto de pantalla y notas. Las pruebas cubren conservación de identidad y conteos. En Windows, cerrar la última pestaña guarda y vuelve al inicio. [Importación](../app/Core/ImportReview.cs) · [Modelo y estadísticas](../app/Core/ScriptModel.cs) · [Pestañas](../app/DocumentTabs.cs) |
| Edición y administración revisan juntas | El comentario de la cuenta editora en el POCO llegó al historial que leyó administración, asociado al cambio correcto. Coincidieron las escenas y el hash del capítulo. Hay comparación de conflictos, conservación de propuestas y controles de etapa. [Comprobante del piloto](../artifacts/migration-p6/piloto-editor.json) · [Pruebas de reconexión](../app/Client.Tests/WorkflowTests.cs) |
| Administración decide la etapa | El tablero y su bandeja permiten revisar solicitudes. La política contempla Borrador, Revisión, Preliminar con editores designados y Final. La consulta en vivo de esta revisión devolvió **92 capítulos de CheatGuys! y 1 técnico, los 93 en Borrador**. [Tablero](../backend/src/production-board.ts) · [Política por rol y etapa](../backend/src/workflow-policy.ts) |
| Producción recibe una revisión identificable | La entrega oficial genera Word, PDF y Markdown. El recibo identifica versión, revisión y archivos. Se conservan entregas anteriores y una publicación incompleta se puede reintentar. El ensayo de integración cubre la descarga por un lector autorizado y la comprobación de hashes. [Entrega oficial](../backend/src/production-delivery.ts) · [Pruebas de entrega](../backend/tests/run-workerd-delivery.mjs) |

## Cuatro condiciones para pasar a mantenimiento

### 1. Que un capítulo guardado localmente tenga un camino claro hasta Drive

**Hallazgo confirmado.** Guardé y reabrí con el código del editor un guion ficticio de 100 escenas y 6 706 322 bytes. El almacenamiento local admite hasta 50 MiB. La ruta de publicación acepta hasta 5 MiB por archivo CGS o Word. Windows lee los archivos para enviarlos completos. Un documento puede seguir siendo editable en la PC y superar el límite de publicación. La prueba fue local y la comparación se hizo con el contrato del servidor. [Guardado local](../app/Core/ScriptModel.cs) · [Envío desde Windows](../app/ApiProduction.cs) · [Límite del servidor](../backend/src/document-sync.ts)

**Qué cerraría.** Medir los archivos reales antes de encolarlos, mostrar cuánto pesa cada uno y ofrecer una salida que preserve el manuscrito. Si el estudio necesita ese tamaño, adaptar el transporte o separar las referencias pesadas. Si mantiene el límite, indicar al autor qué puede reducir. Para aceptar el cambio, probar un documento por debajo del límite y otro por encima en ambos clientes, reiniciar la app y comprobar el pendiente y el recibo de Drive.

### 2. Que producción sepa qué está recibiendo

**Hallazgo reproducido.** Con un diálogo sin identidad, el generador oficial creó los tres formatos. Encontré literalmente `[PERSONAJE SIN ASIGNAR]` en Word y Markdown. Un inserto sin soporte produjo `[SOPORTE POR DEFINIR]`. Con un glifo fuera de la fuente, el generador sí detuvo la entrega con `delivery_unsupported_glyph`, pero el mensaje ofrecido al usuario no indica la escena ni el carácter. Son casos distintos para el autor. [Revisión existente](../app/Core/ScriptValidation.cs) · [Texto que se exporta](../backend/src/mcp-documents.ts) · [Generación de los tres archivos](../backend/src/production-export.ts) · [Mensaje del cliente](../app/Core/WorkflowContract.cs)

**Qué cerraría.** Reunir los controles existentes en «Revisar entrega», accesible antes de pasar a Final y antes de confirmar una nueva revisión. Cada hallazgo debería llevar a la escena y al bloque. Permitir que el autor confirme una ambigüedad deliberada y señalar claramente qué error impide generar un archivo. En Windows, el exportador de un borrador llama al PDF «Documento de entrega». Reservaría «Entrega oficial» para la revisión con recibo y llamaría a ese archivo «PDF de trabajo». [Entrada de exportación](../app/MainWindow.xaml.cs) · [Nombre mostrado](../app/ExportWindow.cs)

**Prueba de aceptación.** Un episodio ficticio contiene un parlamento pendiente, un anónimo intencional y un símbolo incompatible. El editor llega a cada caso desde la revisión. Tras resolverlos, producción descarga la revisión esperada y distingue a primera vista la copia de trabajo.

### 3. Que el siguiente capítulo nazca en Borrador

**Configuración comprobada en vivo.** Los 93 capítulos actuales figuran en Borrador. El ajuste administrativo para incorporar automáticamente futuras creaciones está desactivado en las dos producciones consultadas. El servidor ya dispone de ese ajuste por proyecto. El estado actual de los capítulos y la política para los siguientes son independientes. [Ajuste administrativo](../backend/src/workflow.ts) · [Creación desde el complemento](../backend/src/script-create.ts)

**Qué cerraría.** Mostrar el ajuste en la administración de la producción, probarlo primero en el proyecto técnico y aplicarlo a CheatGuys! con la decisión del estudio. Validar las altas desde Windows, Android y el complemento. En cada caso, otro cliente debe ver Borrador y los permisos correctos desde la primera publicación. Una importación sobre un capítulo existente debe conservar su identidad y etapa.

### 4. Que el equipo pueda recuperarse durante un incidente

**Defecto localizado en Android.** «Copias de recuperación» lee todos los editables antes de presentar la lista. La lectura de cada archivo carece de manejo de error individual. Comprobé que el lector arroja `JsonException` con una copia truncada. Por el código de la pantalla, una entrada dañada puede impedir que se presenten también las copias sanas. La consecuencia visual se deduce del recorrido del código y queda por reproducir en un teléfono de ensayo. [Pantalla de recuperación](../app/Mobile/StudioPages.cs) · [Lector de editables](../app/Core/ScriptModel.cs)

**Qué cerraría.** Abrir la lista aunque una copia falle, identificar la dañada y permitir recuperar una válida como guion independiente. Completar además dos ensayos con el capítulo técnico. Primero, un editor modifica sin red, administración cambia la etapa y el editor reconecta y recupera su propuesta sin pisar la versión vigente. Segundo, el equipo restaura un capítulo en un entorno aislado y coteja editable, identidad, revisión, permisos y archivos entregados. Hay pruebas automáticas de cambios de etapa y recuperación local. El procedimiento administrativo de recuperación de fundadores cubre otra necesidad. [Pruebas de propuestas pendientes](../app/Client.Tests/WorkflowTests.cs) · [Procedimiento de administración](../backend/RECUPERACION_ADMINISTRATIVA.md)

## Qué aportaría a cada departamento

| Necesidad | Recomendación |
|---|---|
| Incorporar escritores y lectores | Tras aceptar a una persona, permitir asignarle producción y rol en el mismo recorrido. Ante una biblioteca vacía, explicar quién puede darle acceso y cómo actualizarla después. El piloto mostró esta fricción en un teléfono real. Mantener la asignación explícita por proyecto. [Administración](../app/StudioAccountWindow.cs) · [Inicio Android](../app/Mobile/Exterior/ExteriorViews.cs) |
| Grabación de voces | Si el siguiente destinatario es cabina, la primera ampliación que haría es la **hoja de parlamentos por personaje y revisión**. Reutilizar escena, orden, texto literal, acotación y modalidad. Separar mensajes escritos de líneas habladas. Hoy el CSV de Windows entrega totales por personaje. Un actor necesita leer sus líneas y saber de qué revisión salieron. Esta salida ya aparece en el catálogo del estudio como PR-06. [CSV actual](../app/ScriptExport.cs) · [Catálogo](../CATALOGO_FUNCIONAL.md) |
| Continuidad entre temporadas | La ficha de voz distingue T1 y la referencia general. Un campo editado se busca por su clave antes de aplicar esa distinción. Si el equipo necesita dos pautas de voz vigentes para temporadas diferentes, definir el alcance de cada cambio entre guion, temporada y referencia general. Validar con el mismo personaje en T1 y T4 desde dos equipos. [Selección del campo de ficha](../app/Core/CharacterDossier.cs) |
| Storyboard o animación | Si estos equipos reciben el guion directamente, añadir después un desglose por escena con personajes, recursos visuales, pantallas y sonido, siempre ligado a la revisión entregada. El catálogo ya contempla esta salida como PR-05. La priorizaría cuando un departamento confirme que hoy tiene que reconstruirla a mano. [Catálogo de producción](../CATALOGO_FUNCIONAL.md) |
| Uso del complemento por otras cuentas | El servidor anunció 18 herramientas en esta revisión. El esquema conectado de ChatGPT que pude inspeccionar omite `expectedWorkflowVersion` en la edición de encabezados. El conector directo lo admite. Actualizar y probar la conexión desde otra cuenta con el episodio técnico antes de depender de esa vía para editar. |

## Cómo decidir que la versión está lista

1. Un administrador da acceso a un editor y a un lector. Ambos encuentran la producción asignada. En un capítulo técnico se comprueban sus permisos efectivos en cada etapa, incluida la descarga de la entrega vigente.
2. El editor crea, importa, corrige y comparte un capítulo. Al volver desde un corte de red o al encontrar un archivo demasiado grande, ve qué quedó en el dispositivo, qué llegó al estudio y qué acción permite continuar.
3. Administración revisa los pendientes editoriales y confirma una entrega. El destinatario identifica la revisión y abre sus tres formatos. Una persona del estudio puede repetir el recorrido sin consola ni asistencia de desarrollo.
4. Se recupera una copia sana junto a una dañada y se documenta un ensayo de restauración aislado. Se completa el piloto físico pendiente con el lector, el Moto G75 y la Tab S6 Lite.

La consulta remota de esta revisión fue de lectura. Los ensayos editoriales usaron datos ficticios locales. La evidencia física del POCO procede del piloto anterior. La elección de la hoja de voces como primera ampliación depende de cómo reciba hoy su material el equipo de grabación.

## Resultado de las pruebas repetidas en esta revisión

| Batería | Resultado |
|---|---|
| Modelo de guion, cliente compartido y actualizador Windows | 152, 131 y 22 comprobaciones correctas |
| Backend y TypeScript | 126 pruebas correctas y comprobación de tipos correcta |
| Integración local con workerd | 67 escenarios correctos. Incluyen 7 de Drive, 31 del complemento, 21 de etapas y 8 de entregas |
| Windows, pestañas e interfaz | 14 y 15 comprobaciones correctas |
| Windows, flujo de producción y revisión de sincronización | 8 y 8 comprobaciones correctas |
| Windows, verificador de recuperación de sesión | 3 comprobaciones correctas y 1 fallida. El recorrido se detuvo y las comprobaciones posteriores quedaron sin ejecutar |

**Incidencia que conviene cerrar antes de liberar.** El verificador de recuperación abrió un aviso de acceso al proyecto ficticio. Después de aceptar el aviso, falló la comprobación del estado, la ruta y el color del indicador de guardado de la pestaña restante. La prueba específica de cerrar la última pestaña sí pasó. Para aislar la causa, dar permisos de ensayo al proyecto ficticio en el propio verificador, comprobar que ambos documentos se abren y repetir el cierre. Si el fallo persiste, revisar el indicador de la pestaña que queda. Esta ejecución no demuestra pérdida de texto. [Código del verificador](../app/SessionRecoveryVerification.cs) · [Resultado observado](../artifacts/revision-funcional/session-recovery-a57ecaef/checks.txt)

## Cambios implementados después de la revisión

| Recorrido | Resultado en esta sesión |
|---|---|
| Publicar en Drive | Windows y Android comprueban el peso del editable y del Word antes de enviarlos. Si alguno supera los 5 MiB, el aviso identifica el archivo, su peso y el límite. El ensayo del cliente verificó que al reabrir la cola sigue pendiente y conserva el motivo. |
| Revisar antes de Final | La herramienta localiza el parlamento sin personaje, el texto visible sin soporte y los símbolos incompatibles con la fuente del PDF. En Windows y Android, pasar a Final o confirmar manualmente la entrega consulta la revisión compartida. Si cambia, hay que volver a revisarla. Una advertencia editorial admite confirmación expresa. Un problema que impide generar el archivo bloquea esa confirmación. El exportador local de Windows identifica el PDF de trabajo. |
| Alta en Borrador | Administración puede activar el ajuste por producción en ambos clientes. Se ensayaron las altas con el contrato de las aplicaciones y el del complemento en un servidor local. La configuración de las producciones reales se deja a decisión del estudio. |
| Recuperar un guion | En Android se abrió una copia sana como guion independiente con una copia truncada en la misma carpeta. En Windows se corrigió el verificador y pasaron sus 22 comprobaciones, incluidas la reapertura de documentos y la indicación de guardado de la pestaña restante. |

**Pruebas.** Pasaron 160 comprobaciones del modelo, 132 del cliente, 127 pruebas del backend y 69 de integración local con el servidor. Los cuatro verificadores de Windows sumaron 61 comprobaciones. En Android se verificó en pantalla que al tocar el aviso del PDF se llega al bloque que contiene el símbolo y que la copia recuperada conserva el texto. [Resultados de Windows](../artifacts/cierre-estudio/workflow-final/checks.txt) · [Recuperación de sesión](../artifacts/cierre-estudio/session-recovery-b94cab/checks.txt) · [Integración del servidor](../artifacts/cierre-estudio/integracion-completa.log)

**Antes del uso diario.** Publicar primero el Worker que sirve la revisión compartida y después las OTA. Siguen pendientes la prueba física de edición sin red con cambio de etapa, el cotejo de una restauración completa con sus permisos y entregas, y la decisión de activar el alta en Borrador en CheatGuys!.

