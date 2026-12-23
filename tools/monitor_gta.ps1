# Vigila GTA5.exe y escribe en monitor.txt (carpeta de datos del mod): memoria, memoria de vídeo y, al salir,
# el código de salida exacto y los eventos de Windows de ese momento. Sirve para saber POR QUÉ se cierra el juego.
# Uso: powershell -NoProfile -ExecutionPolicy Bypass -File tools\monitor_gta.ps1   (queda en espera y vale para varios arranques)
param(
    [string]$Out = "C:\Program Files (x86)\Steam\steamapps\common\Grand Theft Auto V\scripts\UltimoRefugio\monitor.txt",
    [int]$EverySeconds = 2
)

function Write-Line([string]$text) {
    $line = "{0:HH:mm:ss} {1}" -f (Get-Date), $text
    try { Add-Content -Path $Out -Value $line -Encoding UTF8 } catch { }
}

function Gpu-Dedicated([int]$procId) {
    try {
        $s = (Get-Counter -Counter '\GPU Process Memory(*)\Dedicated Usage' -ErrorAction Stop).CounterSamples |
            Where-Object { $_.InstanceName -like "pid_${procId}_*" } | Measure-Object -Property CookedValue -Sum
        if ($s.Sum) { return [math]::Round($s.Sum / 1MB) }
    } catch { }
    return -1
}

function Gpu-Total() {
    try {
        $s = (Get-Counter -Counter '\GPU Adapter Memory(*)\Dedicated Usage' -ErrorAction Stop).CounterSamples | Measure-Object -Property CookedValue -Max
        if ($s.Maximum) { return [math]::Round($s.Maximum / 1MB) }
    } catch { }
    return -1
}

Write-Line "=== vigilante iniciado (espera a GTA5.exe) ==="
while ($true) {
    $p = Get-Process -Name GTA5 -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $p) { Start-Sleep -Seconds 2; continue }
    $started = $p.StartTime
    $peakWs = 0; $peakPriv = 0; $peakGpu = 0
    Write-Line ("--- GTA5.exe pid={0} arrancado {1:HH:mm:ss}" -f $p.Id, $started)
    $last = ""
    while (-not $p.HasExited) {
        try { $p.Refresh() } catch { }
        $ws = [math]::Round($p.WorkingSet64 / 1MB); $priv = [math]::Round($p.PrivateMemorySize64 / 1MB)
        $gpu = Gpu-Dedicated $p.Id; $tot = Gpu-Total
        if ($ws -gt $peakWs) { $peakWs = $ws }; if ($priv -gt $peakPriv) { $peakPriv = $priv }; if ($gpu -gt $peakGpu) { $peakGpu = $gpu }
        $last = "t={0}s ram={1}MB privada={2}MB vram_proceso={3}MB vram_total={4}MB hilos={5} handles={6}" -f [int]((Get-Date) - $started).TotalSeconds, $ws, $priv, $gpu, $tot, $p.Threads.Count, $p.HandleCount
        Write-Line $last
        Start-Sleep -Seconds $EverySeconds
    }
    $code = $null
    try { $code = $p.ExitCode } catch { }
    $hex = if ($code -ne $null) { "0x{0:X8}" -f ([uint32]([int64]$code -band 0xFFFFFFFF)) } else { "desconocido" }
    Write-Line ("*** GTA5.exe SALIO: codigo={0} ({1}) tras {2}s; pico ram={3}MB privada={4}MB vram_proceso={5}MB" -f $code, $hex, [int]((Get-Date) - $started).TotalSeconds, $peakWs, $peakPriv, $peakGpu)
    Write-Line ("    ultimo muestreo: {0}" -f $last)
    # Eventos de Windows de los 2 minutos anteriores relacionados con el cierre.
    foreach ($log in 'Application', 'System') {
        try {
            Get-WinEvent -FilterHashtable @{ LogName = $log; StartTime = (Get-Date).AddMinutes(-2) } -ErrorAction SilentlyContinue |
                Where-Object { $_.Message -match 'GTA5|nvlddmkm|Display|TDR|dxgkrnl|GPU' -or $_.ProviderName -match 'Application Error|Windows Error Reporting|Display|nvlddmkm|dxgkrnl' } |
                Select-Object -First 6 | ForEach-Object {
                    $msg = ($_.Message -replace '\s+', ' '); if ($msg.Length -gt 240) { $msg = $msg.Substring(0, 240) }
                    Write-Line ("    evento {0} id={1} {2}: {3}" -f $log, $_.Id, $_.ProviderName, $msg)
                }
        } catch { }
    }
    # Volcados nuevos de Windows.
    try {
        Get-ChildItem "$env:LOCALAPPDATA\CrashDumps" -Filter "GTA5*.dmp" -ErrorAction SilentlyContinue |
            Where-Object { $_.LastWriteTime -gt (Get-Date).AddMinutes(-2) } | ForEach-Object { Write-Line ("    volcado nuevo: {0}" -f $_.FullName) }
    } catch { }
    Start-Sleep -Seconds 3
}
