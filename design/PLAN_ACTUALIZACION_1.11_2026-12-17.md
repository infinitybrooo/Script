# Infinity Script — Diseño de la próxima actualización

**Propuesta:** Windows 1.11.0 · Android 0.9.0 · MCP 1.17.0 (numeración por decidir)
**Base:** `main` en fcfd55d (Windows 1.10.0 · Android 0.8.0 (37) · MCP 1.16.0)
**Fecha:** 17 de diciembre de 2026
**Estado:** propuesta. No se ha cambiado código, ni se ha publicado ni compilado nada.

Investigación conjunta en modo de solo lectura:

- **Claude** cotejó el catálogo funcional con el código y la paridad entre el MCP y las apps.
- **Codex** hizo una auditoría independiente del código, la fiabilidad, la seguridad y el rendimiento.
- Los hallazgos de Codex que se citan como «comprobado» se verificaron después en el código fuente.

## Resumen

La versión 1.10 ya cubre el ciclo completo: etapas, entregas limpias, hitos, observaciones y MCP. La 1.11 debería hacer tres cosas:

1. **Reforzar el guardado.** Ninguna función nueva compensa la duda de si el trabajo llegó a Drive.
2. **Cerrar el ciclo de revisión.** Restaurar hitos y convertir las observaciones en tareas asignadas.
3. **Llevar el guion a producción.** Estadísticas coherentes, un informe de impacto entre revisiones y la hoja de doblaje por personaje.

---

## 1. Lo que falta

| ID | Hueco | Evidencia | Esfuerzo |
|---|---|---|---|
| F1 | **Restaurar un hito compartido.** Hoy se puede nombrar y comparar, pero no recuperar como nueva revisión, ni completo ni por escena. El MCP solo revierte cambios sueltos (`restore_script_change`). | `backend/src/scene-reviews.ts` y `app/Core/SceneReviews.cs` sin operación de restauración (comprobado) | L |
| F2 | **Hoja de parlamentos para grabación (PR‑06).** El CSV de Windows solo da totales por personaje. | Sin implementación en `app/` ni en `backend/src` (comprobado). Catálogo PR‑06; revisión funcional del 17‑11 | L |
| F3 | **Paridad nativa con el MCP.** `search_season` y `character_continuity` solo existen para la IA. Windows y Android no pueden buscar en toda una temporada. | Solo aparecen en `backend/src/mcp*.ts` (comprobado) | M |
| F4 | **Observaciones con responsable real.** El responsable es un nombre informativo: no está ligado a una cuenta, no hay filtro «Asignadas a mí» ni avisos. | README, sección «Revisiones y observaciones» | M |
| F5 | **CSV de estadísticas en Android.** | `app/Mobile/` sin exportación CSV | S |
| F6 | **Guardado en segundo plano en Android.** No usa WorkManager; la cola se detiene cuando el sistema suspende la app. | Ninguna coincidencia en `app/Mobile` (comprobado) | M |
| F7 | **Lectura paginada por bytes.** `mcp-reading.ts` está probado pero no se registra como herramienta. | Comentario en la línea 1 del archivo; nada lo importa (comprobado) | S |
| F8 | **Piloto físico simultáneo** con administrador, editor y lector, Windows y Android físico, y cambio de etapa durante la edición. | CONTINUIDAD §28 y §32; revisión funcional del 17‑11 | M |
| F9 | **Distribución:** instaladores de primera instalación antiguos (1.5.0 y 0.3.0), sin Authenticode y sin respaldo verificado de la clave Android. | README; `security_best_practices_report.md` | S, más un gasto aparte |

## 2. Lo que se puede mejorar

