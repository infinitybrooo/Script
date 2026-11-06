# Fase A · auditoría técnica y visual

Infinity Brothers Script Editor · 5 de noviembre de 2026, México.

Este informe corresponde al código `01d7b9d1cb1702e6ee52583ca0f64f9255d30208`. «Confirmado» significa leído en el código o observado en ejecución. «Propuesto» no significa implementado. Los diagnósticos de usabilidad se distinguen de los hechos técnicos.

## 1. Arquitectura comprobada

| Área | Confirmado | Evidencia local |
|---|---|---|
| Windows | C#, WPF, `net10.0-windows`, versión de proyecto 1.3.4 | `app/CheatGuys.Script.csproj` |
| Android | C#, .NET MAUI 10.0.120, `net10.0-android`, APK 0.1.3 / versionCode 4, mínimo API 29, arm64 y x64 | `app/Mobile/InfinityScript.Mobile.csproj` |
| Presentación | Vistas creadas con XAML y código C#; parciales y callbacks. No se identificó una capa de ViewModels existente que justifique migrarla a MVVM | `MainWindow.xaml`, `StudioLibraryWindow.cs`, `Mobile/WorkbenchPage.cs`, `Mobile/StudioSheet.cs` |
| Modelo portable | C#/.NET 10, formato CGS existente; escenas, bloques, personajes e identidad editorial | `app/Core/ScriptModel.cs`, `ProjectCodec`, `StudioCatalog.cs` |
| Cliente compartido | Sesión, API, documentos, caché local y colaboración | `app/Client/StudioClient.cs`, `DocumentWorkspace.cs`, `LiveSession.cs` |
| Servicios | Backend TypeScript separado, Cloudflare Workers, Durable Objects y D1; Google/Drive por servicios existentes | `backend/package.json`, código de `backend/src`, `app/StudioAccount.cs`, `ApiProduction.cs` |
| Compilación | Proyectos SDK de .NET y NuGet; MAUI Android; instalador Inno Setup para Windows | proyectos `.csproj`, `installer.iss` |
| Librería visual Windows | WPF-UI **4.3.0 ya incorporado**; temas y controles fusionados globalmente | `app/App.xaml`, proyecto WPF |
| Recursos móviles | OpenSans Regular/Semibold versión interna 1.10: los dos TTF indican Apache-2.0 en sus metadatos de licencia; SVG Lucide y avisos propios | `Mobile/MauiProgram.cs`, `Resources/Fonts`, `Resources/Images`, `LUCIDE-LICENSE.txt` |

El propósito del rediseño no requiere cambiar estas tecnologías. La compatibilidad de un paquete con .NET no demuestra que se pueda fusionar su tema global sin afectar al editor.

## 2. Inventario y alcance por pantalla

