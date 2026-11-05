# Conexión actual

Desde 1.2.3, CheatGuys usa la API del Drive oficial del estudio. No requiere Drive para escritorio. Consulta [Drive API 1.2.3](design/DRIVE_API_1.2.3.md).

Lo que sigue describe el modo histórico 0.4, no el almacenamiento de producción actual.

# Drive en 0.4

1. Con Google Drive para escritorio instalado y conectado, elige una carpeta sincronizada para los proyectos.
2. Abre tu Word de guion en CheatGuys Script. En Guardar como, elige esa carpeta como destino del .cgs.json.
3. Confirma la clasificación de los textos dudosos. Solo después se crea el proyecto en el destino elegido.
4. Edita el proyecto y deja que se guarde automáticamente. Drive sincroniza la carpeta.
5. Para continuar otro día, abre el .cgs.json desde Inicio o Abrir. El Word se conserva como fuente original.

Ya no se crean editables junto al Word automáticamente. Si el Word no tiene formato reconocible de guion, se abre como documento de lectura sin generar proyecto.

El botón Google Drive permite elegir carpeta de trabajo y crear una copia del proyecto activo en ella. El archivo anterior se conserva. Los cambios externos de un proyecto se detectan; con cambios pendientes se ofrece resolución. El estado de subida se consulta en Drive para escritorio. Evita editar el mismo archivo simultáneamente en equipos diferentes.

La propagación real mediante una cuenta de Drive aún no se ha validado; las pruebas usan cambios locales simulados. OAuth continúa como conexión avanzada opcional y requiere sus propias credenciales; ver OAUTH_DRIVE.md.

Ayuda oficial: https://support.google.com/drive/answer/10838124?hl=es
