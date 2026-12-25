# Mantenimiento de Infinity Script

## Arquitectura auditada

| Superficie | Implementación que usa el estudio | Operación interactiva actual |
|---|---|---|
| Windows | `app/CheatGuys.Script.csproj`, WPF sobre .NET 10, WebView2, modelo compartido en `app/Core` | Iniciar con Google mediante `/v1/mobile/*` (el canje ocurre en el servidor) y recibir el retorno por loopback, sin archivo de configuración. DPAPI protege los datos de inicio de sesión en el perfil Windows. El paso de instalación y actualización ejecuta un instalador Inno Setup. |
| Android | `app/Mobile`, .NET MAUI sobre .NET 10, mínimo Android 10/API 29, APK arm64 y x64, cliente compartido `app/Client` | Google se abre en el navegador. La app sondea el final de PKCE y el backend vincula el resultado a la prueba de posesión. SecureStorage protege su sesión. El instalador del sistema puede requerir confirmación. |
| API | TypeScript sobre Cloudflare Workers. D1 guarda cuentas, sesiones, permisos, proyectos, estados de sincronización y metadatos. Durable Objects SQLite coordinan edición, laboratorio de colaboración y el gateway MCP. | Workers funciona sin sesión personal una vez configurado. El despliegue oficial exige autorización y credenciales del operador. |
| MCP | JSON-RPC sobre `/mcp`, gateway en Durable Object, OAuth con autorización Google, PKCE, audiencia, scopes, renovación y revocación propias | El usuario autoriza inicialmente en navegador. La renovación posterior se hace contra el servidor sin abrir Chrome. |
| Drive | OAuth web offline con `drive.file`, refresh cifrado en D1 con AES-GCM, pareja editable CGS y Word; la lectura legacy es optativa en el estudio | Un administrador inicia el consentimiento y la cuenta de Drive lo concede. El Worker renueva el acceso. Google puede revocarlo y requerir un nuevo consentimiento. |
| Entrega | Los operadores Windows y Android gestionan los canales de actualización. R2 privado guarda los binarios. Windows usa manifiesto firmado. Android depende del certificado del APK. GitHub Actions prepara MCP y permite un despliegue oficial explícito | El script Android de producción necesita el keystore y una contraseña protegida en el perfil del propietario. El empaquetado Windows local usa `.tools`. Los operadores de release y publicación requieren sus credenciales. |

El nombre histórico `infinity-script-api-staging` y el D1 `infinity-script-staging` son los que usan los clientes del estudio. El límite de producción se define por ese uso y por sus bindings. QA usa el nombre `infinity-script-maintenance-qa`, sus propios D1, R2 y Durable Objects, y un origen web separado. El inicializador exige una marca del origen en D1 antes de atender solicitudes. El Worker del estudio compila desde `src/worker.ts` y el de QA desde `qa/worker.ts`.

## Ejecución y evidencia

- **Infinity Script Maintenance** ejecuta suites independientes en GitHub-hosted. Ubuntu usa workerd con D1, WebSockets y Drive simulado. Windows ejecuta el instalador silencioso en una VM, el editor WPF y la política del actualizador. Android construye el APK y ejecuta UI Automator por ADB en API 29 y 36. El informe distingue el resultado por componente. Actions guarda los registros WPF, capturas disponibles, XML y logcat del emulador durante siete días.
- **Infinity Script Live QA** usa GitHub OIDC y una cuenta Google dedicada. Intenta la renovación de Drive hasta tres veces ante errores transitorios. Si hace falta volver a autorizar, el informe marca la dependencia y conserva la comprobación de identidad, MCP y los clientes que pueden iniciar sesión. La ruta completa crea un proyecto ficticio desde WPF, lo abre y guarda desde MAUI, modifica otro bloque por MCP, comprueba el reintento idempotente y el rechazo de una base obsoleta, y reabre editable y Word desde WPF. Los jobs pasan únicamente IDs y evidencia sintética.
- **Infinity Script Repair** se habilita explícitamente. Toma fallos de la CI confiable de `main`, limita el registro que llega al agente y usa Codex aislado en Linux para diagnosticar y proponer. Un job sin clave de OpenAI valida el parche y repite interoperabilidad. Un tercer job publica la rama candidata, ejecuta la matriz alojada y crea el PR borrador cuando pasa. Un fallo ajeno al código queda como incidente descargable. Cada incidente dispara como máximo un flujo por ejecución original.

