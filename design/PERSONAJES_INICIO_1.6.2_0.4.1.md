# Infinity Script · personajes e inicio

Windows **1.6.2** y Android **0.4.1 (26)** publicados y comprobados en el canal OTA estable. Actualiza desde **Mi cuenta** cuando hayas guardado tu trabajo. La instancia Windows abierta permanece en 1.6.0; no se cerró el capítulo del usuario para instalar el parche.

## Galería de temporadas posteriores a T1

El capítulo real de CheatDinner T4 conserva personajes mínimos: por ejemplo, `akane` tiene nombre en mayúsculas y Biblia vacía. El catálogo autorizado contiene su ficha completa con el mismo ID. La galería elegía siempre la ficha mínima del documento y ocultaba la referencia; así desaparecían nombre completo, clasificación y tarjetas.

Se añadió una proyección de lectura por ID exacto. Recupera la Biblia y sus campos generales, conserva las modificaciones locales, los vacíos explícitos de campos editables y la apariencia local. No empareja personajes por nombre ni cambia IDs de parlamentos. Abrir la ficha no guarda ni transforma el archivo original. Android guarda la proyección únicamente cuando se solicita una edición, dentro del historial deshacer. El selector de interlocutor Windows selecciona por ID estable al refrescar sus objetos.

T1 mantiene la referencia vocal específica de T1. T2, T3 y T4 muestran el criterio vocal general de la Biblia; no se inventaron reglas de temporadas posteriores ni se copiaron indiscriminadamente las de T1.

Las capturas Windows parten del archivo real de T4 y muestran la misma ficha bajo contextos de temporada 1–4, sin alterar el archivo original. No equivalen a abrir cuatro capítulos distintos. La ficha Android procede de un documento de ensayo mínimo de T4, con referencia del catálogo.

## Entrada animada

Se estudiaron las guías oficiales de [movimiento Fluent 2](https://fluent2.microsoft.design/motion) y [pantallas de inicio Android](https://developer.android.com/develop/ui/views/launch/splash-screen). La propuesta aplica una secuencia breve, aceleración natural y continuidad entre símbolo, marca y contenido listo. Es una decisión de diseño basada en esas referencias.

Windows traza el infinito y da paso al logo original mediante una revelación horizontal, con halo tenue y aparición escalonada del título. Android incorpora la revelación del logo en su composición MAUI. La entrada dura aproximadamente 1,08 s; esto no representa el tiempo total de arranque en frío, que también incluye la carga del sistema y de la aplicación. No se añadió una espera de carga ficticia. Se conserva movimiento reducido y la retirada de capas y animaciones.

Durante la revisión visual se detectó que el recorte WPF podía permanecer cerrado aunque terminase la opacidad. Windows 1.6.1 fue retirado mediante la API administrativa con auditoría y se sustituyó por 1.6.2; no se sobrescribió el paquete. La prueba ahora comprueba también la apertura efectiva del recorte. Los fotogramas finales se revisaron visualmente.

`inicio-windows.gif` repite la entrada para compararla; la aplicación la ejecuta una vez por arranque. `inicio-android.mp4` es un fragmento de la grabación real del emulador que muestra la entrada dentro de la app y el paso a la biblioteca; la grabación completa permanece en work.

## Verificación y entrega

- 136 comprobaciones Core, incluyendo referencias por identidad, prioridad local, reglas de voz y ausencia de mutación al consultar.
- 7 comprobaciones Windows sobre el capítulo real: selector por ID, ficha recuperada, voz disponible T1–T4 y archivo original idéntico byte a byte.
- 12 comprobaciones de entrada Windows: logo revelado, movimiento reducido, salida, limpieza y cierre durante la animación.
- 6 comprobaciones Android QA: referencia T4, lectura sin mutar, edición persistida al recargar, catálogo intacto y deshacer.
- APK Release instalada en emulador, biblioteca utilizable, sin crash de proceso, y nueva prueba con escala de animación 0. Se restauró el ajuste original del emulador. No se probó un teléfono físico.
- Descargas OTA completas verificadas contra tamaño/SHA-256; manifiesto Windows firmado con la identidad original; APK descargada con certificado original y arquitecturas ARM64/x86_64. Sin sesión, ambas descargas devuelven HTTP 401.

Windows: `6efb9809-ea02-45d5-9eeb-cc16c3f5c5e0`, código 1006002, SHA-256 `6e71bcb9402f915ed2603cde70b15dd58f024beb1a567141c71af367bc0e3829`.

Android: `e6c75eb2-7899-4b4e-9e55-154451276080`, código 26, SHA-256 `24c2e189a0d5c5e583be92db97b1adc00e08d5c5f9ca1d6f10a93a47151f86dc`.

No hubo despliegue de backend, modificación de permisos ni publicación de paquetes en GitHub. Los enlaces base de GitHub conservan sus versiones previas. Los cambios de fuentes permanecen sin commit; se conserva un respaldo local con parche y manifiesto de hashes.
