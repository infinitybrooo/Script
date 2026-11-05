# Android 0.1.2 y Windows 1.3.3

5 de noviembre de 2026. Correcciones a partir de las capturas del primer acceso real desde el teléfono.

## Entregas

- [APK privada 0.1.2 en el Drive oficial](https://drive.google.com/file/d/1NQREsdTo15imTI-Iqn8cr76fXPzDTgn-/view). Código 3, paquete `studio.infinitybrothers.script`; misma firma de actualización. Instalar sobre 0.1.1 conservando sus datos.
- APK SHA-256: `ec03e87a4509f5cbd5309ee0d691e29d8653c268f8b98b72477d38de0909e372`. La descarga de Drive coincide con el archivo local probado.
- Windows 1.3.3: instalador en `downloads/`, instalado en la PC y comprobada su versión. El código CGS y las funciones existentes de escritura se conservan.
- Backend independiente del editor: versión desplegada `221b2044-91d8-49ce-8429-512b510e3d12`. No se modificó el proyecto de la página pública.

## Biblioteca e interfaz

`StudioLibrary.cs` usa el mismo componente de biblioteca para archivos del dispositivo y guiones del estudio: pestañas desplazables por temporada, orden numérico de capítulos, código visible como `T01 · Cap. 02`, título y tipo en tarjetas compactas. Los valores ausentes se muestran como «sin número», sin inventar numeración.

La cuenta muestra avatar circular junto al nombre, cargo y rol traducido; permisos agrupados, acceso directo a proyectos, actualización del perfil y edición de cargo. El cargo no concede permisos. El historial actualiza su estado al recibir mensajes y diferencia falta de conexión, estructura rechazada y conflicto real; no propone adoptar una versión compartida vacía por un fallo de inicio.

La API antes solo indexaba temporada/título. La migración aditiva `0008_document_details.sql` incorpora episodio/categoría vinculados al hash publicado. Se completaron los 82 guiones de producción a partir de copias locales idénticas a la versión registrada, comprobando SHA-256 e IDs y condicionando cada actualización a que el hash remoto siguiera vigente. No se cambiaron CGS ni Word de Drive. El documento técnico «VERIFICACIÓN COLABORATIVA · NO CANON» quedó fuera del relleno; no se le inventó un episodio.

## El aviso de permisos

La cuenta mostraba correctamente `administrator`. Se encontró un límite de 60 000 caracteres aplicado también a `layout`, que contiene todos los IDs de escenas/bloques. Una copia real de producción tiene un `layout` de 77 596 caracteres y bloques individuales menores de ese límite; el servidor rechazaba el inicio y Android lo presentaba como un problema de permisos.

Se amplió únicamente el límite de `layout` a 500 000, conservando el límite de cada bloque, el máximo de elementos, el transporte y la comprobación de roles en el servidor. Los rechazos de autorización y validación tienen mensajes distintos. Una inicialización inválida ya no se marca como conflicto recuperable ni ofrece reemplazar la copia local por datos vacíos. No se amplió el rol de ninguna cuenta.

Archivos: `backend/src/script-model.ts`, `script-room.ts`, `app/Client/LiveSession.cs` y `app/Mobile/LivePages.cs`.

## Retorno y cierre del acceso

**Android:** `WebAuthenticator` abre la pestaña de autenticación y recibe el retorno registrado `studio.infinitybrothers.script.auth://complete`. El backend conserva su retorno HTTPS de Google; después de verificar cuenta, nonce y PKCE, redirige a la app sin poner la sesión en el URI. Se valida el identificador de solicitud antes de recoger la sesión mediante la prueba privada del dispositivo. La sesión se guarda en SecureStorage y se confirma su entrega; un corte de respuesta puede reintentarse con esa prueba hasta la confirmación/caducidad. Los clientes 0.1.0/0.1.1 mantienen el contrato anterior.

**Windows:** el acceso abre una ventana independiente de Chrome/Edge con el perfil existente. Solo después de guardar una sesión verificada se sirve una página con título único y se cierra esa ventana concreta. Se comprueba que no existía antes del acceso, su título y el ejecutable del navegador. No se terminan procesos ni otras ventanas. Si no hay Chrome/Edge compatible se conserva el navegador predeterminado como alternativa; esa pestaña puede requerir cierre manual.

Archivos: `StudioAccount.cs`, `OAuthBrowserWindow.cs`, `StudioClient.cs`, `StudioLibrary.cs`, `WebAuthenticationCallbackActivity.cs`, manifiesto Android y `backend/src/mobile-auth.ts`.

Fuentes: [WebAuthenticator y configuración Android](https://learn.microsoft.com/en-us/dotnet/maui/platform-integration/communication/authentication?view=net-maui-10.0), [restricciones de cierre de pestañas](https://developer.mozilla.org/en-US/docs/Web/API/Window/close).

## Comprobaciones y límites

- 41 pruebas del backend y TypeScript correctos: incluye estructura de 1 800 bloques, límites, metadatos asociados al hash, retorno nativo sin sesión en URI, entrega repetible con prueba privada y confirmación; acceso no autorizado sigue rechazado.
- 23 pruebas del cliente: orden 01/2/10 entre temporadas, etiqueta de capítulo y rechazo inicial distinguido de un conflicto/permisos, además de las comprobaciones existentes de documentos, versiones y publicación.
- APK Release final instalada y abierta en frío en Android 10 y Android 16; ambos muestran biblioteca utilizable y no tienen cierres de la aplicación en el búfer revisado.
- Android 16: crear un documento técnico de temporada 2, cambiar pestañas y comprobar su contenido; retorno nativo de autenticación con identificador deliberadamente incorrecto, rechazado sin guardar sesión. Sin usar cuentas reales en el emulador.
- Windows: prueba con dos ventanas reales del navegador y páginas locales sin credenciales: se cierra la verificada y permanece abierta la ventana de control; después se cierra la de control. Disponible en `tools/OAuthWindowSmoke`.
- 82 registros de producción indexados con hash coincidente; comprobación remota por temporada: 20/22/24/16. La base contiene además un registro de ensayo sin índice de episodio.

La comprobación de retorno nativo no sustituye un acceso completo con Google en el teléfono. Falta confirmar ese recorrido, historial y publicación colaborativa con las cuentas reales en la APK actualizada. Tampoco se declara cerrada toda la aceptación Android de fase 3. La sesión ya abierta puede conservarse al actualizar; el nuevo cierre se aprecia en el siguiente inicio.

Las capturas siguientes son de Android ejecutándose, con documentos técnicos locales; el componente de temporadas es el mismo que consume los registros del estudio.

![Temporadas y capítulos, Android 16](android/runtime-0.1.2/temporadas-api36.png)