| ID | Mejora | Evidencia | Prioridad · esfuerzo |
|---|---|---|---|
| M1 | **Cola de Drive con causas tipificadas.** Un `.conflict`, una copia ausente o una identidad cambiada lanzan `IOException`. Entran así en el mismo reintento progresivo (hasta 120 s) que un corte de red y se reintentan indefinidamente algo que necesita a una persona. | `app/Core/PendingDriveQueue.cs:31-42` (comprobado) | P0 · M |
| M2 | **Coordinador de publicación compartido.** Windows (`AutomaticDriveSave.cs`) y Android (`DriveAutosave.cs`) implementan por separado el recorrido snapshot → confirmación → publicación → recibo, y esperan de forma distinta tras `FlushLive`. | `app/AutomaticDriveSave.cs:64-76` y `app/Mobile/DriveAutosave.cs:39-59` | P0 · L |
| M3 | **Recuperación por fases ante un cierre durante la publicación.** Registrar la fase alcanzada y probar una interrupción deliberada en cada fase. | `app/Client/ClosedDrivePublisher.cs` | P0 · M |
| M4 | **Estadísticas incoherentes entre plataformas.** La ficha de Android cuenta solo bloques `Dialogue`; Windows usa `ScriptStatistics`, que separa hablado, pensamiento, canto y mensaje. | `app/Mobile/CharactersAndFiles.cs:45` (comprobado) | P1 · S |
| M5 | **CPU del Worker.** `sendAll` serializa el mismo mensaje una vez por destinatario. Además, los snapshots y fingerprints se recalculan varias veces dentro de una misma operación. | `backend/src/script-room.ts:393` (comprobado) | P1 · S/M |
| M6 | **Limitador.** Ejecuta la limpieza global de D1 en cada admisión y usa el mismo cupo para lectura, escritura y operaciones costosas. | `backend/src/auth-throttle.ts` | P1 · M |
| M7 | **Ciclo de vida OAuth del MCP.** No hay limpieza de clientes y concesiones caducados ni una lista de conexiones que se puedan revocar desde administración. | `backend/src/mcp-oauth.ts` | P1 · M |
| M8 | **Módulos densos.** `mcp.ts` y `script-room.ts` conviene dividirlos por familias, sin reescribirlos. | Índice de módulos | P2 · M |
| M9 | **Orden del repositorio.** Mover los scripts históricos de la raíz (`design-v05.py`, `update-v0*.py`…) a `tools/legacy/`. Añadir un `ESTADO_VIGENTE.md` breve, porque CONTINUIDAD aún se presenta como actualizado al 14‑11. | Raíz del repositorio | P2 · S |

## 3. Lo que añadiría un plus

| ID | Función | Qué aporta |
|---|---|---|
| X1 | **Informe de impacto entre revisiones** | Sobre la comparación de hitos ya existente: escenas nuevas, modificadas y retiradas, diálogos cambiados, personajes afectados y «líneas que necesitan regrabarse». Exportable para dirección, guionistas, actores y producción. Es la mejor relación entre valor y esfuerzo. |
| X2 | **Modo doblaje** (sobre F2) | Guion de grabación por personaje y revisión. Muestra la réplica anterior y la posterior como contexto, separa las modalidades y permite marcar cada línea como pendiente, grabada o por repetir. Con X1, avisa de las líneas modificadas después de grabarse. |
| X3 | **Analítica de personajes por temporada** | Episodios, parlamentos, palabras y escenas con voz. También personajes ausentes varios episodios y parejas que comparten escena. Un único cálculo en Core para Windows, Android y MCP. |
| X4 | **MCP 1.17 de análisis editorial (solo lectura)** | Registrar F7 y añadir `character_usage_report` y `production_change_report`, que reutilizan X1 y X3. Toda observación indica su fuente y separa inferencia de hecho. |
| X5 | **Centro de actividad** | Una sola pantalla con observaciones asignadas, solicitudes de etapa, conflictos, pendientes de Drive, cambios hechos por MCP y entregas listas. Filtrada por los permisos de cada cuenta. |

---

## 4. Alcance propuesto para la 1.11

### Fase A · Fiabilidad (va primero)

