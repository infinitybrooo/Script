
## Desarrollo de Infinity Script

Abre como proyecto el repositorio que contiene `app/CheatGuys.Script.csproj` y `backend/package.json`. Las rutas de estas instrucciones parten de esa raíz. Trata cualquier carpeta sincronizada `sources/` como referencia de solo lectura.

- En una sesión nueva, consulta el índice local de codebase-memory para localizar símbolos y pruebas. Comprueba la ruta y la frescura antes de usar resultados. Confirma en código los bindings XAML, reflexión y llamadas HTTP. Usa rg si el índice no resuelve una referencia.
- Windows WPF vive en app/, Android MAUI en app/Mobile/, modelo compartido en app/Core/, API y MCP en backend/src/. Para cambiar el programa o verificar una regresión usa la skill infinity-dev. Para preparar o publicar paquetes usa infinity-release.
- El contenido editorial se opera por identificador desde Infinity Script. Para pruebas de programación usa catálogos, documentos y cuentas de ensayo. Mantén fuera de los paquetes de desarrollo los capítulos, claves de firma, secretos y sesiones.
- Reutiliza scripts del repositorio. Respeta cambios existentes y separa preparar una entrega de publicarla. Cuando se solicite revisión independiente usa el perfil infinity-regression-reviewer.
