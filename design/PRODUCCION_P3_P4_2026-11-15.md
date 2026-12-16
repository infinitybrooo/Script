# Producción P3 y P4 · Windows, Android y recuperación

Implementación y pruebas del 14–15/11/2026. Backend desplegado; paquetes Windows 1.7.0 y Android 0.5.0 (27) preparados. **La publicación de esos paquetes en el catálogo OTA y la incorporación masiva como Borrador permanecen pendientes de la sesión administrativa de Windows.** El autor confirmó que no puede iniciar sesión ahora. Su autorización para dejar todos los capítulos como Borrador ya está dada; no hace falta solicitarla otra vez.

## Funciones

- Windows: tablero de cuatro etapas, lista en ventana estrecha, búsqueda, filtro de temporada/etapa, bandeja de solicitudes y detalle administrativo. Incorporación explícita, cambio de etapa, asignación por identidad estable, solicitud del editor, aprobación, rechazo con motivo y cancelación por solicitante. El tablero actualiza su contenido al cerrar un detalle.
- Android: acceso Producción desde Inicio, lista en teléfono y lista/detalle en tablet. Misma API y decisiones; los cambios confirmados actualizan también la lista y su contador. Motivo editable con teclado, selección de etapa y asignaciones táctiles.
- Ambos editores: etapa y acceso efectivo visibles; controles de escritura, encabezados, metadatos, deshacer y mutaciones sujetos a la política. Se conserva la distribución del editor.
- Caché de permisos ligada a cuenta/proyecto/documento. Una propuesta conserva la versión de etapa con que comenzó, incluso sin conexión; reconectar no adopta automáticamente una versión más reciente. Las propuestas antiguas, sin base de etapa o de otra cuenta se conservan para revisión explícita.
- Una sala administrada todavía vacía se inicia desde la revisión oficial descargada y verificada, conservando aparte la propuesta local. No se utiliza esa propuesta para iniciar la sala como si ya estuviera confirmada.
- Los errores de etapa se distinguen del conflicto de texto. Los cambios de permiso en vivo actualizan controles sin sustituir ni reconstruir el texto local.
- Las operaciones administrativas retienen UUID y cuerpo al reintentar una respuesta incierta. El formulario conserva motivo, destino y selección de editores; para preparar otra decisión se consulta primero el estado actual.

## Servidor y datos reales

`production-board.ts` añade inventario, bandeja y candidatos a editor. Los resultados respetan el proyecto autorizado; lectores no son candidatos a edición y los candidatos no exponen correos. Solo administración consulta la auditoría. El motivo administrativo queda en el evento durable. Las decisiones continúan pasando por la autoridad SQLite de ScriptRoom y sus bases de revisión/hash/versión.

Se respaldó D1 antes de la migración. El registro de migraciones omitía 0011 y 0013, aunque sus ocho objetos ya existían. Se compararon sus definiciones completas con las fuentes antes de reconciliar ese registro; no se recrearon tablas. Después se aplicó 0015 mediante Wrangler.

Worker publicado: `d90f05bf-c973-4c3e-9e86-d73cee3d3550`. Conserva las tres clases y namespaces existentes de Durable Objects. Comparación del Worker anterior con el bundle anterior local: solo diferían una comprobación de cuerpo descargado y la referencia al sourcemap; la comprobación más estricta está conservada en la fuente actual.

Verificación posterior: **89 parejas registradas**, sin reservas pendientes adicionales. Sus hashes e identificadores de editable/Word coinciden exactamente con el respaldo anterior. Cero capítulos incorporados al workflow y cero proyectos con incorporación automática de nuevas creaciones. La consulta del complemento al capítulo técnico recupera correctamente la política sin incorporar ni publicar ese guion. El endpoint Producción exige autenticación.

## Pruebas

| Comprobación | Resultado |
| --- | --- |
| Backend TypeScript y unitarios | Sin errores; 115 pruebas |
| Core .NET | 152 comprobaciones |
| Client .NET | 128 comprobaciones, incluidas recuperación y propietario de propuestas |
| Runtime real local workerd/D1/SQLite/RPC/WebSocket | 57 escenarios: 7 Drive, 29 MCP y 21 workflow |
| Windows Release y paquete autocontenido | Compilan; 6 verificaciones de UI/política pasan en la app empaquetada |
| Android Debug QA y Release | Compilan; APK con certificado original |
| Android emulado API 36 | Teléfono, tablet, teclado, aprobación táctil, orientación y arranque de Release |
| Datos reales tras despliegue | 89 hashes y parejas Drive conservados |

Las cuentas y guiones de las capturas de producción son ficticios; no representan etapas reales de CheatGuys. Las pruebas de runtime simulan Google/Drive. El arranque de Android Release se verificó en emulador conservando sus datos técnicos anteriores. No se probó instalación en Poco X7, Moto G75 o Tab S6 Lite físicos, ni un piloto entre dos personas.

## Estado de distribución

Windows 1.7.0: instalador autocontenido y manifiesto OTA firmado con la identidad RSA original. Esta firma no es Authenticode. Android 0.5.0, código 27: APK firmada con certificado SHA-256 `5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218`.

Los objetos se preparan en R2 privado por hash. No equivalen a una versión anunciada por el catálogo. Las versiones OTA estables verificadas siguen siendo Windows 1.6.2 y Android 0.4.1. Windows 1.7.0 se instaló en la carpeta habitual con salida 0, después de respaldar Library/ProductionCache/Prototype. Los 185 archivos locales CGS/Word conservan exactamente sus hashes. La app instalada pasó sus seis verificaciones. La nueva APK se instaló exclusivamente en el emulador.

Los hashes finales, manifiestos y pruebas se entregan en `outputs/infinity-script-p3-p4` del chat. El respaldo SQL y las identidades permanecen fuera del paquete de entrega.

## Continuación autorizada

1. Recuperar la sesión administrativa nativa. `tools/WorkflowOperator` comprueba el rol mediante la API normal y no exporta la sesión.
2. Verificar los paquetes por hash, publicar sus manifiestos con los operadores Windows/Android y descargar/verificar cada OTA mediante la cuenta autenticada.
3. Comprobar que el catálogo de herramientas de Chat/Work ya expone `expectedWorkflowVersion` para las escrituras. El servidor ya lo publica; las herramientas cargadas en esta conversación conservaban el esquema anterior. Actualizar ese catálogo antes de incorporar capítulos.
4. Ejecutar `WorkflowOperator draft <carpeta-de-recibos>`. Obtiene todas las bases autoritativas, incorpora como Borrador o devuelve a Borrador mediante la API administrativa, conserva asignaciones y comprueba hash/revisión antes y después. Guarda comandos UUID y recibos por capítulo; no modifica CGS, Word ni sus IDs.
5. Verificar inventario completo en Borrador. Mantener apagada la incorporación automática de futuras creaciones hasta cerrar el piloto.

P5 continúa pendiente: entrega Final limpia y recibos de exportación. P6 conserva el piloto entre cuentas/dispositivos físicos, compatibilidad del catálogo en Chat/Work y cierre de distribución. Final sigue bloqueando la publicación oficial con `final_delivery_profile_pending`; no se presentó una exportación parcial como terminada.

No se hizo commit ni se descartó el trabajo previo del checkout. Los archivos de continuidad y el checkpoint de fuentes describen el estado entregado.
