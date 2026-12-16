# Infinity Script

Editor de guiones de **Infinity Brothers Studios** para Windows y Android. Organiza producciones, temporadas, personajes y escenas; permite revisar cambios en equipo y guardar el editable y su Word en el Drive oficial del estudio.

## Descargar

El código de `main` corresponde a **Windows 1.10.0** y **Android 0.8.0 (37)**. Los instaladores guardados en el repositorio sirven para la primera instalación; después, el actualizador de la aplicación entrega la versión vigente del canal estable.

| Plataforma | Instalador del repositorio | Descarga |
| --- | --- | --- |
| Windows x64 | **1.5.0** · instalador y OTA privado | [Descargar instalador](https://github.com/infinitybrooo/Script/raw/refs/heads/main/downloads/Infinity-Brothers-Script-Editor-1.5.0-Setup.exe) |
| Android de 64 bits | **0.3.0** · APK privada | [Descargar APK](https://github.com/infinitybrooo/Script/raw/refs/heads/main/downloads/Infinity-Script-Android-0.3.0.apk) |
| Skill para IA | Paquete incluido en el repositorio | [Descargar skill ZIP](downloads/infinity-script-production.skill.zip) |

[Sumas SHA-256 de los archivos](downloads/SHA256SUMS.txt) · [Página informativa](https://infinity-script-api-staging.ramonhern11.workers.dev/) · [Privacidad](https://infinity-script-api-staging.ramonhern11.workers.dev/privacy) · [Condiciones](https://infinity-script-api-staging.ramonhern11.workers.dev/terms)

**Este repositorio es privado.** Para descargar desde GitHub debes iniciar sesión con una cuenta invitada al repositorio. El acceso a GitHub y la autorización de tu cuenta Google dentro del editor son permisos distintos: estar autorizado en el estudio no invita automáticamente tu cuenta GitHub. El administrador puede compartir este README con los miembros que tengan ambos accesos.

## Primer inicio

1. **Instala el programa.** En Windows ejecuta el instalador. En Android instala la APK sobre la versión anterior, sin desinstalarla si quieres conservar sus borradores. Android puede solicitar permiso para instalar desde la aplicación que abre el archivo.
2. **Entra con tu propia cuenta Google autorizada.** Usa «Mi cuenta → Iniciar con Google». No necesitas la contraseña de la cuenta central ni conectar tu Drive personal. Si tu cuenta aún no está autorizada, el administrador debe incorporarla al estudio.
3. **Abre una producción y elige temporada y capítulo.** Los guiones del estudio se consultan por API. Los archivos independientes también pueden trabajarse localmente.

Los administradores gestionan colaboradores y permisos desde Windows. En Android, **Mi cuenta → Drive del estudio** permite comprobar o renovar la conexión oficial. Cerrar la sesión de un colaborador no desconecta el Drive del equipo.

## Qué puedes hacer

### Escribir y organizar

- Biblioteca por producción, temporada y episodio; episodios, minisodios, especiales y películas.
- Windows: pestañas para trabajar con varios archivos, escritura continua, bloques y vistas de lectura/estructura.
- Android: edición por escena, lectura adaptable a teléfono/tablet y herramientas de escritura.
- Acciones, diálogos, acotaciones y modalidades **O.S., V.O., teléfono, pensamiento, canto y mensaje escrito**.
- Transiciones, cámara, secuencias, momentos subjetivos, texto en pantalla/objeto y HUD de Akane.
- Añadir, mover, duplicar o eliminar bloques; ordenar, dividir y fusionar escenas con numeración automática.
- Deshacer/rehacer, búsqueda y ajustes de visualización disponibles según plataforma.

### Personajes y material de producción

- Fichas de voz, personalidad y actuación, ordenadas por tipo de personaje.
- Crear personajes del guion, editar datos, subir una referencia visual y elegir color de diálogo.
- Carátulas e imágenes del proyecto compartidas entre sesiones autorizadas.
- Conteos de parlamentos y escenas por personaje; material de apoyo separado de los episodios.

### Importar y entregar

- Formato nativo **`.cgs.json`**, SchemaVersion 5, con identificadores permanentes.
- Importación DOCX como capítulo nuevo o revisión de uno existente, con respaldo y conservación del original.
- Asistente para clasificar texto no reconocido; un documento común puede consultarse sin convertirlo en guion.
- Android exporta editable, Word y Markdown. Windows añade PDF, CSV, impresión y adaptadores FDX/Fountain con sus límites de compatibilidad.

## Revisiones y observaciones

En Windows, abre **Perfil → Guion e historial → Revisiones y observaciones**. En Android, ve a **Herramientas del guion → Cambios y comentarios → Revisiones y observaciones**. Se requiere una sala compartida inicializada y una versión del servidor que incluya esta función.

- **Nombrar revisión compartida** conserva un hito inmutable con nombre, autor y fecha. Espera la confirmación de tus cambios en el estudio. Puedes guardar un borrador aunque Drive tenga una entrega pendiente.
- Selecciona dos hitos en **Desde** y **Hasta**. **Ver escenas afectadas** compara identificadores estables, encabezados, posiciones, números, cambios de texto, hablantes y formato. **Exportar lista** genera un archivo de texto con los identificadores de escena. Comparar deja intacto el guion.
- Selecciona una escena o un bloque en el editor antes de añadir una observación. Puedes indicar un responsable por nombre, cambiarlo, resolver la observación o reabrirla con **Incluir resueltas**. El nombre es una indicación para el equipo y no concede permisos ni envía avisos.
- **Ir al guion** localiza el bloque aunque se haya movido. Una referencia retirada conserva su encabezado y ubicación originales. **Actualizar bandeja** consulta los cambios del equipo. Si otra persona modificó la nota, revisa su versión antes de reintentar.

## Guardado, colaboración y recuperación

**Local, colaboración y Drive son estados distintos.** Android muestra las tres confirmaciones; en Windows el detalle también está disponible al pasar sobre el indicador. Los recibos del guardado automático se conservan entre reinicios. El indicador de guardado muestra si la pareja editable/Word está confirmada en Drive, pendiente o requiere atención.

- El programa intenta publicar tras una pausa de escritura o periódicamente durante la edición, y al salir del guion. Sigue disponible «Guardar en Drive ahora».
- En **Inicio → Sincronización**, Windows y Android agrupan los guiones por producción. El panel muestra el estado de descarga de guiones y fichas, los borradores de ficha y los guiones que necesitan atención. **Ver más guiones** agrega diez filas por producción.
- **Actualizar vista** vuelve a consultar el estado local. La fecha del dispositivo corresponde a la última escritura del archivo. El estudio solo aparece confirmado cuando hay una sesión colaborativa lista y sin cambios pendientes ni rechazos. En un capítulo cerrado se indica que falta una comprobación en vivo. La fecha de Drive corresponde al último registro conocido del CGS o de la pareja CGS y Word. Puede ser anterior al borrador actual.
- **Sincronizar y reintentar** actualiza los catálogos y reactiva la cola. Los capítulos cerrados se procesan por turnos mientras la aplicación está abierta. En Android el sistema puede suspender el proceso y se reanuda al volver. Los conflictos requieren revisión. En Windows usa **Comparar con Drive** o **Comparar con el estudio** según el origen. En Android usa **Abrir y revisar**.
- **Copiar diagnóstico** genera un identificador aleatorio para el informe e incluye versión, hora de consulta, códigos de estado e intentos de la cola. Excluye nombres, texto, imágenes, rutas, identificadores de cuenta y credenciales. El informe se guarda en el portapapeles sin enviarse al estudio.
- La conexión central usa el **Drive oficial por API**, independiente de Google Drive para escritorio.
- Historial por autor y fecha, comentarios/notas sobre cambios y presencia de colaboradores autorizados.
- Las ediciones simultáneas se coordinan por bloques y estructura. No hay cursores remotos ni edición CRDT carácter por carácter.
- La comparación de versiones muestra las diferencias y permite elegir la compartida o proponer la local, conservando antes dos respaldos. Si el contenido cambia mientras comparas, hay que revisarlo de nuevo.
- Los errores conservan borradores; un conflicto real requiere revisar las versiones. La caducidad o revocación de Drive se distingue de un conflicto editorial y de la sesión del colaborador.

Si no hay conexión, conserva la copia y revisa el indicador antes de dar por publicado el trabajo. «Mi cuenta» permite recuperar una sesión; las copias de recuperación están disponibles en Android.

## Actualizaciones

**Android:** «Mi cuenta → Actualizaciones» consulta el canal privado y permite descargar e instalar la siguiente APK. La descarga pasa por la API autenticada desde R2 privado, con verificación de integridad y certificado. La confirmación del instalador corresponde a Android.

La descarga de primera instalación de este README corresponde a **0.3.0 (24)**. Usa el actualizador de la aplicación para consultar la versión vigente del canal estable.

**Windows:** desde **Mi cuenta → Actualizaciones de Windows**, comprueba la versión y elige **Actualizar y reiniciar**. Con tu sesión vigente, el programa también busca y descarga actualizaciones en segundo plano al iniciar. La descarga privada desde R2 se verifica mediante manifiesto firmado, tamaño y SHA-256. El editor cierra normalmente antes de instalar y vuelve a abrirse al terminar; no reinicia Windows.

El instalador de primera instalación de este README corresponde a **1.5.0**. Consulta el canal estable desde la aplicación para obtener la versión vigente. Si tu instalación no incluye el actualizador, instala una vez el paquete de este README. La firma del manifiesto protege el paquete OTA, pero no sustituye una firma Authenticode ni elimina los avisos de seguridad de Windows. [Detalles del OTA](design/WINDOWS_OTA.md) · [Cola y pruebas de sincronización](design/COLA_DRIVE_1.4.7_0.2.10.md).

Compatibilidad: Windows x64; Android 10 o posterior de **64 bits**, con validación enfocada en dispositivos de 2023 en adelante. La APK incluye ARM64 y x86_64. No se distribuye por Google Play.

## ChatGPT, Work y Codex

La [guía de edición estructural MCP](backend/MCP_STRUCTURAL_EDITING.md) documenta las vistas previas, parches atómicos, auditoría, normalización de recursos visuales, reversión y verificación en Drive.


El complemento **Infinity Script** respeta tu cuenta y tus proyectos autorizados. Servidor MCP: `https://infinity-script-api-staging.ramonhern11.workers.dev/mcp`.

| Herramienta | Uso |
| --- | --- |
| `studio_status` | Cuenta y estado de Drive para administradores; distingue permisos, sesión y servicio. |
| `studio_projects` / `studio_episodes` | Descubrir proyectos y capítulos por sus identificadores. |
| `read_script` | Leer escenas, bloques, revisiones e historial antes de editar. |
| `create_script` | Registrar un capítulo nuevo completo, sin sobrescribir otro episodio y con reintentos idempotentes. |
| `edit_script_blocks` | Cambiar bloques existentes con control de revisión. |
| `edit_scene_heading` | Cambiar un encabezado conservando escena y bloques, con hash/fingerprint y revisión. |
| `script_request_status` | Consultar una solicitud propia tras un timeout, antes de repetir una escritura. |
| `import_script_revision` | Integrar una revisión completa aprobada de Word, conservando identidad y procedencia. |
| `save_script` | Completar un guardado pendiente sin repetir la edición o creación. |
| `comment_script_change` | Comentar o añadir una nota al historial nativo. |

La [skill de producción](skills/infinity-script-production/SKILL.md) y su [ZIP descargable](downloads/infinity-script-production.skill.zip) explican el flujo y el esquema. El complemento proporciona también instrucciones de uso a sus clientes. Refresca el catálogo si tu cliente sigue mostrando herramientas antiguas; no hace falta revocar el acceso por una actualización del catálogo.

La versión publicada del MCP depende del Worker y es independiente de las OTA. Usa `studio_status` para identificar la versión de la conexión autenticada. `assign_speaker` admite un hablante incidental mediante `characterId` con prefijo `incidental:` y su rótulo `speakerCue`. El contrato que añade un parlamento con `add_script_incidental` sin generar ficha se prepara en MCP 1.15.0. Comprueba el catálogo activo antes de usarlo desde ChatGPT o Work. [Comprobación del MCP](backend/MCP_STRUCTURAL_EDITING.md#verificación-local-del-catálogo-y-del-paquete)

En el inventario, `revisionDriveDisponible` indica que existe una pareja publicada; `guardadoDrive=null` no confirma todavía la sala actual. Usa `read_script` o `save_script` para comprobar los cambios más recientes.

En Codex, instala la carpeta `infinity-script-production` en tu directorio de skills. En otros clientes importa el ZIP si admiten skills; si no, utiliza su contenido como guía junto con el complemento. La instalación de una skill no concede permisos ni conecta automáticamente una cuenta.

## Informar de un problema

Indica versión, plataforma, modelo/Android si corresponde, tarea realizada y mensaje exacto. Si afecta a sincronización, incluye proyecto/documentId y el estado mostrado. Conserva los borradores. Evita publicar guiones completos, contraseñas, tokens o archivos de configuración protegidos en incidencias.

## Desarrollo y documentación

**Para continuar en otro chat:** [contexto, estado verificado y plan de Infinity Script](CONTINUIDAD_INFINITY_SCRIPT.md). [Integración del backend publicado y comprobaciones](design/BACKEND_INTEGRACION_2026-11-12.md).

Primera fase visual del plan: [prototipo navegable PC, teléfono y tablet](design/ui-next-2026-11/README.md) · [auditoría y alcance](design/ui-next-2026-11/REVISION_VISUAL.md). Es una maqueta con datos de muestra; la integración nativa y las etapas del servidor siguen pendientes.

- `app/`: Windows WPF, núcleo de documentos, cliente compartido y Android .NET MAUI.
- `backend/`: Worker, D1, Durable Objects, autenticación y almacenamiento privado R2; independiente de la web de CheatGuys!.
- `skills/`: skill distribuible; `downloads/`: paquetes y comprobaciones publicados.
- `design/`: decisiones y evidencia por versión.

Se necesita .NET 10, herramientas Android para MAUI, Node/npm y, para el instalador Windows, Inno Setup. Los SDK de esta PC, cachés, claves de firma y credenciales se mantienen fuera de Git.

```powershell
dotnet build app/CheatGuys.Script.csproj -c Release
dotnet run --project app/Tests/CheatGuys.Script.Tests.csproj
dotnet run --project app/Client.Tests/InfinityScript.Client.Tests.csproj
npm --prefix backend ci
npm --prefix backend run check
npm --prefix backend test
npm --prefix backend run test:integration
```

[Estabilidad y rendimiento 0.2.8](design/STABILITY_0.2.8.md) · [Recuperación de Drive 0.2.7](design/DRIVE_RECOVERY_0.2.7.md) · [Crear guiones mediante MCP](backend/CREATE_SCRIPT.md) · [Plan del programa](PLAN_DEL_PROGRAMA.md)

[Primera sesión de fiabilidad: cambios y verificaciones](design/FIABILIDAD_1.4.4_0.2.9.md)

[Resolución selectiva de conflictos por bloque y base anterior](design/RESOLUCION_SELECTIVA.md).

[Pruebas visuales, conflictos y recuperación 1.4.9 / 0.2.12](design/PRUEBAS_CONFLICTOS_1.4.9_0.2.12.md).

[Interfaz de escritura y comparación 1.5.0 / 0.3.0](design/INTERFAZ_ESCRITURA_1.5.0_0.3.0.md).
