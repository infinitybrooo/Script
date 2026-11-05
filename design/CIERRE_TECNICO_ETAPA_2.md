# Cierre técnico de la etapa 2 — entrega 1.2.3

Fecha: 5 de noviembre de 2026. No se inicia la etapa 3.

## Resultado

Se entrega autenticación Google, administración WPF, permisos por proyecto y almacenamiento de guiones por la API del Drive oficial. Los 82 editables de CheatGuys y sus 82 Word se publicaron y descargaron de nuevo: identidad y SHA-256 de cada CGS comprobados, estructura Word comprobada con word/document.xml. Distribución: T1 20, T2 22, T3 24, T4 16. No se modificaron los Word originales ni se borraron las copias personales anteriores.

Carpeta oficial de producción: https://drive.google.com/drive/folders/1F4ahuP3LjJCEYo_pyafxql6AQCTL0RhP

La comprobación fundadora pendiente se completó el 5 de noviembre de 2026: consulta directa de D1 confirma que Ángel Hernández y Ramón Hernández están vinculados a sus identidades Google verificadas, con rol administrator, active=1 y una sesión válida cada uno. La consulta fue de solo lectura (cero escrituras). Las restricciones locales no se activan como efecto lateral de esta comprobación. La entrega de etapa 2 queda lista para aceptación del usuario, con los límites documentados abajo.

## Funciones implementadas y módulos

- Identidad Google verificada en servidor, sesión de ocho horas, almacenamiento DPAPI local, revocación y lista de autorizados: StudioAccount.cs, StudioAccountWindow.cs y backend/src/index.ts.
- Administración de colaboradores, invitaciones, roles, permisos y actividad, protección del último administrador y recuperación operativa: backend/src/administration.ts, security.ts y tools administrativos existentes. La identidad del colaborador permanece separada de la autorización de almacenamiento.
- Proyectos, raíz de Drive, revisión de carpetas y creación reanudable: StudioProjectWizard.cs y backend/src/project-storage.ts. La cuenta oficial se mantiene en el servidor; ningún token de Drive se distribuye en el instalador.
- Publicación automática al cerrar, editable y Word con identidad estable, caché separada por proyecto y temporada: ProductionCopies.cs y ApiProduction.cs. Los proyectos locales permanecen locales. Vincular un proyecto a una raíz lista habilita su publicación por API.
- Consulta de proyectos autorizados y documentos, descarga al iniciar y actualización manual, identificación de cambios remotos y recuperación de subidas: document-sync.ts y ApiProduction.cs.
- Sincronización visible desde Inicio, reintentos y resolución de conflictos eligiendo una versión, con respaldo previo de ambas: ApiSyncWindow.cs. Las versiones abiertas no se recargan silenciosamente; una huella base obsoleta no reemplaza la remota.
- Biblioteca: 82 guiones separados de 15 materiales/variantes. Core/StudioCatalog.cs registra estado de sincronización. La skill infinity-script-production, incluida en el repositorio y actualizada localmente, señala exclusivamente el Drive oficial y distingue publicación de una descarga local.

## Arquitectura y migración

Se conserva WPF/.NET 10, Core y el formato CGS. La API Worker y D1 son exclusivos del editor; la web pública no interviene. Drive contiene parejas inmutables por DocumentId y huella. D1 apunta a la última pareja completa y conserva intentos reanudables; arrendamientos protegen publicación y creación de carpetas. Los reintentos reutilizan IDs y comprueban tamaño/MD5 de archivos parciales. El servidor valida manifiesto, permisos, límites y SHA-256; el cliente valida el esquema CGS completo al escribir y recuperar.

Migración 0005_api_documents.sql aplicada a infinity-script-staging. Respaldo previo de D1 en .wrangler/backups/before-0005.sql, SHA-256 A81F4F047DBCE34481DB0800043D4E0EC192DE005838321167A3575ED8371442. Configuración local y catálogo respaldados antes de cambiar sus destinos a caché. No se usó Drive para escritorio para confirmar publicaciones.

## Pruebas

