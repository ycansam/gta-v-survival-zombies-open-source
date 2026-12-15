"""Comprueba la documentación de un proyecto: enlaces a .md existentes y límites de tamaño.

Uso:  python -I check_docs.py [raíz] [--extra archivo.md ...] [--skip ruta ...]
                              [--max-lines 62] [--max-bytes 6300] [--claude-lines 70] [--claude-bytes N]

Revisa <raíz>/CLAUDE.md, <raíz>/README.md y <raíz>/docs/**/*.md (si no hay docs/, todos los
.md bajo la raíz) más los archivos de --extra. Código de salida 1 si hay fallos.
No se comprueban las referencias dentro de bloques de código (plantillas) ni las URL.
"""
import argparse
import re
import sys
from pathlib import Path

REF = re.compile(r"(?:[A-Za-z]:)?[A-Za-z0-9_~./\\-]*[A-Za-z0-9_-]\.md\b")
URL = re.compile(r"https?://\S+")
GENERIC = {"CLAUDE.md", "README.md", "MEMORY.md"}  # menciones genéricas sin ruta


def parse_args():
    p = argparse.ArgumentParser(description="Enlaces y tamaños de la documentación")
    p.add_argument("root", nargs="?", default=".")
    p.add_argument("--extra", nargs="*", default=[], help="archivos .md adicionales")
    p.add_argument("--skip", nargs="*", default=[], help="rutas a excluir (relativas a la raíz)")
    p.add_argument("--max-lines", type=int, default=62)
    p.add_argument("--max-bytes", type=int, default=6300)
    p.add_argument("--claude-lines", type=int, default=70, help="límite de líneas de CLAUDE.md")
    p.add_argument("--claude-bytes", type=int, default=None, help="límite de bytes de CLAUDE.md")
    return p.parse_args()


def doc_files(root, extra, skip):
    files = [f for f in (root / "CLAUDE.md", root / "README.md") if f.exists()]
    docs = root / "docs"
    files += sorted((docs if docs.is_dir() else root).rglob("*.md"))
    files += [Path(e).expanduser().resolve() for e in extra]
    skipped = {(root / s).resolve() for s in skip}
    seen, out = set(), []
    for f in files:
        f = f.resolve()
        if f not in seen and f not in skipped:
            seen.add(f)
            out.append(f)
    return out


def resolves(ref, source, root):
    ref = ref.replace("\\", "/")
    if ref.startswith("~/"):
        return (Path.home() / ref[2:]).exists()
    if Path(ref).is_absolute():
        return Path(ref).exists()
    if ref in GENERIC:
        return True
    return any((base / ref).exists() for base in (source.parent, root, root / "docs"))


def name(f, root):
    try:
        return str(f.relative_to(root))
    except ValueError:
        return str(f)


def main():
    args = parse_args()
    root = Path(args.root).expanduser().resolve()
    broken, big = [], []
    files = doc_files(root, args.extra, args.skip)
    for f in files:
        data = f.read_bytes()
        text = data.decode("utf-8-sig")
        lines = text.count("\n") + (0 if text.endswith("\n") or not text else 1)
        is_claude = f.name == "CLAUDE.md"
        limit = args.claude_lines if is_claude else args.max_lines
        max_bytes = args.claude_bytes if is_claude and args.claude_bytes else args.max_bytes
        print(f"{lines:4d} líneas {len(data):6d} B  {name(f, root)}")
        if lines > limit or len(data) > max_bytes:
            big.append(f"{name(f, root)}: {lines} líneas, {len(data)} bytes")
        fenced = False
        for n, line in enumerate(text.splitlines(), 1):
            if line.lstrip().startswith("```"):
                fenced = not fenced
                continue
            if fenced:
                continue
            for ref in REF.findall(URL.sub("", line)):
                if not resolves(ref, f, root):
                    broken.append(f"{name(f, root)}:{n}: {ref}")
    print(f"\n{len(files)} archivos; enlaces rotos: {len(broken)}; fuera de límite: {len(big)}")
    for item in broken:
        print("ROTO   ", item)
    for item in big:
        print("GRANDE ", item)
    return 1 if broken or big else 0


if __name__ == "__main__":
    sys.exit(main())
