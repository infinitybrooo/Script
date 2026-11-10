# Importación estructural de revisiones de Word desde Work

El conector original solo permitía modificar bloques existentes. Una revisión de Word puede añadir escenas y bloques y cambiar su orden; no se puede integrar fielmente mediante esa herramienta.

## Operación autenticada

`import_script_revision` recibe ProjectId, DocumentId, requestId UUID, expectedHash, expectedFingerprint y revisionJson (CGS SchemaVersion 5, máximo 1,8 MB UTF-8). Antes de ejecutarla hay que comparar el Word aprobado con el capítulo registrado, conservar IDs reconocibles y validar el contenido convertido. La herramienta no interpreta Word ni decide correspondencias narrativas.

- La identidad del capítulo y los perfiles existentes no se pueden sustituir mediante esta operación.
- Se comprueban permisos, referencias de personajes, tipos, tamaños e IDs únicos.
- El hash y la huella del estado compartido evitan reemplazar cambios posteriores a la lectura. La huella vuelve a comprobarse dentro de la transacción tras las operaciones asíncronas.
- La sustitución de la estructura, el historial y el recibo idempotente se guardan en una sola transacción de ScriptRoom. Los elementos retirados permanecen disponibles para referencias históricas, fuera de la estructura activa.
- El autor es la cuenta autenticada; la procedencia del cambio se registra como `ChatGPT Work · importación Word`. No se suplanta la identidad de una persona.
- La instantánea se transmite a los clientes nativos y se publica por la ruta habitual de parejas editable/Word. Si falla Drive, el cambio compartido queda registrado y se reintenta `save_script`, sin repetir la importación con otro requestId.
- Los metadatos de importación se conservan en la sala para que posteriores guardados y reintentos mantengan los personajes nuevos y la procedencia.

## Archivos

- `backend/src/script-import.ts`: validación de la revisión completa.
- `backend/src/mcp.ts`: esquema, autorización, publicación y recuperación.
- `backend/src/script-room.ts`: operación atómica, metadatos, recibo e historial.
- `backend/tests/mcp.test.ts`: validaciones y límites de identidad.
- `backend/tests/run-workerd-mcp.mjs`: importación estructural, conflictos, permisos, historial y reintento con workerd real y Google/Drive simulados.

## Verificación ejecutada el 9 de noviembre de 2026

`npm run check` correcto; 67 pruebas unitarias y 13 comprobaciones de integración correctas. Estas últimas utilizan D1/ScriptRoom/WebSockets locales y Google/Drive simulados: no equivalen a una importación de un guion real.

Worker independiente desplegado: versión `7c991b6e-4254-4e91-bc1b-03f4f950657a`. Sin nuevas dependencias, cambios de permisos OAuth ni migraciones D1; la tabla de metadatos de ScriptRoom se crea de forma aditiva.

## Primera revisión real preparada

CheatDelivery!, T2 E12: Word de 30 escenas frente a 17 escenas en el editable registrado. Preparación local validada: 1.337 bloques; conserva 16 IDs de escena y 585 IDs de bloque. Se comprobó la igualdad exacta y ordenada de los párrafos del cuerpo respecto al Word. La nota vocal de portada se conserva en Status. El archivo original permanece intacto.

**Estado al guardar este documento:** la revisión real todavía NO se ha aplicado ni publicado. Se solicitó Actualizar herramientas en el complemento; este chat aún expone las seis herramientas anteriores, sin `import_script_revision`. Continuar en un turno con la herramienta disponible, releer el capítulo y verificar su base antes de importar. No usar escritura directa en Drive o SQL para simular una intervención de Work.
