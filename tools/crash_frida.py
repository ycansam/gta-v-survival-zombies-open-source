"""Espera a GTA5.exe, le engancha tools/crash_hook.js y se queda vivo hasta que el juego se cierre.
Uso: python -I tools/crash_frida.py   (el resultado queda en scripts/UltimoRefugio/frida-crash.txt)"""
import os
import sys
import time

import frida

HERE = os.path.dirname(os.path.abspath(__file__))
TEXT_DUMP = r"C:\Program Files (x86)\Steam\steamapps\common\Grand Theft Auto V\scripts\UltimoRefugio\gta5-text.bin"
SCRIPT = open(os.path.join(HERE, "crash_hook.js"), encoding="utf-8").read()


def find_pid():
    for p in frida.get_local_device().enumerate_processes():
        if p.name.lower() == "gta5.exe":
            return p.pid
    return None


def main():
    while True:
        pid = find_pid()
        if pid is None:
            time.sleep(1)
            continue
        time.sleep(8)  # deja que el juego termine de arrancar antes de enganchar
        try:
            session = frida.attach(pid)
            dump = not os.path.exists(TEXT_DUMP)
            script = session.create_script(("var DUMP_TEXT = %s;\n" % ("true" if dump else "false")) + SCRIPT)
            script.on("message", lambda m, d: print(m, flush=True))
            script.load()
            print("enganchado a", pid, flush=True)
        except Exception as e:  # noqa: BLE001
            print("fallo al enganchar:", e, flush=True)
            time.sleep(3)
            continue
        while find_pid() == pid:
            time.sleep(1)
        print("GTA5.exe termino", flush=True)
        time.sleep(2)


if __name__ == "__main__":
    sys.exit(main())
