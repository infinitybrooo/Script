# Fase B · sistema visual y propuesta de navegación

**Documento original de propuesta A/B. Dirección aprobada y posteriormente implementada; véase [resultado C/D/E](05_IMPLEMENTACION_Y_VALIDACION.md).** Este documento conserva la especificación de diseño. Se conserva WPF en Windows y .NET MAUI en Android, sin cambios de autenticación, almacenamiento, contenido o editores.

## 1. Decisión de diseño

La pantalla inicial debe permitir responder, en este orden: «¿Qué estaba escribiendo?», «¿En qué producción trabajo?» y «¿Dónde creo o abro otro archivo?». La administración aparece cuando se necesita administrar; no ocupa el centro del trabajo creativo.

Se proponen dos composiciones Windows:

| Opción | Composición | Ventaja | Compromiso |
|---|---|---|---|
| **Producción, recomendada** | Continuar arriba; una producción horizontal con carátula opcional y accesos Guiones/Personajes/Apoyo; recientes debajo. Con varias producciones, cuadrícula adaptable o lista | Funciona con el proyecto CheatGuys! actual y también con una biblioteca creciente; identidad editorial clara | Exige reglas de distribución según ancho y número de proyectos |
| Archivo | Producciones en filas y documentos recientes en lista densa; énfasis en escanear títulos/ubicaciones | Mayor densidad y menor dependencia de imágenes | La identidad de cada producción tiene menos protagonismo |

No son dos temas de color del mismo formulario: cambian qué información organiza la pantalla y cómo se accede a ella. Se recomienda Producción como predeterminada y evaluar Archivo como vista de biblioteca si el estudio la necesita, sin añadir otro modo al editor.

## 2. Marca e iconografía

- Se utiliza el PNG original aprobado, sin recorte, redibujo, eliminación de fondo ni reemplazo. El hash queda en `baseline/approved-icon.json`.
- En la propuesta aparece a 34–36 px en la cabecera. El icono identifica la aplicación; no sustituye la carátula del proyecto CheatGuys!.
- Sin carátula oficial: superficie neutra con símbolo de producción. No usar el icono de la aplicación como si fuera arte del proyecto ni generar ilustraciones.
- Implementación posterior: derivados ICO multirresolución para ejecutable/instalador/accesos, PNG de cabecera y recursos Android adaptativos/splash. Verificar tamaños pequeños y máscara circular antes de publicar. Mantener el original como fuente maestra.
- Iconos por concepto: biblioteca, documento, producción, personajes, apoyo, reciente, almacenamiento, nube, sincronización, permiso, perfil, configuración, ayuda. Fluent de WPF-UI en Windows y los SVG Lucide locales en Android; no depender de una fuente no empaquetada.
- Símbolos siempre acompañados de nombre o descripción accesible. Estado de nube no se expresa solo con color.

## 3. Sistema visual exterior

Los valores son una especificación de las **pantallas exteriores**, no cambios de los tokens globales del programa.

### Color

| Token propuesto | Oscuro | Claro preparado | Uso |
|---|---|---|---|
| `Exterior.Background` | `#141519` | `#F7F7FA` | Fondo de biblioteca |
| `Exterior.Surface` | `#1C1E24` | `#FFFFFF` | Navegación, agrupación y diálogo |
| `Exterior.Raised` | `#252831` | `#ECECF2` | Hover / control secundario |
| `Exterior.Text` | `#F1F0F5` | `#24232C` | Texto principal |
| `Exterior.TextSecondary` | `#B6B8C6` | `#595B6A` | Metadatos legibles, no deshabilitados |
| `Exterior.Line` | `#3C3F4D` | `#C3C5D0` | Separadores discretos; no confundirlos con el borde accesible de un campo |
| `Exterior.ControlBorder` | `#737787` | `#808391` | Contorno identificable de campos y botones con borde |
| `Exterior.Accent` | `#C2ACFF` | `#6840B9` | Una acción primaria por grupo y selección |
| `Exterior.OnAccent` | `#211334` | `#FFFFFF` | Contenido de botón primario |
| `Exterior.Selected` | `#332B47` | `#EEE6FB` | Destino/filtro seleccionado |
| `Exterior.Success` | `#95DBB5` | `#246E49` | Confirmación acompañada de texto |
| `Exterior.Pending` | `#F1CC8C` | `#7B4B05` | Pendiente o atención sin error destructivo |
| `Exterior.Error` | `#FFB4B4` | `#A82734` | Error recuperable, con siguiente acción |

