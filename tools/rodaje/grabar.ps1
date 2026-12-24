# Graba la pantalla principal y el sonido del sistema mientras juegas: trailer\partidas\partida-<fecha>.mp4
param([int]$Segundos = 300, [int]$Espera = 15)
$ErrorActionPreference = 'Stop'
$raiz = (Resolve-Path "$PSScriptRoot\..\..").Path
$carpeta = "$raiz\trailer\partidas"
New-Item -ItemType Directory -Force $carpeta | Out-Null
$base = "$carpeta\partida-$(Get-Date -Format yyyyMMdd-HHmmss)"
$naudio = "$PSScriptRoot\bin\Release\net48\NAudio.dll"

Add-Type -Path $naudio
Add-Type -ReferencedAssemblies $naudio -TypeDefinition @'
using NAudio.Wave;
public static class Altavoces
{
    static WasapiLoopbackCapture capture;
    static WaveFileWriter wave;
    public static void Start(string path)
    {
        capture = new WasapiLoopbackCapture();
        wave = new WaveFileWriter(path, capture.WaveFormat);
        var target = wave;
        capture.DataAvailable += (s, e) => { lock (target) { if (target.CanWrite) target.Write(e.Buffer, 0, e.BytesRecorded); } };
        capture.StartRecording();
    }
    public static void Stop()
    {
        capture.StopRecording();
        lock (wave) wave.Dispose();
        capture.Dispose();
    }
}
'@

Start-Sleep -Seconds $Espera
[Altavoces]::Start("$base.wav")
try {
    & ffmpeg -y -v error -f lavfi -i 'ddagrab=framerate=60' -vf 'hwdownload,format=bgra,format=nv12' -t $Segundos -c:v h264_mf -hw_encoding 1 -b:v 25M "$base.video.mp4"
    if ($LASTEXITCODE) { throw 'ffmpeg no ha grabado' }
}
finally { [Altavoces]::Stop() }

& ffmpeg -y -v error -i "$base.video.mp4" -i "$base.wav" -c:v copy -c:a aac -b:a 256k "$base.mp4"
if ($LASTEXITCODE) { throw 'No se ha podido unir el sonido; quedan los dos archivos por separado' }
Remove-Item "$base.video.mp4", "$base.wav"
"$base.mp4"
