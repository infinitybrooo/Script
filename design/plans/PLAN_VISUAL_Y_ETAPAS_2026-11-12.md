# Infinity Script — Plan visual y etapas de producción

Fecha: 12 de noviembre de 2026. Estado: planificación, sin implementar ni activar permisos nuevos. Base revisada: Windows 1.5.0 / Android 0.3.0, commit 2bdf993. Las instrucciones de Ramón sobre las cuatro etapas son requisitos; las soluciones técnicas y visuales siguientes son propuestas para implementarlos.

## 1. Objetivo y límites
Que escribir, revisar y entregar un capítulo sea un flujo claro, con autoridad administrativa verificable. Reutilizar WPF, MAUI, Core, Client, Worker, Durable Objects, D1, Drive por API y distribución privada R2. No reescribir la aplicación. No cambiar el logo del estudio, los IDs permanentes ni las categorías Episodio/Minisodio/Especial/Película.

**Etapa de producción** no es temporada, categoría del documento, versión de archivo ni estado de sincronización. Una ficha puede decir «T02 · E12 · Preliminar» y simultáneamente «Cambios locales pendientes». La etapa no prueba que Drive recibió el último texto.

## 2. Reglas aprobadas por el usuario
| Etapa | Quién edita | Resto del equipo con acceso al proyecto | Intención |
| --- | --- | --- | --- |
| Borrador | Administradores y usuarios con permisos de edición vigentes | Lectura/comentarios según sus permisos base | Escritura y cambios amplios |
| Revisión | Los mismos editores que en Borrador | Igual que Borrador | Ajustes pequeños, continuidad y cuidado editorial |
| Preliminar | Administradores y editores asignados expresamente al capítulo | Lectura y comentarios | Revisión controlada antes de entrega |
| Final | Solo administradores | Solo lectura; sin nuevos comentarios ni notas | Entrega limpia al equipo de producción |

En Preliminar se sigue expresamente «para los demás, lectura y comentarios»: los miembros del proyecto que normalmente solo leen podrán comentar en esa etapa. Esto requiere modificar la política actual; no asumir que `canComment(reader)` ya lo permite. No concede acceso a personas ajenas al proyecto. En Final se conserva la lectura del historial existente donde ya esté autorizada; no se permite añadir anotaciones a los demás roles. Administración puede conservar notas internas, siempre fuera de la entrega.

Revisión orienta el trabajo, pero no prohíbe técnicamente cambiar una escena grande: el usuario pidió conservar el acceso. No establecer límites de caracteres ni convertir una recomendación editorial en una restricción oculta.

Solo administración cambia la etapa, hacia delante o hacia atrás. Un editor puede solicitar un cambio, incluso cuando la etapa actual ya no le permite editar; una solicitud nunca cambia permisos ni etapa por sí sola. Administración decide y queda registrada su decisión.

## 3. Flujo de solicitud y aprobación
1. El editor abre la insignia de etapa → «Solicitar cambio de etapa»; ve la etapa actual y el capítulo exacto.
2. Elige destino, explica el motivo y opcionalmente adjunta una nota editorial. La petición identifica usuario verificado, documentId, revisión y versión de flujo actuales, fecha y requestId UUID.
3. El servidor registra una petición pendiente e idempotente; agrupa reintentos del mismo requestId sin duplicarlos. Evitar solicitudes repetidas del mismo usuario para el mismo destino mientras exista una pendiente equivalente.
4. Administración consulta una bandeja dentro del programa: pendientes, atendidas y solicitudes que necesitan revisar una versión nueva. Filtros por producción, temporada y capítulo; sin correos automáticos ni servicios nuevos.
5. El administrador abre el guion y sus pendientes, puede aprobar, rechazar con motivo o elegir otra etapa mediante una acción administrativa independiente. Asignar editores es una decisión explícita por capítulo.
6. La aprobación compara la revisión y workflowVersion vigentes. Si cambiaron, se pide revisar la versión actual; no se aprueba ciegamente una petición antigua. La decisión final es siempre administrativa, sin votación ni aprobación automática por tiempo.
7. Se actualizan etapa, asignaciones y permisos efectivos y se añade el evento al historial. Se avisa a clientes conectados. Peticiones anteriores incompatibles quedan superadas, sin borrarlas.

