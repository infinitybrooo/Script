
## Desarrollo de Infinity Script

Abre como proyecto el repositorio que contiene `app/CheatGuys.Script.csproj` y `backend/package.json`. Las rutas de estas instrucciones parten de esa raíz. Trata cualquier carpeta sincronizada `sources/` como referencia de solo lectura.

- En una sesión nueva, consulta el índice local de codebase-memory para localizar símbolos y pruebas. Comprueba la ruta y la frescura antes de usar resultados. Confirma en código los bindings XAML, reflexión y llamadas HTTP. Usa rg si el índice no resuelve una referencia.
- Windows WPF vive en app/, Android MAUI en app/Mobile/, modelo compartido en app/Core/, API y MCP en backend/src/. Para cambiar el programa o verificar una regresión usa la skill infinity-dev. Para preparar o publicar paquetes usa infinity-release.
- El contenido editorial se opera por identificador desde Infinity Script. Para pruebas de programación usa catálogos, documentos y cuentas de ensayo. Mantén fuera de los paquetes de desarrollo los capítulos, claves de firma, secretos y sesiones.
- Reutiliza scripts del repositorio. Respeta cambios existentes y separa preparar una entrega de publicarla. Cuando se solicite revisión independiente usa el perfil infinity-regression-reviewer.

## Limpieza al cerrar cada trabajo

Un trabajo no está terminado hasta que se retira lo que creó. Limpia solo lo propio de ese trabajo; lo que haya creado otra persona o sesión se muestra y se pregunta.

- La carpeta fija es la raíz del repositorio, en `main`. Para un trabajo normal basta una rama corta ahí mismo. Crea un worktree solo si hay trabajos simultáneos, y siempre dentro de `artifacts/wt/`, nunca junto al repositorio.
- Al publicar o descartar, comprueba que la rama está contenida en `main` y no quedan cambios sin guardar. Después borra la rama con `git branch -d`, su copia en GitHub y su worktree con `git worktree remove`. Si algo no está unido, avisa y no lo borres.
- Antes de quitar un worktree, retira los enlaces a otras carpetas, como `backend/node_modules`, sin borrar su destino, y rescata en `artifacts/worktrees/` lo que solo exista en su `artifacts/`.
- De cada entrega conserva el paquete publicado, sus recibos y el registro en `CONTINUIDAD_INFINITY_SCRIPT.md`. Borra compilaciones intermedias, paquetes de prueba, descargas repetidas, capturas y emuladores desechables.
- Mantén las tres últimas entregas de cada plataforma. Para retirar las anteriores presenta la lista con su tamaño y espera la elección de Ramón.
- Cierra solo los servidores, emuladores y procesos que abriste. Al terminar, di qué se limpió y qué queda.
