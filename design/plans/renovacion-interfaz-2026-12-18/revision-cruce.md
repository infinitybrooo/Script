## 1. Pantallas y archivos activos

Revisión estática de `main`, commit `5dcf0a1`. Índice de `D:\InfinityScript` actualizado el 18 de diciembre de 2026, con metadatos coincidentes para los archivos principales revisados.

| Pantalla o componente | Constructor o punto de entrada | Función | Estado |
|---|---|---|---|
| Inicio y biblioteca | `app/Exterior/StudioLibraryView.cs:23-28` | Aloja la navegación, búsqueda y contenido exterior. | Activo desde `app/StudioLibrary.cs:65`. |
| Navegación Foco nocturno | `app/Exterior/StudioLibraryNight.cs:36-75` | Barra lateral, contexto de producción, buscador y estado inferior. | Activo desde `StudioLibraryView.cs:26`. |
| Biblioteca de temporada | `app/Exterior/StudioLibraryNight.cs:161-206` | Guiones, etapas, asignaciones y Continuar escribiendo. | Activo desde `StudioLibraryView.cs:69`. |
| Tarjetas de producción | `app/Exterior/StudioLibraryVisuals.cs:29-55` | Carátula, información y acceso a guiones, personajes y apoyo. | Activo desde `StudioLibraryView.cs:62`. |
| Personajes, material y archivos locales | `app/Exterior/StudioLibraryView.cs:72-85` | Listados interiores de la biblioteca. | Activos desde `StudioLibraryNight.cs:56,175`. |
| Mi cuenta | `app/Exterior/ExteriorAccountWindow.cs:15-21` | Identidad, sesión, permisos y acceso administrativo. | Activo desde `app/StudioLibrary.cs:20`. |
| Recientes | `app/Exterior/RecentDocumentsView.cs:9-16` | Documentos abiertos, recientes y carpeta de trabajo. | Activo desde `app/StudioLibrary.cs:91`. |
| Fila de reciente | `app/Exterior/RecentDocumentRow.cs:17-27` | Presentación adaptable de un documento en Inicio. | Activo desde `StudioLibraryView.cs:60`. |
| Componentes exteriores | `app/Exterior/ExteriorUi.cs:15-32` | Texto, botones, tarjetas, buscadores, iconos y estados locales. | Activo desde `StudioLibraryView.cs:13,25`. |
| Apariencia compartida WPF | `app/Exterior/StudioAppearance.cs:11-28` | Instrument Sans, estilos y plantillas de botones. | Activo desde `ExteriorUi.cs:17,27`. |
| Verificación exterior | `app/Exterior/ExteriorVerification.cs:13-36` | Biblioteca de ensayo, tamaños, búsqueda, virtualización y cuenta. | Activo exclusivamente en verificadores, desde `app/SessionRecoveryVerification.cs:34`. |

**Ninguno de los nueve archivos está completamente abandonado.** Hay dos métodos sin consumidores localizados en el código de aplicación, `Nav` en `StudioLibraryView.cs:30` y `LibraryOverview` en `StudioLibraryVisuals.cs:13`. Este último pertenece a una presentación anterior de métricas, retirada explícitamente de la composición actual en `StudioLibraryView.cs:56`.

## 3. Hallazgos

Las rutas abreviadas `E/` corresponden a `app/Exterior/` y `M/` a `app/Mobile/`.

**S** implica un archivo, **M** entre dos y cuatro, **L** cinco o más. El tamaño corresponde a la mejora propuesta, sin contar nuevas pruebas.

### Windows — complemento de biblioteca

