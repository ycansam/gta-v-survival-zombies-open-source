"""Convierte root-cause/v-clothingnames (JSON por componente) en data/ropa/ropa.csv.

Uso: python -I tools/ropa.py <carpeta v-clothingnames> data/ropa/ropa.csv
Filas: g,k,slot,drawable,texture,nombre  (g m|f; k c componente | p accesorio de ped; nombre real en inglés).
Solo cubre los personajes propios (mp_m/f_freemode_01).
"""
import json, os, sys

FILES = {
    'm': {'male_tops': ('c', 11), 'male_torsos': ('c', 3), 'male_legs': ('c', 4), 'male_shoes': ('c', 6),
          'male_undershirts': ('c', 8), 'male_accessories': ('c', 7), 'male_hair': ('c', 2), 'masks_male': ('c', 1),
          'props_male_hats': ('p', 0), 'props_male_glasses': ('p', 1), 'props_male_ears': ('p', 2),
          'props_male_watches': ('p', 6), 'props_male_bracelets': ('p', 7)},
    'f': {'female_tops': ('c', 11), 'female_torsos': ('c', 3), 'female_legs': ('c', 4), 'female_shoes': ('c', 6),
          'female_undershirts': ('c', 8), 'female_accessories': ('c', 7), 'female_hair': ('c', 2), 'masks_female': ('c', 1),
          'props_female_hats': ('p', 0), 'props_female_glasses': ('p', 1), 'props_female_ears': ('p', 2),
          'props_female_watches': ('p', 6), 'props_female_bracelets': ('p', 7)},
}
BAD = {'', 'NULL', 'None', 'NO_LABEL'}

src, out = sys.argv[1], sys.argv[2]
rows = []
for g, files in FILES.items():
    for name, (k, slot) in files.items():
        with open(os.path.join(src, name + '.json'), encoding='utf8') as f:
            data = json.load(f)
        for dr, textures in data.items():
            for tx, v in textures.items():
                label = (v.get('Localized') or '').strip().replace(',', ' ')
                if label in BAD: continue
                rows.append((g, k, slot, int(dr), int(tx), label))
rows.sort()
with open(out, 'w', encoding='utf8', newline='\n') as f:
    for r in rows: f.write(','.join(str(x) for x in r) + '\n')
print(len(rows), 'filas')
