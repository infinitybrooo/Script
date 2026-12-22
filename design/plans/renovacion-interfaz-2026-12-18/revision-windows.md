# Revisión de interfaz · Windows WPF · Infinity Script 1.12

**Base revisada:** `main` · `5dcf0a1` · 18 de diciembre de 2026.  
**Alcance:** código fuente WPF de primer nivel de `app/` y `app/Core/StudioVisualTokens.cs`. Revisión estática, en solo lectura.

La prioridad de la renovación debería ser completar la experiencia de las herramientas de producción de la 1.12, reducir interrupciones durante la escritura y extender la coherencia de Foco nocturno a las ventanas secundarias. La disposición actual del editor puede conservarse.

## 1. Inventario

Las rutas de código de este informe son relativas a `app/`. Cuando una pantalla se construye dentro de un método, indico la línea de creación de la ventana o de la vista.

### Pantallas principales y navegación

| Pantalla | Constructor o montaje | Función |
|---|---|---|
| Ventana principal | `MainWindow.xaml.cs:47`, `MainWindow.xaml:1` | Contenedor del inicio, editor, pestañas y herramientas. |
| Inicio y biblioteca | `StudioLibrary.cs:58-69` | Construye `StudioLibraryView` con las acciones de apertura, creación, importación y navegación. |
| Recientes | `StudioLibrary.cs:91-95` | Consulta documentos recientes y permite cambiar la carpeta de trabajo. |
| Editor del guion | `MainWindow.xaml:16-32`, `ContinuousEditor.cs:38-60` | Navegación por escenas, edición continua y selectores de bloque. |
| Estructura | `MainWindow.xaml:17`, `StudioWorkspace.cs:41` | Espacio de trabajo estructural dentro del editor. |
| Personajes integrados | `StudioWorkspace.cs:56` | Monta `CharacterPanel` con reparto y estadísticas del documento. |
| Referencias | `MainWindow.xaml:19`, `StudioWorkspace.cs:41` | Consulta referencias dentro del espacio de trabajo. |
| Participación y diálogos | `MainWindow.xaml:45`, `MainWindow.xaml.cs:294-305` | Resumen estadístico y desglose por personaje. |
| Pestañas de documentos | `DocumentTabs.cs:42-56` | Selección, identificación de cambios y cierre de documentos. |
| Visor de documentos | `DocumentViewerWindow.cs:20`, `SourceOpening.cs:17` | Consulta independiente de documentos y originales. |
| Vista previa | `MainWindow.xaml.cs:432` | Ventana independiente de lectura previa. |
| Tablero de producción | `ProductionWindow.cs:15-25` | Tablero, solicitudes y filtros de producción. |
| Detalle de producción | `ProductionWindow.cs:54` | Consulta de capítulo y acciones de workflow. |
| Descargas de producción | `ProductionDownloadWindow.cs:10` | Descarga de copias en distintos formatos. |
| Auditoría | `ProductionWindow.cs:82` | Consulta del historial administrativo. |
| Actualizaciones de Windows | `WindowsUpdatesWindow.cs:13,28` | Consulta y gestión de actualizaciones en una ventana reutilizable. |

### Ventanas modales propias

**Recuento estático: 29 diálogos propios distintos.** Encontré 40 llamadas a `ShowDialog()` sin argumentos en los archivos de primer nivel, excluyendo `*Verification.cs`. Desconté el diálogo de impresión y las invocaciones repetidas de una misma ventana. Tampoco cuento selectores del sistema, `MessageBox` ni las ventanas abiertas mediante `Show()`.

El recuento representa diseños de diálogo identificables en el código revisado. No implica que los 29 sean accesibles desde todos los perfiles.

