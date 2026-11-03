# Estado 0.2 · 2 de noviembre de 2026

Portable nativo Windows x64, WPF/.NET 10. Interfaz Estudio en modo oscuro, pestañas y preparación de OAuth. Continúa siendo una prueba técnica; el catálogo de 114 funciones es el alcance planificado, no una lista de funciones entregadas.

## Cambios

- Tema oscuro en editor, paneles, campos, selectores, pestañas y barras de desplazamiento. Las exportaciones mantienen papel blanco y texto negro.
- Múltiples archivos con escena, selección, desplazamiento, historial y conteos independientes. Abrir el mismo archivo activa su pestaña. Cerrar guarda y conserva las demás pestañas. Se recuperan las rutas del espacio de trabajo al abrir.
- Importación DOCX a una copia local estructurada. Reconoce escenas y parlamentos por formato; conserva el texto técnico y las etiquetas originales. Las variantes niña/joven/V.O./O.S. conservan el encabezado original y cuentan bajo la identidad correspondiente. Personajes no catalogados quedan como registros locales del proyecto, sin inventar biografía.
- Ventana de Drive: carga de cliente OAuth de escritorio, navegador del sistema, PKCE, tokens protegidos por Windows, respaldo manual nuevo, listado y restauración a otra pestaña. La autorización real queda pendiente de credenciales del usuario.
- Esquema JSON 2. Lee proyectos de esquema 1 y los actualiza al guardar. Los archivos guardados por 0.2 deben abrirse con 0.2 o posterior, para conservar los datos de importación.

## Verificación realizada

Fuente: [CheatGuys_T1_E01_CheatStart.docx](https://docs.google.com/document/d/1Vrceoa_BgyRnN_HgKoZy5nKvV457fwnF/edit), descargado del Drive conectado. SHA-256: `19C379F1DB80BE1CE20DA1A7B0F509122B30C174A870D1B06F31487CF420B602`. El archivo original permanece intacto.

- 62 escenas y 716 intervenciones habladas. Akane 303, Rika 215, Reiko 170; incluyen sus variantes de encabezado. HUD y textos visibles se conservan sin contarlos como diálogo hablado.
- Los 2520 párrafos del cuerpo coinciden en texto y orden con la importación y con el DOCX exportado, comparados desde el XML de ambos archivos.
- 36 comprobaciones de modelo, persistencia y contrato HTTP de Drive; 16 de integración del editor; 22 con capítulo completo, pestañas y protección local de tokens. Las dos últimas suites se ejecutaron sobre el portable publicado.
- PDF generado de 82 páginas Carta: sin páginas vacías ni caracteres fuera de los límites físicos en la comprobación automática. Revisión visual de las páginas 2, 42 y 82 y de la ventana oscura con dos pestañas. No se realizó revisión visual página por página del Word ni de todo el PDF.
- Las pruebas de Drive usan respuestas HTTP simuladas y un token ficticio; ninguna cuenta real se conectó ni se subió material a Drive. `OAuthLiveVerified=false` en el informe.

Evidencia reproducible: `outputs/cheatguys-script/verification-0.2/`, especialmente `core-checks.txt`, `portable-ui/ui-checks.txt`, `portable-chapter/chapter-checks.txt`, `chapter-report.json`, `export-checks.json` y las capturas PNG.

## Pendiente

Validación real de OAuth cuando se configure Google Cloud; sincronización bidireccional con conflictos y cola sin conexión; selector de carpeta de Drive; todas las temporadas del elenco; importación DOCX de estructuras no contempladas (tablas e imágenes se rechazan explícitamente); paginación de editor equivalente a la exportación; pruebas en otros equipos y escalas DPI; instalador y firma. Se mantiene la revisión de maquetación antes de una entrega editorial final.
