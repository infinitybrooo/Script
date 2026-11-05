# Editor nativo compartido y perfil — 1.3.1

La colaboración deja de ofrecerse como ventana de laboratorio. Se conecta desde el perfil del guion abierto y actúa sobre el mismo modelo WPF usado por escritura continua, bloques, escenas y exportación. La opción lateral de ensayo se retiró; su código queda para pruebas anteriores.

## Uso

Arriba a la derecha aparece el perfil. Mi perfil muestra nombre Google verificado, foto cuando está disponible, cargo editable, rol global y permisos del servidor. El cargo no cambia los permisos. La foto procede exclusivamente del JWT de Google validado por el servidor, se conserva en user_profiles y se carga con límite de tamaño; las sesiones anteriores a esta actualización la obtendrán al volver a iniciar. Sin foto o conexión aparecen iniciales. Se verificó el perfil real de Ángel como Administrador con cuatro permisos; no se inventó una foto.

Guion e historial → Conectar este guion conecta por WSS al identificador ProjectId/DocumentId registrado en Drive. La insignia Compartido muestra participantes y abre el mismo panel. El guion debe estar publicado previamente. La conexión es explícita por documento; no inicia automáticamente una sesión sobre los 82 archivos.

Las ediciones se traducen a elementos con IDs permanentes: bloques completos, encabezados, datos de guion y orden de escenas/bloques. Se preservan tipo, personaje, modalidad, acotación, HUD y estilos. Cada lote compara revisiones antes de aplicarse. Una base obsoleta conserva el borrador local y muestra conflicto. Usar versión compartida o Proponer mi versión local requieren una elección visible y generan un respaldo local previo.

El historial muestra autor verificado, fecha y antes/después legibles. Comentarios y notas se vinculan al ID de un cambio del mismo guion; el autor lo fija el servidor. Administrador/editor pueden editar, comentarista puede comentar y agregar notas, lector solo lee, limitados además por permisos de proyecto. El panel muestra los últimos 100 eventos; la base conserva los anteriores. No reconstruye retrospectivamente la autoría de archivos importados o cambios anteriores a la conexión.

## Integridad y almacenamiento

SharedScript conserva el modelo semántico y se comprobó ida/vuelta. No sincroniza imágenes/fichas de personaje ni otros datos de biblioteca. Los cambios confirmados se incorporan al documento de la pestaña y siguen el guardado local y la exportación actuales. Al recibir cambios ajenos se limpia el deshacer anterior para impedir que revierta una versión ajena; no se anuncia como deshacer CRDT.

Cada guion usa ScriptRoom SQLite independiente en el Worker del editor. Persistencia por elementos, recibos idempotentes, historial y comentarios; los permisos y vigencia de sesión se verifican al recibir y emitir mensajes. No hay tokens en URL ni autoría proporcionada por el cliente. El cliente valida el CGS al aplicar el estado recibido y conserva la copia local si falla. Reconectar requiere pulsar Conectar este guion; las operaciones pendientes y sus bases se guardan junto a la caché como .live.json. Los respaldos están en Library/CollaborationBackups.

El cierre espera a confirmar las operaciones colaborativas y luego usa la pareja CGS/Word de Drive API de fase 2. Drive continúa verificando su hash base: si otro equipo ya publicó una revisión distinta, aparece el conflicto de archivos existente en Sincronización, que requiere revisión. No hay publicación central coordinada de Drive ni edición CRDT carácter por carácter; la prueba simultánea y el cierre cruzado con dos cuentas siguen pendientes.

Límites de montaje: 12 conexiones por guion, mensajes de hasta 5 millones de caracteres, 5.000 elementos iniciales, 60.000 caracteres por elemento y 500 elementos modificados por lote. No son cursores remotos ni un editor Android. El modo local/independiente continúa disponible y no publica datos de presencia.

## Migración y pruebas

0006_profiles.sql añade únicamente user_profiles. Backup D1 previo: .wrangler/backups/before-0006.sql; SHA-256 9CBDD473EFA30D3A520F3EF97C90393A9EA18429AA0D2111278678E0867AEDD7. Nueva clase Durable Object SQLite ScriptRoom en el servicio aislado existente; la página pública no se modifica. No se activó facturación ni se instalaron dependencias.

Compilación WPF sin errores/advertencias, 103 pruebas Core, 33 backend, 19 identidad WPF y 9 sincronización de fase 2. Cinco comprobaciones sobre el editor WPF real y un único usuario local de ensayo: conexión con su documento, edición confirmada conservando identidad, comentario y nota con autor, modelo semántico intacto y perfil con permisos del servidor. Capturas reales en outputs/cheatguys-script/native-verification-final. Se verificó además el perfil Google real de Ángel contra el backend desplegado, sin editar un guion real.

Archivos principales: app/NativeCollaboration.cs, ProfilePanel.cs, Core/SharedScript.cs, NativeCollaborationVerification.cs, MainWindow.xaml y los puntos de edición/cierre; backend/src/script-room.ts, script-model.ts, profiles.ts, index.ts, worker.ts y migración 0006. Las pruebas simultáneas con Ramón/Ángel quedan aplazadas por instrucción del usuario. Android continúa pendiente.

## Entrega y punto pendiente

Código y documentación respaldados en GitHub, implementación 6d653a7. Instalador generado: outputs/cheatguys-script/Installer/Infinity-Brothers-Script-Editor-1.3.1-Setup.exe (50.084.920 bytes).

La revisión automática de aprobación rechazó ejecutar el instalador con «blocked by policy», sin motivo adicional. No se intentó otro mecanismo para eludirlo. Se verificó de solo lectura que la instalación actual sigue en 1.3.0+1cf331c; por tanto NO se declara instalada 1.3.1. La integración nativa está compilada y el backend desplegado, pero la actualización local del programa queda pendiente de ejecutar el instalador autorizado por el usuario. También siguen pendientes la foto en cuentas con sesión anterior (siguiente inicio Google), la prueba simultánea aplazada y Android.

## Actualización instalada posteriormente

El 5 de noviembre de 2026 el usuario pidió reintentar la instalación. El instalador automático terminó con código 0 y la PC pasó a 1.3.1+6d653a7a29873abe49b41f18df112d9f382a9c9d. Los hashes del EXE, DLL WPF y Core coinciden con la publicación. El bloqueo anterior queda resuelto; las observaciones previas se conservan como historial. El instalador y su SHA-256 están disponibles desde el README del repositorio privado.

## Perfil Google comprobado tras la actualización

Ramón completó personalmente el inicio con Google en la instalación 1.3.1. El servidor devolvió su identidad como Administrador, cuatro permisos y la URL de foto verificada. Se abrió el perfil de la ventana principal y se observaron su foto, nombre, rol y permisos reales. No se cambió su cargo ni se inició una prueba simultánea. El perfil quedó visible para revisión del usuario.

## Prueba simultánea posterior

La prueba con Ramón y Ángel ya se realizó y se documenta en PRUEBA_SIMULTANEA_WINDOWS_1.3.2.md. Se corrigió el falso conflicto del segundo cierre y se comprobó la reapertura. Las menciones anteriores a «pendiente» describen el estado de 1.3.1 previo a esa prueba.
