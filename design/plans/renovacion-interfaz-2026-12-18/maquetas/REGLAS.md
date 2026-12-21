# Reglas comunes del prototipo de la renovación

Prototipo visual de Infinity Script, «Foco nocturno» evolucionado (no rediseño completo). Se publica en un lienzo de diseño: cada pantalla es UN archivo `.dc.html` independiente bajo `project/`. Escribe SOLO los archivos que te asignen. No toques canvas.json, el código de la app ni nada fuera de tu carpeta. Sin red, sin commits.

## Formato obligatorio de cada archivo (un error falla en silencio)

```html
<!doctype html>
<html lang="es">
<head>
<meta charset="utf-8">
<title>Nombre corto de la pantalla</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet>
<style>
(pega aquí el bloque FUENTES de abajo, tal cual)
body{margin:0}
</style>
</helmet>
<div style="width: 1440px; height: 900px; box-sizing: border-box; background:#111317; color:#EEEAF2; font-family:'Instrument Sans', sans-serif; ...">
  ...
</div>
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{"$preview":{"width":1440,"height":900}}'>
class Component extends DCLogic {
  renderVals() { return { }; }
}
</script>
</body>
</html>
```
- La línea `<script src="./support.js"></script>` va EXACTA, aunque el archivo esté en una subcarpeta.
- Raíz de tamaño FIJO igual al del marco asignado; `$preview` con ese mismo tamaño. Nada puede salirse del marco: si no cabe, reduce o reparte en columnas.
- Cierra todo elemento no vacío y entrecomilla todo atributo. Estilos en línea (`style="…"`); `<helmet><style>` solo para fuentes, `body{margin:0}` y `:hover`/`:focus-visible`.
- `{{hueco}}` es solo búsqueda con puntos en lo que devuelve `renderVals()`: nunca expresiones (`{{a+b}}`, `{{!x}}` fallan). Calcula todo en `renderVals()`.
- Eventos: `onClick="{{ abrir }}"` con `abrir` devuelto por `renderVals()`; estado con `this.state` / `this.setState`. Condicionales `<sc-if value="{{ abierto }}" hint-placeholder-val="{{ false }}">…</sc-if>`; listas `<sc-for list="{{ filas }}" as="f" hint-placeholder-count="3">…{{ f.titulo }}…</sc-for>`. Para un estado por fila, precalcula en `renderVals()` (p. ej. `f.estilo`).
- Nada de `innerHTML`, `appendChild`, emoji, `<iframe>`, manejadores globales de teclado. Iconos: SVG en línea de trazo (estilo Lucide, `stroke="currentColor"`, `fill="none"`, 1.75 de grosor), cada acción con SU icono, nunca el mismo para todo.
- Accesible tal como se dibuja: `<button>` reales, `<label>` + `<input>`, `aria-label` en botones de solo icono, objetivo mínimo 44 px (48 dp en Android), texto 4,5:1.
- Texto de interfaz en español mexicano, breve, sin tecnicismos. El texto de pantalla va escrito en el marcado, no en props.
- Datos inventados de ensayo: producción «La última estación», capítulos como «T1 · E01 El andén vacío», personajes Elena, Bruno, Mara, Iván. Nunca CheatGuys ni nombres reales del estudio. Homónimos de ejemplo: dos «Ana Ruiz», una «edición» y otra «lectura».

## FUENTES (pegar tal cual en cada `<helmet><style>`)

```css
@font-face{font-family:'Instrument Sans';font-weight:400;src:url(/_blob/28c4ccf976543554ff0b818822016d6f) format('truetype')}
@font-face{font-family:'Instrument Sans';font-weight:500;src:url(/_blob/c6d8deda0dd2b105c7658e5f73f5b7bc) format('truetype')}
@font-face{font-family:'Instrument Sans';font-weight:600;src:url(/_blob/525633d3cca254f25e6f0386765a84e5) format('truetype')}
@font-face{font-family:'Instrument Sans';font-weight:700;src:url(/_blob/4ac2ca61c4c255d8b69ec682c3829534) format('truetype')}
```

## Paleta «Foco nocturno» (app/Core/StudioVisualTokens.cs) y lo que se añade

