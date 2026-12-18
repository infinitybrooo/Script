# Revisión de interfaz · Administración web de Infinity Script

**Rama** `main` · **Commit** `5dcf0a1b0ece621b422b6da390dfb2fb8d5af069` · **Fecha** 18 de diciembre de 2026.

**Resultado** — 16 hallazgos, de los cuales 5 son P1, 8 son P2 y 3 son P3. La prioridad es corregir las decisiones de producción, evitar operaciones sobre registros equivocados y mejorar la recuperación ante errores antes de renovar la presentación.

Todas las rutas abreviadas de este informe parten de `backend/`, salvo indicación expresa. `admin.js` y `admin.css` corresponden a `assets/admin-ui/`. El HTML corresponde a `assets/admin.html`.

## 1. Inventario de interfaz

La administración es una aplicación web de una sola página. Tiene siete destinos principales, fichas generadas dinámicamente y confirmaciones nativas del navegador.

| Pantalla, ficha o diálogo | Constructor o definición | Qué hace |
|---|---|---|
| Acceso administrativo | `admin.html:18-27`, `admin.js:133-183` | Inicio de sesión con Google, recuperación del resultado y mensajes de acceso. |
| Estructura principal | `admin.html:29-56`, `admin.js:149-154` | Cuenta, navegación, ubicación actual, actualizar, registro, contenido y estado. |
| Navegación entre secciones | `admin.js:185-214` | Cambia de destino mediante el fragmento de la URL y carga sus recursos. |
| Registro y búsqueda | `admin.js:248-282` | Lista filtrable de usuarios, proyectos, permisos, invitaciones y actividad. |
| Inicio | `admin.js:356-393` | Indicadores de usuarios activos, proyectos, permisos e invitaciones pendientes. |
| Estado y autorización de Drive | `admin.js:373-392` | Muestra conexión, cuenta oficial, fundadores, aplicación de acceso y autorización de lectura histórica. |
| Usuario | `admin.js:395-421` | Nombre visible, estado, verificación, rol general y activación de cuenta. |
| Proyecto | `admin.js:423-455` | Nombre, identificador, almacenamiento, carpetas vinculadas y configuración pendiente. |
| Nuevo proyecto | `admin.js:461-463` | Genera el identificador e inicia la configuración de carpetas. |
| Configuración de almacenamiento | `admin.js:465-495` | Permite crear una carpeta principal o vincular una existente por ID. |
| Revisión de carpetas | `admin.js:501-536` | Presenta carpetas reutilizadas y nuevas, confirma la operación e informa del progreso. |
| Producción | `admin.js:538-602` | Política de capítulos nuevos, filtro por etapa y selección de capítulo. |
| Etapa y editores | `admin.js:604-629` | Incorporación al flujo, cambio de etapa, selección múltiple de editores y motivo. |
| Solicitudes de producción | `admin.js:630-647` | Aprobación, rechazo, motivo y detección de solicitudes desactualizadas. |
| Asignación y edición de permisos | `admin.js:649-692` | Selecciona cuenta y proyecto, calcula el acceso efectivo y permite retirar el permiso. |
| Nueva invitación | `admin.js:694-709` | Autoriza un correo durante 30 días y define el rol general. |
| Detalle de invitación | `admin.js:711-721` | Estado, rol, fechas y revocación de invitaciones pendientes. |
| Actividad | `admin.js:723-731` | Presenta acción administrativa, fecha, responsable y referencia afectada. |
| Confirmaciones nativas | `admin.js:416,638,684,701,717` | Cambios de acceso, aprobación, retirada de permisos, invitación administrativa y revocación. |
| Cierre de sesión | `admin.js:762-775` | Solicita la invalidación de la sesión y devuelve el foco al acceso. |

### 1.1. Cobertura de endpoints administrativos

Convenciones de rutas:

- `A` = `/v1/admin`
- `P` = `/v1/projects/{projectId}`
- `D` = `/v1/projects/{projectId}/documents/{documentId}`
- `W` = `D/workflow`

**Sí** significa que existe una interacción o representación efectiva en esta página. **No** significa que la capacidad existe en el servidor y no encontré un consumidor en `admin.js`. La ausencia de una interfaz no constituye por sí misma un defecto.

