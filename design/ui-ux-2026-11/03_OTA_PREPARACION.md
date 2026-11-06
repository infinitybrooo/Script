# Preparación para actualizaciones privadas · etapa futura

**Documento histórico de preparación.** La etapa posterior de OTA Android fue autorizada e implementada en [0.1.5](../ANDROID_OTA_PRIVADO_0.1.5.md). El actualizador Windows sigue pendiente. No se cambiaron claves, identificadores, instaladores, permisos de instalación ni endpoints.

## Estado real y límites

| Componente | Confirmado | Por resolver en la etapa OTA |
|---|---|---|
| APK | `studio.infinitybrothers.script`, .NET MAUI Android, 0.1.3 / versionCode 4, mínimo API 29, arm64/x64 | Distribución autenticada, manifiesto, verificación, flujo de instalación y aceptación por el sistema |
| Windows | WPF .NET 10, instalador Inno Setup, instalación por usuario en LocalAppData, versión 1.3.4 | Actualizador compatible con ese instalador, firma/verificación y cierre controlado |
| Instalador actual | `installer.iss` conserva AppId y tiene `CloseApplications=no`, `RestartApplications=no` | No puede presumirse que una actualización en ejecución sustituya archivos de forma segura; debe diseñarse el tratamiento de documentos abiertos |
| Backend | Worker propio del editor, sesiones y autorización existentes | API específica de versiones/publicación y artefactos privados; no reutilizar el proyecto de la página de CheatGuys! |
| Interfaz | Cuenta/Ayuda pueden alojar una futura sección | No mostrar botones funcionales de actualizar antes de que exista el servicio |

## Contrato de versión propuesto, aún no implementado

Metadatos por plataforma, arquitectura y canal: versión visible, número de compilación, requisito mínimo de SO, tamaño, SHA-256, fecha, notas, estado disponible/revocado y firma del manifiesto. La versión visible por sí sola no determina si se puede actualizar una APK: Android utiliza `versionCode` y compatibilidad de firma/paquete.

No incluir credenciales, rutas privadas del servidor ni URLs permanentes sin autorización dentro de la aplicación. La comprobación debe distinguir «sin actualización», «no se pudo comprobar», «sesión finalizada» y «versión retirada».

## Android

1. Mantener package ID y firma Release compatible. Custodiar la clave existente; verificar su continuidad sin leerla, mostrarla ni generar otra por comodidad.
2. Incrementar versionCode de forma monotónica para cada distribución. Conservar datos y migraciones de documentos como un problema independiente; el rediseño no cambia CGS.
3. Descargar a almacenamiento temporal privado después de autorizar al usuario. Validar límites de tamaño, interrupción/reanudación y espacio libre.
4. Verificar SHA-256 contra un manifiesto autenticado/firmado y verificar identidad y firma del APK. Un hash descargado del mismo origen comprometido no proporciona autenticidad por sí solo.
5. Ofrecer el APK al mecanismo oficial de instalación. Android controla la confirmación y los permisos para instalar desde esa fuente; no prometer instalación silenciosa ni automatizar su aceptación.
6. Conservar documentos locales y recuperación antes de salir; cancelar o posponer instalación no debe impedir escribir.
7. Probar actualizar desde la versión privada anterior, no solo instalar en un emulador vacío. Probar firma incorrecta, paquete incorrecto, descarga truncada, falta de espacio y retorno tras instalar.

