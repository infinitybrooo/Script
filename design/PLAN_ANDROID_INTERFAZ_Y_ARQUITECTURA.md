# Android privado — diseño y plan de implementación

Fecha: 5 de noviembre de 2026. Complementa las secciones 3.3–3.9 de `PLAN_MAESTRO_TRES_ETAPAS.md`; no las sustituye.

## Decisión

Crear una interfaz Android independiente con .NET MAUI 10 y controles nativos, compartiendo `app/Core`. El objetivo es escribir guiones completos, no limitar el teléfono a revisar diálogos. La edición seguirá organizada por escenas y bloques con los mismos identificadores de Windows.

Este documento y la propuesta interactiva son preparación de producto. No constituyen una APK del editor ni una prueba en hardware. La comprobación de entorno existente corresponde a una aplicación mínima diferente.

## Dispositivos del estudio

Confirmados por el usuario: Poco X7 de 512 GB, Motorola G75 y Samsung Galaxy Tab S6 Lite. Falta verificar la versión instalada de Android y la generación concreta de la tablet; no se deducen del nombre comercial.

- Teléfonos: distribución compacta, navegación al alcance del pulgar y escritura con teclado abierto.
- Tablet: lista y detalle, o guion y una ficha, cuando el ancho útil lo permita. En vertical o pantalla dividida puede volver a una sola columna.
- La decisión depende del ancho de ventana en dp y del tamaño de fuente, no de la marca, resolución en píxeles o almacenamiento.
- Objetivo inicial propuesto: Android 10/API 29 o posterior, sujeto a comprobar los tres dispositivos. Target API 36 con el entorno ya instalado. No promete rendimiento por la capacidad de 512 GB.

## Investigación de interfaces: qué se adopta

Se revisaron documentación y referencias visuales oficiales; no se afirma haber instalado o probado las aplicaciones competidoras.