| Uso | Valor |
|---|---|
| Fondo | #111317 |
| Superficie | #1B1D23 |
| Elevado | #24252E |
| Texto | #EEEAF2 |
| Texto secundario | #B9B5C3 |
| Acento (acción principal, foco) | #C9ACFA, texto sobre acento #211333 |
| Seleccionado (fondo) | #30283E |
| Línea divisoria (decorativa) | #3C3B45 |
| Hover | #2C2D36 |
| **Nuevo · borde de control** (campos, desplegables, botones secundarios: 3,6:1) | #75727F |
| **Nuevo · éxito** | #7FD6A4 |
| **Nuevo · pendiente / aviso** | #F2C07A |
| **Nuevo · error / peligro** | #FF9C9C |
| **Nuevo · información / sincronización** | #8EC5FF |

Radios: paneles 10 px, controles 8 px. Texto base 15 px; títulos de pantalla 28 a 35 px, peso 600. Foco visible: contorno 2 px #C9ACFA con 2 px de separación. Los estados NUNCA solo por color: color + icono + palabra. Selección = fondo #30283E + barra o marca + peso 600 + `aria-current`.

## Vocabulario único (X-04)

Producción (colección editorial) · Inicio / Biblioteca · Gestión de etapas (tablero de Borrador a Final) · Hito (versión con nombre) · Observación (comentario anclado a una escena) · Sincronización (la acción), Drive del estudio (el destino). Etapas: Borrador, Preliminar, Revisión, Final. Plurales correctos: «1 solicitud», «2 solicitudes». Código de capítulo en UNA línea: «T1 · E01».

## Decisión aprobada por Ramón (X-01)

Aprobar una solicitud cambia SOLO la etapa y CONSERVA los editores ya guardados. La confirmación dice etapa de destino y quién queda con edición; si hay casillas marcadas sin aplicar, avisa: «Tienes cambios de editores sin aplicar; no se guardarán al aprobar». Una cuenta que ya no está en el equipo aparece como «Cuenta no disponible …1234», marcada, nunca desaparece en silencio.

## Capturas de hoy (para los marcos «Hoy»: `<img src="URL" alt="…">`, sin modificar)

| Archivo | URL |
|---|---|
| Logo Infinity (no alterar) | /_blob/790e577b6fcc7ffcea2f24902af41837 |
| Marca Infinity (icono) | /_blob/76560a3569cf30199bcfec459af35e34 |
| Windows · inicio | /_blob/1256ba250fd4fbaf5fdeeff1343e8a7b |
| Windows · revisiones con dos hitos | /_blob/9c0493a058509d86be5d2a872d2c6fcf |
| Windows · impacto | /_blob/7b7f9f7d954c82e88efd73929b489fea |
| Windows · tablero de producción | /_blob/d5fa3c9bdbb887c177eee2368a9932eb |
| Windows · detalle de solicitud | /_blob/f38439fa2a1a2a1e35387b18e916c66b |
| Windows · buscar en la temporada | /_blob/2ba89728403a40f380094418972d92e3 |
| Admin · producción 1440 | /_blob/5044c7413dfcd25a359e0f524bfd0430 |
| Admin · solicitud 1440 | /_blob/0ed53d8952df9b0b1d56f4c48a8e0be2 |
| Admin · producción móvil 390 | /_blob/6e50c121a0dcebfb2792422bad8b1b64 |
| Android · tablero (1080×1920) | /_blob/dade82046e5a6999f584853b52f5a2c2 |

