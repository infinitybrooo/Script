# Renovación de la interfaz · Windows, Android y administración

**Estado:** aprobado por Ramón el 18 de diciembre de 2026 con las recomendaciones 1, 2 y 3 del § 8. Autoriza las fases 0 y 1 y las maquetas en ramas locales. Las maquetas y el vocabulario se aprueban aparte. Unir a `main`, hacer push y publicar siguen necesitando su orden expresa.
**Base:** `main` en `5dcf0a1`, 18 de diciembre de 2026. Windows 1.12.0, Android 0.10.0 (39), MCP 1.18.0.
**Revisión del código:** Codex (ChatGPT), en solo lectura. Cuatro informes en esta carpeta: [Windows](revision-windows.md), [Android](revision-android.md), [administración](revision-admin.md) y [cruce entre plataformas](revision-cruce.md). Los códigos W-, A-, P- y X- remiten a ellos; V- son observaciones de Claude sobre capturas.

## 1. Conclusión

La identidad actual, «Foco nocturno» con Instrument Sans, funciona: el texto principal tiene un contraste de 14:1 y la escritura está bien resuelta. No hace falta otra identidad. Hacen falta tres cosas, en este orden:

1. **Corregir decisiones que hoy pueden salir mal.** La interfaz permite aplicar cambios que la persona no ha visto.
2. **Dar a las tres superficies una base común** de colores, medidas, componentes y vocabulario.
3. **Renovar las pantallas** que se quedaron atrás: temporada, impacto, revisiones, tablero y panel de administración.

### Lo más importante que encontró la revisión

Claude comprobó en el código todos los puntos de esta tabla.

| Hallazgo | Dónde | Qué pasa hoy |
|---|---|---|
| X-01, P-01 | Las tres | Al aprobar una solicitud de etapa se guardan también los editores marcados en el formulario de arriba, aunque nadie los haya aplicado. Windows y Android no piden confirmación, salvo hacia Final; la web pregunta solo por la etapa. |
| A-01, X-02 | Android | Con dos etiquetas idénticas se elige siempre la primera. Afecta a responsables de observaciones, personaje del bloque y resolución de bloques. |
| P-05 | Administración | Invitar a un correo ya invitado sustituye su rol y reinicia el plazo sin avisar. |
| W-19 | Windows | En la biblioteca, la etapa («Borrador») tapa los avisos «Versiones por revisar» y «Guardado local · pendiente». |
| W-20 | Windows | Cancelar «Abrir archivo» cierra la biblioteca igualmente. |
| W-15, X-03 | Windows | Seis líneas con acentos dañados, entre ellas el título de la ventana de inicio («Â· Inicio»). |
| A-04 | Android | El verificador de pantallas busca un texto que ya no existe, así que no puede validar nada. |

**Mientras no se corrija X-01:** antes de aprobar una solicitud, comprueba que los editores marcados son los que quieres dejar.

## 2. Alcance

**Se conserva:** disposición del editor, fuente del manuscrito, logo, carátulas, colores guardados de personajes, IDs, permisos, guardado, sincronización y API. No hay migraciones de datos.

**Queda fuera**, salvo que lo pidas: pestañas de documentos en Android, tema claro, publicar o revocar versiones desde la web, renumerar o editar carátulas y personajes desde la web, la fase C3 (doblaje) y cualquier contenido editorial.

### Enfoques considerados

| Enfoque | A favor | En contra |
|---|---|---|
| **A. Evolucionar Foco nocturno (recomendado)** | Mejora visible en las tres superficies sin reaprender la aplicación; riesgo acotado por paquetes | No da sensación de producto nuevo |
| B. Rediseño completo con otra composición | Máximo impacto visual | Repite la renovación de noviembre, obliga a rehacer verificadores y acerca el riesgo al editor |
| C. Solo corregir fallos | Lo más rápido y seguro | Temporada, impacto y panel seguirían viéndose ajenos al resto |

## 3. Quién hace qué

| Papel | Quién | Modelo | Hace | No hace |
|---|---|---|---|---|
| **Supervisión** | Sesión principal | Opus | Redacta encargos, lee el diff, acepta o devuelve, hace los commits locales y te consulta | Programar, buscar a lo ancho, ejecutar baterías largas |
| **Implementación** | Codex | El configurado en Codex | Código y pruebas de cada paquete, maquetas y documentación | Commits, push, publicar |
| **Pruebas fuera del sandbox** | `implementer` | Sonnet | Compilar, restaurar NuGet y npm, integración, vuelta atrás, verificadores WPF, emulador, capturas y firma del APK | Cambiar alcance; arregla solo lo que Opus le encargue |
| **Búsquedas** | `explore` | Haiku | Localizar textos, colores sueltos y consumidores | Opinar sobre diseño, editar |
| **Dependencias** | `codebase-memory-scout` | **Fijar Haiku** | Llamadores y pruebas afectadas antes de cada paquete | Editar |
| **Revisión independiente** | `infinity-regression-reviewer` | **Fijar Sonnet** | Regresiones en paquetes de riesgo alto y antes de cada entrega | Editar |
| **Decisiones** | Ramón | | Maquetas, vocabulario, unir a `main`, push y publicar | |