| Pantalla / función | Módulo real | Estado de inspección y alcance |
|---|---|---|
| Inicio / proyectos Windows | `StudioLibraryWindow.cs`, clase `StudioLibraryView` | Código + ejecución actual. Rediseño permitido en fase C |
| Biblioteca de una producción | `StudioLibraryView.Library` | Código + ejecución actual. Mantener guiones/personajes/apoyo y metadatos |
| Recientes / sesiones abiertas | `HomeWindow.cs`, `RecentDocumentsView` | Código. Cambiar presentación exterior, no sesiones |
| Creación local y clasificación | `StudioLibraryWindow.cs`: `Create`, `LibraryMetadataWindow`, `AssistedImportWindow` | Código. Operaciones existentes, estilos locales |
| Cuenta / administración | `StudioAccountWindow.cs` | Código; no se ejecutaron acciones administrativas durante esta auditoría |
| Carpetas de producción del estudio | `StudioProjectWizard.cs`, `DriveFolderWindow.cs` | Código. Selector y confirmaciones existentes |
| Sincronización API / resolver versiones | `ApiSyncWindow.cs` | Código. Vista exterior; lógica de conciliación protegida |
| Drive local / configuración anterior | `DriveWindow.cs`, `DriveConnection.cs` | Código. Distinguir mecanismo actual del legado, sin eliminarlo silenciosamente |
| Revisión de importación | `ImportReviewWindow.cs`, `SourceOpening.cs`, `SourceConversion.cs` | Código. Conservar clasificación y original intacto |
| Visor de documentos | `DocumentViewerWindow.cs` | Código. Ventana exterior, sin cambiar seguridad del visor |
| Exportación / impresión | `ExportWindow.cs`, `ScriptExport.cs` | Código. Diálogo exterior; formatos y generación intactos |
| Personajes Windows | `CharacterBrowser.cs`: `CharacterPanel` | Código. Solo proponer lista exterior; ficha y vista integrada protegidas |
| Inicio Android | `Mobile/WorkbenchPage.cs`: `Home` | Código + APK actual en emulador. Vista exterior |
| Producciones / temporadas Android | `Mobile/StudioLibrary.cs` | Código; agrupación editorial existente |
| Cuenta Android | `Mobile/AccountRecovery.cs`: `Account` | Código. Presentación exterior; autenticación protegida |
| Lista de personajes Android | `Mobile/CharactersAndFiles.cs`: `Characters` | Código + ejecución. Solo lista, sin cambiar fichas |
| Recuperación, lectura e importación móvil | `Mobile/StudioPages.cs`, `CharactersAndFiles.cs` | Código. Presentación separada de las operaciones |
| Editores y herramientas de escritura | archivos enumerados en §5 | **Protegidos. No rediseñar** |

Las pantallas marcadas «Código» no se presentan como verificadas visualmente en todos sus estados. Las capturas antiguas del chat muestran versiones anteriores y sirven como contexto, no como prueba de que el mismo fallo persista en 1.3.4/0.1.3.

## 3. Navegación actual

### Windows

```text
MainWindow (única ventana principal)
├─ HomeSurface → StudioLibraryView
│  ├─ Biblioteca / Archivos locales → Projects() [ambas terminan mostrando proyectos]
│  ├─ Recientes → RecentDocumentsView
│  ├─ Proyecto → Guiones → Temporadas → Abrir documento
│  │             Personajes → fichas existentes
│  │             Material de apoyo → visor / archivo
│  ├─ Nuevo proyecto → Create(false) [proyecto LOCAL]
│  ├─ Cuenta del estudio → StudioAccountWindow [ventana modal]
│  │  ├─ Mi cuenta si no hay acceso administrativo
│  │  └─ Resumen / Proyectos / Colaboradores / Autorizaciones / Drive / Actividad
│  │       └─ Proyecto del ESTUDIO → StudioProjectWizard
│  ├─ Sincronización → ShowApiSync
│  ├─ Incorporar guion / Formatos / Volver al editor
│  └─ Nuevo guion / Abrir archivo → editor o revisión de importación
└─ EditorSurface [protegida]
   ├─ pestañas / escenas / bloques / modos de escritura / herramientas
   └─ perfil e historial / personajes / exportación
```

### Android

```text
NavigationPage → WorkbenchPage
├─ Home: continuar, nuevo, abrir, documentos locales, recuperación
│  └─ navegación inferior: Guiones / Estudio / Cuenta o Entrar
├─ StudioProjects → StudioDocuments → temporadas → OpenStudioDocument
├─ Account → Google por navegador → retorno actual → Home
└─ RenderEditor [protegido]
   ├─ escenas / bloques / herramientas de escritura
   ├─ Characters → Dossier [ficha protegida]
   └─ historial / comentarios / opciones de publicación
```

`StudioSheet` no es exclusivamente exterior: también contiene páginas de herramientas de escritura. `Header`, `Button`, `Text`, `Panel`, `Scroll` y la paleta de `WorkbenchPage` también se comparten con el editor. No se deben cambiar para modernizar solo el inicio.

## 4. Problemas concretos y prioridad

