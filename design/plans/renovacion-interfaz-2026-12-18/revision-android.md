# Revisión de interfaz · Android MAUI

**Repositorio** `D:\InfinityScript` · **Rama** `main` · **Commit** `5dcf0a1` · **Versión** 0.10.0 (39)

Revisión estática de código en solo lectura. Se identificaron **17 hallazgos**, distribuidos en 4 P1, 10 P2 y 3 P3.

Las rutas sin prefijo parten de `app/Mobile/`. Las referencias a `app/Core/`, `app/Client/`, Windows y `tools/` parten de la raíz del repositorio.

## 1. Inventario de interfaz

En MAUI, buena parte de las pantallas se construye mediante métodos de la clase parcial `WorkbenchPage`. La tabla señala el constructor o método que crea cada superficie.

| Pantalla o diálogo | Constructor o construcción | Función |
|---|---|---|
| Ventana principal | `App.xaml.cs:3-8` | Tema oscuro, navegación y ciclo de vida. |
| Contenedor principal | `WorkbenchPage.cs:44-50` | Inicialización, temporizadores y adaptación al tamaño. |
| Arranque | `StartupScreen.cs:89-96` | Presentación inicial y transición al contenido. |
| Inicio | `Exterior/ExteriorViews.cs:55-63` | Continuar escribiendo, producciones, documentos locales y sincronización. |
| Navegación exterior | `Exterior/ExteriorViews.cs:48-52` | Inicio, Estudio y Cuenta mediante barra inferior o lateral. |
| Producciones | `StudioLibrary.cs:10-37` | Lista de proyectos disponibles para la cuenta. |
| Biblioteca de producción | `StudioLibrary.cs:40-94` | Inventario, personajes, búsqueda y actualización. |
| Biblioteca local | `Exterior/ExteriorViews.cs:76-81` | Documentos disponibles en el dispositivo. |
| Biblioteca Foco nocturno | `Exterior/NightLibrary.cs:12-68` | Temporadas, categorías, búsqueda, carátula y episodios. |
| Búsqueda de temporada | `SeasonSearchPage.cs:8-27` | Texto, continuidad de personaje y estadísticas. |
| Personajes de producción | `ProductionCatalog.cs:56-80` | Catálogo compartido, actualización y creación de fichas. |
| Ficha de producción | `ProductionCatalog.cs:84-125` | Edición de datos, perfiles, color y campos personalizados. |
| Personajes del documento | `Exterior/ExteriorViews.cs:82-92` | Búsqueda y agrupación por jerarquía. |
| Ficha de personaje | `CharactersAndFiles.cs:34-60` | Información organizada en En escena, Historia y Datos. |
| Edición extensa | `CharactersAndFiles.cs:62` | Edición de campos largos. |
| Apariencia del personaje | `CharactersAndFiles.cs:80` | Imagen y color de diálogo. |
| Visualización de texto | `CharactersAndFiles.cs:82` | Lectura de contenido textual. |
| Editor | `WorkbenchPage.cs:130-169` | Escenas, bloques, escritura, acciones y estado de guardado. |
| Selector de escenas | `WorkbenchPage.cs:206` | Navegación entre escenas. |
| Modo de lectura | `ScriptReader.cs:56-95` | Lectura continua de la escena y navegación anterior/siguiente. |
| Herramientas | `WritingToolbox.cs:6-15` | Acciones de escritura y gestión del documento. |
| Cambios y comentarios | `LivePages.cs:13` | Historial y colaboración. |
| Revisiones y observaciones | `SceneReviewPage.cs:20-50` | Hitos, responsables y observaciones vinculadas. |
| Impacto de producción | `SceneReviewPage.cs:77-101` | Consulta de impacto de cambios. |
| Escenas afectadas | `SceneReviewPage.cs:111-145` | Comparación y selección de escenas para restaurar. |
| Producción | `ProductionPages.cs:9-25` | Tablero de etapas y selección de capítulos. |
| Detalle de etapa | `ProductionPages.cs:33` | Acciones de workflow de un capítulo. |
| Revisión de entrega | `DeliveryReviewPage.cs:65-71` | Resultados de revisión estructural o de entrega. |
| Entrega a producción | `ProductionDeliveryPage.cs:6` | Preparación de entrega. |
| Sincronización | `DriveQueuePage.cs:7-24` | Diagnóstico de copias, pendientes y conflictos. |
| Resolver versiones | `DriveConflictPage.cs:29-54` | Elección entre copia local y Drive. |
| Comparar versiones | `ConflictReviewPage.cs:10` | Revisión de diferencias compartidas. |
| Drive del estudio | `StudioDrive.cs:6-10` | Estado y vinculación de Drive. |
| Mi cuenta | `AccountRecovery.cs:43-54` | Acceso, perfil, permisos y recuperación de sesión. |
| Etapa de capítulos nuevos | `AccountRecovery.cs:27-41` | Preferencias de producción. |
| Copias de recuperación | `StudioPages.cs:23-46` | Recuperación local. |
| Actualizaciones | `Exterior/AndroidUpdatesPage.cs:5-27` | Consulta y gestión de actualizaciones. |
| Página exterior reutilizable | `Exterior/ExteriorSheet.cs:9-14` | Cabecera y regreso de las pantallas exteriores. |
| Página de herramientas reutilizable | `StudioSheet.cs:15-24` | Cabecera, contenido y pie opcional. |
| Diálogo de opciones | `StudioDialogs.cs:27-34` | Selección, búsqueda y acción destructiva opcional. |
| Diálogo de texto | `StudioDialogs.cs:36-39` | Entrada y confirmación de texto. |
| Confirmación y aviso | `StudioDialogs.cs:41-47` | Confirmaciones y mensajes informativos. |
| Selector personalizado | `StudioPicker.cs:11-17` | Botón que abre el diálogo de selección. |

