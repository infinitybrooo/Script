# Android privado 0.1.1 — corrección de arranque y prueba nativa

5 de noviembre de 2026. Esta versión sustituye a la 0.1.0 para las pruebas privadas. Windows, el esquema CGS y el backend conservan su implementación actual.

## Descarga verificada

- [APK 0.1.1 en el Drive oficial](https://drive.google.com/file/d/1BglRrEwyN4w6IGT5IT7R204Nzah2LQDz/view).
- [Carpeta independiente de APK privadas](https://drive.google.com/drive/folders/1Izyob6wbgn5okvizeSNhSiz-0TMPqJjV).
- Archivo: `Infinity-Script-Android-0.1.1.apk`; 63 875 588 bytes.
- SHA-256: `bdad23f2938605e77d4a761d6d61d089c82669b6ed3f48b3dd0838ddc9baa461`.
- Paquete `studio.infinitybrothers.script`, versión 0.1.1, código 2; Android mínimo 10/API 29, target 36; ARM64 y x86-64.
- Firma v3 verificada. Certificado SHA-256: `5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218`.

Se comprobó la cuenta oficial, la carpeta de destino y que el archivo sigue privado. La descarga posterior desde Drive coincide en SHA-256 con el APK firmado instalado en los emuladores. No se modificaron permisos de compartición.

Instalar como actualización sobre 0.1.0; no hace falta desinstalar ni borrar sus datos.

## Fallo de arranque reproducido

Se instaló el APK original de Drive en Android 10 y se capturó el cierre antes de mostrar la biblioteca:

```text
java.lang.UnsatisfiedLinkError: No implementation found for void
crc6488302ad6e9e4df1a.MauiApplication.n_onCreate()
```

La configuración Release resolvía `AndroidEnableMarshalMethods=True` junto con `PublishTrimmed=false` y `RunAOTCompilation=false`. Se fijó explícitamente `AndroidEnableMarshalMethods=false` para utilizar registro JNI dinámico. El Java generado volvió a incluir su tabla de registro y el APK Release corregido arrancó en ambos emuladores. La compilación previa por sí sola no había detectado este fallo.

Referencias primarias: [incidencia de .NET Android](https://github.com/dotnet/android/issues/10910), [problemas conocidos de .NET Android](https://github.com/dotnet/android/wiki/Known-issues-in-.NET), [propiedades de compilación](https://learn.microsoft.com/en-us/dotnet/android/building-apps/build-properties).

No se ha recibido todavía la captura del error del teléfono; no se afirma que cualquier otro fallo físico tenga esta misma causa.

## Otras correcciones verificadas

- MAUI fijado en [10.0.120](https://github.com/dotnet/maui/releases/tag/10.0.120).
- Se crea una etiqueta de estado nueva al reconstruir el editor. Reutilizar la vista ya adjunta provocaba un error nativo de padre existente al reabrir/cambiar de escena.
- `StudioSheet` mantiene oculta la barra nativa en toda la navegación y proporciona volver/título propios dentro del área segura. Evita los recortes de encabezado y pie al alternar pantallas con barras diferentes.
- El editor se actualiza al regresar de una ficha para reflejar nombre/color editados.
- Colores nativos Android alineados con el tema oscuro del producto.

Archivos: `app/Mobile/InfinityScript.Mobile.csproj`, `WorkbenchPage.cs`, `StudioSheet.cs`, `CharactersAndFiles.cs`, `StudioPages.cs`, `LivePages.cs` y `Platforms/Android/Resources/values/colors.xml`. No se cambiaron credenciales ni configuración de servicios.

## Pruebas nativas

Ambos AVD usan WHPX después de que el propietario habilitara SVM/hipervisor. Las pruebas son x86-64; la presencia de ARM64 en el APK no sustituye la prueba física.

| Prueba | Android 10/API 29 | Android 16/API 36 |
|---|---|---|
| Instalar el APK final firmado como actualización | Pasó | Pasó |
| Arranque en frío y biblioteca utilizable | Pasó | Pasó |
| Búfer de cierres de la aplicación tras la prueba | Vacío | Vacío |
| Escribir y mostrar teclado sin tapar las herramientas | Pasó | Pasó |
| Detener proceso, abrir guion y conservar texto | Pasó | Pasó |
| Diálogo, personaje y tipo conservados tras reapertura | Pasó | No repetido |
| Crear/fusionar escenas, deshacer y rehacer | Pasó | No repetido |
| Fichas por jerarquía, voz y selector RGB/guardar color | Pasó | No repetido |

Se usaron únicamente documentos técnicos locales, sin cuentas Google ni guiones de producción. En Android 16 hubo un aviso de System UI durante el primer arranque del AVD; se estabilizó antes de las pruebas. No era un cierre del proceso del editor.

`tools/Test-AndroidLaunch.ps1` instala el APK indicado, verifica el proceso, revisa cierres, exige la biblioteca utilizable y guarda XML, captura, versión Android y hash del APK. Solo permite números de serie de emulador; no detiene aplicaciones de teléfonos reales.

```powershell
./tools/Test-AndroidLaunch.ps1 -Apk C:/ruta/Infinity-Script-Android-0.1.1.apk -Serial emulator-5554 -EvidenceDirectory C:/ruta/evidencia
```

Los dos resultados del APK final están en [runtime-0.1.1](android/runtime-0.1.1). Las capturas son de ejecución Android real en emulador, con datos de prueba; no pertenecen al prototipo HTML.

![Biblioteca real, Android 16](android/runtime-0.1.1/home-api36.png)

![Editor y teclado reales, Android 16](android/runtime-0.1.1/keyboard-api36.png)

![Diálogo conservado después de reiniciar, Android 10](android/runtime-0.1.1/reopened-api29.png)

## Pendientes

Aceptación física en Poco X7, Motorola G75 y Galaxy Tab S6 Lite; primer inicio Google, publicación/recuperación por Drive API y colaboración Windows/Android con cuentas reales en el proyecto técnico de ensayo. También siguen pendientes TalkBack, fuente ampliada, rotación/tablet, fotos y compartir archivos en esos dispositivos.

El alcance funcional y las limitaciones no relacionadas con este arreglo se mantienen documentados en [0.1.0](ANDROID_PRIVADO_0.1.0.md). Esta corrección cierra el bloqueo de arranque reproducido; no declara terminada la aceptación Android de la fase 3.