Los pares de texto se comprobaron mediante luminancia sRGB; los ratios exactos están en `proposal-evidence/contrast.json`. La variante clara está preparada en el prototipo y la especificación; **no está activada en el programa**. Su futura selección se limitará a las vistas exteriores: no recoloreará el editor ni el tema global de MAUI.

### Tipografía, densidad y componentes

| Componente | Windows exterior | Android exterior |
|---|---|---|
| Fuente | Segoe UI ya utilizada en Windows; no cambiar la fuente del guion | OpenSans ya empaquetada, con licencia Apache-2.0 indicada en los TTF; conservar avisos al distribuir. El prototipo usa fuente de sistema y no simula métricas MAUI exactas |
| Título de pantalla | 26–28 DIP, semibold | 24–28 sp, adaptado al tamaño de fuente del sistema |
| Sección / contenido | 17–18 / 14 DIP | 17–18 / 15–16 sp |
| Metadatos | 12–13 DIP | 12–13 sp; no impedir escalado |
| Espaciado | Base 4: 4/8/12/16/24/32 DIP | Base 4; márgenes 16–20 dp y separación según objetivo táctil |
| Controles | 32–36 DIP en ratón; ampliar para táctil cuando corresponda | Área interactiva mínima 48×48 dp; icono visible de 20–24 dp |
| Filas | 54–66 DIP iniciales, altura adaptable a texto; densidad compacta opcional | 64–76 dp aproximados; crecer para nombre/título largo o fuente grande |
| Radios | Campo/botón 6–8; superficie 10–12 | Campo/botón 10–12; tarjeta principal 14–16 |
| Elevación | Jerarquía por superficies y espaciado; sombra solo en flotantes | Superficies tonales; evitar cajas elevadas en cada episodio |
| Selección | Fondo tenue, texto/icono y señal accesible | Indicador seleccionado y nombre legible; no depender de violeta |
| Foco | Visible y separado del hover; ruta por teclado y aceleradores existentes | Estados táctiles, descripción semántica y TalkBack |
| Movimiento | 100–160 ms para estados simples, respetar reducción de movimiento | Breve feedback de acción; sin animaciones que retrasen abrir un guion |

Un título largo no se reduce a letra minúscula ni desaparece con unipsis sin alternativa. Permitir hasta dos líneas y acceso al nombre completo; altura variable y prueba con fuentes grandes. En listas extensas conservar virtualización y el elemento seleccionado al volver.

### Estados y mensajes

| Estado real | Presentación propuesta | Acción coherente |
|---|---|---|
| Sin datos aún | Título y explicación breve, sin spinner indefinido | Crear o abrir; explicar si requiere sesión |
| Cargando biblioteca | Indicador de carga de esa región | Mantener cuenta y navegación; conservar contenido anterior cuando sea válido |
| Sin coincidencias | «No hay coincidencias» dentro de la lista | Limpiar/modificar búsqueda; no presentar biblioteca vacía |
| Trabajo local | Disco + «En este dispositivo» | Abrir sin sesión |
| Proyecto vinculado | Nube + «Vinculado a Drive» | No afirmar que todos sus cambios estén subidos |
| Cambio pendiente | Nube/subida + «Guardado local · pendiente» | Reintento existente cuando haya conexión/sesión |
| Confirmado por API | Check + confirmación y fecha si existe en el estado | Consultar la versión; no fabricar un timestamp |
| Sin conexión | Aviso no modal y copia local conservada | Continuar en local; reintentar cuando corresponda |
| Sesión caducada | Aviso visible y acción «Volver a iniciar sesión» | Abrir el flujo de cuenta actual; no borrar documentos |
| Sin autorización | Explicar que esa acción necesita acceso al proyecto | Ir a cuenta o contactar al administrador por los medios existentes |
| Versiones en conflicto | Estado destacado cerca del documento | Usar comparación/resolución existente; no reemplazo silencioso |
| Error de operación | Explicación concreta, qué se conserva y siguiente acción | Reintentar/cancelar; detalles técnicos fuera del mensaje principal |

Los estados que muestra la propuesta son ilustrativos. En implementación se obtendrán del estado actual de sesión, proyecto, archivo y API; nunca de un color elegido por el usuario ni solo de que haya una carpeta configurada.

## 4. Navegación Windows propuesta

