# Prototipo visual de la renovación

Lienzo privado en Claude: https://claude.ai/artifact/7knKWC7rsFJfF34KwTHWre (cuatro páginas: Base común, Windows, Android, Administración).

- `project/` es el contenido del lienzo tal cual: `canvas.json` y una pantalla `.dc.html` por marco. Cada página empieza con un marco «Hoy» hecho con capturas de los verificadores.
- `REGLAS.md` fija paleta, colores nuevos con su contraste, vocabulario y la decisión X-01 que siguieron las cuatro superficies.
- `pintar-local.mjs` pinta una pantalla en Edge con las fuentes y capturas locales, ejecuta su estado inicial y lista desbordes: `node pintar-local.mjs project/win/Etapas.dc.html 1100 860 salida.png` (usa `playwright-core` de `D:\InfinityScript-ui-admin\backend`).

Pendiente de aprobación de Ramón, junto con el vocabulario, antes de la fase 3.
