# Prueba simultánea real de Windows — 1.3.2

Fecha: 5 de noviembre de 2026. Se utilizaron Ramón Hernández y Angel Hernández, autenticados realmente mediante Google, con sub distintos. No se sustituyeron por usuarios de ensayo. La selección de la segunda cuenta la completó personalmente el usuario cuando Computer Use no pudo verificar la URL de Chrome.

## Documento y protección de producción

La prueba se realizó dentro de los editores WPF nativos y mediante el backend remoto WSS/Drive API. Se creó el proyecto independiente «Verificación colaborativa · técnica», con carpeta propia en el Drive oficial. Guion «VERIFICACIÓN COLABORATIVA · NO CANON». No se editaron los 82 guiones de CheatGuys ni sus Word originales.

ProjectId técnico: b25e23ee-a59f-4423-b004-8b66008d19d8. Carpeta: https://drive.google.com/drive/folders/1__R93V2titHmaw6E8ebz3Sbz2Kb9IS5X. Los archivos técnicos quedan conservados como evidencia, separados de la producción.

## Casos comprobados

1. Ramón y Ángel figuran juntos en la presencia del mismo guion, con identidades verificadas diferentes.
2. Ediciones concurrentes en acción y diálogo convergen entre ambos editores. Unicode y los elementos cinematográficos se conservan.
3. Un comentario de Ángel aparece en el historial de Ramón, con autor real fijado por el servidor.
4. Dos propuestas concurrentes en un mismo bloque producen un conflicto; ambas propuestas se conservan. Se guardó un respaldo antes de elegir la versión confirmada.
5. La reconexión recupera el mismo modelo semántico en ambos clientes.
6. El primer cliente guarda la pareja CGS/Word en Drive.
7. Se detectó y corrigió un falso conflicto del segundo cierre: los contenidos coincidían, pero UpdatedAt era distinto. La comparación nueva excluye únicamente UpdatedAt y Revision; diálogos, personajes, imágenes, estilos, identidad y cualquier otro dato siguen comparándose.
8. La reanudación del cierre con la identidad real de Ángel confirmó la pareja ya existente sin duplicarla ni sobrescribirla: hash e IDs CGS/Word remotos permanecieron iguales.
9. Descarga y reapertura desde Drive conservan el guion compartido; el Word contiene word/document.xml. La caché queda con el hash confirmado, sin pending ni conflict.
10. El historial remoto conserva cambios de ambos autores y el comentario de la prueba.

## Correcciones entregadas

Core/ProjectEquivalence.cs compara el contenido completo normalizando solo los dos metadatos de guardado. StudioAccount.PublishDocument, ante un 409, descarga la pareja vigente con comprobación de hash e identidad; solo si el contenido es equivalente adopta esa pareja y actualiza caché/recibo. Si existe un cambio real, se mantiene el conflicto. Se comprueba además que la copia local no haya cambiado mientras se consultaba el servidor.

La conexión WSS también encola los primeros mensajes hasta asignar el socket al documento y refresca la insignia de conexión al terminar; evita un indicador desconectado obsoleto tras reconectar.

## Evidencia y validación

outputs/cheatguys-script/real-pair/real-pair-checks.txt conserva la ejecución inicial y el fallo encontrado, sin ocultarlo. real-pair-resume.txt documenta el cierre/reapertura tras la corrección. Capturas reales ramon-editor.png, angel-editor.png e historial-real.png compartidas en el chat. La captura de Ángel contiene el indicador anterior a la corrección de refresco; los registros remotos y la convergencia verifican la reconexión.

105 comprobaciones Core, incluidas equivalencia de metadatos y rechazo de una diferencia real de diálogo. Diez comprobaciones de sincronización, incluido el cierre equivalente. Compilación sin errores ni advertencias. El helper RealPairVerification.cs conserva un procedimiento reproducible: --verify-real-pair y --verify-real-pair-close. Los textos e identidades de ensayo locales no se usan para declarar esta prueba real.

## Límites

Esta aceptación cubre la colaboración por elementos y los casos listados con dos clientes. No implica CRDT carácter por carácter, cursores remotos, sincronización de fichas, pruebas de carga ni todos los escenarios de desconexión prolongada. La prueba simultánea de Windows deja de estar pendiente dentro de este alcance. Android sigue sin iniciarse; su implementación requiere el siguiente paso acordado con el usuario.

## Entrega instalada

Instalada 1.3.2+0612bbfe9ca18cc6cc2074e889013e6472ecd0d8 con salida 0 del instalador. EXE, DLL WPF y Core coinciden con la publicación. La instalación ejecutó otra vez el cierre/reapertura remoto con Ángel y confirmó contenido, Word, IDs, hash e historial de ambos autores. Cinco pruebas adicionales del editor local pasaron tras corregir la asignación del socket y el indicador de reconexión. El instalador privado 1.3.2 y su SHA-256 están publicados en downloads/ y enlazados en README.
