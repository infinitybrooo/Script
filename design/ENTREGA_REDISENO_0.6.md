# CheatGuys Script 0.6 · entrega del rediseño

Implementado el 2 de noviembre de 2026 para Windows. Esta entrega cambia la organización y la superficie de escritura de la versión 0.5. El inventario completo de funcionalidades futuras sigue siendo una hoja de ruta; no se presenta como implementado.

## Cambios disponibles

- Entorno oscuro grafito, componentes con estados coherentes, iconos Fluent y nuevo icono propio con variantes de 16 a 256 píxeles. WPF UI 4.3.0 incorporado con sus avisos de licencia.
- Cabecera compacta, menús convencionales, pestañas de documentos y espacios Guion, Estructura, Personajes y Referencias. El contexto empieza cerrado. Concentración recupera la configuración previa de paneles. En ventanas estrechas se prioriza un panel lateral.
- Documento editable continuo dentro de cada escena: selección entre elementos, sustitución de una selección, edición de nombres, autocompletado del elenco, acotaciones, Enter para continuar, Mayús+Enter para salto interno y Tab para cambiar el tipo. El proyecto conserva escenas y elementos con identidades estables. Navegar entre documentos conserva la selección y el desplazamiento.
- Inicio con archivos abiertos y recientes, acciones de apertura y elección de carpeta de trabajo.
- Personajes dentro de la aplicación, en lectura inicialmente: retrato o iniciales, nombre, color, participación y pestañas de resumen, voz, relaciones, continuidad y fuente. Los apartados reconocidos se extraen del texto de referencia sin inventar datos; cuando no se reconoce un apartado se remite al texto completo.
- Edición de ficha con Guardar/Cancelar, imagen local, color y aviso de cambios pendientes. Por defecto afecta solo al proyecto. Una opción explícita permite compartir con la biblioteca. La Biblia de producción original permanece separada.
- Transiciones como elemento semántico y catálogo de cortes/fundidos. Montajes, series de planos, intercalados y saltos temporales insertan inicio, cuerpo y cierre; los diálogos que se escriban dentro conservan su conteo independiente. J-cut y L-cut son indicaciones de sonido, sin una línea de tiempo de montaje.
- Dividir, duplicar, mover, fusionar y eliminar escenas con deshacer y renumeración. La revisión de estructura señala transiciones vacías, secuencias sin cierre y parlamentos sin atribución.
- Paleta de comandos con Ctrl+Mayús+P. Menús agrupados por herramientas para evitar una lista plana de recursos.
- Exportación DOCX/PDF/MD/CSV con formato, alcance y destino; permite abrir el resultado o su carpeta. Exportar una escena conserva su número. Transiciones con estilo propio en Word/PDF y texto conservado en MD.
- Guardado local, detección de cambios externos, recuperación y elección de carpeta de Drive conservados. El programa no afirma haber subido a Drive por haber guardado un archivo local.

## Validación y evidencia

El capítulo de prueba CheatStart! conserva 62 escenas y 716 intervenciones habladas: Akane 303, Rika 215 y Reiko 170. Se compara el cuerpo completo con el documento original y se comprueba su huella SHA-256; las fuentes se mantienen intactas.

Evidencia bajo `outputs/cheatguys-script/verification-0.6/`:

- `release-20261102-221248/chapter/`: 22 comprobaciones de capítulo, pestañas y OAuth local.
- `release-20261102-221248/features/`: 36 comprobaciones de conversión, edición, personajes, conflictos y copia a carpeta.
- La ruta indicada en `final.txt`: 42 comprobaciones del rediseño y 24 de apertura/visor/menús. Incluye capturas de Guion a 960, 1280 y 1600 DIP, Personajes, edición de ficha, Estructura, Referencias, Inicio y Exportación.
- Núcleo: 59 comprobaciones aprobadas, incluida conservación de originales y bloqueo de sobrescritura ante conflictos externos.
- `installed-final/`: 42 comprobaciones y capturas ejecutadas con el ejecutable instalado final. `installed-binaries.json` compara las huellas de los ejecutables y bibliotecas con la compilación entregada. `install-0.6.log`: registro de instalación.

También se inspeccionó la ventana instalada mediante control de Windows: documento continuo, menús, catálogo de transiciones y navegación. Las capturas proceden de ventanas de la aplicación; no son imágenes de una interfaz simulada.

## Compatibilidad y límites concretos

- La nueva versión lee proyectos de esquemas 1, 2 y 3 y escribe esquema 4. Las versiones anteriores no pueden abrir todos los recursos nuevos. Los guardados conservan la copia `.bak` existente.
- La escritura es continua entre los elementos de una escena; el navegador cambia de escena. No es todavía un único documento editable que reúna todas las escenas.
- Paginación de entrega y vista editorial siguen siendo superficies diferentes. El zoom y la fuente de pantalla no cambian el formato exportado.
- Se comprobaron anchos efectivos en DIP. No se cambiaron físicamente todas las escalas de Windows ni se certificó cobertura completa de alto contraste/IME.
- Drive real no se probó contra una cuenta remota. OAuth no se configuró. Colaboración simultánea, revisiones de producción con páginas bloqueadas, diálogo simultáneo, intercambio FDX/Fountain y otras funciones P2 siguen pendientes.
- Los rótulos del catálogo de transiciones son opciones editables de escritura, no nuevas reglas canónicas de CheatGuys. La revisión estructural tampoco valida el canon.
- Los documentos Word comunes siguen abriéndose en el visor de solo lectura; la conversión de guiones pregunta destino y clasificación cuando corresponde. LibreOffice y WebView2 siguen siendo dependencias del visor de Word.

## Instalación

Instalación por usuario en `C:\Users\Ramon\AppData\Local\Programs\CheatGuysScript`, versión 0.6.0, con accesos de escritorio/Inicio y desinstalador registrado. El instalador se entrega en `outputs/cheatguys-script/Installer/CheatGuys-Script-0.6-Setup.exe`. No se modificaron archivos sincronizados de `sources/` ni se publicó nada en servicios externos.
