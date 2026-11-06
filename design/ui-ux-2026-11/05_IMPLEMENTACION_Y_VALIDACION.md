# Implementación y validación nativa · Windows 1.3.5 / Android 0.1.4

Código de implementación: `14c89bd`.

Dirección aprobada por el usuario: **Windows · Producción** y **Android · Biblioteca**. Este informe corresponde a la implementación posterior a A/B, no al prototipo HTML.

## Resultado y límites

Windows 1.3.5 se compiló como aplicación WPF autocontenida, se empaquetó con Inno Setup y se instaló sobre la versión anterior en la PC, después de que el usuario guardara y cerrara el editor. Se observó el inicio instalado con las producciones reales y el perfil de Ramón: foto, rol administrador y cuatro permisos del servidor. No se escribieron guiones de producción durante esa comprobación.

Android 0.1.4 / versionCode 5 se compiló como APK Release privada con el mismo identificador y certificado. Se instaló como actualización sobre la APK anterior, conservando los documentos locales de los emuladores. Las capturas móviles son de MAUI ejecutándose en Android; no son mockups.

No se implementó OTA, no se desplegó el backend y no se publicó una versión automáticamente. El prompt de rediseño exige «No publicar versiones automáticamente». Los paquetes nuevos se entregan localmente; los enlaces de las versiones previamente distribuidas se conservan en el README. El respaldo de código fuente mediante commits es independiente de distribuir instaladores.

## Navegación implementada

| Área | Cambio y módulos |
|---|---|
| Windows: inicio | Continuar escribiendo, producciones con carátula opcional, recientes y accesos secundarios. Una producción usa composición horizontal; varias usan tarjetas adaptables. `app/Exterior/StudioLibraryView.cs` |
| Windows: biblioteca | Guiones / Personajes / Apoyo; temporadas, orden por capítulo, búsqueda, filtro de tipo, selección y recuperación del contexto del documento. ListBox virtualizada con reciclaje. |
| Windows: personajes exteriores | Agrupados por jerarquía existente, búsqueda y filtro de tipo, referencia real cuando existe. Cada fila abre la ficha existente sin rediseñarla. |
| Windows: cuenta y administración | Perfil personal separado de administración, foto, cargo, permisos y reingreso. `ExteriorAccountWindow.cs`; presentación de `StudioAccountWindow.cs` y `StudioProjectWizard.cs`. |
| Windows: restantes exteriores | Recientes, sincronización y marcos de importación/exportación/consulta usan recursos exteriores locales. No se alteran sus servicios ni formatos. |
| Android: inicio | Marca oficial, continuar, producciones, crear/abrir y archivos locales. Navegación inferior en teléfono; rail lateral en tablet. La entrada **Estudio** conduce a producciones; su descripción accesible lo explicita. |
| Android: listas | CollectionView, temporadas, búsqueda y categorías; lista de personajes agrupada, filtrable y con referencias existentes. `app/Mobile/Exterior/ExteriorViews.cs`. |
| Android: cuenta | Pantalla compacta, acceso Google visible antes de consultar la red, perfil/permisos y recuperación local. `ExteriorSheet.cs` y adaptadores visuales de `AccountRecovery.cs`. |

Los adaptadores llaman a los flujos ya existentes. No se añadieron permisos, endpoints, sincronización alternativa ni un nuevo modelo de sesión. Un proyecto vinculado no se presenta como prueba de que todos sus cambios se hayan publicado: cada guion muestra el estado disponible de su copia local y confirmación API.

## Aislamiento del editor

Los estilos exteriores se crean en `ExteriorUi` y `ExteriorViews`. No se fusionan en `Application.Resources`, ni se sustituyen los helpers de los editores. `StudioSheet` de las herramientas móviles permanece intacto; las pantallas exteriores usan un host nuevo.

[84 comprobaciones de integridad](native-evidence/protected-source-integrity.json) comparan archivos completos o segmentos protegidos con `01d7b9d1cb1702e6ee52583ca0f64f9255d30208`. Pasaron todas:

- Windows: XAML principal, recursos globales, código principal, bloques, editor continuo, pestañas, herramientas, perfil integrado y comandos del escritorio.
- Android: RenderEditor y el código posterior de escritura, ficha desde Dossier en adelante, StudioSheet, herramientas, páginas de colaboración, App y MauiProgram.
- Núcleo, cliente compartido y backend: archivos del baseline sin cambios.

Las excepciones previstas son el icono de la ventana/aplicación, los adaptadores para mostrar/ocultar la superficie exterior y las llamadas de navegación a la lista exterior de personajes. Los esquemas, identidades, guiones y contenido de las fichas no se migran.

## Pruebas y evidencia