| Pantalla | Observación comprobada | Implicación / propuesta |
|---|---|---|
| Biblioteca Windows | `WrapPanel` centrado con tarjetas de ancho fijo 280 y cubierta de 150; cada proyecto repite su nombre arriba y abajo. Captura actual: dos proyectos pequeños centrados y amplio espacio sin contenido | Cambiar composición y distribución; una producción horizontal y recents útiles; varias producciones con tarjetas/listas adaptables |
| Navegación Windows | «Archivos locales» está bajo «Cuenta», utiliza icono de personas y `Welcome()` llama de nuevo a `Projects()` | Separar archivos locales, perfil y administración; iconos según la operación real |
| Creación de proyecto | El botón principal crea un proyecto local; el proyecto del estudio está en administración | Entrada «Nuevo proyecto» que permita elegir explícitamente uno de los dos flujos existentes; no crear un tercer sistema |
| Biblioteca de producción | Filas de mínimo 78, título con elipsis, anidadas en `StackPanel`/scroll; pestañas de bibliotecas y temporadas con estilo similar | Diferenciar jerarquías; filas de altura adaptable, títulos legibles y virtualización. Conservar `EpisodeOrder` |
| Personajes Windows | Lista y ficha conviven en `CharacterPanel`; helpers y guardado compartidos | No intentar resolver el rediseño cambiando la ficha. Preparar lista exterior que abra la ficha actual |
| Cuenta Windows | Ventana con mínimo 980×660, navegación propia, acciones superiores y varias secciones; recursos compartidos con otras superficies | Ventana administrativa dedicada coherente; perfil personal más directo; no imponer una sola ventana para todo |
| Android inicio | En 360 dp de ancho, la tarjeta continuar y controles ocupan casi toda la primera pantalla; la primera fila local apenas aparece. Cuenta accesible en cabecera y navegación inferior | Reducir repetición, priorizar continuar y producciones; mover recuperación a Cuenta; crear/abrir como acciones secundarias claras |
| Android personajes | Grupos correctos, pero cada persona es un `Button` completo en una pila, separado por espaciados; no hay virtualización | Mantener orden de `CharacterHierarchy`, mostrar filas compactas con inicial/retrato oficial, búsqueda y selección accesible |
| Estados | La biblioteca Windows muestra «Drive del estudio» si existe `DriveFolderId`; esto no equivale por sí solo a una subida confirmada | Separar vínculo, copia local, pendiente, confirmado y conflicto utilizando los estados reales existentes |
| Secundarias | `MessageBox`, `DisplayAlert`, ventanas y helpers propios con distintas densidades | Jerarquía común de título, explicación, acción principal/secundaria; aplicar solo a diálogos exteriores |

### Incidencias separadas del rediseño

- **Confirmado:** título del editor Windows codificado como `1.3.2` en `MainWindow.xaml.cs`, mientras el proyecto y el ejecutable instalado son 1.3.4. No se corrigió porque afecta a una zona protegida; deberá autorizarse aparte o mantenerse sin cambios en esta etapa.
- **Por verificar en dispositivos reales:** incidencias de reingreso y permisos reportadas sobre APK 0.1.2. El código 0.1.3 ya contiene recuperación de sesión y acceso visible; esta auditoría no equivale a probar nuevamente el ciclo completo de Google en el teléfono.
- **Entorno:** el emulador API 36 mostró un ANR de **System UI** al arrancar, previo al uso del editor. Se eligió «Wait» y después se pudieron navegar las pantallas. No se atribuye ese mensaje al proceso de Infinity Script.
- **Aviso legal pendiente de empaquetado:** se leyeron los campos de versión/licencia de los dos TTF OpenSans reales: versión 1.10, Apache License 2.0 y URL oficial de esa licencia. No se encontró un aviso OpenSans dedicado en los directorios inspeccionados; revisar su inclusión antes de distribuir. No se infirió la licencia por el nombre ni se cambió una fuente.

## 5. Componentes protegidos y superficies de riesgo

### Windows: no cambiar