## 2. Cómo se construye hoy la interfaz

- MAUI 10.0.120, aplicación Android nativa y pantalla raíz `NavigationPage`. `InfinityScript.Mobile.csproj:2-6`, `App.xaml.cs:4`.
- El tema oscuro se fuerza al iniciar. `App.xaml.cs:3`.
- `App.xaml:4-8` configura tipografía para `Label`, `Button`, `Entry`, `SearchBar` y `Picker`.
- `MauiProgram.cs:14-17` registra Instrument Sans Regular, Medium, SemiBold y Bold.
- La paleta compartida y las medidas principales viven en `app/Core/StudioVisualTokens.cs:6-20`.
- La mayoría de la interfaz se construye imperativamente en C# dentro de `WorkbenchPage` y sus archivos parciales.
- Inicio, editor y lectura reutilizan el mismo contenedor raíz. Las páginas secundarias utilizan la pila de navegación.
- `ExteriorViews.cs` aporta botones, tarjetas, filas, navegación y listas virtualizadas para el exterior.
- `StudioSheet` y `ExteriorSheet` mantienen separados los contenedores de herramientas y del exterior.
- `StudioDialog<T>` implementa las ventanas modales con contenido desplazable.
- La adaptación depende principalmente de umbrales de anchura de 380, 600, 700 y 840 dp.
- El editor conserva su propia fuente `scriptFont`, independiente de Instrument Sans. `WorkbenchPage.cs:161`.

## 3. Hallazgos

**HECHO** indica una condición comprobada directamente en el código. **INFERENCIA** identifica un riesgo de experiencia que necesita ejecución para confirmar su manifestación.

Los tamaños estiman el alcance de la corrección propuesta. S corresponde a un archivo, M a 2–4 archivos y L a 5 o más.

