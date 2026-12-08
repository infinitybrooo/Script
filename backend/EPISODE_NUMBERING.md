
# Renumeración de episodios en Infinity Script

Disponible para administradores en **Biblioteca → Proyecto → Guiones → Temporada → Reorganizar y renumerar episodios**. La pantalla muestra la numeración publicada y permite intercambiar posiciones, editar destinos, desplazar un intervalo, revisar escenas y recuperar operaciones. **Crear provisional** abre el flujo habitual de alta con una etiqueta como 06A. Guarda ese guion en Drive antes de incorporarlo a una renumeración.

## Autoridad e integridad

- El catálogo sigue siendo la pareja api_documents/document_details. La vista episode_number_catalog incluye las reservas pendientes para detectar colisiones. Los CGS siguen usando SchemaVersion 5, con Episode e Identity.Episode coherentes.
- MCP y Windows usan el mismo servicio por proyecto. D1 conserva la vista previa, el requestId, las bases y los resultados de cada documento. Las salas comprueban la huella y el workflow, protegen contra cambios simultáneos y añaden una entrada al historial nativo.
- El servidor prepara las nuevas revisiones en la ruta oficial de cada temporada. Verifica tamaño, MD5, nombre y propiedades de Drive. Mantiene los IDs anteriores como revisiones históricas y enlaza los archivos vigentes desde el catálogo. Los episodios en Final generan también la entrega limpia Word/PDF/Markdown.
- Una transacción D1 cambia todos los números y revisiones. La misma transacción libera y asigna los números que tenían reservas. Durante la operación se reservan las publicaciones y altas del proyecto. Cada sala afectada se reserva al preparar su revisión.
- Las escenas conservan IDs, orden y bloques. Se actualizan los prefijos reconocidos en DisplayNumber, SourceHeading y Heading; se preservan subdivisiones, sufijos y offsets. Un provisional puede usar un único prefijo mnemónico como CL. Al desactivar updateSceneNumbers, DisplayNumber conserva el número visible cuando haga falta. Las referencias persistentes de historial, comentarios y colaboración usan UUID. El texto narrativo y sus líneas importadas permanecen intactos.
- Los minisodios se vinculan por su número original y los especiales con sufijo EXTRA siguen al principal. El flujo trabaja dentro de una temporada. Un número especializado que permanece igual se muestra en la vista previa.

## API y herramientas MCP

La API autenticada recibe POST /v1/projects/{projectId}/episode-numbering/{herramienta}. El proyecto se toma de la URL. En MCP se envía como projectId.

| Herramienta | Argumentos | Resultado |
| --- | --- | --- |
| preview_episode_renumber | projectId y season, mappings [{documentId, expectedEpisode, newEpisode, expectedHash?, expectedFingerprint?, expectedWorkflowVersion?}], shift? {start,end,by}, updateSceneNumbers?, updateExtras?, dryRun? true, updateDriveMetadata? true | Resumen, colisiones, advertencias, vencimiento y primer cursor. Se pueden combinar un intervalo y correspondencias de otros documentos. |
| preview_episode_renumber | projectId, previewId, cursor | Revisión base del capítulo, página de hasta 20 cambios de escena, nombres de Drive y nextCursor. La última página entrega reviewReceipt. |
| apply_episode_renumber | projectId, previewId, reviewReceipt, requestId UUID | Registra una única operación confirmada. La misma solicitud devuelve el estado existente. |
| resume_episode_renumber | projectId, requestId | Prepara una revisión, cambia el catálogo como conjunto o finaliza una sala. Devuelve el progreso durable. |
| episode_renumber_status | projectId, requestId, cursor? | Estado, conteos, errores, enlaces y cursor para paginar los documentos. Usa season en lugar de requestId para obtener el historial reciente. |
| cancel_episode_renumber | projectId, requestId | Inicia la liberación de salas si aún no cambió el catálogo. Usa resume si quedan salas pendientes. Conserva las revisiones históricas y los archivos preparados. |
| restore_episode_renumber | projectId, requestId original | Propone la operación inversa. Comprueba el catálogo, la ocupación y las revisiones vigentes. Revisa y aplica como nueva solicitud. |
| validate_season_numbering | projectId, season, intentionalGaps? [n], verifyPublished?, cursor? | Audita duplicados, huecos, provisionales, reservas y minisodios. Con verifyPublished coteja un editable y un Word por página. |

