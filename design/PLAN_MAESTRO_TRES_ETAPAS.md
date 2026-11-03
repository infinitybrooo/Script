# INFINITY BROTHERS SCRIPT EDITOR
## Plan maestro de implementación en tres etapas

### CONTEXTO GENERAL

Estás trabajando en CHEATGUYS! Script, versión auditada 0.9.0, una aplicación nativa Windows desarrollada en C#/.NET 10, WPF y XAML.

Existe un núcleo independiente denominado `Core`, un modelo semántico de guiones y un formato editable `.cgs.json`.

El programa dispone de edición por bloques, escritura continua, personajes, fichas, guardado local, importación de documentos, exportación DOCX/PDF y conexión parcial con Google Drive.

Utiliza como referencia el documento `DIAGNOSTICO_TECNICO_2026-11-03.md`, pero verifica el estado actual del repositorio antes de actuar.

El objetivo es evolucionar la aplicación hacia **Infinity Brothers Script Editor**, una herramienta general de escritura y gestión de guiones para todas las producciones de Infinity Brothers Studios.

CheatGuys! será el primer proyecto operativo. Los demás proyectos podrán añadirse posteriormente.

**No reconstruyas la aplicación. Reutiliza la arquitectura, interfaces y funciones existentes siempre que sea posible.**

---

# REGLAS GENERALES OBLIGATORIAS

1. Divide el desarrollo en exactamente TRES ETAPAS.
2. Completa y verifica una etapa antes de iniciar la siguiente.
3. Solicita mi aprobación para pasar a la siguiente etapa.
4. No elimines, sobrescribas ni conviertas masivamente documentos existentes sin autorización.
5. Conserva la compatibilidad con los archivos `.cgs.json` actuales y sus esquemas anteriores.
6. Realiza respaldos verificables antes de migraciones.
7. Implementa pruebas automáticas y pruebas funcionales por etapa.
8. No alteres la página pública de CheatGuys!.
9. Puedes utilizar las herramientas de desarrollo disponibles, incluidas las skills, Wrangler y Computer Use, cuando corresponda y estén autorizadas.
10. Solicita mi intervención para autenticaciones, permisos sensibles y operaciones administrativas que lo requieran.
11. Nunca solicites contraseñas ni expongas tokens, secretos o credenciales en chats, código, repositorios o registros.
12. No actives restricciones de acceso hasta verificar las cuentas fundadoras.
13. Mantén el programa utilizable durante el proceso de desarrollo.
14. No realices despliegues de producción, operaciones destructivas ni crees recursos con costos sin autorización.
15. No declares funcional una integración que no haya sido probada.

Antes de modificar, inspecciona el repositorio, el estado de Git, los cambios pendientes y las dependencias. No descartes trabajo existente.

---

# ETAPA 1. ARQUITECTURA MULTIPROYECTO Y GESTIÓN DOCUMENTAL

## Objetivo

Convertir el editor actual en una aplicación multiproyecto, conservando íntegramente sus funciones de escritura.

Implementar la navegación, biblioteca documental, identificación de guiones, importación y administración local.

## 1.1. Pantalla de bienvenida

Diseñar la pantalla inicial con dos modalidades:

**Iniciar como colaborador**
- Acceso mediante identidad Google cuando la segunda etapa esté disponible.
- Acceso a proyectos autorizados.
- Continuación de sesiones válidas.

**Iniciar como invitado**
- No requiere autenticación.
- Permite abrir documentos locales independientes.
- Permite crear documentos sin proyecto.
- Permite utilizar las herramientas de escritura, importación y exportación compatibles.
- No permite administrar bibliotecas de proyectos.

Durante esta primera etapa, mantener un modo de desarrollo seguro que permita probar la gestión multiproyecto sin activar todavía la autenticación obligatoria.

## 1.2. Área de trabajo

Implementar tres posibilidades:

**Trabajar sin proyecto**
- Crear un documento independiente.
- Abrir un archivo desde el equipo.
- Editar y guardar localmente.
- Posteriormente, permitir incorporarlo a un proyecto.

**Trabajar en proyecto existente**
- Mostrar proyectos disponibles.
- Abrir su biblioteca.
- Exigir autenticación cuando esa función quede implementada en la etapa 2.

