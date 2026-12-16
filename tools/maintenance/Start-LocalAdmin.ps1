param([string]$Dotnet = 'dotnet')

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$profileRoot = Join-Path $env:LOCALAPPDATA 'InfinityScriptLocalMaintenance'
$output = Join-Path $profileRoot 'Editor'
$dotnetCommand = Get-Command $Dotnet -ErrorAction SilentlyContinue
if (-not $dotnetCommand) {
    $Dotnet = 'D:\InfinityScript\.tools\dotnet\dotnet.exe'
    if (-not (Test-Path -LiteralPath $Dotnet)) { throw 'Instala .NET 10 o indica su ruta con -Dotnet.' }
}

Push-Location $repo
try {
    & $Dotnet publish app/CheatGuys.Script.csproj -c Debug -p:InfinityMaintenanceQa=true -o $output
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar el editor de programación.' }
    node backend/qa/local-admin.mjs (Join-Path $output 'CheatGuys.Script.exe')
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo iniciar la sesión administrativa local.' }
}
finally { Pop-Location }
