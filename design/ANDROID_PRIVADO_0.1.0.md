# Infinity Script para Android — APK privada 0.1.0

**Versión histórica sustituida por [0.1.1](ANDROID_PRIVADO_0.1.1.md).** El APK 0.1.0 presentó un cierre al iniciar, reproducido en el emulador. Utilizar la descarga 0.1.1; este documento conserva el alcance y las comprobaciones de la entrega inicial.

5 de noviembre de 2026. Primera compilación del producto Android, con .NET MAUI 10, interfaz nativa oscura y el núcleo de documentos de Windows. **Edición preliminar: compilada y comprobada a nivel de código, todavía sin aceptación en dispositivos reales.**

## Descarga privada

Carpeta independiente en el Drive oficial de Infinity Brothers: [Infinity Script — APK privadas](https://drive.google.com/drive/folders/1Izyob6wbgn5okvizeSNhSiz-0TMPqJjV).

La entrega contiene `Infinity-Script-Android-0.1.0.apk`, `SHA256SUMS.txt` y una guía de instalación. No se guarda en las carpetas de guiones ni se publica en Google Play. No se cambian permisos de compartición.

[Archivo APK verificado en Drive](https://drive.google.com/file/d/1bLRa7Z0vUi7ZxubfQaM3coEHUGSbt4TM/view). Tamaño: 64 026 014 bytes. SHA-256: `3a065564cc6cd1486609f14c17ed1d9efa66586a059562cc369b773ec2c70e6b`. Se descargó de nuevo desde Drive y coincidió con el archivo firmado local. El listado de carpeta confirmó los tres archivos y su estado privado.

Certificado de actualización, SHA-256 público: `5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218`. Verificación APK Signature Scheme v3 correcta; manifiesto de Release sin `debuggable`, mínimo 29 y target 36.

Paquete: `studio.infinitybrothers.script`. Versión visible 0.1.0, código 1. Target API 36, mínimo API 29/Android 10. Incluye ARM64 y x86-64; la compatibilidad de firmware/ABI se comprobará en Poco X7, Motorola G75 y la generación concreta de Galaxy Tab S6 Lite del usuario.

## Funciones implementadas

- Inicio con documentos recientes, nuevo guion, apertura de archivos, biblioteca del estudio y cuenta.
- Editor de una escena a la vez, con bloques de lectura y entrada nativa para el bloque activo. Distribución con referencia lateral cuando hay al menos 700 unidades de ancho útil.
- Todos los tipos `BlockKind` y modalidades `VoiceMode` actuales; acotación, detalle de recurso, HUD, momento subjetivo, cortes y transiciones.
- Escenas: crear, navegar, mover, fusionar y eliminar con confirmación; bloques: añadir, mover y eliminar; numeración derivada del núcleo.
- Búsqueda, lectura/edición, tamaño/fuente de vista, datos del guion y deshacer/rehacer local.
- Catálogo incorporado de CheatGuys, respetando los datos específicos del documento; agrupación por jerarquía, búsqueda, favoritos, fichas con voz/personalidad/actuación primero, campos editables, imagen reducida y color RGB/hex.
- Copia local atómica durante la edición y al pasar a segundo plano. Recuperación de versiones y exportación de respaldos.
- Abrir CGS conservando IDs, importar DOCX de guion con revisión de ambiguos, lectura de MD/TXT y exportar CGS/DOCX/MD mediante el selector de compartir Android. Los originales no se modifican.
- Cuenta Google por navegador del sistema, perfil/foto/cargo/rol/permisos; proyectos y documentos autorizados mediante la API oficial, con comprobación de hash e identidad al descargar.
- Publicación de pareja editable/Word en Drive con revisión base; cambios locales pendientes y rechazo de conflictos de versión. Los guiones del estudio ya registrados intentan publicar automáticamente después de la edición, al salir del editor y al recuperar conexión, una vez confirmada la colaboración. Los nuevos guiones locales requieren elegir su destino mediante «Guardar en Drive».
- Colaboración en el guion mediante el protocolo semántico existente, presencia, historial antes/después, comentarios/notas y conservación de operaciones pendientes. Conflictos: respaldo local antes de adoptar la versión compartida.

## Identidad móvil: adaptación del plan

Se eligió un flujo de inicio gestionado por el servidor, en lugar de incorporar el cliente OAuth de escritorio o credenciales de Drive en Android. El backend utiliza su cliente web ya registrado y su URL de retorno existente; únicamente solicita `openid email profile` para identificar al colaborador. Esto no cambia ni renueva la autorización de almacenamiento del estudio.

El dispositivo genera una prueba aleatoria privada y entrega solo su hash al crear el intento. El servidor gestiona estado, nonce y PKCE; verifica el token de Google y aplica las mismas autorizaciones que Windows. El navegador recibe una página de conclusión sin tokens. La sesión cifrada de entrega se recupera una sola vez mediante la prueba del dispositivo y se guarda con SecureStorage. Intentos de cinco minutos, sesiones de ocho horas, revocación existente y limpieza de intentos caducados.

Se añadió exclusivamente la migración `0007_mobile_login.sql` a `infinity-script-staging`. El cliente Windows conserva su audiencia y su acceso actual. La API de proyectos añade `effective_role` como campo compatible; el servidor continúa comprobando permisos en cada operación. No se tocó el proyecto de la web pública.

## Módulos

- `app/Mobile`: interfaz, ciclo de vida Android, archivos, fichas, perfil y colaboración.
- `app/Client`: cliente HTTP, transporte/estado colaborativo, espacio de trabajo local y exportador DOCX portable derivado del exportador Windows.
- `app/Core`: referencia compartida; sin cambio de esquema ni migración documental.
- `app/Client.Tests`: verificaciones del núcleo móvil y contrato HTTP.
- `backend/src/mobile-auth.ts`, `session.ts`, `index.ts`: acceso móvil y emisión compartida de sesiones.
- `backend/src/document-sync.ts`, `project-storage.ts`: rol efectivo de consulta.
- `tools/Build-AndroidPrivate.ps1`: compilación y firma privada reproducibles en esta PC.
- El proyecto WPF excluye los archivos de Mobile/Client del descubrimiento automático; su compilación se verificó.

## Comprobaciones realizadas

- Android Debug compiló con cero errores y cero advertencias.
- Publicación Release firmada con certificado propio del estudio; verificación mediante `apksigner`, paquete/versión/ABI y hash del archivo de entrega.
- 20 verificaciones del cliente/núcleo móvil: persistencia, IDs, todos los bloques, Unicode, deshacer/rehacer, fusión, Word, Markdown, operaciones pendientes, descarga íntegra y publicación con conflicto sin sobrescribir.
- 105 verificaciones del núcleo Windows existentes pasaron.
- 37 pruebas del backend pasaron, incluidas cuatro nuevas de acceso móvil: prueba privada, nonce, PKCE, uso único, identidad no autorizada, cancelación y caducidad.
- TypeScript comprobado; migración y Worker independiente desplegados. El endpoint móvil desplegado generó un intento con los tres scopes de identidad y PKCE S256; la consulta sin completar Google respondió pendiente.

Las comprobaciones HTTP de sesión completa usan identidades de ensayo, no un inicio real de un usuario desde Android. No equivalen a una prueba simultánea Windows/Android.

## Pendientes de aceptación

El emulador se instaló e intentó iniciar por software con varias configuraciones; no llegó a un dispositivo utilizable. No se habilitaron controladores, hipervisor, BIOS ni cambios de seguridad, y no se reinició Windows. **No hay capturas de ejecución real Android ni validación visual nativa de esta versión.** Las imágenes de `design/android` pertenecen a la propuesta previa.

Requieren un dispositivo: instalación/actualización, primer acceso Google, teclado/composición/selección/dictado, gestos, recortes, fuente 200%, TalkBack, rotación/pantalla dividida, muerte de proceso, fotos y compartir archivos. La sincronización y colaboración entre Windows y Android deben comprobarse primero en el proyecto técnico de ensayo antes de utilizar documentos de producción.

Todavía no se trasladan: administración completa del estudio, carátulas sincronizadas, biblioteca de materiales, paginación/impresión/PDF nativo ni adaptadores FDX/Fountain. DOCX con imágenes/tablas y Word antiguo requieren una aplicación externa compatible; no se incorpora un motor Word completo. Los favoritos se marcan en ficha; no hay aún filtro independiente de favoritos. El historial colaborativo es por elemento, sin cursores remotos ni CRDT por caracteres.

El guardado de archivos y el protocolo colaborativo no hacen una única transacción distribuida; los estados y las revisiones base mantienen separadas sus confirmaciones. El proceso Android puede interrumpir una subida en segundo plano; su copia local y las operaciones pendientes se conservan para reanudar.

## Firma y resguardo

La firma privada se generó fuera del repositorio, en el directorio `AndroidSigning` de los datos locales de Infinity Brothers Script Editor. Su contraseña aleatoria está protegida con DPAPI para el usuario Windows; la APK y los informes no contienen esa contraseña ni la clave privada. El script utiliza variables de entorno temporales sin mostrarlas.

La misma clave debe conservarse para todas las actualizaciones. Falta acordar con el propietario un respaldo recuperable de la firma fuera de esta PC; no se envió automáticamente a Drive junto con la APK. No se publicó una firma de depuración como distribución estable.

**Esta entrega permite iniciar la prueba privada; no cierra la aceptación Android de la etapa 3.**