**Crear proyecto**
- Proyecto local.
- Proyecto sincronizado.

Ambas modalidades requerirán autenticación en el funcionamiento definitivo. La sincronización se habilitará en la segunda etapa.

No impedir el trabajo independiente como invitado.

## 1.3. Biblioteca de proyectos

Crear una pantalla de biblioteca con tres secciones principales.

### A. Temporadas y episodios

- Temporadas.
- Episodios.
- Minisodios.
- Especiales.
- Guiones sin numeración.
- Documentos cinematográficos que no requieren temporadas.
- Botón «Nuevo guion».
- Botón «Importar guion».
- Acceso a documentos recientes.
- Búsqueda de guiones.

Las temporadas deben ser opcionales, porque Infinity Brothers también desarrolla producciones que no utilizan estructura episódica.

### B. Personajes

- Personajes independientes por proyecto.
- Fichas y datos asociados.
- Referencias y vínculos internos.
- Evitar que personajes de distintas producciones se mezclen accidentalmente.

### C. Material de apoyo

- Documentación narrativa.
- Guías editoriales.
- Cronologías.
- Referencias visuales.
- Documentos auxiliares.
- Archivos de consulta.

Esta sección no debe convertir automáticamente todo documento de apoyo en un guion.

## 1.4. Apertura del editor

Cuando el usuario seleccione un capítulo, debe abrirse el editor WPF existente.

Conservar:
- Edición por bloques.
- Escritura continua.
- Tipos de bloque y modalidades.
- Personajes.
- HUD y elementos especiales.
- Búsqueda.
- Deshacer y rehacer.
- Importación.
- Exportación.
- Guardado automático.
- Recuperación de documentos.

No desarrollar un segundo editor innecesario.

## 1.5. Identidad de documentos

Implementar identificadores permanentes:

- `ProjectId`
- `DocumentId`
- `SceneId`
- `BlockId`
- `CharacterId`

Los identificadores no deben depender del nombre del documento ni de su carpeta.

Crear un catálogo que registre:

- Proyecto.
- Tipo de guion.
- Temporada.
- Episodio.
- Título.
- Formato de origen.
- Formato de trabajo.
- Ubicación principal.
- Archivo original.
- Revisiones.
- Estado de sincronización.

Separar la identidad documental de las ubicaciones físicas.

## 1.6. Formato editable

Mantener `.cgs.json` como formato nativo del programa.

El formato debe preservar el modelo semántico existente.

No convertir automáticamente los documentos Word existentes durante una exploración de carpetas.

## 1.7. Importación y compatibilidad

Investigar e implementar por adaptadores los formatos correspondientes, priorizando:

- `.cgs.json`
- `.docx`
- `.fdx` de Final Draft.
- `.fountain`
- `.rtf`
- `.txt`
- `.pdf` para consulta e importación asistida.

Investigar también formatos antiguos o específicos de Final Draft, Celtx, Fade In y WriterDuet cuando exista documentación suficiente.

Diferenciar:
- Lectura.
- Visualización.
- Importación estructurada.
- Edición directa.
- Guardado en formato original.
- Exportación.

Priorizar edición directa de FDX y Fountain si puede demostrarse conservación de datos mediante pruebas de ida y vuelta.

No anunciar edición nativa de un formato cuando únicamente se haya implementado importación.

No perder silenciosamente elementos desconocidos o incompatibles. Conservar el original y ofrecer guardar una copia.

Permitir trabajar localmente con documentos independientes, sin asociarlos obligatoriamente a la biblioteca.

## 1.8. Clasificación automática

Al importar un documento, analizar:
- Título.
- Encabezados.
- Estructura de escenas.
- Metadatos existentes.
- Carpeta de origen.
- Identificadores reconocidos.

Sugerir proyecto, temporada, episodio y tipo.

Solicitar confirmación cuando la clasificación sea ambigua.

No inventar asignaciones editoriales.

Después de confirmar, registrar la clasificación para no repetir el análisis cada vez.

## 1.9. Creación de documentos

Al crear un guion desde la biblioteca:

1. Validar sus metadatos.
2. Asignar identificadores permanentes.
3. Determinar su ubicación.
4. Crear el editable `.cgs.json`.
5. Asociarlo al catálogo del proyecto.
6. Guardarlo de forma segura.
7. Actualizar la biblioteca.
8. Abrir el editor.