| ID | Prioridad | Evidencia | Archivo y línea | Efecto para el usuario | Mejora propuesta | Tamaño | Riesgo |
|---|---|---|---|---|---|---|---|
| A-01 | P1 | HECHO | `SceneReviewPage.cs:23-27,154-156,188-189` | Dos integrantes con el mismo nombre y rol producen etiquetas iguales. `IndexOf` devuelve la primera coincidencia, por lo que puede asignarse una observación a otra persona. | Seleccionar mediante un objeto con identidad estable y mostrar un dato diferenciador autorizado. Conservar los IDs actuales. | M | Alto. Asignaciones. |
| A-02 | P1 | INFERENCIA | `StudioLibrary.cs:45-48,89-91`; `ProductionCatalog.cs:62-65,76-77` | Las acciones Personajes, Buscar y Actualizar comparten una fila horizontal sin ajuste ni desplazamiento. En 320 dp quedan aproximadamente 280 dp tras los márgenes. Con texto ampliado pueden quedar acciones fuera del área útil. | Distribuir las acciones según el espacio medido, con dos filas o disposición vertical cuando sea necesario. | M | Bajo. Presentación. |
| A-03 | P1 | INFERENCIA | `StudioDialogs.cs:10-19,36-39` | El encabezado, mensaje y acciones ocupan filas automáticas fuera del desplazamiento. Con teclado abierto, orientación horizontal o texto al 200 %, el área editable puede quedar prácticamente sin altura. | Permitir desplazar también el encabezado cuando falte altura, adaptar las acciones y mantener visible el campo enfocado. | S | Medio. Afecta todos los diálogos. |
| A-04 | P1 | HECHO | `tools/Test-AndroidLayouts.py:27,95,112-115,130,142,164,170-176`; `tools/Test-AndroidLaunch.ps1:9-10,30-31`; `Exterior/ExteriorViews.cs:57`; `InfinityScript.Mobile.csproj:10` | El verificador de diseños exige «Tu biblioteca», mientras Inicio muestra «Tu estudio de historias». Ambos verificadores apuntan al paquete normal y la variante QA utiliza `.qa`. La regresión visual puede quedar bloqueada antes de evaluar la pantalla. | Parametrizar paquete y actividad, utilizar identificadores de automatización estables y actualizar las comprobaciones de Inicio. | M | Bajo. Solo verificadores. |
| A-05 | P2 | HECHO | `WorkbenchPage.cs:110`; `Exterior/ExteriorViews.cs:46`; `StudioSheet.cs:20`; `StudioPicker.cs:13` | El acceso a cuenta del editor mide 40 × 40 dp, frente a los 48 × 48 dp del exterior. Es un objetivo más pequeño precisamente durante la escritura. | Mantener el tamaño visual del avatar dentro de un objetivo de 48 dp. Comprobar que conserva el ancho disponible para el título. | S | Bajo. |
| A-06 | P2 | HECHO | `WorkbenchPage.cs:154,161,169`; `SceneReviewPage.cs:123-126` | Encabezado, bloques inactivos y estado de guardado se activan mediante gestos. Las casillas de restauración se acompañan de etiquetas separadas sin asociación semántica explícita. | Incorporar nombre, función, estado y activación mediante teclado y TalkBack. Asociar cada casilla con su escena sin modificar la selección. | M | Medio. Gestos y foco. |
| A-07 | P2 | HECHO | `Exterior/NightLibrary.cs:32-36,42,47-50`; `StudioPicker.cs:4-14` | Las temporadas se distinguen mediante color. El filtro tiene descripción fija «Tipo de guion» y abre por defecto un diálogo titulado «Elegir». La selección actual carece de una indicación semántica explícita en estos controles. | Añadir un marcador visible de selección, anunciar el valor actual y titular el diálogo «Tipo de guion». | M | Bajo. |
| A-08 | P2 | INFERENCIA | `WorkbenchPage.cs:135-169,241`; `EditorViewport.cs:7-20` | Seleccionar un bloque reconstruye la escena completa y sus controles. En escenas largas puede producir pausas, reposicionamiento y pérdida de continuidad del foco. | Medir primero una escena sintética larga. Actualizar únicamente los bloques cuya presentación cambia, preservando el contenedor, el cursor y el anclaje. | M | Alto. Editor y selección. |
| A-09 | P2 | HECHO | `SeasonSearchPage.cs:18,26,46-67,85-92`; `SceneReviewPage.cs:31-46,169-195`; `DriveQueuePage.cs:57-69,92-94` | Los resultados, observaciones y diagnósticos mantienen controles dentro de pilas desplazables. Mostrar más acumula vistas o reconstruye la página. | Utilizar `CollectionView` para estas listas, con cabeceras y plantillas reutilizables. Mantener la paginación y los identificadores existentes. | M | Medio. Navegación y reciclaje. |
| A-10 | P2 | INFERENCIA | `Exterior/ExteriorViews.cs:27-30,59,78`; `Exterior/NightLibrary.cs:25-27,39-45,54` | El enlace de filas decodifica imágenes Base64 sincrónicamente. Cada pulsación de búsqueda vuelve a recorrer los episodios y sustituye la lista. Inicio también consulta documentos de forma síncrona. Puede afectar al desplazamiento y al tiempo de respuesta. | Medir decodificación, introducir caché visual limitada, evitar trabajo repetido y aplicar una espera breve cancelable al filtrado de listas grandes. | M | Medio. Imágenes y resultados obsoletos. |
| A-11 | P2 | HECHO | `Exterior/ExteriorViews.cs:27`; `StudioLibrary.cs:15,28-35,53-59,81-86`; `ProductionCatalog.cs:68-75` | El mensaje genérico «No hay elementos que coincidan» sirve también para listas todavía vacías, catálogos ausentes y cambios de cuenta. Puede coexistir con mensajes de carga o desconexión. | Separar carga, producción vacía, búsqueda sin coincidencias, catálogo no descargado, desconexión y acceso perdido. Mostrar una acción pertinente en cada estado. | M | Bajo si se conserva la lógica de acceso. |
| A-12 | P2 | HECHO | `SceneReviewPage.cs:39-50,162-169,198-199`; `SeasonSearchPage.cs:41-46,66,78-95,99-106` | La bandeja espera la consulta antes de mostrarse. La búsqueda de texto carece del indicador explícito que sí existe en estadísticas. El filtro de asignadas puede quedar vacío aunque existan pendientes de otros integrantes. | Mostrar la página con estado de carga, indicar la consulta activa y calcular el vacío después de aplicar los filtros. Añadir reintento local. | M | Medio. Consultas asíncronas. |
| A-13 | P2 | HECHO | `ProductionCatalog.cs:139-155,160-165` | Para gestionar alias se solicita escribir una lista JSON. La validación presenta terminología técnica al personal editorial. | Presentar una lista de alias editable mediante Añadir y Quitar. Serializar al formato actual y conservar exactamente los valores existentes. | S | Medio. Compatibilidad de fichas. |
| A-14 | P2 | INFERENCIA | `Platforms/Android/MainActivity.cs:7-10`; `WorkbenchPage.cs:50,167-169`; `Exterior/ExteriorSheet.cs:11`; `StudioSheet.cs:17`; `StudioDialogs.cs:13-17` | Se combinan áreas seguras completas, `AdjustResize` y varias filas automáticas. Falta evidencia de que las acciones inferiores y el campo activo permanecen visibles con las barras del sistema y el teclado en API 36. | Verificar los márgenes efectivos en navegación gestual y de tres botones, teclado abierto y cerrado, recorte de pantalla y multiventana antes de ajustar los insets. | M | Alto si se modifica globalmente. |
| A-15 | P3 | HECHO | `app/Core/StudioVisualTokens.cs:6-20`; `Exterior/ExteriorViews.cs:13-20`; `Exterior/ExteriorSheet.cs:11-14`; `StudioSheet.cs:17-23`; `StudioDialogs.cs:13-19`; `WorkbenchPage.cs:91-95` | Hay varias implementaciones de botones, cabeceras y radios, con tamaños, colores y espacios escritos a mano. Una revisión visual exige modificar muchos puntos. | Extraer estilos de presentación y medidas Android comunes, conservando explícitamente las variantes del editor, exterior y diálogos. | L | Medio. Cambios visuales transversales. |
| A-16 | P3 | HECHO | `WorkbenchPage.cs:111,116`; `DriveAutosave.cs:76-86`; `Exterior/ExteriorViews.cs:51,60-63`; `StudioLibrary.cs:10,40` | «Biblioteca» devuelve a Inicio. «Estudio» abre Producciones, mientras «Producción» abre el tablero de etapas. La proximidad de nombres dificulta anticipar el destino. | Usar «Volver al inicio», «Producciones» y «Tablero de producción» en los lugares correspondientes. Mantener la navegación y el comportamiento de Atrás. | M | Bajo. Actualizar automatización. |
| A-17 | P3 | HECHO | `Exterior/ExteriorViews.cs:57,63`; `WorkbenchPage.cs:167`; `Exterior/NightLibrary.cs:52-66`; `ProductionPages.cs:18` | A 800 dp Inicio ya utiliza barra lateral y el editor muestra referencias, pero biblioteca y tablero conservan sus variantes estrechas hasta 840 dp. | Definir criterios explícitos para tableta intermedia y probar 600, 700, 800 y 840 dp. Ajustar primero las superficies exteriores. | M | Bajo si se preserva el editor. |