| Endpoint existente | Interfaz | Evidencia del servidor y consumidor |
|---|---|---|
| `POST /v1/mobile/start`, `/poll`, `/ack` | Sí | `src/mobile-auth.ts:11-20,62` · `admin.js:162-182` |
| `POST /v1/logout` | Sí | `src/index.ts:97-98` · `admin.js:766` |
| `GET A/users` | Sí | `src/index.ts:112` · `admin.js:220-226,395` |
| `PATCH A/user-profile` | Sí | `src/administration.ts:74-102` · `admin.js:398-406` |
| `PATCH A/user` | Sí | `src/index.ts:115-120` · `admin.js:412-419` |
| `GET A/readiness` | Sí | `src/index.ts:114` · `admin.js:357,378-379` |
| `GET A/events` | Parcial | `src/index.ts:113` · `admin.js:723-731`. Últimos 100 eventos. |
| `GET A/projects` | Sí | `src/project-storage.ts:74-76` · `admin.js:222-224,423` |
| `POST A/projects` | No | `src/administration.ts:67-73`. La página utiliza el flujo de almacenamiento. |
| `PATCH A/project` | Sí | `src/administration.ts:74-102` · `admin.js:428-430` |
| `POST A/projects/ensure-cheatguys` | No | `src/project-storage.ts:79` |
| `GET A/permissions` | Sí | `src/administration.ts:103` · `admin.js:224,649` |
| `PATCH A/permission` | Sí | `src/administration.ts:104-113` · `admin.js:680-690` |
| `GET A/invitations` | Sí | `src/administration.ts:48` · `admin.js:225,711` |
| `POST A/invitations` | Sí | `src/administration.ts:49-58` · `admin.js:694-707` |
| `PATCH A/invitation` | Sí | `src/administration.ts:59-65` · `admin.js:716-719` |
| `GET A/drive/status` | Sí | `src/drive.ts:103-110` · `admin.js:220,373-380` |
| `POST A/drive/authorize` | Sí | `src/drive.ts:111-116` · `admin.js:381-391` |
| `GET A/drive/files` | No | `src/drive.ts:123` |
| `POST A/project-storage/preview` | Sí | `src/project-storage.ts:94` · `admin.js:449,487` |
| `POST A/project-storage/resume` | Sí | `src/project-storage.ts:113` · `admin.js:440` |
| `POST A/project-storage/commit` | Sí | `src/project-storage.ts:120` · `admin.js:510-525` |
| `GET/POST A/projects/{id}/workflow-rollout` | Sí | `src/workflow.ts:6-11` · `admin.js:541-554` |
| `GET /v1/production` | Sí | `src/production-board.ts:4-17,23` · `admin.js:223,556` |
| `GET /v1/production/requests` | Parcial | `src/production-board.ts:18-21` · `admin.js:557-562`. Se aprovecha para contar pendientes. |
| `GET P/workflow-editors` | Sí | `src/production-board.ts:7-11` · `admin.js:590,609` |
| `GET W` y `GET W/requests` | Sí | `src/workflow.ts:27-29` · `admin.js:586-594` |
| `GET W/events` | No | `src/workflow.ts:30` |
| `POST W/enroll`, `W/transition` | Sí | `src/workflow.ts:32-34` · `admin.js:627-629` |
| `POST W/approve`, `W/reject` | Sí | `src/workflow.ts:32-34` · `admin.js:637-645` |
| `POST W/request`, `W/cancel` | No | `src/workflow.ts:32-34`. Operaciones de solicitud del colaborador. |
| `POST W/reviews` | No | `src/workflow.ts:17-21` |
| `GET D/delivery` | No | `src/production-delivery.ts:12,25-26` |
| `GET D/delivery/word`, `/pdf`, `/markdown` | No | `src/production-delivery.ts:12,28` |
| `GET D/delivery/review` | No | `src/production-delivery.ts:14-16` |
| `POST D/delivery/publish` | No | `src/production-delivery.ts:21-23` |
| `GET/PUT P/cover` y `P/characters/{id}/image` | No | `src/project-covers.ts:4-8` |
| `GET/PUT P/catalog/characters` | No | `src/project-characters.ts:10,148-167` |
| `POST P/catalog/characters/recovery` | No | `src/project-characters.ts:148-152` |
| `POST P/episode-numbering/preview_episode_renumber` | No | `src/index.ts:81-86` · `src/episode-numbering.ts:13,41` |
| `POST P/episode-numbering/apply_episode_renumber` | No | `src/episode-numbering.ts:13,42` |
| `POST P/episode-numbering/episode_renumber_status` | No | `src/episode-numbering.ts:13,43` |
| `POST P/episode-numbering/restore_episode_renumber` | No | `src/episode-numbering.ts:13,44` |
| `POST P/episode-numbering/validate_season_numbering` | No | `src/episode-numbering.ts:13,45` |
| `POST P/episode-numbering/resume_episode_renumber` y `cancel_episode_renumber` | No | `src/episode-numbering.ts:13,46-47` |
| `POST A/windows/releases` | No | `src/windows-releases.ts:19-26` |
| `POST A/windows/releases/{id}/revoke` | No | `src/windows-releases.ts:36` |
| `GET A/android/releases` | No | `src/android-releases.ts:59-61` |
| `POST A/android/releases` | No | `src/android-releases.ts:62` |
| `POST A/android/releases/{id}/revoke` | No | `src/android-releases.ts:71-72` |
| `GET /v1/projects`, `P/access`, `P/members` | No | `src/administration.ts:34-45`. La página utiliza los recursos administrativos. |
| `POST P/season/usage`, `P/season/search` | No | `src/index.ts:75-78` |
| `GET P/assignments` | No | `src/index.ts:79-80` |