Implementar protección contra duplicados y operaciones fallidas.

### Caso de prueba obligatorio

- Proyecto: Nuevo proyecto.
- Tipo: Minisodio.
- Temporada: 4.
- Episodio: 14.
- Título: CheatSad!.

Verificar que se asigne al proyecto seleccionado, sin deducir su pertenencia a CheatGuys! por el nombre.

El caso de prueba no debe alterar documentos de producción.

## 1.10. Preparación del almacenamiento

Crear una interfaz independiente de almacenamiento que permita proveedores:

- Local.
- Google Drive.
- NAS futuro.

Separar repositorio, caché, sincronización y respaldos.

No activar todavía la sincronización centralizada.

## Condiciones para aprobar la etapa 1

- La aplicación compila.
- Los guiones existentes siguen abriéndose correctamente.
- La edición y exportación continúan funcionando.
- Se pueden crear varios proyectos independientes.
- Personajes y fichas quedan separados.
- Se puede crear un guion y clasificarlo correctamente.
- La importación no sobrescribe originales.
- Se puede trabajar localmente sin internet.
- Los documentos anteriores siguen siendo compatibles.
- Se documentan los formatos cuyo soporte aún es parcial o experimental.

Entregar un informe y solicitar aprobación antes de comenzar la etapa 2.

---

# ETAPA 2. AUTENTICACIÓN, ADMINISTRACIÓN Y GOOGLE DRIVE

## Objetivo

Integrar las cuentas Google de los colaboradores, el panel de administración y el almacenamiento oficial del estudio.

## 2.1. Infraestructura

Reutilizar Cloudflare cuando resulte adecuado.

Evaluar e implementar:
- Worker para API privada.
- Cloudflare D1 para usuarios, proyectos y permisos.
- Configuración segura de secretos.
- Registro de operaciones administrativas.

Utilizar Wrangler para automatizar la configuración autorizada.

Mantener el backend privado separado del proyecto de la página pública de CheatGuys!.

## 2.2. Administradores fundadores

Antes de habilitar restricciones de acceso, configurar DOS administradores fundadores:

- Ramón Hernández.
- Ángel Hernández.

Solicitar sus direcciones Google reales durante la configuración.

No inventar cuentas.

Implementar un proceso seguro de inicialización mediante herramienta administrativa protegida, nunca mediante una ruta pública sin autenticar.

Ambos deben contar inicialmente con permisos administrativos.

Vincular las cuentas al identificador estable `sub` de Google después de verificar su identidad.

Prohibir que el último administrador activo se elimine o pierda accidentalmente sus privilegios.

Preparar recuperación administrativa protegida mediante Cloudflare.

## 2.3. Inicio de sesión

Implementar autenticación Google OAuth 2.0/OpenID Connect adecuada para aplicaciones de escritorio.

- Navegador del sistema.
- PKCE donde corresponda.
- Validación del token en servidor.
- Verificación de usuario autorizado.
- Sesión segura.
- Cierre de sesión.
- Revocación de acceso.
- Manejo de expiraciones.

No utilizar las credenciales de almacenamiento de Drive como identidad de todos los colaboradores.

La primera configuración deberá probarse con ambas cuentas fundadoras.

**No activar el bloqueo de usuarios no autorizados hasta comprobar que los dos administradores pueden iniciar sesión correctamente.**

## 2.4. Panel de administración WPF

Implementar dentro de la aplicación:

`Configuración → Administración del estudio`

Funciones:
- Visualizar usuarios.
- Autorizar nuevas cuentas Google.
- Asignar roles.
- Bloquear y reactivar usuarios.
- Consultar estados de invitación.
- Consultar actividad administrativa.
- Administrar permisos por proyecto.

Roles:
- Administrador.
- Editor.
- Comentarista.
- Lector.

Toda autorización deberá comprobarse también en el servidor.

El panel no debe depender de modificar código ni ejecutar manualmente comandos para gestionar colaboradores habituales.

## 2.5. Integración de Drive

Utilizar la cuenta oficial de Infinity Brothers Studios para almacenar los proyectos sincronizados.

