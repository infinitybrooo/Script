# Fase 3 — prototipo de colaboración Windows 1.3.0

Estado: primer prototipo implementado y probado; prueba de aceptación con dos cuentas Google distintas pendiente. Android no iniciado. No se declara terminada la fase 3.

## Implementación

La opción Inicio → Colaboración · ensayo abre ventanas WPF independientes conectadas por WSS al Worker privado del editor. Una sala Durable Object SQLite conserva los bloques de ensayo, revisiones y recibos de operaciones. No importa ni publica documentos de producción y no utiliza Drive como motor de operaciones. Los 82 guiones permanecen en su flujo de fase 2.

El servidor coordina operaciones sobre bloques independientes. Dos clientes pueden modificar bloques distintos; si cambian el mismo bloque con la misma base, uno recibe conflicto y conserva su borrador. Se puede consultar la versión confirmada, continuar con ella (con respaldo del borrador) o reenviar explícitamente el texto local. Cada operación tiene ID persistido; repetirla tras perder el acuse no duplica cambios. Se limitan la sala a ocho conexiones, el texto a 12.000 caracteres por bloque y el historial del prototipo a 1.000 operaciones por sala.

La presencia muestra nombres verificados del servidor. El handshake exige una sesión del estudio y rol administrador; los mensajes y sus destinatarios vuelven a comprobar sesión y rol, incluida revocación. No hay tokens en URLs, mensajes de presencia ni registros. Los usuarios de ensayo se sembraron únicamente en D1 LOCAL, no en D1 remoto. No existe ruta pública de autenticación simulada.

Los borradores, sus bases y operaciones pendientes se guardan por usuario y sala; sobreviven al cierre. Reconectar reutiliza operaciones pendientes. Los conflictos no se resuelven mediante reemplazos automáticos. La ventana conserva su identidad al abrirse, por lo que se puede cambiar de cuenta en la ventana principal y abrir otra sala sin reutilizar la identidad de la primera.

## Alcance y límites

Es una prueba de coordinación optimista por bloque, NO CRDT ni edición conjunta carácter por carácter. No hay cursores o selecciones remotas, reordenación/creación colaborativa de escenas, deshacer compartido ni puente con el editor de producción. La sala contiene solo acción y diálogo de ensayo sin canon. Los borradores locales son archivos del usuario de Windows; dos instancias con la misma cuenta y sala comparten su ruta, por lo que el ensayo de uso debe utilizar cuentas distintas. La reconexión se solicita con el botón correspondiente.

Se evaluaron WebSockets con Durable Objects y la alternativa de integrar Yjs a WPF. Se reutiliza .NET ClientWebSocket sin dependencias adicionales para probar transporte, permisos y persistencia antes de adaptar el modelo semántico completo. Un puente Yjs/CRDT sigue siendo una evaluación posterior, no se simula su presencia con bloqueos.

## Pruebas y evidencia

- Compilación WPF sin errores ni advertencias, 103 comprobaciones del núcleo y 31 pruebas backend correctas.
- Seis comprobaciones con dos clientes .NET y Worker/Durable Object local: presencia, convergencia por bloques y Unicode, conflicto, reintento idempotente, sesión inválida y dos ventanas WPF que recuperan la revisión confirmada.
- Prueba REAL de WPF → WSS → Durable Object desplegado con Google: Ángel Hernández, administrator, presencia confirmada. No se presenta como prueba de dos cuentas.
- Capturas reales en outputs/cheatguys-script/collaboration-second/autor-a.png y autor-b.png; captura remota Google en collaboration-official/google-real.png. Resultados y capturas se compartieron en el chat. Primera captura anterior sin conexión fue sustituida como evidencia de conexión por capturas comprobadas con estado recibido.
- Regresión del guardado/sincronización de fase 2 ejecutada aparte; sus resultados permanecen en collab-sync-regression/sync-checks.txt.

## Archivos

app/CollaborationLab.cs, CollaborationVerification.cs, StudioAccount.cs, StudioLibraryWindow.cs y MainWindow.xaml.cs. backend/src/collaboration-model.ts, collaboration-room.ts, worker.ts e index.ts; backend/tests/collaboration.test.ts. Wrangler añade únicamente COLLAB_LAB y la migración Durable Object SQLite collaboration-lab-v1 en el servicio independiente existente. No se migraron tablas de D1 remoto ni se modificó la página pública. No se activó facturación. Workers Free admite Durable Objects SQLite; no se cambió el plan.

## Punto seguro e intervención pendiente

La prueba final requiere dos identidades Google reales en la misma sala, no dos sesiones de ensayo ni dos conexiones de Ángel. La sesión disponible en esta PC es la de Ángel. No se extraen sesiones anteriores ni se suplanta a Ramón.

Cuando Ramón pueda participar: abrir Colaboración · ensayo con Ángel; mantener esa ventana abierta; en la ventana principal, Cuenta del estudio → Opciones → Usar otra cuenta Google, completar personalmente el ingreso con Ramón y abrir otra ventana Colaboración · ensayo. Ambas usan la sala fija del laboratorio. Comprobar presencia de ambos, cambios en bloques distintos, conflicto al coincidir y reconexión. No introducir contraseñas ni códigos en el chat.

Si Ramón dispone de otro Windows, puede instalar la misma versión e ingresar allí con su cuenta para la prueba. Hasta tener ambas identidades conectadas y comprobar esos casos, no se habilita la colaboración sobre guiones reales ni se comienza Android.

## Entrega instalada

Instalada 1.3.0+1cf331c8a1ce556305b81138109e65b067242ebd con instalador, salida 0 y hashes coincidentes de EXE/WPF/Core. El ejecutable instalado volvió a conectar realmente a WSS con Ángel, recuperó los bloques del Durable Object y generó captura en collaboration-installed/google-real.png. El editor quedó cerrado normalmente al finalizar la comprobación. Código de implementación respaldado en GitHub: 1cf331c. La regresión de fase 2 terminó con nueve comprobaciones correctas. No se afirma aún aceptación de dos cuentas ni colaboración de producción.

## Actualización 1.3.1

La integración vigente está dentro del editor de guiones, con perfil, permisos, historial y comentarios. Sustituye el acceso de laboratorio descrito arriba. Véase [Editor nativo compartido](EDITOR_NATIVO_COMPARTIDO_1.3.1.md). La prueba simultánea se aplazó expresamente por el usuario.