- `MainWindow.xaml`: `EditorSurface`, menú, pestañas, rail, `WorkGrid`, `SceneList`, `DocumentArea`, selectores, zoom, `Paper`, `BlockPaper`, `BlocksHost`, `ScriptEditor`, paneles de contexto y estados.
- `MainWindow.xaml.cs`: escritura, selección, navegación editorial, abrir/guardar, historial de edición y atajos.
- `BlockEditor.cs`, `ContinuousEditor.cs`, `DocumentTabs.cs`, `SceneDialogs.cs`, `Readability.cs`.
- `WritingToolbox.cs`, `CommandTools.cs`, `DesktopFeatures.cs`, `StudioWorkspace.cs` y el popup de `ProfilePanel.cs` integrado en el editor.
- Ficha y edición de datos en `CharacterBrowser.cs`, `CharacterLibrary.cs`, `RgbColorPicker.cs`; no cambiar canon, colores, imágenes ni datos.
- `App.xaml`, `WindowTheme.cs` y helpers de `StudioUi.cs` **no deben retocarse globalmente**: sus efectos llegan al editor. Las nuevas vistas usarán recursos propios con claves explícitas.

### Android: no cambiar

- `WorkbenchPage.RenderEditor`, editor nativo de texto, creación/render de bloques, selección, escenas, undo, lectura, fuente y tamaño.
- La implementación actual de `Header`, `Text`, `Button`, `Icon`, `Panel`, `Scroll`, `Stack`, paleta y `StudioSheet` cuando la consumen los flujos de escritura.
- `Mobile/WritingToolbox.cs`, herramientas y formularios de escritura, `LivePages.cs` relacionados con el guion.
- `Dossier`, `EditLong`, `CharacterAppearance` en `CharactersAndFiles.cs`.
- `App.xaml.cs` respecto al tema y ciclo de vida global, `MauiProgram.cs` respecto a fuentes/handlers globales y configuración de JNI, trimming/AOT del `.csproj`.

### Ambas

Sin cambios de modelo CGS, identidades editoriales, orden de capítulos, permisos, tokens, almacenamiento, API, conciliación de conflictos, formatos, servicios del estudio ni datos de producción.

Un archivo mixto no es una autorización para cambiar todos sus métodos. Las fases C/D deben limitar cada diff a la vista exterior y sus adaptadores de navegación.

## 6. Investigación de referencias

Consulta: 5–6 de noviembre UTC de 2026. Investigación con documentación primaria oficial. No se instalaron ni se usaron cuentas de prueba de estas aplicaciones. «Captura» significa imagen oficial inspeccionada, no aplicación operada en vivo.