Las capturas locales equivalentes, por si quieres mirarlas antes de dibujar: `D:\InfinityScript\artifacts\ui-renovacion\antes\` y `D:\InfinityScript\artifacts\admin-drive-fix-2026-12-13\android\tablero.png`.

## Marco «Hoy»

Las capturas, con `object-fit: contain`, y junto a cada una 2 a 4 etiquetas cortas numeradas que señalen el problema y su código (p. ej. «W-03 · sin dos hitos desaparece la comparación»).

## Al terminar

Relee cada archivo como lo pintaría el navegador: suma alturas de bloques y comprueba que nada se sale del marco ni se encima; traza cada `{{hueco}}` a `renderVals()`; valida que no hay etiquetas sin cerrar (`python -c` con html.parser sirve). Informe en español de máximo 25 líneas: archivos, qué hallazgos cubre cada pantalla y qué decisiones de diseño debería confirmar Ramón.

## Movimiento (segunda vuelta)

Se extiende el gesto que la app ya tiene, sin inventar otro: `UiMotion.cs` (Windows) y `StudioMotion.cs` (Android) hacen aparecer las vistas de opacidad 0,3 a 1 subiendo 6 px en **180 ms, cubic-out**, y lo apagan si el sistema pide menos movimiento. El panel web hoy no tiene animación. No hay dependencias: todo es CSS (`transition` y `@keyframes` en `<helmet><style>`, que aquí SÍ se permite para movimiento) y estado que ya existe en `renderVals()`.

| Token | Duración | Curva | Uso |
|---|---|---|---|
| rápido | 120 ms | `cubic-bezier(.2,0,0,1)` | hover, pulsación, chips, casillas, conmutadores |
| estándar | 180 ms | `cubic-bezier(.33,1,.68,1)` (cubic-out) | entrada de vista: opacidad .3→1 y 6 px→0 (el gesto actual) |
| énfasis | 240 ms | cubic-out | diálogos (escala .98→1 + opacidad), hojas inferiores (subir 24 px), avisos |
| salida | 140 ms | `cubic-bezier(.32,0,.67,0)` (cubic-in) | cerrar diálogo u hoja |
| confirmación | 600 ms, una vez | ease-out | destello suave de fondo #30283E→transparente en la fila que cambió de etapa |

Momentos, de más a menos importantes (no animar nada más; menos es mejor):
1. **Aprobar solicitud**: velo del diálogo aparece en 180 ms y el panel con énfasis; al confirmar, la insignia de etapa cambia con fundido cruzado, la fila destella una vez (confirmación) y el aviso de éxito entra desde 8 px abajo y se va solo a los 4 s.
2. **Hojas inferiores (Android y móvil)**: suben 24 px con énfasis; el velo se oscurece a la vez.
3. **Indicadores**: la marca de pestaña, segmentado y sección activa se DESLIZA a su nueva posición (transform, rápido); no salta.
4. **«Cambios sin aplicar»**: aparece con el gesto estándar.
5. **Casillas y chips**: la marca se dibuja (`stroke-dasharray`/`stroke-dashoffset`) en 120 ms; el fondo cambia con rápido.
6. **Carga**: esqueleto con brillo lento (1,4 s, infinito) y barras de progreso; son lo único que se mueve solo.
7. **Entrada de pantalla**: el gesto estándar al abrir cada pantalla, con cascada de 30 ms entre los 4–6 primeros bloques como máximo.
8. Hover y foco: solo color y borde con rápido. Nada rebota, gira ni escala más de 1,02.

Reglas que no se negocian:
- Solo `opacity` y `transform` (y color/fondo en transiciones rápidas). Nunca animar `height`, `width`, `top` ni `margin`.
- Cada elemento tiene su ASPECTO FINAL en su propio estilo; la animación solo describe el inicio en `from`. Nada empieza oculto para que una animación lo muestre.
- Obligatorio al final del `<style>`: `@media (prefers-reduced-motion: reduce){*,*::before,*::after{animation:none!important;transition:none!important}}`. Con eso todo queda en su estado final, igual que `UiMotion.Enabled=false`.
- El aviso que se va solo usa `setTimeout` guardado y limpiado en `componentWillUnmount`; con menos movimiento el aviso se queda hasta cerrarlo.
- Una clase por elemento animado (`.mv-entra`, `.mv-hoja`, `.mv-dialogo`, `.mv-destello`…), definidas en `<helmet>`; el estado se cambia con una clase o un `style` calculado en `renderVals()`, nunca con manipulación del DOM.

## Apariencia: tema claro/oscuro y color de énfasis (tercera vuelta)

Ramón pide poder cambiar entre oscuro y claro y elegir el color de énfasis. «Foco nocturno» sigue siendo el predeterminado. El énfasis se elige de una lista cerrada, no con un selector libre, para garantizar el contraste en los dos temas.

### Tokens por tema (variables CSS obligatorias)

| Variable | Oscuro | Claro | Contraste claro |
|---|---|---|---|
| `--bg` | #111317 | #F6F5F9 | |
| `--surface` | #1B1D23 | #FFFFFF | |
| `--raised` | #24252E | #EFEDF4 | |
| `--bar` (barras superiores) | #16171C | #FBFAFD | |
| `--ink` | #EEEAF2 | #1B1A22 | 15,9:1 |
| `--muted` | #B9B5C3 | #57536A | 6,8:1 |
| `--line` (separadores) | #3C3B45 | #DEDBE6 | decorativa |
| `--control` (borde de control) | #75727F | #86829A | 3,4–3,7:1 |
| `--hover` | #2C2D36 | #E8E6EF | |
| `--veil` (velo de diálogos) | rgba(0,0,0,.62) | rgba(27,26,34,.40) | |
| `--borrador` | #B9B5C3 | #57536A | 6,8:1 |
| `--preliminar` / `--info` | #8EC5FF | #1D5FB4 | 5,8:1 |
| `--revision` / `--pendiente` | #F2C07A | #8A5300 | 5,8:1 |
| `--final` / `--exito` | #7FD6A4 | #1B7348 | 5,4:1 |
| `--error` | #FF9C9C | #B42318 | 6,1:1 |

Los fondos tenues de las insignias y avisos (hoy hex oscuros como #16241C) pasan a `color-mix(in srgb, var(--final) 14%, var(--surface))` o equivalente, así sirven en los dos temas.

### Énfasis (cinco opciones; `--accent`, `--on-accent`, `--selected`)

| Énfasis | Oscuro (texto encima) | Claro (texto encima) | `--selected` oscuro / claro |
|---|---|---|---|
| **Lavanda** (predeterminado) | #C9ACFA (#211333) | #6C45C4 (#FFFFFF) | #30283E / #ECE4FB |
| Orquídea | #F2A7CF (#33122A) | #A8326F (#FFFFFF) | #3A2531 / #F8E3EE |
| Turquesa | #7DD3D3 (#0B2A2A) | #0F7272 (#FFFFFF) | #1E3334 / #DDF1F1 |
| Coral | #FFB199 (#3A1608) | #B2441F (#FFFFFF) | #3A2822 / #FBE6DE |
| Grafito | #D6D3DE (#1B1A22) | #3D3A48 (#FFFFFF) | #2E2D36 / #E6E4EC |

Todos dan ≥8,8:1 de texto sobre el énfasis en oscuro y ≥5,6:1 en claro, y ≥4,8:1 del énfasis frente a cualquier fondo. Ningún estado depende solo del color: las etapas llevan siempre icono y palabra, así que Turquesa junto a Final, o Coral junto a Error, siguen distinguiéndose.

### Cómo se construye cada pantalla

- La raíz de cada `.dc.html` lleva `class="{{ claseTema }}"` y TODOS los colores salen de `var(--…)`; no queda ningún hex en estilos de la pantalla salvo dentro de las clases de tema del `<helmet><style>`.
- En `<helmet><style>`: `.t-oscuro{--bg:…}` y `.t-claro{--bg:…}` con los valores de la tabla, y `.e-lavanda`, `.e-orquidea`, `.e-turquesa`, `.e-coral`, `.e-grafito` con `--accent`, `--on-accent`, `--selected` para cada tema (`.t-claro.e-coral{…}`). `transition: background-color 240ms, color 240ms, border-color 240ms` en la raíz para que el cambio de tema funda en vez de saltar (desactivado por el bloque de reducir movimiento).
- `data-props` declara dos ajustes del lienzo: `"tema":{"editor":"select","options":["oscuro","claro"],"default":"oscuro"}` y `"enfasis":{"editor":"select","options":["lavanda","orquidea","turquesa","coral","grafito"],"default":"lavanda"}`. `renderVals()`: `claseTema = 't-' + (this.state.tema ?? this.props.tema ?? 'oscuro') + ' e-' + (this.state.enfasis ?? this.props.enfasis ?? 'lavanda')`.
- Las capturas de «Hoy» no cambian. El logo PNG no se recolorea: en claro va sobre una placa `--surface` o tal cual si tiene contraste suficiente; nunca se le aplica un filtro.
- Barra de título de Windows: en claro se dibuja clara (la app ya controla DWM por ventana).
