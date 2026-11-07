# Imágenes compartidas e iconos — Windows 1.4.0 / Android 0.2.0

## Cambios

- El retrato de personaje sustituye a las iniciales. Si falta o no se puede decodificar, se muestran las iniciales. Se corrigió la superposición con imágenes transparentes en Windows y Android.
- Carátulas de producción y referencias de personajes se comparten mediante la API autenticada del estudio. Se conservan en la base de datos privada del editor, separadas de los documentos y de los Word originales.
- Las imágenes locales existentes se incorporan sin sustituir una revisión compartida más reciente. La primera incorporación real publicó y verificó **1 carátula y 4 imágenes de personajes**. La repetición no creó versiones duplicadas.
- Consulta de cambios cada 30 segundos, al recuperar conexión y al abrir las vistas correspondientes. Los cambios pendientes se conservan localmente y las subidas tardías no sustituyen una selección posterior. Los conflictos de revisión se mantienen pendientes y requieren volver a elegir la imagen para confirmar la intención.
- Los proyectos tienen imágenes y revisiones independientes. Lectores pueden consultar imágenes de sus proyectos autorizados; solo administradores y editores autorizados pueden modificarlas. Se admiten PNG/JPEG, con un límite explícito de tamaño y control de versión.
- Se conserva el logo oficial, sin redibujarlo. El ICO contiene tamaños 16, 20, 24, 32, 40, 48, 64, 96, 128 y 256. Windows selecciona una trama adecuada a la densidad en vez de fijar la primera de 16 píxeles. Cabeceras usan un maestro de 512; Android recibe un maestro de launcher de 1024 y recursos por densidad. La barra lateral ahora usa la marca oficial.

## Código

`app/ProjectCovers.cs`, `ProjectMediaOperations.cs`, `Core/StudioCatalog.cs`, `Mobile/SharedImages.cs`, las bibliotecas exteriores de ambos clientes y `backend/src/project-covers.ts` gestionan la sincronización. `backend/migrations/0011_project_covers.sql` define las tablas nuevas. `tools/IconBuilder` deriva los tamaños del maestro oficial; `WindowTheme.cs` selecciona la trama del ICO.

## Pruebas y entrega

- 105 comprobaciones del núcleo, 65 del cliente compartido y 60 del backend correctas; TypeScript correcto.
- Regresión nativa Windows de recuperación, bibliotecas y retratos: 19 comprobaciones correctas, incluidas imagen válida e imagen dañada. Regresión de presentación: 16 correctas.
- Compilaciones Release correctas. Windows 1.4.0 instalado. Android 0.2.0 instalado y abierto como actualización en emulador API 36. No se repitió una prueba física simultánea entre los teléfonos del usuario.
- Migración real de 1 carátula y 4 imágenes: respuesta de subida y lectura posterior coincidentes. Segunda ejecución idempotente: 0 carátulas y 0 fotos nuevas.
- Esquema aplicado mediante D1 SQL directo. La importación de archivo de Wrangler devolvió un error de autenticación; la operación D1 normal autorizada completó la creación aditiva. No se ampliaron permisos OAuth ni se modificó la web de CheatGuys.
- [APK privada 0.2.0 en el Drive oficial](https://drive.google.com/file/d/1HzYJifhQFSmMYZMqbbJz0sGhgn_c5F0k/view).
- APK: 64951730 bytes; SHA-256 `aa64f0ab70b464f63d716c2f2da29024ba832bd57837bc325ff080030aadf80a`; código 11; firma original `5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218`.
- Publicación por el R2 privado existente y verificación de la descarga completa mediante el Worker autenticado.

Las imágenes compartidas corresponden al mismo proyecto y a identificadores de personaje existentes. La sincronización de imágenes no cambia automáticamente el resto de la ficha ni inventa personajes. Se necesita conexión y una sesión autorizada para descargar cambios nuevos; la copia local sigue disponible.
