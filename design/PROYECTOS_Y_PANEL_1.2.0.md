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
- 16 comprobaciones WPF, incluidas navegación del asistente, destinos editables, revisión sin creación y confirmación con la misma identidad.
- 18 comprobaciones de regresión de biblioteca/editor. Capítulo de referencia: 62 escenas, 716 parlamentos, fuente intacta.
- Compilación sin errores ni advertencias y empaquetado de Worker validado.

La prueba real de creación/vinculación y la instalación se documentarán después de ejecutarlas; las pruebas simuladas no se presentan como prueba de escrituras reales en Drive.

Referencias: [carpetas de Drive](https://developers.google.com/workspace/drive/api/guides/folder), [IDs previos e idempotencia](https://developers.google.com/workspace/drive/api/guides/create-file), [límites Workers](https://developers.cloudflare.com/workers/platform/limits/).