### Contraste comprobado

Cálculo mediante luminancia relativa sRGB y relación `(Lmáx + 0,05) / (Lmín + 0,05)`. Valores opacos, sin considerar antialiasing, opacidad aplicada por estado ni composición del sistema.

| Uso | Primer color | Segundo color | Contraste | Evaluación |
|---|---|---|---:|---|
| Texto principal sobre fondo | `#EEEAF2` | `#111317` | **15,66:1** | Excelente. |
| Texto secundario sobre superficie | `#B9B5C3` | `#1B1D23` | **8,39:1** | Excelente. |
| Acción principal exterior | `#211333` | `#C9ACFA` | **8,93:1** | Excelente. |
| Acción principal de diálogo | `#211334` | `#C2ACFF` | **8,81:1** | Excelente, aunque utiliza otra paleta. |
| Fondo de temporada seleccionada frente al fondo general | `#30283E` | `#111317` | **1,33:1** | Diferenciación débil sin otro indicador. |
| Texto de temporada seleccionada frente al texto no seleccionado | `#C9ACFA` | `#B9B5C3` | **1,03:1** | Prácticamente la misma luminancia. |

Fuentes de color en `app/Core/StudioVisualTokens.cs:7-16`, `StudioDialogs.cs:19` y `Exterior/NightLibrary.cs:42`.

El problema de A-07 es la identificación del estado seleccionado. Los dos textos individualmente tienen buen contraste sobre sus fondos.

Los colores personalizados de personajes requieren una comprobación adicional. `ProductionCatalog.cs:160-161` valida el formato hexadecimal y `WorkbenchPage.cs:159-163` aplica el color del personaje sobre superficies oscuras. Un color válido como `#201D29` sobre el fondo activo `#201D29` produce **1,00:1**. Es un caso límite calculado, no un personaje real inspeccionado. Se puede aplicar un color alternativo únicamente en la representación de la interfaz.

