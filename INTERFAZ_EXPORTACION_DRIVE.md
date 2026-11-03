# Opciones de interfaz, exportación y Google Drive

Propuesta 0.1 · 2 de noviembre de 2026 · Complemento del plan 0.3

## Opciones de interfaz

Las tres propuestas comparten elenco incorporado, plantillas, estadísticas, exportación y Drive. Son alternativas de composición; el color no determina las funciones. Claro/oscuro siguen disponibles en el producto final. Los contenidos de la maqueta son plantillas de demostración, sin estadísticas de guiones reales ni conexión a Drive.

| Propuesta | Composición | Ventaja | Compromiso |
|---|---|---|---|
| Estudio | Navegador de escenas a la izquierda, hoja al centro, contexto/personajes a la derecha. Identidad violeta y geometría suave. | Acceso continuo a personajes, formato y reglas al desarrollar escenas. | Reserva más espacio para herramientas; los paneles necesitan plegarse en portátiles. |
| Folio | Hoja ancha centrada, encabezado discreto y una franja de escritura; paneles bajo demanda. Neutrales cálidos y detalles violetas pequeños. | Mayor calma visual y espacio para sesiones largas de escritura. | Contexto, escenas e informes requieren abrir un panel. |
| Producción | Navegación superior por escenas, espacio de guion y zona lateral de reparto/informes/entrega. Jerarquía más compacta. | Facilita revisar participación, recorrer escenas y preparar entregas. | Mayor densidad de controles; debe conservar un modo de escritura despejado. |

Recomendación inicial: Estudio como composición principal, con concentración inspirada en Folio y una vista de revisión inspirada en Producción. Se puede elegir una sola dirección visual coherente y reutilizar las otras como modos, evitando mantener tres aplicaciones distintas.

El selector de personaje aparece junto al punto de escritura; no obliga a abrir una ficha completa. Los retratos se incorporarán solo con assets aprobados. La hoja mantiene su tipografía de guion aunque cambie la interfaz. El estado del proyecto y el estado de Drive se muestran separadamente.

## Centro de exportación

Seleccionar alcance: episodio, minisodio, escenas elegidas o temporada. Un episodio conserva su portada y numeración; un compilado de temporada es una entrega adicional y no reemplaza los archivos individuales.

| Salida | Uso | Alcance previsto |
|---|---|---|
| PDF | Lectura, impresión y producción. | Primera versión; maquetación del perfil, portada, encabezados, fuentes y glifos comprobados. |
| DOCX | Edición e intercambio en Word. | Primera versión; estilos semánticos y bloques audiovisuales preservados. |
| Paquete de proyecto | Continuar el trabajo y restaurar con personajes, reglas, IDs e historial incluido según selección. | Primera versión; formato propio versionado, validación y migración de esquema. No es un DOCX renombrado. |
| CSV de diálogos | Analizar parlamentos, palabras y escenas por personaje en una hoja de cálculo. | Primera versión; incluye guion, revisión, definición de métricas y filtros; protección de celdas contra ejecución de fórmulas al abrir. |
| Informe PDF | Reparto y diálogos de personaje, con escenas de origen. | Ampliación posterior al motor de PDF de guion. No mezcla notas internas con una entrega limpia. |
| FDX y Fountain | Intercambio con editores profesionales compatibles. | Ampliación tras pruebas de compatibilidad. Las estructuras propias de CheatGuys pueden perder semántica; se mostrará el resultado de mapeo y posibles pérdidas antes de exportar. |
| Google Docs | Copia nativa para lectura o revisión conectada. | Opcional posterior. No es el archivo maestro del programa ni garantiza maquetación idéntica a DOCX/PDF. |

Opciones: incluir portada, entregar limpio o con notas en archivo separado, preservar códigos editoriales, nombre y versión de entrega, destino local y/o Drive. El formato obligatorio del estándar no se altera por un ajuste cosmético de tema.

