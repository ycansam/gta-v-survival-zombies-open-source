"""Convierte nodes.json (DurtyFree/gta-v-data-dumps) en data/carreteras.txt, la red de carreteras del mod.

Uso: python -I tools/carreteras.py nodes.json data/carreteras.txt
Formato: N; luego N líneas "x;y;z;flags"; luego E; luego E líneas "a;b" (dirigidas, por posición de línea).
Flags: 1 autopista, 2 grava, 4 secundaria, 8 cruce. Se descartan el agua y lo que no une con la red principal.
"""
import json
import sys
from collections import defaultdict

with open(sys.argv[1], encoding="utf-8") as source:
    areas = json.load(source)


def key(p):
    return (p["X"], p["Y"], p["Z"])


nodes = {}
for area in areas:
    for node in area["Nodes"]:
        nodes[key(node["Position"])] = node
keep = {k for k, n in nodes.items() if not n["IsOnWater"]}

# Solo la red principal: islas sueltas no sirven para ir de un sitio a otro.
adjacent = defaultdict(set)
for k in keep:
    for e in nodes[k]["ConnectedNodes"] or []:
        k2 = key(e["Node"]["Position"])
        if k2 in keep:
            adjacent[k].add(k2)
            adjacent[k2].add(k)
best, seen = set(), set()
for start in keep:
    if start in seen:
        continue
    group, stack = {start}, [start]
    seen.add(start)
    while stack:
        for nxt in adjacent[stack.pop()]:
            if nxt not in seen:
                seen.add(nxt)
                group.add(nxt)
                stack.append(nxt)
    if len(group) > len(best):
        best = group

order = sorted(best)
index = {k: i for i, k in enumerate(order)}
edges = [(index[k], index[key(e["Node"]["Position"])])
         for k in order for e in nodes[k]["ConnectedNodes"] or [] if key(e["Node"]["Position"]) in index]
with open(sys.argv[2], "w", encoding="utf-8", newline="\n") as target:
    target.write("%d\n" % len(order))
    for k in order:
        n = nodes[k]
        flags = (1 if n["IsFreeway"] else 0) | (2 if n["IsGravelRoad"] else 0) | (4 if n["IsBackroad"] else 0) | (8 if n["IsJunction"] else 0)
        target.write("%.1f;%.1f;%.1f;%d\n" % (k[0], k[1], k[2], flags))
    target.write("%d\n" % len(edges))
    for a, b in edges:
        target.write("%d;%d\n" % (a, b))
print(len(order), "nodos,", len(edges), "enlaces")