Estados de petición propuestos: pendiente, aprobada, rechazada, cancelada por el solicitante y superada por otra decisión. El editor consulta sus solicitudes; administración consulta la bandeja completa. No hacer públicos motivos internos ni modificar permisos de Drive para aplicar una etapa.

## 4. Pantallas de producción
**Windows:** sección «Producción» en la navegación. Tablero Borrador / Revisión / Preliminar / Final con conteos reales; alternativa de lista para bibliotecas grandes. Tarjetas con código T/E, título, etapa escrita, editores asignados y pendientes. Arrastrar no cambia una etapa silenciosamente: abre la acción de administración o la solicitud, según el usuario.

**Teléfono:** filtros de etapa en chips y lista de capítulos; no comprimir cuatro columnas. Al entrar al capítulo, insignia persistente de etapa y acción «Ver permisos». Administración obtiene una hoja de aprobación con información breve y acceso al texto antes de decidir. **Tablet:** lista lateral y detalle/guion; tablero solo cuando el ancho sea suficiente.

**Editor:** junto al título, etapa y capacidad efectiva: «Puedes editar», «Lectura y comentarios» o «Solo lectura». Separar ese dato de «Local / Estudio / Drive». Si está bloqueado, explicar la razón y ofrecer solicitar cambio de etapa cuando corresponda. No mostrar un botón de edición que acaba en un error genérico.

**Administración:** transición directa, asignación de editores, bandeja de solicitudes y auditoría. Mostrar qué usuarios conservarán o perderán edición antes de confirmar un cambio sensible. No pedir confirmaciones repetidas después de una misma decisión válida.

## 5. Plan de mejora visual
### A. Inicio y biblioteca
- Una acción dominante: continuar el último guion; debajo, producciones con carátula y acceso a capítulos, personajes y apoyo.
- Título legible, código de episodio y etapa escaneables; carátula proporcional, sin estirar ni usar el logo como portada de una producción.
- Búsqueda por título/código y filtros de temporada, categoría y etapa. Mantener la búsqueda al volver del editor.
- Invitado: archivos locales y acceso a cuenta; ninguna tarjeta de producción restringida por caché de otra sesión.
- Pendientes de Drive agrupados y con siguiente acción. Ningún punto verde sin recibo real.

### B. Editor y herramientas
- Mantener la página y el bloque activo como foco; tipo, personaje, modalidad y acotación próximos a la escritura. Herramientas generales en un panel contextual agrupado: Escribir / Escenas / Revisar / Entregar.
- En Windows, paneles plegables y atajos visibles, sin convertir la barra en varias filas de formularios. En teléfono, herramientas sobre el teclado y zonas de toque de al menos 48 dp; probar que no resten demasiado espacio al texto.
- Conservar scroll, cursor, composición IME, selección y agrupación de deshacer al abrir paneles o recibir cambios. No animar ni reconstruir el texto durante una pulsación.
- Rehacer, eliminar bloque y fusionar escenas deben tener ubicación consistente y recuperación. Un estado de solo lectura conserva las herramientas de consulta y desactiva solo la edición.
- Simplificar mensajes: resultado normal en indicador; diálogo solo para decisión o posible pérdida. Mantener error concreto y vía de recuperación.

### C. Personajes
- Orden inicial: voz, personalidad y cómo actúa en escena. Después relaciones, apariencia y datos administrativos.
- Encabezado con imagen proporcionada, nombre de diálogo, jerarquía y color RGB; espacio útil en lugar de un gran hueco de imagen vacío.
- Selector de temporada para referencias aplicables, distinto de la etapa de producción del guion. Fuente/canon y datos de trabajo claramente separados.
- Ficha breve junto al editor, con acceso a referencia completa y edición. No bloquear la escritura para consultar una voz.
- Búsqueda, agrupación por tipo, favoritos y elenco usado; respetar IDs y alias, sin duplicar un personaje por V.O./O.S.