| ID | Prioridad | Evidencia | Archivo y línea | Efecto | Mejora propuesta | Tamaño | Riesgo |
|---|---|---|---|---|---|---|---|
| W-19 | P1 | HECHO | `E/StudioLibraryView.cs:86,96,101`, `E/StudioLibraryNight.cs:191`, `E/ExteriorUi.cs:32` | Una fila con etapa muestra «Borrador» o equivalente y oculta visualmente «Versiones por revisar» y «Guardado local · pendiente». El estado sí queda en el nombre accesible. | Mostrar simultáneamente la etapa editorial y una advertencia secundaria cuando exista conflicto o publicación pendiente. | M | Medio. Altura y composición de filas. |
| W-20 | P1 | HECHO | `E/StudioLibraryView.cs:54,85`, `app/StudioLibrary.cs:65-68,79-85`, `app/MainWindow.xaml.cs:388-389` | Cancelar «Abrir archivo» puede devolver al editor anterior. Inicio y En este equipo ejecutan `_dismiss()` aunque el selector se haya cancelado. | Devolver el resultado de apertura y cerrar la biblioteca exclusivamente tras abrir un documento. Recientes ya aplica este patrón en `E/RecentDocumentsView.cs:11`. | M | Medio. Navegación y pestañas. |
| W-21 | P2 | HECHO | `E/StudioLibraryView.cs:50,55,59-60`, `E/StudioLibraryNight.cs:172,188` | «Buscar proyectos o guiones» filtra nombres de proyectos y documentos recientes. Un episodio que no está en recientes resulta invisible desde esa búsqueda. | Renombrar el campo a «Buscar producciones y recientes». Si se desea búsqueda global, ofrecer resultados agrupados por producción autorizada. | S | Bajo para el cambio de texto. |
| W-22 | P2 | HECHO | `E/StudioLibraryNight.cs:153-158,209-222`, `app/Core/ReviewAssignments.cs:19-25` | Un fallo de consulta de etapas solo se registra en depuración. El fallo de asignaciones limpia `_nightAssigned` y retorna sin refrescar la lista. Pueden quedar contadores anteriores en pantalla. | Indicar «Etapas sin actualizar» o «Asignaciones no disponibles», actualizar el contenido tras el fallo y ofrecer reintento. | S | Medio. Respuestas asíncronas y contexto activo. |
| W-23 | P2 | HECHO | `E/ExteriorAccountWindow.cs:18,20-21,25-28` | Cualquier excepción durante la consulta de cuenta llama a `Render(null, ex.Message)`. La cabecera cambia a «Trabajo local» y «Sin sesión del estudio», incluso cuando no se ha determinado si la sesión sigue vigente. | Separar comprobando, sesión confirmada, sesión ausente y comprobación fallida. Conservar el acceso a reintento sin presentar una identidad como verificada. | S | Medio. Estado de cuenta. |
| W-24 | P2 | INFERENCIA | `E/StudioLibraryView.cs:27,50-60,78,86,109`, `app/Core/StudioCatalog.cs:84-88`, `E/StudioLibraryNight.cs:186-206,217-221` | Cada pulsación puede provocar lecturas y deserializaciones repetidas del catálogo, reconstrucción de tarjetas y decodificación de imágenes. La temporada reconstruye también las filas cuando llegan etapas y asignaciones. Puede producir pausas perceptibles. | Leer una instantánea por actualización, reutilizar imágenes decorativas, diferir brevemente el filtrado y actualizar solo estados de filas existentes cuando corresponda. | M | Medio-alto. Selección, foco y vigencia de datos. |
| W-25 | P2 | HECHO | `E/StudioLibraryView.cs:31,108`, `E/StudioLibraryNight.cs:78-86,129-139`, `E/ExteriorUi.cs:28` | La navegación activa se comunica principalmente por color y peso tipográfico. Los estados vacíos se introducen como filas seleccionables con una acción vacía. | Exponer la selección mediante automatización y un indicador gráfico. Presentar los vacíos como mensajes independientes y conservar el foco en una acción útil. | M | Bajo-medio. Teclado y automatización. |
| W-26 | P3 | HECHO | `app/Core/StudioVisualTokens.cs:6-20`, `E/ExteriorUi.cs:15-18,30`, `E/StudioAppearance.cs:19-28`, `E/StudioLibraryView.cs:30,38,93-101`, `E/StudioLibraryVisuals.cs:13,40` | La tipografía general exterior parte de 14 frente a los 15 definidos. Hay tamaños de 8, 10 y 11, colores repetidos en XAML en cadena y métodos de navegación anteriores. Un cambio visual exige localizar varios valores manualmente. | Consolidar tamaños por función, espaciamiento, colores y plantillas exteriores. Retirar `Nav` y `LibraryOverview` tras verificar referencias. Mantener el aislamiento del editor. | L | Medio. Cambios de medidas y saltos de línea. |

