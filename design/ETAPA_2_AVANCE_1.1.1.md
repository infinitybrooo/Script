# Etapa 2 en curso — 1.1.1

## Resultado y alcance

Se amplía la administración WPF existente, manteniendo el editor, el catálogo local, la edición sin conexión y el inicio en una sola ventana. No se inició la etapa 3 ni se activaron restricciones locales.

El servidor de pruebas registra **una identidad fundadora verificada** y un administrador activo. La sesión local anterior ha caducado. El usuario confirmó que Ángel probará su acceso después. Ver un correo en Chrome no se toma como verificación: el vínculo utiliza el `sub` firmado de Google.

## Administración dentro de la aplicación

Desde Inicio → Conectar con Google, o Configuración → Cuenta y administración del estudio:

- Colaboradores: roles en español, bloqueo y reactivación. Guardar permisos revoca las sesiones de esa cuenta.
- Autorizar cuentas: correo Google exacto, rol y autorización de 30 días. Estados pendiente, aceptada, retirada y vencida. No se envían mensajes por correo.
- Permisos por proyecto: registro explícito del identificador permanente y nombre de un proyecto local; asignación o retirada de acceso para usuarios ya verificados. No sube guiones ni carátulas.
- El permiso efectivo es el menor entre el rol del estudio y la asignación del proyecto. Un lector global no puede convertirse en editor por asignarlo a una producción.
- Actividad: presentación legible de operaciones, con escritura y registro de auditoría en una misma transacción D1.
- Drive del estudio: estado, autorización independiente y exploración de carpetas mediante el servidor. La incorporación a la biblioteca y el guardado automático central siguen pendientes.

Todas las operaciones privadas comprueban la sesión y el rol en el servidor. Las rutas de acceso por proyecto también comprueban la asignación. La copia documental local aún no se bloquea ni se presenta como sincronizada.

## Drive y credenciales

Con aprobación expresa se creó el cliente web «Infinity Script — Drive del estudio (staging)» en el proyecto Google **infinity-brothers-script**, separado del cliente OAuth Windows.

- Retorno exclusivo: `https://infinity-script-api-staging.ramonhern11.workers.dev/v1/drive/oauth/callback`.
- Se validó el JSON privado con `backend/tools/prepare-drive-secrets.py`, sin imprimir valores. El secreto de cliente y la clave AES se guardaron en los secretos del Worker, nunca en el instalador o Git.
- El flujo comprueba administrador activo, estado de un solo uso, PKCE, nonce, firma Google, audiencia web, correo oficial verificado y continuidad del `sub` de la cuenta del estudio.
- El refresh token se cifra con AES-256-GCM y contexto autenticado; se almacena únicamente en D1. Access tokens y códigos se usan de forma transitoria.
- Se activa la redacción de consultas en los registros de Cloudflare para que los códigos del retorno OAuth no aparezcan en las URLs registradas.
- Acceso mínimo inicial: `drive.file`. La opción explícita para consultar originales existentes añade `drive.readonly`, que permite leer y descargar **todos** los archivos de la cuenta oficial. No se asume que seleccionar una carpeta con `drive.file` conceda acceso recursivo a sus archivos anteriores.
- El servidor no implementa todavía escritura de archivos de Drive ni modifica los Word originales. La lista remota es de solo lectura y solo está disponible para administradores.

La creación del cliente no equivale a conceder acceso a Drive. La autorización real y la exploración con la cuenta oficial deben comprobarse antes de anunciar la integración funcional. No se ha activado facturación ni una prueba gratuita.

## Infraestructura, migraciones y respaldo

Se mantiene exclusivamente Worker **infinity-script-api-staging** y D1 **infinity-script-staging**. No se utilizaron el repositorio, las rutas, los dominios ni las bases de la página pública de CheatGuys.

- `0002_invitations.sql`: autorizaciones e índices. Respaldo previo restaurado correctamente en SQLite temporal; SHA-256 `80759341EB8111FEBCD51B37ABC37E8D014E02765B3BB68E2FB701A5CEA3FF12`.
- `0003_drive_connection.sql`: desafíos OAuth y conexión cifrada. Respaldo previo restaurado correctamente; SHA-256 `8BC97345B074AC5C2C7DB307DA9FAA52A2D561F4ACB8A7E9554E923A99531B0C`.
- Ambas migraciones se probaron localmente y se aplicaron únicamente a staging. Los respaldos permanecen privados en `.wrangler/backups/`.
- Recuperación protegida: `backend/RECUPERACION_ADMINISTRATIVA.md` y `backend/tools/recover-founders.sql`. Solo restaura fundadores previamente verificados. Probada con SQLite temporal; no ejecutada contra la base remota.
- Publicación staging: versión Worker `66f432eb-d2da-4cc6-8442-95e8ac2b0b4c`, sin promoción a producción.

## Verificación

- Compilación WPF: cero errores y advertencias.
- 17 pruebas del backend: autorización por correo, caducidad y retirada, `sub` estable, identidad/no-repetición de desafíos, permisos por proyecto, revocación, protección del último administrador, atomicidad del historial, recuperación, cifrado de Drive, cuenta oficial, callback y exploración con transporte Google simulado.
- 12 comprobaciones WPF: DPAPI, ausencia y caducidad de sesión, revocación, panel de cinco secciones, envío de roles y retirada de acceso, vistas sin permisos y rechazo de destinos de autorización ajenos a Google.
- 18 comprobaciones del editor/biblioteca: una ventana inicial, pestañas, personajes separados, carátulas, creación/importación/exportación y capítulo anterior de 62 escenas con 716 parlamentos. La referencia permanece intacta.
- Capturas WPF de las secciones administrativas, con identidades ficticias marcadas como ensayo. No constituyen prueba de conexión real a Drive.
- HTTP remoto: salud 200, administración sin sesión 401 y retorno OAuth sin estado válido 400. D1 conserva una cuenta fundadora verificada; no se fabricaron sesiones ni autorizaciones de colaboradores para probar en remoto.

## Pendientes para aprobar la etapa 2

1. Prueba de Ángel y comprobación de ambas sesiones fundadoras.
2. Consentimiento real de la cuenta oficial, Drive API habilitada y prueba real de exploración.
3. Vinculación de carpeta a proyecto, reconocimiento de documentos y duplicados, importación asistida y conservación de originales.
4. Subida del editable nativo, revisiones, detección de cambios remotos, conflictos y recuperación tras errores.
5. Política de copias autorizadas sin conexión y revocaciones; activación de restricciones solo después de verificar ambos fundadores y con revisión del usuario.
6. Pruebas integrales y aprobación antes de producción o etapa 3.

Fuentes técnicas: [transacciones D1](https://developers.cloudflare.com/d1/worker-api/d1-database/), [OAuth de servidor Google](https://developers.google.com/identity/protocols/oauth2/web-server), [alcances de Drive](https://developers.google.com/workspace/drive/api/guides/api-specific-auth). Tipos y configuración contrastados con las dependencias instaladas y el esquema de Wrangler.