La comprobación WPF usa automatización y render de WPF dentro del proceso. El escritorio de CI debe estar desbloqueado para tomar capturas de la pantalla completa. La prueba de las ventanas de consentimiento reales, los diálogos del sistema y la instalación desde una versión oficial firmada requieren una VM de escritorio de pruebas o un emulador con las firmas correspondientes. La matriz prueba la recuperación con fixtures y el APK anterior de QA cuando el runner API 29 puede instalarlo. El agente no necesita la firma del estudio para certificar estas rutas.

## Configuración inicial del entorno persistente

1. En Cloudflare crea un Worker de nombre `infinity-script-maintenance-qa`, una D1 vacía del mismo nombre y un bucket R2 privado independiente. Usa preferiblemente una cuenta Cloudflare de QA. Si se emplea la cuenta existente, el operador de instalación debe verificar el ID de D1 y el bucket, y retirar su token de configuración después de terminar. Mantén los permisos y secretos de publicación fuera de los workflows de mantenimiento.
2. En GitHub crea el entorno `infinity-qa` y limita sus despliegues a `main`. Protege `main` y la edición de workflows. Configura la variable de repositorio `INFINITY_QA_ORIGIN` con el origen real del Worker. Define en el shell de configuración `INFINITY_QA_D1_ID`, `INFINITY_QA_REPOSITORY_ID`, `INFINITY_QA_OWNER_ID` y `INFINITY_QA_SUBJECT`. Consulta los IDs inmutables de GitHub y el formato de subject activo en ese repositorio. El subject habitual es `repo:infinitybrooo/Script:environment:infinity-qa`. El verificador también exige el workflow exacto, `main`, runner alojado y ejecución programada o manual.
3. Desde `backend/` ejecuta los siguientes pasos con la autorización temporal de instalación de Cloudflare. Para habilitar el límite, crea una copia local de `qa/enable.example.sql` con el origen exacto y aplícala solo a la base nueva.

```sh
npm ci
node qa/configure.mjs
npm exec --no -- wrangler d1 migrations apply infinity-script-maintenance-qa --remote --config qa/wrangler.qa.generated.json
npm exec --no -- wrangler d1 execute infinity-script-maintenance-qa --remote --config qa/wrangler.qa.generated.json --file qa/guard.sql
npm exec --no -- wrangler deploy --config qa/wrangler.qa.generated.json
```

4. Activa el registro de límite en D1 y ejecuta **Infinity Script Live QA** en `main`. La identidad local `qa:maintenance` se materializa en el primer canje válido. `DEV_ADMIN` se traduce al rol `administrator` para reutilizar todas las políticas del proyecto. `DEV_READER` prueba falta de privilegios. `DEV_MCP` emite acceso al recurso MCP de QA con `scripts:read scripts:write scripts:comment`. Cada sesión dura 15 minutos, su perfil se aplica por permisos del usuario y su hash solo existe en QA. El canje verifica firma, emisor, audiencia, vigencia, identidad del repositorio, workflow, evento y runner. Consume el identificador del JWT una sola vez. El runner solicita una nueva credencial al empezar otro job. Los ficheros temporales se eliminan en el runner o el emulador y quedan fuera de los artefactos.

### Google Drive de QA

