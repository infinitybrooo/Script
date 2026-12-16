param(
 [Parameter(Mandatory)][ValidateSet('Windows','Android')][string]$Platform,
 [Parameter(Mandatory)][string]$Artifact,
 [Parameter(Mandatory)][ValidatePattern('^\d{1,3}\.\d{1,3}\.\d{1,3}$')][string]$Version,
 [Parameter(Mandatory)][ValidateLength(1,4000)][string]$Notes,
 [Parameter(Mandatory)][string]$EvidenceDirectory,
 [ValidatePattern('^[0-9a-fA-F]{64}$')][string]$ExpectedSha256,
 [string]$WranglerPath,
 [switch]$Publish
)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$dotnet=Join-Path $repo '.tools/dotnet/dotnet.exe'
$artifactFile=Get-Item -LiteralPath $Artifact
$kind=$Platform.ToLowerInvariant()
$destination=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($EvidenceDirectory)
if(Test-Path -LiteralPath $destination){throw 'Especifica una carpeta nueva para conservar los recibos anteriores.'}
if(!$WranglerPath){$WranglerPath=Join-Path $repo 'backend/node_modules/.bin/wrangler.cmd'}
if($Publish){$WranglerPath=(Resolve-Path -LiteralPath $WranglerPath).Path}
$hash=(Get-FileHash -LiteralPath $artifactFile.FullName).Hash.ToLowerInvariant()
if($ExpectedSha256 -and $hash -ne $ExpectedSha256){throw 'El paquete no coincide con su SHA-256 esperado.'}
New-Item -ItemType Directory -Path $destination | Out-Null

function Invoke-Operator([string[]]$Arguments) {
 $project=Join-Path $repo "tools/${Platform}ReleaseOperator/${Platform}ReleaseOperator.csproj"
 & $dotnet run --project $project -- @Arguments
 if($LASTEXITCODE){throw "El operador $Platform falló al ejecutar $($Arguments[0])."}
}

function Read-Android([string]$Path) {
 $sdk=Join-Path $env:LOCALAPPDATA 'Android/Sdk/build-tools/36.0.0'
 $java=Join-Path $env:LOCALAPPDATA 'Android/jdk/bin/java.exe'
 $badging=& (Join-Path $sdk 'aapt.exe') dump badging $Path
 if($LASTEXITCODE){throw 'No se pudieron leer los metadatos del APK.'}
 $package=($badging | Where-Object {$_ -like 'package:*'} | Select-Object -First 1)
 if($package -notmatch "name='studio\.infinitybrothers\.script' versionCode='(\d+)' versionName='(\d+\.\d+\.\d+)'"){throw 'La identidad del APK no es la del editor estable.'}
 $code=[long]$Matches[1]
 $label=$Matches[2]
 $abis=(($badging | Where-Object {$_ -like 'native-code:*'}) -join ' ')
 if($abis -notmatch "'arm64-v8a'" -or $abis -notmatch "'x86_64'" -or $abis -match "'armeabi[^']*'|'x86'" -or !($badging -match "^sdkVersion:'29'$")){
  throw 'El APK debe conservar arm64-v8a, x86_64 y Android 10 como mínimo.'
 }
 $certificate=& $java -jar (Join-Path $sdk 'lib/apksigner.jar') verify --print-certs $Path
 $expected='5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218'
 if($LASTEXITCODE -or !($certificate -match "^Signer #1 certificate SHA-256 digest: $expected$")){throw 'El APK no conserva el certificado oficial.'}
 return @{version=$label;code=$code;certificate=$expected}
}

$baselineFile=Join-Path $destination 'baseline.json'
Invoke-Operator @('verify',(Join-Path $destination 'baseline'),$baselineFile)
$baseline=Get-Content -LiteralPath $baselineFile -Raw | ConvertFrom-Json
if($baseline.result -ne 'PASS'){throw 'No se comprobó la versión estable actual.'}

$manifest=[ordered]@{
 channel='stable';version=$Version;size=$artifactFile.Length;sha256=$hash;notes=$Notes
}
if($Platform -eq 'Windows'){
 if($artifactFile.Extension -ne '.exe' -or $artifactFile.VersionInfo.ProductVersion -notmatch ('^'+[regex]::Escape($Version)+'(?:$|[.+ -])')){throw 'El instalador no tiene la versión indicada.'}
 if([version]$Version -le [version]$baseline.version){throw 'La versión de Windows debe superar la estable.'}
 $parts=$Version.Split('.')
 $manifest.versionCode=[int]$parts[0]*1000000+[int]$parts[1]*1000+[int]$parts[2]
 $manifest.schema=1
 $manifest.package='studio.infinitybrothers.script.windows'
 $manifest.architecture='x64'
 $manifest.minUpdaterVersion=1
 $manifest.issuedAt=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
} else {
 $apk=Read-Android $artifactFile.FullName
 $prior=Read-Android $baseline.file
 if($apk.version -ne $Version -or $apk.code -le $prior.code -or [version]$apk.version -le [version]$prior.version){throw 'Versión o código Android incompatible con el canal estable.'}
 $manifest.package='studio.infinitybrothers.script'
 $manifest.minSdk=29
 $manifest.certificateSha256=$apk.certificate
 $manifest.versionCode=$apk.code
 $manifest.provider='r2'
}
$manifest.artifactId="$kind/sha256/$hash$($artifactFile.Extension.ToLowerInvariant())"
$inputManifest=Join-Path $destination 'manifest.json'
$manifest | ConvertTo-Json | Set-Content -LiteralPath $inputManifest -Encoding utf8NoBOM
if($Platform -eq 'Windows'){
 $signed=Join-Path $destination 'signed.json'
 Invoke-Operator @('sign',$inputManifest,$signed)
 $inputManifest=$signed
}
if(!$Publish){$manifest | ConvertTo-Json;return}

if((Get-FileHash -LiteralPath $artifactFile.FullName).Hash -ne $hash){throw 'El paquete cambió después de prepararlo.'}
Push-Location (Join-Path $repo 'backend')
try{
 & $WranglerPath r2 object put "infinity-script-updates-private/$($manifest.artifactId)" --file $artifactFile.FullName --remote
 if($LASTEXITCODE){throw 'No se confirmó la subida a R2.'}
}finally{Pop-Location}
$receipt=Join-Path $destination 'published.json'
Invoke-Operator @('publish',$inputManifest,$receipt)
$verifiedFile=Join-Path $destination 'verified.json'
Invoke-Operator @('verify',(Join-Path $destination 'download'),$verifiedFile)
$published=Get-Content -LiteralPath $receipt -Raw | ConvertFrom-Json
$verified=Get-Content -LiteralPath $verifiedFile -Raw | ConvertFrom-Json
if(!$published.published -or $verified.result -ne 'PASS' -or $verified.releaseId -ne $published.id -or
 $verified.size -ne $manifest.size -or $verified.sha256 -ne $hash -or (Get-FileHash -LiteralPath $verified.file).Hash -ne $hash){
 throw 'La descarga del actualizador no coincide con el paquete publicado.'
}
if($Platform -eq 'Android'){
 $downloaded=Read-Android $verified.file
 if($downloaded.version -ne $Version -or $downloaded.code -ne $manifest.versionCode){throw 'Versión Android descargada incorrecta.'}
} elseif($verified.version -ne $Version){throw 'Versión Windows descargada incorrecta.'}
$verified | ConvertTo-Json