### Evaluación por dispositivo y accesibilidad

| Condición | Evidencia de implementación | Evaluación pendiente |
|---|---|---|
| Teléfono de 320 dp | Herramientas compactas por debajo de 380 dp. `WorkbenchPage.cs:169`. | Acciones de producción, filtros, diálogos y etiquetas largas. |
| Teléfono de 360 dp | Navegación inferior y búsqueda que contrae cabecera. `Exterior/ExteriorViews.cs:57-63`; `Exterior/NightLibrary.cs:52-54`. | Altura disponible durante escritura y edición de diálogos. |
| Teclado abierto | `AdjustResize` y ocultación explícita al entrar en lectura. `MainActivity.cs:10`; `ScriptReader.cs:17-21`. | Campo activo, acciones inferiores y retorno del foco con teclado físico y virtual. |
| Botón Atrás | Lectura → editor → inicio, con tratamiento de publicación pendiente. `DriveAutosave.cs:76-86`. Los modales cancelan en `StudioDialogs.cs:22-23`. | Atrás con teclado abierto, navegación predictiva y regreso desde fichas o revisiones. |
| Tableta | Barra lateral desde 600 dp, referencia desde 700 dp y biblioteca ancha desde 840 dp. | Tableta de 800 dp, multiventana y cambios de tamaño durante una consulta. |
| Texto al 130 % | Hay antecedentes documentados y escenario de 320 dp. `tools/Test-AndroidLayouts.py:117-122`. | Repetir sobre las nuevas superficies de la versión 0.10.0. |
| Texto al 200 % | No aparece en la matriz del verificador de diseños. `tools/Test-AndroidLayouts.py:117-122`. | Todas las pantallas prioritarias, especialmente confirmaciones, filtros y restauración. |
| TalkBack | Existen descripciones explícitas para numerosos botones e indicadores. `WorkbenchPage.cs:95`; `Exterior/ExteriorViews.cs:40,46,52`. | Orden, acciones personalizadas, selección, anuncios de estado y foco después de reconstrucciones. |
| Objetivos de 48 dp | Los botones comunes usan mínimo 48 dp. `WorkbenchPage.cs:93-95`; `Exterior/ExteriorViews.cs:16`. | Corregir el avatar de 40 dp y medir áreas táctiles efectivas de etiquetas y casillas. |
| Edge-to-edge, API 36 | `SafeAreaEdges.All` en los principales contenedores y `AdjustResize` en la actividad. | Comprobar las barras reales, los recortes y la interacción entre IME y áreas seguras. |

### Paridad con Windows

Comparación acotada a funciones cuya construcción quedó comprobada en ambos clientes.

| Función | Windows | Android | Diferencia relevante |
|---|---|---|---|
| Documentos simultáneos | `app/DocumentTabs.cs:39-54` mantiene varias sesiones y pestañas con cierre individual. | `WorkbenchPage.cs:23-25,105,130-137` utiliza un espacio de trabajo activo y reconstruye la vista. | Android carece de una barra equivalente de pestañas en esta interfaz. Incorporarla **requiere decisión de Ramón** por su relación con el estado y guardado. |
| Búsqueda desde la biblioteca | `app/Exterior/StudioLibraryNight.cs:62` ofrece «Buscar proyectos o guiones». | `StudioLibrary.cs:13-35` lista producciones y `Exterior/NightLibrary.cs:33-45` busca dentro de la temporada seleccionada. | Android exige entrar antes en una producción para filtrar episodios. |
| Navegación lateral | `app/Exterior/StudioLibraryNight.cs:41-42,68-69` ajusta columnas de navegación y proyecto. | `Exterior/ExteriorViews.cs:57-63`; `Exterior/NightLibrary.cs:55-65` activa navegación y temporadas laterales en tamaños distintos. | La tableta intermedia recibe una experiencia parcialmente expandida. |
| Búsqueda de temporada | `app/Exterior/StudioLibraryNight.cs:142` presenta una acción con nombre completo. | `StudioLibrary.cs:90`; `SeasonSearchPage.cs:17-21` presenta «Buscar» y después tres modalidades. | La función existe en ambos. Android comunica menos información antes de abrirla. |

## 4. Qué funciona bien y debe conservarse

