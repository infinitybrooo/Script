# Revisión de seguridad y estabilidad — 5 de noviembre de 2026

Versiones de entrega: Android 0.1.3 / Windows 1.3.4. Revisión del código C# de ambos clientes, núcleo compartido y backend TypeScript independiente del editor. Las correcciones se autorizaron con la petición de reforzar seguridad y estabilidad. No constituye una certificación ni una prueba de penetración completa.

## Resultado

Se corrigió el bloqueo que impedía volver a iniciar sesión en Android y se reforzaron recuperación, límites de entrada y permisos. El servidor conserva la comprobación de usuarios y roles; no se ampliaron privilegios ni se alargaron las sesiones. El rediseño completo de interfaz queda pendiente para una tarea dedicada, por indicación del propietario.

## Hallazgos corregidos

| ID | Prioridad | Evidencia y efecto | Corrección |
|---|---|---|---|
| SEC-01 | Alta para disponibilidad | Android conservaba la sesión caducada y consultaba el perfil antes de mostrar el acceso. También intentaba abrir WebSocket con ese token. | Invalidación central por caducidad/401, cuenta visible antes de acceder a red, acceso permanente, errores HTTP/WebSocket traducidos. Borradores conservados. `app/Client/StudioClient.cs:20-26`, `LiveSession.cs:16`, `app/Mobile/AccountRecovery.cs:25-76`. |
| SEC-02 | Media | La condición `profile == null` permitía editar localmente documentos del estudio sin un rol confirmado. No permitía saltar la autorización del servidor, pero contradecía el modo lector. | Política compartida que deniega rol desconocido/lector, permisos de proyecto separados por usuario, editor bloqueado al caducar sin cerrar su borrador. `app/Core/SessionSafety.cs:5-7`, `app/Mobile/WorkbenchPage.cs`, `AccountRecovery.cs:11-17`. |
| SEC-03 | Media para integridad | Un 401 de una solicitud antigua podía invalidar un acceso más reciente si se limpiaba la sesión sin comprobar su identidad. | Invalidación condicionada a la instancia utilizada por la petición; prueba de carrera con sustitución de sesión. `app/Client/StudioClient.cs:22-26`. Un 403 no cierra la cuenta ni concede permisos. |
| SEC-04 | Media para integridad | Archivos auxiliares de versiones/colaboración se escribían directamente o se leían sin recuperación frente a JSON truncado. | Reemplazo atómico y conservación de estados dañados con sufijo `.damaged-…`; el editable original permanece intacto. `app/Core/LocalStateFile.cs:6-23`, `app/Client/DocumentWorkspace.cs:19-20`, `LiveSession.cs:15,31`, `app/NativeCollaboration.cs`. |
| SEC-05 | Media para disponibilidad | La descarga móvil se cargaba entera en memoria antes de comprobar tamaño. | Límite de 12 MB durante lectura y comprobación de hash, ID y proyecto antes de aceptar el documento. `app/Client/StudioClient.cs:35`. |
| SEC-06 | Media para disponibilidad | Los puntos públicos de inicio tenían un cupo global pero no un límite por origen. | Contador atómico por hash de IP/grupo: 30 intentos por minuto; respuesta 429 con `Retry-After`. No guarda la IP literal. Los contadores caducan y se limpian al recibir nuevas solicitudes. `backend/src/auth-throttle.ts:3-10`, migración aditiva `0009_auth_throttle.sql`. |
| SEC-07 | Baja | El patrón de imagen de perfil aceptaba dominios con un sufijo parecido a Google sin comprobar la frontera de dominio. | URL HTTPS, host exacto o subdominio real, sin credenciales ni puerto alternativo; comprobado en servidor y clientes. `backend/src/security.ts:37-40`, `app/Core/SessionSafety.cs:7`. |
| SEC-08 | Media para estabilidad | Mensajes JSON dañados podían terminar tareas de recepción sin una recuperación clara. El transporte Windows reutilizaba un límite de laboratorio de 256 KB para guiones reales. | Manejo de errores de formato y forma del mensaje; sesiones reales de Windows con límite de 6 MB, manteniendo el límite del laboratorio separado. `app/CollaborationLab.cs:13-15`, `app/NativeCollaboration.cs`, `backend/src/script-room.ts:12`. |
| SEC-09 | Media para guardado | Deshacer/rehacer móvil guardaba el editable pero no siempre volvía a marcarlo pendiente de publicación. | Ambos vuelven a crear el indicador de publicación y notifican la colaboración. `app/Client/DocumentWorkspace.cs:15-17`, `app/Mobile/WorkbenchPage.cs` (`HistoryStep`). |