| N.º | Diálogo | Constructor o montaje | Función |
|---:|---|---|---|
| 1 | Sincronización del estudio | `ApiSyncWindow.cs:20` | Estado de las copias, acciones y diagnóstico. |
| 2 | Resolver versiones | `ApiSyncWindow.cs:111` | Elección ante diferencias entre versiones. |
| 3 | Comparar versiones del guion | `ConflictReviewWindow.cs:13` | Revisión de conflictos colaborativos. |
| 4 | Conflicto local | `SceneDialogs.cs:32` | Decisión ante conflictos del documento. |
| 5 | Revisión de entrega | `DeliveryReviewWindow.cs:11` | Presentación de incidencias antes de continuar. |
| 6 | Buscar y reemplazar | `CommandTools.cs:50` | Búsqueda y sustitución en bloques del guion. |
| 7 | Buscar comando | `StudioWorkspace.cs:160` | Paleta de comandos. |
| 8 | Revisión de estructura | `StudioWorkspace.cs:175` | Consulta de problemas y navegación a bloques. |
| 9 | Unir escenas | `SceneDialogs.cs:14` | Selección del intervalo de escenas. |
| 10 | Hablante incidental | `StudioWorkspace.cs:76` | Identificación de un hablante incidental. |
| 11 | Datos del guion local | `StudioWorkspace.cs:109` | Edición de los metadatos del documento. |
| 12 | Datos de biblioteca | `StudioLibraryWindow.cs:22` | Identidad editorial y metadatos de biblioteca. |
| 13 | Incorporar copia | `StudioLibrary.cs:175` | Selección de la producción de destino. |
| 14 | Importación asistida | `StudioLibraryWindow.cs:38` | Asistencia para importar un PDF. |
| 15 | Importar Word | `WordChapterImport.cs:17` | Selección del modo de importación. |
| 16 | Revisar importación | `ImportReviewWindow.cs:15` | Resolución de ambigüedades de importación. |
| 17 | Progreso de apertura | `SourceOpening.cs:45` | Seguimiento y cancelación de la apertura. |
| 18 | Exportar | `ExportWindow.cs:11` | Selección del formato y opciones de exportación. |
| 19 | Carpeta de Drive | `DriveFolderWindow.cs:11` | Configuración de carpeta y copias. |
| 20 | Drive avanzado | `DriveWindow.cs:25` | Respaldo y restauración. |
| 21 | Cuenta exterior | `StudioLibrary.cs:20` | Perfil y acceso a administración. |
| 22 | Administración del estudio | `StudioAccountWindow.cs:27` | Proyectos, acceso y configuración del estudio. |
| 23 | Asistente de producción | `StudioProjectWizard.cs:48` | Configuración de una producción. |
| 24 | Selector de carpeta de Drive | `StudioProjectWizard.cs:17` | Elección de ubicación para la producción. |
| 25 | Ficha de personaje | `CharacterBrowser.cs:19` | Consulta y edición del personaje. |
| 26 | Cambios en la ficha | `CharacterBrowser.cs:283` | Decisión sobre cambios pendientes. |
| 27 | Revisiones y observaciones | `SceneReviewWindow.cs:41` | Hitos, observaciones, comparación e impacto. |
| 28 | Buscar en la temporada | `SeasonSearchWindow.cs:13` | Búsqueda, continuidad y estadísticas de temporada. |
| 29 | Reorganizar episodios | `EpisodeNumberWindow.cs:92-96` | Renumeración, desplazamiento y revisión de episodios. |

### Cuáles estorban más

| Tratamiento propuesto | Ventanas |
|---|---|
| **Prioridad alta para reducir interrupciones** | Buscar y reemplazar, revisión de estructura, búsqueda de temporada, consulta de impacto y estadísticas. Son actividades de consulta que suelen alternarse con la lectura del guion. |
| **Simplificar recorridos encadenados** | Incorporar copia → metadatos, cuenta → administración → asistente → carpeta, renumeración → creación provisional. |
| **Conservar la confirmación modal** | Conflictos, restauración, cambios pendientes, revisión de importación y decisiones de entrega. |
| **Conservar el modelo independiente actual** | Tablero, detalle de producción, visor y actualizaciones. |

Hay también dos construcciones históricas que conviene distinguir de la navegación vigente, `HomeWindow.cs:10` y `StudioLibraryWindow.cs:13`. El recorrido principal observado utiliza `ShowStudioHome()` y `StudioLibraryView` en `DesktopFeatures.cs:57-62` y `StudioLibrary.cs:65-69`.

## 2. Cómo se construye hoy la interfaz

