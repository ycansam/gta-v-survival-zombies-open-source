"""Convierte ipls.json (DurtyFree/gta-v-data-dumps) en data/interiores/interiores.csv, el catálogo de interiores del mod.
Uso: python -I tools/interiores.py ipls.json data/interiores/interiores.csv
Solo lee texto JSON. La posición de cada IPL es el centro de su caja: el mod busca el suelo al entrar.
Columnas: id;nombre;tipo;ipl;entity_sets;puerta(x,y,z);interior(x,y,z);rumbo;accionable;origen;directo
Puerta vacía = sin entrada propia en el mundo (se usa como interior prestado de otras puertas). accionable 0 = no se ofrece. directo 1 = el juego ya deja entrar andando: el mod no avisa ni teletransporta.
Todo interior generado sale con directo=0; los sitios directos del mundo base viven en data/interiores/directos.txt.
"""
import json, re, sys

EXCLUDE = re.compile(r'lod|prop|stilt|_ext|rail|shutter|grass|firepit|barrier|poster|closed|bounds|blocker|billboard|shadow|mesh|occl|veg|terrain|sign|fence|lights|gate|remains|roof|detail|roads|_fix|fake|no_int|prologue|spaceinterior|garage_door|hospitalinterior|shr_int|sp1_10|furniture|generic|private|shared|final|gym|nightclub_', re.I)
# Entradas conocidas de los edificios (sin verificar): calle al pie de cada torre.
DOORS = {
    'ex_dt1_02': (-141.2, -620.9, 31.0), 'imp_dt1_02': (-141.2, -620.9, 31.0),
    'ex_dt1_11': (-75.0, -818.0, 32.0), 'imp_dt1_11': (-75.0, -818.0, 32.0),
    'ex_sm_13': (-1578.0, -566.0, 35.0), 'imp_sm_13': (-1578.0, -566.0, 35.0),
    'ex_sm_15': (-1384.0, -477.0, 34.0), 'imp_sm_15': (-1384.0, -477.0, 34.0),
    'apa_v_mp_h': (-775.0, 312.0, 85.7), 'vw_casino': (925.0, 46.0, 81.1),
}
SEA = re.compile(r'yacht|carrier|arena|h4_|sum_lost|sf_yacht', re.I)

def kind(n):
    n = n.lower()
    if 'casino' in n: return 'casino'
    if 'cargarage' in n or n.endswith('garage') or '_garage' in n: return 'garaje'
    if 'modgarage' in n or 'tuner_shop' in n: return 'taller'
    if 'office' in n: return 'oficina'
    if 'warehouse' in n: return 'almacen'
    if 'clubhouse' in n or 'bkr_' in n: return 'club'
    if 'mansion' in n or 'apa_' in n: return 'vivienda'
    return 'otro'

def main(src, dst):
    data = json.load(open(src, encoding='utf8'))
    pat = re.compile(r'_int\b|_int\d|office|garage|clubhouse|casino_(main|garage|carpark|penthouse)|shop_|bailoffice|apa_v_mp|warehouse|mansion_original|mansion_interior_a|mansion_original', re.I)
    rows, seen = [], set()
    for x in data:
        n = x['Name']
        if not pat.search(n) or EXCLUDE.search(n): continue
        p = x['Position']
        key = (round(p['X']), round(p['Y']))
        if key in seen: continue
        seen.add(key)
        k = kind(n)
        door = next((d for pre, d in DOORS.items() if n.lower().startswith(pre)), None)
        sea = bool(SEA.search(n)) or p['Z'] < 0
        if door is None and not sea and k != 'otro': door = (p['X'], p['Y'], '')
        act = 0 if (sea or k == 'otro') else 1
        rows.append((n, n, k, n, '', door, (p['X'], p['Y'], p['Z']), 0, act, x['DlcName']))
    # Misión (alt:V, sin verificar): solo existen mientras dura la misión; se piden por IPL.
    rows.append(('finbank', 'Union Depository', 'banco', 'FINBANK', '', (12.0, -700.0, 44.0), (2.6968, -667.0166, 16.13), 0, 1, 'mision'))
    rows.append(('refit_unload', 'Tienda Max Renda', 'tienda', 'refit_unload', '', (-585.8, -282.7, 35.5), (-585.8247, -282.72, 35.45), 0, 1, 'mision'))
    rows.append(('methtrailer_grp1', 'Parque de caravanas Lost', 'vivienda', 'methtrailer_grp1', '', (49.5, 3744.5, 40.0), (49.49, 3744.47, 46.39), 0, 1, 'mision'))
    f = lambda t: ';'.join('' if v == '' else '%.2f' % v for v in t) if t else ';'
    with open(dst, 'w', encoding='utf8', newline='\n') as o:
        o.write('# id|nombre|tipo|ipl|entity_sets|puerta x;y;z|interior x;y;z|rumbo|accionable|origen|directo\n')
        for r in rows:
            o.write('|'.join([r[0], r[1], r[2], r[3], r[4], f(r[5]) if r[5] else ';;', f(r[6]), str(r[7]), str(r[8]), r[9], '0']) + '\n')
    print(len(rows), 'interiores', sum(1 for r in rows if r[8]), 'accionables')

main(sys.argv[1], sys.argv[2])