### D. Comparación y revisión
- Mantener decisiones visibles por bloque y acciones fijas; vista breve y expansión del texto/base anterior bajo demanda.
- Ubicación por escena/bloque, progreso de elecciones y aviso cuando la comparación quede obsoleta.
- En tablet/Windows, dos versiones lado a lado; en teléfono, una secuencia vertical con lectura clara. Nunca truncar texto sin acceso a leerlo completo.
- Separar anotación sobre un cambio de edición del texto. Los comentarios no deben aparecer como parlamentos ni en la entrega final.

### E. Iconos y marca
- Conservar el logo aprobado, su personaje, silueta y colores. Solo adaptar margen, escala y tamaños al destino; no redibujarlo como un logo nuevo.
- Inventario de usos: título/menú 16–24 px, navegación 24–36, instalación/atajo ICO 16/24/32/48/64/128/256, launcher Android adaptativo por densidad y splash separado. Usar fuentes maestras, no ampliar un PNG pequeño.
- Verificar el logo en tareas, menú Inicio, instalador, launcher con máscara circular y pantalla de carga. Ningún recorte del rostro ni contorno agregado sin necesidad.
- Fluent en WPF y Lucide empaquetado en Android. Mismo significado por acción, etiquetas accesibles y nombres consistentes. Etapas sugeridas: lápiz, lupa, lista de revisión y documento aprobado/candado. Siempre acompañarlas con «Borrador», etc.; el icono no sustituye el texto.

### F. Animaciones
- Propuesta: feedback 100–150 ms; paneles 160–220 ms; cambio de página 180–240 ms. Son rangos de diseño a validar, no tiempos artificiales de espera.
- Opacidad y desplazamiento breve; evitar animar alturas de escenas largas o modificar el scroll del editor. El contador de guardado cambia con el estado real, sin celebraciones que sugieran un envío aún pendiente.
- Splash en la única ventana de arranque, ligado a inicialización real; reutilizar marca sin duración mínima forzada.
- Respetar movimiento reducido y ofrecer desactivación. Sin destellos, bucles decorativos permanentes ni movimientos sobre texto en edición.

### G. Accesibilidad y adaptación
- Contraste, foco visible, ruta de teclado, narrador/TalkBack, escalado de fuentes y objetivos táctiles. No comunicar etapa, error o selección solo por color.
- Windows a 100/150/200 %, ventana estrecha, monitor secundario. Android con teclado abierto/cerrado, rotación, pantalla pequeña y tablet; probar Poco X7, Moto G75 y Tab S6 Lite cuando haya acceso físico.
- Cada cambio visual debe tener captura antes/después y un recorrido real: abrir capítulo, escribir diálogo O.S., consultar ficha, fusionar escena, resolver diferencia y entregar.

## 6. Permisos: servidor como autoridad
La aplicación actualmente tiene `ScriptProject.Status` como texto libre y políticas por rol/proyecto. Eso no implementa estas cuatro etapas. El nuevo flujo no debe confiar en cambiar Status desde un JSON ni en ocultar botones.

Propuesta: `production_stage`, `workflow_version`, revisión editorial aprobada y asignaciones por documentId en el backend. D1 conserva solicitudes, asignaciones y eventos consultables; el estado que autoriza cada edición debe coordinarse con la habitación colaborativa. Definir una única revisión autoritativa y una confirmación durable antes de anunciar una transición. No escribir D1 y el DO por separado y dar por atómica esa doble operación: usar comando idempotente, versión y reconciliación de una transición pendiente.

Toda vía de escritura vuelve a evaluar la política: WebSocket, guardado REST, importación Word, creación/revisión desde MCP, comentarios, resolución de conflictos y `save_script`. El dueño del proyecto o un editor asignado no se convierte en administrador. Las asignaciones requieren cuenta activa, rol editor y acceso vigente al proyecto. La asignación no concede acceso global ni a otros capítulos.

Antes de publicar, comparar workflowVersion y revisión esperadas. Si la etapa cambió mientras alguien escribía, rechazar la publicación con un motivo de flujo específico, conservar su copia y pasar a lectura; no etiquetarlo como conflicto de texto ni sobrescribir el Final. Desconectar o refrescar sockets antiguos y comprobar permisos en cada operación, no solo al conectar.