- WPF utiliza WPF-UI con tema oscuro y un diccionario global de recursos en `App.xaml:2-10`.
- Los tokens compartidos definen Instrument Sans, once colores, tamaños 35/15 y radios 10/8 en `Core/StudioVisualTokens.cs:4-20`.
- `WindowTheme.cs:10-24` aplica apariencia, fuente, icono según DPI y tratamiento de la ventana nativa.
- `StudioUi.cs:18-22` aporta componentes y estilos creados desde C#.
- Varias ventanas aplican además `ExteriorUi`, como `SeasonSearchWindow.cs:14` y `SceneReviewWindow.cs:42`.
- La ventana principal combina XAML declarativo con numerosos archivos parciales de `MainWindow`.
- Inicio y editor alternan su visibilidad dentro de la misma ventana mediante `StudioLibrary.cs:65-84`.
- Los espacios del editor modifican la visibilidad de paneles y columnas en `StudioWorkspace.cs:41,67-68`.
- Las pestañas se construyen imperativamente desde las sesiones en `DocumentTabs.cs:42-56`.
- Las herramientas secundarias se construyen mayoritariamente con `StackPanel`, `DockPanel`, `ScrollViewer` y controles creados desde C#.
- La actualización de algunas vistas consiste en borrar hijos y reconstruir controles completos.
- La producción combina ventanas independientes con diálogos modales. Las herramientas nuevas de temporada e impacto están integradas en diálogos existentes.

## 3. Hallazgos

**P1** bloquea o confunde una tarea. **P2** produce fricción clara. **P3** corresponde a pulido.

**S** ≤ 1 archivo · **M** 2–4 archivos · **L** ≥ 5 archivos.

Las filas marcadas como **INFERENCIA** parten de patrones comprobados en código cuyo efecto real requiere ejecutar WPF.