El servidor captura hash, fingerprint, versión del workflow y revisión colaborativa. Si hay cambios compartidos posteriores al CGS en Drive, guarda el capítulo y genera una vista nueva. Una vista previa dura 30 minutos. Cuando ya existe una operación registrada, su recuperación es independiente de ese vencimiento.

## Caso de aceptación reproducible

El ensayo local genera 24 episodios principales y tres extras con el patrón de CHEATGUYS! T3. CheatLuck! tiene 52 escenas y 1,506 bloques sintéticos. CheatRift! conserva todas sus escenas de prueba. El proyecto oficial se mantiene separado.

Argumentos para preparar una vista del proyecto oficial cuando se autorice la revisión. Resuelve los capítulos con studio_episodes.

~~~json
{
  "projectId": "c4ea7001-11f1-4111-8111-000000000001",
  "season": 3,
  "mappings": [
    {
      "documentId": "519c027e-57d2-4a8f-8d07-e043589c338f",
      "expectedEpisode": "06A",
      "newEpisode": "07"
    }
  ],
  "shift": {"start": 7, "end": 23, "by": 1},
  "updateExtras": true,
  "updateSceneNumbers": true,
  "updateDriveMetadata": true,
  "dryRun": true
}
~~~

Deben aparecer 21 cambios, incluidos 16-EXTRA → 17-EXTRA, 17-EXTRA → 18-EXTRA y 21-EXTRA → 22-EXTRA. Recorre las páginas, compara las bases y conserva el último reviewReceipt. La ejecución oficial requiere una solicitud explícita de renumeración.

## Recuperación

1. Conserva projectId y requestId. Ante timeout, consulta episode_renumber_status. Si el servidor aún no conoce la operación, repite apply_episode_renumber con los mismos argumentos.
2. En staging, el catálogo sigue mostrando la numeración anterior. Ante un fallo transitorio, espera retryAt y reanuda con el mismo UUID. Los archivos verificados se reutilizan. Si cambió una base, cancela y prepara otra vista.
3. En committed, el catálogo apunta a archivos verificados y falta cerrar salas. Reanuda hasta complete y guardadoDrive=true. Otro administrador autorizado puede continuar. El historial conserva la autoría original.
4. Antes del cambio de catálogo, puedes cancelar y continuar la liberación hasta canceled. Después, completa y prepara una reversión si procede.

## Pruebas y despliegue

- En backend ejecuta npm run types, npm run check, npm test y npm run test:integration. Solo numeración con npm run test:integration -- ../artifacts/episode-numbering numbering.
- Compila app/CheatGuys.Script.csproj en Release con .NET 10. Prueba app/Tests y app/Client.Tests. Android usa el catálogo compartido. El administrador nativo se encuentra en Windows.
- La migración D1 0017_episode_renumber.sql añade tablas, vistas y barreras. Conserva SchemaVersion 5. En el entorno oficial usa wrangler d1 migrations list y wrangler d1 migrations apply contra infinity-script-staging. Conserva la versión anterior del Worker y las tablas de recuperación para un rollback operativo. Un rollback de infraestructura requiere que las renumeraciones estén terminadas o canceladas.
- Publica el Worker dedicado con sus assets y bindings vigentes. Comprueba initialize y tools/list en /mcp, una lectura autenticada y la página de administración. Si el espacio de ChatGPT conserva la lista anterior, refresca el catálogo del complemento. Distribuye el editor WPF una vez disponible el Worker actualizado.