Cada entrega usa una instantánea fija del proyecto. PDF y DOCX identifican la misma revisión. La exportación se genera en una ubicación de trabajo y se publica al terminar; un fallo no debe reemplazar una entrega válida por un archivo incompleto. Los informes también registran su revisión y no cambian retroactivamente.

Si el guion cambia después, la entrega se marca como desactualizada hasta regenerarla. Generar archivos correctamente no equivale a aprobar su contenido narrativo.

## Integración con Drive

### Experiencia de uso

1. Elegir Conectar Google Drive. La aplicación abre el navegador para iniciar sesión y conceder acceso.
2. Mostrar cuenta conectada y seleccionar carpeta de destino. Puede estar dentro de CHEATGUYS!, con un espacio propio del programa.
3. Elegir qué respaldar: proyecto recuperable y/o entregas e informes. Las fuentes de consulta se vinculan/importan explícitamente.
4. Guardar localmente siempre; después, enviar la instantánea mediante Sincronizar ahora o el modo automático habilitado por el usuario.
5. Mostrar última versión remota verificada, elementos pendientes, incidencias y acceso a abrir la ubicación en Drive.
6. En otro equipo, conectar la misma cuenta y abrir una instantánea disponible. Recuperarla crea una copia local antes de reanudar escritura.

La cuenta conectada a este chat y la conexión de la futura aplicación son independientes. La aplicación necesitará configuración de proyecto Google Cloud, Drive API y cliente OAuth de escritorio; la prueba de login es parte del desarrollo.

