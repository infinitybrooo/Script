# Estabilidad y publicación · Android 0.2.8

Fecha: 11 de noviembre de 2026. Windows: instalador 1.4.3. Complemento MCP: 1.3.0.

## Cambios

- La escritura captura la revisión del bloque modificado inmediatamente. Ya no serializa el episodio entero ni reescribe la caché colaborativa por cada tecla; el envío y la recepción conservan la captura completa antes de sincronizar.
- El marcador de cambios pendientes se crea una sola vez. El temporizador de publicación no ejecuta ciclos superpuestos.
- Inicio consulta solo el documento reciente; la biblioteca completa, análisis DOCX y exportación se procesan en segundo plano. Se evita actualizar imágenes mientras se escribe.
- Las operaciones completadas de imagen, importación y publicación usan su indicador visible en lugar de otro aviso modal. Se conservan las protecciones para sobrescribir capítulos, conflictos y eliminar escenas; eliminar un bloque sigue siendo reversible con Deshacer.
- El complemento agrega `studio_status`, sin exponer credenciales. Las instrucciones y la skill diferencian autenticación, fallo de Drive y conflicto real, y explican reintentos idempotentes.

## Verificaciones ejecutadas

| Comprobación | Resultado |
| --- | --- |
| Backend: TypeScript y pruebas automatizadas | Correcto; 87 pruebas |
| Cliente compartido | 72 comprobaciones |
| Núcleo de guiones | 126 comprobaciones |
| Integración con Worker local y Drive simulado | 19 comprobaciones: roles, WebSocket, historial, conflictos, creación, importación y recuperación de guardado |
| Android Release y QA Debug | Compilaciones correctas |
| APK firmada | Misma identidad de firma; ARM64 y x86_64, SDK mínimo 29, objetivo 36; alineación ZIP/ELF de 16 KiB verificada |
| Emulador Android 15 | Instalación como actualización, arranque, biblioteca utilizable y sin caída registrada |
| Edición QA aislada | Desplazamiento hasta bloque 7, teclado, edición y guardado local verificados sin regresar al bloque 1 |
| OTA R2 | Publicada 0.2.8 (19); descarga autenticada completa de 64.980.402 bytes y SHA-256 coincidente |
| Windows 1.4.3 | Publicación autocontenida y compilación del instalador correctas |
| Skill | Validación local y del paquete; copia instalada en Codex |
| Complemento desplegado | Initialize confirma 1.3.0 y catálogo de nueve herramientas |

En la PC, 20 capturas sobre un documento sintético de 1.200 bloques asignaron aproximadamente 70,6 MB con la captura completa frente a 18,9 KB con la captura de bloque; tiempo medido: 651 ms frente a menos de 1 ms de resolución del reloj. Es una comparación del camino de captura, no una medición de latencia de un teléfono ni de toda la aplicación.

## Distribución y límites

- APK: `40a5081a75e3acdd78d6091a305ff55c5668cd60da8c03285f2b1c5fe8a80ce4`.
- Instalador: `163fdb6a2bd525ac3ba552f4512045ee00bb97f20ab477aadc20d104771c8e39`.
- Release OTA: `5c50ccd2-f5b8-41b1-a7d9-f95482e25c15`.
- No se ejecutaron pruebas físicas en Poco, Motorola o Samsung en esta sesión, ni una prueba simultánea con dos personas reales. La integración automatizada usa datos y Drive simulados.
- El instalador se preparó para descarga; no se cerró ni reinstaló el editor de Windows del usuario.
- El servidor proporciona las instrucciones del complemento a ChatGPT/Work/Codex. La skill local está instalada y el ZIP permite instalarla en otros entornos compatibles; no se instaló automáticamente en cuentas remotas de ChatGPT.
- GitHub sigue privado. Descargar desde el README requiere una cuenta GitHub invitada, además del permiso Google del estudio para usar los proyectos. Android conserva el flujo privado OTA autenticado de R2 y las confirmaciones del sistema operativo para instalar.
- La autorización OAuth está en producción según la captura aportada por el propietario; esto evita la caducidad específica del modo de pruebas, pero no elimina revocaciones o verificaciones exigidas por Google.

Los registros y capturas de esta sesión se conservan localmente en `outputs/cheatguys-script/`, fuera del repositorio. No contienen sesiones o tokens de acceso.