| Elemento | Evidencia | Motivo para conservarlo |
|---|---|---|
| Identidad Foco nocturno | `app/Core/StudioVisualTokens.cs:6-20`; `MauiProgram.cs:14-17` | Paleta coherente, buen contraste de lectura y tipografía real empaquetada. |
| Fuente independiente del manuscrito | `WorkbenchPage.cs:161` | Respeta la configuración de escritura. |
| Separación del exterior y editor | `Exterior/ExteriorViews.cs:11`; `Exterior/ExteriorSheet.cs:3-4` | Permite renovar la biblioteca sin arrastrar cambios a la escritura. |
| Listas exteriores virtualizadas | `Exterior/ExteriorViews.cs:25-32` | Base adecuada para bibliotecas y repartos grandes. |
| Búsqueda compacta | `Exterior/NightLibrary.cs:52-54` | Recupera espacio vertical al abrir el teclado. |
| Conservación de filtros | `Exterior/NightLibrary.cs:9-17,39-40` | Mantiene consulta, categoría y temporada según el contexto. |
| Modo de lectura | `ScriptReader.cs:12-35,56-95` | Conserva selección, posición del cursor y desplazamiento de lectura. |
| Anclaje del editor | `EditorViewport.cs:7-20` | Mantiene posiciones por escena y admite navegación hacia un bloque concreto. |
| Seguridad al abandonar el editor | `DriveAutosave.cs:76-86` | Informa cuando hay publicación pendiente y permite seguir escribiendo. |
| Acceso antes de consultar la red | `AccountRecovery.cs:98-101` | La cuenta se presenta antes de completar la consulta remota. |
| Explicación de conflictos | `DriveConflictPage.cs:42-54` | Identifica las dos versiones y explica la conservación de copias. |
| Protección de consultas | `SeasonSearchPage.cs:33-45,75-96` | Incluye cancelación, comprobación de cuenta y descarte de respuestas antiguas. |
| Controles de permisos | `ProductionCatalog.cs:66-77,112-117`; `SceneReviewPage.cs:120,149,181` | La presentación distingue capacidades de lectura, edición y revisión. |
| Recursos de marca | `Exterior/ExteriorViews.cs:38,45`; `Exterior/NightLibrary.cs:24-28` | Se reutilizan logo y carátulas con `AspectFit` en sus respectivas superficies. |

## 5. Agrupación propuesta en lotes independientes

### Lote 1. Recuperar la cobertura visual

**Hallazgo** A-04.

**Archivos**

- `tools/Test-AndroidLaunch.ps1`
- `tools/Test-AndroidLayouts.py`
- `app/Mobile/VisualReviewFixture.cs`, para ampliar escenarios.
- `app/Mobile/Exterior/ExteriorViews.cs`, si se introducen identificadores de automatización.

**Resultado esperado:** verificadores utilizables con el paquete QA, identificación estable de las pantallas y matriz ampliada de tamaños.

**Prioridad recomendada:** primero. Facilita verificar todos los lotes siguientes.

### Lote 2. Biblioteca, navegación y estados

**Hallazgos** A-02, A-07, A-11, A-16 y A-17.

**Archivos**

- `StudioLibrary.cs`
- `ProductionCatalog.cs`
- `Exterior/ExteriorViews.cs`
- `Exterior/NightLibrary.cs`
- `StudioPicker.cs`
- `ProductionPages.cs`
- `WorkbenchPage.cs`, exclusivamente para el nombre accesible del regreso.

**Resultado esperado:** controles adaptables, navegación comprensible, selección identificable y estados diferenciados de carga, vacío, desconexión y acceso.

### Lote 3. Accesibilidad y adaptación de controles

**Hallazgos** A-03, A-05, A-06 y A-14.

**Archivos**

- `StudioDialogs.cs`
- `WorkbenchPage.cs`
- `SceneReviewPage.cs`
- `StudioSheet.cs`
- `Exterior/ExteriorSheet.cs`
- `Platforms/Android/MainActivity.cs`, únicamente si las pruebas justifican un ajuste global.

**Resultado esperado:** interacción completa con texto ampliado, teclado, TalkBack, objetivos táctiles y barras del sistema.

Se debe conservar la disposición actual del editor.

### Lote 4. Revisión editorial y formularios

**Hallazgos** A-01, A-12 y A-13.

**Archivos**

- `SceneReviewPage.cs`
- `SeasonSearchPage.cs`
- `ProductionCatalog.cs`
- `StudioDialogs.cs`

**Resultado esperado:** asignación inequívoca, consultas comprensibles y edición de alias sin exponer JSON como formato de interacción.

La representación serializada y los IDs deben permanecer intactos.

### Lote 5. Rendimiento de listas y escritura

**Hallazgos** A-08, A-09 y A-10.

**Archivos**

- `WorkbenchPage.cs`
- `EditorViewport.cs`
- `Exterior/ExteriorViews.cs`
- `Exterior/NightLibrary.cs`
- `SeasonSearchPage.cs`
- `SceneReviewPage.cs`
- `DriveQueuePage.cs`

**Resultado esperado:** menos reconstrucciones, menor trabajo síncrono y listas que mantengan fluidez conforme aumente el contenido.

