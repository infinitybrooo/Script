# Inicio en una sola ventana — 1.0.1

El inicio anterior abría `StudioLibraryWindow.ShowDialog()` sobre el editor. Ahora la navegación de Inicio y Recientes se presenta mediante controles WPF dentro de `MainWindow.HomeSurface`. Volver al editor retira la vista y mantiene el documento, las pestañas y el historial.

Los formularios de creación, importación, fichas y configuración siguen siendo diálogos bajo demanda. Las ventanas contenedoras antiguas se conservan únicamente para comprobaciones visuales aisladas; el arranque normal no las utiliza. Esto garantiza una ventana principal por ejecución; no implementa exclusión global de múltiples procesos.

Mientras Inicio está visible se evita que los atajos de edición modifiquen el guion oculto. Los atajos de nuevo/abrir siguen disponibles. El modelo, los formatos y las rutas de documentos no cambian.

## Verificación

- Compilación/publicación Windows x64 correcta.
- 17 controles funcionales aprobados con `--verify-studio`, incluidos:
  - Inicio integrado: exactamente una ventana visible.
  - Recientes dentro de la misma ventana.
  - Volver al editor sin modificar la representación del documento.
  - Pestañas, personajes, edición continua y por bloques, historial y exportación.
  - Guion anterior con 62 escenas y 716 parlamentos; Word original intacto.
- Instalador de actualización 1.0.1; comprobación de hashes de EXE, aplicación y Core contra la publicación.

## Repositorio

Código de trabajo local: este repositorio. Remoto: `https://github.com/infinitybrooo/Script`, rama `main`.

El commit inicial de respaldo conserva el README y la historia remota existente. Se excluyen SDK, compilaciones, respaldos ZIP, guiones de trabajo, tokens y credenciales. Los cambios se realizan localmente y se registran en commits antes de sincronizarlos.

Esta corrección no inicia la etapa 2 ni activa autenticación o servicios remotos de la aplicación.