Google documenta el flujo de escritorio con navegador del sistema y PKCE: [OAuth para aplicaciones de escritorio](https://developers.google.com/identity/protocols/oauth2/native-app). Se evaluará drive.file con selección explícita de archivos; ese permiso no concede automáticamente lectura de todo el contenido preexistente de CHEATGUYS! por seleccionar una carpeta. La selección/importación y el acceso al catálogo deberán probarse con archivos reales autorizados. [Permisos de Drive](https://developers.google.com/workspace/drive/api/guides/api-specific-auth).

### Organización propuesta

Dentro de una ubicación que el usuario seleccione: una carpeta por proyecto con instantáneas y entregas por revisión. El nombre y numeración de la carpeta del programa se decidirán al conectarlo; esta planificación no crea ni reorganiza carpetas existentes.

Cada instantánea tiene ID de proyecto, ID de revisión, revisión o revisiones padre, versión del esquema, fecha de creación e integridad verificable. No se identifica un archivo solamente por su nombre: Drive mantiene IDs estables. [Modelo de archivos de Drive](https://developers.google.com/workspace/drive/api/guides/about-files).

Los guiones/biblias originales se conservan como fuentes. Los proyectos editables y exportaciones del programa tienen su propia identidad. Cambiar una regla local no reescribe una biblia en Drive.

### Etapas de sincronización

Primera versión: subir instantáneas manualmente, comprobarlas, listar respaldos y restaurar. Las entregas Word/PDF pueden enviarse como una operación de entrega con manifiesto común.

Siguiente etapa: cola automática de nuevas instantáneas y detección de cambios remotos. Se agrupan cambios tras un periodo de inactividad; no se sube un paquete por cada tecla. La API de cambios permite seguir novedades con un cursor persistente; al perderlo o cambiar de cuenta debe reconstruirse el estado desde archivos accesibles. [Seguimiento de cambios](https://developers.google.com/workspace/drive/api/guides/manage-changes).

Sincronización entre equipos: avanzar automáticamente solo cuando la versión entrante descienda de la base local y no haya cambios locales divergentes. Conservar las dos ramas si ambos equipos escribieron desde una misma revisión anterior. Una fecha de modificación más reciente no demuestra que contenga todos los cambios.

Edición externa de Word/Google Docs: detectar una nueva revisión y ofrecer importar para comparar. Los bloques, IDs y modalidades pueden no sobrevivir intactos a una conversión; no se promete vuelta automática sin pérdidas. La sincronización del paquete del proyecto y la incorporación de ediciones externas son funciones distintas.

Colaboración en tiempo real: queda fuera de estas etapas; compartir una carpeta de Drive no resuelve edición simultánea de un mismo guion.

### Conflictos y fallos

Propuesta técnica: instantáneas inmutables, con revisiones padre explícitas. Cada equipo crea una revisión propia; no sustituye un único archivo maestro remoto como estrategia de sincronización. Si se detectan dos ramas, mostrar versión local y versión de Drive, sus orígenes y una comparación antes de elegir o combinar. Una combinación explícita genera una nueva revisión con ambas como antecedentes.

No se asume que leer metadata y después subir un archivo sea una operación atómica. La carga de Word/PDF se completa por partes; una entrega solo figura completa cuando ambos objetos están verificados y se ha publicado el manifiesto que los referencia. Un manifiesto incompleto nunca se marca como sincronizado.

Para cargas interrumpidas, usar cargas reanudables cuando corresponda, cola persistente y reintentos con espera progresiva. Recuperar el estado tras un cierre evita duplicar entregas: cada operación lleva un ID y reconcilia los archivos ya creados antes de reintentarlos. [Cargas de Drive](https://developers.google.com/workspace/drive/api/guides/manage-uploads).

Sin conexión: guardado local normal y cola pendiente. Cuota llena, permiso revocado, carpeta no accesible o sesión caducada: conservar trabajo y explicar el paso requerido. Una eliminación remota o pérdida de acceso no borra automáticamente el proyecto local. Desconectar cuenta detiene la cola y retira credenciales locales sin eliminar los guiones.

El historial propio del proyecto y sus copias verificadas permiten restauración. No se confía exclusivamente en que Drive conserve para siempre toda revisión binaria: sus revisiones tienen reglas de retención. [Historial de revisiones](https://developers.google.com/workspace/drive/api/guides/manage-revisions).

Los tokens se almacenan mediante protección del sistema operativo, fuera de paquetes y registros de diagnóstico. Nunca se incluyen credenciales en exportaciones. El instalador no incorpora tokens de esta sesión.

Alternativa de carpeta de Google Drive para escritorio: puede recibir exportaciones terminadas y paquetes cerrados. No se sincroniza directamente la SQLite en uso; un archivo abierto y su journal no son una instantánea recuperable garantizada. El programa genera un respaldo consistente antes de copiarlo. La conexión API es la opción propuesta para ver estado y conflictos dentro del programa.

## Estados visibles

Guardado local: Guardando / Guardado / Error de guardado.

Drive: Sin conectar / Sincronización pausada / Pendiente / Subiendo / Verificando / Al día con revisión identificada / Hay cambios en Drive / Conflicto / Acción requerida. La interfaz no confunde Guardado con Sincronizado. El estado Al día identifica el corte confirmado; no promete que otro equipo no haya generado cambios después.

Exportación: Preparando / Generando / Verificando / Lista / Falló; mostrar qué archivo falló y permitir reintentar. Los archivos incompletos no se presentan como una entrega lista.

## Pruebas de aceptación adicionales

- Generar Word/PDF e informe desde la misma revisión y comprobar contenido, medidas y glifos.
- Descargar un paquete subido, verificar integridad y restaurarlo en un entorno limpio.
- Interrumpir carga y reconectar sin perder la copia local ni duplicar operaciones.
- Crear dos versiones desde la misma base en equipos distintos y mostrar el conflicto conservando ambas.
- Probar cuota llena, pérdida de permiso, cambio de cuenta, carpeta movida/eliminada y cierre durante subida.
- Cambiar un DOCX externamente: avisar y ofrecer comparación, sin incorporarlo como canon ni reemplazar la versión local silenciosamente.
- Verificar que Word/PDF parcialmente subidos no aparezcan como pareja completa y que los enlaces indiquen archivos realmente confirmados.
