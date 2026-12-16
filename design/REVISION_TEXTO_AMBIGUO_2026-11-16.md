# Revisión de texto sin clasificar · CheatGuys! · 16/11/2026

Se revisaron los 89 guiones registrados de CheatGuys! y se resolvieron 7,338 bloques marcados como «Sin clasificar» en 76 capítulos. Los otros 13 conservaron su revisión oficial. Los 76 editables y sus Word se publicaron en el Drive oficial y se descargaron completos para comprobar sus hashes. Los archivos guardados tienen cero bloques pendientes según el criterio del editor.

## Qué se incorporó

Se recuperó la función de parlamentos con encabezado y CharacterId explícitos; se distinguieron HUD, texto visible, acciones y aperturas/cierres de secuencia. Se conservaron SpeakerCue y las variantes del personaje, por ejemplo AKANE EN RIKA. Las modalidades V.O., O.S., teléfono y pensamiento se corresponden con las indicaciones expresas del original.

La revisión contextual detectó rótulos, contactos de teléfono y textos gráficos que el importador había convertido en supuestos personajes. Se separaron 80 fragmentos cuando una misma importación había unido un rótulo con el párrafo de acción siguiente. Todos los IDs originales siguen presentes y en el mismo orden relativo; las escenas conservan identidad y orden. Los nuevos IDs corresponden exclusivamente a esos fragmentos separados.

Clasificación de los 7,338 bloques originales: 6,787 diálogos; 299 HUD; 195 textos de pantalla; 16 aperturas y 33 cierres de secuencia; 7 acciones; 1 encabezado de personaje identificado mediante el estilo nativo Character. Los 80 fragmentos adicionales conservan sus líneas de procedencia.

Las líneas de origen mantienen el texto y formato importado. La comprobación conserva todos los párrafos de origen, salvo la sustitución expresamente confirmada del encabezado duplicado de Akane. Los catálogos y perfiles originales permanecen conservados; Akane se incorporó al catálogo de ese documento con su ID global existente.

## Confirmación del autor

Cheats and Dragons! · T1 E12 · escena 9 · bloque 7e2aec7d-7561-40ce-bc87-d65dc7c1aad4: el autor confirmó «si, es akane» después de consultar la escena completa.

El parlamento «Entonces aquí tienen sus estadísticas básicas…» quedó como Dialogue, CharacterId=akane y SpeakerCue=AKANE. Se sustituyó el encabezado que duplicaba la frase por AKANE y se mantuvo íntegro el parlamento. Una comprobación del Word oficial descargado verifica que la frase aparece una sola vez y bajo AKANE.

## Estado y comprobaciones

- 89 guiones inventariados; 76 actualizados y 13 con el mismo hash oficial de antes.
- 7,338 bloques originales resueltos; 80 fragmentos nuevos; cero IDs originales eliminados.
- Todas las escenas y todos los perfiles originales preservados.
- Los 76 capítulos modificados siguen en la etapa de producción Borrador y conservan su versión de etapa. La corrección no realizó transiciones ni asignaciones administrativas.
- Parejas CGS/Word descargadas íntegramente y verificadas por SHA-256. El inventario oficial final coincide con los hashes de los archivos comprobados.
- Cada editable descargado coincide con la revisión propuesta en todos sus campos, excepto los campos esperados Revision y UpdatedAt.
- Lecturas MCP posteriores de CheatSwap!, CheatRift! y CheatOnAir! confirman guardadoDrive=true, Borrador y cero bloques sin clasificar en las escenas comprobadas. La atribución de Akane también se comprobó desde MCP.
- El operador usa la autenticación nativa del editor, revisiones por bloque, versión de etapa y fingerprint. Guarda comandos y confirmaciones para recuperar una publicación sin repetir la edición.

## Incidencia de cuota y resolución

El lote alcanzó el límite diario de escrituras de Durable Objects del plan gratuito. Se habían verificado 33 capítulos; CheatManager! tenía cambios aceptados y publicación pendiente, y los otros 42 seguían intactos. Se conservaron los comandos, confirmaciones, propuestas y archivos anteriores.

La prueba en vivo confirmó que, en ese estado, el proveedor también rechazaba la consulta SQL inicial de las salas. Un ajuste de arranque no lo resolvió; se restauró la versión validada del Worker 09bf692a-486e-47fc-9056-69864379dd57 y sus fuentes exactas. Los namespaces y datos se conservaron.

El autor activó Workers Paid. La lectura volvió a funcionar, se recuperó únicamente la publicación pendiente de CheatManager! sin repetir su edición, y los 42 capítulos restantes se completaron. El estado de reanudación figura COMPLETE; el lote queda terminado. Los límites documentados están en [Cloudflare Durable Objects](https://developers.cloudflare.com/durable-objects/platform/pricing/).

## Archivos

- revision-por-capitulo.csv: temporada, episodio, título, ID permanente, número de bloques resueltos, fragmentos y enlaces oficiales a editable/Word.
- verificacion.json: resumen de las comprobaciones finales.
- PANORAMA_CHEATS_AND_DRAGONS_T1E12_ESCENA09.md: contexto completo de la atribución confirmada.
- Pruebas: preservación de párrafos e IDs, Word de Akane, guardados por documento y confirmaciones en vivo.

Las fuentes de los guiones anteriores, snapshots, planes por bloque, comandos y confirmaciones quedan respaldados en work/ambiguous-text-2026-11-16 del chat. Las herramientas añadidas están en app/ScriptReviewOperations.cs y tools/ScriptReviewOperator. El cambio es de datos de los guiones y utiliza tipos ya existentes en Windows y Android. Al sincronizar la biblioteca se recuperan las revisiones guardadas.
