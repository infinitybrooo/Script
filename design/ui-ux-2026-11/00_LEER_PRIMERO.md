# Infinity Script · propuesta de interfaces exteriores

Fases A y B · 5 de noviembre de 2026, hora de México.

**Estado actualizado: dirección Windows · Producción y Android · Biblioteca aprobada e implementada. Windows 1.3.5 instalada; APK privada de prueba 0.1.4 generada.**

Consulta [implementación y validación nativa C/D/E](05_IMPLEMENTACION_Y_VALIDACION.md). Los documentos A/B y sus capturas conservan el historial de la propuesta.

Se revisaron el código y las aplicaciones actuales. Se prepararon dos alternativas para Windows y una propuesta móvil navegable. El icono aprobado se utiliza exactamente como fue entregado dentro de la propuesta; los iconos de los ejecutables siguen intactos.

## Documentos

1. [Auditoría, límites, referencias y dependencias](01_AUDITORIA_Y_REFERENCIAS.md).
2. [Sistema de diseño, navegación y plan de implementación](02_PROPUESTA_Y_PLAN.md).
3. [Preparación técnica para OTA, sin implementación](03_OTA_PREPARACION.md).
4. [Evidencia, comprobaciones y registro de cambios](04_EVIDENCIA_Y_CAMBIOS.md).

## Decisión recomendada

- **Windows · Producción:** proyecto horizontal cuando hay una producción; biblioteca adaptable cuando hay varias. Trabajo reciente arriba; episodios en filas. Es la alternativa recomendada para el estudio.
- **Windows · Archivo:** producción y documentos en listas. Alternativa para quien necesita escanear muchos archivos con la mayor densidad posible.
- **Android · Biblioteca:** continuar, producciones y crear/abrir. Navegación propia de teléfono; listas compactas y una entrada permanente y reconocible a la cuenta fuera del editor.
- **Cuenta:** perfil personal en un acceso común y administración en una ventana dedicada de Windows, con el mismo lenguaje visual. No se añade administración remota inexistente a la APK.

La propuesta es interactiva para revisar distribución, navegación y estados de muestra. No consulta Google ni Cloudflare, no abre archivos reales y no autentica cuentas. Las acciones que requieren el programa muestran el destino previsto, sin fingir una operación completada.

## Punto de restauración

Código inicial: `01d7b9d1cb1702e6ee52583ca0f64f9255d30208`.

Se conserva un manifiesto de SHA-256 en [baseline/source-hashes.json](baseline/source-hashes.json), junto con capturas reales de ambos editores. El manifiesto permite detectar cambios incluso sin cambiar de commit. No se necesita ejecutar `git reset --hard` ni reemplazar archivos de trabajo para consultar esta referencia.

## Límite de aprobación

El encargo exigió aprobación previa. El usuario aprobó la opción propuesta y autorizó continuar. Las fases C/D/E se ejecutaron con los límites descritos en el informe final.

El editor de Windows y el de Android continúan fuera del alcance. No se cambian CGS, guiones de producción, fichas, autenticación, permisos, Drive, endpoints ni firmas. El instalador conserva su identidad y política; solo se actualizan recursos de marca y versión para la instalación autorizada. No se publican versiones automáticamente.
