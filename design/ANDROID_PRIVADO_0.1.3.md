# Android 0.1.3 / Windows 1.3.4 — recuperación de cuenta

5 de noviembre de 2026. El objetivo de esta entrega es recuperar el acceso tras caducidad y reforzar seguridad/estabilidad. El propietario ha pospuesto el rediseño completo de interfaz para otra tarea; los ajustes realizados se mantienen sin considerar cerrada esa revisión visual.

## Entrega

- [APK 0.1.3 en el Drive oficial](https://drive.google.com/file/d/1QNJ7xNE5F1Yl-Tu7lWu3M6A8NvFVw0D9/view). Instalar como actualización sobre 0.1.2; conserva paquete, firma y archivos.
- Paquete `studio.infinitybrothers.script`, código 4, Android mínimo 10/API 29, target 36; ARM64 y x86-64.
- SHA-256: `963febeb2d2ad68380c405468f038747a9f0ace461de46029525b0b58683c99e`.
- Windows 1.3.4 instalado en la PC; instalador y suma en `downloads/`.
- Backend independiente desplegado: `a32fa654-df7a-45a7-be9f-62cd61d115d4`; migración aditiva `0009_auth_throttle.sql` aplicada.

## Cambios

La cuenta Android se muestra antes de consultar al servidor. Una sesión caducada o revocada se elimina sin tocar los guiones y vuelve a ofrecer acceso Google. El inicio tiene un acceso permanente a la cuenta, estado de sesión y navegación compacta. Se evita mostrar el error técnico de WebSocket 401/101. Windows también vuelve a presentar el acceso después de un 401 y limpia el perfil desactualizado.

Se conserva el trabajo de interfaz ya realizado: biblioteca y temporadas, herramientas agrupadas, fichas con secciones de escritura/historia/datos y controles compactos del editor. No se eliminaron selectores de bloque, personaje, voz, fuentes, escenas ni exportación; la paleta de comandos y los atajos de Windows se conservan.

La recuperación de archivos auxiliares, comprobaciones de permisos, límites de descarga y protección del acceso público se describen con evidencia y límites en el [informe de seguridad y estabilidad](../security_best_practices_report.md).

## Pruebas

34 verificaciones del cliente, 105 del núcleo y 43 del backend; TypeScript y compilaciones correctos. APK Release final abierta en Android 10 y 16. Prueba nativa de sesión caducada en un paquete QA aislado: vuelve a verse el botón Google y se conserva el texto del borrador. Ese código QA queda excluido de Release. Windows publicado supera la recuperación frente a 401 y pruebas de biblioteca/herramientas.

Evidencia en [runtime-0.1.3](android/runtime-0.1.3). Las capturas usan documentos e identidades de ensayo. Sigue pendiente el acceso completo Google y la colaboración desde los dispositivos físicos con esta actualización.
