# Infinity Script — Foco nocturno / Instrument Sans
Fecha: 16 de noviembre de 2026, America/Mexico_City.
Alcance: aplicación nativa Windows WPF 1.9.1 y Android MAUI 0.7.0 (29). No es un prototipo web.

## Referencia y evidencia
- Dirección elegida: segunda imagen de la ideación, Foco nocturno.
- Tipografía elegida: primera familia del comparador, Instrument Sans. Ajustes del usuario: títulos de 35 px y peso 700; interfaz de 15 px. La fuente del manuscrito permanece a elección del usuario.
- Referencia consolidada: C:/Users/Ramon/Documents/Codex/2026-11-09/new-chat/outputs/infinity-script-renovacion-visual-2026-11-16/foco-nocturno-instrument-sans.png.
- Implementación Windows: C:/Users/Ramon/Documents/Codex/2026-11-09/new-chat/outputs/infinity-script-renovacion-visual-2026-11-16/implementacion/windows-1.9.1/09-foco-nocturno.png.
- Comparación completa: la referencia y la implementación se abrieron juntas en la misma entrada de comparación, junto con la ventana compacta. No se presentan como una comparación compuesta píxel a píxel.
- Fuente: 1487×1058, incluye aproximadamente 40 px de barra de título. Captura WPF: 1487×1018 de contenido, a 96 DPI; excluye la barra nativa. Se comparó el contenido equivalente sin atribuir esa diferencia de marco a la UI. No se estiraron los archivos.
- Estado: biblioteca de CheatGuys!, temporada 1, tema oscuro. La captura de apariencia usa carátula y metadatos reales leídos del catálogo, con identidad y estados de ensayo aislados; no abre ni guarda los capítulos oficiales.
- Recorrido funcional WPF: proyecto de ensayo con doce guiones y dos personajes, ventana 1440×920, versión compacta 960×600 y catálogo de 1000 filas.
- Android: emulador API 29, paquete .qa aislado; teléfono 720×1280 a 320 DPI. La disposición ancha se comprobó con tamaño lógico 1600×1000 a 160 DPI, reducido por el skin del teléfono. Se restauraron tamaño y densidad originales. No es prueba en una tablet física.
- Capturas Android aceptadas: android-biblioteca-final.jpg, android-busqueda-final.jpg, android-editor-final.jpg, android-tablet-1600x1000.jpg y android-inicio-final.jpg, dentro de implementacion/.
- Las capturas de Android proceden de Computer Use. Se rechazó una captura ocluida por ChatGPT y se volvió a mostrar el emulador antes de aceptar la captura final.

## Historia de comparación y correcciones
1. [P2, corregido] La primera lista conservaba un hover azul ajeno al tema. Se hizo que los contenedores hereden la plantilla oscura de la aplicación. Evidencia posterior: windows-1.9.1/09-foco-nocturno.png.
2. [P2, corregido] La biblioteca conservaba una fila adicional de importación/filtro que restaba protagonismo al guion. Importar y tipo de guion siguen disponibles en Más; se eliminó esa barra de la composición principal.
3. [P2, corregido] El navegador de producción y la carátula tenían poco peso respecto de la referencia. En escritorio se usan 100/280 px para rail/contexto, con carátula proporcional de hasta 340 px; en ventana compacta se usan 78/190 px y una carátula menor.
4. [P2, corregido] La etiqueta Producción se recortaba en el rail a 960×600. Se redujo el padding de los botones compactos; la captura final muestra todas las acciones persistentes.
5. [P2, corregido] El selector Android mostraba texto claro sobre lila claro. Ahora usa superficie oscura y texto de alto contraste.
6. [P2, corregido] El teclado Android dejaba casi sin espacio a la lista. Al enfocar búsqueda en teléfono se contraen título y temporadas. La captura android-busqueda-final.jpg muestra «bosque» y su resultado completo con teclado abierto; el resultado se abrió y se comprobó el editor.
7. [Funcional, corregido] La actualización de etiquetas de etapa comparaba referencias de delegados. Ahora compara el delegado correcto y conserva la selección de teclado. La prueba verifica que Borrador llega de la respuesta de workflow del proyecto.

8. [P2, corregido en 1.9.1] La sesión real conservaba el indicador de colaboración del editor sobre el buscador de la biblioteca. Se oculta al abrir Inicio y durante los refrescos del panel compartido mientras la biblioteca esté visible. Se instaló la OTA verificada 1.9.1 y se comprobó la biblioteca real: buscador limpio, acción Continuar y etapas Borrador. Evidencia: windows-instalado-inicio-1.9.1.jpg y captura nativa instalada observada en el chat. El editor conserva el indicador de colaboración en su propio contexto.

