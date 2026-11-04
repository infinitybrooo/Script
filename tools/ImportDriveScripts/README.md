# Preparación de editables desde Drive

Herramienta de operador para el cierre documental de la etapa 2. Reutiliza `ImportReview`, `DocxImporter`, `ProjectCodec` y `ProjectStore` del editor; no añade dependencias ni usa credenciales.

```powershell
dotnet run --project tools/ImportDriveScripts -c Release -- prepare "<guiones de Drive para escritorio>" "<carpeta de la descarga de Drive>" "<destino separado>" "<studio-catalog.json>"
dotnet run --project tools/ImportDriveScripts -c Release -- verify "<destino>"
# Con el editor cerrado y después de revisar INVENTARIO.json:
dotnet run --project tools/ImportDriveScripts -c Release -- register "<destino>" "<studio-catalog.json>"
```

- `prepare` conserva los originales, reutiliza los DocumentId de editables previos cuando coincide su fuente y deriva IDs estables para documentos nuevos. Las copias idénticas comparten un editable y aparecen como alias en el inventario.
- Separa temporadas, episodios, compilados, entregas anteriores, variantes de Drive y borradores previos. Los archivos estándar/índice quedan como referencias.
- Los bloques dudosos se conservan como recursos importados con sus SourceLines intactas. No se resuelve su clasificación por inferencia; los `.revision.json` registran preguntas y BlockId.
- `verify` compara SHA-256 de todas las fuentes y salidas y valida identidad, pertenencia al proyecto, esquema y unicidad de DocumentId.
- `register` bloquea el catálogo, conserva su copia anterior y añade referencias a los editables, sin duplicarlos en una segunda biblioteca. Es repetible para documentos ya registrados en la misma ubicación.
- `refine` usa los mismos argumentos que `prepare` y solo permite corregir una preparación todavía no registrada. Antes comprueba todas las huellas del inventario; conserva DocumentId y genera respaldo de los archivos sustituidos. Se utiliza para afinar el lector contra el lote real antes de entregarlo.
- Un lote con REGISTRO.txt ya se considera cerrado y no se vuelve a preparar encima. Para otra actualización se necesita un destino nuevo y una revisión de versiones; no sobrescribir guiones editados.
- La unidad montada y la descarga web pueden diferir. Se conservan las variantes con contenido distinto. Un acceso `.gdoc` no legible ni incluido en la descarga se registra como pendiente, sin inventar su contenido.

Los datos, inventarios privados y catálogos no deben subirse a GitHub. El guardado en la unidad montada usa Drive para escritorio; no demuestra sincronización del backend ni ausencia de conflictos entre colaboradores.
