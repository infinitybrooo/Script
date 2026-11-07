# Android 0.1.5 · actualizaciones privadas OTA con instalación manual

> Registro histórico de 0.1.5. R2 y la apertura del instalador se habilitaron en [0.1.6](UI_R2_0.1.6_1.3.6.md). Las limitaciones y el proveedor descritos abajo corresponden a aquella entrega.

Implementación autorizada después del rediseño exterior. Windows conserva su instalación 1.3.5 y su editor. No se implementó un actualizador Windows.

## Uso

1. Instalar [0.1.5 desde el Drive oficial](https://drive.google.com/file/d/1fRgXOR91G9BdPy78m1D7K3yUgn9kO9UK/view) sobre la APK anterior, sin desinstalarla. Es el primer paquete que incluye este mecanismo; las APK antiguas necesitan esta instalación inicial manual.
2. Abrir **Mi cuenta → Actualizaciones** e iniciar sesión con una cuenta autorizada del estudio.
3. Pulsar **Buscar actualizaciones**. Una versión posterior habilita **Descargar APK**.
4. La app verifica tamaño/SHA-256 y comprueba paquete, versión y certificados del archivo y la instalación existente mediante PackageManager.
5. **Guardar APK para instalar después** abre el selector de archivos oficial de Android (SAF). El usuario elige el destino y, cuando quiera, instala desde Archivos. Android hace su comprobación criptográfica final y controla cualquier autorización para instalar desde esa fuente.

No hay instalación automática, privilegios de dispositivo, permiso de instalación de paquetes ni acceso amplio al almacenamiento. La descarga se realiza a caché privada. Cancelar, perder sesión o recibir un archivo inválido no modifica los guiones.

## Arquitectura activa

`MAUI → API autenticada del editor → catálogo D1 → Drive oficial privado`

La API y el almacén de guiones siguen separados de la página de CheatGuys!. Las APK se guardan en `Infinity Script — APK privadas`, fuera de las temporadas. El Worker transmite el archivo sin cargarlo entero en memoria, sin URL pública ni token en parámetros. Cada consulta/descarga requiere una sesión activa del estudio.

**R2 no está activado:** Cloudflare devolvió el código 10042 al listar buckets. No se activó facturación ni se creó un bucket. Se implementó y probó `R2ApkStore`; conectarlo requiere que el propietario habilite R2, cree un bucket privado, añada un binding al Worker y pase el adaptador a `androidReleases`. El cliente y el formato de catálogo no cambian. No se presentan estos pasos como realizados.

El proveedor Drive verifica carpeta oficial, versión del archivo, tamaño y SHA-256 proporcionado por Google. Si cambia un artefacto ya publicado, la descarga se bloquea. No se sobrescriben artefactos publicados: una versión nueva debe usar su propio archivo y versionCode superior.

## Módulos y configuración

- `app/Client/AndroidUpdates.cs`: política de actualización, cliente HTTP dedicado, límite de manifiesto, streaming, hash, cancelación y limpieza de parciales.
- `app/Mobile/Exterior/AndroidUpdatesPage.cs`: estados de comprobación/descarga/verificación/cuenta; descargas y guardado exclusivamente por acción del usuario.
- `app/Mobile/Platforms/Android/VerifiedApkExport.cs`: paquete/certificado y exportación SAF mediante Activity interna no exportada.
- `AccountRecovery.cs`: acceso a Actualizaciones; `ExteriorViews.cs`: estado de botones gestionado por la página. No se modifican el editor ni sus herramientas.
- `backend/src/android-releases.ts`: autorización, manifiesto, publicación administrativa, retirada y proveedores.
- `backend/migrations/0010_android_releases.sql`: tabla e índice nuevos; no cambia guiones ni tablas de sesiones.
- `app/AndroidReleaseOperations.cs` y `tools/AndroidReleaseOperator`: operaciones de administrador por el servicio normal de cuenta; no exportan sesiones ni credenciales.
- `tools/Build-AndroidPrivate.ps1`: firma explícita del archivo final, certificado original obligatorio y rechazo si falta la clave existente. No genera otra firma.

Se mantuvieron identificador `studio.infinitybrothers.script`, firma original, .NET MAUI 10.0.120, API mínima 29, arm64/x64 y las opciones JNI/AOT de estabilidad. Versión 0.1.5 / versionCode 6. **Sin dependencias nuevas.**

La migración 0010 se aplicó al D1 exclusivo del editor. Worker desplegado: `d689ceec-17f2-4067-af7f-a2f642ced9df`. No se cambió Wrangler, OAuth ni la página de CheatGuys!.

## Contrato y seguridad

- `GET /v1/android/releases/latest?channel=stable`: versión actual o `release:null`. Metadatos sin ubicación del proveedor ni credenciales.
- `GET /v1/android/releases/{id}/apk`: archivo autenticado y sin caché pública. No acepta redirecciones de Drive ni descargas Range; una interrupción se reintenta completa.
- `POST /v1/admin/android/releases`: solo administrador, comprueba artefacto, publica de forma monotónica y registra actividad.
- `POST /v1/admin/android/releases/{id}/revoke`: impide nuevas descargas. Retirar la última versión no hace reaparecer silenciosamente otra más antigua.
- Canal estable para cuentas activas; beta restringido a administradores por ahora.
- La app conserva el mayor versionCode comprobado y rechaza catálogos anteriores. No obliga a instalar.
- SHA-256 del APK final: `0f8f08b1d51eba8f371e19730cec1692241a98bbcd184bad3c6a7a3539d8d586`.
- Certificado SHA-256: `5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218`.

El manifiesto usa HTTPS y autorización; no tiene una firma independiente de distribución. La autenticidad del binario se ancla al certificado original de la APK y a la verificación final del instalador Android. Una rotación de certificado exige una etapa explícita; no se acepta una nueva clave enviada dentro del manifiesto.

La retirada no puede borrar una copia que el usuario ya exportó ni desinstalar aplicaciones. Las copias locales de guiones no se eliminan por un error OTA. La exportación SAF no equivale a haber instalado el archivo.

## Pruebas ejecutadas

- [Backend: 51 pruebas, cero fallos](ota-0.1.5-evidence/backend-tests.txt); ocho casos nuevos cubren privacidad, roles, binario exacto, manipulación de metadatos, monotonía, retirada, cambio de artefacto y R2 no configurado/adaptador.
- [Cliente: 50 comprobaciones](ota-0.1.5-evidence/client-tests.txt), incluidas cancelación, corrupción, truncado, tamaño excesivo, replay, certificado/paquete inválido, redirección, sesión 401 y catálogo excesivo.
- Compilación MAUI Release y herramienta de operación: sin errores. Firma final verificada con apksigner antes de entregar.
- Actualización `adb install -r` de la APK final y arranque frío en [Android 10](ota-0.1.5-evidence/android10-launch.json) y [Android 16](ota-0.1.5-evidence/android16-launch.json). Los archivos locales del emulador permanecen; el paquete y firma son compatibles con la instalación anterior.
- Interfaz nativa observada en Android 16: cuenta, Actualizaciones, estado sin sesión y acción de reingreso visible sin modal que bloquee.
- Publicación real usando la sesión administrativa Windows vigente; [descarga real de 64.992.974 bytes a través de la API](ota-0.1.5-evidence/real-download.json), con el mismo SHA-256 del archivo final. No se reutilizó Drive para escritorio.
- `git diff --exit-code` contra el cierre del rediseño: editor Windows, editor Android, herramientas, fichas y núcleo sin cambios.

![Actualizaciones Android: reingreso disponible](ota-0.1.5-evidence/android-updates-signin.png)

## Errores encontrados y corregidos

1. La compilación incremental reutilizó una APK firmada con la clave debug. Se retiró la copia de prueba antes de activar cualquier versión y se reforzó la firma final y su comprobación obligatoria. La APK entregada tiene el certificado original.
2. Workerd rechazó `redirect:error` aunque pasaba TypeScript. Se sustituyó por `manual`, rechazando respuestas no exitosas sin seguir redirecciones. La publicación y descarga reales pasaron después.
3. Errores iniciales de asignación de controles en C# y de resultados del mock transaccional se corrigieron antes de las comprobaciones finales.

## Límites y pendientes

- Pendiente el ciclo completo Google → descargar → guardar en SAF → instalar manualmente en Poco X7, Motorola G75 y Tab S6 Lite. No se transfirieron sesiones a los emuladores ni se eludió Google para simular esa aceptación.
- La comprobación nativa de archivo y la Activity SAF están compiladas, pero no se declara probado el guardado/instalación desde un móvil autenticado real.
- R2, renovación/reanudación parcial de descargas y un manifiesto firmado aparte siguen pendientes. La app funciona con el proveedor privado activo.
- El actualizador de Windows es una fase distinta. Su editor e instalación no cambian en esta etapa.

## Operación de futuras versiones

1. Incrementar versionCode y versión visible; compilar con `tools/Build-AndroidPrivate.ps1`. Exigir el certificado original y verificar el paquete con herramientas Android antes de publicar.
2. Subir un archivo nuevo a la carpeta oficial y preparar un manifiesto basado en sus bytes reales.
3. Con un administrador ya conectado en Windows: `dotnet run --project tools/AndroidReleaseOperator -c Release -- publish <manifest.json> <resultado.json>`.
4. Verificar descarga: `dotnet run --project tools/AndroidReleaseOperator -c Release -- verify <carpeta nueva> <resultado.json>`.
5. Conservar evidencia y respaldar el código. Nunca incluir sesiones, claves o contraseñas en un manifiesto o comando.

Referencias técnicas: [SAF de Android](https://developer.android.com/training/data-storage/shared/documents-files), [PackageManager](https://developer.android.com/reference/android/content/pm/PackageManager), [metadatos SHA-256 de Drive](https://developers.google.com/workspace/drive/api/reference/rest/v3/files) y [API Workers de R2](https://developers.cloudflare.com/r2/api/workers/workers-api-reference/).
