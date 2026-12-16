# Infinity Script · P5 y avance P6 · 16/11/2026

P5 completada y desplegada. Los 90 documentos registrados quedaron en Borrador por API administrativa normal; los 90 hashes CGS originales siguen idénticos. El documento técnico se usó para el piloto Final y se restituyó a Borrador. No se modificó el texto de ficción.

## Entrega oficial a producción

Windows 1.8.0 y Android 0.6.0 (28) consultan la entrega vigente, muestran si falta confirmar una revisión y permiten descargar/compartir Word, PDF y Markdown verificados por SHA-256. Se conserva el historial anterior y nunca se presenta una revisión vieja como vigente.

El servidor genera los tres formatos con el perfil production-clean-v1. Excluye notas internas y metadatos editoriales; conserva HUD, O.S./V.O., transiciones y texto audiovisual. No borra palabras de los diálogos mediante búsquedas globales. El editable CGS conserva notas, IDs e historial. El Word automático de un Final se genera en el servidor, incluso si un cliente antiguo envía otro Word.

Cada entrega identifica versión de etapa, revisión, hash CGS, perfil, exportador, administrador y hashes de archivos. Antes de confirmar se verifican los archivos subidos a Drive y la base vigente. Una subida incompleta conserva la entrega anterior y permite reintentar sin duplicar la revisión. Publicar archivos no aumenta artificialmente la revisión del contenido.

## Publicación y verificación

- Worker activo: 09bf692a-486e-47fc-9056-69864379dd57. Migración aditiva 0016 aplicada. Se conservaron los namespaces existentes y los datos previos. El respaldo privado D1 está en work; no se incluye en este paquete.
- OTA Windows: 1.8.0, release 96d6d722-7e77-4c8f-b4dd-60e044a71e2e; 75,024,446 bytes; SHA-256 dc2ba863710506d7c2a3a5c5db2f4e328f8f1c074593b9b90f9e9586e7f9c600. Firma del manifiesto comprobada y descarga autenticada completa.
- OTA Android: 0.6.0, código 28, release 3e102c46-347d-4e5f-9b7b-1c42221bf7f5; 65,120,092 bytes; SHA-256 ba1be494069a3e64dbd7ba8310cd6b3a25e6a011dcbae1173cf32db3aa01e77d. Descarga autenticada completa y certificado original 5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218 comprobado sobre esa descarga.
- Pruebas: 121 backend, 152 Core, 131 Client, 65 escenarios workerd (7 Drive, 29 MCP, 21 workflow, 8 delivery), TypeScript sin errores y 8 verificaciones de UI sobre el paquete Windows. Android compilado y firmado, instalado en emulador; capturas nativas QA de teléfono/tablet con datos ficticios aislados.
- Piloto real no canónico: transición temporal a Final, generación oficial, descarga Word/PDF/MD, hashes y revisión conservados, retorno a Borrador. PDF real inspeccionado; Word/PDF también revisados visualmente con una muestra de HUD, O.S. y palabra «borrador» en diálogo. Episodio técnico de 1000 bloques publicado en workerd sin superar el límite de memoria y en menos de 30 segundos.
- Conector directo MCP 1.5.0 comprobado en vivo: cuenta administradora y Drive conectado; lectura del documento técnico devuelve Borrador v3, permisos y guardadoDrive=true. Skill de producción actualizada, empaquetada y sincronizada con respaldo local previo.

## Uso

1. Actualizar desde Cuenta del estudio/actualizaciones, o usar los instaladores adjuntos. Windows permanece abierto en la versión instalada anterior; no se cerró ni sustituyó su proceso durante esta entrega.
2. Los capítulos siguen en Borrador y pueden continuar editándose según su rol.
3. Cuando administración decida pasar uno a Final, abrir «Entrega a producción», actualizar estado y confirmar la entrega de la revisión vigente. Descargar Word, PDF o Markdown desde esa pantalla.
4. Tras una edición administrativa en Final, comprobar la nueva entrega. Si figura pendiente, confirmar la revisión; el historial conserva la anterior. Ante fallo de red, actualizar estado antes de repetir.
5. Conservar el CGS como archivo de trabajo; los formatos limpios son la entrega para producción.

## P6 pendiente y límites

El piloto técnico, compatibilidad de servidor/MCP directo/skill, manual y OTA están terminados. Falta el recorrido simultáneo con cuentas reales de administrador/editor/lector en los dispositivos físicos Poco X7, Moto G75 y Tab S6 Lite. No se presenta el emulador como prueba física ni como instalación del usuario.

La copia antigua del complemento cargada en ChatGPT conserva un esquema de escritura sin expectedWorkflowVersion. Debe renovarse su conexión/esquema y comprobar sus herramientas antes de usarla para editar capítulos incorporados. El conector directo de Codex ya expone ese parámetro; el servidor no reduce las protecciones para clientes antiguos. No se realizó una escritura editorial desde la copia antigua.

Los glifos no cubiertos por las fuentes PDF, por ejemplo ciertos emojis, producen un error explícito y conservan la entrega anterior; no se sustituyen silenciosamente. Los estilos importados desconocidos también requieren revisión. La activación automática de etapas para futuras creaciones sigue apagada; no cambia por completar este lote.

Las fuentes continúan sin commit e incluyen el trabajo previo de interfaz/P1-P4. Se dejó un checkpoint completo en work/workflow-p5-2026-11-16/fuentes-completas-p5.zip y un diff; no se modificó el espejo sources. No se solicitó ni se programó apagado en esta continuación.