## Validación

- 34 verificaciones del cliente: sesión caducada sin petición de red, 401 revocado, 403 conservando cuenta, respuesta antigua frente a acceso nuevo, lectores, URL de avatar, descarga excesiva, estados dañados, deshacer/rehacer y pruebas anteriores de documentos/CAS.
- 105 verificaciones del núcleo: importación, identidad, formato, escenas, exportación y conflictos.
- 43 pruebas del backend y TypeScript correctos, incluidos límites de autenticación y dominios de imágenes.
- Windows publicado: recuperación frente a 401 con una identidad de ensayo, eliminación de su sesión protegida, cuenta de acceso disponible, biblioteca compacta y apertura de herramientas. No se usaron cuentas reales.
- Android: paquete QA separado en emulador con una sesión deliberadamente caducada; acceso Google visible y marcador `LOCAL-QA-001` conservado en el borrador tras navegar. Este escenario solo compila en DEBUG y exige paquete `.qa` y dispositivo virtual; se comprobó que su entrada no está en el ensamblado Release.
- APK final firmado instalado y abierto en Android 10 y 16; revisión del búfer de cierres y navegación de herramientas. La descarga de Drive se compara por SHA-256 con ese APK.
- `npm audit --omit=dev`: cero avisos conocidos en dependencias de producción. La consulta NuGet de ambos proyectos, incluidas transitivas, no devolvió vulnerabilidades ni problemas de consulta en esta revisión. Esto no demuestra ausencia de fallos desconocidos.

## Controles conservados

OAuth con nonce/PKCE y prueba privada del dispositivo; sesión móvil en SecureStorage, almacenamiento Windows protegido, tokens de Drive solo en backend, roles comprobados por servidor y por mensajes colaborativos, comprobación de revisión antes de publicar y copias locales. No se cambiaron clientes OAuth, credenciales, carpetas originales ni permisos de Drive. No se actuó sobre el proyecto de la página pública de CheatGuys!.

## Límites y pendientes

- Confirmar el recorrido completo de Google y colaboración en los teléfonos reales con 0.1.3. Las pruebas con identidades ficticias no sustituyen esa aceptación.
- La distribución Windows sigue sin certificado Authenticode propio. La APK conserva la firma privada existente; su respaldo recuperable fuera de esta PC sigue siendo una tarea del propietario.
- No se auditó el sistema operativo, el navegador, LibreOffice ni toda su cadena de suministro. Deben mantenerse actualizados por sus canales habituales.
- No hay fusión CRDT por caracteres ni transacción única entre colaboración y Drive. Se mantienen borradores y revisión base para resolver conflictos.
- El diseño completo de inicio/herramientas se retomará aparte. Los ajustes ya implementados se conservan, sin declararlos una renovación visual terminada.

Referencias primarias: [SecureStorage de MAUI](https://learn.microsoft.com/en-us/dotnet/maui/platform-integration/storage/secure-storage), [WebSocket y datos del retorno HTTP](https://learn.microsoft.com/en-us/dotnet/api/system.net.websockets.clientwebsocketoptions.collecthttpresponsedetails), [buenas prácticas de Workers](https://developers.cloudflare.com/workers/best-practices/workers-best-practices/). La guía de seguridad disponible tiene cobertura TypeScript; los controles C# se contrastaron con código, documentación de Microsoft y pruebas específicas.
