# Interfaz de escritura y comparación

12 de noviembre de 2026 · Windows 1.5.0 · Android 0.3.0 (24).

Este corte se centra en el editor y la resolución de versiones. Conserva el modelo de guion, las validaciones, las revisiones, los respaldos y la distinción entre local, colaboración y Drive. No altera reglas de producción, personajes canónicos ni permisos.

## Cambios visibles

### Comparación

- Elecciones local/estudio visibles, en vez de un selector desplegable obligatorio por diferencia.
- Contador de diferencias elegidas; no se presenta una elección como conflicto ya resuelto o guardado en Drive.
- Acción primaria y cancelar fuera del contenido desplazable. En Android se usa un pie fijo de la pantalla.
- Base anterior desplegable. El contenido principal muestra las diferencias y retira únicamente el rótulo de texto y encabezados redundantes, conservando texto literal del guion.
- Android limita la previsualización a ocho líneas con acceso a «Leer texto completo» cuando corresponde. Elegir una versión no obliga a desplegar su texto completo.
- Tema oscuro y resaltado de selección, además de texto que identifica las opciones.

### Editor

- Windows conserva tipo, personaje, modalidad e inserción a mano; vista y fuente quedan bajo «Vista y tipografía», sin eliminar vistas ni cambiar el formato de exportación. Acotación permanece fuera de ese desplegable.
- Android muestra herramientas de bloque con superficies diferenciadas y, cuando hay espacio, el nombre del personaje elegido.
- Diálogos: modalidad de voz y acotación están en la barra inferior, cerca del teclado, evitando duplicarlas dentro del bloque activo.
- El estado se limita a dos líneas; al tocarlo se accede al detalle existente. No se cambió la política de guardado ni se ocultó una operación pendiente como confirmada.
- Se conserva la restauración de posición por escena y bloque, sin reconstruir el editor al marcar una elección en el comparador.

## Verificación

- Cliente: 114 comprobaciones aprobadas. La prueba nueva garantiza que una línea literal que empiece por «Tipo:» o «Texto:» no desaparezca por compactar la comparación.
- Windows: ocho comprobaciones nativas de comparación, cancelación, aplicación, respaldos, identidad y permisos. Captura real con texto largo a 620 × 450.
- Paquete Windows autocontenido e instalador compilados. APK con certificado original, ARM64/x86_64 y alineación ZIP/ELF de 16 KiB.

Android QA: cinco verificaciones de comparación, selección, respaldos y cancelación aprobadas. Dos comprobaciones adicionales del editor verificaron cambio a O.S. y acceso directo a acotación. Total: 129 comprobaciones entre cliente, WPF y Android. Ambos paquetes publicados en R2 privado estable, con descargas completas autenticadas verificadas por tamaño/hash y firma del manifiesto Windows. Las pruebas en emulador no equivalen a teclado/IME físico, tablet o escalado de Windows al 150–200 %.

## Alcance posterior

La biblioteca y las fichas conservan su composición actual. Su revisión visual más amplia, incluidos ejemplos de voz por temporada y navegación entre referencias, no se presenta como completada en este corte.

![Comparación Windows](evidence-writing-ui/windows-comparison.png)

![Comparación Android](evidence-writing-ui/android-comparison.png)

![Herramientas de diálogo Android](evidence-writing-ui/android-editor.png)

La APK Release se instaló sobre la anterior y abrió la biblioteca en el emulador Android 10. En QA se detectó y corrigió que la acción final todavía estaba dentro del contenido desplazable; el paquete final usa el pie fijo y repitió las cinco pruebas. No se modificó contenido de producción ni se instalaron dependencias nuevas.

