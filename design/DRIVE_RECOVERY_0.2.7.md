# Drive del estudio y recuperación de Android 0.2.7

## Resultado y alcance

La autorización central de Drive permanece en el backend y se renueva mediante el permiso offline de la cuenta oficial. Las sesiones individuales y el cierre de sesión de Android no borran esa conexión. No se han aumentado los permisos ni se entregan credenciales de Drive al teléfono.

El incidente se comprobó con un rechazo `drive_reauthorization_required` del servidor; tras la autorización del propietario se verificó el editable y Word del capítulo pendiente mediante `save_script`. La conexión del colaborador sí era válida. También se corrigió, en el commit anterior, el acceso nativo por WebSocket a capítulos registrados pendientes de publicación y la referencia obsoleta de la biblioteca móvil.

## Cambios

- `backend/src/drive.ts`: hasta tres intentos con tiempos acotados para errores de red, 429 y 5xx de Google; separación de revocación, configuración y fallo temporal. No borra permisos ni sesiones al fallar. No sigue redirecciones con credenciales.
- Conserva una credencial renovada concurrentemente; almacena cifrada una rotación cuando Google la devuelve, mediante comparación con la versión anterior. Las respuestas de actualización están limitadas a 16 KiB durante la lectura.
- La renovación interactiva utiliza state de un solo uso, PKCE, nonce, cuenta oficial y comprobación de administrador al iniciar y al confirmar. El callback móvil lleva solamente un estado al esquema fijo de la app. No acepta destinos arbitrarios ni reemplaza la sesión del usuario.
- `app/Client/StudioClient.cs`: consultas autenticadas de estado e inicio de renovación de Drive.
- `app/Mobile/AccountRecovery.cs`, `StudioDrive.cs`: Mi cuenta → Drive del estudio, exclusivo para administradores; comprobación de conexión y renovación en Google con retorno a Android. El resultado se confirma de nuevo con el backend. Preserva los permisos actuales de lectura de originales.
- Android 0.2.7, versionCode 18, mismo paquete y certificado de firma. Distribución privada por R2 y la API autenticada existentes.

## Verificación realizada

- TypeScript sin errores; 83 pruebas de backend aprobadas, incluidas renovación, rotación, carrera con otra autorización, revocación del administrador durante el retorno, cuenta equivocada y permisos.
- 69 verificaciones del cliente y 19 comprobaciones de integración workerd aprobadas. Google y Drive simulados en las pruebas locales; WebSockets, D1 y ScriptRoom reales en workerd local. Incluye conexión nativa de un capítulo pendiente antes de completar Drive.
- Compilación Android Release sin advertencias ni errores. Certificado original comprobado; arquitecturas arm64-v8a y x86_64; Android mínimo API 29; alineación ZIP y ELF de 16 KiB verificada.
- Instalación como actualización y arranque en emulador Android 15: biblioteca utilizable, proceso activo y sin crash registrado. El primer inicio notificó un timeout de espera de actividad; posteriormente la prueba confirmó la biblioteca y capturó evidencia.
- APK publicada en el canal stable privado; descarga posterior completa por API autenticada con tamaño y SHA-256 idénticos. Release `ceb2e053-17eb-44b1-a74e-d03d5386a669`.
- APK: 64.980.402 bytes; SHA-256 `d15fd2e921d2b610dc9f310e36c6ef1e22bb1b10d37c38933b79ebe083c913fd`.
- Worker final: `cbfac0bf-bdb8-41f9-894d-4de195c0f9d3`. Comprobación remota posterior de `save_script`: `guardadoDrive=true`, `alreadySaved=true`; no se duplicó la revisión.
- Evidencia local fuera de Git: `outputs/cheatguys-script/drive-hardening-*.log`, `drive-hardening-integration.txt` y `android-private-0.2.7/`.

## Límites y pendiente de Google Cloud

No se ha podido comprobar ni cambiar el estado de publicación OAuth de `infinity-brothers-script`. La integración del navegador estaba deshabilitada y Computer Use se detuvo al no poder verificar la URL de Chrome. No se modificaron configuraciones de Google Cloud ni se crearon credenciales.

Google documenta que los refresh tokens de aplicaciones externas en modo Testing que solicitan Drive caducan a los siete días. Si este proyecto continúa en Testing, estos reintentos no eliminan esa caducidad: debe revisarse su publicación y los requisitos aplicables de Google y renovar el permiso después de cambiarla. No se puede garantizar que Google nunca exija consentimiento por revocación o políticas de cuenta.

La renovación móvil real con una cuenta Google no se ejecutó en el emulador: se verificaron el callback y sus controles con identidades de prueba. No se solicitan más intervenciones nocturnas al usuario para terminar esta entrega.

Referencias: [expiración de permisos OAuth de Google](https://developers.google.com/identity/protocols/oauth2#expiration), [renovación offline en servidor](https://developers.google.com/identity/protocols/oauth2/web-server), [modos de redirección compatibles con Workers](https://developers.cloudflare.com/workers/runtime-apis/request/).