**Importante para el consumo:** los agentes `codebase-memory*` e `infinity-regression-reviewer` no declaran modelo y heredarían Opus. Cada encargo debe indicar el modelo. Tampoco se usan copias de la sesión (`fork`), que siempre corren en Opus.

### Ciclo de cada paquete

1. **Opus** escribe el encargo con la plantilla del § 7. Si hay dudas de impacto, pregunta antes a `codebase-memory-scout`.
2. **Codex** implementa con prueba incluida y entrega informe.
3. **`implementer`** repite las pruebas fuera del sandbox y deja capturas de antes y después.
4. **Opus** lee el diff completo y las capturas. En riesgo alto, `infinity-regression-reviewer` lo revisa antes.
5. Si algo falla, vuelve a Codex con el fallo exacto. Tras dos devoluciones, el paquete pasa a `implementer`. Si tampoco sale, se para y se te explica.
6. **Opus** hace un commit local por paquete.

Para que la lectura del diff sea real, un paquete que pase de unas 400 líneas se parte.

### Trabajo en paralelo

Tres carriles, cada uno con su copia de trabajo y su rama: `feature/ui-windows`, `feature/ui-android` y `feature/ui-admin`, en `D:\InfinityScript-ui-*`. Parten de `feature/ui-comun`.

- Dentro de un carril solo escribe un agente a la vez. Muchos hallazgos comparten archivo: `WorkbenchPage.cs`, `ExteriorViews.cs`, `SceneReviewWindow.cs` y `admin.js`.
- `app/Core/` solo se toca en los paquetes comunes (C), que van antes que los carriles.
- Las copias no traen `.tools/` ni `node_modules/`: `implementer` usa `D:\InfinityScript\.tools\dotnet` y prepara dependencias antes del primer encargo.
- No se cambia de cuenta de Codex con trabajos en marcha.

## 4. Fases

Riesgo **alto** significa revisión independiente obligatoria.

### Fase 0 · Poder comparar

Sin esto no se puede demostrar que algo mejoró.

| Paquete | Contenido | Archivos | Riesgo |
|---|---|---|---|
| 0A Android | A-04: paquete `.qa` configurable, identificadores estables y casos a 130 % y 200 % de texto | `tools/Test-AndroidLaunch.ps1`, `tools/Test-AndroidLayouts.py`, `app/Mobile/VisualReviewFixture.cs`, `app/Mobile/Exterior/ExteriorViews.cs` (solo identificadores) | Bajo |
| 0B Administración | Primer verificador en navegador: carga las siete secciones con datos de ensayo en Edge y guarda capturas de PC y móvil | Nuevo en `backend/tests/`; añade `playwright-core` como dependencia de desarrollo | Bajo |
| 0C Windows | Añadir temporada, impacto, renumeración y tablero a `--verify-ui-refresh` | `app/VisualRefreshVerification.cs` | Bajo |
| 0D Textos | Prueba que falla si aparecen acentos dañados en el código | `app/Tests/` | Bajo |

**Terminado cuando:** hay un juego de capturas «antes» de las tres superficies y cada verificador falla ante un error provocado. La prueba 0D se entrega fallando por las seis líneas conocidas y se une junto con W1b.

### Fase 1 · Decisiones seguras

