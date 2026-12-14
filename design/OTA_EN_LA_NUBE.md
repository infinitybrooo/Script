# Cómo compilar candidatos OTA en la nube

GitHub Actions compila el commit elegido en equipos alojados por GitHub. La firma y la promoción a estable se hacen desde la estación autorizada de Infinity Script, con las claves que ya usa el actualizador.

## Compilar Windows y Android

1. Guarda los cambios que quieras entregar en el repositorio privado y actualiza `Version` en `app/CheatGuys.Script.csproj`, más `ApplicationDisplayVersion` y `ApplicationVersion` en `app/Mobile/InfinityScript.Mobile.csproj`. Las versiones deben superar el canal estable.
2. Desde el commit revisado, crea y sube una etiqueta nueva con prefijo `ota-build-`. El ejemplo usa un sufijo de revisión para distinguir reintentos.

   ```powershell
   git tag ota-build-1.9.7-0.7.5-r1
   git push origin refs/tags/ota-build-1.9.7-0.7.5-r1
   ```

3. En [Actions](https://github.com/infinitybrooo/Script/actions), abre **Compilar candidatos OTA** y espera los dos resultados. Descarga los artefactos de esa misma ejecución. Cada uno incluye el SHA-256 del paquete y el commit en `SOURCE-COMMIT.txt`.

Cuando el workflow esté integrado en `main`, también se podrá iniciar con **Run workflow** y elegir la rama. Las etiquetas de compilación no crean una GitHub Release. El workflow conserva los candidatos tres días. [Ejecución manual en GitHub Actions](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow) · [Consumo y cuotas](https://docs.github.com/en/actions/concepts/billing-and-usage).

## Promover un candidato a estable

Usa la estación Windows que ya tiene la sesión administradora, los operadores del repositorio, las dos identidades de firma originales y Wrangler autenticado para el R2 privado. En el checkout del commit correspondiente, instala las dependencias de backend con `npm ci` si aún faltan. Verifica que ambos `SOURCE-COMMIT.txt` correspondan a la revisión aprobada.

Desde la raíz del repositorio, con cada artefacto descargado en una carpeta propia:

```powershell
$windows = 'C:/OTA/windows'
$android = 'C:/OTA/android'
$windowsHash = ((Get-Content "$windows/SHA256SUMS.txt" -Raw).Trim() -split '\s+')[0]
$androidHash = ((Get-Content "$android/SHA256SUMS.txt" -Raw).Trim() -split '\s+')[0]

./tools/Build-AndroidPrivate.ps1 -InputApk "$android/Infinity-Script-Android-para-firma.apk" `
  -ExpectedSha256 $androidHash -OutputDirectory C:/OTA/firmado

./tools/Publish-StudioOta.ps1 -Platform Windows -Version 1.9.7 `
  -Artifact "$windows/Infinity-Brothers-Script-Editor-1.9.7-Setup.exe" `
  -ExpectedSha256 $windowsHash -Notes 'Descripción de la entrega' `
  -EvidenceDirectory C:/OTA/recibos-windows -Publish

./tools/Publish-StudioOta.ps1 -Platform Android -Version 0.7.5 `
  -Artifact C:/OTA/firmado/studio.infinitybrothers.script-Signed.apk `
  -Notes 'Descripción de la entrega' -EvidenceDirectory C:/OTA/recibos-android -Publish
```

Cambia las versiones del ejemplo por las del candidato. Usa una carpeta de recibos nueva para cada operación. Omitir `-Publish` permite preparar y comprobar los manifiestos. Con `-Publish`, el operador comprueba la versión anterior, sube a R2 por SHA-256, registra la versión y descarga el paquete por la misma ruta que usa el actualizador.

El repositorio y los runners alojados operan con permisos de lectura para compilar. La firma final de Android y del manifiesto de Windows, así como la sesión que publica, permanecen en la estación autorizada. El paso de promoción requiere que esté disponible esa estación.