| ID | Prioridad | Evidencia | Archivo y línea | Efecto para quien usa la aplicación | Mejora propuesta | Tamaño | Riesgo |
|---|---|---|---|---|---|---|---|
| W-01 | P1 | HECHO | `SeasonSearchWindow.cs:58-62,116-121` | «Abrir aquí» cierra la búsqueda antes de comprobar que puede llegar al destino. Una escena inexistente produce un retorno silencioso y un bloque inexistente puede llevar al primero de la escena. | Mostrar explícitamente si se encontró el documento, la escena y el bloque. Conservar la consulta y ofrecer volver a resultados cuando falle la localización. | M | Medio |
| W-02 | P1 | HECHO | `SeasonSearchWindow.cs:20-25,41,73-84,112-113` | Las estadísticas están dentro de «Buscar en la temporada», como tercer modo, y se ejecutan con un botón llamado «Buscar». El título permanece igual para las tres tareas. | Dar nombre propio a cada modo, actualizar título y acción principal. Usar «Calcular estadísticas» y «Consultar continuidad» cuando corresponda. | S | Bajo |
| W-03 | P1 | HECHO | `SceneReviewWindow.cs:67-88,127` | Con menos de dos revisiones desaparece la comparación y, con ella, el acceso al impacto. La persona no recibe en esa sección una explicación del requisito. | Mantener visible la sección de comparación con un estado vacío que explique cuántas revisiones faltan y qué puede hacer según su permiso actual. | S | Bajo |
| W-04 | P1 | HECHO | `CommandTools.cs:46,60-62` | La lista de coincidencias indica «Doble clic para ir al texto» y la activación observada depende de `MouseDoubleClick`. La navegación por teclado queda incompleta en esta tarea. | Compartir una acción «Ir a la coincidencia» entre Enter, doble clic y un botón identificable. Conservar el foco al regresar al texto. | S | Bajo |
| W-05 | P2 | HECHO | `SeasonSearchWindow.cs:44-71,79-100` | La búsqueda ordinaria deshabilita el cuerpo durante la petición sin mostrar el progreso que sí existe para estadísticas. Los errores se presentan de manera diferente entre modos. | Unificar estados de consulta, progreso, interrupción, error y reintento. Mantener visible la consulta y diferenciar falta de conexión cuando el servicio ya lo indique. | S | Bajo |
| W-06 | P2 | HECHO | `SeasonSearchWindow.cs:15-16,27,51-68,87-96` | Los resultados se agregan a un `StackPanel`. Las estadísticas se muestran por lotes de 50, pero los controles anteriores permanecen. El usuario acumula una página cada vez más larga. | Lista con virtualización y elementos reutilizables. Mantener filtros, posición, omisiones y paginación del servicio. | M | Medio |
| W-07 | P2 | HECHO | `SceneReviewWindow.cs:80-117` | El impacto se inserta debajo de los selectores, con un filtro de reparto sin etiqueta visible propia y una sucesión de textos. La exportación depende del filtro seleccionado sin aclararlo en el botón. | Introducir encabezado de resultado, etiqueta «Personaje», resumen destacado y botón «Exportar selección a CSV» con alcance visible. | S | Bajo |
| W-08 | P2 | HECHO | `SceneReviewWindow.cs:53-62,85-98,110-117` | Una actualización de la bandeja borra y reconstruye el cuerpo. Los selectores vuelven a índices iniciales y el informe calculado deja de estar presente. | Conservar las revisiones seleccionadas por su identificador, el filtro y la posición. Si los datos cambian, indicar que debe recalcularse el informe. | S | Medio |
| W-09 | P2 | HECHO | `MainWindow.xaml:45`, `MainWindow.xaml.cs:297-305` | El desglose de participación presenta el nombre y una cifra sin etiqueta junto a él. El detalle utiliza 11 DIP. El resumen contiene varias categorías que no se distinguen visualmente en las filas. | Etiquetar claramente parlamentos, palabras y escenas. Alinear cifras y reforzar la jerarquía del resumen usando únicamente métricas disponibles. | M | Bajo |
| W-10 | P2 | INFERENCIA | `ContinuousEditor.cs:67-73,120-127`, `MainWindow.xaml.cs:192-199,294-305`, `DocumentTabs.cs:42-56` | Una edición puede recorrer los párrafos, volver a generar etiquetas de escenas, reconstruir pestañas y recalcular estadísticas. En documentos extensos podría sentirse retardo al escribir. | Medir el coste y separar la actualización visual inmediata de los recálculos secundarios. Actualizar solamente la pestaña afectada y diferir estadísticas invisibles. | M | Alto |
| W-11 | P2 | INFERENCIA | `ProductionWindow.cs:10,23-25,33-42` | Escribir en búsqueda o redimensionar la ventana ejecuta `Render()`, que vacía y reconstruye tarjetas. Una producción extensa podría perder fluidez y posición visual. | Aplicar una espera breve al filtro, reutilizar elementos y reconstruir la composición únicamente cuando cambie el intervalo de ancho. | M | Medio |
| W-12 | P2 | INFERENCIA | `MainWindow.xaml:1`, `SeasonSearchWindow.cs:13`, `SceneReviewWindow.cs:41`, `EpisodeNumberWindow.cs:72-81,95,100-119` | Las ventanas nuevas solicitan alturas de 760, 780 y 800 DIP. En pantallas pequeñas o con escalado elevado podrían quedar acciones fuera del área útil. Renumeración añade un pie con numerosos controles y mínimos propios. | Adaptar dimensiones iniciales al área disponible del monitor. Mantener acciones esenciales visibles y desplazar el contenido central. | M | Medio |
| W-13 | P2 | HECHO | `App.xaml:4-8,15`, `Core/StudioVisualTokens.cs:8-16` | El borde normal del campo de texto tiene una separación visual pequeña respecto del fondo. El foco sí se distingue claramente. | Crear un recurso específico para el contorno interactivo normal y conservar el acento actual al enfocar. | M | Bajo |
| W-14 | P2 | HECHO | `SeasonSearchWindow.cs:20-33`, `SceneReviewWindow.cs:80-85,99-100`, `EpisodeNumberWindow.cs:79-81,105-107` | Los selectores y campos numéricos se acompañan de textos independientes. En esas construcciones no se establece una asociación explícita mediante `LabeledBy` o un nombre de automatización. | Asociar cada campo con su etiqueta, nombrar filtros y anunciar resultados, errores y cambios de estado mediante automatización WPF. | M | Bajo |
| W-15 | P2 | HECHO | `StudioLibrary.cs:69,166,176,184,191` | Hay cadenas dañadas como `Â·`, `Â¿Continuar` e `ImportaciÃ³n`. Afectan títulos y confirmaciones de importación. | Corregir los literales en UTF-8 y añadir una comprobación de texto deteriorado en recursos y cadenas visibles. | S | Bajo |
| W-16 | P2 | HECHO | `App.xaml:9-10,15`, `WindowTheme.cs:14-15`, `MainWindow.xaml:1`, `StudioUi.cs:22`, `Core/StudioVisualTokens.cs:17-20` | La base de interfaz está repetida en 14 DIP cuando el token de cuerpo es 15. El campo de texto usa radio 10 y el token de control establece 8. Mantener el tema exige localizar valores en varios sitios. | Centralizar recursos semánticos para interfaz exterior, texto auxiliar, campos, espaciados y radios. Migrar por superficies, preservando el manuscrito. | L | Medio |
| W-17 | P2 | INFERENCIA | `DocumentTabs.cs:49-54`, `MainWindow.xaml:5-6`, `EpisodeNumberWindow.cs:79-81` | El cierre de pestaña tiene relleno vertical de 0/1 y los campos de intervalo miden 46 DIP de ancho. Los objetivos podrían resultar incómodos con tacto, lápiz o texto ampliado. | Definir áreas de interacción mínimas para acciones compactas y ampliar la superficie pulsable sin aumentar innecesariamente el símbolo. | M | Medio |
| W-18 | P3 | HECHO | `DesktopFeatures.cs:57-67`, `HomeWindow.cs:10`, `StudioLibraryWindow.cs:13`, `StudioLibrary.cs:58-69,91-95`, `CharacterBrowser.cs:19,102` | Conviven construcciones históricas de inicio y biblioteca, vistas actuales y distintas formas de alojar fichas. Aumenta el coste de localizar dónde cambiar una pantalla y comprobar todas sus variantes. | Documentar el recorrido activo, separar componentes reutilizables y retirar implementaciones históricas únicamente después de verificar sus consumidores y pruebas. | L | Medio |

