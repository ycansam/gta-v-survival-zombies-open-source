# Compila e instala el mod y la herramienta de rodaje. -Quitar retira la herramienta.
# Antes de instalar copia las partidas a backups\pre-rodaje-<fecha>.zip.
param(
    [switch]$Quitar,
    [string]$Juego = 'C:\Program Files (x86)\Steam\steamapps\common\Grand Theft Auto V'
)
$ErrorActionPreference = 'Stop'
$raiz = (Resolve-Path "$PSScriptRoot\..\..").Path
$scripts = Join-Path $Juego 'scripts'
$datos = Join-Path $scripts 'UltimoRefugio'

if (Get-Process GTA5 -ErrorAction SilentlyContinue) { throw 'Cierra el juego antes (o usa Insert tras copiar a mano).' }
if ($Quitar) {
    Remove-Item "$scripts\Rodaje.dll", "$datos\rodaje.ini" -ErrorAction SilentlyContinue
    return
}

$ffmpeg = (Get-Command ffmpeg).Source
dotnet build "$raiz\UltimoRefugio.csproj" -c Release -nologo -v q
if ($LASTEXITCODE) { throw 'No compila el mod' }
dotnet build "$raiz\tools\rodaje\Rodaje.csproj" -c Release -nologo -v q
if ($LASTEXITCODE) { throw 'No compila el rodaje' }

$copia = "$raiz\backups\pre-rodaje-$(Get-Date -Format yyyyMMdd-HHmmss).zip"
$guardado = @("$datos\guardados", "$datos\partida", "$datos\UltimoRefugio.save") | Where-Object { Test-Path $_ }
Compress-Archive -Path $guardado -DestinationPath $copia
Copy-Item "$scripts\UltimoRefugio.dll" "$scripts\UltimoRefugio.dll.antes-rodaje" -Force
Copy-Item "$raiz\bin\Release\net48\UltimoRefugio.dll" $scripts -Force
Copy-Item "$raiz\tools\rodaje\bin\Release\net48\Rodaje.dll" $scripts -Force
@("ffmpeg=$ffmpeg", "salida=$raiz\trailer\tomas", 'tomas=') | Set-Content "$datos\rodaje.ini" -Encoding UTF8
"Instalado. Copia de las partidas: $copia"