| Paquete | Contenido | Archivos principales | Riesgo |
|---|---|---|---|
| C1 Común | Cálculo de altas y bajas de editores y etiquetas que distinguen homónimos, con pruebas | `app/Core/ReviewAssignments.cs` y un archivo nuevo en `app/Core/` | Medio |
| W1a | X-01: confirmar etapa, altas y bajas al aprobar. W-01, W-03, W-04. Etiquetas de C1 | `ProductionWindow.cs`, `SeasonSearchWindow.cs`, `SceneReviewWindow.cs`, `CommandTools.cs` | **Alto** |
| W1b | W-15 y X-03, W-19, W-20 | `StudioLibrary.cs`, `StudioProjectAccess.cs`, `MainWindow.xaml.cs`, `Exterior/StudioLibraryView.cs`, `StudioLibraryNight.cs`, `MaintenanceQa/WindowsChecks.cs` | Medio |
| A1a | X-01 en Android. A-01 y X-02: elegir por identidad, no por texto | `ProductionPages.cs`, `SceneReviewPage.cs`, `WorkbenchPage.cs`, `BlockResolution.cs` | **Alto** |
| A1b | A-02, A-03: acciones y diálogos que no se salen con 320 dp, teclado o texto al 200 % | `StudioLibrary.cs`, `ProductionCatalog.cs`, `StudioDialogs.cs` | Medio |
| P1a | P-01, P-05, P-13: confirmaciones que dicen quién, qué proyecto, rol anterior y nuevo | `admin.js` | **Alto** |
| P1b | P-02, P-03, P-04: tablero al día, ficha coherente con la búsqueda y fallo distinto de vacío | `admin.js`, `admin.css` | Medio |

**Terminado cuando:** una prueba marca editores sin aplicar, aprueba y comprueba el contenido exacto enviado en las tres superficies; otra asigna entre dos personas con nombre y rol iguales; y cancelar cualquier confirmación no envía nada.

### Fase 2 · Base común y maquetas

Las maquetas pueden hacerse durante la fase 1, porque no tocan código.

| Paquete | Contenido | Responsable |
|---|---|---|
| D1 Maquetas | Tres pantallas en HTML, con datos de ensayo: biblioteca, revisiones con impacto, y Producción del panel. Cada una en PC y móvil | Codex; Opus filtra y **Ramón aprueba** |
| C2 Base visual | Ampliar `StudioVisualTokens.cs`: borde de control visible, colores de éxito, pendiente y error, escala de texto y de espacios. Prueba de contraste (4,5:1 en texto, 3:1 en bordes de control) y prueba de que `admin.css` usa los mismos valores | Codex |
| C3 Vocabulario | X-04: fijar los términos de la tabla siguiente | Codex propone el cambio por archivo; se aplica en la fase 3 |

| Concepto | Término único |
|---|---|
| Colección editorial (CheatGuys!) | **Producción** |
| Pantalla de entrada / colección navegable | **Inicio** / **Biblioteca** |
| Tablero de Borrador a Final | **Gestión de etapas** |
| Versión con nombre | **Hito** |
| Comentario anclado a una escena | **Observación** |
| Copia en la nube | **Sincronización** (la acción), **Drive del estudio** (el destino) |

Los nombres técnicos (`projectId`, herramientas MCP) no cambian.

**Punto de control:** la fase 3 no empieza hasta que apruebes D1 y el vocabulario.

### Fase 3 · Pantallas

Los tres carriles avanzan a la vez; dentro de cada uno se sigue el orden de la tabla.

| Paquete | Contenido | Riesgo |
|---|---|---|
| **W2** Componentes | W-13, W-16, W-26, W-25, W-17 y V-04 (flecha de desplegables hecha con una letra «v») | Medio |
| **W3** Temporada, impacto y revisiones | W-02, W-05, W-06, W-07, W-08, W-14 y V-01 (todas las acciones llevan el mismo icono) | Medio |
| **W4** Biblioteca y cuenta | W-21, W-22, W-23 | Medio |
| **W5** Alrededor del editor | W-09, W-12, V-02 (la barra de estado muestra el nombre interno `.cgs.json`) y V-03 («Personajes» recortado). Sin mover paneles | Medio |
| **A2** Componentes | A-15, A-05 | Medio |
| **A3** Biblioteca y tablero | A-07, A-11, A-16, A-17 y V-05 (filtros que parecen texto, «1 solicitudes» y códigos partidos en dos líneas) | Medio |
| **A4** Revisión y formularios | A-09, A-12, A-13 (alias sin escribir JSON) | Medio |
| **A5** Accesibilidad | A-06, A-14, con TalkBack en emulador | **Alto** |
| **P2** Separar `admin.js` | P-16: módulos por sección, sin cambio visible. Mismas peticiones antes y después | Medio |
| **P3** Aspecto y adaptación | P-10, P-11, P-12, P-15: lista y ficha separadas en PC, lista → ficha → volver en móvil | Medio |
| **P4** Sesión, formularios y actividad | P-06, P-07, P-08, P-14 | Medio |

**Terminado cuando:** capturas antes y después a 960×600, 1440×920 y 1920×1080 en Windows; 320, 360, 800 y 1067 dp en Android; 390 y 1440 px en la web. Además, recorrido completo con teclado en Windows y web, y documento de ensayo idéntico byte a byte tras abrir y cerrar.

### Fase 4 · Fluidez, solo con medición

Son inferencias de Codex: se mide primero y se corrige únicamente lo que supere el umbral.