**Distribución:** 4 P1 · 13 P2 · 1 P3.

### Contraste calculado

Los siguientes valores se calcularon a partir de los colores reales de `App.xaml:4-8,15` y `Core/StudioVisualTokens.cs:7-16`, mediante luminancia relativa sRGB y la relación `(Lmayor + 0,05) / (Lmenor + 0,05)`.

| Elemento | Primer color | Fondo | Contraste |
|---|---|---|---:|
| Texto principal sobre panel | `#EEEAF2` | `#1B1D23` | **14,19:1** |
| Texto secundario sobre panel | `#B9B5C3` | `#1B1D23` | **8,39:1** |
| Texto principal en campo | `#EEEAF2` | `#24252E` | **12,82:1** |
| Texto secundario en campo | `#B9B5C3` | `#24252E` | **7,59:1** |
| Borde normal respecto del campo | `#3C3B45` | `#24252E` | **1,38:1** |
| Borde normal respecto del panel | `#3C3B45` | `#1B1D23` | **1,53:1** |
| Borde enfocado respecto del campo | `#C9ACFA` | `#24252E` | **7,81:1** |

El texto principal y secundario ofrece una base sólida. La intervención prioritaria debería limitarse a los límites de controles interactivos que dependen de ese borde para distinguirse. Estas mediciones no incluyen composición con opacidad, antialiasing ni estados deshabilitados.

### Observaciones específicas de la 1.12

Las tres experiencias tienen una jerarquía diferente pese a compartir una finalidad de consulta.

| Experiencia | Construcción actual | Dirección recomendada |
|---|---|---|
| Estadísticas del documento | Pestaña «Diálogos» → «Participación», `MainWindow.xaml:45`. | Resumen legible y desglose comparable dentro del inspector existente. |
| Estadísticas de temporada | Diálogo de búsqueda → selector de modo → «Buscar», `SeasonSearchWindow.cs:20,73-96`. | Acceso identificable, progreso, resumen y lista de resultados reutilizable. |
| Impacto de producción | Revisiones → comparación → impacto → reparto → CSV, `SceneReviewWindow.cs:78-117`. | Sección independiente dentro de revisiones, con requisitos, alcance y resultados claramente identificados. |

Hay una discrepancia que conviene resolver antes de redactar el plan definitivo. `handoff.md:55` describe estadísticas por personaje con exportación CSV en ambos clientes. Dentro del alcance revisado encontré la exportación de impacto en `SceneReviewWindow.cs:101-105`, la exportación general en `MainWindow.xaml.cs:425` y el desglose de participación en `MainWindow.xaml.cs:297-305`. No pude acreditar una superficie adicional específica de estadísticas por personaje con su propio CSV en los archivos autorizados.