```text
Biblioteca (mismo host principal de inicio)
├─ Continuar → editor actual
├─ Producciones → producción seleccionada
│  ├─ Guiones → temporada → filtros de tipo → episodio → editor actual
│  ├─ Personajes → lista exterior → ficha actual
│  └─ Apoyo → referencias → visor existente
├─ Recientes → documentos abiertos/recientes
├─ En este equipo → archivos locales
├─ Nuevo proyecto → LOCAL o DEL ESTUDIO → flujos existentes correspondientes
├─ Nuevo guion / Abrir archivo
├─ Sincronización → estado y resolución existentes
├─ Administración [si el rol lo permite] → ventana administrativa dedicada
├─ Mi cuenta [cabecera] → perfil, rol, cargo, acceso, cambio/cierre de sesión
└─ Secundarias: incorporar guion / formatos y ayuda / volver al editor
```

El título/breadcrumb indica si se está en biblioteca, producción o administración. Biblioteca/recientes son destinos; crear/importar son acciones. No colocar archivos locales bajo «Cuenta». El avatar o icono de persona es la entrada al perfil, usando la foto real únicamente cuando la sesión válida la proporcione y con inicial/símbolo de respaldo.

Al volver del editor conservar proyecto, biblioteca, temporada, búsqueda, selección y desplazamiento. Las pestañas y documentos abiertos del editor se mantienen mediante sus mecanismos actuales, sin reconstruir su árbol visual ni reemplazar el modelo.

### Biblioteca de producción

- Guiones, Personajes y Material de apoyo son el primer nivel. Temporadas es el segundo, visible únicamente al explorar guiones.
- Mantener números y categorías de los metadatos. Usar `EpisodeOrder`/`EpisodeLibrary`; especiales, minisodios y «sin temporada» conservan su identidad. No deducir categoría de palabras en el título.
- Fila: número editorial, título, temporada/capítulo/tipo, estado real y menú contextual. Nombre completo accesible.
- Carátula se modifica desde el contexto del proyecto, no como botón repetido en todas las tarjetas de inicio.
- Menús solo contienen operaciones existentes habilitadas por sus permisos. No inventar duplicado/archivado/favoritos documentales si no hay soporte real.
- Personajes: usar `CharacterHierarchy.Sort/Type`; no reconstruir categorías ni reordenar canon. Filtrar por nombre/tipo; inicial o retrato existente. La ficha abierta conserva datos y controles actuales.

### Cuenta y administración: alternativas antes de implementar

| Alternativa | Funcionamiento | Impacto técnico | Evaluación |
|---|---|---|---|
| **Híbrida, recomendada** | Perfil desde cabecera; administración dedicada con sidebar y componentes exteriores comunes; mismo contexto de cuenta | Bajo/medio: reaprovecha `StudioAccountWindow` y sus servicios; aislar recursos y separar presentación del perfil | Menor riesgo para editor, permisos y flujos; buena para tareas administrativas largas |
| Todo embebido en inicio | Perfil y administración reemplazan el contenido de biblioteca en el mismo host | Medio/alto: adaptar ventana/modal, propietarios de diálogos, cancelación al salir, foco y retorno | Posible, pero más fácil perder contexto o mantener peticiones vivas; no aporta valor suficiente inicialmente |
| Diálogos por cada tarea | Mantener varios flotantes más pequeños con acceso común | Bajo al principio, alto de mantenimiento y navegación | Útil para confirmaciones puntuales; no como estructura principal de administración |

La superficie administrativa tendrá Mi cuenta/Perfil, Proyectos, Colaboradores, Autorizaciones, Drive del estudio y Actividad según el rol. Las operaciones existentes continúan con sus comprobaciones de servidor. `administrator`, `editor`, `commenter` y `reader` no se reinterpretan por el rediseño. Un cargo de texto no equivale a un permiso.

El prototipo permite explorar la organización del destino administrativo en su marco de demostración; la opción híbrida usaría el host de ventana dedicado al implementarse. No se ofrece cambiar entre arquitecturas desde una preferencia del programa.

### Diálogos exteriores

Crear/importar/configurar: encabezado breve, contexto del proyecto, campos agrupados, ayuda cerca del campo, acción principal inequívoca y Cancelar. Mantener validaciones y selector de destino. Los errores recuperables pertenecen a la ventana que los produjo. No modificar diálogos de escenas, bloques ni herramientas protegidas.

## 5. Navegación Android propuesta