**Conclusión de alcance.** El panel cubre la gestión de cuentas, acceso, almacenamiento y parte de la coordinación de producción. Todavía carece de superficies para entregas, historial del flujo, catálogo de personajes, carátulas, renumeración y gestión de versiones.

No recomiendo trasladar automáticamente todas estas capacidades a la web. Especialmente las que modifican contenido o publicaciones.

## 2. Cómo se construye hoy la interfaz

- `/admin` se sirve mediante recursos estáticos con `run_worker_first: false` en `wrangler.jsonc:5`.
- `src/public-pages.ts:59-62` genera las páginas informativas públicas y aplica una CSP independiente.
- `admin.html:8-10` carga el logo, un CSS y un módulo JavaScript locales.
- `admin.css:2-4` reproduce Instrument Sans, la paleta oscura y los colores principales de `app/Core/StudioVisualTokens.cs:6-20`.
- La navegación utiliza botones, `location.hash`, `hashchange` y `aria-current` en `admin.js:185-214,746-749,776`.
- El estado de selección, carga, creación y guardado reside en variables globales del módulo, `admin.js:76-84`.
- `refresh()` reúne recursos por sección y `render()` reconstruye el contenido, `admin.js:216-245,733-744`.
- `element`, `button`, `paper`, `group`, `rows`, `field`, `input`, `select` y `form` constituyen la biblioteca de componentes, `admin.js:86-98,284-354`.
- La estructura habitual es navegación → registro filtrable → ficha de detalle.
- En escritorio se emplean tres columnas. A 790 px se apilan y a 480 px se reorganizan navegación y fichas, `admin.css:44-52,85-105`.
- Las operaciones usan `fetch`, autenticación Bearer, respuestas JSON y mensajes traducidos centralizados, `admin.js:25-70,110-131`.
- No hay un framework de vista, un sistema de tablas ni un componente propio de diálogo.

## 3. Hallazgos priorizados

**Prioridades** — P1 bloquea o confunde una tarea. P2 introduce fricción clara. P3 corresponde a pulido o mantenibilidad.

**Tamaños** — S afecta a un archivo como máximo. M afecta a entre dos y cuatro. L afecta a cinco o más. La estimación corresponde al cambio de interfaz, sin contar nuevas pruebas.

**Evidencia** — HECHO identifica un comportamiento demostrado por la lectura. INFERENCIA identifica un efecto que requiere comprobarse ejecutando la interfaz.

