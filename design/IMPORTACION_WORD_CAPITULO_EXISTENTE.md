# Importar Word en un capítulo existente

9 de noviembre de 2026. Windows 1.4.1 / Android privado 0.2.2 (13).

Único cambio funcional: al convertir un Word reconocido como guion, elegir capítulo nuevo o actualizar uno existente. La lista muestra proyecto, temporada, episodio y título. En Windows incluye la biblioteca local; Android consulta los capítulos del estudio con sesión iniciada. Un Word común sigue abriéndose como lectura.

La actualización pide confirmación, conserva DocumentId, ProjectId, título, clasificación, autores y fichas. Conserva IDs de escenas con el mismo encabezado y bloques reconocidos; crea IDs para los elementos nuevos. Copia el contenido anterior a ImportBackups (Windows) o Recuperación (Android), permite deshacer y utiliza el mecanismo compartido y la API de guardado existentes. El Word fuente queda intacto. No publica si no puede verificar colaboración o resolver un conflicto. La opción de capítulo nuevo no permite pisar la ruta de un capítulo ya registrado.

Las importaciones grandes usan lotes de hasta 500 cambios, límite del servidor existente; layout se envía después de sus elementos. No se modificó el backend ni se ejecutaron migraciones o cambios de configuración de Drive.

## Verificaciones ejecutadas

- Núcleo: 112 comprobaciones aprobadas, incluyendo identidad, fichas, IDs, origen intacto, estructura compartida y lotes.
- Cliente compartido: 65 comprobaciones aprobadas.
- Windows instalado: 9 comprobaciones mediante `--verify-word-chapter`, con Word sintético y biblioteca aislada: cancelar, actualizar, identidad, contenido, respaldo, ausencia de duplicados, original intacto, deshacer, protección de ruta y creación independiente.
- Windows compilado/publicado e instalado localmente, sin dependencias nuevas.
- Android compiló; no se comprobó este flujo con una cuenta de producción ni en un teléfono físico. El resultado de distribución se registra fuera del código, junto a los artefactos de la versión.

No se reemplazó ningún episodio real durante estas pruebas. No constituye una aprobación editorial del texto importado.

## Archivos

`Core/WordChapterUpdate.cs`, `WordChapterImport.cs`, `DocumentTabs.cs`, `SourceOpening.cs`, `StudioLibrary.cs`, `Mobile/WordChapterImport.cs`, `Mobile/CharactersAndFiles.cs`, `Mobile/StudioLibrary.cs`; lotes en `Core/SharedScript.cs`, `NativeCollaboration.cs`, `Client/LiveSession.cs` y `Mobile/LivePages.cs`.

## Distribución

Windows 1.4.1 instalado y verificado. Android 0.2.2: APK firmada original, arm64-v8a/x86_64, Android 10+, ZIP y ELF de 16 KB verificados. R2 privado recibió la APK y se descargó otra copia idéntica en tamaño y SHA-256. La activación OTA no se completó: la herramienta autenticada rechazó la publicación porque no hay una sesión de administrador vigente. La última OTA activa permanece en 0.2.1. No se solicitó ni extrajo ninguna credencial.
