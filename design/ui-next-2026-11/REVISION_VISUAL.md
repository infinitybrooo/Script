# Primera fase visual — auditoría y recorrido

Base de código contrastada: `5322299`, igual a `origin/main` al comenzar. Fecha de trabajo: 12 de noviembre de 2026, America/Mexico_City.

## Lectura de la interfaz existente

Se revisaron `StudioLibraryView`, `ExteriorUi`, `CharacterBrowser`, `WorkbenchPage`, `CharactersAndFiles`, la documentación de interfaz 1.5.0/0.3.0 y las variantes visuales ya elegidas. También se inspeccionaron las capturas nativas archivadas de biblioteca, personajes y editor Android. Estas referencias no se presentan como capturas nuevas de dispositivos.

| Área | Observación de la base | Respuesta en la maqueta |
|---|---|---|
| Biblioteca | La tarjeta de producción ya existe; continuar depende de recientes disponibles. Los títulos extensos pueden competir con acciones. | Continuar tiene la primera jerarquía. Proyecto, biblioteca y recientes ocupan áreas distintas. Búsqueda y filtros sobreviven a la navegación. |
| Editor Windows | La base conserva bloques, escritura continua y herramientas agrupadas. | Escenas a la izquierda, texto al centro y ficha contextual a la derecha cuando hay ancho. No se elimina ninguna modalidad del modelo. |
| Editor teléfono | La evidencia anterior muestra una barra de herramientas grande respecto al texto. | Tipo/personaje/voz/acotación en dos filas. Acciones secundarias en Más. La navegación general se retira mientras se escribe y el inicio sigue accesible desde la marca. |
| Personajes | La biblioteca agrupa por jerarquía; la revisión de fichas quedó pendiente en el corte anterior. | Voz y actuación en la primera sección; referencia y procedencia aparte. Imagen proporcionada o pendiente explícito; color no sustituye el nombre. |
| Comparación | La base ya tiene elección visible y pie fijo. | Se conserva ese patrón con lectura lateral en PC y vertical en teléfono. Elegir no se presenta como publicación. |
| Producción | Las cuatro etapas todavía no tienen autoridad en servidor. | Tablero/lista y solicitudes explorables con una etiqueta persistente de simulación y datos independientes. |
| Guardado | Local, colaboración y Drive son confirmaciones distintas. | Se conservan tres estados; la maqueta dice sin conexión/sin publicar y nunca fabrica una confirmación de Drive. |

## Correcciones durante la revisión

- Cambiar personaje, modalidad o acotación actualiza los elementos adyacentes al parlamento, conservando su textarea; escribir no reconstruye la escena.
- Se redujo la barra móvil después de observar la primera composición a 390 px.
- Se añadieron nombres accesibles a la navegación compacta y las herramientas que quedan solo como iconos en tablet.
- Los enlaces de vistas admiten navegación por fragmento. Reiniciar también restablece la ruta.
- La simulación de teclado puede ocultarse desde su propio panel; no obliga a cerrar el editor.

## Comprobaciones realizadas

Recorridos en Chrome sobre archivos locales, sin acceder a proyectos de producción:

- Inicio → editor; escribir; cambiar a O.S.; abrir/cerrar ficha sin perder el texto.
- Solicitud desde Editor: queda pendiente y el capítulo continúa en Revisión. Administración aprueba y la muestra pasa a Preliminar.
- Lector en Preliminar: consulta y comentarios disponibles, sin transición administrativa.
- Fusión de dos escenas: 1 escena / 7 bloques; Deshacer: 2 escenas / 5 bloques en la primera escena.
- Biblioteca: buscar Escena, abrir y volver conserva el filtro y un resultado.
- Comparación: elegir la versión del estudio cambia únicamente el parlamento de muestra; Drive permanece sin publicar.
- Escritorio a 1440 px, tablet a 850 px y teléfono a 390 y 360 px: revisión de composición y ausencia de desbordamiento horizontal en los recorridos registrados.
- Herramientas táctiles de escritura de 48 CSS px en teléfono. Teclado simulado de 180 px con área de texto y herramientas visibles.
- Sintaxis JavaScript y `git diff --check`.

Los resultados geométricos y de estado consultados durante el recorrido se guardan en `evidence/visual-checks.json`. Las capturas están en `evidence/`. Son comprobaciones del prototipo; no son ensayos de seguridad de la política futura.

## Integración nativa propuesta, a partir de esta entrega

| Cambio | Windows | Android | Criterio de integración |
|---|---|---|---|
| Biblioteca y prioridad de continuar | `Exterior/StudioLibraryView.cs`, `RecentDocumentRow.cs` | `Mobile/Exterior/ExteriorViews.cs`, `StudioPages.cs` | Datos reales y mismos permisos de visibilidad; conservar filtros y selección. |
| Fichas y referencia rápida | `CharacterBrowser.cs`, `CharacterLibrary.cs` | `CharactersAndFiles.cs`, `ScriptCharacters.cs` | Conservar IDs, perfiles aprobados, referencias por temporada y edición RGB. |
| Editor y herramientas contextuales | `MainWindow`, herramientas y vistas actuales | `WorkbenchPage.cs` y sus parciales | Escribir, IME, selección, scroll y deshacer no deben depender de reconstruir controles. |
| Comparación | `ConflictReviewWindow.cs` | `ConflictReviewPage.cs` | Elecciones por bloque y acciones siempre accesibles; base anterior consultable. |
| Etapas y solicitudes | Panel Producción posterior | Lista/hojas posteriores | Primero política en Core/servidor, revisión autoritativa y pruebas de carreras; luego habilitar acciones. |

## Pendiente antes de considerar implementado el plan

- Integración y capturas nuevas de WPF/MAUI; fuentes grandes, escala Windows y navegación por teclado/lector de pantalla real.
- Pruebas físicas con IME, teclado Android, rotación y los dispositivos del usuario. El dibujo del teclado no reproduce esos comportamientos.
- Modelo/política y solicitudes durables, revocación, concurrencia D1/ScriptRoom y compatibilidad con clientes antiguos.
- Perfil Final limpio en Word/PDF/MD y en la publicación automática, invalidando entregas al cambiar etapa/perfil.
- Prueba entre cuentas/dispositivos y publicación gradual autorizada.

Este corte completa el primer recorrido visual revisable. La implementación nativa y la política de etapas siguen pendientes y no se sustituyen con esta maqueta.