| ID | Prioridad | Evidencia | Archivo y línea | Efecto para quien usa la aplicación | Mejora propuesta | Tamaño | Riesgo |
|---|---|---|---|---|---|---|---|
| **P-01** | P1 | HECHO | `admin.js:609-620,637-638` · `src/workflow-store.ts:77-89` | Aprobar una solicitud envía también los editores seleccionados en el formulario de etapa. La confirmación solo menciona la etapa. Una selección todavía sin guardar puede terminar aplicada al aprobar. | Separar el estado de ambos formularios. Presentar antes de aprobar la etapa, los editores efectivos y cualquier diferencia respecto al estado vigente. | S | Alto |
| **P-02** | P1 | HECHO | `admin.js:556-562,573-600,620-622` | Después de una decisión se vuelve a consultar la ficha. El selector sigue mostrando las etapas y el número de solicitudes obtenidos al cargar el proyecto. | Actualizar también la proyección del tablero y los contadores, conservando capítulo, proyecto, filtros y foco por ID. | S | Alto |
| **P-03** | P1 | HECHO | `admin.js:261-278,733-743,751` | Al buscar solo cambia el registro lateral. La ficha anterior continúa editable aunque haya desaparecido del resultado, incluso cuando se muestra «Sin resultados». | Detectar cuándo la selección deja de coincidir. Mostrar el estado correspondiente y evitar acciones ambiguas sobre la ficha excluida. Conservar cualquier edición pendiente. | S | Medio |
| **P-04** | P1 | HECHO | `admin.js:216-245,267,358,738` | Un fallo en cualquiera de las seis consultas de Inicio descarta toda la respuesta. En otras secciones un fallo puede presentar «Sin registros» junto a un error. Se confunden ausencia de datos y fallo de consulta. | Distinguir carga, vacío confirmado, error, permiso denegado y desconexión. Permitir recuperación por bloque y evitar presentar como vacío un recurso fallido. | M | Medio |
| **P-05** | P1 | HECHO | `admin.js:694-707` · `src/administration.ts:48-56` | Autorizar un correo que ya tiene invitación puede reemplazar su rol y reiniciar su vigencia. El formulario solo pide confirmación especial para administrador. | Identificar coincidencias conocidas, mostrar rol anterior y nuevo, advertir sobre la renovación y pedir confirmación explícita para sustituir una invitación. | S | Alto |
| **P-06** | P2 | HECHO | `admin.js:133-147,195-213,292,330-350,750-755` | Seleccionar otra ficha, actualizar o cambiar de sección reconstruye los formularios y descarta lo escrito. Tampoco hay aviso de cambios pendientes. | Detectar modificaciones locales y pedir confirmación al abandonar una edición. Separar el refresco de datos de la sustitución del formulario activo. | M | Medio |
| **P-07** | P2 | HECHO | `admin.js:125-147,239-245,554,595-597,790-795` | Una sesión caducada limpia la interfaz correctamente, pero la caducidad detectada al arrancar no explica el motivo. Algunas consultas de Producción intentan presentar el error en contenido ya desconectado. | Centralizar el retorno al acceso con mensaje persistente y foco en Google. Distinguir expiración, revocación y rol insuficiente. | S | Medio |
| **P-08** | P2 | HECHO | `admin.js:216-234,538-554,582-594,750` · `src/production-board.ts:6-17` | Actualizar repetidamente inicia nuevas consultas. Cada capítulo vuelve a solicitar los editores del mismo proyecto. Los contadores de carga descartan respuestas obsoletas, pero el trabajo ya se inició. | Compartir consultas de lectura en curso, cancelar lecturas superadas e invalidar los editores al cambiar de proyecto o acceso. Mantener intactas las escrituras. | S | Medio |
| **P-09** | P2 | INFERENCIA | `admin.js:248-281,733-737,751` · `admin.css:55-60,93` | Cada pulsación reconstruye todas las filas coincidentes y sus manejadores. Con registros grandes puede producir pausas, desplazamientos inesperados y búsqueda lenta. | Medir con 100 y 1.000 filas sintéticas. Reutilizar elementos por clave, preparar el índice de búsqueda y limitar el número de filas montadas si la medición lo justifica. | M | Medio |
| **P-10** | P2 | INFERENCIA | `admin.css:44-52,55-62,83,85-101` · `admin.html:43-55` | En escritorio, una lista larga puede extender toda la página y alejar la ficha y los mensajes de resultado. En móvil se combinan una lista de 170 px con el desplazamiento del documento. | Separar desplazamiento de registro y detalle en PC. En móvil, ofrecer una transición explícita lista → ficha → volver, preservando posición y consulta. Mantener visible el resultado de la operación. | M | Medio |
| **P-11** | P2 | HECHO | `admin.css:4,13,19,57,62` | Los límites de los campos y el registro seleccionado tienen poca separación visual respecto a las superficies adyacentes. El foco explícito tampoco incluye `textarea`. | Incorporar un color específico para bordes funcionales, reforzar selección con un indicador adicional e incluir todas las entradas en `:focus-visible`. | S | Bajo |
| **P-12** | P2 | INFERENCIA | `admin.css:10,19,22,46,59,71,83,88,98-104` | La navegación baja a 11 px, varios textos usan 12 px y los botones generales parten de 36 px. Con texto ampliado y ventanas estrechas pueden aparecer objetivos difíciles de pulsar o etiquetas que se interfieran. | Utilizar tamaños relativos, controles táctiles de al menos 44 px como objetivo de diseño y distribución adaptable al contenido. Verificar etiquetas largas y zoom del 200 %. | S | Bajo |
| **P-13** | P2 | HECHO | `admin.js:416,669-685,701,716-719` · `src/administration.ts:104-113` | La confirmación para retirar un permiso no identifica la cuenta ni el proyecto. Una reducción de rol se aplica sin confirmación. La recuperación exige volver a asignar el permiso. | Mostrar cuenta, proyecto, rol anterior, rol nuevo y acceso efectivo. Diferenciar guardar de retirar y explicar cómo recuperar el acceso. | S | Medio |
| **P-14** | P3 | HECHO | `admin.js:13-24,256,723-731` · `src/index.ts:113` · `src/administration.ts:112` | Actividad solo recibe 100 eventos. Las acciones no traducidas aparecen como códigos y una referencia compuesta de proyecto y usuario puede mostrarse directamente. | Traducir acciones conocidas, resolver referencias compuestas y mostrar «Últimos 100 eventos» con búsqueda por responsable y proyecto. | S | Bajo |
| **P-15** | P3 | HECHO | `admin.css:2-4,10,15,25,57,62-69` · `app/Core/StudioVisualTokens.cs:6-20` · `design-qa.md:7` | La paleta base coincide, pero hay colores adicionales escritos directamente, radios de panel de 12 frente a 10 y títulos de peso 600 frente al objetivo 700. Los espacios están dispersos en el CSS. | Crear variables semánticas para tamaños, radios, espacios y estados. Documentar las excepciones web y utilizar el peso tipográfico real correspondiente. | M | Bajo |
| **P-16** | P3 | HECHO | `admin.js:2-84,216-245,330-354,538-647,733-808` | Un módulo de 808 líneas concentra navegación, autenticación, red, formularios, almacenamiento, producción y renderizado. Añadir otra sección aumenta el riesgo de interferir con las demás. | Extraer progresivamente componentes comunes, cliente HTTP, estado de navegación y vistas por dominio, manteniendo la API y los selectores existentes. | L | Medio |