## 4. Qué funciona bien y debe conservarse

| Elemento | Evidencia | Qué conservar |
|---|---|---|
| Dirección Foco nocturno | `App.xaml:3-9`, `design-qa.md:6-7,30-33` | Paleta oscura, Instrument Sans, marca, carátulas y recursos existentes. |
| Disposición del editor | `StudioWorkspace.cs:67-68`, `design-qa.md:43` | Navegación, papel, inspector y distribución del área de escritura. |
| Inicio integrado en la ventana | `StudioLibrary.cs:65-84` | Transición entre biblioteca y documento sin crear otra ventana principal. |
| Identificación accesible de pestañas | `DocumentTabs.cs:50-53` | Nombre de cierre asociado al título y referencia a Ctrl+W. |
| Foco en controles | `App.xaml:15,22`, `StudioWorkspace.cs:163` | Borde de foco visible, identificación de pestaña enfocada y foco inicial en la paleta. |
| Iconos según DPI | `WindowTheme.cs:17-20` | Selección del recurso apropiado al cambiar de escala. |
| Protección de identidad en consultas | `SeasonSearchWindow.cs:34-40`, `SceneReviewWindow.cs:52-58` | Validación del contexto de cuenta y documento durante las operaciones. |
| Permisos en revisiones | `SceneReviewWindow.cs:67-78,127`, `VisualRefreshVerification.cs:117-122` | Separación entre acciones de edición y consulta disponibles para lectores. |
| Cancelación de estadísticas | `SeasonSearchWindow.cs:36-40,79-100` | Cancelación al cerrar o modificar parámetros y descarte de respuestas obsoletas. |
| Adaptación del tablero | `ProductionWindow.cs:41-42` | Cambio entre tablero y lista según el ancho disponible. |
| Biblioteca extensa | `VisualRefreshVerification.cs:154-155` | Comprobación existente de 1.000 elementos con menos de 100 contenedores materializados. |
| Protección del contenido | `VisualRefreshVerification.cs:124,137,144` | Verificación de apertura, lectura y regreso sin modificar el documento. |
| Recuperación ante conflictos | `SyncReviewVerification.cs:21-24` | Cancelación segura y conservación de la versión pendiente. |

### Límites que requieren decisión de Ramón

Las mejoras de presentación anteriores pueden plantearse conservando la lógica actual. Estas variantes sí requieren decisión de Ramón:

- Cambiar la disposición del editor para introducir una columna permanente de estadísticas o producción.
- Modificar la fuente del manuscrito, sus métricas o su composición editorial.
- Alterar el comportamiento de guardado, sincronización, publicación de copias o resolución de conflictos.
- Cambiar permisos para permitir consultar datos actualmente restringidos.
- Sustituir identificadores, reglas de identidad, numeración editorial o correspondencia entre personajes.
- Convertir en ventanas independientes las herramientas que mantienen una sesión o una revisión mutable sin resolver previamente cómo conservar el contexto correcto.
- Cambiar la definición de las métricas de participación, continuidad, ausencia o impacto.

## 5. Agrupación propuesta en lotes independientes

| Lote | Objetivo | Hallazgos | Archivos principales | Riesgo |
|---|---|---|---|---|
| **A. Producción 1.12** | Completar la navegación, los estados y la lectura de temporada e impacto. | W-01, W-02, W-03, W-05, W-06, W-07, W-08 | `SeasonSearchWindow.cs`, `SceneReviewWindow.cs`, `WorkflowAccount.cs` como referencia del contrato. | Medio |
| **B. Accesibilidad y textos** | Teclado, identificación de controles, objetivos de interacción y corrección de cadenas. | W-04, W-14, W-15, W-17 | `CommandTools.cs`, `StudioLibrary.cs`, `DocumentTabs.cs`, `SeasonSearchWindow.cs`, `SceneReviewWindow.cs`, `EpisodeNumberWindow.cs`. | Bajo–medio |
| **C. Sistema visual WPF** | Consolidar tokens, contornos, escalas tipográficas y comportamiento de ventanas compactas. | W-12, W-13, W-16 | `App.xaml`, `WindowTheme.cs`, `StudioUi.cs`, `MainWindow.xaml`, `Core/StudioVisualTokens.cs`, `SeasonSearchWindow.cs`, `SceneReviewWindow.cs`, `EpisodeNumberWindow.cs`. | Medio |
| **D. Escritura y participación** | Reducir reconstrucciones y mejorar las estadísticas dentro del inspector existente. | W-09, W-10 | `MainWindow.xaml`, `MainWindow.xaml.cs`, `ContinuousEditor.cs`, `DocumentTabs.cs`. | Alto |
| **E. Tablero y componentes históricos** | Mejorar fluidez y delimitar qué composiciones siguen activas. | W-11, W-18 | `ProductionWindow.cs`, `DesktopFeatures.cs`, `HomeWindow.cs`, `StudioLibraryWindow.cs`, `StudioLibrary.cs`, `CharacterBrowser.cs`. | Medio |

