# Recuperación protegida de los fundadores

Este procedimiento es para el operador autorizado de Cloudflare. No se ejecuta desde la aplicación, no tiene endpoint público y requiere una sesión de Wrangler con permisos para **esta D1**.

1. Confirmar el directorio `backend/` del repositorio Script y el nombre `infinity-script-staging` en `wrangler.jsonc`. Nunca usar las bases ni los archivos de la página pública.
2. Con autorización específica para recuperar el acceso, exportar la D1 a `.wrangler/backups/`, mantener el archivo privado y comprobar que puede restaurarse en SQLite temporal. No publicar el volcado ni la salida completa de exportación: pueden contener datos de usuarios y enlaces temporales.
3. Inspeccionar únicamente los conteos de candidatos verificados y administradores activos. Si ninguna identidad fundadora fue verificada por Google, detenerse: este procedimiento no inventa ni vincula un `sub`.
4. Revisar `tools/recover-founders.sql`. Solo promueve y reactiva los `sub` ya vinculados en `founder_candidates`; invalida sus sesiones para exigir un nuevo ingreso y registra la recuperación. No toca documentos ni permisos de otros proyectos.
5. Ejecutar, únicamente después de la autorización del usuario:

   ```powershell
   ./node_modules/.bin/wrangler.cmd d1 execute infinity-script-staging --remote --file tools/recover-founders.sql
   ```

6. Verificar los conteos y probar el inicio de sesión de los fundadores. Conservar el respaldo y registrar el resultado sin credenciales. El script es repetible, pero cada ejecución exige volver a iniciar sesión.

La protección del último administrador sigue activa. La recuperación no concede acceso a Drive, no activa restricciones en el editor y no sustituye la prueba pendiente de la segunda cuenta fundadora. El SQL está probado con una base temporal; no se ha ejecutado contra la D1 remota.
