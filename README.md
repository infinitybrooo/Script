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
dotnet publish app/CheatGuys.Script.csproj -c Release -r win-x64 --self-contained true -o ../../outputs/cheatguys-script/Windows-1.2.0
```

## Inicio y datos

El inicio y los documentos recientes se muestran dentro de la ventana principal. Los diálogos de creación, importación, fichas y configuración se abren cuando el usuario los solicita. Los documentos del editor mantienen sus pestañas.

La biblioteca local se guarda en `%LOCALAPPDATA%/InfinityBrothersScriptEditor/Library`. Los documentos anteriores y preferencias mantienen sus rutas. No se publican guiones de trabajo, credenciales, tokens ni configuraciones privadas en este repositorio.

La etapa 1 está implementada. La etapa 2 está en curso: inicio con carátulas, identidad staging independiente, administración WPF, autorizaciones y permisos por proyecto. El panel 1.2.0 añade navegación lateral y un asistente para elegir, revisar y registrar las carpetas del estudio, reutilizando la raíz existente de CheatGuys. El ingreso de Ramón y la conexión/exploración de Drive del estudio se probaron realmente desde la instalación Windows; la sincronización completa sigue pendiente. Colaboración y Android corresponden a la etapa 3 y no están iniciados. Véanse `design/PROYECTOS_Y_PANEL_1.2.0.md`, `design/ETAPA_2_AVANCE_1.1.2.md` y `design/PLAN_MAESTRO_TRES_ETAPAS.md`.

## Control de versiones

Los cambios se realizan localmente, se verifican y se registran en commits. Este repositorio contiene el código, recursos y documentación; no el SDK, las compilaciones ni los datos locales de usuario.
