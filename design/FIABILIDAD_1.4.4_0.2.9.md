# Primera sesión de fiabilidad

11 de noviembre de 2026 · Windows 1.4.4 · Android 0.2.9 (20).

## Alcance entregado

Este paquete aborda el primer tramo de S01, S02, S03 y S04 del plan interactivo. Conserva WPF, MAUI, Core, Client y el protocolo del servidor. No cambia el esquema de los guiones, los permisos del estudio ni documentos de producción.

### Guardado y evidencia

- Android diferencia copia local, confirmación compartida y Drive. En Windows el indicador evita presentar la copia local pendiente como guardada y su tooltip detalla los tres estados.
- Los guardados automáticos confirmados generan un recibo local `.drive.json`, atado al contenido completo. Se conserva la hora original al reiniciar; cambiar fechas/revisiones locales no invalida contenido idéntico. Texto nuevo sin publicar no hereda la confirmación anterior.
- Se mantienen el marcador durable `.pending`, la operación colaborativa idempotente, pausa de cinco segundos, límite de treinta segundos durante escritura continua y backoff. El cierre intenta completar el guardado; una copia desconectada pendiente se conserva para reabrir y reintentar.
- Word se prepara fuera del hilo de interfaz en Android y en el guardado automático Windows; el cliente usa una instantánea para que editable y Word representen el mismo contenido.

### Conflictos

- Comparación local/compartida con localización por escena/bloque, texto y datos relevantes. Elegir la compartida o volver a proponer la local conserva antes dos respaldos independientes.
- Las decisiones quedan ligadas a ambas versiones: si cualquiera cambia mientras se revisa, se debe abrir una comparación nueva.
- Solo `conflict` es un rechazo de concurrencia. `forbidden` e `invalid` conservan el pendiente y muestran permiso/formato, sin etiquetarlos como conflicto.
- Windows compara JSON semánticamente y conserva la representación remota para el fingerprint. El espaciado del JSON de Work no genera ediciones ni conflictos falsos.
- La selección actual opera sobre la propuesta local pendiente o la versión compartida. La combinación selectiva campo por campo y el diff de tres vías siguen siendo trabajo posterior; no son un CRDT.

### Sesiones

- Una respuesta tardía de una cuenta anterior no elimina la sesión recién iniciada de Windows. Las callbacks de autenticación Android capturan la sesión que abrió el socket.
- Las conexiones Windows ignoran mensajes encolados de conexiones reemplazadas.
- Mi cuenta en Android vuelve a renderizar el acceso cuando la sesión termina, incluso si ese panel ya estaba abierto. Se guarda el borrador antes de desconectar y un documento independiente mantiene su capacidad de edición.
- Windows no presenta un fallo temporal al actualizar el perfil como una desconexión confirmada. Drive y la sesión personal siguen siendo autorizaciones distintas.

## Archivos principales

- `app/Core/SyncReview.cs`: comparación, clasificación de resultados, presentación de estados y recibos durables.
- `app/Client/LiveSession.cs`, `StudioClient.cs`: decisiones ligadas a revisión y generación de Word en segundo plano.
- `app/AutomaticDriveSave.cs`, `NativeCollaboration.cs`, `StudioAccount.cs`, `ProfilePanel.cs`, `ConflictReviewWindow.cs`.
- `app/Mobile/DriveAutosave.cs`, `LivePages.cs`, `AccountRecovery.cs`, `StudioPages.cs`, `ConflictReviewPage.cs`.
- Verificaciones: `Client.Tests`, `SyncReviewVerification.cs`, `DriveAutosaveVerification.cs` y escenario DEBUG exclusivo de la APK QA en emulador.

## Evidencia ejecutada

| Comprobación | Resultado |
| --- | --- |
| Cliente compartido | 91 comprobaciones aprobadas; 19 nuevas respecto de 0.2.8 |
| Núcleo | 126 comprobaciones aprobadas |
| Windows nativo: comparación y sesión | 6 verificaciones aprobadas, incluidos dos respaldos, IDs, JSON de Work y respuesta 401 tardía |
| Windows nativo + Worker local + Drive simulado | 5 verificaciones: espera de cinco segundos, confirmación y hora, descarga del texto, DOCX válido y cierre con pareja confirmada |
| Android QA, emulador Android 15 | Comparación visible, elección de compartida y lectura de ambos respaldos verificadas |
| Android QA: guion extenso | 30 escenas / 1.500 bloques: apertura, escritura y persistencia del texto verificadas sin caída observada |
| APK Release | Instalada sobre la versión anterior; arranque y biblioteca utilizable confirmados |
| Integridad APK | Certificado original, ARM64/x86_64, mínimo API 29, objetivo 36, alineación ZIP/ELF de 16 KiB |
| Windows Release e instalador | Publicación autocontenida y compilación del instalador correctas |

El benchmark de captura de 20 ediciones con 1.500 bloques en la PC asignó 87.473.488 bytes / 405 ms en la ruta completa frente a 18.872 bytes / menos de 1 ms de resolución en la ruta por bloque. Es un benchmark del cliente, no latencia del teclado en un teléfono. La ruta rápida ya existía en 0.2.8; aquí se amplía su verificación, no se atribuye de nuevo como una optimización nueva.

Durante QA se corrigieron dos defectos del verificador anterior: medía cinco segundos desde después del trabajo de render y no registraba el documento en el catálogo antes de intentar guardarlo. También hubo un primer volcado de accesibilidad no disponible durante la apertura extensa; se comprobó de nuevo antes de declarar apertura y persistencia correctas. Un apphost de prueba sin runtime global bloqueó un build; se retiró solo ese proceso propio y las pruebas usaron el runtime .NET local. Los fallos anteriores no se contabilizan como resultados aprobados.

## Distribución y límites

- Instalador: `downloads/Infinity-Brothers-Script-Editor-1.4.4-Setup.exe`.
- APK: `downloads/Infinity-Script-Android-0.2.9.apk`.
- R2 contiene la APK firmada y el canal OTA estable 0.2.9 (20) está activo. La primera solicitud se detuvo correctamente por sesión caducada; tras el inicio del administrador se publicó mediante la API normal y se descargaron los 64.996.786 bytes completos con SHA-256 coincidente. Release: `0fe2c217-9309-40ec-8a2b-2e7db7980e9e`. No se modificó manualmente la base de versiones para omitir permisos.
- No hubo prueba simultánea con personas/cuentas reales, ni mediciones físicas en Poco X7, Moto G75 o Galaxy Tab S6 Lite. La prueba de servidor utilizó exclusivamente localhost y Drive simulado.
- La cola actual reintenta el guion activo y recupera sus pendientes al reabrirlo. Publicar en segundo plano todos los documentos cerrados, sin reabrirlos, requiere una ampliación separada.
- Pendientes de la siguiente validación: pruebas físicas con batería/IME/red variable; fusiones selectivas por campo; automatización de la prueba entre tres clientes reales; diagnóstico de disco lleno y recuperación durante una escritura fallida.

Las capturas y registros están en `outputs/cheatguys-script/stage1-*`, fuera del repositorio. Las pruebas no sobrescriben capítulos reales ni usan cuentas reales para fabricar cambios.

## Capturas reales de QA

![Comparador Windows](evidence-stage1/comparacion-windows.png)

![Comparador Android](evidence-stage1/comparacion-android.png)
