"""Convierte CarGens_NoZoneVehicles.json (root-cause/v-cargens) en data/plazas.txt."""
import json
import sys

with open(sys.argv[1], encoding="utf-8") as source:
    slots = json.load(source)
with open(sys.argv[2], "w", encoding="utf-8", newline="\n") as target:
    for s in slots:
        model = next((m for m in s.get("models", []) if m.isalnum()), "")
        target.write("%.2f;%.2f;%.2f;%.1f;%s\n" % (s["x"], s["y"], s["z"], s["heading"] % 360, model))
print(len(slots), "plazas")