### Cruce entre plataformas

| ID | Prioridad | Evidencia | Archivo y línea | Efecto | Mejora propuesta | Tamaño | Riesgo |
|---|---|---|---|---|---|---|---|
| X-01 | P1 | HECHO | `app/ProductionWindow.cs:58-60,69-78`, `M/ProductionPages.cs:38-40,48-56`, `backend/assets/admin-ui/admin.js:609-638`, `backend/src/workflow-store.ts:77-89` | Aprobar una solicitud incorpora también las asignaciones pendientes del formulario de edición. Windows y Android pueden enviar listas diferentes si hay integrantes ausentes del selector. | Mostrar en la confirmación la etapa y los editores efectivos, distinguiendo altas y bajas. Cambiar qué asignaciones se aplican **requiere decisión de Ramón**. | M | Alto. Asignaciones y permisos efectivos. |
| X-02 | P1 | HECHO | `app/SceneReviewWindow.cs:32-40`, `app/Core/ReviewAssignments.cs:4-8`, `M/WorkbenchPage.cs:185-202`, `M/BlockResolution.cs:9`, `app/ProductionWindow.cs:69`, `M/ProductionPages.cs:49` | Windows conserva la identidad al elegir responsables, pero muestra nombres indistinguibles. Android repite la búsqueda por etiqueta al seleccionar personajes y resolver bloques. Con etiquetas idénticas puede recuperar el primer personaje. | Selector asociado a objetos o índices estables, con desambiguación visible y accesible. Conservar los IDs y el reparto de cada producción. | L | Alto. Asignación de responsables y personajes. |
| X-03 | P3 | HECHO | `app/StudioLibrary.cs:69,166,176,184,191`, `app/StudioProjectAccess.cs:15`, `app/MaintenanceQa/WindowsChecks.cs:74,81,94,112` | Las seis líneas conocidas contienen texto doblemente codificado. Además, cuatro líneas del verificador de mantenimiento contienen caracteres de reemplazo. | Corregir los literales y añadir una comprobación automática de secuencias corruptas en fuentes UTF-8. | M | Bajo. Revisar las cadenas de ensayo antes de reconstruirlas. |
| X-04 | P2 | HECHO | `E/StudioLibraryNight.cs:54,57,118`, `M/Exterior/ExteriorViews.cs:51-63`, `app/SceneReviewWindow.cs:68-70`, `M/SceneReviewPage.cs:51-52,132`, `backend/assets/admin-ui/admin.js:3-6,539` | «Proyecto», «producción», «revisión» e «hito» se alternan según superficie. «Producción» identifica tanto una colección editorial como la gestión de etapas. | Adoptar el vocabulario de la tabla siguiente y reservar denominaciones distintas para navegación, estados y versiones guardadas. | L | Bajo-medio. Ayuda, capturas y verificadores basados en texto. |

### X-01 · Aprobación de solicitudes

| Superficie | ¿Envía la selección sin guardar? | ¿Se ve la selección antes de aprobar? | ¿La confirmación enumera los editores efectivos? | Evidencia |
|---|---|---|---|---|
| Windows | **SÍ** | **SÍ**, en el formulario superior. | **NO** | `app/ProductionWindow.cs:58-60,69-78` |
| Android | **SÍ** | **SÍ**, mediante casillas en el formulario superior. | **NO** | `app/Mobile/ProductionPages.cs:38-40,48-56` |
| Administración web | **SÍ** | **SÍ**, en «Etapa y editores». | **NO**, solo menciona la etapa de destino. | `backend/assets/admin-ui/admin.js:604-638` |
| MCP | **NO** | **NO** | **NO** | No expone una herramienta de aprobación en `backend/src/mcp.ts:37-76`, `backend/src/mcp-editorial.ts:15-21` ni en los catálogos complementarios. |

**Qué envía exactamente cada cliente**

- **Windows.** Obtiene los `Sub` de `assigned.SelectedItems`. Inicializa la selección cruzando los editores guardados o pendientes con las personas disponibles. Un identificador ausente de la lista disponible queda fuera del comando. `app/ProductionWindow.cs:56,69-71,78`.
- **Android.** Inicializa un `HashSet` desde `formEditors` o `basis.Workflow.Editors`. Las casillas actualizan el conjunto y la aprobación envía `assigned.ToArray()`. Un identificador previamente asignado que ya no tenga casilla puede permanecer en el conjunto. `app/Mobile/ProductionPages.cs:48-50,56`.
- **Web.** Toma los valores actualmente seleccionados en el elemento `select` del otro formulario. `backend/assets/admin-ui/admin.js:609-616,624-638`.

