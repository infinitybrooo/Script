# Infinity Script — fase visual 01

Primera entrega del plan visual y de producción del 12 de noviembre de 2026. Es un prototipo navegable de las composiciones **Windows · Producción** y **Android · Escena continua**, con una adaptación para tablet. No es una versión nueva del editor nativo.

## Abrir y recorrer

Abrir `index.html` en un navegador, o servir esta carpeta con un servidor estático local. No requiere instalar dependencias. El archivo `build-preview.py` genera una copia HTML autónoma para compartir sin servidor.

1. Inicio → Continuar escribiendo.
2. Escribir un parlamento; cambiar a O.S.; abrir Acotación y consultar una ficha breve.
3. Opciones de escena → dividir o fusionar; Deshacer recupera la estructura de muestra.
4. Biblioteca → buscar por título/código → abrir → volver: se conserva la búsqueda.
5. Personajes → En escena / Referencia / Fuente; notas de trabajo y color de muestra.
6. Revisar → elegir copia local o del estudio → aplicar solo a la muestra.
7. Producción → ver como Editor → abrir un capítulo → solicitar cambio. La solicitud no cambia la etapa.
8. Cambiar el rol de muestra a Administración → Solicitudes → aprobar o rechazar. Un editor puede cancelar su solicitud. Una solicitud obsoleta no ofrece aprobar.
9. Usar PC / Tablet / Teléfono. En teléfono, Más agrupa revisar, deshacer, entrega, comentarios y la simulación de espacio de teclado.
10. Cuenta y Sincronización distinguen identidad, permisos, copia local, colaboración y Drive.

Los datos y decisiones viven únicamente en memoria. Reiniciar o recargar elimina los cambios de la maqueta. El Markdown descargable es material de muestra, no una publicación del estudio.

## Qué se entrega

- Ocho vistas conectadas: inicio, biblioteca, editor, personajes, producción, comparación, cuenta y sincronización.
- Página de escritura dominante, herramientas secundarias agrupadas en teléfono, ficha breve sin reconstruir el texto y controles táctiles de escritura de al menos 48 CSS px.
- Tablero en PC y lista con filtros de etapa en teléfono; navegación compacta con nombres accesibles en tablet.
- Diálogos nativos del navegador con foco, cierre por Escape, etiquetas y avisos de resultado.
- Estados de lectura/comentario/edición y solicitudes como **simulación explícita**. La autoridad real se implementará en el servidor, no en este JavaScript.
- Logo original copiado sin redibujar ni modificar sus bytes. No hay imágenes generadas, fuentes remotas ni datos canónicos inventados.

## Verificación y alcance

La auditoría y la evidencia se describen en `REVISION_VISUAL.md`. Las capturas de esta entrega son capturas del prototipo en Chrome. Las imágenes de versiones nativas anteriores se usan solo como referencia histórica, identificadas como tal.

No se modificaron WPF, MAUI, el esquema CGS, los contratos MCP ni el backend. No se activaron etapas sobre documentos existentes, no se publicó en Drive/Cloudflare y no se generaron instaladores ni APK.

## Siguiente implementación

El mapa de integración está en `REVISION_VISUAL.md`. La primera integración nativa debe llevar la jerarquía de biblioteca y fichas a sus componentes existentes y verificar teclado/scroll/foco; la política de etapas requiere su propia fase de modelo y servidor antes de habilitar sus acciones.
