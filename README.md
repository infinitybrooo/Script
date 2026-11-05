# Script

Infinity Brothers Script Editor: editor nativo Windows en C#/.NET 10 y WPF, con núcleo independiente, biblioteca multiproyecto y formato `.cgs.json`.

## Desarrollo local

Requisitos: Windows, .NET SDK 10 y acceso a NuGet. LibreOffice y WebView2 Runtime se necesitan para las funciones de conversión/consulta correspondientes. Inno Setup es necesario para generar el instalador.

```powershell
dotnet build app/CheatGuys.Script.csproj -c Release
dotnet run --project app/Tests/CheatGuys.Script.Tests.csproj -c Release
dotnet run --project app/CheatGuys.Script.csproj
```

Para generar la publicación usada por `installer.iss`, desde la raíz del repositorio:

```powershell
dotnet publish app/CheatGuys.Script.csproj -c Release -r win-x64 --self-contained true -o ../../outputs/cheatguys-script/Windows-1.3.1
```

## Inicio y datos

El inicio y los documentos recientes se muestran dentro de la ventana principal. Los diálogos de creación, importación, fichas y configuración se abren cuando el usuario los solicita. Los documentos del editor mantienen sus pestañas.

La biblioteca local se guarda en `%LOCALAPPDATA%/InfinityBrothersScriptEditor/Library`. Los documentos anteriores y preferencias mantienen sus rutas. No se publican guiones de trabajo, credenciales, tokens ni configuraciones privadas en este repositorio.

La etapa 1 está implementada. La etapa 2 tiene una entrega técnica 1.2.3, con ambas cuentas fundadoras verificadas y lista para aceptación: inicio con carátulas, identidad staging independiente, administración WPF, autorizaciones y permisos por proyecto. El panel 1.2.0 añade navegación lateral y un asistente para elegir, revisar y registrar las carpetas del estudio, reutilizando la raíz existente de CheatGuys. El ingreso de Ramón y la conexión/exploración de Drive del estudio se probaron realmente desde la instalación Windows; la versión 1.2.3 incorpora publicación y recuperación por Drive API, con caché local y detección de conflictos. Colaboración y Android corresponden a la etapa 3 y no están iniciados. Véanse `design/PROYECTOS_Y_PANEL_1.2.0.md`, `design/ETAPA_2_AVANCE_1.1.2.md` y `design/PLAN_MAESTRO_TRES_ETAPAS.md`.

## Control de versiones

Los cambios se realizan localmente, se verifican y se registran en commits. Este repositorio contiene el código, recursos y documentación; no el SDK, las compilaciones ni los datos locales de usuario.

## Drive API en 1.2.3

La producción CheatGuys usa el Drive oficial del estudio mediante el backend independiente. Al cerrar un guion se publica una pareja editable/Word con su identificador; al iniciar se consulta y recupera la versión confirmada. No requiere Google Drive para escritorio. Véase design/DRIVE_API_1.2.3.md para estructura, comprobaciones y limitaciones.

Informe de entrega: [Cierre técnico de etapa 2](design/CIERRE_TECNICO_ETAPA_2.md).

## Colaboración nativa 1.3.1

Perfil arriba a la derecha → Guion e historial conecta el guion abierto, muestra participantes, cambios con autor y permite comentar/agregar notas. El laboratorio se retiró de la navegación. Véase [alcance, pruebas y límites](design/EDITOR_NATIVO_COMPARTIDO_1.3.1.md). La prueba simultánea con las dos cuentas permanece pendiente; Android no se inició.

