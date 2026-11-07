# Windows 1.3.6 y Android 0.1.6 · interfaz, desplazamiento y R2

Fecha de validación: 6 de noviembre de 2026. Cambios autorizados en la biblioteca Windows y en la interfaz, herramientas y selección de bloques Android. Se conservaron el modelo CGS, los identificadores, los permisos, el editor Windows y los guiones de producción. Sin dependencias nuevas.

## Interfaz implementada

Se compararon las capturas nativas con los conceptos aprobados `ui-ux-2026-11/proposal-evidence/ib-production-oscuro.png` e `ib-android-oscuro.png`.

- Windows: producciones horizontales con carátula cuando hay hasta tres proyectos; rejilla para bibliotecas mayores. Títulos con peso y tamaños definidos, botón Continuar compacto, icono de producción, búsqueda más amplia y recientes con título y metadatos del catálogo. Los estados de Drive y los recuentos son reales.
- Android: inicio con jerarquía tipográfica revisada, navegación con iconos, producciones y documentos locales como filas compactas. Herramientas agrupadas en Escribir, Escenas, Revisar y Compartir; comandos con icono, descripción y separador.
- Se sustituyeron los avisos, confirmaciones, solicitudes de texto y listas de opciones de la app Android por pantallas oscuras `StudioDialog`. Los filtros usan `StudioPicker`; las listas largas permiten búsqueda. Se conservan las cancelaciones, valores iniciales y callbacks. Google, permisos, archivos e instalación conservan las interfaces oficiales del sistema.

![Biblioteca Windows instalada](ui-0.1.6-evidence/windows-biblioteca.png)
![Herramientas Android](ui-0.1.6-evidence/android-tools.png)
![Selector oscuro](ui-0.1.6-evidence/android-menu.png)

## Desplazamiento y escritura

Al seleccionar otro bloque se reconstruía la vista completa y el ScrollView empezaba en cero. `EditorViewport.cs` guarda el desplazamiento por escena y la posición relativa del bloque seleccionado; la vista reconstruida recupera ese anclaje después de medirse. Se descartan restauraciones de vistas anteriores. Escribir sigue modificando el bloque existente y conserva autoguardado y deshacer.

Ensayo nativo en un paquete QA separado, solo Debug/emulador: escena de 35 bloques, desplazamiento hasta el cuarto, selección, teclado y escritura del marcador `QA_SCROLL_016`, cancelación de menús y reapertura tras terminar el proceso. El bloque continuó visible y el marcador quedó en el documento guardado. No se usó un guion de producción para esta prueba. Volver a abrir la app puede comenzar por el primer bloque; el arreglo se refiere a la continuidad durante la edición y navegación de la sesión.

![Cuarto bloque seleccionado sin volver al inicio](ui-0.1.6-evidence/android-block4.png)

## R2 activo y distribución privada

Flujo: **MAUI → Worker autenticado del editor → catálogo D1 → bucket R2 privado**.

