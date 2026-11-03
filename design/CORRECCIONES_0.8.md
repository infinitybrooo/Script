# Correcciones de escritura, color y elenco · 0.8

Correcciones solicitadas a partir de las capturas del usuario.

- **Campos de texto:** se retiró el espacio interior duplicado en la plantilla. El borde y el área de texto comparten el tamaño disponible; el espacio interior se aplica una vez. Corregidos búsqueda, nombres, texto multilínea, código HEX y valores RGB. Se revisan tanto el área visible como capturas con texto real.
- **Selector RGB:** canales rojo, verde y azul con deslizadores y entradas numéricas 0–255. Código HEX editable sincronizado, muestra de color y vista del énfasis del diálogo. Un dato inválido no sustituye el último color válido y debe corregirse antes de guardar. Cancelar conserva el color anterior. No se añadieron dependencias externas.
- **Referencia visual:** el espacio sin imagen tiene un estado explícito y compacto, junto al selector; ya no reserva un área grande en blanco.
- **Elenco:** grupos nativos de WPF, en este orden: Protagonistas, Principales, Secundarios, Antagonistas, Recurrentes, Terciarios y Sin clasificar. Dentro de cada grupo, orden alfabético en español. Los favoritos mantienen su estrella y su filtro, sin desplazar personajes fuera de su categoría.
- **Tipo editable:** disponible en Editar datos. Las variantes documentadas, como Secundaria futura o Antagonista recurrente, se conservan en su rótulo original y se agrupan en su categoría. La ausencia de un tipo documentado se muestra como Sin clasificar. Un cambio de trabajo no modifica la Biblia y pertenece inicialmente al guion activo.

La implementación de la plantilla se contrastó con la [plantilla oficial de TextBox de WPF](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Styles/TextBox.xaml), que separa el borde del área de contenido.

La evidencia se encuentra en `outputs/cheatguys-script/verification-0.8/`: búsqueda escrita, texto multilínea, selector RGB, grupos y guardado/reapertura. La suite específica comprueba también los valores inválidos, descarte del color y cambio de grupo desde la ficha. Las comprobaciones de fichas, guion y exportación se ejecutan como regresión. El capítulo conserva sus 62 escenas y 716 parlamentos, y el Word de origen mantiene su SHA-256.

La instalación final usa versión 0.8.0 y conserva el esquema de proyecto 5, las imágenes, los apartados de trabajo y los favoritos existentes. No se cambió la conexión con Drive ni se escribió en las fuentes sincronizadas de `sources/`.