Los clientes nativos invocan una revisión adicional cuando el destino es Final. La llamada recibe el capítulo y la base vigente, sin pasarle la nueva lista de editores. `app/ProductionWindow.cs:58-59` y `app/Mobile/ProductionPages.cs:38-39`.

El servidor comprueba vigencia y destino, valida el arreglo y almacena `editors:[...b.editors]`. La aprobación sustituye la lista anterior. `backend/src/workflow-store.ts:77-89`.

**Decisión pendiente de Ramón:** establecer si aprobar debe conservar las asignaciones guardadas o aplicar también las modificaciones del formulario. La interfaz puede mostrar la consecuencia actual sin alterar esa política.

### X-02 · Personas y personajes homónimos

La columna «primera coincidencia» identifica el defecto funcional de recuperar una identidad buscando el texto elegido. La ambigüedad visual constituye un problema adicional.

| Selector | ¿Puede mostrar etiquetas indistinguibles? | ¿Recupera la primera coincidencia por texto? | Evidencia |
|---|---|---|---|
| Windows · Responsable de observación | **SÍ** | **NO** | `app/SceneReviewWindow.cs:32-40,154-157,188-190`. Conserva `StudioMember`. Su `ToString()` devuelve únicamente el nombre en `app/Core/ReviewAssignments.cs:4-8`. |
| Android · Responsable de observación | **SÍ** | **SÍ** | `M/SceneReviewPage.cs:23-27,154-156,188-189`. Construye nombre y rol y usa `labels.IndexOf(pick)`. |
| Windows · Editores de capítulo | **SÍ** | **NO** | `app/ProductionWindow.cs:69-71`. Muestra `Name` y recoge los `Sub` de los objetos. |
| Android · Editores de capítulo | **SÍ** | **NO** | `M/ProductionPages.cs:48-49`. La casilla captura `person.Sub`. |
| Windows · Acceso del equipo por proyecto | **SÍ** | **NO** | `app/StudioAccountWindow.cs:146-148`. Muestra `Display_name` y aplica la operación a `user.Sub`. |
| Web · Editores de capítulo | **SÍ** | **NO** | `backend/assets/admin-ui/admin.js:609-616`. Etiqueta `person.name`, valor `person.sub`. |
| Windows · Personaje del editor | Posible según nombre presentado | **NO** | `app/MainWindow.xaml.cs:69,264-275,332`. Utiliza `SelectedValuePath="Id"` y objetos `Character`. |
| Android · Personaje del bloque | **SÍ** | **SÍ** | `M/WorkbenchPage.cs:185-202`. Busca `FullName + Name` mediante `Array.IndexOf`. |
| Windows · Resolver importación | Posible según nombre presentado | **NO** | `app/ImportReviewWindow.cs:17,22,38-39`. Recupera el ID del objeto seleccionado. |
| Android · Resolver bloque | **SÍ** | **SÍ** | `M/BlockResolution.cs:9`. Busca la etiqueta completa con `Array.IndexOf`. |
| Windows · Búsqueda de temporada | **SÍ** | **NO** | `app/SeasonSearchWindow.cs:22-23,75,124`. Conserva `CharacterChoice.Character.Id`. |
| Android · Búsqueda de temporada | **SÍ** | **NO** | `M/SeasonSearchPage.cs:22-23,71`. Usa la posición del selector para obtener el ID. |
| Windows · Impacto por personaje | **SÍ** | **NO** | `app/SceneReviewWindow.cs:95-107`. Relaciona el índice con `actors`. |
| Android · Impacto por personaje | **SÍ** | **NO** | `M/SceneReviewPage.cs:74-79,90`. Relaciona el índice con `actors`. |
| Windows · Biblioteca de personajes | Posible según ficha | **NO** | `E/StudioLibraryView.cs:77-79`. La acción captura `c.Id`. |
| Android · Biblioteca de personajes | Posible según ficha | **NO** | `M/Exterior/ExteriorViews.cs:91-93`. La acción captura `c`. |
| MCP · Responsable y personaje | **NO**, carece de selector gráfico | **NO** en los contratos revisados | `backend/src/mcp.ts:42-43,48-50`, `backend/src/mcp-editorial.ts:18-19`. Utiliza `assigneeSub` y `characterId`. |