- **A1.** Cola tipificada (M1): `Reintentable`, `EsperaSesión`, `RequierePersona` y `Bloqueada`. Incluye causa, fecha del último intento y siguiente acción; reintento con variación aleatoria solo cuando aplica.
- **A2.** Coordinador compartido en `app/Client/` (M2 y M3), con registro de fases. Cada plataforma conserva sus indicadores y su ciclo de vida.
- **A3.** WorkManager en Android para procesar la cola con red disponible (F6).
- **A4.** Worker: serializar una sola vez en `sendAll` y limpiar el limitador de forma periódica (M5 y M6).

### Fase B · Revisión y coordinación

- **B1.** Restaurar un hito completo o por escenas, como una revisión nueva (F1). Requiere la base vigente, crea un hito previo automático y conserva IDs y autoría.
- **B2.** Observaciones asignables a una cuenta, bandeja «Asignadas a mí» y contador por episodio (F4).
- **B3.** Búsqueda en la temporada y continuidad de personaje en Windows y Android (F3).

### Fase C · Producción

- **C1.** Estadísticas unificadas, con corrección en Android y CSV en Android (M4 y F5); después, analítica por temporada (X3).
- **C2.** Informe de impacto entre revisiones (X1).
- **C3.** Hoja de doblaje y modo grabación (F2 y X2).
- **C4.** MCP 1.17 (F7 y X4).

### Mantenimiento en paralelo

- Orden del repositorio y documentación (M9).
- Instaladores iniciales actualizados en el README.
- Lista y revocación de conexiones MCP (M7).

### Se deja para después

- Diálogo simultáneo (FM‑06), bloqueo de números de escena y páginas (PR‑01/02), desglose por escena (PR‑05) y estimador de duración (IN‑08).
- Notificaciones push y CRDT por carácter: ni Claude ni Codex encuentran motivo técnico para hacerlo ya.
- **Authenticode:** es un gasto y se decide por separado.

## 5. Cómo trabajarían Claude y Codex

| Rol | Claude | Codex |
|---|---|---|
| Diseño y contratos | Define los tipos compartidos (estado de cola, restauración, impacto) en Core, Client y backend | Revisa el contrato antes de implementar |
| Implementación | Interfaz WPF y MAUI e integración con el editor (B2, B3, C1, C3, A3) | Piezas aisladas del backend y de Core: A1, A4, B1 (servidor), C2 (cálculo), C4 |
| Verificación | Verificadores de interfaz WPF y Android en emulador | Segunda pasada independiente de cada fase y de su diff |
| Antes de entregar | `infinity-regression-reviewer` y la matriz de pruebas | — |

Cada línea de trabajo va en su propia rama o worktree. Nadie publica OTA ni despliega el Worker sin una orden expresa (`infinity-release`).

## 6. Criterios de aceptación

- **Backend:** `npm run check`, `npm test` y `npm run test:integration` sin fallos. **Clientes:** Core, Client.Tests y los verificadores WPF, revisando `checks.txt` y no solo el código de salida.
- **Interrupción deliberada:** cerrar la app en cada fase de la publicación y comprobar que se reanuda sin duplicar la edición.
- **Cola:** un conflicto no se reintenta solo y muestra la acción que permite continuar. Un corte de red sí se reintenta.
- **Restauración:** se rechaza con una base obsoleta, conserva IDs y crea el hito previo.
- **Estadísticas:** Windows, Android y MCP dan las mismas cifras para el mismo documento de ensayo.
- **Actualización:** se puede actualizar desde 1.10.0 y 0.8.0, y siguen abriéndose documentos SchemaVersion 5 anteriores.
- **Piloto físico (F8):** Windows y un Android físico, con cambio de etapa y revocación durante la edición.
- **Datos:** todas las pruebas usan catálogos y cuentas de ensayo, nunca capítulos del estudio.

## 7. Decisiones pendientes del autor

1. Confirmar el alcance: las tres fases o solo A y B en la 1.11.
2. Confirmar si la cabina de voces recibe hoy el material a mano (eso decide si C3 entra ya).
3. Decidir sobre Authenticode (gasto).
4. Confirmar la numeración de versiones.