### 3.1. Contrastes calculados

Cálculos efectuados sobre los colores sólidos declarados directamente en el CSS. Utilicé luminancia relativa sRGB y la relación `(Lmayor + 0,05) / (Lmenor + 0,05)`.

Como criterio de revisión, tomo 4,5:1 para texto normal y 3:1 para indicadores gráficos necesarios para identificar un control o estado.

| Elemento | Primer color | Fondo o superficie adyacente | Contraste | Evaluación |
|---|---|---|---:|---|
| Texto principal sobre panel | `#EEEAF2` | `#1B1D23` | **14,19:1** | Excelente |
| Texto secundario sobre panel | `#B9B5C3` | `#1B1D23` | **8,39:1** | Excelente |
| Texto de botón principal | `#211333` | `#C9ACFA` | **8,93:1** | Excelente |
| Borde de entrada frente al interior | `#3C3B45` | `#111317` | **1,69:1** | Débil |
| Borde de entrada frente al panel | `#3C3B45` | `#1B1D23` | **1,53:1** | Débil |
| Fondo de entrada frente al panel | `#111317` | `#1B1D23` | **1,10:1** | Muy débil |
| Fondo seleccionado frente al registro | `#30283E` | `#1B1D23` | **1,20:1** | Débil |
| Borde seleccionado frente a su interior | `#514363` | `#30283E` | **1,56:1** | Débil |

Evidencia en `admin.css:4,14,19,52,57,62`.

**Recomendación visual.** Conservar los colores de texto y el lila actual. El mayor beneficio está en distinguir campos editables, selección y límites de controles. Los separadores puramente decorativos pueden conservar un contraste discreto.

Estos cálculos no equivalen a una certificación completa de accesibilidad.

### 3.2. Confirmación y reversibilidad

| Operación | Protección actual | Recuperación actual | Recomendación |
|---|---|---|---|
| Cambiar acceso general | Advierte del cierre de sesiones y pide confirmación. `admin.js:409-418` | Otro administrador puede modificarlo de nuevo. El servidor protege la actualización. `src/index.ts:115-120` | Mostrar valores anteriores y posteriores. Conservar la protección del servidor. |
| Retirar permiso de proyecto | Confirmación genérica. `admin.js:684-685` | Reasignación manual mediante el mismo endpoint. `src/administration.ts:110-113` | Resolver P-13. Evitar un supuesto «Deshacer» que ignore cambios posteriores. |
| Autorizar invitación | Confirma específicamente el rol administrador. `admin.js:701` | Revocación mientras siga pendiente. El alta puede sustituir una invitación previa. `src/administration.ts:55,59-65` | Resolver P-05. |
| Revocar invitación | Confirmación por correo. `admin.js:716-719` | Nueva autorización si procede. Una invitación aceptada se gestiona desde Usuarios. `src/administration.ts:63-64` | Explicar el resultado y ofrecer acceso directo a la ficha correspondiente. |
| Aprobar una etapa | Confirma la etapa solicitada. `admin.js:637-638` | Una transición posterior genera otra versión. Las demás solicitudes pendientes pueden quedar superadas. `src/workflow-store.ts:83-89` | Previsualizar editores, consecuencias y solicitudes afectadas. |
| Preparar carpetas | Revisión previa, confirmación, progreso y reanudación. `admin.js:501-535` | Reanudación de la configuración. `admin.js:437-442` | Conservar este patrón como referencia para operaciones complejas. |
| Revocar publicación Windows o Android | Sin interfaz web. `src/windows-releases.ts:36`, `src/android-releases.ts:71-72` | Las rutas revisadas registran `revoked_at`. No encontré una operación administrativa inversa equivalente. | **Requiere decisión de Ramón** antes de incorporar revocación o publicación a este panel. |
| Renumerar capítulos | Sin interfaz web. `src/episode-numbering.ts:41-47` | Admite revisión previa, estado, reanudación, cancelación condicionada y preparación de reversión si las revisiones siguen siendo compatibles. | **Requiere decisión de Ramón**. Conservar el protocolo completo de revisión y confirmación. |

También **requiere decisión de Ramón** cualquier cambio que modifique las reglas de permisos efectivos, la persistencia de sesiones, los mecanismos de guardado o sincronización, o las condiciones del servidor para revertir operaciones.

Las mejoras P-01, P-05 y P-13 pueden plantearse inicialmente como cambios de presentación y confirmación que conserven esas reglas.

## 4. Qué funciona bien y no debe tocarse

### Identidad visual

