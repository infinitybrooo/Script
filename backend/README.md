# API privada del editor — etapa 2 en curso

Este directorio es independiente de la página pública de CheatGuys. Su Wrangler solo define `infinity-script-api-staging`, D1 `infinity-script-staging` y almacenamiento local `.wrangler/`. No usa rutas, dominios, IDs ni bases de la web pública.

## Preparación local

```powershell
npm ci
npm run types
npm run check
npm test
npm run db:local
npm run dev
```

La API local escucha en `http://localhost:8791`. Worker y D1 de staging ya están creados de forma independiente. API: `https://infinity-script-api-staging.ramonhern11.workers.dev`. El ID de D1 en Wrangler pertenece exclusivamente a esta aplicación. No hay despliegues automáticos ni dominios/rutas de la web pública; `preview_urls` sigue desactivado.

## Estado implementado

- Comprobación de identidad Google mediante firma JWT, audiencia, emisor, vigencia, nonce y desafío de un solo uso.
- Sesiones opacas aleatorias, guardadas únicamente como SHA-256 en D1.
- Sesiones expiradas o usuarios bloqueados rechazados por el servidor.
- Roles y comprobación de administrador en endpoints de administración.
- Candidatos fundadores provisionados por un operador, sin endpoint público de bootstrap. Ninguna dirección está incluida en el código o en las migraciones.
- Listado/actualización de usuarios, revocación de sesiones y actividad administrativa.
- Protección SQL del último administrador activo.
- Comprobación de que existan exactamente dos fundadores distintos, verificados y activos antes de permitir restricciones en el cliente.

`ENFORCE_ACCESS=false` no permite acceso anónimo a esta API. Mantiene pendiente la activación de restricciones en el editor local; los endpoints privados siempre exigen una sesión. El cliente WPF usa esta API desde Cuenta y administración; la biblioteca documental local no se ha convertido en una biblioteca sincronizada.

## Pendiente antes de dar por completada la etapa 2

- Prueba real del cliente OAuth Windows ya creado y configurado.
- Los dos candidatos ya están provisionados mediante CLI protegido. Falta verificar sus identidades reales; ver una cuenta en el navegador no sustituye la validación de su `sub` firmado.
- Prueba real del flujo WPF y del panel administrativo conectados a esta API.
- Invitaciones y aplicación completa de permisos por proyecto.
- Autorización de Drive del estudio en el servidor, exploración revisada y sincronización con historial/conflictos.
- Recuperación administrativa protegida y política sin conexión.
- No promover staging a producción hasta completar las comprobaciones y contar con aprobación.

No guardar tokens ni credenciales en este repositorio. Las configuraciones locales privadas deben usar `.dev.vars` (ignorado); las remotas deberán usar secretos de Wrangler. La sesión OAuth existente de Wrangler se consulta con `whoami`, sin leer su archivo de credenciales.