| Paquete | Qué se mide | Se actúa si | Riesgo |
|---|---|---|---|
| M1 | W-10, A-08: tiempo por tecla con un guion sintético de 1.000 bloques | Supera 50 ms | **Alto** |
| M2 | W-11, W-24, A-10, P-09: búsqueda con 1.000 elementos | Supera 100 ms | Medio |
| L1 | W-18: retirar pantallas antiguas sin consumidores | `codebase-memory-scout` confirma que nadie las usa | Medio |

El editor (M1) va solo, en su propio paquete y con todos los verificadores de guardado y sesión.

### Fase 5 · Entrega

| Entrega | Contenido | Versiones propuestas |
|---|---|---|
| Primera | Fases 0 y 1 | Windows 1.12.1, Android 0.10.1, Worker con MCP 1.18.0 sin cambios |
| Segunda | Fases 2 a 4 | Windows 1.13.0, Android 0.11.0, Worker |

La página de administración se publica con el Worker. Cada entrega sigue `infinity-release`: `implementer` construye y firma, `infinity-regression-reviewer` revisa el conjunto, Opus comprueba los SHA-256 y se detiene. **Unir a `main`, hacer push y publicar necesitan tu orden expresa en cada entrega.**

## 5. Pruebas por superficie

| Superficie | Batería | La ejecuta |
|---|---|---|
| Común | `app/Tests`, `app/Client.Tests` | Codex, y la repite `implementer` |
| Windows | `ui-refresh`, `document-tabs`, `workflow`, `sync-review`, `session-recovery`, `api-sync` | `implementer`, con `DOTNET_ROOT` y leyendo `checks.txt` (`sync-checks.txt` en `api-sync`) |
| Android | `Test-AndroidLaunch.ps1`, `Test-AndroidLayouts.py` y escenarios `.qa` en API 29 y 36 | `implementer` en emulador |
| Administración | `check`, `test`, `test:integration`, `test:rollback` y el verificador 0B | `implementer` |

Siempre con cuentas y guiones de ensayo. Lo que no cubre ningún agente: Narrador y TalkBack en uso real, y teléfonos y tabletas físicos. Esa prueba queda para ti antes de publicar cada entrega.

## 6. Riesgos

| Riesgo | Cómo se controla |
|---|---|
| Un cambio visual altera guardado o permisos | Los encargos prohíben tocar esas rutas; revisión independiente en riesgo alto |
| Los verificadores que buscan textos se rompen con el vocabulario nuevo | 0A introduce identificadores estables antes de cambiar textos |
| Dos carriles cambian lo mismo | `app/Core/` solo en paquetes comunes; integración por fase, nunca al final de todo |
| Codex da por probado algo que su sandbox no puede ejecutar | `implementer` lo repite siempre fuera |
| Opus acaba programando por prisa | Regla de devolución del § 3 |

## 7. Plantilla de encargo para Codex

```text
Paquete <ID> · <título>. Copia de trabajo: <ruta>. Rama: <rama>.
Lee: AGENTS.md, PLAN.md §§ 2 y 4, y en <informe> los hallazgos <IDs>.
Haz: <resultado que debe notar la persona, por hallazgo>.
Archivos permitidos: <lista>. Si necesitas otro, detente y dilo.
No toques: guardado, sincronización, permisos, API, IDs, fuente del manuscrito
ni disposición del editor. Sin dependencias nuevas, commits ni publicación.
Prueba: escribe primero la que falla sin el cambio. Ejecuta <comandos>.
Entrega: archivos cambiados, qué cambió para la persona, salida real de las
pruebas y lo que no pudiste ejecutar.
```

Se lanza con `codex-companion.mjs task --write --cwd <copia> --prompt-file <encargo>`. Las correcciones van como encargo nuevo con el fallo citado; `--resume-last` no es seguro con varios carriles abiertos.

## 8. Decisiones de Ramón

| | Decisión | Recomendación |
|---|---|---|
| 1 | Al aprobar una solicitud, ¿qué pasa con editores marcados y sin aplicar? | **Conservar los ya guardados** y cambiar solo la etapa. Para cambiar editores está «Aplicar etapa y asignaciones». La confirmación enseñará quién queda |
| 2 | Alcance visual (§ 2) | **A**, evolucionar Foco nocturno |
| 3 | ¿Publicar las correcciones antes que el rediseño? | **Sí**, como 1.12.1 |
| 4 | Vocabulario (fase 2) | Aprobarlo con las maquetas |

**Resueltas el 18 de diciembre de 2026:** 1, 2 y 3, según la recomendación. La 4 queda pendiente de las maquetas.