- La paleta base de Foco nocturno está trasladada fielmente a la página. `admin.css:4`, `app/Core/StudioVisualTokens.cs:6-16`.
- Instrument Sans se sirve localmente y existe una fuente alternativa del sistema. `admin.css:2-4`.
- El logo oficial aparece en la pestaña, en la cabecera y en el acceso. `admin.html:8,14,20`.
- La interfaz emplea una jerarquía reconocible de navegación, registro, ficha y acciones. `admin.html:29-56`.

### Construcción segura del DOM y protección de la página

- `element()` utiliza `document.createElement` y `textContent`. Los nombres, motivos, referencias y textos recibidos se incorporan mediante nodos de texto. `admin.js:86-90,273-279,303-310,634-635`.
- Los botones usan `addEventListener` y los desplegables usan `Option`. `admin.js:93-98,323-327`.
- No encontré construcción de HTML dinámico mediante `innerHTML` en el módulo revisado.
- La CSP estática de `/admin` restringe scripts, estilos, imágenes, fuentes y conexiones al mismo origen. También bloquea incrustación, bases externas y envío convencional de formularios. `assets/_headers:1-7`.
- La página administrativa declara `no-store`, `no-referrer`, `nosniff` y restricciones de cámara, micrófono y ubicación. `assets/_headers:2-7`.
- Tanto el acceso como la autorización de Drive comprueban el origen de Google antes de navegar. `admin.js:163-166,387-390`.
- Las comprobaciones administrativas permanecen en el servidor. `src/index.ts:110-111`, `src/administration.ts:46-48`, `src/drive.ts:103-105`, `src/workflow.ts:6-8`.

La política de `src/public-pages.ts:62` pertenece a las páginas informativas. Su `script-src 'none'` y su autorización de estilos integrados deben seguir evaluándose independientemente de la administración.

### Integridad de las operaciones

- El cambio de nombre de usuarios y proyectos transporta `previousName`. `admin.js:400,429`.
- Las decisiones de producción incluyen versión, revisión, hash e identificador de petición reutilizable. `admin.js:613-620`.
- Las solicitudes desactualizadas se distinguen antes de aprobar. `admin.js:636-640`.
- El servidor mantiene el control de capacidad de edición por etapa y rol. `src/workflow-policy.ts:8-14`.
- La configuración de carpetas presenta un plan antes de ejecutar cambios y conserva el identificador del proyecto. `admin.js:461-463,501-525`.
- La pantalla de permisos explica el acceso efectivo teniendo en cuenta el rol general. `admin.js:669-679`.

### Accesibilidad ya presente

- Idioma `es-MX` y configuración de viewport. `admin.html:2-5`.
- Navegación identificada, etiqueta accesible para la búsqueda y región de estado anunciable. `admin.html:30,47-48,55`.
- Identificación de sección y registro seleccionados mediante `aria-current`. `admin.js:209-212,278`.
- Etiquetas que contienen el campo al que pertenecen. `admin.js:313-317`.
- Recuperación explícita del foco al seleccionar registros, crear elementos, revisar carpetas y cerrar sesión. `admin.js:274-275,531-534,755,769`.

## 5. Agrupación propuesta en lotes independientes

Recomiendo separar la renovación visual de la corrección funcional. Cada lote debería poder revisarse y revertirse por separado.

| Lote | Alcance | Hallazgos | Archivos principales | Resultado esperado |
|---|---|---|---|---|
| **A. Decisiones administrativas** | Confirmación, cambios efectivos, invitaciones y actualización del tablero. | P-01, P-02, P-05, P-13 | `assets/admin-ui/admin.js` | Las decisiones indican exactamente qué se aplicará y la ficha coincide con el tablero. |
| **B. Navegación, sesión y datos** | Selección filtrada, errores parciales, cambios pendientes, caducidad y consultas duplicadas. | P-03, P-04, P-06, P-07, P-08 | `assets/admin-ui/admin.js`, `assets/admin.html`, `assets/admin-ui/admin.css` | La navegación conserva contexto, comunica los errores y evita acciones sobre fichas ambiguas. |
| **C. Foco nocturno y accesibilidad** | Tokens web, contraste, foco, tipografía, controles táctiles y adaptación a móvil. | P-10, P-11, P-12, P-15 | `assets/admin-ui/admin.css`, `assets/admin.html`, `assets/admin-ui/admin.js` | Una interfaz consistente y utilizable con teclado, tacto, pantalla estrecha y ampliación. |
| **D. Registros y actividad** | Rendimiento de búsqueda, renderizado incremental y comprensión de la auditoría. | P-09, P-14 | `assets/admin-ui/admin.js`, `assets/admin-ui/admin.css` | Registros largos manejables y actividad legible. |
| **E. Mantenibilidad** | Separación gradual de vistas, componentes y cliente de red. | P-16 | `assets/admin-ui/admin.js`, nuevos módulos bajo `assets/admin-ui/`, `assets/admin.html` si cambia el punto de entrada | Incorporación de futuras pantallas sin ampliar indefinidamente el módulo principal. |

### Coincidencias entre lotes

