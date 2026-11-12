# Actualizaciones privadas de Windows

## Uso

Desde **Mi cuenta → Actualizaciones de Windows**, o desde el panel de cuenta del estudio, comprueba la versión y elige **Actualizar y reiniciar**. Con sesión vigente, el editor también consulta y descarga una versión nueva en segundo plano al iniciar. No instala durante la escritura sin la acción de reinicio.

Las versiones anteriores a esta función necesitan instalar una vez un paquete que incluya el actualizador. Se conserva el AppId y la ruta de instalación por usuario; no se migra el editor a otra plataforma.

## Circuito

1. La API autentica al colaborador y devuelve el catálogo estable. Solo administradores publican o revocan versiones y consultan beta.
2. El manifiesto contiene paquete, arquitectura, canal, versión/código, tamaño, SHA-256, objeto R2 y requisitos del actualizador. La firma RSA/SHA-256 vincula esos campos; servidor, editor y auxiliar verifican una clave pública incorporada.
3. La descarga usa la API autenticada sobre R2 privado, sin enlaces públicos ni tokens en URL o argumentos. Se limita tamaño/tiempo, se rechazan redirecciones y se elimina el archivo parcial propio al cancelar o fallar.
4. Antes de instalar se comprueba nuevamente que la versión siga publicada. El editor guarda y ejecuta su cierre normal. Solo el evento **Closed** inicia el auxiliar; un cierre cancelado no lo inicia.
5. El auxiliar espera la salida del proceso original, comprueba su identidad y que no haya otra instancia instalada abierta. Nunca mata el editor. Un bloqueo exclusivo impide dos instalaciones a la vez.
6. Conserva un respaldo de los archivos del programa y ejecuta Inno Setup sin reiniciar Windows ni forzar otras aplicaciones. Comprueba el código de salida y la versión instalada antes de volver a abrir el editor. Si el instalador termina con error, intenta reponer los archivos respaldados.

La firma del manifiesto es propia del mecanismo OTA. **No es una firma Authenticode reconocida por Windows**; no se deshabilitan Defender, SmartScreen, UAC u otras protecciones, ni se promete eliminar todos sus avisos. El respaldo de archivos no equivale a una transacción del sistema ni garantiza recuperación automática frente a apagado durante la instalación. Los guiones y credenciales se almacenan fuera de la carpeta del programa.

## Componentes

- `app/Core/WindowsUpdatePolicy.cs`, `WindowsUpdateKey.cs`, `WindowsUpdateRunner.cs`.
- `app/WindowsUpdateClient.cs`, `WindowsUpdatesWindow.cs`, `WindowsReleaseOperations.cs`.
- `tools/WindowsUpdater`: auxiliar autocontenido y de archivo único; no requiere .NET global.
- `tools/WindowsReleaseOperator`: firma y publicación con sesión administradora normal, sin exportar credenciales.
- `backend/src/windows-releases.ts`, clave pública y migración `0014_windows_releases.sql`.
- `GET /v1/windows/releases/latest`, `GET /v1/windows/releases/{id}/installer`, `POST /v1/admin/windows/releases`, `POST /v1/admin/windows/releases/{id}/revoke`.

Los objetos R2 siguen `windows/sha256/{digest}.exe`. El catálogo fija su ETag y no vuelve silenciosamente a una versión antigua cuando se retira la última. La publicación repetida del mismo manifiesto es idempotente. El cliente recuerda el mayor código de versión visto para detectar un retroceso del catálogo.

## Firma y publicación

La identidad privada original está protegida por DPAPI para el usuario Windows del equipo del estudio, fuera del repositorio, de los instaladores y de Drive. Las claves públicas se incluyen en el código. Si se pierde esa identidad no se crea otra silenciosamente; la recuperación o rotación requiere un procedimiento explícito. Conservar una copia segura de recuperación es una tarea administrativa separada.

```powershell
./tools/Build-WindowsOta.ps1 -Version 1.4.7
.tools/dotnet/dotnet.exe run --project tools/WindowsReleaseOperator -- sign manifest.json signed.json
# Subir el instalador exacto al objeto R2 indicado por el manifiesto.
.tools/dotnet/dotnet.exe run --project tools/WindowsReleaseOperator -- publish signed.json publication.json
.tools/dotnet/dotnet.exe run --project tools/WindowsReleaseOperator -- verify carpeta-de-verificacion verification.json
```

El manifiesto sin firmar debe usar las propiedades camelCase de `WindowsReleaseManifest`; el operador valida el resultado firmado antes de guardarlo. No se publican paquetes que no coincidan con su tamaño o clave de objeto esperados. La descarga vuelve a comprobar todos sus bytes por hash.

## Verificación de esta implementación

- 95 pruebas de servidor aprobadas, incluidas ocho nuevas para Windows: acceso, publicación, reintento, firma alterada, manifiesto inválido, revocación, ETag y monotonicidad.
- 22 pruebas del verificador de paquetes aprobadas con una clave efímera de ensayo, distinta de la de producción.
- Siete verificaciones nativas aprobadas: descarga/firma, integridad, cancelación del cierre sin auxiliar, marcador durable, documento conservado, redirección rechazada y límite de catálogo.
- 126 verificaciones del núcleo y 91 del cliente compartido aprobadas tras la integración. Al compilarlas en paralelo hubo un reintento de copia por acceso simultáneo al ensamblado común; ambas finalizaron con código 0.
- Descarga completa autenticada desde la API/R2 aprobada: 74.958.370 bytes, firma válida y SHA-256 coincidente.
- Prueba real en el equipo Windows del estudio: editor instalado **1.4.5 → 1.4.6**, cierre normal, ejecución del auxiliar, instalación y reapertura comprobados. Se usó un guion de ensayo aislado; no se editó ningún capítulo de producción. El auxiliar registró `PASS` el 11 de noviembre de 2026 a las 17:36:01 UTC. El ejecutable instalado confirmó `1.4.6.0` y producto `1.4.6+c840ae8…`.

Publicación del ensayo inicial: `f0b5099f-65d6-4233-8517-a4d634c0cb15`, versión/código `1.4.6 / 1004006`. SHA-256 del instalador: `e3cf70d67be312eca6138d35c41648ee2f093f3bc062d730f78eac6ba8f74d08`. La evidencia local conserva el recibo de publicación, la verificación de descarga, el inicio del ensayo y el resultado del auxiliar. El auxiliar es autocontenido para Windows x64; no se requiere instalar un runtime global de .NET.

En el registro de migraciones remoto aparecían 0011 y 0013 pendientes aunque sus tablas ya existían. Para esta función se aplicó exclusivamente 0014 y se registró esa migración; no se volvieron a ejecutar las históricas ni se modificaron capítulos para corregir su registro. Se conservó un bookmark de D1 previo, sin exportar tablas de sesiones o credenciales.

Referencias de implementación: [Workers](https://developers.cloudflare.com/workers/best-practices/workers-best-practices/), [Web Crypto](https://developers.cloudflare.com/workers/runtime-apis/web-crypto/), [Inno Setup](https://jrsoftware.org/ishelp/topic_setupcmdline.htm). Se comprobaron también las definiciones publicadas de Workers 5.20261110.1 sin añadir dependencias al producto.

La actualización estable 1.4.7 y sus comprobaciones están documentadas en [Cola de capítulos cerrados](COLA_DRIVE_1.4.7_0.2.10.md).