Sin internet: la última política conocida puede permitir trabajar una copia local, pero no garantiza publicación. Conservar propuestas locales al revocar acceso; no mezclarlas automáticamente con el capítulo confirmado. Transiciones y aprobaciones administrativas requieren conexión. Los clientes antiguos que no entiendan la política tampoco podrán eludirla por API; fijar una versión mínima del protocolo antes de habilitar los bloqueos.

## 7. Exportación Final limpia
- Generar Word/PDF y Markdown de entrega desde una revisión identificada, con perfil de producción limpio. Sin rótulos de borrador, comentarios de revisión, notas técnicas, diagnósticos, rutas locales ni instrucciones del programa.
- Mantener títulos, códigos, autoría/versión de entrega aprobados y formato cinematográfico. **Conservar** HUD, transiciones, O.S./V.O., recursos subjetivos y texto visible de la ficción: no son comentarios técnicos.
- Nunca quitar palabras como «borrador» dentro de un diálogo mediante búsquedas globales. Excluir solo campos y tipos editoriales explícitos, incluidos bloques de nota cuando sean internos.
- El editable interno, el historial y los respaldos conservan las notas y los IDs. Identificarlo como archivo de trabajo, separado de «Entrega a producción»; no mutilar el guion para producir un Word limpio.
- Aplicar el perfil también al Word que se guarda automáticamente en Drive cuando el capítulo es Final, no solo al botón Exportar.
- El backend debe generar o comprobar la entrega oficial con el perfil correcto; no confiar ciegamente en un Word enviado por un cliente antiguo. Reutilizar el generador DOCX del servidor y comparar resultados con los exportadores de escritorio.
- Registro de entrega propuesto: documentId, revisión, workflowVersion, perfil/exporterVersion, fecha, autor administrativo y hashes de los archivos. Una edición administrativa sobre Final conserva la etapa, crea una revisión nueva y deja la nueva entrega como pendiente hasta confirmar su publicación. La entrega anterior se conserva y no se presenta como actual.

## 8. Archivos y cambios previstos
| Área | Módulos existentes que intervienen | Adiciones propuestas |
| --- | --- | --- |
| Modelo | Core/ScriptModel.cs, SessionSafety.cs, SharedScript.cs | ProductionWorkflow/EffectiveCapabilities; Status queda como compatibilidad, no autoridad |
| Backend | security.ts, document-sync.ts, script-room.ts, mcp*.ts y exportador DOCX | workflow.ts, transición idempotente, migración de tablas de etapas/solicitudes/asignaciones |
| Cliente | Client/StudioClient.cs, StudioAccessSnapshot.cs, LiveSession.cs | DTO de flujo, workflowVersion, errores tipados y refresco de capacidades |
| Windows | ProfilePanel.cs, NativeCollaboration.cs, AutomaticDriveSave.cs, exterior/biblioteca y exportadores | Panel Producción, bandeja administrativa, solicitud y detalle de permisos |
| Android | WorkbenchPage.cs, StudioPages.cs, ConflictReviewPage.cs, DriveAutosave.cs | Lista por etapa, solicitud, administración adaptable y consulta de permisos |
| IA | Herramientas MCP create/edit/import/save/comment y skill infinity-script-production | Instrucciones para leer etapa y permisos, solicitar cambios y no convertir edición local en aprobación |
| Pruebas | Client.Tests, pruebas backend y verificadores WPF/QA | Matriz de permisos, carreras etapa/edición, export limpio y migración |

Rutas propuestas, todavía inexistentes: consultar workflow del capítulo; crear/listar/cancelar una solicitud; aprobar/rechazar; transición directa y asignación de editores. Usar requestId e expectedWorkflowVersion; devolver etapa, permisos efectivos y revisión autoritativa. No reutilizar `create_script` para cambiar de etapa ni crear otro documento.