Conviene dividir la ejecución interna en listas exteriores y editor. La optimización del editor tiene el mayor riesgo de regresión de toda la renovación.

### Lote 6. Consolidación visual

**Hallazgo** A-15.

**Archivos**

- `App.xaml`
- `Exterior/ExteriorViews.cs`
- `Exterior/ExteriorSheet.cs`
- `StudioSheet.cs`
- `StudioDialogs.cs`
- `StudioPicker.cs`
- `WorkbenchPage.cs`

**Resultado esperado:** tamaños, espaciado, radios y colores reutilizables con variantes explícitas para cada superficie.

`app/Core/StudioVisualTokens.cs` debe utilizarse inicialmente como referencia compartida. Cambiar sus valores afectaría también a Windows y exige coordinación entre clientes.

### Solapamientos entre lotes

| Archivo | Lotes que lo comparten |
|---|---|
| `WorkbenchPage.cs` | 2, 3, 5 y 6 |
| `Exterior/ExteriorViews.cs` | 1, 2, 5 y 6 |
| `Exterior/NightLibrary.cs` | 2 y 5 |
| `ProductionCatalog.cs` | 2 y 4 |
| `SceneReviewPage.cs` | 3, 4 y 5 |
| `SeasonSearchPage.cs` | 4 y 5 |
| `StudioDialogs.cs` | 3, 4 y 6 |
| `StudioSheet.cs` | 3 y 6 |
| `Exterior/ExteriorSheet.cs` | 3 y 6 |
| `StudioPicker.cs` | 2 y 6 |

Los lotes se pueden aceptar por separado. Conviene evitar modificaciones simultáneas sobre `WorkbenchPage.cs`, `ExteriorViews.cs` y `SceneReviewPage.cs`, especialmente porque varios métodos concentran toda la construcción de la pantalla en una única línea física.

## 6. Cómo comprobar cada lote

### Cobertura existente

| Verificador | Qué comprueba actualmente | Limitaciones |
|---|---|---|
| `VisualReviewFixture.cs:9-24,38-44,78-104,120-122` | Escenarios de inicio, biblioteca, editor, lectura, personajes, producción, revisiones y sincronización. | Requiere paquete `.qa` y dispositivo virtual. Los escenarios disponibles no equivalen a aserciones visuales completas. |
| `MaintenanceQa.cs:9-21,51-66` | Recorrido de mantenimiento, apertura, edición y comprobación de una revisión descargada. | Necesita entorno de ensayo configurado. Su finalidad principal es funcional. |
| `tools/Test-AndroidLaunch.ps1:7-34` | Instalación, arranque, proceso vivo, ausencia de cierre y detección de Inicio utilizable. | Paquete y actividad fijos. No comprueba la geometría completa ni la accesibilidad. |
| `tools/Test-AndroidLayouts.py:35-48,95-115,117-165,170-191` | Capturas y XML, creación y reapertura, navegación, tamaños, cuenta, herramientas y restauración de configuración. | Selectores desactualizados, paquete fijo, falta 200 %, ausencia de TalkBack y cobertura limitada de pantallas recientes. |

### Matriz histórica y actual

La documentación de `design/ui-ux-2026-11/05_IMPLEMENTACION_Y_VALIDACION.md:52-60` recoge pruebas anteriores en API 29 y 36, teléfono compacto y tableta, incluyendo fuente al 130 %. También deja pendientes TalkBack, dispositivos físicos y medición móvil con mil documentos.

`design-qa.md:14-16,23-24,42` recoge validaciones posteriores de la biblioteca Foco nocturno, búsqueda con teclado y editor.

`handoff.md:69-73` documenta una actualización en emulador Android 16 hasta 0.10.0, con limitaciones funcionales y de validación física.

Estas evidencias son de versiones y recorridos diferentes. No acreditan conjuntamente la interfaz actual.

### Comprobaciones por lote

| Lote | Reutilizar | Añadir para aceptar el lote |
|---|---|---|
| **1. Verificadores** | `Test-AndroidLaunch.ps1`, `Test-AndroidLayouts.py`, `visual-home`. | Probar resolución de paquete QA, actividad y pantalla inicial. Confirmar que un fallo deliberado de selector produce un fallo explícito y que la escala se restaura. |
| **2. Biblioteca** | `visual-home`, `visual-library`, `visual-characters`, `project-cast`, `workflow-board`. | Producción vacía, acceso caducado, conexión ausente, búsqueda sin resultados, temporada seleccionada y acciones accesibles a 320 dp. |
| **3. Accesibilidad** | `visual-editor`, `visual-reader`, `scene-reviews`, creación y reapertura del verificador Python. | TalkBack real, teclado físico, texto al 200 %, navegación gestual y de tres botones, campos visibles con IME y medición de objetivos de 48 dp. |
| **4. Revisión editorial** | `scene-reviews`, `project-cast`, `workflow-detail`. | Integrantes con nombre y rol idénticos, alias con comillas y acentos, filtros vacíos, consultas lentas, errores y cancelación de búsquedas. Verificar que los IDs conservados son los correctos. |
| **5. Rendimiento** | `visual-library`, `visual-editor`, `visual-reader`, `sync-panel`, `MaintenanceQa.cs` en entorno aislado. | Catálogo sintético de 1.000 episodios, escena extensa, imágenes de referencia grandes, cientos de observaciones y varias páginas de resultados. Medir tiempos, memoria, fotogramas lentos, posición y cursor antes y después. |
| **6. Consolidación** | Todos los escenarios visuales anteriores. | Comparación por pantalla, revisión de estados normal, pulsado, deshabilitado, seleccionado y enfocado. Comprobar que la fuente y geometría del manuscrito permanecen iguales. |