**Conclusión:** el defecto funcional confirmado en Android se extiende a otros dos selectores de personajes. Windows presenta ambigüedad visual, pero los selectores revisados conservan la identidad elegida.

Para desambiguar, utilizar información ya autorizada, como cargo, clasificación, alias o un identificador secundario comprensible. Exponer datos personales adicionales o modificar permisos **requiere decisión de Ramón**.

### X-03 · Comprobación de codificación por bytes

Se inspeccionaron mediante decodificación UTF-8 directa 339 archivos de código, interfaz, proyecto y recursos textuales, incluido `installer.iss`. Se comprobaron adicionalmente los tres JSON de catálogo y plantilla pertinentes, sin reproducir su contenido.

| Archivo | Líneas | Bytes hexadecimales encontrados | Resultado |
|---|---|---|---|
| `app/StudioLibrary.cs` | 69, 176, 191 | `C3 82 C2 B7` | `Â·` en lugar de `·`. |
| `app/StudioLibrary.cs` | 166 | `C3 82 C2 BF`, `C3 83 C2 B3` | `Â¿`, `Ã³`. |
| `app/StudioLibrary.cs` | 184 | Los anteriores y `C3 83 C2 A1` | También `Ã¡`. |
| `app/StudioProjectAccess.cs` | 15 | `C3 83 C2 B3` | `Ã³` en lugar de `ó`. |
| `app/MaintenanceQa/WindowsChecks.cs` | 74, 81, 94, 112 | `EF BF BD` | Carácter de reemplazo Unicode `U+FFFD`. Recuperación manual necesaria. |

| Superficie | ¿Doble codificación confirmada? | ¿Más casos encontrados? |
|---|---|---|
| Windows | **SÍ** | **NO** fuera de las seis líneas conocidas. Hay cuatro líneas adicionales con corrupción de otro tipo en QA. |
| Android | **NO** | **NO** en las fuentes examinadas. |
| MCP y backend | **NO** | **NO** en `backend/src`, incluido `mcp.ts`. |
| Administración web | **NO** | **NO** en los recursos de interfaz examinados. |
| Instalador | **NO** | **NO** en `installer.iss`. |

La lectura por bytes es importante porque la consola de Windows también produjo representaciones incorrectas de caracteres válidos durante la inspección. Esos problemas de visualización de consola se excluyeron del recuento.

### X-04 · Vocabulario entre superficies

