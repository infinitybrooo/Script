# Proyectos del estudio y panel — 1.2.0

Fecha: 4 de noviembre de 2026. Continuación de la etapa 2; Ángel verificará su cuenta después. No se activa ninguna restricción local ni se inicia la etapa 3.

## Panel

Navegación lateral con iconos Fluent existentes en WPF-UI: Resumen, Proyectos, Colaboradores, Autorizaciones, Drive del estudio y Actividad. El resumen muestra las acciones principales, conteos del estudio y la producción principal. La cuenta aparece al pie y la configuración OAuth queda en Opciones. No se añaden dependencias.

## Proyectos y carpetas

Desde Resumen o Proyectos → Nuevo proyecto del estudio:

1. Nombre e identidad permanente de la producción.
2. Elegir ubicación de Drive con un selector de carpetas. Crear carpeta nueva o reutilizar una existente. Editar, desactivar y añadir subcarpetas; admite rutas anidadas de hasta cuatro niveles.
3. Revisar la estructura, distinguiendo «Se reutiliza» y «Se creará».
4. Confirmar para registrar el proyecto y crear únicamente las carpetas revisadas.

Los destinos sugeridos son Guiones, Personajes, Referencias, Exportaciones y Respaldos. Cada uno mantiene una clave estable aunque cambie su ruta. Las carpetas desmarcadas permanecen en Drive. No se mueven documentos ni se convierten originales.

CheatGuys! se incorpora como proyecto local inicial, con su elenco y una identidad estable. Al abrir el panel con una sesión administrativa y Drive conectado, se registra el mismo proyecto del estudio y se vincula a **CHEATGUYS!**, la carpeta existente en Mi unidad. Se reconocen las carpetas actuales de Guiones cinematográficos, Fuentes y biblias, Control editorial y Planos y escenarios, si existen y son inequívocas. La inicialización es repetible y no crea otra raíz.

La biblioteca local adopta los registros del estudio conservando personajes, imágenes, colores y DocumentId. No sustituye un proyecto local de igual nombre pero diferente identidad. Los nuevos proyectos independientes empiezan con elenco vacío.

## Resistencia a errores

- El servidor vuelve a comprobar rol de administrador en cada operación. La ausencia de la segunda identidad fundadora no bloquea la configuración autorizada del estudio.
- La revisión se guarda en D1 y la confirmación usa esa revisión; no acepta una lista de operaciones arbitraria del cliente.
- Exclusión de ejecuciones simultáneas por proyecto, raíz única y nombres inequívocos.
- IDs de Drive generados antes de crear carpetas, guardados en un registro persistente. Tras perder una respuesta se comprueba ese mismo ID; no se crea otra carpeta por reintentar.
- Confirmaciones divididas en grupos de tres carpetas para mantener acotados los subrequests. El cliente continúa y muestra progreso hasta terminar.
- Los proyectos incompletos quedan visibles y ofrecen Reanudar configuración. Los archivos creados no se borran como compensación automática.
- Si cambian los nombres o las ubicaciones revisadas, se solicita otra revisión.

## Almacenamiento y migración

`0004_project_storage.sql` añade clave de sistema, raíz y estado del proyecto, planes, exclusión temporal, registro de carpetas y destinos. Solo se aplica a `infinity-script-staging`, con respaldo previo privado y restauración temporal comprobada.

SHA-256 del respaldo previo: `667B6039A6911E6A2D2A3667AD4E863A679C5ACE19D9098778B9DBC4CF7B9F3A`.

El formato del guion y sus esquemas anteriores no cambian. Configurar almacenamiento **no anuncia sincronización automática de guiones**: los editables continúan guardándose localmente mientras se completa ese trabajo de la etapa 2.

## Pruebas

- 99 comprobaciones del núcleo, incluidas inicialización única de CheatGuys y conservación de personajes/documentos al vincular Drive.
- 24 pruebas del backend, con Google simulado y SQLite real: carpetas nuevas/anidadas, reutilización, cambios de revisión, límites, respuestas perdidas, reanudación, permisos, nombres y raíces en conflicto.
- 19 comprobaciones WPF, incluidas navegación del asistente, destinos editables, revisión sin creación, confirmación con la misma identidad, selección válida al pasar de invitado a administrador y reutilización exclusiva de la raíz de proyectos vinculados.
- 18 comprobaciones de regresión de biblioteca/editor. Capítulo de referencia: 62 escenas, 716 parlamentos, fuente intacta.
- Compilación sin errores ni advertencias y empaquetado de Worker validado.

La prueba real detectó una llamada a `fetch` con receptor incorrecto en el runtime de Workers, una sección vacía al cambiar de invitado a administrador y dos opciones de carpeta seleccionadas antes de montar el asistente. Se corrigieron los problemas y se amplió la regresión. La interfaz conserva texto legible en los selectores del tema oscuro y evita reconstruir Inicio cuando la aplicación ya se está cerrando.

## Comprobación real e instalación

- Versión instalada: **1.2.0+b10df27202fdd545b910601c34ee1e82f61e6e31**. Instalador finalizó con código 0. EXE, DLL de interfaz y DLL del núcleo coinciden por SHA-256 con la publicación.
- Backend independiente desplegado: `143ee396-460c-48c3-be9d-318aad503c03`. No se modificó la web pública.
- Inicio habitual de Ramón con Google completado desde Chrome. No se volvió a pedir ni ampliar el consentimiento de Drive.
- Registro real de CheatGuys!: proyecto `c4ea7001-11f1-4111-8111-000000000001`, proveedor `GoogleDrive`, estado `ready`, raíz `CHEATGUYS!` y cuatro destinos actuales. Consulta de D1 comprobada sin consultar credenciales.
- Asistente real completado sobre esa estructura: «5 carpetas existentes · 0 por crear» (incluye la raíz). Confirmación en dos lotes, plan completado con cinco pasos y retorno a Proyectos. Se conserva un solo proyecto.
- Selector de Drive probado desde Nuevo proyecto: navegación Mi unidad → CHEATGUYS! y sus cuatro subcarpetas. La prueba de proyecto nuevo se canceló sin crear otra producción.
- Al reabrir la instalación, Inicio conserva el proyecto con **81 personajes** y muestra «Drive vinculado · editables locales».
- Actualización repetida con el asistente abierto para comprobar la corrección de cierre: código 0 y cierre de las ventanas sin aviso de error ni finalización forzada.
- Evidencia fuera del repositorio: `outputs/cheatguys-script/stage2-projects-live/installation.txt`, `database-metadata.json` y capturas. Ensayos WPF finales: `stage2-projects-ui-shutdown/identity-checks.txt`.

La creación de nuevas carpetas está implementada y probada con Google simulado; estas pruebas no se presentan como escrituras reales. El alta real de CheatGuys reutilizó su estructura existente, sin duplicar raíces ni modificar los originales. La sincronización automática de guiones continúa pendiente. El primer acceso de Ángel se mantiene aplazado.

Referencias: [carpetas de Drive](https://developers.google.com/workspace/drive/api/guides/folder), [IDs previos e idempotencia](https://developers.google.com/workspace/drive/api/guides/create-file), [límites Workers](https://developers.cloudflare.com/workers/platform/limits/).
