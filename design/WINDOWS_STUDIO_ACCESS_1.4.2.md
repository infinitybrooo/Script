# Windows 1.4.2: acceso a producciones

La biblioteca de Windows usaba el catálogo local sin verificar sesión ni pertenencia al proyecto. Se añadió verificación de identidad y proyectos permitidos por la API antes de entrar a una producción, abrir su CGS, recuperar una pestaña o consultar sus personajes y recursos. Biblioteca, recientes y En este equipo filtran las producciones protegidas. El invitado conserva documentos independientes sin ProjectId.

La ausencia de sesión o fallo de comprobación deniega el acceso sin eliminar los archivos. La caducidad local se vigila cada 15 segundos para ocultar el editor. Cerrar sesión desde la cuenta devuelve al inicio. Las banderas de verificación no eximen estos controles. Las sesiones de prueba utilizan almacenamiento y respuestas HTTP ficticios.

Verificación ejecutada: compilación Release autónoma correcta y nueve comprobaciones del editor WPF: invitado rechazado, apertura directa CGS bloqueada, reciente oculto, archivo intacto, cuenta verificada admitida, proyecto visible, proyecto no concedido rechazado y retirada de permisos tras 401. Evidencia en outputs/cheatguys-script/windows-access-1.4.2-delivery/checks.txt, fuera de Git.

La aplicación existente se actualizó en LocalAppData/Programs/CheatGuysScript con la compilación autónoma. No se alteraron los guiones ni la conexión de Drive. La configuración del instalador apunta a 1.4.2; no se generó un instalador nuevo en esta sesión.
