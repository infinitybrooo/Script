# Propuesta de interfaz Android

5 de noviembre de 2026. **Diseño interactivo, no aplicación Android instalada.**

Plan de implementación y fuentes: [PLAN_ANDROID_INTERFAZ_Y_ARQUITECTURA.md](../PLAN_ANDROID_INTERFAZ_Y_ARQUITECTURA.md).

`infinity-script-android.html` conserva el fragmento de la propuesta mostrada en Codex, con dos disposiciones: Escena continua y Bloque enfocado. Necesita el entorno de visualización para carrusel, iconos y ajustes; no es un sitio ni la interfaz del producto compilado. Los datos y personajes son demostrativos y no canónicos. No se conecta a Google, Drive ni Cloudflare.

Las capturas se obtuvieron al ejecutar ese diseño en Chromium de escritorio. El selector RGB, navegación, tipo de bloque y transiciones responden localmente; los comentarios son una simulación de interacción. La representación de teclado solo muestra la disposición prevista y no prueba el IME de Android.

Registro: [checks.json](checks.json). Se revisaron los anchos de ventana 320/414/736 px; el área interior del contenedor fue 288/382/704 px. Cero errores JavaScript y cero desbordamientos horizontales detectados en el editor examinado. Falta verificar el conjunto de pantallas a fuente ampliada y en dispositivos reales.

## Editor de teléfono

![Escena continua](editor.png)

## Ficha de personaje

![Voz, personalidad y actuación primero](personajes.png)

## Biblioteca

![Biblioteca con carátula](biblioteca.png)

## Disposición amplia

![Guion y referencia, simulación de teclado](tablet.png)