| Archivo | A | B | C | D | E |
|---|:---:|:---:|:---:|:---:|:---:|
| `assets/admin-ui/admin.js` | ● | ● | ● | ● | ● |
| `assets/admin-ui/admin.css` | | ● | ● | ● | |
| `assets/admin.html` | | ● | ● | | ● |
| Nuevos módulos de interfaz | | | | | ● |
| API y almacenamiento | | | | | |

**Orden sugerido** — A → B → C → D → E.

A y B tienen mayor valor funcional. C puede diseñarse en paralelo si se fijan previamente los nombres de controles y estados. Recomiendo completar E después de estabilizar los comportamientos o realizar extracciones pequeñas dentro de cada lote.

### Capacidades futuras que merecen evaluación independiente

| Capacidad | Valor potencial | Condición |
|---|---|---|
| Historial de etapas por capítulo | Entender quién tomó una decisión y cuándo. | Empezar con `GET W/events`, conservando permisos existentes. |
| Bandeja consolidada de solicitudes | Localizar pendientes sin abrir cada proyecto y capítulo. | Aprovechar el tablero actual y declarar su límite de resultados. |
| Consulta de entregas | Distinguir capítulo final, entrega pendiente y entrega vigente. | Empezar por lectura de recibos e historial. |
| Consulta de versiones | Conocer versión, canal y estado de revocación. | Android dispone de listado administrativo. Windows no presenta uno equivalente en el código revisado. |
| Administración de publicaciones | Publicar o revocar paquetes desde la web. | **Requiere decisión de Ramón.** |
| Renumeración y recuperación editorial | Facilitar operaciones complejas por temporada. | **Requiere decisión de Ramón.** |
| Edición de carátulas, imágenes y recuperación de personajes | Gestionar recursos de producción desde la web. | **Requiere decisión de Ramón.** Preservar originales, IDs y alcance editorial. |

## 6. Pruebas existentes y comprobación por lote

### 6.1. Cobertura actual

Los comandos declarados en `backend/package.json:6-13` incluyen:

```powershell
npm --prefix backend run check
npm --prefix backend test
npm --prefix backend run test:integration
npm --prefix backend run test:rollback
```

Son los verificadores disponibles para una futura implementación autorizada. No los ejecuté durante esta revisión de solo lectura.

| Prueba o mecanismo existente | Qué cubre realmente | Qué queda fuera |
|---|---|---|
| `tests/public-pages.test.ts:5-18` | Páginas informativas, rutas públicas, CSP de esas páginas y separación de rutas protegidas. | HTML administrativo, CSS, CSP efectiva de `/admin`, interacciones y adaptación visual. |
| `tests/mobile-auth.test.ts:55-67` | Retorno web de administrador y entrega de sesión vinculada a la prueba de autenticación. | Foco, mensajes, recuperación visual y navegación tras expirar. |
| `tests/api.test.ts:93-141` | Sesión administrativa, invitaciones, revocaciones, acceso efectivo, último administrador, auditoría y conflictos de nombres. | Contenido y precisión de los formularios y confirmaciones web. |
| `tests/project-storage.test.ts:63-113,139` | Duplicados, planes caducados, reanudación, IDs, carpetas existentes y autorización. | Comprensión visual del plan, foco y progreso presentado al usuario. |
| `tests/run-workerd-workflow.mjs:22-60,103-132` | Etapas, autorizaciones, solicitudes obsoletas, aprobaciones idempotentes, incorporación y revocación. | Coherencia del selector web y separación entre formularios. |
| `tests/windows-releases.test.ts:7-14` | Acceso, firma, publicación, retiro y validación del paquete Windows. | Interfaz administrativa de versiones. |
| `tests/android-releases.test.ts:4-13` | Acceso, publicación, integridad, revocación y almacenamiento. | Interfaz administrativa de versiones. |
| `tests/preview-client.test.mjs:4-20` | Renovación concurrente, reintentos ante 429 y reanudación de previsualizaciones. | Comportamiento del cliente HTTP de `admin.js`. |
| `tests/run-workerd-preview.mjs:38-59` | Previsualización de modificaciones de guion, caducidad y control de peticiones. | Previsualización visual de la administración. |
| `tests/run-local-integrations.mjs:46-56` | Orquestación local de Drive, MCP, preview, numeración, catálogo, workflow y entrega. | Navegación real por el DOM del panel. |
| `qa/local-admin.mjs:48-69`, `qa/local-worker.ts:12` | Administrador de mantenimiento local y comprobación de acceso en loopback. | Pruebas visuales automatizadas. |
| `qa/worker.ts:105-122,151-158`, `tests/qa-boundary.test.ts:81-93` | Operaciones delegadas de ensayo, restricciones de Drive y separación de autorizaciones. | Una cuenta administrativa interactiva completa para probar todas las pantallas en CI. |

**Principal carencia de cobertura:** en las pruebas y mecanismos revisados no encontré un verificador de navegador que cargue `admin.html`, ejecute `admin.js`, inspeccione el DOM resultante y compare capturas de las siete secciones.

