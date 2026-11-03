# Estado del prototipo nativo 0.1

2 de noviembre de 2026 · Windows x64 · Desarrollo local

Se construyó una aplicación ejecutable WPF/C# con la composición Estudio. El paquete portable incluye su runtime; no requiere instalar .NET para probarlo. Es una primera prueba de editor, no la implementación completa de las 114 funciones planificadas.

## Implementado y probado

- Editor de un guion por proyecto, con escenas, título, temporada, episodio y encabezados.
- Bloques de acción, diálogo, HUD, subjetividad, pantalla, objeto escrito, sonido y nota editorial.
- Catálogo de 30 personajes del estándar T1, con fuentes y reglas de voz T1 donde la fuente las define.
- Selección de personaje y modalidad: presencial, V.O., O.S., teléfono, pensamiento audible, canto y escrito.
- Inserción, reordenación y retirada reversible de bloques; deshacer/rehacer y nuevas escenas.
- Guardado automático local, copia anterior .bak, apertura y guardado de copia; bloqueo para evitar abrir el mismo archivo con dos escritores.
- Conteo de parlamentos, palabras y escenas con voz por personaje; otras modalidades separadas.
- Concentración, previsualización exploratoria e impresión mediante WPF.
- Exportación local a DOCX, PDF y CSV.

## Evidencia

Compilación y publicación Release correctas sin advertencias. Publicación self-contained para Windows x64.

20 comprobaciones del modelo: modalidades, multilinealidad, conservación Unicode y de IDs, recursos audiovisuales, exclusión de notas, rechazo de versiones incompatibles/IDs repetidos, guardado y recuperación .bak, fallo de validación sin sobrescritura y conteo de 2.000 intervenciones.

16 comprobaciones de integración sobre la ventana, repetidas con el ejecutable portable final: edición de un TextBox y actualización del modelo, guardado/relectura, cambio de tipo/personaje/modalidad, deshacer, encabezado sincronizado con el navegador, inserción/movimiento/retirada de bloques, escenas y concentración. Captura del árbol visual WPF conservada como evidencia de composición. Además se abrió e inspeccionó la ventana real mediante Computer Use; la interacción de escritura se comprobó con las pruebas de integración, sin afirmar un recorrido manual completo por todos los controles.

Prueba de exportación sintética de dos páginas: inspección visual de ambas páginas PDF y de ambas páginas renderizadas desde DOCX. El renderer de Word generó los archivos, pero informó un fallo posterior de limpieza de su perfil temporal por un archivo bloqueado en Windows. Ese fallo no se presenta como una ejecución limpia del renderer.

Prueba de contenido real: primera escena de CheatStart!, tomada del [Word vigente encontrado en Drive](https://docs.google.com/document/d/1Vrceoa_BgyRnN_HgKoZy5nKvV457fwnF/edit). Se mapearon expresamente las siete líneas de esa escena, sin usar un importador automático. Las seis líneas de acción, personaje/acotación y parlamento se conservaron en DOCX y PDF al normalizar espacio de maquetación. CSV: un parlamento de Akane. Se verificaron tamaño Carta y márgenes en los XML de sección del Word. Se inspeccionaron ambas páginas del PDF de esa escena. La segunda conversión visual del DOCX real no pudo completarse porque LibreOffice estaba bloqueado/actualizándose; no se declara QA visual completa de ese DOCX adicional ni de todo el episodio.

Evidencia reproducible: outputs/cheatguys-script/verification, incluyendo ui-checks.txt, export-checks.json, originales estructurados de ensayo y capturas. No se editaron las fuentes sincronizadas ni se subieron archivos a Drive.

## Límites y siguientes pasos

- JSON versionado en esta prueba; SQLite e historial completo no implementados.
- La página editable es continua; no es una vista WYSIWYG certificada de Word/PDF.
- Previsualización WPF y exportación tienen motores distintos; falta consolidar la paginación editorial.
- Courier/PDF no tiene cobertura completa certificada de japonés y emojis. El proyecto y la edición conservan Unicode; la representación impresa necesita resolución de fallback tipográfico.
- Solo catálogo T1 y reglas de esa etapa; no se han cargado todos los personajes de T2–T4.
- Sin estructuras audiovisuales anidadas, búsquedas avanzadas, importación general, escaleta, revisiones de producción, IA o coedición.
- Drive se presenta como pendiente; esta versión no autentica ni sincroniza.
- Sin instalador firmado y sin certificación de otras versiones de Windows ni todos los niveles DPI.

Próximo paso: prueba de rendimiento y composición con un episodio completo, consolidación del componente de edición/paginación, carga versionada del elenco restante y revisión de usabilidad de los cambios de bloque. Después, conexión propia a Drive con respaldo/restauración manual verificados.