### Coincidencias entre lotes

| Lotes | Archivos compartidos |
|---|---|
| A, B y C | `SeasonSearchWindow.cs`, `SceneReviewWindow.cs` |
| B y C | `EpisodeNumberWindow.cs` |
| B y D | `DocumentTabs.cs` |
| B y E | `StudioLibrary.cs` |
| C y D | `MainWindow.xaml` |

**Orden recomendado:** A → B → C → D → E.

El lote A puede demostrar una mejora inmediata sin rediseñar el editor. El lote D merece una entrega separada por su cercanía al ciclo de edición y a los eventos que también participan en guardado y colaboración.

Para mantener independientes los lotes, conviene separar las modificaciones de presentación de las operaciones de datos. El cambio de recursos compartidos del lote C debe evitar introducir alteraciones visuales involuntarias en otros clientes.

## 6. Cómo comprobar cada lote

### Cobertura existente comprobada en código

| Verificador | Evidencia | Cobertura útil |
|---|---|---|
| `--verify-ui-refresh` | `MainWindow.xaml.cs:96`, `VisualRefreshVerification.cs:74-96,117-155` | Sincronización normal y compacta, inicio, biblioteca, personajes, revisiones, lector, herramientas, cuenta y catálogo extenso. |
| `--verify-document-tabs` | `DocumentTabsVerification.cs:18-32` | Inicio sin borrador innecesario, tipos estructurales, apertura y cierre de pestañas. |
| `--verify-workflow` | `WorkflowVerification.cs:16-32` | Filtros del tablero, proyectos, solicitudes y restricciones de edición. |
| `--verify-sync-review` | `SyncReviewVerification.cs:21-24` | Revisión de conflictos, cancelación y aplicación de decisiones. |
| `--verify-api-sync` | `ApiSyncVerification.cs:28,37-39` | Comportamiento de publicación y copias mediante datos de ensayo. |
| `--verify-inputs` | `MainWindow.xaml.cs:126`, `InputVerification.cs:15,22-24` | Altura visible de texto, cursor, búsqueda y agrupación de personajes. |
| `--verify-presentation` | `MainWindow.xaml.cs:101` | Punto de entrada adicional de comprobación de presentación. |
| `--verify-redesign` | `MainWindow.xaml.cs:128` | Punto de entrada de comprobaciones del rediseño anterior. |
| `--verify-features` | `MainWindow.xaml.cs:132` | Punto de entrada de comprobaciones funcionales del editor. |

`handoff.md:68` registra para la entrega 1.12 los resultados previos de seis verificadores de Windows.

| Verificador | Comprobaciones registradas |
|---|---:|
| `api-sync` | 13 |
| `sync-review` | 8 |
| `session-recovery` | 22 |
| `document-tabs` | 23 |
| `workflow` | 12 |
| `ui-refresh` | 25 |
| **Total histórico** | **103** |

Son resultados documentados en el repositorio. No se volvieron a ejecutar durante esta revisión.

### Matriz de aceptación propuesta