```text
Destinos principales exteriores: Inicio / Producciones / Cuenta
├─ Inicio: continuar → producción reciente → crear/abrir → acceso a archivos locales
├─ Producciones: filas de proyectos → proyecto → temporadas → episodios
│  ├─ Guiones
│  ├─ Personajes: lista agrupada → ficha actual
│  └─ Apoyo cuando el cliente ya disponga de esa operación
└─ Cuenta: perfil/permisos, estado, cambio/reingreso, recuperación y ayuda

Abrir guion → editor actual SIN nueva barra de navegación inferior
Volver → contexto exterior anterior; conservar el documento
```

- Tres destinos del mismo nivel; temporadas y bibliotecas del proyecto son controles secundarios.
- En teléfono, filas en vez de botones altos. En tablet, rail/lista y contenido según el ancho disponible; no repetir la barra inferior estirada ni modificar el editor para conseguirlo.
- La entrada a cuenta debe estar disponible sin hacer primero una petición que requiera sesión. Reutilizar `AccountRecovery`, sin cambiar el mecanismo Google.
- El inicio no repite una lista larga de documentos bajo el guion destacado. «En este dispositivo» lleva a su lista y temporadas; recuperación queda en Cuenta.
- Crear y abrir conservan su acceso directo; recuperación, ayuda y opciones son secundarias. Ningún botón flotante tapa filas.
- Barra inferior solo en destinos exteriores; el editor y la ficha continúan con sus controles actuales. Respetar safe areas e insets sin alternar globalmente la barra nativa de `NavigationPage`.
- Android no tiene hoy la administración completa de Windows: presentar el estado y permisos, sin botones que finjan crear autorizaciones o carpetas desde la APK.

Dispositivos de aceptación del estudio: Poco X7, Motorola G75 y Galaxy Tab S6 Lite. Su versión de Android y escala de fuente se anotarán al probarlos; no se presume una versión por el modelo.

## 6. Cambios estructurales concretos posteriores a la aprobación

| Área | Archivos existentes que intervienen | Nuevos componentes propuestos | Qué se conserva |
|---|---|---|---|
| Recursos Windows exteriores | consumidores en `StudioLibraryWindow.cs`, `HomeWindow.cs`, `StudioAccountWindow.cs` | `app/Exterior/ExteriorTheme.xaml`, controles con claves explícitas, `ExteriorIcons.cs` | `App.xaml`, estilos/editor, versión WPF-UI |
| Biblioteca | `StudioLibraryWindow.cs`; únicamente montaje/callbacks exteriores de `StudioLibrary.cs` | `LibraryHomeView`, `ProductionLibraryView`, `ProductionRow`, `ScriptLibraryRow` bajo `app/Exterior` | Catálogo, identidad, orden, callbacks de abrir/crear/importar |
| Recientes / locales | `HomeWindow.cs`, presentación exterior | Vistas/listas reutilizables exteriores | Sesiones, archivos y documentos abiertos |
| Cuenta / administración | `StudioAccountWindow.cs`, `StudioProjectWizard.cs`, presentación de `ApiSyncWindow.cs` | Encabezado de cuenta y secciones exteriores; ventana dedicada conservada | `StudioAccount`, servicios, permisos, conexiones, confirmaciones |
| Lista de personajes | entrada exterior de `StudioLibraryView.Library` | Lista exterior conectada a la apertura de ficha actual | `CharacterPanel`, ficha, `CharacterHierarchy`, contenido |
| Android inicio | solo construcción exterior de `WorkbenchPage.Home` | `Mobile/Exterior/ExteriorHomeView`, `ExteriorTokens`, controles de filas | `RenderEditor`, paleta/helpers compartidos y ciclo de vida |
| Android producción | vistas exteriores de `Mobile/StudioLibrary.cs` | `ExteriorProductionPage`, listas MAUI `CollectionView` | API y operaciones de descarga, selección de versión, identidad |
| Android personajes | construcción de lista en `CharactersAndFiles.Characters` | Lista compacta/agrupada exterior | `Dossier`, edición larga, imagen/RGB, altas actuales |
| Android cuenta | presentación de `AccountRecovery.Account` | Host exterior y grupos visuales propios | `SessionEnded`, `ClearAccount`, validación y retorno Google |
| Secundarias | ventanas exteriores señaladas en auditoría | Diálogos exteriores con estilos explícitos | Exportación, importación, seguridad del visor y resolución |
| Icono | recursos de aplicación y empaquetado solo en fase aprobada | Derivados técnicos del PNG oficial | Package ID, firma, claves, AppId de instalador |

