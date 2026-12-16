# Renovación nativa de Infinity Script

Implementación local del 13 de noviembre de 2026, sobre la línea base `dbb3a25`.

El exterior necesitaba jerarquía: numerosos comandos parecían texto suelto y las tarjetas no diferenciaban el acceso principal de las acciones secundarias. El cambio introduce botones con superficie y borde, selección de navegación visible, resumen de biblioteca, tarjetas de producción y cabeceras que dejan espacio para los episodios.

## Alcance

- Windows: biblioteca, proyectos, episodios, elenco, fichas, cuenta y componentes compartidos.
- Android: inicio, navegación, biblioteca, elenco y cabeceras exteriores. Flechas vectoriales junto a los recursos Lucide existentes.
- Editor: colores, bordes y esquinas. Se conservan columnas, barras, hoja, comandos y controles.
- Sin dependencias nuevas. Se reutilizan WPF-UI, Fluent, MAUI y Lucide.
- Las etapas Borrador/Revisión/Preliminar/Final y sus permisos de servidor siguen pendientes del plan anterior.

## Verificación reproducible

`--verify-ui-refresh <carpeta>` crea un catálogo aislado, una cuenta HTTP de ensayo y capturas WPF. Comprueba temporadas, búsqueda y su restauración, elenco, tamaño compacto, apertura del editor, conservación del archivo, herramientas, cuenta y virtualización de 1.000 filas. El fixture no modifica permisos ni conecta con el estudio.

La versión anterior se reconstruye desde el mismo commit e incorpora únicamente el mismo fixture y su ruta de ejecución. Así se comparan pantallas nativas con los mismos datos, sin usar el prototipo HTML como aplicación anterior.

Android usa escenarios `visual-home`, `visual-library`, `visual-editor` y `visual-characters` en el extra `ibs-qa-scenario`. Solo funcionan en compilaciones Debug, un emulador y el paquete terminado en `.qa`. El código de la versión de producción no puede activar esos datos.

`capture-android.ps1 -Apk <apk-qa> -Output <carpeta>` captura teléfono y formato amplio, espera la pantalla correspondiente en el árbol de accesibilidad y restaura tamaño/densidad del emulador al terminar.

Las capturas Windows muestran el contenido WPF a 96 DPI lógicos; las de Android son capturas del emulador. Las pruebas también ejecutan los controles existentes de presentación y acceso al estudio.

El editor conserva, medido en ambas versiones: navegación de escenas 224 px, barra lateral 72 px, hoja máxima 840 px y barra de herramientas 135 px en una ventana de 1440 × 920.

## Empaquetado para revisión remota

`python design/ui-native-refresh-2026-11/package-review.py <carpeta-evidencias> <carpeta-salida>`

Genera una galería HTML autónoma con Antes/Después, PNG originales, vista general, resultados y un ZIP. Solo se empaquetan archivos de revisión; los catálogos y sesiones de ensayo quedan fuera. Los instaladores y canales remotos no se actualizan con esta entrega local.
