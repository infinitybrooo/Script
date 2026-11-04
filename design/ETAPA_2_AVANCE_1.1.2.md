# Etapa 2 en curso — 1.1.2

Continúa el avance técnico de `ETAPA_2_AVANCE_1.1.1.md`. La etapa 2 no está completa y la etapa 3 no se ha iniciado.

## Pruebas reales realizadas el 3 de noviembre de 2026

- La versión 1.1.1 se instaló mediante el instalador, con cierre normal de la versión anterior, sin forzar procesos ni reiniciar Windows. Los hashes del ejecutable y de ambos ensamblados coinciden con la publicación; la versión contiene el commit `3b1ae7e86f178606d175a251b9c6bb8270979583`.
- Se abrió normalmente desde el equipo con una sola ventana inicial.
- Se importó el cliente Windows desde la interfaz instalada. La configuración de una ejecución anterior desde Codex estaba en el AppData virtualizado del paquete de Codex; no se confundió ese almacén con el del programa iniciado normalmente. No se movieron catálogos o guiones para resolverlo.
- Ramón inició sesión mediante el navegador del sistema. WPF mostró su identidad y rol **Administrador**, y el servidor confirmó una sesión activa. No se usaron identidades simuladas para esta prueba.
- Con autorizaciones expresas del usuario, se creó el cliente OAuth web, se habilitó Google Drive API en **infinity-brothers-script**, se añadió únicamente la cuenta oficial como tester y se concedieron `drive.readonly` y `drive.file`.
- El backend verificó la identidad oficial, guardó una conexión con el refresh token cifrado y devolvió «Drive autorizado». No se imprimieron credenciales ni se incorporaron a Git o al instalador.
- WPF recuperó la cuenta vinculada y el alcance real. La exploración consultó Mi unidad, abrió **CHEATGUYS!** y mostró carpetas existentes, entre ellas **00 Fuentes y biblias** y **03 Control editorial**. Esta prueba utiliza Google real y renovación de acceso en el servidor, no el transporte simulado.
- No se crearon, borraron, convirtieron, movieron ni sobrescribieron documentos en Drive. No se asignaron permisos de colaboradores ficticios en el servidor real.

Las capturas privadas de prueba permanecen en `outputs/cheatguys-script/`: `stage2-oauth-clientes.png`, `stage2-drive-consentimiento.png`, `stage2-drive-autorizado.png`, `stage2-drive-conectado.png`, `stage2-drive-exploracion-real.png`. Los respaldos y sus hashes están documentados en el avance anterior.

## Correcciones de 1.1.2

- El inicio utiliza «Cuenta del estudio» y remite allí al estado real; deja de afirmar permanentemente que Drive está pendiente.
- El selector de consulta de originales refleja el permiso de lectura que ya está concedido.
- Los errores de renovación de Drive indican dónde volver a autorizarlo y conservan la sesión independiente del colaborador. Las respuestas desconocidas no se muestran literalmente.
- Compilación sin errores ni advertencias y 14 comprobaciones de identidad WPF, incluidas las regresiones de estas correcciones. Las 17 pruebas del backend y las 18 pruebas funcionales del editor corresponden al mismo código funcional descrito en 1.1.1.

## Entrega instalada y conservación de sesión

La versión **1.1.2+3fca6199262d73ac6074518cf5710032a06771d4** está instalada en `C:/Users/Ramon/AppData/Local/Programs/CheatGuysScript`. El instalador terminó con código 0; los hashes de EXE, ensamblado WPF y Core coinciden con `Windows-1.1.2`.

Se cerró la versión anterior de forma normal durante la actualización y se volvió a iniciar la aplicación desde el equipo: apareció una sola ventana inicial. Al abrir Cuenta del estudio, conservaba la sesión de Ramón como administrador, la configuración local protegida y la conexión oficial de Drive, sin volver a importar credenciales ni repetir el inicio de sesión. La opción de lectura aparecía marcada de acuerdo con el permiso real.

Evidencia de esta comprobación: `stage2-final-reopened-1.1.2.png`, `stage2-install-1.1.2.log` y `stage2-delivery-1.1.2.json` en la carpeta local de resultados. Los documentos de Drive permanecieron sin cambios.

## Límites y siguiente trabajo

1. Ángel verificará su identidad después, según indicó el usuario. No se han activado restricciones locales.
2. Explorar una carpeta no la vincula aún a un proyecto ni convierte sus archivos en una biblioteca sincronizada.
3. Faltan reconocimiento de documentos, asociación de carpeta por proyecto, subida automática del editable, revisiones, cambios remotos, conflictos y recuperación de errores de sincronización.
4. Las autorizaciones y permisos del servidor se implementaron y probaron; la biblioteca local mantiene su modo de desarrollo y no se presenta como acceso documental restringido definitivo.
5. La aplicación OAuth permanece en **Prueba**, sin publicación de producción, marca verificada ni facturación. Google limita a siete días los refresh tokens emitidos en esta modalidad cuando se piden permisos de Drive; será necesario volver a autorizar o completar la preparación de producción con aprobación. [Documentación de Google](https://developers.google.com/identity/protocols/oauth2).
6. La política de copias autorizadas sin conexión y revocaciones documentales sigue pendiente. Las sesiones del estudio duran ocho horas; el trabajo independiente local continúa disponible.

La infraestructura permanece en el Worker y D1 exclusivos del editor. La página pública de CheatGuys no se modificó.