| Referencia y fuente | Qué se comprobó | Aplicación a Infinity Script | Límite de la consulta |
|---|---|---|---|
| [Final Draft: bienvenida](https://kb.finaldraft.com/hc/en-us/articles/36266882240916-What-are-Writing-Streaks-in-the-Welcome-to-Final-Draft-window-How-do-I-hide-them), [plantillas](https://kb.finaldraft.com/hc/en-us/articles/15575230572692-What-are-templates) | Bienvenida separada del documento; creación mediante plantillas tipificadas | Crear/abrir/retomar como tareas reconocibles; plantilla CheatGuys! dentro del flujo de creación | Documentación leída. La captura de bienvenida no pudo recuperarse por timeout; no se afirma haberla inspeccionado. No adoptar rachas ni estadísticas ajenas al encargo |
| [Scrivener: estructura y vistas](https://www.literatureandlatte.com/blog/tame-the-scrivener-window) | Binder, documento e inspector cumplen papeles diferentes; paneles y layouts tienen contexto | Distinguir biblioteca de producción de su contenido y detalles secundarios | Texto y captura oficial inspeccionados. Artículo de 2021: patrón organizativo, no prueba de la última apariencia |
| [WriterDuet: Portfolio](https://www.writerduet.com/article/204-manage-projects-portfolio), [documentos](https://www.writerduet.com/article/205-manage-your-docs) | Portfolio contiene proyectos; un proyecto reúne distintos materiales y documentos | Biblioteca → producción → guiones/elenco/apoyo; importación, creación y contexto no deben competir | Documentación leída; la animación oficial GIF no fue inspeccionada. No copiar sus límites comerciales ni estructura interna |
| [Arc Studio: crear guion](https://help.arcstudiopro.com/how-tos/document-script-management/how-do-i-create-a-new-script), [drafts](https://help.arcstudiopro.com/guides/the-sidebar/drafts) | Desk como destino y creación/importación como elección; distinción entre borradores y snapshots | Un inicio para volver al trabajo; acciones claras; no mezclar recuperación con la biblioteca editorial | Documentación; una imagen oficial de su CDN devolvió error. Sin acceso a la aplicación |
| [Obsidian: gestionar vaults](https://obsidian.md/help/manage-vaults), [explorador](https://obsidian.md/help/plugins/file-explorer) | Contenedor de proyecto separado de documentos; selector de contenedores y menús contextuales | Una producción es contexto, no un guion; acciones de archivo cerca de cada fila | Documentación textual consultada; no se afirma equivalencia entre vault y nuestro modelo ni se propone mudar carpetas |
| [Notion: navegación lateral](https://www.notion.com/help/navigate-with-the-sidebar) | Home, biblioteca, recientes y ámbitos del espacio de trabajo se organizan por grupos y accesos | Tres destinos principales, acciones secundarias y cuenta identificable; no replicar toda su barra lateral | Documentación actual; no se operó una cuenta Notion ni se copió una pantalla completa |
| [Linear: proyectos](https://linear.app/docs/projects), [vistas](https://linear.app/docs/custom-views) | Propiedades, recursos y contenido del proyecto tienen jerarquías distintas; listas y filtros pueden agruparse | Metadatos breves, títulos alineados, acciones contextuales y filtros con significado editorial | Texto y captura oficial de proyecto inspeccionados. No trasladar métricas de tareas, sprints ni tableros empresariales |
| [VS Code: interfaz](https://code.visualstudio.com/docs/editing/getting-started/userinterface) | Navegación principal, exploración contextual y documento son capas distintas; se conserva el contexto al volver | Adaptar la jerarquía a las pantallas exteriores y recordar producción/pestaña/búsqueda al regresar | Documentación; no se propone cambiar la disposición del editor aprobado para imitar VS Code |
| [Microsoft 365: recientes y favoritos](https://support.microsoft.com/en-us/office/collab-files/customize-the-list-of-recently-used-files-in-office-apps) | Recientes automáticos y favoritos persistentes se distinguen; quitar de recientes no es borrar el archivo | Recientes como acceso al trabajo, con título y ubicación; acciones inequívocas | Documentación consultada. No añadir favoritos documentales si no están implementados; no convertir este patrón en una promesa de sincronizar recientes |
| [Fluent 2: layout](https://fluent2.microsoft.design/layout) | Proximidad y escala de 4 unidades crean relaciones y jerarquía | Espaciado coherente, grupos claros, menor dependencia de bordes/cajas | Guía de diseño; WPF-UI no es una implementación automática de todas las pautas Fluent 2 |
| [Android: patrones de layout y navegación](https://developer.android.com/design/ui/mobile/guides/layout-and-content/layout-and-nav-patterns), [navegación adaptable](https://developer.android.com/develop/ui/views/layout/build-responsive-navigation) | Barra de 3–5 destinos principales; pestañas secundarias; rail en espacios mayores | Inicio/Producciones/Cuenta fuera del editor; temporadas dentro del proyecto; adaptar tablet | Guías oficiales Android basadas en Material 3. La página general de m3.material.io no fue accesible; no afirmar certificación Material 3 del MAUI actual |
| [Accesibilidad Microsoft](https://learn.microsoft.com/en-us/windows/apps/design/accessibility/accessibility-overview), [Android](https://developer.android.com/guide/topics/ui/accessibility/apps) | Foco/teclado/UI Automation, etiquetas semánticas, contraste y objetivos táctiles | Foco visible, nombres accesibles, estados con texto y símbolos; blancos de 48 dp en Android | Guías consultadas. Narrator/TalkBack y escalado nativo completo siguen pendientes de ejecución en C/D/E |

La síntesis anterior es una decisión de diseño del proyecto basada en esas fuentes; no implica que todas las aplicaciones tengan la misma navegación ni las mismas funciones.

## 7. Dependencias: comparación previa a instalar

**Recomendación: comenzar el rediseño sin dependencias nuevas.** Ya hay suficientes componentes para diseñar mejor la composición. Instalar una biblioteca no resuelve la jerarquía de la información.

| Biblioteca / herramienta | Versión comprobada | Función y ventajas | Desventajas / coste técnico | Coste / licencia | Recomendación |
|---|---|---|---|---|---|
| [WPF-UI](https://www.nuget.org/packages/WPF-UI/4.3.0), [documentación](https://wpfui.lepo.co/documentation/) | **4.3.0 instalada**; compatible por TFM con .NET 10 WPF | Iconos empaquetados; controles de navegación, diálogos, snackbar y listas; apariencia nativa WPF | Fusionar nuevos diccionarios o actualizarla puede cambiar controles del editor. Hoy ya está globalmente fusionada. Los avisos incluyen componentes y fuentes con condiciones propias | Paquete gratuito, MIT; avisos de terceros en `app/Notices` | Mantener versión. Reutilizar controles selectivos en vistas exteriores con recursos explícitos. No instalar extensión del IDE ni cambiar `App.xaml` |
| Controles WPF existentes + recursos exteriores propios | .NET 10 actual | `Grid`, `ListView`, virtualización y estilos con nombre; máximo control de aislamiento | Requiere cuidar estados y accesibilidad; no inventar controles dibujados que pierdan UIA | Sin coste adicional; licencias del framework actual | **Base recomendada** para biblioteca, cuenta y diálogos |
| [.NET MAUI Community Toolkit](https://www.nuget.org/packages/CommunityToolkit.Maui/15.0.1), [guía](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/maui/) | 15.0.1 consultada; no instalada; depende de Maui.Controls ≥10.0.90 y Toolkit.Core ≥15.0.1 | Behaviors, converters, animaciones, vistas auxiliares | Nueva dependencia y registro `UseMauiCommunityToolkit`; no garantiza Material 3 ni evita sobrecarga global de popups. Debe probarse con la configuración de Android actual | Gratis, MIT; publicación consultada 21-08-2026 | Posponer hasta existir una necesidad concreta que los controles actuales no cubran |
| [MAUI CollectionView](https://learn.microsoft.com/en-us/dotnet/maui/user-interface/controls/collectionview/?view=net-maui-10.0) | Incluida en MAUI 10.0.120 | Listas desplazables, selección, agrupación y reutilización visual | Probar medición, fuentes grandes y agrupación; no ponerla dentro de otro scroll que anule su ventaja | Sin paquete extra; framework existente | **Recomendada** para listas exteriores de episodios/personajes |
| [CommunityToolkit.Mvvm](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2) | 8.4.2 consultada; no instalada | Propiedades observables y comandos; portable, mantenida por Microsoft/.NET Foundation | No hay arquitectura MVVM que conservar; imponerla ahora implicaría una refactorización ajena al rediseño | Gratis, MIT | No añadir por estética. Evaluar solo para una vista exterior compleja y aislada, si reduce código demostrado |
| Iconos existentes: Fluent WPF / Lucide Android | WPF-UI 4.3.0; assets SVG locales sin versión npm instalada | Sin nuevas fuentes de sistema; símbolos equivalentes según plataforma; licencia Lucide empaquetada | Diferencias de trazo; no trasladar la fuente Segoe de Windows a Android. Lucide tiene ISC y elementos derivados de Feather/MIT | Sin coste; MIT/avisos específicos de Fluent y fuente, ISC+MIT de Lucide | Contrato semántico único; no añadir una tercera biblioteca. El prototipo usa Lucide disponible en el visor, no añade paquetes a la app |
| [FlaUI.UIA3](https://www.nuget.org/packages/FlaUI.UIA3/5.0.0), [repositorio](https://github.com/FlaUI/FlaUI) | 5.0.0 consultada; no instalada | Automatización WPF repetible mediante UIA, selectores y aserciones | Solapa el Computer Use disponible; requiere proyecto de pruebas y mantener selectores. No demuestra por sí sola DPI o calidad visual | Gratis, MIT; dependencia FlaUI.Core y wrappers UIA | Mantener Computer Use + capturas ahora. Añadir FlaUI solo si se decide una suite repetible fuera de Codex |
| ADB + emulador + helper actual | Herramientas Android ya instaladas | Inspección de jerarquía, navegación y capturas reales; utilizadas en esta auditoría | No reemplazan TalkBack ni dispositivos físicos; estabilidad del emulador separada de la APK | Herramientas existentes; términos del SDK Android | Reutilizar; no instalar otro stack para las mismas comprobaciones |
| [Appium UiAutomator2](https://github.com/appium/appium-uiautomator2-driver) | `package.json` consultado: 9.0.1; requiere Appium 4; no instalado | Automatización Android de caja negra y matriz de dispositivos | Servidor Node/driver/cliente adicionales; compatibilidad de versiones y más mantenimiento | Gratis, Apache-2.0 para el driver | Reservar para CI o pruebas físicas automatizadas si ADB se vuelve insuficiente |

Se consultó el índice público de vulnerabilidades de NuGet para WPF-UI, CommunityToolkit.Maui, CommunityToolkit.Mvvm, FlaUI.Core y FlaUI.UIA3: no devolvió avisos para esos identificadores. Registro: `baseline/nuget-advisories.json`. **Esto no es una certificación de ausencia de vulnerabilidades**, ni una auditoría de todos los transitivos o de Appium; deberá repetirse con las versiones fijadas antes de introducir cualquier dependencia.

No se instalaron paquetes, fuentes, extensiones ni herramientas de pago. La URL de pruebas MAUI indicada en el encargo no pudo recuperarse mediante el navegador de investigación; la evaluación de Appium se apoyó en su repositorio oficial.

## 8. Riesgos y controles técnicos

1. **Alto: estilos globales.** Crear diccionarios exteriores con prefijo `Exterior.*`, sin modificar recursos de aplicación ni claves `Ink`, `Panel`, `PrimaryButton`, etc. Evitar estilos implícitos cuyo alcance cruce hacia el editor.
2. **Alto: archivos mixtos de Android.** Construir nuevos componentes exteriores y mantener los helpers de escritura como están. No cambiar handlers globales ni `StudioSheet` para lograr un nuevo aspecto exterior.
3. **Alto: navegación y guardado.** Conservar callbacks de entrada/salida y el ciclo de vida. Ningún cambio visual debe saltarse flush, permisos o conciliación.
4. **Medio: listas grandes.** Reemplazar pilas de controles solamente en las bibliotecas exteriores. Medir con fixtures grandes, sin fabricar capítulos reales.
5. **Medio: permisos.** Ocultar o explicar acciones según el rol ya devuelto por la API; la presentación no concede acceso y no sustituye la validación del servidor.
6. **Medio: popups fuera del árbol.** Los nuevos diálogos deben recibir recursos propios explícitamente; no arreglar su apariencia modificando el tema de toda la aplicación.
7. **Medio: cambio de icono.** Windows necesita ICO multirresolución y PNG; Android, recursos de launcher adaptativos y splash. Prepararlos desde el original, sin alterar su diseño. Evaluar legibilidad a 16/24/32/48 px; no sustituirlo por un dibujo simplificado sin autorización.
8. **Aceptación pendiente:** las capturas y comprobaciones de un prototipo no equivalen a validar los futuros controles WPF/MAUI. La matriz nativa se ejecutará después de aprobar la propuesta.
