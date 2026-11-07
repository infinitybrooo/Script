# Revisión de errores — Windows 1.3.9 / Android 0.1.9

Revisión de funcionamiento y presentación, conservando la interfaz y el logo del estudio.

## Correcciones

- Android recupera perfil y permisos por proyecto después de arrancar sin internet. La recuperación no necesita otro inicio de sesión si la sesión continúa vigente. Las respuestas se aplican juntas a la misma cuenta; una retirada de permisos elimina el acceso anterior.
- Al cerrar una pestaña Windows se restablecen el texto, color y ruta del documento que queda activo. El pie dejaba información del guion anterior.
- El estado de Drive incluye la fecha cuando la última confirmación corresponde a otro día.
- Cancelar el tamaño de lectura termina el diálogo; no abre la selección de fuente ni aplica ajustes parciales.
- Cancelar la temporada termina la edición de metadatos sin pedir después un episodio.
- Cancelar la inserción o conversión a transición conserva el guion sin insertar un bloque vacío ni cambiar su tipo.
- Cancelar las herramientas de bloque, o mover un bloque en un límite donde no puede moverse, no registra una edición vacía.
- Acotación y voz aparece desactivado, con una indicación, cuando el bloque seleccionado no es un diálogo.

## Verificaciones realizadas

| Comprobación | Resultado |
|---|---|
| Núcleo de documentos | 105 comprobaciones correctas |
| Cliente compartido | 65 correctas, incluidas recuperación de acceso, retirada de permiso, cambio de cuenta y fecha de Drive |
| TypeScript y backend | Tipos correctos; 57 pruebas correctas; servidor sin cambios |
| Recuperación y biblioteca nativa Windows | 17 correctas; repetidas sobre la instalación final |
| Presentación y carga Windows | 16 correctas |
| Android 16 / API 36 | Actualización instalada, arranque y biblioteca correctos |
| Android 10 / API 29 | Actualización instalada, arranque y biblioteca correctos |
| Menús Android | 9 comprobaciones de interfaz en teléfono y tablet correctas |

Las comprobaciones de Android recorrieron el editor, el estado desactivado de la herramienta de diálogo, cancelar tamaño, cancelar transición, cancelar temporada, el panel de referencia de tablet, herramientas, botón de cancelación y acceso Google estando desconectado. Se utilizaron documentos técnicos locales. No se editaron guiones de producción durante esta revisión.

La primera ejecución del ensayo Windows desde la salida de compilación no alcanzó la interfaz y mantuvo bloqueado su ejecutable. Se detuvo exclusivamente ese proceso de ensayo y se repitió la prueba con la publicación autocontenida, que pasó. Un error inicial de la simulación del cliente utilizaba `/profile` en lugar de `/v1/me`; se corrigió la simulación y pasaron las 65 comprobaciones. En el emulador se recuperó un aviso de System UI al arrancar; las pruebas finales de la aplicación pasaron. El recorrido de cuenta en tablet se verificó con el botón Biblioteca después de corregir una suposición del ensayo sobre el botón Atrás y el teclado.

No se repitió la edición simultánea entre teléfonos físicos ni el consentimiento OAuth. La recuperación de permisos se comprobó con respuestas simuladas, incluida una pérdida de red y un cambio de cuenta. Los resultados de emulación no sustituyen una prueba física en los tres modelos del usuario.

## Entrega

- Windows 1.3.9 instalado sin reinicio de Windows y con biblioteca conservada.
- Android 0.1.9, `versionCode 10`, paquete `studio.infinitybrothers.script`, firmado con el certificado original.
- APK: `64955826` bytes; SHA-256 `f01917c1b79e54d3f78af373a7a5295303c97e63aa26259b38c41d8796fe8c49`.
- [APK privada en el Drive oficial](https://drive.google.com/file/d/1DH0eRYSeYE2GEZSmBDSctop-z9ViwxsF/view), conservando los permisos de la carpeta del estudio.
- Nuevas versiones privadas mediante el actualizador R2 existente. Se verifica la descarga completa antes del cierre de sesión.
- Sin dependencias nuevas, migraciones de base de datos, cambios en OAuth ni cambios en la configuración del Worker o de Drive.

## Capturas del ensayo

![Herramientas de teléfono](evidence/review-019/android-telefono-herramientas.png)
![Diálogo en tablet](evidence/review-019/android-tablet-dialogo.png)
![Cuenta en tablet](evidence/review-019/android-tablet-cuenta.png)
![Windows compacto](evidence/review-019/windows-biblioteca-compacta.png)
![Herramientas Windows](evidence/review-019/windows-herramientas.png)