| Referencia | Hallazgo documentado | Aplicación a Infinity Script |
|---|---|---|
| [WriterDuet: layouts](https://www.writerduet.com/article/183-display-layouts) | En móvil, panel colapsable y acceso rápido a tipos de línea/herramientas; modo de concentración en escritorio. | Tipo de bloque a un toque; herramientas contextuales, sin una barra de escritorio completa. |
| [Arc Studio: notas](https://help.arcstudiopro.com/guides/notes-1) | Notas vinculadas a elementos, fijables y consultables junto al texto. | Fichas/notas sin abandonar la escena; panel lateral en tablet y hoja contextual en teléfono. |
| [Android: navegación adaptable](https://developer.android.com/develop/ui/views/layout/build-responsive-navigation) | Barra inferior, rail o drawer según ventana y cantidad de destinos. | Biblioteca/Recientes/Cuenta fuera del editor; escenas y recursos dentro del documento. |
| [Android: accesibilidad](https://developer.android.com/design/ui/mobile/guides/foundations/accessibility) | Áreas táctiles de al menos 48 dp, texto escalable y contraste. | Acciones etiquetadas, escala de fuente del sistema y jerarquía sin depender del color. |
| [Android: insets](https://developer.android.com/develop/ui/compose/system/insets) | Barras del sistema, recortes e IME afectan el área segura; edge-to-edge obligatorio en determinados targets/versiones. | Barra de escritura por encima del teclado y texto/cursor visibles. El principio se aplica mediante APIs Android/handlers MAUI, no copiando Compose a C#. |
| [MAUI 10: Editor](https://learn.microsoft.com/en-us/dotnet/maui/user-interface/controls/editor?view=net-maui-10.0) | Entrada multilínea, cursor/selección y seguimiento de selección en Android .NET 10. | Primer ensayo con entrada nativa por bloque, dictado y selección del sistema. No introduce un editor web nuevo. |

## Lenguaje visual

Fondo carbón `#141519`, superficies `#1D1F25` y `#272A32`, texto principal `#F1F0F5`, secundario `#BCBDC9`, acento lila `#C2ACFF`. Los estados usan texto además de icono/color. Se medirá contraste sobre los colores efectivos de cada pantalla.

- Interfaz: sans serif del sistema; cuerpo 16 sp, títulos 24–30 sp. Guion: monoespaciada 16–18 sp, con opción de cambiar fuente de lectura sin alterar exportación.
- Espaciado base 4/8 dp; márgenes 16–24 dp; bordes discretos; selección acentuada solo en el bloque activo.
- Iconos coherentes de una sola familia con etiquetas o nombres accesibles. El prototipo usa Lucide; el producto deberá incorporar recursos con licencia y sin depender de una CDN.
- La cubierta del proyecto aporta identidad. No llenar cada párrafo de tarjetas, bordes o selectores permanentes.
- Movimiento corto y funcional, respetando animación reducida. Sin brillo CRT ni efectos decorativos en la zona de escritura.
- Ajustar a 200% de fuente, TalkBack, contraste y navegación por teclado antes de aceptar el diseño.

## Pantallas y comportamiento

### Inicio y biblioteca

Encabezado de estudio y avatar arriba a la derecha. Una acción principal «Continuar escribiendo». Proyectos con carátula y nombre; recientes como filas legibles. «Nuevo guion» y «Abrir archivo» disponibles. Invitado funciona localmente. Guiones, fichas y referencias son listas separadas: un documento de producción no aparecerá como episodio.

### Proyecto

Temporada y episodios, con búsqueda y disponibilidad sin conexión. Destinos Guiones, Personajes y Referencias. Mostrar claramente cuál es el proyecto y el almacenamiento oficial. Las carátulas deben usar selector de archivos/fotos del sistema y una alternativa cuando no haya imagen.

### Editor recomendado: escena continua

Barra superior compacta: volver, título, estado de guardado y avatar. Selector de escena debajo. Se lee una escena con todos sus bloques; tocar un bloque activa sus herramientas, sin convertir todo el guion en formularios.

Barra contextual: tipo de bloque, personaje cuando aplica y añadir/siguiente bloque. Deshacer/rehacer accesibles. Acotación y modalidad pertenecen al diálogo; no son configuraciones generales. Con teclado abierto se oculta la navegación global y la barra queda encima del IME. El cursor y su selección no deben saltar al guardar o recibir cambios remotos.

El menú de inserción reúne acción, diálogo, transición, HUD, momento subjetivo, texto en pantalla/objeto, sonido, nota, cámara e inicio/fin de secuencia, usando `BlockKind` y `VoiceMode` existentes. Transiciones sugeridas incluyen CORTE A:, FUNDIDO A NEGRO y ENCADENADO A:, además de texto editable. Nunca inferir su significado solo por mayúsculas.

El selector de escenas permite ir, crear, reordenar, fusionar y eliminar con protección de contenido. La numeración se deriva del orden y las reglas del núcleo. Identidad de escena/bloque no depende del número visible.

Vista alternativa a ensayar: «Bloque enfocado», con un bloque editable y contexto previo/siguiente. Se evaluará frente a la escena continua por fluidez con teclado y selección; no representa dos editores incompatibles. La propuesta interactiva permite comparar ambas disposiciones.

Una vista de lectura separada puede paginar. La edición móvil usa ancho de pantalla; no encoge una hoja Carta hasta volverla ilegible. Zoom y fuente de vista no cambian el formato cinematográfico exportado.

### Personajes

Catálogo agrupado mediante `CharacterHierarchy`: Protagonistas, Principales, Secundarios, Antagonistas, Recurrentes, Terciarios y Sin clasificar; orden alfabético dentro de cada grupo. Mantener búsquedas y favoritos como filtros, no reemplazar categorías por orden reciente.

Ficha: retrato/nombre/color, después «Cómo habla», «Personalidad» y «Cómo actúa en escena». Relaciones, continuidad y aparición en escenas vienen después. Cada apartado indica referencia de biblia/temporada o versión editable. No inventar rasgos para completar apartados vacíos. Usar `CharacterDossier.Field` para respetar la selección de voz de T1.

Edición explícita de datos, subida de referencia, selector RGB/hex con previsualización del diálogo y contador calculado por guion. La selección de personaje al escribir debe permitir consultar su ficha y volver al mismo cursor.

### Perfil, historial y comentarios

Foto real de Google, nombre, cargo, rol y permisos obtenidos del backend. Invitado utiliza un estado diferente, sin fingir una sesión. Historial enlazado a cambio/bloque: autor, fecha, antes/después y comentarios/notas. En tablet se abre en el inspector; en teléfono, hoja/pantalla con regreso a la selección original.

La primera APK no necesita duplicar toda la administración de Windows. Sí debe respetar permisos de lector/comentarista/editor/administrador verificados por servidor.

## Arquitectura y archivos concretos

| Código confirmado | Tratamiento para Android |
|---|---|
| `app/Core/CheatGuys.Script.Core.csproj`, `ScriptModel.cs` | Reutilizar net10.0, esquema 5, ProjectCodec, DocumentId, Scene.Id y ScriptBlock.Id. No crear formato móvil paralelo. |
| `SceneEditing.cs`, `ScriptValidation.cs`, `TextSearch.cs` | Reutilizar reglas, búsqueda y operaciones; probar paridad de comandos, no solo visual. |
| `CharacterDossier.cs`, `CharacterHierarchy.cs` | Reutilizar fichas, fuentes, estadísticas y agrupación. |
| `SharedScript.cs`, `ProjectEquivalence.cs` | Reutilizar representación colaborativa semántica y comparación de contenido. |
| `MarkdownExport.cs`, `DocxImporter.cs`, `ImportReview.cs` | Reutilizar lógica portable, adaptar selección de archivos y revisión de importación. |
| `app/StudioAccount.cs`, `ApiProduction.cs` | Extraer DTO/HTTP a biblioteca compartida propuesta `app/Client`; sesiones y login serán interfaces por plataforma. |
| `app/NativeCollaboration.cs`, `CollaborationLab.cs` | Extraer transporte WebSocket y estado de operaciones, manteniendo presentación WPF aparte. No portar la sala de laboratorio como editor móvil. |
| `app/ScriptExport.cs` | Extraer generación DOCX/ZIP/XML portable; separar dependencias de WPF/MigraDoc. PDF requiere adaptador o generación del servidor expresamente diseñada. |
| `app/ApiSyncWindow.cs`, `MainWindow*`, ventanas/fichas WPF | Conservar en Windows. Reimplementar presentación y diálogos móviles. |
| `backend/src/index.ts`, `security.ts`, `profiles.ts`, `document-sync.ts`, `script-room.ts`, `script-model.ts` | Reutilizar identidad, permisos, perfil, documentos, historial y conflictos. Añadir identidad Android sin debilitar la validación del cliente Windows. |

Estructura propuesta, todavía no creada: `app/Mobile` (MAUI, vistas, view models, recursos, handlers Android), `app/Client` (HTTP, DTO, sincronización y transporte portable), `app/Core` existente. Interfaces de almacenamiento documental, caché, sesión, exportación y autenticación evitarán que las vistas conozcan rutas de Drive.

La entrada inicial será `Editor` nativo por bloque activo y representación de lectura para el resto. Esto requiere un ensayo de composición IME, selección, bloques largos y foco antes de consolidar. Si falla, corregir el handler o evaluar un control Android dedicado; no cambiar todo el editor a un WebView por conveniencia.

## Guardado, identidad y colaboración

- Guardado local atómico durante la edición y al perder foco/ir a segundo plano; no depender de cerrar la aplicación. Android puede terminar el proceso sin evento de cierre fiable.
- Mantener borrador, revisión base y operaciones pendientes. Serializar escrituras, validar antes de reemplazar, recuperar tras interrupción y limitar caché de imágenes.
- Estados distintos: «Guardado en este dispositivo», «Pendiente de enviar», «Confirmado por colaboración», «Guardado en Drive», «Sin conexión» y «Requiere resolver conflicto». Un ACK de WebSocket no implica que Drive ya recibió la pareja editable/Word.
- Drive oficial mediante API del backend existente; no utilizar Drive para escritorio, credenciales de almacenamiento en APK ni el proveedor legado `Core/DriveApi.cs` para el estudio.
- OAuth Android necesita registro apropiado para paquete/certificado y una integración de identidad Android vigente. El flujo loopback de Windows no se copia. Evaluar Credential Manager y su binding interoperable; comprobar audiencia, nonce y sesión en servidor con las reglas existentes.
- Sesiones en Android Keystore/SecureStorage. Clave de firma fuera de Git. La APK no contendrá secretos de servidor ni token de renovación del Drive del estudio.
- Misma coordinación semántica por bloques: edición de distintos bloques combinable y conflicto explícito para cambios incompatibles del mismo elemento. El protocolo actual no es un CRDT de caracteres ni aporta cursores remotos; no prometer esas funciones.
- Conservar texto y selección locales al recibir cambios. Deshacer debe ser del usuario y coherente con revisión; no revertir sin aviso operaciones ajenas. La implementación Windows actual merece este ajuste antes de compartir un motor de historial móvil.
- Al recuperar conexión comprobar vigencia/permisos y reconciliar. Una sesión expirada no elimina borradores. Definir y probar política de acceso offline y revocación antes de distribuir documentos del estudio.

## Implementación por entregas verificables

1. **Base visual y ensayo de escritura.** Crear MAUI Android, tokens/recursos y navegación adaptable. Escena real con todos los tipos existentes, selección, teclado, deshacer/rehacer local y guardado recuperable. Compilar APK privada de desarrollo; datos de muestra separados de producción.
2. **Biblioteca y compatibilidad local.** Abrir CGS por selector Android, mantener IDs, crear guion, personajes con fuente y color, escenas/fusión/numeración, buscar, exportar MD/CGS y DOCX portable. Importación Word con revisión de ambiguos y originales intactos; documentos comunes como visualización con compatibilidad explícita, sin prometer motor Word completo.
3. **Identidad y Drive oficial.** Registro Android y audiencia verificada; reutilizar API/catálogos de estudio, descargar/subir versiones, cola offline, perfil y restricciones por rol. Probar primero con proyecto técnico independiente.
4. **Colaboración dentro del editor.** Reutilizar operaciones del guion, presencia, historial, comentarios, reconexión y conflicto. Validar Windows/Android y dos móviles; no confundir prueba Windows ya pasada con prueba Android pendiente.
5. **Entrega privada.** Firma estable protegida, versión creciente, APK y SHA-256, instalación/actualización sobre los tres equipos, informe con capturas reales y límites. No Google Play ni publicación pública.

No instalar una APK con firma provisional como distribución estable: cambiar la firma después impediría una actualización normal. Se puede usar un paquete de desarrollo separado durante ensayos.

## Matriz de aceptación

| Área | Comprobación necesaria |
|---|---|
| Poco X7 y G75 | Vertical/horizontal; teclado habitual y dictado; gesto Atrás; recortes/barras; composición de tildes/ñ/emoji; cursor visible; selección y pegado largos. |
| Tab S6 Lite | Lista/detalle y guion/ficha, rotación, ventana dividida, fuente grande, teclado externo si está disponible. S Pen como interacción del sistema; no prometer manuscrito propio. |
| Contenido | Tipos de bloque completos, modalidades, acotaciones, HUD, transiciones, escena larga y fusión; round-trip compatible con Windows y sus exportaciones. |
| Recuperación | Proceso terminado, cambio de app, modo avión, batería restringida, red intermitente, reintento duplicado, sesión caducada. Ninguna pérdida ni falso «Guardado en Drive». |
| Colaboración | Cuentas distintas, bloques distintos y mismo bloque, reordenar/fusionar con edición pendiente, comentarios con autor y reconexión. |
| Integridad | Mismos IDs; hash y revisión comprobados; lectura posterior de CGS/Word por API; Word originales y 82 guiones existentes intactos. |
| Accesibilidad | TalkBack, etiquetas, foco, 48 dp, texto 200%, contraste y acciones alternativas a gestos. |
| Rendimiento | Medir arranque, memoria y escritura con un episodio largo real en los equipos; fijar presupuestos con mediciones, no prometer cifras de una maqueta. |

## Estado al redactar

Confirmado: núcleo net10.0 portable sin paquetes declarados; entorno Android previamente compilado; editor WPF y API existentes; protocolo colaborativo por elementos; dispositivos declarados por el usuario.

Propuesto: lenguaje visual, controles MAUI, organización Client/Mobile y minSdk. Pendiente: implementación de producto, versiones Android reales, ensayo IME, identidad Android, firma estable y pruebas en los tres dispositivos. El emulador sigue sin aceleración habilitada; no se cambiaron BIOS, seguridad de Windows ni se reinició el equipo para este diseño.

La propuesta navegable y sus capturas están en [android/README.md](android/README.md). La revisión del prototipo HTML comprobó edición, selector RGB, inserción de transición, deshacer, navegación e historial/comentario de demostración, sin errores JavaScript; se comprobaron anchos de ventana de 320, 414 y 736 px sin desbordamiento horizontal. Estos resultados no sustituyen las pruebas nativas, de accesibilidad, rendimiento ni de sincronización real.
