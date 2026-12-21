# Informe de actualización de Infinity Script MCP 1.20.0

**Fecha del informe** · 21 de diciembre de 2026  
**Estado** · Implementado, publicado y verificado en el servidor real  
**Repositorio** · [infinitybrooo/Script](https://github.com/infinitybrooo/Script)  
**Rama** · `main`

## 1. Encargo para Claude

Actualiza las skills, referencias, procedimientos y documentación de trabajo relacionados con Infinity Script, integración de episodios, conversión de maestros Markdown, importación de revisiones, edición estructural y optimización del consumo de tokens.

**Limita este encargo a las skills y su documentación.** Puedes realizar consultas de solo lectura para verificar los contratos. No ejecutes los ejemplos de escritura, no importes capítulos ni modifiques guiones, personajes o el backend.

Durante esta sesión Codex implementó y publicó dos actualizaciones consecutivas del MCP.

| Versión | Commit | Funcionalidad |
|---|---|---|
| 1.19.0 | [d86c3ad](https://github.com/infinitybrooo/Script/commit/d86c3adf950f690093b587463f333456b28277fd) | Importación nativa de Markdown, JSON reducido, metadatos y resumen de parches |
| 1.20.0 | [51c5910](https://github.com/infinitybrooo/Script/commit/51c5910bad495d633fc81580ee41616600d71cbf) | Simulación reutilizable y confirmación sin retransmitir el maestro |

**La versión verificada al cierre de la sesión es MCP 1.20.0, con 59 herramientas.** Ambas actualizaciones están integradas en `main` y desplegadas en Cloudflare.

Antes de actualizar tus skills, consulta el código vigente del repositorio y contrasta este informe con los contratos publicados por el MCP. Si ya existe una versión posterior, conserva sus mejoras y señala las diferencias relevantes.

## 2. Objetivo alcanzado

El objetivo obligatorio era mantenerse por debajo de **25.000 tokens por episodio**, incluyendo la simulación y la confirmación.

| Método | Consumo por episodio |
|---|---:|
| Parches estructurales con revisión completa, estimación inicial | ~560.000 tokens |
| Importación JSON completa tradicional, estimación inicial | ~100.000 tokens |
| MCP 1.19.0 con simulación convencional | 30.501 tokens |
| MCP 1.19.0 con importación directa | 16.116 tokens |
| **MCP 1.20.0 con simulación reutilizable** | **16.614 tokens** |

Con el codificador `o200k_base`, el ahorro aproximado fue del 97,03 % respecto al sistema de parches tradicional, del 83,39 % respecto a la importación JSON completa y del 45,53 % respecto a la simulación convencional de la versión 1.19.0.

La simulación reutilizable añade 498 tokens respecto a la importación directa medida anteriormente.

**Prioriza la simulación reutilizable para integrar episodios completos aprobados.** La sección 9 detalla el alcance de las mediciones y sus límites para Claude.

## 3. Herramienta `import_script_markdown`

Disponible desde MCP 1.19.0 y ampliada en MCP 1.20.0. Integra un maestro Markdown aprobado como revisión completa de un capítulo existente.

El servidor se encarga de las siguientes operaciones.

- Convertir el Markdown a `SchemaVersion 5`.
- Recuperar la identidad vigente y conservar título, autores, temporada, episodio y numeración.
- Generar los campos técnicos obligatorios.
- Resolver personajes mediante las fichas del proyecto, reconocer incidentales y detectar ambigüedades.
- Conservar IDs reconocibles y generar UUID deterministas para elementos nuevos.
- Calcular el SHA-256 del maestro.
- Validar la revisión y registrar el cambio en el historial colaborativo.
- Publicar el editable `.cgs.json` y el Word `.docx` y verificar el guardado mediante D1.

La herramienta utiliza el mismo recorrido de validación y publicación que `import_script_revision`. Claude puede enviar directamente el texto del maestro aprobado sin generar un JSON CGS completo.

### 3.1. Estructuras admitidas

| Elemento | Tipo nativo |
|---|---|
| Encabezado INT./EXT. | Escena |
| Acción | `Action` |
| Diálogo | `Dialogue` |
| Transición | `Transition` |
| Texto en pantalla | `Screen` |
| Carta o texto de objeto | `ObjectText` |
| Encabezado de inserto | `InsertShot` |
| Montaje | `Montage` |
| Flashback y flashes | `Flashback` |
| Regreso al presente | `ReturnToPresent` |
| Encabezado secundario | `SecondaryHeading` |

Las modalidades de diálogo compatibles son `Spoken`, `VoiceOver`, `OffScreen`, `Phone`, `AudibleThought`, `Singing` y `Written`.

Se mantienen las validaciones semánticas del editor. La sección 10 recoge la comprobación editorial pendiente.

## 4. Procedimiento recomendado para integrar episodios

Incorpora este procedimiento a las skills de producción y edición. Los ejemplos siguientes documentan el flujo para futuros encargos autorizados. Los valores entre signos angulares son marcadores que deben sustituirse por datos reales.

### Paso 1. Identificar proyecto y episodio

Utiliza `studio_projects` y después `studio_episodes` con el identificador del proyecto correspondiente. Trabaja siempre mediante identificadores permanentes. Comprueba que proyecto y capítulo corresponden al maestro aprobado.

### Paso 2. Obtener las bases de concurrencia

Utiliza `script_outline` con `includeMetadata`.

```json
{
  "projectId": "<PROJECT_ID>",
  "documentId": "<DOCUMENT_ID>",
  "includeMetadata": true,
  "startScene": 0
}
```

La respuesta incluye `hash`, `fingerprint`, `workflowVersion` y los siguientes campos de `metadata`.

- `title`, `authors`, `season`, `episode` e `identity`.
- `sceneNumberOffset` y `status`.
- `sourceFileName` y `sourceSha256`.

Para obtener únicamente estos datos basta con el índice. Reserva `read_script` para cuando necesites consultar escenas, historial o capacidades editoriales.

### Paso 3. Simular y conservar la conversión

Utiliza `import_script_markdown` con las dos opciones activadas.

```json
{
  "projectId": "<PROJECT_ID>",
  "documentId": "<DOCUMENT_ID>",
  "requestId": "<UUID_NUEVO>",
  "expectedHash": "<HASH_VIGENTE>",
  "expectedFingerprint": "<FINGERPRINT_VIGENTE>",
  "expectedWorkflowVersion": 3,
  "sourceFileName": "episodio-maestro.md",
  "markdown": "<CONTENIDO_COMPLETO_DEL_MAESTRO>",
  "dryRun": true,
  "reusePreview": true
}
```

El valor 3 es ilustrativo. Usa la versión observada. Cuando el capítulo no esté incorporado al workflow y `workflowVersion` sea `null`, omite `expectedWorkflowVersion`.

**Utiliza conjuntamente `dryRun: true` y `reusePreview: true`** para que el servidor almacene temporalmente el maestro y la conversión. La simulación convencional con solo `dryRun: true` sigue disponible, pero no permite confirmar por identificador.

Ejemplo ilustrativo de respuesta abreviada.

```json
{
  "previewId": "<UUID_PREVIA>",
  "readyToImport": true,
  "expiresIn": 1800,
  "scenes": 25,
  "blocks": 921,
  "ids": {
    "scenesKept": 25,
    "scenesNew": 0,
    "scenesRetired": 0,
    "blocksKept": 921,
    "blocksNew": 0,
    "blocksRetired": 0
  },
  "speakers": {
    "resolved": 0,
    "incidental": [],
    "ambiguous": []
  },
  "warnings": {
    "total": 0,
    "byCode": []
  },
  "wouldChange": 0,
  "changeRegistered": false
}
```

Antes de confirmar, revisa los conteos de escenas y bloques, los IDs conservados, nuevos y retirados, las advertencias y los personajes incidentales. Resuelve las ambigüedades, comprueba `readyToImport` y conserva el `previewId` vigente.

La simulación no modifica el guion, el historial editorial ni los archivos publicados en Drive.

### Paso 4. Resolver ambigüedades sin reenviar el maestro

Si aparecen personajes ambiguos, utiliza las fichas confirmadas del proyecto y consulta al autor cuando corresponda. No adivines identidades. Envía a `import_script_markdown` únicamente los argumentos de corrección.

```json
{
  "projectId": "<PROJECT_ID>",
  "documentId": "<DOCUMENT_ID>",
  "previewId": "<UUID_PREVIA>",
  "requestId": "<UUID_NUEVO>",
  "dryRun": true,
  "speakerMap": {
    "ECO": "ensayo-luz"
  }
}
```

Para forzar un personaje incidental, sustituye el campo `speakerMap` del ejemplo por el siguiente fragmento.

```json
{
  "speakerMap": {
    "GUARDIA": "incidental"
  }
}
```

El servidor recuperará el Markdown almacenado y repetirá la conversión internamente. La corrección devolverá una nueva previa.

**Sustituye siempre el `previewId` anterior por el nuevo.** La previa anterior queda invalidada. Revisa de nuevo el resultado sin reenviar el Markdown.

### Paso 5. Confirmar la importación

Una vez revisada la simulación, con autorización de escritura y `readyToImport: true`, utiliza `import_script_markdown` con estos cuatro argumentos.

```json
{
  "projectId": "<PROJECT_ID>",
  "documentId": "<DOCUMENT_ID>",
  "previewId": "<ULTIMO_PREVIEW_ID>",
  "requestId": "<UUID_NUEVO_DE_CONFIRMACION>"
}
```

No vuelvas a enviar Markdown, JSON convertido, escenas, bloques, fichas, `speakerMap`, `expectedHash`, `expectedFingerprint`, `expectedWorkflowVersion` ni `reusePreview`.

El servidor recupera las bases y la conversión aprobada de la previa privada. La confirmación conserva los IDs generados durante la simulación.

### Paso 6. Comprobar el resultado

Verifica que la respuesta incluya estas dos señales.

```json
{
  "changeRegistered": true,
  "guardadoDrive": true
}
```

Conserva el `documentId`, el `requestId`, el hash resultante y los enlaces del editable y Word.

Si el servidor devuelve el siguiente estado, utiliza `save_script` para completar la publicación del mismo documento con la versión de workflow que corresponda.

```json
{
  "changeRegistered": true,
  "guardadoDrive": false,
  "nextAction": "save_script"
}
```

**No repitas la importación con un UUID diferente.** Si `guardadoDrive` es `null`, comprueba el estado vigente antes de declarar que Drive está actualizado.

## 5. Funcionamiento de las previas reutilizables

La versión 1.20.0 incorpora almacenamiento SQLite temporal privado dentro del Durable Object `ScriptRoom`.

| Propiedad | Valor |
|---|---|
| Duración | 30 minutos |
| Máximo de previas activas | 4 por usuario y capítulo |
| Markdown máximo | 900.000 caracteres |
| Revisión expandida | Hasta 1,8 MB, sujeta a los límites del validador |
| Integridad | SHA-256 |
| Aislamiento | Usuario, proyecto y documento |
| Limpieza automática | Sí |
| Consumo atómico de la previa | Sí |
| Reintentos idempotentes | Sí |

El servidor conserva temporalmente el Markdown y la revisión convertida. Cuando la previa se confirma correctamente, elimina el contenido temporal y conserva el recibo mínimo necesario para reconocer reintentos. Las previas también se eliminan al caducar.

### Garantías de seguridad editorial

El servidor comprueba la identidad y los permisos actuales del usuario, el proyecto y capítulo, la integridad del contenido temporal, el hash vigente de Drive, el fingerprint colaborativo, la versión del workflow, el catálogo de personajes, la identidad editorial, las ambigüedades pendientes y la reutilización de solicitudes.

Una modificación concurrente puede invalidar la previa. En ese caso relee el documento y realiza una nueva simulación.

## 6. Gestión de errores y recuperación

| Error o situación | Acción |
|---|---|
| `ambiguous_speakers` | Resolver con `speakerMap` y fichas confirmadas |
| `invalid_speaker_map` | Comprobar los identificadores de las fichas |
| `preview_missing_or_expired` | Obtener bases vigentes y generar otra previa |
| `preview_integrity_failed` | Descartar la previa y volver a simular |
| `preview_catalog_changed` | Revisar las fichas y repetir la simulación |
| `preview_basis_changed` | Releer el documento y volver a simular |
| `preview_already_applied` | Comprobar la operación original antes de continuar |
| `preview_not_ready` | Revisar la previa y resolver las incidencias |
| `too_many_active_previews` | Reutilizar la previa vigente o esperar la caducidad |
| `document_changed_read_again` | Releer las bases vigentes |
| `revision_conflict_read_again` | Revisar los cambios concurrentes |
| `workflow_changed` | Consultar nuevamente el workflow |
| `workflow_edit_forbidden` | Respetar las restricciones editoriales |
| `operation_id_reused` | Comprobar el UUID y la operación original |
| `editor_required` | Comprobar los permisos del proyecto |
| `guardadoDrive: false` con registro confirmado | Ejecutar `save_script` |

### Pérdida de respuesta o timeout

- Conserva los argumentos originales y el `requestId`.
- Consulta `script_request_status` cuando exista incertidumbre sobre una escritura.
- Reintenta la misma operación con el mismo UUID.
- Si se pierde la respuesta de una simulación o corrección, repite exactamente la solicitud correspondiente mientras la previa siga disponible.
- No generes solicitudes de confirmación adicionales para resolver un timeout.

La idempotencia de estas operaciones fue comprobada durante las pruebas.

## 7. Mejoras adicionales de MCP 1.19.0

Estas mejoras también deben incorporarse a las skills existentes.

### 7.1. Importación JSON simplificada

Las herramientas `import_script_revision` y `preview_script_revision` admiten revisiones JSON reducidas. El servidor completa los campos omitidos de identidad y los valores predeterminados de escenas y bloques.

Entre ellos se incluyen `SchemaVersion`, `Id`, `Identity`, `Title`, `Season`, `Episode`, `Authors`, `SceneNumberOffset`, `Characters`, `Status`, `ImportWarnings`, `Mode`, `ExportStyle`, `Cue`, `Parenthetical`, `CharacterId`, `SpeakerCue` y `SourceLines`.

Los campos explícitamente enviados continúan sujetos a validación. Conserva los IDs conocidos.

**`SourceFileName` y `SourceSha256` siguen siendo obligatorios para las importaciones JSON.**

Este procedimiento continúa siendo útil cuando el origen aprobado sea un Word convertido o cuando sea necesaria una representación CGS específica.

### 7.2. Previsualización económica de parches

`preview_script_patch` admite la siguiente opción.

```json
{
  "format": "summary"
}
```

La respuesta incluye información sobre elementos modificados, añadidos y retirados, cambios de posición, IDs generados, escenas afectadas, advertencias y `reviewReceipt`.

El `reviewReceipt` del resumen permite confirmar mediante `apply_script_patch` sin recorrer todas las páginas de registros. Revisa el resumen antes de aplicar. La auditoría detallada sigue disponible con los identificadores del proyecto y documento y las siguientes opciones.

```json
{
  "previewId": "<PREVIEW_ID>",
  "format": "entries"
}
```

No combines `format: "summary"` con `cursor` ni `offset`. El recibo está vinculado a la previa concreta y a la integridad del plan almacenado.

**Distingue las previas de parches de las previas Markdown.** La confirmación Markdown utiliza `previewId`. La aplicación de un parche resumido utiliza además `reviewReceipt`.

### 7.3. Lectura económica de documentos

Las herramientas `script_outline` y `read_script` admiten `includeMetadata: true`.

Para obtener identidad, autores y datos de concurrencia, prioriza `script_outline`. Reserva `read_script` para los casos que requieran consultar el contenido, historial, personajes o estado editorial detallado.

## 8. Selección de herramientas según la tarea

| Tarea | Herramienta recomendada |
|---|---|
| Descubrir proyectos | `studio_projects` |
| Descubrir episodios | `studio_episodes` |
| Obtener identidad y bases | `script_outline` con `includeMetadata: true` |
| Integrar maestro Markdown aprobado | `import_script_markdown` |
| Simular integración | `dryRun: true` y `reusePreview: true` |
| Corregir ambigüedades | `import_script_markdown` con `previewId`, `dryRun: true` y `speakerMap` |
| Confirmar integración | `import_script_markdown` con `previewId` y los identificadores del paso 5 |
| Integrar revisión JSON | `import_script_revision` |
| Comprobar revisión JSON | `preview_script_revision` |
| Edición estructural parcial | `preview_script_patch` con `format: "summary"` |
| Auditoría detallada | `preview_script_patch` con `format: "entries"` |
| Aplicar parche | `apply_script_patch` |
| Correcciones pequeñas de texto | `edit_script_blocks` |
| Consultar fichas | `project_characters` |
| Comprobar una solicitud | `script_request_status` |
| Recuperar publicación pendiente | `save_script` |

Evita utilizar cientos de operaciones de parche para sustituir episodios completos cuando exista un maestro Markdown aprobado.

## 9. Resultados de las pruebas realizadas por Codex

### Desarrollo local

| Comprobación | Resultado |
|---|---|
| TypeScript | Aprobado |
| Pruebas unitarias | 202 aprobadas y una prueba privada omitida |
| Comprobaciones de integración | 118 aprobadas |
| Pruebas del mecanismo de despliegue | 8 aprobadas |
| Compilación Worker | Aprobada |
| Revisión independiente | Completada y correcciones verificadas |
| Publicación Cloudflare | Completada al 100 % del tráfico |
| Catálogo MCP | Verificado |

Las pruebas incluyeron preservación de IDs, identidad editorial, conversión de diálogos y estructuras, alias ambiguos, personajes incidentales, caducidad y aislamiento de previas, alteración del almacenamiento temporal, confirmaciones simultáneas y recuperación tras pérdida de respuesta.

También se probaron cambios de catálogo, ediciones concurrentes por WebSocket, cambios de workflow, revocación de permisos, recuperación de fallos de Drive, reintentos después de 110 notas posteriores y verificación de entrega vigente en Final.

### Ensayo sobre el MCP real

Los siguientes identificadores son referencias históricas del ensayo. No deben convertirse en valores predeterminados de una skill ni utilizarse para escribir durante esta actualización.

| Dato | Valor |
|---|---|
| Proyecto | Verificación colaborativa · técnica |
| ID del proyecto | `b25e23ee-a59f-4423-b004-8b66008d19d8` |
| Documento | MCP 1.19 · El laboratorio de cobre · NO CANON |
| ID del documento | `236a0067-f3ca-4944-8d0b-800da1bcab23` |
| SHA-256 del maestro Markdown | `cbc88e0c51ca2bcd8ae4bd1079ca28af957ad90760c55bd7b8bcb221579130f5` |

El título conserva «MCP 1.19» porque se reutilizó el mismo documento en la prueba de la versión 1.20.0.

### Resultado real de MCP 1.20.0

| Comprobación | Resultado |
|---|---:|
| Tamaño del Markdown | 41.655 bytes |
| Escenas | 25 |
| Bloques | 921 |
| IDs de escenas conservados | 25/25 |
| IDs de bloques conservados | 921/921 |
| Diferencias al reimportar | 0 |
| Advertencias | 0 |
| Transmisiones del Markdown | 1 |
| Respuesta de simulación | 844 bytes |
| Respuesta de confirmación | 908 bytes |
| Duplicaciones por reintento | 0 |
| Guardado confirmado | Sí |

La confirmación quedó registrada una vez en el historial. Como el contenido era idéntico, el servidor reconoció que el editable y el Word existentes seguían vigentes. Conservó el hash y no fue necesario volver a subir los archivos. El otro capítulo del proyecto técnico conservó su hash.

### Medición de tokens del MCP alojado

**Codificador `o200k_base`**

| Operación | Solicitud | Respuesta | Total |
|---|---:|---:|---:|
| Índice | 70 | 1.584 | 1.654 |
| Simulación | 14.107 | 365 | 14.472 |
| Confirmación | 115 | 373 | 488 |
| **Total** | **14.292** | **2.322** | **16.614** |

**Codificador `cl100k_base`**

| Operación | Solicitud | Respuesta | Total |
|---|---:|---:|---:|
| Índice | 69 | 1.610 | 1.679 |
| Simulación | 17.666 | 360 | 18.026 |
| Confirmación | 116 | 372 | 488 |
| **Total** | **17.851** | **2.342** | **20.193** |

Las mediciones se realizaron con `tiktoken` 0.14.0 sobre el JSON compacto del nombre y los argumentos de cada llamada y el texto JSON de las respuestas del servidor real. El total cubre índice, simulación y confirmación. Las comprobaciones adicionales del ensayo se realizaron por separado.

**Importante para Claude.** Estos valores corresponden a los codificadores indicados. No son una medición directa del tokenizador de Anthropic ni incluyen instrucciones internas, razonamiento, contexto conversacional, transporte o facturación adicional del cliente.

El objetivo operativo continúa siendo mantener las integraciones por debajo de 25.000 tokens siempre que el tamaño y la complejidad del maestro lo permitan. El resultado de este episodio no garantiza ese consumo para cualquier guion.

## 10. Limitaciones pendientes

La implementación se ha comprobado con material sintético en el proyecto técnico autorizado.

Queda pendiente la prueba de paridad editorial con los siguientes archivos privados originales.

- `conv.py`.
- Maestro Markdown de *La Llorona* T01E06 M011.
- Revisión integrada `.cgs.json`.
- Catálogo completo de personajes del proyecto correspondiente.

El episodio sintético reproduce el volumen de 25 escenas y 921 bloques. Acredita el rendimiento, el funcionamiento y la integridad del flujo probado.

**Todavía no se ha demostrado la equivalencia completa con la gramática original de `conv.py` para M011.**

Conserva `conv.py` y sus referencias como recurso de comparación y diagnóstico hasta completar esa verificación. Mantén las herramientas de conversión anteriores que sigan siendo necesarias para casos especiales o recuperación.

## 11. Archivos de referencia actualizados en GitHub

Consulta especialmente los siguientes archivos de `main`. Los commits de la sección 1 permiten recuperar el estado exacto de la implementación al cierre de la sesión.

### Documentación y skills

- [skills/infinity-script-production/SKILL.md](https://github.com/infinitybrooo/Script/blob/main/skills/infinity-script-production/SKILL.md)
- [skills/infinity-script-production/references/conector.md](https://github.com/infinitybrooo/Script/blob/main/skills/infinity-script-production/references/conector.md)
- [backend/MCP_CLAUDE.md](https://github.com/infinitybrooo/Script/blob/main/backend/MCP_CLAUDE.md)
- [backend/README.md](https://github.com/infinitybrooo/Script/blob/main/backend/README.md)

### Implementación

- [backend/src/mcp.ts](https://github.com/infinitybrooo/Script/blob/main/backend/src/mcp.ts)
- [backend/src/markdown-import.ts](https://github.com/infinitybrooo/Script/blob/main/backend/src/markdown-import.ts)
- [backend/src/markdown-preview.ts](https://github.com/infinitybrooo/Script/blob/main/backend/src/markdown-preview.ts)
- [backend/src/script-import.ts](https://github.com/infinitybrooo/Script/blob/main/backend/src/script-import.ts)
- [backend/src/script-room.ts](https://github.com/infinitybrooo/Script/blob/main/backend/src/script-room.ts)
- [backend/src/patch-storage.ts](https://github.com/infinitybrooo/Script/blob/main/backend/src/patch-storage.ts)
- [backend/src/mcp-structural-tools.ts](https://github.com/infinitybrooo/Script/blob/main/backend/src/mcp-structural-tools.ts)

### Pruebas y medición

- [backend/tests/markdown-import.test.ts](https://github.com/infinitybrooo/Script/blob/main/backend/tests/markdown-import.test.ts)
- [backend/tests/markdown-preview.test.ts](https://github.com/infinitybrooo/Script/blob/main/backend/tests/markdown-preview.test.ts)
- [backend/tests/run-workerd-mcp.mjs](https://github.com/infinitybrooo/Script/blob/main/backend/tests/run-workerd-mcp.mjs)
- [backend/tests/run-workerd-workflow.mjs](https://github.com/infinitybrooo/Script/blob/main/backend/tests/run-workerd-workflow.mjs)
- [backend/scripts/measure-markdown-tokens.py](https://github.com/infinitybrooo/Script/blob/main/backend/scripts/measure-markdown-tokens.py)

## 12. Encargo final para Claude

Actualiza las skills y referencias de trabajo que tengas instaladas o almacenadas en tus proyectos, incluyendo las que contengan procedimientos antiguos de integración.

Localiza especialmente instrucciones que todavía indiquen lo siguiente.

- Generar obligatoriamente un JSON CGS completo para integrar Markdown.
- Utilizar parches estructurales para sustituir episodios completos.
- Recorrer obligatoriamente todas las páginas de cualquier previsualización.
- Descargar el guion completo para conocer autores e identidad.
- Reenviar el maestro después de una simulación reutilizable.
- Utilizar referencias a MCP 1.18.0 o anteriores como versión vigente.

Sustituye esos procedimientos por los contratos actuales cuando corresponda. Conserva el recorrido paginado para auditorías detalladas y el procedimiento convencional para clientes que todavía lo necesiten.

### Normas editoriales que deben mantenerse

- Fidelidad al maestro aprobado.
- Preservación del texto y la voz de los personajes.
- Continuidad narrativa y canon.
- Identidad de los personajes y separación de repartos entre proyectos.
- Conservación de IDs.
- Resolución explícita de ambigüedades.
- Autorización editorial.
- Verificación del guardado.
- Protección frente a conflictos colaborativos.

La optimización del consumo de tokens no autoriza a reducir los controles editoriales ni a omitir verificaciones necesarias.

Antes de dar por terminada la actualización, comprueba mediante `studio_status` y el catálogo disponible que tu conexión reconoce MCP 1.20.0 o una versión posterior compatible y los campos `reusePreview`, `previewId` y `speakerMap`.

Si el cliente conserva un catálogo anterior, indica que es necesario actualizar o reconectar el conector. Si no tienes acceso al repositorio, al conector o a alguna skill, deja constancia de la limitación y distingue las comprobaciones realizadas de las pendientes.

**No realices importaciones, modificaciones de capítulos ni cambios de personajes durante esta actualización de skills.** El objetivo es actualizar los procedimientos y conocimientos de trabajo.

### Informe de entrega solicitado

1. Qué skills has actualizado.
2. Qué archivos de referencia has modificado.
3. Qué procedimientos antiguos has sustituido.
4. Qué instrucciones conservas por compatibilidad.
5. Qué limitaciones permanecen pendientes.
6. Si el conector de Claude reconoce correctamente las funcionalidades de MCP 1.20.0.

---

**Fin del informe de Codex · Infinity Script MCP 1.20.0**