Los nombres de archivos nuevos son **propuestos**, no módulos que ya existan. No se extraerá ni se reescribirá todo `WorkbenchPage` para implantar esta estructura. Los adaptadores exteriores pueden seguir usando callbacks: no requieren imponer MVVM.

## 7. Implementación por fases y puertas de salida

| Orden | Fase / módulo | Riesgo | Entrega y criterio antes de seguir |
|---|---|---|---|
| 0 | A/B actuales | Bajo | Auditoría, referencias, baseline, propuesta revisable. **Aprobación del usuario antes de C/D** |
| 1 | C1: recursos exteriores e icono | Bajo/medio | Componentes aislados; comprobar contraste, tamaño pequeño del icono y editor Windows sin cambios |
| 2 | C2: inicio / biblioteca Windows | Medio | Una y muchas producciones; crear/abrir por callbacks actuales; retorno al editor conserva contexto |
| 3 | C3: producción / recientes / lista exterior de personajes | Medio | Temporadas, minisodios, títulos largos y lista grande; fichas y editor idénticos |
| 4 | C4: perfil / administración / diálogos | Medio/alto | Navegación y todos los roles en fixtures; operaciones administrativas no cambian; nunca escribir en producción para probar diseño |
| 5 | D1: inicio / cuenta Android exterior | Medio | API 29 y 36; reingreso accesible, safe areas, fuentes grandes; regresión del editor |
| 6 | D2: bibliotecas y listas móviles | Medio | Teléfono/tablet, búsqueda, categorías, retorno, desplazamiento; sin nuevas acciones de datos |
| 7 | E: integración nativa y entrega | Alto por amplitud | Matriz real, comparación antes/después, compilaciones y paquetes privados solo al completar validación |
| Después | OTA | Fuera de alcance | Informe técnico preparado; implementación con encargo y validación separados |

Cada módulo debe poder revertirse por separado. No publicar una versión solo por compilar, ni instalar un paquete visual para corregir una mala distribución.

## 8. Matriz mínima de aceptación nativa pendiente

### Windows

- Ventanas 1920×1080, 1440×920 y mínimo **960×600 DIP** soportado por `MainWindow`; cuenta administrativa tiene mínimo actual 980×660. Adaptar ese host sin reducir mínimos del editor.
- DPI 100/125/150 %, anotando tanto tamaño físico como efectivo; no cambiar el escalado global del PC del usuario sin necesidad. Usar entorno de prueba o pantallas disponibles.
- Oscuro y claro exterior, si se implementa; editor con su apariencia aprobada.
- Tab/Shift+Tab/Enter/Escape, menús por teclado, foco después de cerrar ventana, Narrator y nombres UIA.
- 0/1/3/30 proyectos y listas de 100/1000 documentos sintéticos; nombres largos, categorías editoriales y ventana administrativa.

### Android

- API 29 y 36 de prueba; teléfono compacto y grande; tablet. Registrar dimensiones dp/densidad, no solo resolución PNG.
- Gestos y navegación del sistema, barras de estado, safe areas, teclado en formularios externos, orientación cuando esté soportada.
- Fuentes 100/130/150/200 %, TalkBack, textos extensos, filas con varias líneas y scroll continuo.
- Invitado, sesión válida, sesión finalizada, sin permiso, sin red, local, pendiente y conflicto usando fixtures. Inicio Google real solo cuando el usuario esté disponible si requiere intervención.

### Regresión obligatoria de ambos editores

1. Comparar con `baseline/windows-editor-actual.png` y `baseline/android-editor-actual.png`, mismas dimensiones/escala y fixtures equivalentes.
2. Abrir editable existente, escribir, seleccionar, deshacer/rehacer, cambiar escena/modo y guardar en una copia de prueba.
3. Comprobar pestañas Windows, bloques/controles Android y navegación de herramientas; revisar que no apareció navegación exterior en el editor.
4. Verificar IDs, escenas/bloques/personajes y round-trip CGS con tests existentes, sin modificar el esquema.
5. Comprobar cuenta/caducidad/conflicto y retorno conservando el borrador mediante pruebas existentes; no convertir UI en cambios de servicio.
6. Si hay cualquier diferencia indirecta del editor, revertir el módulo visual y resolver el aislamiento antes de continuar.

Estas son pruebas futuras para las aplicaciones implementadas. Las comprobaciones realizadas ahora sobre el prototipo se enumeran separadamente en el registro de evidencia.
