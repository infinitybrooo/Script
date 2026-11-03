# Conectar Google Drive después

La versión 0.2 incluye el código y la ventana de conexión. No contiene credenciales y no se ha autorizado ninguna cuenta de Google durante su desarrollo. El uso local funciona sin conexión.

1. En Google Cloud Console, crear o elegir un proyecto propio y habilitar **Google Drive API**.
2. Configurar Google Auth Platform: marca, audiencia y datos de contacto. Si la aplicación está en pruebas y es externa, añadir tu cuenta como usuario de prueba.
3. En Clientes, crear un **ID de cliente OAuth** de tipo **Aplicación de escritorio**. Descargar su archivo JSON. No sirve una cuenta de servicio ni un cliente web.
4. Abrir CheatGuys Script → Google Drive → **Cargar credenciales JSON**. Seleccionar ese archivo.
5. Pulsar **Conectar con Google**. Completar personalmente el consentimiento en el navegador. El programa recibe la respuesta mediante el receptor local del SDK, con PKCE.
6. Probar primero un guion de ensayo: **Respaldar pestaña activa** → **Ver respaldos** → seleccionar → **Restaurar en otra pestaña**. Comparar el contenido antes de usar la conexión en trabajo habitual.

El permiso solicitado es `https://www.googleapis.com/auth/drive.file`. Permite trabajar con los archivos creados o elegidos para la aplicación; no concede acceso general a la carpeta CheatGuys existente. Esta versión crea instantáneas JSON nuevas en Mi unidad, lista hasta las 100 más recientes y restaura una copia local. Comprueba la huella MD5 enviada por Drive. Todavía no ofrece selección de carpeta existente mediante Google Picker, importación de Google Docs en línea, sincronización automática bidireccional ni colaboración simultánea.

Las credenciales y tokens se protegen con DPAPI para tu usuario de Windows, en `%LOCALAPPDATA%\CheatGuysScript\OAuth`, fuera de los proyectos y de la distribución. Conserva el JSON original en una ubicación privada. Desconectar borra los tokens locales; para revocar el acceso en Google, hacerlo desde los permisos de tu cuenta. La configuración del cliente permanece para poder reconectar.

La pantalla muestra errores de permisos, conexión o cuota y permite cancelar operaciones. Los cambios locales se guardan antes de generar el respaldo. Si Drive no confirma la integridad, no se declara el respaldo verificado. La política de pruebas de Google puede exigir reautorizar periódicamente; las condiciones de publicación y verificación dependen de la configuración final de tu proyecto.

Documentación oficial consultada:

- [OAuth para aplicaciones nativas](https://developers.google.com/identity/protocols/oauth2/native-app).
- [Permisos de Drive y drive.file](https://developers.google.com/workspace/drive/api/guides/api-specific-auth).
- [Google Picker para escritorio](https://developers.google.com/workspace/drive/picker/guides/desktop-mobile-picker).
- [Flujo PKCE del SDK .NET](https://docs.cloud.google.com/dotnet/docs/reference/Google.Apis/latest/Google.Apis.Auth.OAuth2.Flows.PkceGoogleAuthorizationCodeFlow).