| Comprobación | Resultado y evidencia | Alcance real |
|---|---|---|
| Núcleo | [105 checks](native-evidence/core-checks.txt) | Importación, formato, identidades, escenas, equivalencia y otros casos existentes. |
| Cliente | [34 checks](native-evidence/client-checks.txt) | Sesión, autorización, publicación pendiente, límites de descargas y recuperación, con fixtures. |
| WPF funcional | [18 checks](native-evidence/editor-regression.txt) en la publicación final | Abrir, editar, autoguardar, deshacer/rehacer, vistas, pestañas, elenco separado, exportación Word/PDF y retorno al editor. Copias aisladas. |
| Capítulo de referencia | 62 escenas y 716 parlamentos conservados | Se leyó el snapshot Word del primer capítulo; su huella permaneció intacta. No se editó el original en Drive. |
| WPF exterior/recuperación | [16 checks](native-evidence/windows-checks.txt) | Ventanas 960×600, 1440×920 y 1920×1080; 1.000 documentos; reciclaje; búsqueda y retorno; 30 proyectos; cuenta sin sesión y fixture de rechazo 401. |
| Instalación Windows | Instalador 1.3.5 terminado sin reiniciar; DLL instalada 1.3.5.0 | Se observó la biblioteca y cuenta del programa instalado. El registro de instalación y capturas con datos reales quedan en outputs locales. |
| Android 10 / API 29 | [Instalación/arranque](native-evidence/android10-launch.json) | APK Release, actualización, biblioteca visible y proceso vivo, sin cierre de aplicación registrado durante el arranque. |
| Android 16 / API 36 | [Comprobaciones nativas](native-evidence/android-native-checks.txt) | Actualización Release, escritura técnica, deshacer, cierre del proceso y reapertura conservando el marcador local. |
| Android: tamaño/fuente | 360 dp normal, 320 dp con fuente 130 %, tablet 1067 dp con fuente 130 % | Inicio, navegación y acceso a cuenta observados. Se corrigió el recorte de la etiqueta de navegación detectado al ampliar letra. Ajustes limitados a los emuladores y restaurados al terminar. |
| Personajes Android | Búsqueda Junpei y filtro Principales | Etiquetas de jerarquía e iniciales; la apertura de la ficha existente se comprobó también en la variante QA con datos técnicos. No se guardaron cambios de fichas. |
| Reingreso Android | Fixture de sesión caducada en paquete QA; cuenta sin sesión en Release | Botón de Google accesible y borrador conservado. No equivale a completar Google en el teléfono real. |

La escala Windows observada fue **100 %** ([DPI nativo](native-evidence/windows-dpi.json)). No se alteró el DPI del escritorio del usuario. 125/150/200 %, Narrador, TalkBack y dispositivos físicos siguen pendientes; no se sustituyen esas pruebas por capturas escaladas. La navegación y nombres accesibles se inspeccionaron con UIA/Android UI Automator; se comprobó el foco de búsqueda con teclado en Windows.

La prueba de 1.000 elementos corresponde a WPF, no a una medición de rendimiento móvil. La CollectionView móvil está virtualizada, pero no se midió una biblioteca autenticada de 1.000 guiones en Android. No se repitió el acceso Google completo, la edición simultánea ni una publicación real Drive desde la APK en este encargo visual. La sesión Windows existente sí fue verificada mediante su flujo normal.

## Capturas de las aplicaciones nativas

Los datos técnicos de algunas capturas se identifican como ensayo. Las capturas A/B anteriores siguen en `baseline/` y `proposal-evidence/`.

![Inicio WPF con producción de prueba](native-evidence/windows-home.png)

![Biblioteca WPF](native-evidence/windows-library.png)

![Biblioteca WPF en ventana mínima](native-evidence/windows-compact.png)

![Inicio MAUI](native-evidence/android-home.png)

![Lista MAUI filtrada](native-evidence/android-character-search.png)

![Cuenta Android con fuente ampliada](native-evidence/android-account-compact-font130.png)

![Tablet con navegación lateral](native-evidence/android-tablet-font130.png)

## Marca, dependencias y empaquetado

Se reutilizaron WPF-UI 4.3.0, .NET MAUI 10.0.120, Fluent y los SVG Lucide locales. **Cero nuevas dependencias de ejecución**, ninguna migración de framework y ningún recurso remoto de diseño.

El archivo oficial se llama PNG pero sus bytes originales son JPEG RGB. Se preservó intacto; las copias para recursos nativos se codificaron como PNG sin cambiar los píxeles decodificados. [Integridad del icono](native-evidence/icon-integrity.json). ICO de Windows multirresolución con marcos BMP para compatibilidad WPF; launcher Android adaptativo con fondo negro y zona segura. El icono antiguo de la barra del editor se conserva para respetar su referencia protegida.

Se incorporó el aviso Apache-2.0 de OpenSans, ya empaquetada antes de este rediseño. Lucide conserva su licencia existente. No se sustituyeron ilustraciones de producción ni se generaron carátulas.

Identidades conservadas: AppId del instalador Windows, ruta por usuario, paquete Android `studio.infinitybrothers.script`, certificado de firma y parámetros JNI/AOT que resolvieron el cierre de las primeras APK. El instalador conserva su política de aplicaciones abiertas. Solo cambian versión y recursos aprobados; no se añade actualizador.

[Manifiesto de paquetes y SHA-256](native-evidence/packages.json). Las claves y su contraseña protegida permanecen fuera de Git y de la entrega. El script existente de compilación reutiliza la firma protegida sin imprimirla.

## Pendientes y próxima etapa

1. Aceptación en Poco X7, Motorola G75 y Galaxy Tab S6 Lite, con cuenta Google y Drive reales.
2. DPI Windows adicionales y lectores de pantalla, además de mediciones con bibliotecas móviles mayores.
3. Tema claro: especificado en B; no está activado en estas aplicaciones.
4. El título protegido del editor conserva la cadena histórica 1.3.2; la metadata del programa instalado es 1.3.5. No se modificó esa cadena fuera del alcance aprobado.
5. Distribución de los paquetes nuevos cuando se autorice; el prompt actual impide publicación automática.
6. OTA permanece como [documento técnico de preparación](03_OTA_PREPARACION.md), sin botones operativos ni servicios nuevos.

Para volver al diseño anterior se puede revertir el commit de la implementación, revisando primero cambios posteriores del usuario. No se necesita reset destructivo, migración de documentos ni cambio de claves.