El flujo existente utiliza OAuth web offline. Una cuenta de servicio de Google no tiene cuota propia para crear archivos en Mi unidad y requeriría una unidad compartida compatible y adaptar el manejo del Drive API. La federación evita claves largas de la cuenta de servicio pero no le otorga por sí sola espacio ni acceso a archivos de usuario. Para QA se eligió una cuenta Google dedicada con un cliente OAuth separado, consentimiento inicial de `drive.file` y renovación cifrada en D1. Esa cuenta no debe pertenecer a grupos ni carpetas del estudio. [Unidades compartidas](https://developers.google.com/workspace/drive/api/guides/about-shareddrives) · [Permisos de Drive](https://developers.google.com/workspace/drive/api/guides/api-specific-auth)

1. Crea la cuenta de pruebas y un proyecto de Google Cloud exclusivo con Drive API. Crea un cliente web cuyo redirect autorizado sea `<INFINITY_QA_ORIGIN>/v1/drive/oauth/callback`. Configura `INFINITY_QA_WEB_GOOGLE_CLIENT_ID` y `INFINITY_QA_DRIVE_EMAIL` al generar el Worker. `INFINITY_QA_DESKTOP_GOOGLE_CLIENT_ID` solo hace falta si se configura el flujo OAuth normal de escritorio en QA; la matriz federada usa el canje del runner.
2. Incorpora `DRIVE_CLIENT_SECRET` y `DRIVE_TOKEN_KEY` en el gestor de secretos de ese Worker mediante `wrangler secret put … --config qa/wrangler.qa.generated.json`. La clave de cifrado son 32 bytes aleatorios codificados en Base64. No reutilices claves ni paquetes de configuración de producción.
3. Desde GitHub ejecuta **Infinity Script Live QA** con `authorize-drive`; abre el enlace temporal del resumen con la cuenta Google dedicada y concede acceso. Repite la ejecución con esa opción desactivada y revisa el reporte de renovación. `INFINITY_QA_DRIVE_PARENT` debe ser la raíz de una cuenta vacía (`root`) o una carpeta creada y accesible por ese mismo cliente OAuth. Guarda ahí exclusivamente los proyectos de ensayo. Una aplicación OAuth externa en estado Testing puede emitir refresh tokens de siete días. Usa la configuración de Google adecuada para una autorización offline duradera y controla el alcance de la cuenta de prueba. [Caducidad de credenciales de Google](https://developers.google.com/identity/protocols/oauth2#expiration)

### Activar reparación

Crea el entorno GitHub `infinity-repair` con ramas restringidas a `main` y un secreto `OPENAI_API_KEY` de un proyecto dedicado con su propio presupuesto. Habilita la creación de PR mediante GitHub Actions y protege las ramas y etiquetas oficiales sin excepciones para el token de Actions. Separa los secretos de despliegue del entorno de reparación. Activa `INFINITY_REPAIR_ENABLED=true` después de verificar esos permisos. Para certificarlo, usa un fallo de regresión controlado en un repositorio QA con los mismos workflows. Comprueba que el agente abrió un PR borrador tras pasar toda la matriz y que conserva el diagnóstico cuando el fallo es de infraestructura. [Patrón de reparación con Codex](https://developers.openai.com/cookbook/examples/codex/autofix-github-actions)

## Revocación e incidentes

- **Identidad QA:** retira el acceso del workflow de GitHub o desactiva su entorno. Aplica `qa/revoke.sql` con el binding D1 QA. Ese procedimiento bloquea el Worker QA, revoca grants del conector y elimina sus sesiones y las del lector. Tras investigar, vuelve a habilitar la marca de QA y comprueba un nuevo canje. En caso de compromiso retira también el permiso GitHub o el Worker correspondiente.
- **Drive:** desde la cuenta dedicada, revoca el acceso del cliente QA en las conexiones de Google. Ejecuta el control de dependencias y comprueba que aparece `authorization`; el simulador cubre esta clasificación y la renovación. Para recuperar el servicio repite el consentimiento con la misma cuenta QA. Si se rota la clave de cifrado se necesita un nuevo consentimiento. Conserva únicamente el informe de estado en Actions.
- **Runners:** diagnostica con el job independiente y sus artefactos. La matriz mantiene `fail-fast` desactivado y el resumen se genera aunque un componente falle. Reintenta tras corregir dependencias o seleccionar un runner compatible.
- **Reparación:** desactiva `INFINITY_REPAIR_ENABLED` y revoca la clave del proyecto dedicado. El agente no despliega, cambia roles del estudio ni firma binarios. Un responsable revisa y aprueba el PR por el flujo habitual.

## Coste estimado

Usando tiempos presupuestados de 15 minutos Windows, 8 Linux para servidor y 18 Linux para cada API Android, una matriz consume 59 minutos de runner y cuesta unos **USD 0.41** si todos los minutos se facturan a USD 0.010/min Windows y USD 0.006/min Linux. Cuatro matrices al mes rondan **USD 1.66**, antes de aplicar minutos incluidos, nuevas ejecuciones por PR o almacenamiento. El flujo real suma aproximadamente **USD 0.38 por ejecución** con dos jobs Windows de 10 minutos, uno Android de 20 y 10 minutos Linux de coordinación. Ajustar con los tiempos observados. [Tarifas GitHub Actions](https://docs.github.com/en/billing/reference/actions-runner-pricing)

Cloudflare QA puede quedar en los límites gratuitos al usar pocos guiones y un bucket pequeño. Workers Paid parte de USD 5/mes por cuenta. El consumo de Codex se factura por modelo y volumen y queda limitado por la configuración de ese proyecto. Una VM gráfica adicional, si es necesaria, se cotiza aparte. [Precios Workers](https://developers.cloudflare.com/workers/platform/pricing/) · [Precios D1](https://developers.cloudflare.com/d1/platform/pricing/) · [Precios OpenAI](https://openai.com/api/pricing/)

## Criterio de aceptación

Con el equipo personal desconectado debe existir una ejecución alojada satisfactoria de la matriz base, otra del flujo real Windows → Android → MCP → Drive → Windows, una comprobación de renovación y revocación, y un PR borrador de reparación de un fallo controlado. Los resultados de workerd simulado y los de Drive real se reportan de forma independiente.