### Matriz mínima adicional propuesta

| Perfil | Escalas de texto | Recorrido imprescindible |
|---|---|---|
| 320 × 640 dp | 100 %, 130 %, 200 % | Inicio, producción, biblioteca, diálogo, ficha y editor con teclado. |
| 360 × 640 dp | 100 %, 130 %, 200 % | Biblioteca, búsqueda, apertura, escritura, lectura y Atrás. |
| 600–700 dp | 100 %, 130 % | Cambio entre navegación inferior y lateral, multiventana. |
| 800 dp | 100 %, 130 %, 200 % | Biblioteca, producción, ficha y referencias del editor. |
| 840–1067 dp | 100 %, 130 %, 200 % | Temporadas laterales, carátula, tablero y rotación. |
| Horizontal con IME | 100 %, 130 %, 200 % | Confirmaciones, edición extensa, búsqueda y escritura. |

Repetir los recorridos críticos en API 29 y API 36. Para aceptación física, utilizar los dispositivos definidos por el proyecto en `design/ui-ux-2026-11/02_PROPUESTA_Y_PLAN.md:160` — Poco X7, Motorola G75 y Galaxy Tab S6 Lite.

### Cambios que requieren decisión de Ramón

- **Requiere decisión de Ramón:** modificar la disposición del editor, sustituir sus barras, introducir pestañas de documentos o cambiar el modelo de navegación que afecte al ciclo de vida del documento.
- **Requiere decisión de Ramón:** cambiar la fuente del manuscrito o imponer Instrument Sans al contenido escrito.
- **Requiere decisión de Ramón:** alterar guardado, sincronización, permisos, resolución de conflictos o la forma persistida de fichas e identificadores.
- **Requiere decisión de Ramón:** modificar los colores almacenados de los personajes para corregir contraste. Una adaptación visual temporal puede realizarse conservando los datos.
- **Requiere decisión de Ramón:** sustituir el logo o las carátulas existentes.

Los restantes cambios propuestos pueden plantearse dentro de la capa de presentación, manteniendo sus contratos funcionales.

## 7. Lo que no pude comprobar

- No ejecuté compilaciones, emuladores, verificadores ni aplicaciones. La revisión solicitada fue exclusivamente de código y sin creación de archivos.
- No comprobé visualmente recortes, superposiciones, saltos de desplazamiento, orden efectivo de foco, comportamiento de TalkBack ni latencia. Los riesgos correspondientes están marcados como inferencias.
- No inspeccioné el APK ni su manifiesto combinado. El proyecto declara `net10.0-android` y mínimo API 29 en `InfinityScript.Mobile.csproj:2`. Tomé target 36 como condición proporcionada para la revisión, sin verificar el valor efectivo del paquete generado.
- No comprobé el comportamiento de navegación predictiva, barras del sistema o teclado en dispositivos físicos.
- No accedí a producción, cuentas, guiones, sesiones, claves, secretos ni directorios excluidos.
- El índice `D-InfinityScript` correspondía a la ruta y rama solicitadas, con generación del 18 de diciembre de 2026 a las 21:22:01 UTC. La comprobación de cobertura de los archivos consultados no notificó discrepancias de metadatos. El archivo local de instrucciones de `codebase-memory` devolvió acceso denegado. Utilicé directamente sus herramientas de grafo y contrasté los resultados en los archivos fuente.
- La tabla de paridad es deliberadamente limitada. Esta revisión se concentró en Android y no constituye una auditoría completa de Windows ni de administración web.

**Conclusión:** conservar Foco nocturno, Instrument Sans y la estructura de escritura. La mayor mejora inmediata procede de recuperar los verificadores, hacer adaptables las acciones y diálogos, resolver la selección ambigua de responsables y proporcionar estados accesibles y comprensibles. La optimización del editor debe abordarse después de disponer de mediciones reproducibles.