Mantener separados:
- Identidad del colaborador.
- Permisos de acceso.
- Autorización de Drive.
- Almacenamiento documental.

La cuenta oficial debe autorizar el acceso mediante OAuth y permisos mínimos compatibles con las operaciones necesarias.

No almacenar tokens de Drive en el cliente distribuido.

## 2.6. Vinculación de carpetas

Implementar un asistente para:

1. Seleccionar una carpeta autorizada de Drive.
2. Explorar su contenido y subcarpetas.
3. Identificar archivos compatibles.
4. Reconocer los guiones ya registrados.
5. Detectar duplicados y versiones.
6. Asociar documentos con episodios.
7. Registrar identificadores de Drive.
8. Crear carpetas necesarias con autorización.
9. Conservar intactos los documentos originales.

No suponer que el alcance `drive.file` permite explorar automáticamente cualquier carpeta antigua. Verificar los permisos reales.

No mover ni modificar masivamente archivos sin confirmación.

## 2.7. Guardado automático y sincronización

Implementar:
- Guardado local seguro.
- Subida automática del editable nativo.
- Versionado.
- Recuperación de errores.
- Identificación de cambios remotos.
- Resolución de conflictos.
- Estado visible de sincronización.

Distinguir:
- Guardado local.
- Subida pendiente.
- Sincronizado.
- Error.
- Conflicto.

Los documentos Word importados deben conservarse como originales o referencias.

No sobrescribir automáticamente los Word con el JSON ni viceversa.

## 2.8. Proyectos locales y sincronizados

Un proyecto local debe poder trabajar sin subir sus archivos a Drive.

Un proyecto sincronizado debe utilizar el almacenamiento del estudio.

Permitir convertir un proyecto local a sincronizado mediante un procedimiento seguro.

Preservar la edición sin conexión de documentos autorizados, definiendo la vigencia de sesiones y el comportamiento de revocaciones.

## Condiciones para aprobar la etapa 2

- Ambos administradores fundadores pueden entrar.
- Usuarios no autorizados son rechazados.
- El panel permite administrar cuentas.
- Los permisos por proyecto funcionan.
- La cuenta oficial de Drive está vinculada.
- La biblioteca identifica documentos existentes.
- Un guion nuevo se guarda en la carpeta correspondiente.
- Se verifican las subidas y revisiones.
- Cerrar y volver a abrir no pierde información.
- La edición local continúa funcionando.
- Se han probado errores de conexión y recuperación.
- Existe un mecanismo administrativo seguro para recuperar acceso.

Entregar informe y solicitar aprobación antes de comenzar la etapa 3.

---

# ETAPA 3. COLABORACIÓN EN TIEMPO REAL Y ANDROID

## Objetivo

Permitir que varios colaboradores trabajen simultáneamente y desarrollar una aplicación Android que comparta usuarios, bibliotecas y guiones.

## 3.1. Servicio colaborativo

Investigar la integración más adecuada con WPF y el modelo existente.

Evaluar:
- CRDT.
- Yjs mediante adaptador o puente compatible.
- Alternativas .NET mantenidas.
- WebSockets.
- Cloudflare Durable Objects.

No instalar Yjs suponiendo que existe un binding nativo WPF listo para usar.

Implementar primero un prototipo controlado y medir la conservación de documentos.

## 3.2. Edición simultánea

Implementar progresivamente:
- Presencia de usuarios.
- Cursores y selecciones remotos.
- Identificación visual de colaboradores.
- Ediciones en distintas escenas.
- Ediciones simultáneas en un mismo bloque, cuando el mecanismo elegido lo soporte correctamente.
- Resolución de operaciones concurrentes.
- Reconexión.
- Historial de versiones.
- Deshacer/rehacer local que no revierta cambios ajenos.

No reemplazar de golpe el sistema de edición sin pruebas de regresión.

Si la edición simultánea dentro del mismo bloque requiere una arquitectura distinta, presentar un prototipo y explicar sus limitaciones antes de activarla.

No confundir bloqueos temporales de escena con colaboración CRDT completa.

## 3.3. Persistencia colaborativa

El servidor debe coordinar cuál es la revisión autoritativa.

Google Drive continuará siendo el almacenamiento del estudio y destino de respaldos, pero no debe utilizarse como sustituto del motor de operaciones simultáneas.