- Compilación WPF sin errores ni advertencias.
- 103 comprobaciones del núcleo y compatibilidad documental.
- 28 pruebas del backend: identidad, permisos, sesiones, administración, subidas parciales, reanudación, identidad incorrecta, base obsoleta y descarga condicionada a hash.
- 19 comprobaciones WPF de identidad y administración.
- 9 comprobaciones de sincronización WPF: pareja CGS/Word, conservación del origen, actualización, reapertura remota, conflicto, rechazo de base obsoleta, ambas decisiones de resolución con respaldo y desconexión.
- Prueba real: 82 parejas subidas a la cuenta oficial y descargadas íntegramente mediante API. Evidencia privada en outputs/cheatguys-script/api-audit.txt. No se publican esos datos ni los guiones en Git.

## Límites, riesgos y asuntos pendientes

1. Ambos fundadores completaron el acceso; las restricciones locales permanecen desactivadas y su activación requiere una decisión explícita. El backend privado sí exige sesión activa y permisos en cada solicitud. Los archivos ya descargados son copias locales y no se borran al revocar acceso: se bloquean las operaciones futuras del servidor. No existe borrado remoto de caché ni protección DRM.
2. OAuth de Drive permanece en Testing y puede exigir renovar autorización. No se activó facturación ni se promovió el servicio a producción.
3. Sin internet se puede editar la caché y el guardado local continúa. El cierre de un guion de producción se impide si falta confirmar su pareja en Drive; queda un marcador para reintentar. No se confunde pendiente con sincronizado.
4. Límite de 5 MiB por archivo y 12 MiB por solicitud. Las revisiones completas ocupan espacio; no hay limpieza automática ni una interfaz de restauración del historial remoto. Los respaldos de resolución están en Library/SyncBackups.
5. La actualización manual omite documentos abiertos. La sincronización de fichas y carátulas, comentarios compartidos, cursores y edición simultánea no se anuncia como implementada. El rol comentarista limita permisos pero no crea todavía un sistema de comentarios.
6. Subir CGS directamente desde Work a Drive no registra el manifiesto. Para descubrimiento automático se debe publicar por la API autenticada del editor o incorporar desde el programa. La skill y su ZIP describen esta limitación.
7. El asistente conserva los originales y la raíz elegida. La publicación nativa organiza sus revisiones en Producción Script Editor; no convierte por sí sola los Word encontrados al explorar ni modifica sus originales.

## Siguiente etapa

Recomendación: aceptar la entrega instalada y comenzar, previa aprobación, un prototipo controlado de colaboración. La colaboración en tiempo real y Android requieren aprobación independiente para iniciar la etapa 3. No se instalaron dependencias nuevas para esta entrega.

## Entrega instalada y respaldo

Se instaló 1.2.3+baf9881b84a9c4f6df9f560d2ae5e2f7527c764f en C:/Users/Ramon/AppData/Local/Programs/CheatGuysScript. Inno Setup terminó con código 0, sin reiniciar Windows. EXE, ensamblado WPF y Core coinciden por SHA-256 con la publicación. La versión anterior quedó respaldada en outputs/cheatguys-script/before-1.2.3.

Se abrió la instalación mediante el escritorio con una sola ventana inicial. Mostró CheatGuys con 82 guiones y 81 personajes, estado Drive API del estudio · consulta confirmada. Inicio → Sincronización → Actualizar y reintentar pendientes volvió a consultar realmente el servicio y mostró 82 con confirmación registrada · 0 por revisar. Los nueve ensayos de sincronización y el ensayo de pareja/discubrimiento también pasaron sobre el ejecutable publicado.

Código y documentación respaldados en https://github.com/infinitybrooo/Script, commit de implementación baf9881. Registros de instalación, hashes y pruebas permanecen en la carpeta local de resultados; no contienen tokens ni se distribuyen con los guiones. El servicio desplegado continúa siendo únicamente infinity-script-api-staging; health informa sincronización de archivos activa y colaboración desactivada.

## Verificación final de fundadores

El servidor registra dos fundadores distintos verificados, ambos administradores activos y con sesión válida. Se retiró el pendiente de Ángel. No se cambiaron permisos, configuración de acceso, secretos ni la base de datos durante esta comprobación. La etapa 3 continúa sin iniciar.
