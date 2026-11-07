# Presentación e identidad · Windows 1.3.7 / Android 0.1.7

Implementado y verificado el 6 de noviembre de 2026. Se mantiene el motor de guiones, los identificadores, la colaboración y Drive. No se instalaron dependencias ni se modificaron OAuth, roles, bases de datos o la página de CheatGuys.

## Error de Recientes

El DockPanel se medía por su contenido porque el botón alineaba su contenido a la izquierda. El estado de Drive quedaba pegado al título y podía invadir los metadatos. `RecentDocumentRow` ocupa todo el ancho disponible y asigna columnas independientes. En un ancho inferior a 520 px el estado pasa a una línea propia; los títulos largos se recortan visualmente con puntos suspensivos y mantienen el título completo en el tooltip. Los metadatos pueden ocupar varias líneas. El botón y sus comandos conservan el comportamiento anterior.

La verificación nativa mide los rectángulos de texto/estado en anchos de 360, 700, 1100 y 1700 px. [Las 16 comprobaciones pasan](presentation-0.1.7-evidence/presentation-tests.txt). Se corrigió también el singular «1 escena».

![Recientes amplio](presentation-0.1.7-evidence/recent-wide.png)
![Recientes compacto](presentation-0.1.7-evidence/recent-narrow.png)

## Carga y movimiento

- Windows muestra la carga como una capa dentro de la misma ventana. Se retira al terminar la preparación real de versiones, cuenta, biblioteca y borradores, incluso si ocurre una excepción. No se añade una demora decorativa ni un porcentaje inventado.
- Entradas de biblioteca, contenido de ventanas secundarias y panel de herramientas: opacidad y desplazamiento de 6 px durante 180 ms, con salida suave. Se usan transformaciones de renderizado, sin recalcular el texto ni mover la selección del editor.
- Windows respeta `SystemParameters.ClientAreaAnimation`. En modo de verificación las animaciones se omiten para capturas deterministas; no se cambia la configuración del sistema.
- Android conserva el splash del sistema con el logo oficial y añade una vista de preparación de biblioteca/cuenta. Inicio, paneles y diálogos tienen una transición discreta de 180 ms. La escritura y selección de bloques no se animan. MAUI respeta la configuración de animaciones de Android. Los errores de una transición no interrumpen la aplicación.

![Carga Windows](presentation-0.1.7-evidence/startup-windows.png)
![Splash Android](presentation-0.1.7-evidence/android-startup.png)
[Grabación del arranque Android](presentation-0.1.7-evidence/android-startup.mp4).

## Logo oficial conservado

La aclaración del propietario establece como fuente `Infinity Brothers Icono.png`. Se copia íntegro en `branding-2026-11/studio-logo-source.png`. SHA-256 original y copia: `209ba5734641c89396a5729ebc696556eb1404322b354d0e18d7f3ad44c0dfcb`.

No se redibujan rostro, rizos, boina, infinito, marca TM ni colores. El archivo tiene transparencia real. `tools/IconBuilder` solo conserva la proporción, añade margen transparente y exporta tamaños:

- Windows ICO: 16, 20, 24, 32, 40, 48, 64, 128 y 256 px.
- PNG cuadrado para icono/identidad y PNG para cabecera; logo horizontal original en la carga.
- Android: foreground transparente y fondo independiente `#18131F`, escala 0,70 para mantener el emblema dentro de la máscara adaptativa. El launcher decide círculo, cuadrado redondeado u otra máscara. El fondo del contenedor no cambia los colores del dibujo.

Los activos finales están en `app/Assets/infinity-script.ico`, `infinity-mark.png`, `infinity-logo.png`; `app/Mobile/Resources/AppIcon/infinity_script.png` y `Resources/Images/infinity_brand.png`, `infinity_logo.png`. [Integridad y tamaños](presentation-0.1.7-evidence/icon-integrity.json).

Se probó un borrador simplificado mediante la herramienta integrada de generación de imágenes antes de la aclaración. Ese borrador se descartó y no está en los paquetes, el repositorio ni el logo final. La fuente final es exclusivamente el archivo proporcionado por el propietario.

## Compilación, instalación y distribución

- Windows Release x64 compilado sin errores, instalador Inno generado e instalación local **1.3.7** completada sin reinicio. La regresión de presentación se ejecutó también contra el ejecutable instalado.
- [16 comprobaciones de recuperación y biblioteca](presentation-0.1.7-evidence/windows-layout.txt): listas de 1.000 documentos, treinta proyectos y ventanas compactas.
- [18 comprobaciones funcionales](presentation-0.1.7-evidence/windows-functional.txt): deshacer/rehacer, pestañas, exportación y capítulo de referencia con 62 escenas y 716 parlamentos conservados.
- Android Release firmado con el certificado original, paquete `studio.infinitybrothers.script`, versión **0.1.7 / versionCode 8**. Actualización y arranque frío comprobados en [Android 10](presentation-0.1.7-evidence/android10-launch.json) y [Android 16](presentation-0.1.7-evidence/android16-launch.json). Se observó la navegación Cuenta → Inicio sin contenido atenuado permanentemente ni bloqueo.
- [Descarga real desde R2/API](presentation-0.1.7-evidence/r2-download.json): 64.935.346 bytes y SHA-256 `2df1787cb41e80d0892395113545a2f994b4fa328cac90c8295021ba1f6cb772`.
- Publicación por la sesión administrativa normal. Release ID `ee9b6403-00c8-4454-a03a-fae098449637`. [Manifiesto](presentation-0.1.7-evidence/release-manifest.json).
- [APK en el Drive oficial del estudio](https://drive.google.com/file/d/1fwxEkwYQWYmKnMeRWjtgh_RJG9UYXf7M/view). Se leyeron de nuevo carpeta padre y tamaño después de subir. No se cambiaron permisos de compartición.

Se detectó y corrigió un recurso WPF de logo ausente durante una compilación incremental. La reconstrucción, el ejecutable publicado y la instalación final pasan las comprobaciones. No se presentan los primeros ensayos fallidos como entrega válida.

El backend y el núcleo no cambiaron; no se repitieron las pruebas de backend por cambios exclusivamente de presentación. Continúan vigentes los límites del [actualizador privado](UI_R2_0.1.6_1.3.6.md): confirmación Android, Play Protect y validación final a cargo del sistema. No se promete instalación silenciosa.

## Archivos principales

`Exterior/RecentDocumentRow.cs`, `StudioLibraryView.cs`, `ExteriorUi.cs`; `UiMotion.cs`, `StartupOverlay.cs`, `MainWindow.xaml.cs`, `WindowTheme.cs`, `DesktopFeatures.cs`; `Mobile/StartupScreen.cs`, `StudioMotion.cs`, `WorkbenchPage.cs`, hosts de paneles/diálogos, recursos y csproj; `PresentationVerification.cs`, `tools/IconBuilder`, `installer.iss` y README.

## Pendiente

Aceptación visual en los teléfonos y tablet del propietario. No se simularon sesiones Google ni se atribuye una prueba de emulador a esos dispositivos. Se preservan las limitaciones conocidas de colaboración y actualización Windows. Las pantallas de carga no aceleran por sí mismas las consultas a Drive ni a Google.

Referencias: [iconos adaptativos Android](https://developer.android.com/develop/ui/compose/system/icon_design_adaptive), [animación WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/animation-overview), [animación MAUI y ajustes Android](https://learn.microsoft.com/en-us/dotnet/maui/user-interface/animation/basic?view=net-maui-10.0).