Referencias oficiales: [firma de aplicaciones](https://developer.android.com/studio/publish/app-signing) y [PackageInstaller](https://developer.android.com/reference/android/content/pm/PackageInstaller). Los detalles concretos de permisos y comportamiento deberán verificarse de nuevo al comenzar esa etapa y con las versiones Android de los dispositivos del estudio.

No plantear un «rollback» instalando silenciosamente un APK con versionCode inferior: Android puede rechazarlo. La recuperación requiere una compilación correctiva compatible y/o restauración de datos validada, con una política explícita.

## Windows

1. Mantener AppId, instalación por usuario y rutas de datos separadas del directorio del ejecutable. No convertir el producto en portable para facilitar actualizaciones.
2. Consultar versión y descargar el instalador en una ubicación temporal autorizada. Validar manifiesto, tamaño, hash y firma del distribuidor antes de ejecutar.
3. Decidir cómo firmar instalador/ejecutables con Authenticode o cómo autenticar manifiestos con claves públicas ancladas. El estado actual de firma de los binarios **no queda certificado por este documento**; debe comprobarse con metadatos públicos en la etapa OTA. No asumir que hay un certificado comercial disponible ni contratarlo aquí.
4. Antes de iniciar instalación: guardar copias locales, registrar pendientes, tratar conflictos, cerrar documentos de forma controlada y ofrecer posponer. No forzar el cierre de procesos ni utilizar `CloseApplications=force`.
5. Lanzar el instalador actual mediante un proceso auxiliar cuando el editor haya salido; verificar código de salida y versión al reiniciar. El rediseño no añade ese auxiliar.
6. Mantener recuperación de datos y la versión anterior hasta completar verificaciones; no borrar perfiles o guiones al fallar una instalación. Evaluar qué rollback binario es compatible con la evolución del almacenamiento.

Referencias: [Inno Setup: CloseApplications](https://jrsoftware.org/ishelp/topic_setup_closeapplications.htm), que advierte sobre el cierre forzado y datos no guardados, y [SignTool](https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool), para verificación/firma. No cambiar esas opciones del instalador en la fase UI.

## Infraestructura privada propuesta

Opción a evaluar: API de versiones en el **Worker independiente del editor**, con objetos privados en R2 y catálogo de versiones en el almacenamiento autorizado existente o una tabla específica. No crear buckets, bindings ni migraciones ahora.

- Canales estable/beta; selección y elegibilidad autorizadas en servidor.
- Publicación administrativa separada de consulta/descarga de usuarios. Verificar que un rol de editor de guiones no permita publicar instaladores.
- Artefactos inmutables por versión/hash. Publicación después de comprobar firma, hash y tamaño; cambio de «disponible» como último paso.
- Descargas autenticadas mediante Worker o URL de duración limitada, con almacenamiento privado. Revocar una versión evita nuevas descargas, pero no elimina copias ya descargadas.
- Manifiestos firmados, TLS, protección frente a downgrade/replay, hosts permitidos y política de rotación de clave pública. Los detalles de firma requieren diseño y pruebas específicos.
- Registro mínimo de publicación, revocación y fallos de actualización; sin contenido de guiones, tokens ni telemetría externa silenciosa.
- Separar error de sesión del catálogo de una caída de red. El editor local debe seguir funcionando.
- Elegir almacenamiento de APK independiente de las carpetas de guiones. La carpeta de APK privadas actual puede seguir como entrega manual hasta que OTA esté aprobada y probada.

La referencia oficial de [control de acceso de R2](https://developers.cloudflare.com/r2/api/s3/presigned-urls/) debe revalidarse en la siguiente fase. Este documento no confirma que R2 esté creado ni que exista un endpoint OTA. La página sobre estados de buckets no pudo recuperarse durante la investigación actual.

## Pantallas reservables, sin botón ficticio

La navegación exterior deja un lugar lógico en Cuenta/Ayuda para «Acerca de» y, en el futuro, «Versiones». Estados futuros: comprobando, disponible, descargando, verificando, listo, instalación del sistema, completada, cancelada y error recuperable. No se incorporan a los menús funcionales actuales ni se bloquea el trabajo por no poder comprobar una versión.

## Puertas de aceptación de la siguiente etapa

1. Aprobación del alcance y mecanismo de firma/distribución.
2. Demostración local con artefactos de prueba sin credenciales reales ni documentos de producción.
3. Verificación de autorización, revocación, integridad y manipulación del manifiesto/artefacto.
4. Actualización real sobre instalaciones anteriores de Windows y Android conservando datos.
5. Fallos controlados y recuperación; documentación para volver a trabajar.
6. Publicación privada solo después de aprobar la matriz y el canal.