| Concepto | Windows | Android | Administración web | MCP | Término propuesto |
|---|---|---|---|---|---|
| Colección editorial | «Proyectos», «Producciones». `E/StudioLibraryNight.cs:118`, `E/StudioLibraryView.cs:54` | «Producciones». `M/StudioLibrary.cs:13` | «Proyectos», «Producción». `admin.js:5-6,539` | `studio_projects`, «proyectos». `mcp.ts:55` | **Producción** para la colección editorial. Conservar `projectId` y los nombres técnicos. |
| Entrada principal | «Biblioteca». `E/StudioLibraryNight.cs:54` | «Inicio», «Producciones del estudio». `M/Exterior/ExteriorViews.cs:51-52` | «Inicio». `admin.js:3` | Sin pantalla equivalente. | **Inicio** para la entrada y **Biblioteca** para la colección navegable. |
| Estado editorial | «Etapa y permisos». `app/ProductionWindow.cs:45,54` | «Etapa y permisos». `M/ProductionPages.cs:33` | «Etapa y editores». `admin.js:606` | `workflow`, `stage`. `mcp.ts:117,271-275` | **Etapa** y **Gestión de etapas** para el módulo. |
| Versión nombrada | «Revisión compartida», «hito». `app/SceneReviewWindow.cs:68-70` | «Nombrar revisión», «hito». `M/SceneReviewPage.cs:51-52,132` | «Revisión» para la versión del capítulo. `admin.js:60-61` | «Hitos», `name_script_revision`. `mcp.ts:38-41` | **Hito** para la versión nombrada. **Revisión** para la versión técnica o etapa correspondiente. |
| Comentario anclado | «Observaciones por escena». `app/SceneReviewWindow.cs:152` | «Observaciones por escena». `M/SceneReviewPage.cs:148` | Sin equivalente localizado en el módulo. | «Observación», `add_scene_note`. `mcp.ts:42-43` | **Observación**. Reservar **nota** para comentarios del historial. |
| Estado de nube | «Sincronización», «Copia de Drive». `E/StudioLibraryNight.cs:104`, `E/ExteriorUi.cs:32` | «Sincronización», «Drive del estudio». `M/DriveQueuePage.cs:12`, `M/StudioLibrary.cs:28` | «Google Drive», «Cuenta de Drive». `admin.js:376-377` | `guardadoDrive`, `save_script`. `mcp.ts:73,275` | **Sincronización** para la operación. **Drive del estudio** para el destino. |
| Cambios entre versiones | «Impacto de producción». `app/SceneReviewWindow.cs:88` | «Impacto de producción». `M/SceneReviewPage.cs:65,77` | Sin equivalente localizado. | `production_change_report`. `mcp.ts:39` | **Impacto de producción**. |
| Métricas | «Estadísticas de temporada». `app/SeasonSearchWindow.cs:20` | «Estadísticas de temporada», «Estadísticas CSV». `M/SeasonSearchPage.cs:20`, `M/WritingToolbox.cs:25` | Sin equivalente localizado. | `character_usage_report`. `mcp.ts:63` | **Estadísticas de temporada** y **Exportar estadísticas (CSV)**. |

En esta tabla, `admin.js` corresponde a `backend/assets/admin-ui/admin.js` y `mcp.ts` a `backend/src/mcp.ts`.

## 4. Qué funciona bien y debe conservarse

### Dirección visual y contraste

Foco nocturno ofrece una base cromática sólida. Los siguientes contrastes están calculados mediante luminancia relativa sRGB, utilizando los valores declarados en `app/Core/StudioVisualTokens.cs:7-16` y `app/Exterior/ExteriorUi.cs:15`.

| Combinación | Colores | Contraste |
|---|---|---:|
| Texto secundario sobre fondo | `#B9B5C3` / `#111317` | **9,26:1** |
| Texto de botón principal sobre acento | `#211333` / `#C9ACFA` | **8,93:1** |
| Acento sobre selección | `#C9ACFA` / `#30283E` | **7,18:1** |
| Borde de buscador sobre fondo | `#696370` / `#111317` | **3,20:1** |
| Fondo seleccionado frente al fondo general | `#30283E` / `#111317` | **1,33:1** |

La última combinación explica la conveniencia de añadir una señal de selección independiente del color en W-25. El texto seleccionado conserva buen contraste.

### Comportamientos que conviene preservar

- **Aislamiento del editor.** Los recursos exteriores se mantienen separados de los recursos globales. `app/Exterior/ExteriorUi.cs:12-17`.
- **Instrument Sans y foco visible.** La plantilla de botones incorpora un contorno específico de teclado. `app/Exterior/StudioAppearance.cs:11,35-41`.
- **Virtualización de guiones.** La lista activa reciclaje y virtualización con agrupación. `app/Exterior/StudioLibraryView.cs:89`.
- **Accesibilidad de títulos y filas.** Los títulos cuentan con información emergente y las filas exponen `AccessibleLabel`. `app/Exterior/StudioLibraryView.cs:38,86,90`.
- **Apertura mediante teclado.** Las filas admiten Enter. `app/Exterior/StudioLibraryView.cs:106`.
- **Adaptación espacial.** La navegación cambia de anchura a 1120 unidades, la carátula adapta su altura y el bloque Continuar se oculta en espacios reducidos. `app/Exterior/StudioLibraryNight.cs:66-74,203`.
- **Contexto de navegación.** Se conservan búsqueda, temporada y documento seleccionado. `app/Exterior/StudioLibraryNight.cs:164-169,187-194`.
- **Protección frente a respuestas tardías.** El refresco comprueba generación, proyecto y cuenta antes de aplicar las etapas. `app/Exterior/StudioLibraryNight.cs:209-217`.
- **Identidad editorial.** Los selectores basados en objetos o IDs son el patrón de referencia para corregir los selectores ambiguos.

