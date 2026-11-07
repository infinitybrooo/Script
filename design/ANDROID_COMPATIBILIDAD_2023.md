# Compatibilidad Android: dispositivos de 2023 en adelante

Fecha: 7 de noviembre de 2026. Proyecto: Infinity Brothers Script Editor.

**Registro de la campaña inicial con candidatos 0.2.0.** La [entrega 0.2.1](ANDROID_PRIVADO_0.2.1.md) completa las pruebas Android 14/15 y ya está publicada por OTA y en el Drive oficial. Los pendientes indicados más abajo corresponden a esta campaña anterior.

## Alcance y decisión

El propietario confirmó **solo Android de 64 bits**. La ampliación se centra en teléfonos y tablets recientes, sin añadir ARM de 32 bits ni Android Go de 32 bits. No se mantiene una lista cerrada de marcas o modelos.

El año de fabricación no es un criterio que Android pueda expresar mediante `minSdkVersion`. Por eso se conserva el mínimo técnico existente (API 29 / Android 10), sin ampliar la campaña de pruebas a equipos antiguos. Subirlo arbitrariamente no ayudaría a distinguir dispositivos de 2023. El objetivo de esta campaña es Android 13–16; Android 14/15 siguen pendientes de ejecución directa.

## Resultados comprobados

| Comprobación | Resultado | Límite de la evidencia |
|---|---|---|
| Instalación como actualización y apertura | PASS en Android 13/API 33 y Android 16/API 36 | Emuladores x86_64; no teléfonos físicos |
| Teléfono 360 × 640 dp | PASS en ambas versiones | Biblioteca, Cuenta, reapertura del editor y herramientas |
| Tablet 800 × 1280 dp | PASS en ambas versiones | Navegación lateral al cambiar el ancho con la app abierta |
| Ventana horizontal 1280 × 800 dp | PASS en ambas versiones | Cambio de dimensiones simulado, no sensores físicos |
| Pantalla estrecha 320 × 640 dp y letra al 130 % | PASS en ambas versiones | Texto conservado y herramientas accesibles mediante desplazamiento |
| Volver desde Cuenta tras cambiar a tamaño tablet | PASS en ambas versiones | Inicio recompuesto con navegación lateral |
| Guardado local | PASS | Párrafo de prueba escrito con teclado, cerrado y reabierto; comprobado durante los cambios de tamaño |
| Selector de archivos en Android 13 | PASS de apertura y cancelación | No equivale a comprobar la importación de todos los formatos |
| Bibliotecas nativas de 16 KB | PASS estático | 20 bibliotecas ELF64: 10 ARM64 y 10 x64; segmentos de carga y alineación ZIP correctos |
| Firma | Conservada | Verificada por el constructor con el certificado original del estudio |

La matriz completa se ejecutó sobre el candidato SHA-256 `63d6eaed0b36dcbf3e1a2091b4983b9f3e79f71f7e30e78dca1e69c302a6a296`. Tras revisar las capturas se corrigieron dos recortes del formato compacto y se repitieron instalación, apertura, formato compacto, conservación del párrafo y retorno tras redimensionar en ambas versiones sobre el candidato final:

`104281e117e2d92f254d19560aa8695b28fdddb907e88caedaca066af2209c1d`

Ambas compilaciones son candidatas internas **0.2.0 / versionCode 11**. La matriz completa usó una APK de 64.951.730 bytes; la APK revisada final mide 64.616.984 bytes. No se publicaron como una nueva versión. La próxima entrega OTA deberá usar un versionCode superior a 11.

[Resultados estructurados y hashes](evidence/android-compat-2023/results.json).

## Correcciones realizadas

- `app/Mobile/Exterior/ExteriorViews.cs`: conserva el modo de navegación empleado al dibujar el inicio.
- `app/Mobile/WorkbenchPage.cs`: adapta el inicio al cruzar 600 dp, también al regresar de otra pantalla. Evita reconstruirlo por cada pequeño cambio de tamaño.
- En ventanas de menos de 380 dp el botón inferior de herramientas/personaje usa un icono de 48 dp con descripción accesible, evitando etiquetas recortadas. El título superior se limita a una línea con el nombre completo disponible para accesibilidad.
- `tools/Check-AndroidApk.py`: inspección repetible del paquete, SDK, ABI y alineación ELF/ZIP de 16 KB, sin modificar la APK.
- `tools/Test-AndroidLayouts.py`: navegación y dimensiones en emuladores, capturas/XML, comprobación del párrafo y restauración de tamaño/densidad/fuente. Rechaza teléfonos físicos y no autentica cuentas ni borra datos.

No se cambiaron las arquitecturas empaquetadas (`arm64-v8a`, `x86_64`), el mínimo API 29 ni el objetivo API 36. No se añadieron dependencias a la aplicación. Se instaló una imagen de desarrollo Android 13 Google APIs x86_64 y se creó el perfil de emulador `InfinityScriptCompat33`.

## Capturas reales

Inicio al pasar a tablet:

![Inicio adaptable en Android 16](evidence/android-compat-2023/tablet-android16.png)

Editor estrecho con letra ampliada, después de corregir los recortes:

![Editor compacto en Android 13](evidence/android-compat-2023/compact-android13.png)

## Límites y pendientes

- ARM64 está incluido y supera la inspección binaria, pero esta campaña ejecutó x86_64. Faltan pruebas físicas por fabricante, incluyendo los Poco, Motorola y Samsung del estudio. No se afirma compatibilidad universal por el año del dispositivo.
- Android 14 y 15 no se ejecutaron en esta campaña. El paquete permite su instalación, pero eso no sustituye una prueba funcional.
- La alineación de 16 KB no equivale a ejecutar en un sistema ARM64 de 16 KB: los emuladores usados informaron páginas de 4096 bytes.
- No se repitieron OAuth real, colaboración simultánea, Drive ni instalación OTA. No se cambiaron R2, Drive, backend o Windows.
- Se usaron únicamente guiones locales de ensayo, sin identidad compartida ni contenido de producción. No se probaron guiones extensos ni todos los tipos de bloque.
- Durante arranques del emulador apareció un ANR de **System UI**, además de demoras y lecturas XML temporalmente vacías. Se descartaron esos intentos hasta comprobar una biblioteca utilizable; no se contabilizaron como éxitos. Las pruebas posteriores pasaron y los registros de crash de la aplicación al abrir estaban vacíos. La velocidad del emulador no es un benchmark del teléfono.

La evidencia detallada queda en `outputs/cheatguys-script/android-compat-2026-11-07/`, fuera de Git. Los resultados resumidos y las dos capturas anteriores quedan versionados en este repositorio. La APK revisada es un candidato local, todavía sin distribuir por Drive ni R2.

## Repetir las verificaciones

Usar únicamente un emulador con la APK instalada y un documento local de ensayo. Para exigir su conservación, pasar el párrafo esperado:

```powershell
python tools/Check-AndroidApk.py '<APK>' --build-tools "$env:LOCALAPPDATA/Android/Sdk/build-tools/36.0.0" --output '<evidencia>/apk.json'
./tools/Test-AndroidLaunch.ps1 -Apk '<APK>' -Serial emulator-5556 -EvidenceDirectory '<evidencia>/launch'
python tools/Test-AndroidLayouts.py --serial emulator-5556 --expected-text '<parrafo QA>' --output '<evidencia>/layouts'
```

Criterios oficiales consultados: [tamaños de página de 16 KB](https://developer.android.com/guide/practices/page-sizes) y [correspondencia entre versiones y niveles API](https://source.android.com/docs/setup/reference/build-numbers).
