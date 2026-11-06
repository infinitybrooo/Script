# Evidencia, comprobaciones y registro de cambios · A/B

**Registro histórico A/B. La implementación aprobada y las capturas nativas nuevas se documentan en [05_IMPLEMENTACION_Y_VALIDACION.md](05_IMPLEMENTACION_Y_VALIDACION.md).** Las afirmaciones de este archivo describen el punto anterior a la aprobación.

## Aplicaciones reales observadas

| Evidencia | Qué demuestra | Qué no demuestra |
|---|---|---|
| [Windows: biblioteca](baseline/windows-biblioteca-actual.png) | Composición real, tarjetas, navegación y accesos de la instalación actual | No valida todos los tamaños ni todos los proyectos |
| [Windows: producción](baseline/windows-proyecto-actual.png) | Bibliotecas, temporadas y orden de episodios actuales | No se editaron ni se guardaron guiones de producción como prueba |
| [Windows: editor protegido](baseline/windows-editor-actual.png) | Referencia visual capturada antes de cambios de implementación | No autoriza modificarlo. Su título muestra 1.3.2 por una cadena antigua; el ejecutable instalado tiene ProductVersion 1.3.4 |
| [Android: inicio](baseline/android-inicio-actual.png) | APK real en emulador API 36, 720×1280 px / densidad 320 (360 dp de ancho); estado local sin sesión | No representa una prueba Google real ni el dispositivo físico del usuario |
| [Android: editor protegido](baseline/android-editor-actual.png) | Editor actual abierto con un documento de ensayo ya existente en el emulador | No se escribió contenido ni se modificaron controles para preparar la referencia |
| [Android: personajes](baseline/android-personajes-actual.png) | Búsqueda y grupos correctos; distribución real de botones/lista actual | No se cambió ninguna ficha ni personaje |

Windows se inspeccionó mediante Computer Use de la instalación existente. Android se inspeccionó mediante ADB y el helper UI ya disponible. Se navegó con fixtures locales del emulador, sin iniciar Google ni hacer cambios de administración. Los XML de Android acompañan a sus imágenes para conservar nombres y límites de los controles.

Las capturas nativas son la referencia inicial. Las imágenes de `proposal-evidence` son **capturas de la propuesta**, no de la aplicación WPF ni de una APK nueva.

## Propuesta revisable

Fuente de diseño de la conversación:

`C:\Users\Ramon\.codex\visualizations\2026\11\02\01a19d86-4e3b-7cb2-9a6c-f0dae2400c63\infinity-script-ui-proposal.html`

Contiene tres vistas principales para revisar:

- Windows · Producción.
- Windows · Archivo.
- Android · Biblioteca.

Dentro de cada una se puede explorar producción, temporadas, búsqueda, lista de personajes y cuenta. Los controles de diseño permiten comparar oscuro/claro, estados de cuenta, conexión y, en Windows, densidad y una/varias producciones. Cambian ejemplos de la propuesta; no cambian preferencias del programa.

Acciones que necesitan backend, archivos, el editor o una ficha se explican mediante un diálogo de destino. No se simula una subida, alta, sesión o guardado exitoso. Se incluye el PNG oficial sin modificación dentro de la propuesta. Las producciones adicionales se denominan explícitamente «de muestra».

## Comprobaciones realizadas sobre el prototipo

- Tres variantes a anchos de viewport **1024, 736, 390 y 320 px**: doce comprobaciones de recortes horizontales en controles/títulos.
- Apertura de producción; selección de temporada y retorno.
- Búsqueda de episodios y filtro de tipo/grupo de personajes.
- Apertura y cierre de explicaciones del editor/ficha protegidos.
- Navegación a cuenta; tokens oscuro/claro.
- Sesión finalizada con acceso visible para reingresar y aviso de borradores conservados.
- Distribución con una y varias producciones de ejemplo en Windows.
- Ausencia de errores JavaScript en la ejecución verificada.
- Contraste de los pares principales de texto, selección y contorno de controles, calculado mediante luminancia sRGB.

El navegador de comprobación utilizó Playwright ya disponible en el entorno y Edge instalado. El harness se ejecutó dentro del iframe de previsualización con un adaptador local de controles de diseño para poder ejercitar sus estados sin depender de las herramientas del host. No se instaló Playwright, Appium ni otra dependencia en la aplicación.

Registros: [checks.json](proposal-evidence/checks.json), [contrast.json](proposal-evidence/contrast.json) y capturas de cada variante/estado en `proposal-evidence/`.

### Ejemplos de propuesta

![Propuesta Windows: biblioteca de producción](proposal-evidence/ib-production-oscuro.png)

![Propuesta Android: biblioteca](proposal-evidence/ib-android-oscuro.png)

Estas comprobaciones no prueban el rendimiento de una lista WPF/MAUI, los insets Android, fuentes del sistema, UIA/TalkBack, DPI nativo, autenticación real, permisos de servidor ni Drive. Esa matriz está pendiente de implementación y ejecución en C/D/E.

## Protección y restauración

Baseline de código: `01d7b9d1cb1702e6ee52583ca0f64f9255d30208`.

`baseline/source-hashes.json` registra 180 archivos de aplicación, cliente, núcleo, backend y `installer.iss`, excluyendo binarios intermedios, paquetes y secretos. `baseline/approved-icon.json` registra el PNG aprobado. La comparación final está en `baseline/source-integrity-check.json`.

Consultar el baseline mediante `git show <commit>:<ruta>` permite revisar una versión original sin sustituir el checkout. En caso de una regresión futura se revierte el commit del módulo afectado después de revisar cambios del usuario; no se utiliza un reset destructivo sobre trabajo ajeno.

## Registro de esta entrega

| Área | Cambio en A/B |
|---|---|
| Código de las aplicaciones, backend e instalador | Ninguno |
| Guiones, esquema CGS y fichas | Ninguna edición intencionada; no se utilizaron datos de producción para pruebas de escritura |
| Dependencias incorporadas | Ninguna |
| Google, Drive, Cloudflare, Wrangler, permisos y secretos | Sin cambios ni configuración; no se leyeron credenciales |
| Icono de ejecutables / launcher / instalador | Sin cambios; original usado solo para revisar el diseño |
| Documentación | Auditoría, investigación, comparativa, diseño, navegación, plan, evidencia y preparación OTA |
| Diseño de prueba | Propuesta interactiva exterior y capturas identificadas como propuesta |
| Builds, instalación y despliegues | No se generó, instaló ni publicó una versión nueva |

## Pendientes explícitos

1. Aprobar la dirección Windows y Android, y la alternativa de cuenta/administración.
2. Aplicar módulos exteriores aprobados, con estilos aislados y adaptadores limitados.
3. Ejecutar la matriz nativa de Windows/DPI/teclado y Android/dispositivos/escalas.
4. Comparar ambos editores con la referencia y ejecutar regresión de abrir/escribir/guardar sobre copias de prueba.
5. Verificar licencia/avisos de fuentes al empaquetar y resolver aparte la versión desactualizada del título protegido si se autoriza.
6. Comprobar en el teléfono real el ciclo de reingreso/permisos de la APK actual o de la futura versión aprobada; no dar por resuelto un informe antiguo solo porque existe código de recuperación.
7. OTA sigue sin implementar; requiere su propia etapa.

No se declara terminada una interfaz nativa que todavía es una propuesta.