- Bucket: `infinity-script-updates-private`, binding `SCRIPT_UPDATES`.
- Worker exclusivo: `infinity-script-api-staging`. Versión desplegada `14b3c897-7d8e-475f-a8d6-7f583e827b62`.
- Acceso r2.dev deshabilitado; sin dominio público ni credenciales de R2 en los clientes. La petición anónima al catálogo devuelve 401.
- Claves de objeto por SHA-256: `android/sha256/<digest>.apk`. La publicación comprueba tamaño y digest declarado en la clave/metadatos, fija el ETag y bloquea reemplazos. El servidor no vuelve a calcular SHA-256 de un archivo de 65 MB; el cliente calcula el digest de todos los bytes descargados y comprueba además paquete, versión y certificado antes de utilizarlo.
- Se migró 0.1.5 de Drive a R2 sin cambiar sus bytes ni su identidad. La operación dejó auditoría `operator:wrangler`; no se atribuyó a una cuenta de usuario. El proveedor Drive sigue disponible como adaptador, pero el catálogo activo usa R2.
- 0.1.6 se publicó mediante la sesión administrativa normal del programa. Identificador: `699323ea-e713-4e7b-ba0a-c34105f3d3cb`; versionCode 7.
- La descarga real autenticada de 65.026.549 bytes pasó SHA-256: `0e7eb4da8234aeda1ad9c6ea0c4d021afe4dbb4519c42e7ecdba75a3c367d863`.
- Certificado original SHA-256: `5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218`.
- [Copia de la APK en Drive oficial](https://drive.google.com/file/d/1VTzvsC72y-qWtYF1tDP7LIG2_lZhFBso/view). Se verificaron la cuenta `infinitybrooothers@gmail.com`, la carpeta de destino y el tamaño recibido. El plugin no devuelve SHA-256 de Drive; la descarga completa con hash se verificó a través de R2/API.

Los guiones siguen almacenados por la API del Drive del estudio. R2 se utiliza para los instaladores. No se modificó la página pública de CheatGuys, OAuth ni sus permisos.

## Instalar una actualización

En **Mi cuenta → Actualizaciones**, Buscar actualizaciones → Descargar e instalar descarga a caché privada y verifica el archivo. Después abre automáticamente una Activity interna no exportada y el instalador oficial de Android. La app guarda el documento antes de abrirlo.

La primera vez Android puede pedir autorizar esta aplicación como fuente de instalación. Después solicita la confirmación de instalación que corresponda al dispositivo. No se requiere buscar manualmente el APK en Archivos. Guardar APK para después continúa disponible. No hay instalación silenciosa ni privilegios de administrador del dispositivo.

Se conserva la firma original y se valida la APK final con apksigner y zipalign, incluida alineación nativa de 16 KB. Esto evita paquetes incompatibles o incompletos; **no garantiza eliminar los avisos de Play Protect**. Google examina también aplicaciones distribuidas fuera de Play. No se deshabilitó ni se eludió esa protección. Una clasificación errónea requiere revisar el aviso concreto y, si procede, presentar una reclamación al proveedor; no se hizo una reclamación ni una publicación en Google Play en esta sesión.

## Comprobaciones y evidencia

- [Backend: 53 pruebas](ui-0.1.6-evidence/backend-tests.txt), todas pasan. Incluyen privacidad, permisos, monotonía, retirada, bytes exactos, artefacto cambiado, claves R2, ETag y objeto ausente. TypeScript y despliegue correctos.
- [Cliente: 50 comprobaciones](ui-0.1.6-evidence/client-tests.txt), todas pasan: corrupción, truncado, cancelación, tamaño, certificado, redirección, sesión y límites del catálogo.
- [Núcleo: 105 comprobaciones](ui-0.1.6-evidence/core-tests.txt), todas pasan.
- [Windows: 18 comprobaciones funcionales](ui-0.1.6-evidence/windows-functional.txt), incluido el capítulo de referencia con 62 escenas y 716 parlamentos intactos; deshacer/rehacer, pestañas y exportaciones DOCX/PDF.
- [Windows instalado: 16 comprobaciones de recuperación/distribución](ui-0.1.6-evidence/windows-installed.txt), listas de 1.000 documentos y 30 proyectos, ventanas compactas y recuperación de sesión. Instalador Inno correcto e instalación local 1.3.6 completada sin reinicio.
- APK Release instalada como actualización y arranque frío en [Android 10](ui-0.1.6-evidence/android10-launch.json) y [Android 16](ui-0.1.6-evidence/android16-launch.json).
- [Descarga R2 real](ui-0.1.6-evidence/r2-download.json), [manifiesto publicado](ui-0.1.6-evidence/release-manifest.json). No se transfirieron sesiones a los emuladores.

- Instalador nativo Android 16: el ensayo rechazó una copia truncada, abrió el permiso oficial de fuente, volvió a verificar el archivo completo, mostró la confirmación de actualización y completó la instalación. Se confirmó «App installed». Se utilizó una app QA separada, firmada con el certificado existente para ejecutar las mismas comprobaciones; la APK objetivo fue exactamente la publicada. El paquete QA no se distribuye. No se inició sesión en Google en el emulador ni se deshabilitó Play Protect.

![Confirmación del sistema](ui-0.1.6-evidence/android-installer.png)
![Instalación completada](ui-0.1.6-evidence/android-installed.png)

Los ensayos Debug solo se activan para un paquete `.qa` en dispositivo virtual; no forman parte de la APK Release distribuida. La prueba de instalador usa la misma implementación y una copia de la APK publicada en la caché privada QA; no sustituye una sesión Google ni concede acceso a proyectos.

## Módulos principales

`app/Exterior/ExteriorUi.cs`, `StudioLibraryView.cs`; `app/Mobile/Exterior/ExteriorViews.cs`, `WritingToolbox.cs`, `StudioSheet.cs`, `StudioDialogs.cs`, `StudioPicker.cs`, `EditorViewport.cs`, `WorkbenchPage.cs`; `Exterior/AndroidUpdatesPage.cs`, `Platforms/Android/ApkInstallActivity.cs`, `AndroidManifest.xml`; `backend/src/android-releases.ts`, `index.ts`, `wrangler.jsonc` y pruebas. Versiones en ambos csproj e `installer.iss`. El formato de documentos y las clases de almacenamiento/colaboración permanecen compatibles.

## Límites pendientes

La aceptación visual y el ciclo completo Google → descarga → instalación desde una cuenta móvil siguen pendientes en Poco X7, Motorola G75 y Galaxy Tab S6 Lite. No se afirma que los emuladores prueben los avisos reales de Play Protect. El actualizador Windows, un manifiesto firmado independiente y la reanudación parcial de descargas siguen siendo fases posteriores.

Referencias: [instalación Android](https://developer.android.com/reference/android/content/pm/PackageInstaller.SessionParams), [Play Protect](https://developers.google.com/android/play-protect/client-protections), [API R2](https://developers.cloudflare.com/r2/api/workers/workers-api-reference/).