## 9. Migración y despliegue
1. Inventariar Status actuales y clientes activos sin cambiar capítulos. Todos los capítulos existentes conservan contenido e identidad; no inferir automáticamente que un texto libre «Final» sea una aprobación administrativa.
2. Crear política y tablas en entorno de ensayo, con datos técnicos. Preparar respaldo y reversión del esquema/adaptador antes de migrar.
3. Introducir metadatos de flujo de forma compatible. El perfil limpio no se activa para episodios antiguos sin una decisión administrativa de incorporación. Presentar a administración la clasificación inicial propuesta como Borrador; aplicar en lote solo mediante acción administrativa explícita y auditada.
4. Publicar clientes Windows/Android y actualizar MCP/skill; comprobar que todos leen la etapa y muestran permisos efectivos.
5. Activar en un capítulo técnico, después en una producción piloto con aprobación administrativa. Probar solicitudes y retorno de etapa.
6. Habilitar restricciones reales en servidor cuando el protocolo esté listo. Ante problemas de cliente, mantener la protección en servidor; no abrir temporalmente un Final para facilitar una prueba.

## 10. Secuencia de trabajo y aceptación
| Sesión | Entrega concreta | Condición para avanzar |
| --- | --- | --- |
| V1 | Auditoría visual y maquetas de inicio, editor y personajes en PC/teléfono/tablet | Comparación con conceptos aprobados, tareas completas y jerarquía clara |
| V2 | Tokens, iconos, foco y animación reducida | Capturas reales y navegación sin pérdida de scroll/cursor |
| P1 | Política de etapas y pruebas puras de roles | Matriz exacta aprobada por las instrucciones de este plan; sin botones como única protección |
| P2 | Backend y auditoría en ensayo | Escritura/solicitudes/comentarios protegidos por todas las entradas, carreras de revisión rechazadas |
| P3 | Panel de administración y solicitudes Windows | Administrador decide; editor no puede autoaprobar ni autoasignarse |
| P4 | Android adaptable y recuperación offline | Mismos permisos, texto conservado y error específico al cambiar la etapa |
| P5 | Entrega Final y Word automático Drive | Archivos limpios y texto audiovisual conservado, hashes/revisión correctos |
| P6 | Piloto, compatibilidad MCP/skill y publicación OTA | Ensayo entre clientes, migración verificada y manual de operación |

No prometer fechas sin medir esfuerzo. Reducir riesgo entregando política, servidor y clientes en fases; las mejoras visuales pueden avanzar sin activar todavía permisos de producción.

## 11. Casos de prueba obligatorios
- Editor común modifica Borrador/Revisión; no asignado no modifica Preliminar; asignado sí; todos los no administradores tienen lectura en Final.
- Miembro lector comenta en Preliminar según la regla solicitada, pero no en Final. Usuario sin acceso al proyecto no lee ni comenta en ninguna etapa.
- Editor solicita transición desde Final; administración rechaza o aprueba sin duplicar historial al reintentar.
- Transición mientras hay una edición WebSocket, importación de Word, resolución de conflicto o edición de Work: la operación vieja no elude la política nueva.
- Petición aprobada con revisión obsoleta, usuario revocado, asignación retirada, cliente antiguo y archivo JSON con Status falsificado: ninguna elevación de acceso.
- Pérdida de red tras la aprobación y antes de notificar: recuperación idempotente y conciliación, sin mitad de transición anunciada como completa.
- Exportación Final: notas internas fuera, HUD y diálogos intactos, IDs/historial internos conservados; Word/PDF sin leyendas de borrador. Una palabra «borrador» de la ficción no desaparece.
- Edición administrativa de un Final: revisión y entrega nueva identificables, anterior conservada y estado Drive verdadero.
- En interfaz: cancelar no altera permisos, los estados se entienden sin color, teclado no tapa acciones y las animaciones reducidas no cambian el resultado.

## 12. Qué queda pendiente
Todo el sistema de etapas de este documento está **planificado**, no implementado. Hoy existen guardado, colaboración, historial, roles base, exportadores e interfaz de comparación; no existe una autorización editorial por estas cuatro etapas. La planificación no cambia las etapas de ningún episodio ni su acceso actual.
