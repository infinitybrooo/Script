param(
  [Parameter(Mandatory)][string]$Editor,
  [Parameter(Mandatory)][string]$Evidence,
  [switch]$Remote
)
$ErrorActionPreference = 'Stop'
$Editor = (Resolve-Path -LiteralPath $Editor).Path
New-Item -ItemType Directory -Force -Path $Evidence | Out-Null

function Save-Desktop([string]$Path) {
  try {
    Add-Type -AssemblyName System.Windows.Forms,System.Drawing
    $bounds = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bitmap = [Drawing.Bitmap]::new($bounds.Width, $bounds.Height)
    try {
      $graphics = [Drawing.Graphics]::FromImage($bitmap)
      try { $graphics.CopyFromScreen($bounds.Location, [Drawing.Point]::Empty, $bounds.Size) }
      finally { $graphics.Dispose() }
      $bitmap.Save($Path, [Drawing.Imaging.ImageFormat]::Png)
    } finally { $bitmap.Dispose() }
  } catch { $_.Exception.GetType().Name | Set-Content "$Path.unavailable.txt" }
}
function Invoke-EditorCheck([string]$Argument, [string]$LogName) {
  $label = $Argument.TrimStart('-')
  $folder = Join-Path $Evidence $label
  New-Item -ItemType Directory -Force -Path $folder | Out-Null
  $proc = Start-Process -FilePath $Editor -ArgumentList @($Argument, ('"' + $folder + '"')) -PassThru -WindowStyle Hidden
  try {
    if (!$proc.WaitForExit(120000)) { throw "$label agotó el tiempo de espera" }
    if ($proc.ExitCode) { throw "$label terminó con código $($proc.ExitCode)" }
    $log = Join-Path $folder $LogName
    if (!(Test-Path -LiteralPath $log)) { throw "$label no escribió el resultado" }
    $lines = Get-Content -LiteralPath $log
    $lines | ForEach-Object { Write-Output $_ }
    if (($lines -match '^FAILED') -or !($lines -match '^PASS')) { throw "$label falló" }
  } catch {
    Save-Desktop (Join-Path $folder 'desktop.png')
    $_.Exception.Message | Set-Content (Join-Path $folder 'runner-error.txt')
    throw
  } finally {
    if (!$proc.HasExited) { Stop-Process -Id $proc.Id -Force }
    $proc.Dispose()
  }
}
if ($Remote) {
  Invoke-EditorCheck '--verify-maintenance-qa' 'maintenance-qa.txt'
  exit
}

$checks = [ordered]@{
  '--ui-self-test' = 'ui-checks.txt'
  '--verify-identity' = 'identity-checks.txt'
  '--verify-api-sync' = 'sync-checks.txt'
  '--verify-session-recovery' = 'checks.txt'
}
$failures = @()
foreach ($check in $checks.GetEnumerator()) {
  try { Invoke-EditorCheck $check.Key $check.Value }
  catch { $failures += $check.Key }
}
if ($failures.Count) { throw "Verificadores Windows con fallo $($failures -join ', ')" }