## Cinco superficies de fidelidad
- Tipografía: cuatro TTF estáticos reales, pesos 400/500/600/700; WPF resuelve la cara Bold empaquetada y sus glifos españoles. Android usa alias por peso. Títulos 35/700, acciones 15 y títulos de episodio 18. Las maquetas de ImageGen son aproximadas; los valores tipográficos elegidos tienen prioridad. El manuscrito conserva su fuente.
- Composición: rail, contexto de producción/temporadas, escritura como acción dominante y lista con separadores. Se conserva la colección completa, incluido el capítulo que aparece en Continuar, para mantener búsqueda y navegación de biblioteca. Importación/filtro siguen accesibles sin la barra adicional.
- Color: carbón, superficies planas y lila de interacción; tokens compartidos entre plataformas. Selección y foco tienen texto/indicadores además del color. No se certifica conformidad completa de accesibilidad desde capturas.
- Imágenes/iconos: se usan el logo, carátula y referencias originales, sin recortes generados como UI ni sustituciones dibujadas. Iconos Fluent en Windows y recursos Lucide existentes en Android. Las iniciales de personajes son el estado real sin imagen de los datos de ensayo.
- Texto: nombres reales de capítulos en la captura representativa; etapas según respuesta/caché autorizada y «Etapa por consultar» cuando no hay confirmación. No se fuerza Borrador desde la interfaz. Se evitan mensajes «por API» en cada fila.

La comprobación de detalle incluye texto/selección en la captura compacta, la ficha nativa a tamaño completo, la cuenta y el campo/resultado de búsqueda Android. Esos detalles eran legibles en las capturas abiertas y complementan la comparación completa.

## Validación funcional
- Windows Release: 15 comprobaciones visuales/funcionales aprobadas, incluida fuente empaquetada, actualización de etapa, búsqueda, retorno, identidad de personajes, 960×600, apertura sin reescritura, herramientas, cuenta y reciclaje de 1000 filas.
- Inicio Windows: 12 comprobaciones aprobadas: movimiento reducido, ventana única, estados intermedios, marca completa, salida, eliminación de relojes y ausencia de overlay que bloquee la entrada.
- Guardado/sincronización: 11 comprobaciones aprobadas, incluidos conflictos, respaldos, copia sin conexión y edición local durante una descarga. El fixture antiguo se actualizó para emitir la notificación de cambios que ya utiliza el editor.
- Android: compilaciones Debug/Release sin errores ni advertencias. Instalación y recorrido en emulador; búsqueda «bosque», resultado, apertura y fuente monoespaciada del manuscrito observados. Buffer de crash vacío durante el recorrido.
- Editor Windows: navegación 224, documento 1128, papel máximo 840 y rail 72, iguales a la base. La altura de herramientas pasa de 135 a 133 por las métricas de la fuente; no se movieron paneles.
- APK Release: paquete studio.infinitybrothers.script, versión 0.7.0/código 29, minSdk 29, target 36, ABI arm64-v8a y x86_64; certificado original comprobado.
- Las capturas se guardan aparte de identidades, sesiones, bibliotecas y guiones de ensayo. Esos directorios privados no se incluyen en el ZIP de capturas.

## Límites y pulido posterior
No se han certificado Narrador/TalkBack, todos los escalados 150/200 %, uso prolongado ni el recorrido simultáneo entre cuentas en dispositivos físicos. El aspecto de hover/antialiasing depende del renderizador nativo. Las diferencias de densidad frente a ImageGen y la repetición de Continuar en la lista completa son adaptaciones deliberadas de la aplicación funcional, no pantallas faltantes.

## Implementación comprobada
- [x] Familia y pesos reales empaquetados, con OFL.
- [x] Biblioteca por producción y temporada; navegación/acciones existentes conservadas.
- [x] Tema común en biblioteca, fichas, cuenta, herramientas y producción.
- [x] Editor conserva disposición, texto e identidad.
- [x] Inicio más breve, sin espera decorativa mínima; reconciliación remota en segundo plano con protección frente a ediciones concurrentes.
- [x] Capturas y verificadores nativos.
- [x] Sin hallazgos P0/P1/P2 visuales pendientes.

final result: passed