Deben mantenerse la disposición del editor, la tipografía del manuscrito, las carátulas, el logo, los IDs, los permisos y los contratos actuales de guardado y sincronización.

## 5. Lotes independientes propuestos

| Lote | Alcance | Archivos principales | Coincidencias |
|---|---|---|---|
| **A. Navegación y estados de biblioteca** | W-19, W-20, W-21, W-22, W-23 | `app/Exterior/StudioLibraryView.cs`, `StudioLibraryNight.cs`, `ExteriorAccountWindow.cs`, `app/StudioLibrary.cs`, `app/MainWindow.xaml.cs` | Comparte biblioteca con B y C, y `StudioLibrary.cs` con E. |
| **B. Componentes y accesibilidad exterior** | W-25, W-26 | `app/Core/StudioVisualTokens.cs`, `app/Exterior/ExteriorUi.cs`, `StudioAppearance.cs`, `StudioLibraryView.cs`, `StudioLibraryNight.cs`, `StudioLibraryVisuals.cs`, `RecentDocumentRow.cs`, `RecentDocumentsView.cs` | Comparte vistas con A y C. |
| **C. Rendimiento perceptible** | W-24 | `app/Exterior/StudioLibraryView.cs`, `StudioLibraryNight.cs`, `StudioLibraryVisuals.cs` | Comparte los tres archivos con B y dos con A. |
| **D. Decisiones e identidad de personas** | X-01, X-02 | `app/ProductionWindow.cs`, `app/SceneReviewWindow.cs`, `app/Core/ReviewAssignments.cs`, `app/Mobile/ProductionPages.cs`, `SceneReviewPage.cs`, `WorkbenchPage.cs`, `BlockResolution.cs`, `backend/assets/admin-ui/admin.js` | Comparte textos de producción y revisión con E. |
| **E. Textos y codificación** | X-03, X-04 | `app/StudioLibrary.cs`, `app/StudioProjectAccess.cs`, `app/MaintenanceQa/WindowsChecks.cs`, vistas de navegación y revisión de ambos clientes, `backend/assets/admin-ui/admin.js` | Coincide con A, B y D en literales visibles. |

Orden recomendado de integración: **A → D → C → B → E**.

Los lotes A y D pueden desarrollarse simultáneamente. Conviene acordar el vocabulario antes de comenzar, aunque la normalización completa de textos se integre al final.

El lote D puede dividirse internamente entre confirmaciones visuales y corrección de selectores. La política de aprobación debe quedar pendiente de decisión de Ramón.

## 6. Verificación por lote

Los siguientes son verificadores existentes identificados en código. No se ejecutaron durante esta revisión.

| Lote | Cobertura existente | Qué falta comprobar |
|---|---|---|
| **A** | `--verify-ui-refresh`, `--verify-session-recovery`. `app/MainWindow.xaml.cs:96,105`, `app/VisualRefreshVerification.cs:87-98`, `app/Exterior/ExteriorVerification.cs:29-34`. | Cancelar Abrir archivo desde cada entrada, conflicto simultáneo con etapa, asignaciones fallidas, sesión indeterminada y búsqueda desde Inicio. |
| **B** | `app/Exterior/ExteriorVerification.cs:30-35` cubre tres tamaños, biblioteca de 1.000 elementos, personajes, 30 producciones y cuenta. `app/PresentationVerification.cs:20-21` ejercita filas recientes. | Recorrido completo con Tab, Shift+Tab y Enter, Narrador, selección anunciada, estados vacíos, DPI 125/150 %, textos largos y tamaños mínimos. |
| **C** | `app/Exterior/ExteriorVerification.cs:30-33` comprueba reciclaje de contenedores y filtrado. `app/VisualRefreshVerification.cs:89-92` comprueba la actualización de etapas y búsqueda. | Medir tiempo hasta primer contenido, latencia por tecla, lecturas de catálogo, decodificaciones, memoria y conservación del desplazamiento durante actualizaciones. |
| **D** | `--verify-workflow`, `app/WorkflowVerification.cs:28`, `app/Mobile/VisualReviewFixture.cs:16,38-42`, `backend/tests/workflow.test.ts:49-70`, `backend/tests/review-assignments.test.ts:48-65`. | Dos miembros con nombre y rol idénticos, dos personajes con etiquetas completas idénticas, editor retirado del selector, cambios pendientes al aprobar y comparación del comando efectivo en los tres clientes. |
| **E** | `--verify-ui-refresh`, escenarios Android de `app/Mobile/VisualReviewFixture.cs:16,120` y comprobaciones del backend en `backend/package.json:9-12`. | Escaneo automatizado de UTF-8, comprobación de glifos en diálogos, consistencia terminológica y actualización de verificadores que buscan etiquetas concretas. |

