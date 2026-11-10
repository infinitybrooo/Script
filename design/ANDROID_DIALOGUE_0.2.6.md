# Android 0.2.6: modalidades y personajes del guion

Los nombres de diálogo muestran la modalidad (O.S., V.O., TELÉFONO, pensamiento audible, canto o escrito). Se reconocen indicaciones heredadas con o sin punto final. Los controles Voz y Acotación son independientes; Voz está disponible junto al diálogo activo y en Herramientas → Escribir. Cambiar voz o personaje limpia el nombre de diálogo heredado y SourceLines para no exportar una indicación anterior; cambiar personaje conserva la modalidad efectiva.

El selector de personaje ofrece Crear personaje para este guion y lo asigna al bloque. Herramientas también permite crearlo sin asignación inmediata. Se pide nombre completo y nombre de diálogo, se genera ID nuevo y se reutiliza un nombre de diálogo ya existente. Los personajes pertenecen al documento, sin inventar datos de canon ni modificar la biblia del proyecto.

La reconstrucción del documento desde Work conserva personajes y perfiles añadidos posteriormente por el cliente nativo, en vez de reemplazarlos con metadatos antiguos de una importación. Incluye regresión específica e integración completa del conector.

Verificaciones: 126 comprobaciones del núcleo, 69 del backend y 13 integraciones locales con Google/Drive simulados. Compilación Android y firma original; la entrega verifica APK, alineación de 16 KB y descarga OTA. No se comprobó el teléfono físico en esta sesión. Los recibos de distribución se guardan fuera de Git en outputs/cheatguys-script/android-private-0.2.6.
