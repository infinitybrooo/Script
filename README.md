# Infinity Brothers Script Editor

Editor nativo de guiones para **Infinity Brothers Studios**, con biblioteca multiproyecto y herramientas adaptadas a la producción de CheatGuys!. Desarrollado en C#/.NET 10 y WPF para Windows x64.

## Descargar e instalar

**Windows local: 1.4.1.** Añade importación de Word como capítulo nuevo o actualización de uno existente. La base 1.4.0 corrige la superposición de retratos e iniciales, sincroniza imágenes de proyectos y personajes y adapta el logo a cada uso y densidad. [Cambios y comprobaciones](design/IMAGENES_COMPARTIDAS_0.2.0_1.4.0.md).

El instalador publicado 1.4.0 actualiza la instalación existente y conserva la biblioteca local. La aplicación de Windows todavía no tiene un actualizador OTA propio.

- [Descargar instalador Windows x64](https://github.com/infinitybrooo/Script/raw/refs/heads/main/downloads/Infinity-Brothers-Script-Editor-1.4.0-Setup.exe)
- [Abrir la página del instalador en GitHub](downloads/Infinity-Brothers-Script-Editor-1.4.0-Setup.exe)
- [Comprobar SHA-256](downloads/SHA256SUMS.txt)

Este repositorio y la descarga son **privados**. Inicia sesión en GitHub con una cuenta que tenga acceso al repositorio. El instalador instala o actualiza el programa en Windows; no es una edición portable. La actualización 1.4.1 se instaló y verificó en la PC de desarrollo.

## Escribir y organizar

- Ventana principal única al iniciar y pestañas para varios guiones.
- Escritura continua, edición por bloques, lectura y estructura de escenas.
- Personajes y diálogos, acotaciones, modalidades de voz, acciones, transiciones, secuencias y recursos como el HUD de Akane.
- Crear, ordenar, dividir y fusionar escenas, con numeración automática.
- Búsqueda y reemplazo, deshacer/rehacer, zoom y fuente de visualización.
- Proyectos con carátula, temporadas, episodios, minisodios, especiales y documentos independientes.
- Biblioteca separada en guiones, personajes y material de apoyo.
- Fichas editables por producción, referencias visuales, color de diálogo y estadísticas de personajes.

## Documentos y entregas

El formato nativo es **`.cgs.json`**, con identificadores permanentes de proyecto, documento, escena y bloque.

- Importación de Word con revisión de textos ambiguos, conservando el original.
- Consulta de documentos comunes sin convertirlos obligatoriamente en guiones.
- Adaptadores para FDX y Fountain, con los límites de compatibilidad indicados por el programa.
- Exportación DOCX, PDF, Markdown para IA y CSV de estadísticas; vista previa e impresión.
- Guardado local y recuperación de documentos. Las funciones de consulta/conversión correspondientes pueden requerir WebView2 Runtime o LibreOffice.

## Cuentas, permisos y Drive

- Inicio con Google, perfil, cargo editable, rol y permisos del estudio.
- Administración dentro de la aplicación: colaboradores, autorizaciones, permisos por proyecto y actividad.
- Almacenamiento en el **Drive oficial del estudio mediante API**, independiente de Drive para escritorio.
- Pareja editable/Word por API: intenta guardar tras 5 segundos de pausa o cada 30 segundos de escritura continua, y al cerrar el guion. El botón «Guardar en Drive ahora» sigue disponible.
- Indicadores separados para colaboración, Drive pendiente, subida en curso y guardado confirmado con hora. Los fallos conservan el borrador y se reintentan con espera progresiva.
- Caché local, estados de sincronización, detección de conflictos y respaldos antes de resolverlos.

La foto de Google se obtiene al iniciar sesión con esta versión. Las sesiones anteriores muestran iniciales hasta su siguiente inicio. El cargo no concede permisos.

## Colaboración integrada en el editor

**Perfil, arriba a la derecha → Guion e historial → Conectar este guion.**

La conexión pertenece al guion abierto. Muestra participantes y cambios con autor y fecha; permite comentar y agregar notas a un cambio concreto. El servicio coordina revisiones por elementos y conserva borradores ante conflictos.

La implementación es incremental: **no es un CRDT carácter por carácter**, ni incluye cursores remotos. La prueba simultánea con Ramón y Ángel pasó para edición por elementos, comentarios, conflicto y reconexión; el cierre/reapertura de Drive se verificó tras corregir un falso conflicto de fecha en 1.3.2. Véase [la evidencia y sus límites](design/PRUEBA_SIMULTANEA_WINDOWS_1.3.2.md). La publicación en Drive mantiene su comprobación independiente de versiones. Véase el [alcance y las pruebas de 1.3.1](design/EDITOR_NATIVO_COMPARTIDO_1.3.1.md).

## Work y guiones del estudio

El [conector MCP de Infinity Script](design/CONECTOR_WORK_MCP.md) permite leer y editar bloques de los guiones registrados, con identidad Google, roles del estudio, historial nativo y publicación del editable y Word en Drive. Servidor: `https://infinity-script-api-staging.ramonhern11.workers.dev/mcp`. Cada cuenta de Work debe agregarlo y autorizar OAuth antes de usarlo. El conector de Cloudflare sirve para infraestructura; la escritura narrativa utiliza este acceso limitado.

## Android privado

**APK publicada: 0.2.1 (versionCode 12).** Inicio adaptable a teléfono y tablet, controles compactos y mejoras de compatibilidad. Incluye las imágenes compartidas, el guardado automático y las actualizaciones privadas R2.

- [Carpeta de APK en el Drive oficial](https://drive.google.com/drive/folders/1Izyob6wbgn5okvizeSNhSiz-0TMPqJjV): instalador, SHA-256 y guía.
- [Descargar APK privada 0.2.1](https://drive.google.com/file/d/1RHgInx8grxo6oQ_LQypAZ-aIIaR9nSW8/view): 64.951.730 bytes; acceso con la cuenta oficial del estudio. Instalar sobre la anterior sin desinstalarla.
- **Mi cuenta → Actualizaciones → Descargar e instalar:** consulta privada, descarga, verificación de integridad/firma y apertura del instalador Android. Se conserva la opción de guardar la APK para después. La autorización del sistema sigue siendo necesaria.
- [R2 activo, compatibilidad y pruebas 0.2.1](design/ANDROID_PRIVADO_0.2.1.md). El Worker autenticado sirve las APK desde un bucket R2 privado exclusivo del editor. Drive conserva una copia de entrega; los guiones continúan en Drive por API.
- Editor por escenas y bloques, fichas con color RGB e imagen, importación/revisión DOCX, exportación CGS/Word/MD, guardado local y conexión a la API del estudio.
- Acceso Google en navegador, proyectos autorizados, publicación editable/Word y colaboración por elementos integrada.
- Android 10 o posterior, ARM64. Distribución privada; sin publicación en Google Play.

La validación nueva se centra en teléfonos y tablets de **2023 en adelante, con Android de 64 bits**. Se conserva el mínimo técnico existente para no excluir equipos innecesariamente. La corrección adaptable y las pruebas de Android 13, 14, 15 y 16 se documentan en [Compatibilidad y publicación 0.2.1](design/ANDROID_PRIVADO_0.2.1.md). La actualización ya está activa en el catálogo OTA privado y su descarga completa fue verificada.

**La APK 0.2.1 se instaló y abrió en emuladores Android 13, 14, 15 y 16.** Se comprobaron tamaños de teléfono/tablet, escritura, reapertura y conservación del texto. El [informe](design/ANDROID_PRIVADO_0.2.1.md) documenta también los reintentos por ANR y los límites de la emulación. La aceptación en dispositivos físicos y las pruebas móviles reales de Google/colaboración siguen pendientes.

La 0.1.3 recupera el acceso tras caducidad o revocación, conserva los borradores y refuerza permisos, descargas y recuperación de estados. El rediseño de las pantallas exteriores se implementó en la 0.1.4; la versión 0.1.6 revisa también las herramientas Android y corrige el desplazamiento del editor por bloques. Incluye pestañas por temporada, capítulos numerados y retorno nativo del acceso Google. Se corrigió el rechazo de estructuras grandes que se mostraba como fallo de permisos; los roles siguen comprobándose en el servidor.

Consulta [correcciones y pruebas de Android 0.1.3 / Windows 1.3.4](design/ANDROID_PRIVADO_0.1.3.md) y el [informe de seguridad y estabilidad](security_best_practices_report.md), [alcance funcional inicial](design/ANDROID_PRIVADO_0.1.0.md), [el plan visual y técnico](design/PLAN_ANDROID_INTERFAZ_Y_ARQUITECTURA.md) y [el entorno de compilación](design/ENTORNO_ANDROID_PRIVADO.md).

## Desarrollo local

Requisitos: Windows, SDK .NET 10 y NuGet; Inno Setup para generar el instalador. El SDK local de este equipo está en `.tools/dotnet`, excluido de Git.

```powershell
dotnet build app/CheatGuys.Script.csproj -c Release
dotnet run --project app/Tests/CheatGuys.Script.Tests.csproj -c Release
dotnet run --project app/CheatGuys.Script.csproj
dotnet publish app/CheatGuys.Script.csproj -c Release -r win-x64 --self-contained true -o ../../outputs/cheatguys-script/Windows-1.4.1
```

`installer.iss` empaqueta esa publicación. Para revisar las rutas Android de esta PC: `./tools/Check-AndroidEnvironment.ps1`.

El backend en `backend/` usa un Worker, D1, Durable Objects y R2 exclusivos del editor; está separado de la página pública de CheatGuys!. Los comandos y secretos se documentan sin incluir credenciales.

## Datos y versiones

La biblioteca local está en `%LOCALAPPDATA%/InfinityBrothersScriptEditor/Library`. Guiones privados, cachés, credenciales, tokens, claves de firma, SDK y compilaciones de desarrollo quedan fuera de Git. `downloads/` contiene exclusivamente el instalador Windows publicado y su suma de comprobación.

Los cambios se trabajan localmente y se respaldan mediante commits. Documentación de referencia:

- [Plan de tres etapas](design/PLAN_MAESTRO_TRES_ETAPAS.md).
- [Cierre técnico de etapa 2](design/CIERRE_TECNICO_ETAPA_2.md).
- [Drive API y sus límites](design/DRIVE_API_1.2.3.md).
- [Colaboración nativa, perfil e historial](design/EDITOR_NATIVO_COMPARTIDO_1.3.1.md).


### Importar una revisión de Word

Al importar un Word reconocido como guion, se puede crear un capítulo nuevo o elegir un capítulo existente de la lista ordenada por proyecto, temporada y episodio. Actualizar conserva su DocumentId y clasificación, respalda el contenido anterior y utiliza la confirmación compartida y el guardado por API de Drive. El Word original no se modifica. Una sesión caducada, un conflicto o una falta de conexión impiden reemplazar sin verificar la versión compartida.

Windows 1.4.1 está instalado en la PC de desarrollo. Android 0.2.2 (13) está compilado, firmado con el certificado original y verificado en R2 privado; su activación OTA está pendiente de renovar la sesión de administrador. El instalador Windows enlazado arriba continúa siendo el último paquete distribuido (1.4.0).