### Cobertura visual que ya existe

| Caso | Evidencia | Alcance comprobado por el código del verificador |
|---|---|---|
| 960 × 600, 1440 × 920 y 1920 × 1080 | `app/Exterior/ExteriorVerification.cs:30` | Capturas y altura útil de lista. |
| 1.000 guiones | `app/Exterior/ExteriorVerification.cs:20,30` | Cantidad y reciclaje de contenedores visuales. |
| Búsqueda y retorno | `app/Exterior/ExteriorVerification.cs:31` | Filtrar un episodio y conservar la consulta. |
| Personajes | `app/Exterior/ExteriorVerification.cs:32` | Presencia del reparto de ensayo. |
| 30 producciones | `app/Exterior/ExteriorVerification.cs:33` | Presencia de los 30 botones de opciones. |
| Cuenta sin identidad | `app/Exterior/ExteriorVerification.cs:34` | Disponibilidad de inicio con Google. |
| Fuente exterior | `app/VisualRefreshVerification.cs:44` | Resolución de Instrument Sans. |
| Etapas de episodio | `app/VisualRefreshVerification.cs:88-89` | Refresco de «Borrador» en seis episodios. |
| Android | `app/Mobile/VisualReviewFixture.cs:13-16,38-42,120` | Escenarios aislados de revisiones, workflow y biblioteca. |

**Limitación importante:** contar contenedores, comprobar altura o encontrar botones no demuestra fluidez, ausencia de solapamientos ni accesibilidad efectiva. La prueba de 30 producciones tampoco demuestra que las 30 sean alcanzables mediante teclado.

Los verificadores WPF deben evaluarse leyendo también sus archivos `checks.txt`, según `handoff.md:101,128`.

## 7. Lo que no pude comprobar

- **Comportamiento en ejecución.** No abrí las aplicaciones, navegador, emulador ni verificadores. No inspeccioné capturas anteriores.
- **Rendimiento real.** W-24 identifica trabajo síncrono y reconstrucciones verificables. La magnitud de la pausa necesita medición.
- **Accesibilidad efectiva.** No comprobé Narrador, TalkBack, escalado de fuentes, alto contraste del sistema ni dimensiones táctiles físicas.
- **Homónimos reales.** No consulté integrantes, repartos ni documentos de producción. El defecto de selección por texto se deduce del algoritmo y debe reproducirse con datos sintéticos.
- **Cobertura absoluta de selectores.** Se revisaron los flujos de selección identificados mediante índice y búsqueda directa. No puedo garantizar la ausencia de otros selectores construidos dinámicamente o mediante reflexión.
- **Codificación fuera del alcance de fuentes.** El análisis excluyó binarios, documentos editoriales, secretos, configuraciones sensibles y directorios expresamente prohibidos.
- **Skill `codebase-memory`.** Su archivo local devolvió acceso denegado. Utilicé directamente las herramientas del índice instalado, comprobé cobertura y contrasté los resultados con los archivos fuente. Los dos archivos TypeScript con cobertura parcial detectados, `backend/src/production-delivery.ts:13` y `backend/src/workflow.ts:19`, se comprobaron directamente.
- **Estado de producción.** No se realizaron consultas a servicios reales, publicaciones, modificaciones de archivos ni commits.

**Balance de la ronda: 12 hallazgos, cuatro P1, seis P2 y dos P3.** La prioridad inmediata es evitar decisiones involuntarias, conservar la identidad al seleccionar personas y personajes, y hacer visibles los problemas de sincronización dentro de la biblioteca.

