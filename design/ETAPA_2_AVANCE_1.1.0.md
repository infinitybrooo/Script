# Etapa 2 en curso — 1.1.0

## Separación de infraestructura

- Código y Wrangler propios: `backend/`, dentro del repositorio `infinitybrooo/Script`.
- Worker de pruebas: `infinity-script-api-staging`.
- API: `https://infinity-script-api-staging.ramonhern11.workers.dev`.
- D1 nueva: `infinity-script-staging`, ID `b2c4a5d0-15d0-4aed-8252-dadfa9c7f7a1`.
- Sin rutas, dominios, bindings ni bases de la página pública de CheatGuys.
- No se activaron planes de pago ni facturación de Google. La publicación es staging, no producción.
- Se exportó la base nueva antes de aplicar el esquema. SHA-256 del respaldo previo: `309D1516F5D4F4F792B17106F7B761312F848C634E3028D70E6EB8ED39DF7398`. El archivo de respaldo permanece local y fuera de Git.

## Inicio y biblioteca

Se conserva una sola ventana principal. El inicio incorpora iconos, jerarquía visual, acciones grandes en el área central, búsqueda y tarjetas de proyectos con carátulas. Las imágenes se cargan desde un archivo elegido por el usuario, se reducen y guardan en el catálogo del proyecto; se pueden sustituir o quitar. No se asigna una carátula de producción automáticamente.

Las fichas y documentos siguen separados por proyecto. Se preservan los modos de edición, pestañas y exportaciones. El trabajo local continúa disponible mientras se prepara la identidad central.

## Identidad y administración

- Proyecto Google separado: `infinity-brothers-script`.
- Cliente OAuth Windows creado con autorización expresa del usuario.
- La configuración se importó mediante código de la aplicación a almacenamiento protegido DPAPI, fuera de guiones y Git. No se incluyen secretos de cliente ni tokens en el repositorio.
- Ventana WPF: Inicio → Conectar con Google, o Configuración → Cuenta y administración del estudio.
- Flujo nativo en navegador con PKCE, estado aleatorio, retorno loopback y nonce del servidor.
- El servidor verifica firma Google, audiencia, emisor, vigencia, correo verificado y desafío de un solo uso antes de emitir una sesión propia.
- Sesiones opacas, hashes en D1, revocación y caducidad.
- Panel WPF para usuarios existentes, roles, bloqueo y actividad; toda operación se vuelve a validar en el servidor.
- Ambos candidatos fundadores se provisionaron con un comando administrativo protegido, no mediante una ruta pública. Sus correos no están en las migraciones o configuración versionada.
- Protección del último administrador activo mediante triggers SQL.

La implementación no declara cuentas verificadas por verlas en el navegador. Falta probar sus ingresos reales. `ENFORCE_ACCESS=false` conserva el editor local utilizable; no permite acceso anónimo a la API privada.

## Comprobaciones realizadas

- 96 pruebas del núcleo .NET aprobadas, incluidas carátulas independientes, rechazo de datos inválidos y conservación de documentos.
- 18 comprobaciones funcionales WPF aprobadas, incluidas carátula real, una ventana, biblioteca/editor y guion anterior de 62 escenas y 716 parlamentos.
- 6 comprobaciones de identidad WPF con almacén temporal y transporte simulado: ausencia de sesión, cliente incorrecto, DPAPI, identidad procedente del servidor, revocación y caducidad.
- 7 pruebas del backend aprobadas; incluyen roles, dos fundadores distintos, límites de petición, tokens aleatorios y protección SQL del último administrador.
- TypeScript y empaquetado Wrangler correctos.
- Migración probada localmente y aplicada a la D1 nueva, con tablas verificadas después.
- Prueba HTTP remota: salud correcta, desafío válido, identidad de ensayo inválida rechazada con 401 y administración sin sesión rechazada con 401.

Estas pruebas no sustituyen el ingreso real de ambos fundadores ni una prueba real de Drive.

## Pendientes para completar la etapa 2

1. Verificar a Ramón y Ángel con sus cuentas reales, sin solicitar contraseñas en el chat.
2. Completar invitaciones, permisos por proyecto y recuperación administrativa.
3. Autorizar la cuenta oficial de Drive en el servidor con los permisos mínimos revisados; la sesión de identidad de un colaborador no sustituye esa autorización.
4. Asistente de carpeta, exploración de documentos, subida automática, versionado, conflictos y recuperación.
5. Política de edición sin conexión y revocaciones.
6. Pruebas integrales y revisión antes de activar restricciones o promover el backend a producción.

No se inició la etapa 3. No se anuncia colaboración en tiempo real, sincronización completa ni Android.