Las pruebas denominadas `preview` pertenecen a las operaciones editoriales del servidor. No constituyen pruebas visuales de la página.

### 6.2. Criterios de aceptación por lote

| Lote | Verificadores existentes que deben conservarse | Pruebas adicionales necesarias |
|---|---|---|
| **A** | `api.test.ts`, `run-workerd-workflow.mjs`, `project-storage.test.ts`. | Seleccionar editores sin guardar y aprobar una solicitud. Comprobar exactamente el cuerpo enviado. Verificar etapa y contador posteriores. Probar reducción de rol, sustitución de invitación y cancelación de cada confirmación. |
| **B** | `mobile-auth.test.ts`, `api.test.ts`, `qa-boundary.test.ts`. | Simular 401, 403, 409, 429, desconexión, respuesta tardía y errores parciales. Buscar hasta excluir la ficha activa. Cambiar de sección con un formulario modificado. Contabilizar solicitudes repetidas. |
| **C** | `public-pages.test.ts` como regresión de las páginas informativas. | Ensayo en navegador con recursos estáticos reales. Verificar CSP, cabeceras, carga de fuentes, teclado, lector de pantalla, zoom, contraste y tamaños táctiles. Capturas de referencia. |
| **D** | `api.test.ts`, `run-workerd-workflow.mjs`. | Generar registros sintéticos de 0, 1, 100 y 1.000 filas. Medir tiempo de filtrado, nodos reconstruidos, desplazamiento y estabilidad del foco. Verificar actividad con nombres largos y referencias compuestas. |
| **E** | `check`, `test` y `test:integration`. | Comparar los recorridos y solicitudes HTTP antes y después de extraer módulos. Validar todos los imports bajo la CSP actual y comprobar que ninguna vista ha perdido controles. |

### 6.3. Matriz visual mínima propuesta

| Superficie | Casos |
|---|---|
| Escritorio | 1920×1080, 1440×900, 1280×720 y 1024×768. |
| Límites adaptables | 791/790 px, 481/480 px y 351/350 px. |
| Teléfono | 390×844, 360×800 y 320×568. |
| Texto y ampliación | 100 %, 125 %, 150 % y 200 %. |
| Navegación | Tab, Mayús+Tab, Enter, Espacio, Escape, Atrás y Adelante. |
| Lectores de pantalla | Narrador con Edge y TalkBack con Chrome Android. |
| Datos | Vacíos, una fila, listas largas, nombres extensos, correos largos, caracteres acentuados y nombres repetidos. |
| Conectividad | Carga lenta, pérdida de conexión durante la consulta, recuperación y caducidad durante una operación. |
| Seguridad de presentación | Texto sintético con caracteres HTML, errores del servidor, CSP y ausencia de ejecución de contenido procedente de datos. |
| Producción | Sin capítulos, capítulo sin incorporar, cada etapa, solicitud vigente, solicitud desactualizada y varias solicitudes pendientes. |

La comparación debe incluir estado inicial, búsqueda, formulario modificado, confirmación, resultado satisfactorio y error. Una captura del Inicio por sí sola dejaría fuera la mayor parte del comportamiento relevante.

## 7. Lo que no pude comprobar

- **Ejecución real.** No inicié el Worker, el navegador ni los verificadores. Tampoco generé capturas, archivos o fixtures.
- **Producción.** No consulté dominios, endpoints, cuentas ni datos reales. Las cabeceras descritas corresponden a la configuración local del repositorio.
- **Accesibilidad efectiva.** No pude verificar anuncios reales de Narrador o TalkBack, orden final de foco, navegación con teclado virtual ni comportamiento de los desplegables múltiples.
- **Rendimiento.** Identifiqué reconstrucciones completas y peticiones repetibles por lectura del código. No dispongo de mediciones de latencia, memoria, fotogramas ni tiempos de renderizado.
- **Visualización adaptable.** Los posibles problemas de desplazamiento, textos largos y objetivos táctiles permanecen como inferencias hasta ensayarlos en navegador.
- **Reversibilidad en servicio.** Revisé las rutas y sus condiciones declaradas. No ejecuté revocaciones, cambios administrativos, renumeraciones ni restauraciones.
- **Índice estructural.** El índice `D-InfinityScript` correspondía al repositorio correcto. Registraba cobertura parcial en `src/workflow.ts:19` y `src/production-delivery.ts:13`, líneas que comprobé directamente. También leí `_headers` y la configuración de recursos estáticos directamente. La lectura del archivo de la skill `codebase-memory` fue denegada por el entorno, aunque las herramientas del índice estuvieron disponibles.
- **Alcance documental.** Consulté el contexto de diseño y sus restricciones. Los informes históricos de validación nativa no demuestran el comportamiento actual del panel web.

El análisis queda limitado a la administración web y sus contratos de servidor. No se modificaron archivos, permisos, identificadores, guiones ni publicaciones.