| Lote | Aprovechar lo existente | Pruebas que faltan |
|---|---|---|
| **A** | `ui-refresh`, `workflow`, `sync-review`. | Abrir temporada en los tres modos. Probar temporada vacía, episodios omitidos, pérdida de conexión, cancelación, reintento y resultados extensos. Abrir un resultado cuyo bloque ya no existe. Comparar con cero, uno y dos hitos. Filtrar impacto y comprobar el alcance del CSV. |
| **B** | `inputs`, `document-tabs`, `ui-refresh`. | Recorrido completo mediante Tab, Mayús+Tab, Enter y Esc. Narrador con selectores, resultados y errores. Foco de retorno al cerrar. Identificación de botones compactos y revisión de cadenas dañadas. |
| **C** | `ui-refresh`, `presentation`, `redesign`. | Capturas del mismo recorrido a 100 %, 125 %, 150 % y 200 %. Ventana mínima y monitor secundario. Verificar recortes de botones, altura de campos, contraste de contornos y conservación de la fuente del manuscrito. |
| **D** | `document-tabs`, `features`, `session-recovery`, `api-sync`, `sync-review`. | Medir latencia de escritura con documentos sintéticos extensos y varias pestañas. Contar reconstrucciones, actualizar estadísticas al cambiar de inspector y verificar que no se alteren selección, deshacer, revisión ni guardado. |
| **E** | `workflow`, `ui-refresh`, `inputs`. | Tablero con cientos de capítulos, escritura rápida en filtros, cambio repetido alrededor de 1.050 DIP y conservación del desplazamiento. Comparar los recorridos históricos antes de retirar código. |

### Vacíos importantes de la verificación visual

1. **Impacto de producción.** `VisualRefreshVerification.cs:117-122` comprueba la ventana de revisiones, permisos y presencia de exportación, pero no acredita un recorrido completo de cálculo de impacto, filtro por personaje y CSV.
2. **Temporada.** No encontré en los `*Verification.cs` de primer nivel una invocación directa a `ShowSeasonSearch` ni a `UsagePages` que ejercite la interfaz nueva.
3. **Renumeración.** No encontré una construcción directa de `EpisodeNumberWindow` en esos verificadores.
4. **Accesibilidad.** Hay comprobaciones de nombres de automatización y dimensiones de campos, pero no evidencia de una sesión con Narrador ni de navegación íntegra sin ratón.
5. **Rendimiento.** Existe una comprobación estructural de virtualización en biblioteca. No encontré una medición equivalente de la latencia de escritura ni de reconstrucción del tablero.
6. **Escalado.** La documentación histórica deja pendientes pruebas adicionales de DPI y lectores de pantalla en `design/ui-ux-2026-11/05_IMPLEMENTACION_Y_VALIDACION.md:92-95`.

Para futuras ejecuciones, `handoff.md:100,128` indica la necesidad de definir `DOTNET_ROOT` y utilizar carpetas nuevas para los verificadores. Deben revisarse los resultados escritos en `checks.txt`, además del código de salida.

## 7. Lo que no pude comprobar

- No ejecuté, compilé ni modifiqué la aplicación. No creé archivos, hice commits ni publiqué cambios.
- No abrí `artifacts/`, `outputs/`, `downloads/`, documentos editoriales, sesiones, claves o secretos. No realicé consultas a producción.
- No revisé Android, la administración web ni implementaciones ubicadas en subdirectorios de `app/`, salvo `Core/StudioVisualTokens.cs`, conforme al área solicitada. Esto limita la evaluación interna de `ExteriorUi`, `StudioLibraryView` y otras vistas consumidas desde los archivos revisados.
- No pude confirmar visualmente los recortes por DPI, el comportamiento táctil, la posición de ventanas, el foco efectivo con Narrador ni los tiempos reales de renderizado.
- No pude acreditar una pantalla adicional de estadísticas por personaje fuera de las construcciones identificadas en el alcance.
- La guía local `codebase-memory` devolvió acceso denegado. Utilicé directamente las herramientas del índice, confirmé `D:/InfinityScript`, rama `main`, y comprobé la cobertura de 100 rutas. El índice estaba registrado el 18 de diciembre a las 21:22:01 UTC, con coincidencia de metadatos en los archivos WPF consultados. Las conclusiones se contrastaron con el código fuente.
- La propia entrega reconoce que las pantallas nuevas de Windows y una temporada larga real siguen pendientes de prueba manual en `handoff.md:73`.

**Conclusión para el plan:** la renovación puede comenzar con mejoras localizadas en temporada, impacto, búsqueda y accesibilidad. El sistema visual actual ofrece una buena base. El trabajo con mayor riesgo está en reducir las reconstrucciones durante la escritura, por lo que conviene separarlo de los cambios visuales y exigir una comprobación funcional específica antes de integrarlo.

