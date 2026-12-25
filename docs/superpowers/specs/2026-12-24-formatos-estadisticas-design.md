# Intercambio, exportación selectiva y estadísticas · diseño

Aprobado por Ramón el 2026-12-24. Entrega de ensayo: sin publicar, sin push.

## Intención
Intercambiar guiones con otros programas sin perder texto, exportar solo lo necesario (por ejemplo, líneas de ciertos personajes) y aprovechar las estadísticas con una duración aproximada del capítulo.

## Enfoque elegido
Todo el cálculo vive en `app/Core` y lo comparten Windows y Android. La exportación selectiva produce una copia reducida del guion y reutiliza los exportadores. Se descartó filtrar dentro de cada exportador (seis copias de la misma regla) y leer `.fadein`/`.celtx` directamente (Final Draft y Fountain cubren el intercambio).

## Comportamiento
1. **Importar FDX/Fountain:** ninguna línea se pierde. V.O./O.S./teléfono son modalidad, no personaje nuevo. Los nombres se vinculan a la ficha existente solo por coincidencia exacta sin distinguir mayúsculas. Notas a bloque Nota. Diálogo simultáneo como parlamentos seguidos y con aviso. Números de escena a `DisplayNumber`. Portada: título y autores del archivo; autores vacíos si no constan. Dudas en la pantalla de revisión de Word. En Windows se puede actualizar un capítulo existente.
2. **Exportar FDX/Fountain:** desde bloques. Recursos propios como texto legible y con aviso previo de pérdidas. Notas editoriales excluidas.
3. **Extracto:** escenas, personajes, encabezados, acotaciones, acciones y línea anterior como pie. Conserva número de escena. Identidad nueva: nunca se confunde con el capítulo. En etapa Final se ofrece como copia de trabajo; la entrega oficial no cambia.
4. **Duración:** estimación con rango. Ritmo y calibración en preferencias del equipo, nunca en el guion.
5. **Estadísticas:** Personajes, Escenas y Ritmo; un clic lleva a la escena. El panel lateral queda como resumen.
6. **Lectura:** continua, resaltar o aislar personajes, duración por escena.
7. **Revisión técnica:** posibles personajes duplicados, encabezados incompletos, escenas vacías, parlamentos muy largos y elementos que cambian al exportar.

## Límites
Sin cambios en servidor, esquema ni sincronización. Fuera: publicación, modo de grabación, dos columnas, bloqueo de páginas. La apertura en Final Draft real queda sin comprobar.
