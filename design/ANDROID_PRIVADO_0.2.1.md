# Android 0.2.1 — compatibilidad y publicación

Entrega privada del estudio, 7 de noviembre de 2026. Compilación **12**.

## Entrega verificada

- **OTA estable activa en R2 privado**, mediante el Worker autenticado del editor. Identificador de publicación: `13fa6148-343f-4f48-8d60-5ccc309ab057`.
- [Descargar APK en el Drive oficial](https://drive.google.com/file/d/1RHgInx8grxo6oQ_LQypAZ-aIIaR9nSW8/view). Cuenta comprobada: `infinitybrooothers@gmail.com`; carpeta: «Infinity Script — APK privadas».
- [Guía de actualización](https://drive.google.com/file/d/1lG2cZPm3oCDLsG0HSFhyuC2-IojqAjIy/view) y [SHA-256](https://drive.google.com/file/d/1MIRyltT7A2mTdVkJGKUMIKtla9BIyRGB/view) junto a la APK.
- Tamaño: **64.951.730 bytes**. SHA-256: `877cc64b10d4168b4f5d23e461028d87304860887252972d62ae58327d588c74`.
- Firma original conservada: `5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218`.
- Se descargaron completos el objeto R2, la copia recién subida a Drive y la APK servida por la API OTA publicada. Las tres descargas coinciden en tamaño y SHA-256 con el artefacto firmado. El catálogo sin sesión devuelve **401**.

Para actualizar: **Mi cuenta → Actualizaciones → Buscar actualizaciones → Descargar e instalar**. También se puede instalar la APK descargada desde Drive sobre la versión anterior, sin desinstalarla.

## Cambios incluidos

Publica las correcciones que se habían validado en el candidato local: inicio que cambia de navegación al variar el ancho, ajuste también al volver desde otra pantalla, controles con iconos accesibles en ventanas estrechas y título superior en una línea. Se conserva el enfoque en teléfonos y tablets de **2023 en adelante con Android de 64 bits**; no se añadió ARM de 32 bits.

`app/Mobile/InfinityScript.Mobile.csproj` aumenta la versión a 0.2.1/código 12. La implementación de interfaz está en `WorkbenchPage.cs` y `Exterior/ExteriorViews.cs`, incorporada en el commit anterior. No se cambiaron Windows, los originales de guiones, permisos, esquema D1 ni configuración de Cloudflare. No se añadieron dependencias al APK.

## Pruebas sobre el mismo APK publicado

| Android | Comprobación ejecutada | Resultado |
|---|---|---|
| 13 / API 33 | Actualización sobre 0.2.0, apertura, párrafo anterior conservado, formato compacto con texto al 130 %, Cuenta y regreso tras redimensionar | PASS tras recuperar System UI y repetir con un solo emulador |
| 14 / API 34 | Instalación sobre la versión anterior; teléfono, tablet, horizontal, compacto; escritura con teclado, cierre del proceso y reapertura; Cuenta y herramientas | PASS; se repitió además el arranque |
| 15 / API 35 | Instalación sobre la versión anterior; cuatro formatos, escritura y persistencia, Cuenta, herramientas y regreso tras redimensionar | PASS en repetición con entrada de texto comprobada antes de cerrar el teclado |
| 16 / API 36 | Actualización sobre 0.2.0, apertura, párrafo anterior conservado, compacto al 130 %, Cuenta y regreso tras redimensionar | PASS tras recuperar System UI y repetir |

Son **10 escenarios de tamaño de pantalla**, más las comprobaciones de retorno desde Cuenta. Los cuatro formatos completos son: 360 × 640 dp, 800 × 1280 dp, 1280 × 800 dp y 320 × 640 dp con fuente al 130 %. Los ensayos se realizaron en emuladores x86_64. Se verificó estáticamente alineación ELF y ZIP de 16 KB para las 20 bibliotecas nativas del paquete, incluidas las ARM64. Los emuladores usan páginas de 4096 bytes; no se certifica aquí una ejecución ARM64 de 16 KB.

[Resultados, hashes y matriz estructurada](evidence/android-0.2.1/results.json).

## Incidencias y límites

- En el arranque inicial de emuladores hubo ANR de **System UI** y de foco de la aplicación en Android 13/14. Los intentos afectados no se contaron como aprobados. En Android 13 se reinició System UI desde su propio aviso y se repitió la regresión con un solo emulador; Android 14 superó una repetición del arranque sin un ANR nuevo. Esto no certifica el rendimiento del primer inicio en teléfonos físicos.
- El primer ensayo Android 15 envió el cierre del teclado inmediatamente después de la inyección ADB y el campo quedó con texto incompleto. La comprobación exacta del párrafo falló y ese intento quedó rechazado; el ensayo no demuestra por sí solo la causa de esa entrada incompleta. Se ajustó el estímulo de prueba para comprobar fragmentos en el campo antes de enviar el siguiente y cerrar el teclado. La repetición verificó el texto completo, su guardado y reapertura; no se relajó la comparación del contenido.
- `tools/Test-AndroidLayouts.py` puede crear un guion local de ensayo (`--create-fixture`) y reutilizar una biblioteca abierta tras un arranque ya verificado (`--keep-running`). Conserva el rechazo de ANR visibles, la comparación del párrafo y la restauración de pantalla/fuente. No opera sobre teléfonos físicos ni inicia cuentas Google.
- Siguen pendientes la aceptación por fabricante en teléfonos/tablets reales, OAuth móvil real y colaboración física simultánea. No se presentan como completadas.
- La campaña inicial con candidatos 0.2.0 queda como registro histórico en [compatibilidad 2023+](ANDROID_COMPATIBILIDAD_2023.md). Esta entrega completa Android 14/15 y publica una versión nueva.

La evidencia completa de esta campaña está en `outputs/cheatguys-script/android-private-0.2.1/`. Solo los resultados sin credenciales y las capturas de ensayo siguientes se incluyen en Git. Los emuladores iniciados para estas pruebas quedaron cerrados.

## Capturas reales

![Android 14 en formato tablet](evidence/android-0.2.1/android14-tablet.png)

![Android 15 con letra ampliada](evidence/android-0.2.1/android15-compact.png)
