// Script de Frida para GTA5.exe: escribe en OUT, de forma síncrona, todo lo que explica un cierre brusco.
// 1) Manejador de excepciones (vectorizado, primero en la cadena): tipo, dirección que falla, módulo+offset, registros, pila.
// 2) Salidas del proceso (ExitProcess, TerminateProcess, NtTerminateProcess, RaiseFailFastException, abort): quién las llama.
// Nada se modifica: el manejador devuelve false y el juego sigue su camino.
var OUT = 'C:\\Program Files (x86)\\Steam\\steamapps\\common\\Grand Theft Auto V\\scripts\\UltimoRefugio\\frida-crash.txt';
var f = new File(OUT, 'a');
function w(s) { f.write(new Date().toISOString().substr(11, 12) + ' ' + s + '\n'); f.flush(); }

function where(addr) {
    var m = Process.findModuleByAddress(addr);
    if (m) return m.name + '+0x' + addr.sub(m.base).toString(16);
    var r = Process.findRangeByAddress(addr);
    return addr + (r ? ' (rango ' + r.protection + ' ' + r.size + ')' : ' (sin mapear)');
}
function stack(ctx) {
    try { return Thread.backtrace(ctx, Backtracer.ACCURATE).map(where).join('\n        '); } catch (e) { return '(sin pila: ' + e + ')'; }
}

var seen = {};
Process.setExceptionHandler(function (d) {
    var key = d.type + d.address;
    if (seen[key] && seen[key] > 3) return false;
    seen[key] = (seen[key] || 0) + 1;
    var c = d.context, mem = d.memory ? (' memoria=' + d.memory.operation + '@' + d.memory.address + ' [' + where(d.memory.address) + ']') : '';
    w('EXCEPCION ' + d.type + ' en ' + where(d.address) + mem + ' hilo=' + Process.getCurrentThreadId());
    w('   rip=' + c.rip + ' rsp=' + c.rsp + ' rax=' + c.rax + ' rbx=' + c.rbx + ' rcx=' + c.rcx + ' rdx=' + c.rdx + ' rsi=' + c.rsi + ' rdi=' + c.rdi + ' r8=' + c.r8 + ' r9=' + c.r9);
    w('   pila:\n        ' + stack(c));
    if (d.type === 'access-violation') deep(d, c);
    return false;
});

function hexAt(addr, before, len) {
    try { return hexdump(addr.sub(before), { length: len, header: false, ansi: false }); } catch (e) { return '(ilegible: ' + e + ')'; }
}
// Volcado a fondo del fallo real: código descifrado (el exe en disco está cifrado), memoria del puntero y contexto de cada tramo de la pila.
function deep(d, c) {
    w('   CODIGO en rip (rip-64 .. rip+48):\n' + hexAt(d.address, 64, 112));
    w('   MEMORIA rdx-0x40 .. +0x80 (puntero base):\n' + hexAt(c.rdx, 0x40, 0xc0));
    w('   MEMORIA rcx/rax/rsi/rdi/r8/r9 (32 bytes cada una si legibles):');
    ['rcx', 'rax', 'rsi', 'rdi', 'r8', 'r9', 'rbx'].forEach(function (n) { w('     ' + n + '=' + c[n] + ' -> ' + hexAt(c[n], 0, 32).replace(/\n/g, ' | ')); });
    try {
        var frames = Thread.backtrace(c, Backtracer.ACCURATE).slice(0, 8);
        frames.forEach(function (fa, i) { w('   LLAMADA ' + i + ' ' + where(fa) + ' (48 bytes previos):\n' + hexAt(fa, 48, 64)); });
    } catch (e) { w('   (sin llamadas: ' + e + ')'); }
    try {
        var t = Thread.backtrace(c, Backtracer.ACCURATE)[0];
        w('   PILA cruda desde rsp (16 qwords): ' + hexAt(c.rsp, 0, 128).replace(/\n/g, ' | '));
    } catch (e) { }
}

function hook(mod, name) {
    var p = null;
    try { p = Process.getModuleByName(mod).findExportByName(name); } catch (e) { p = null; }
    if (!p) { w('(sin ' + name + ')'); return; }
    Interceptor.attach(p, {
        onEnter: function (args) {
            w('SALIDA ' + name + ' arg0=' + args[0] + ' arg1=' + args[1] + ' hilo=' + Process.getCurrentThreadId() + '\n        ' + stack(this.context));
        }
    });
}
hook('kernel32.dll', 'ExitProcess');
hook('kernel32.dll', 'TerminateProcess');
hook('ntdll.dll', 'NtTerminateProcess');
hook('kernel32.dll', 'RaiseFailFastException');
hook('ntdll.dll', 'RtlExitUserProcess');
hook('kernelbase.dll', 'UnhandledExceptionFilter');
hook('kernel32.dll', 'UnhandledExceptionFilter');
if (typeof DUMP_TEXT !== 'undefined' && DUMP_TEXT) {
    // Vuelca las dos secciones .text ya descifradas para poder analizarlas fuera (REA/capstone).
    var base = Process.mainModule.base, parts = [[0x1000, 0x19cd600], [0x3188000, 0xcd3c00]], out = new File(OUT.replace('frida-crash.txt', 'gta5-text.bin'), 'wb');
    parts.forEach(function (pt) {
        for (var o = 0; o < pt[1]; o += 0x100000) {
            var n = Math.min(0x100000, pt[1] - o);
            try { out.write(base.add(pt[0] + o).readByteArray(n)); } catch (e) { out.write(new ArrayBuffer(n)); }
        }
    });
    out.flush(); out.close(); w('volcado .text hecho (seccion1 rva 0x1000 len 0x19cd600; seccion2 rva 0x3188000 len 0xcd3c00)');
}
w('=== enganchado a GTA5.exe pid=' + Process.id + ' base=' + Process.mainModule.base + ' ===');