Diseñar una persistencia que soporte recuperación tras interrupciones y permita migrar posteriormente al NAS.

## 3.4. Versión Android

Crear una aplicación Android compatible con el mismo sistema de proyectos.

Priorizar C# y reutilización del núcleo .NET.

Evaluar .NET MAUI o una implementación .NET Android adecuada.

No intentar convertir directamente las ventanas WPF en una APK.

Crear una interfaz móvil independiente y simplificada.

## 3.5. Flujo de Android

Pantalla inicial:
- Continuar trabajando.
- Mis proyectos.
- Trabajar sin proyecto.
- Cuenta.

Mantener el sistema:
- Colaborador.
- Invitado.

Un colaborador podrá acceder a proyectos autorizados mediante su cuenta Google.

Un invitado podrá trabajar con documentos locales independientes.

## 3.6. Biblioteca móvil

Incluir:
- Temporadas y episodios.
- Personajes y fichas.
- Material de apoyo.
- Búsqueda.
- Documentos recientes.

No es necesario incorporar todo el panel administrativo de escritorio en la primera versión móvil.

## 3.7. Editor compacto

Diseñar para pantallas táctiles.

Priorizar:
- Una escena visible a la vez.
- Edición por bloques.
- Corrección de diálogos.
- Modificación de acotaciones.
- Escritura de escenas nuevas.
- Consulta de personajes.
- Comentarios.
- Notas rápidas.
- Reordenación de bloques.
- Dictado mediante el teclado del sistema.

No imponer límites artificiales que impidan escribir un guion completo.

La versión móvil debe ser compacta, no un editor incompatible o mutilado.

## 3.8. Sincronización entre dispositivos

Permitir:
- Abrir en Android un guion iniciado en Windows.
- Recuperar su última versión sincronizada.
- Editar desde el teléfono.
- Mostrar los cambios en escritorio.
- Trabajar sin conexión cuando exista una copia autorizada.
- Sincronizar cambios pendientes.
- Identificar conflictos.
- Conservar el mismo `DocumentId` entre plataformas.

No declarar sincronizado un cambio que únicamente existe en el dispositivo.

## 3.9. Compilación APK

Preparar:
- Entorno Android.
- Dependencias.
- Configuración de paquetes.
- Identificador de aplicación.
- Firma de distribución.
- Instalación de prueba.
- Pruebas con dispositivos reales.

Conservar las claves de firma fuera del repositorio.

## Condiciones para aprobar la etapa 3

- Dos usuarios pueden editar el mismo proyecto sin pérdida de datos.
- La presencia muestra quién está conectado.
- Las operaciones remotas no rompen el formato.
- Los conflictos se manejan correctamente.
- La desconexión y reconexión no producen pérdidas.
- La aplicación Android abre documentos compatibles.
- Se pueden editar escenas y diálogos.
- La sincronización Windows/Android funciona.
- Se verifica la integridad de los documentos compartidos.
- Existe una APK de prueba instalada y validada.
- Las funciones todavía experimentales quedan identificadas.

---

# INFORME FINAL DE CADA ETAPA

Al terminar cada etapa, entregar:

1. Funciones implementadas.
2. Archivos y módulos modificados.
3. Decisiones de arquitectura.
4. Migraciones realizadas.
5. Pruebas ejecutadas y resultados.
6. Funciones pendientes.
7. Limitaciones encontradas.
8. Riesgos residuales.
9. Configuraciones o autenticaciones que necesito realizar.
10. Recomendación para la siguiente etapa.

Si una función no es viable con la arquitectura existente, detalla el problema y presenta alternativas antes de reemplazarla.

No pases a la siguiente etapa sin mi aprobación.

# ORDEN DE EJECUCIÓN

**Comienza exclusivamente con la ETAPA 1.**

Antes de modificar archivos, presenta un resumen de los módulos afectados y el procedimiento de respaldo y prueba.

Después implementa la etapa 1, conserva los documentos existentes y verifica el funcionamiento del editor.

Al completarla, detente y solicita autorización para la etapa 2.

**Objetivo final: una aplicación multiproyecto profesional, compatible con los guiones existentes, con autenticación Google, almacenamiento Drive/NAS intercambiable, colaboración y versión Android.**