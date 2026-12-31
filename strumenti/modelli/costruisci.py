"""Costruisce tutto da zero: corpo, manichino e completo di prova legati allo stesso scheletro, e salva modelli/sumigassen.blend."""
import sys, os, time; QUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, QUI); sys.dont_write_bytecode = True
import bpy; bpy.ops.wm.read_factory_settings(use_empty=True)
import numpy as np; import corpo, foto, completo, capelli, manichino, ossa
from scolpire import *; from mathutils import Matrix
t0 = time.time(); S = bpy.context.scene; RADICE = os.path.normpath(os.path.join(QUI, '..', '..'))
PIATTI = dict(bianco=0xFFFFFF, luce=0xFFFFFF, pupilla=0x14161C, iride=0x3FA7C9, ciglia=0x1B1C24, sopracciglia=0x8A8796, bocca=0x7A3B3B, segno=0x1B1C24); PIATTI['iride scura'] = 0x1D4F70
PIENI = dict(completo.TAVOLOZZA, pelle=(0xF9DCC0, 0xD9A9A0), sotto=(0x3A3D4A, 0x9A94B4), acciaio_asta=(0xB9BEC8, 0x9A9AB4))
def mat(n):
    if n in PIATTI: return foto.materiale(n, PIATTI[n], luce=1, contorno=False)
    if n == 'legno': return foto.materiale('legno', 0xEBD3AC, 0xD3B4A2, venature=0xE2C595)
    return foto.materiale(n, *PIENI[n])
def raccolta(n, padre=None): c = bpy.data.collections.new(n); (padre or S.collection).children.link(c); return c
def metti_in(o, c):
    for q in list(o.users_collection): q.objects.unlink(o)
    c.objects.link(o)
def triangoli(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
conto = {}
def posto(nome, parti, sk, c):
    """Unisce le parti di un posto del guardaroba in un oggetto solo, con un materiale per colore, già legato allo scheletro."""
    for m, o, k in parti:
        if m and not o.data.materials: o.data.materials.append(mat(m))
        k = dict(k); w = k.pop('w', None); rigido = k.pop('rigido', None); ossa.lega(o, sk, w=w(punti(o.data)) if w else None, rigido=rigido, **k)
    o = unisci(nome, [o for _, o, _ in parti]); metti_in(o, c); conto[nome] = (triangoli(o), len(o.data.materials)); return o

rc, rm = raccolta('Personaggio'), raccolta('Manichino')
sk = ossa.armatura('Scheletro'); metti_in(sk, rc); testa = {'rigido': 'Testa'}
posto('corpo', [('pelle', o, {}) for o in corpo.fai_corpo()] + [('sotto', o, {}) for o in corpo.fai_sottotuta()], sk, rc)
posto('occhi', [(n, o, testa) for n, o in corpo.fai_viso(corpo.testa)], sk, rc)
posto('segni', [(m, o, testa) for m, o, _ in completo.segni_(corpo.testa)], sk, rc)
a, b = capelli.ribelli(); posto('capelli', [('capelli', a, testa)], sk, rc); posto('capelli cima', [('capelli', b, testa)], sk, rc); print('corpo', round(time.time() - t0, 1))
for n, f in completo.POSTI.items(): posto(n, f(), sk, rc)
print('completo', round(time.time() - t0, 1))
# La spada segue l'osso Arma.D: z del modello lungo l'osso, il filo lontano dal braccio.
pz = completo.spada()
for m, o in pz: o.data.materials.append(mat(m))
sp = unisci('arma', [o for _, o in pz]); D_ = np.array(ossa.D)*[-1, 1, 1]; z = np.array([0, -1., 0]); y = -D_; x = np.cross(y, z)
R = np.stack([x, y, z], 1); P = punti(sp.data) @ R.T + np.array(ossa.IMPUGNA)*[-1, 1, 1]; N = np.array([q.vector[:] for q in sp.data.vertex_normals]); m_ = sp.data
Rm = Matrix(R.tolist()).to_4x4(); Rm.translation = [float(q) for q in np.array(ossa.IMPUGNA)*[-1, 1, 1]]; m_.transform(Rm); m_.update(); ossa.lega(sp, sk, rigido='Arma.D'); metti_in(sp, rc); conto['arma'] = (triangoli(sp), len(m_.materials))

km = ossa.armatura('Scheletro manichino'); metti_in(km, rm); mm = manichino.fai_manichino()
fermi = []
for o, osso in mm:
    o.data.materials.append(mat('acciaio_asta' if 'asta' in o.name else 'legno'))
    if osso: ossa.lega(o, km, rigido=osso)
    else: fermi.append(o)
w = unisci('manichino', [o for o, q in mm if q]); metti_in(w, rm); conto['manichino'] = (triangoli(w), 1)
b = unisci('piedistallo', fermi); metti_in(b, rm); conto['piedistallo'] = (triangoli(b), 2)
posto('occhi manichino', [(n, o, testa) for n, o in corpo.fai_viso(manichino.uovo)], km, rm); posto('segni manichino', [(m, o, testa) for m, o, _ in completo.segni_(manichino.uovo)], km, rm)
foto.scena(); fuori = os.path.join(RADICE, 'modelli'); os.makedirs(fuori, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(fuori, 'sumigassen.blend'), compress=True)
for k, (q, m) in conto.items(): print(f'{k:18} {q:6} triangoli {m} colori')
print('vestito:', sum(q for k, (q, _) in conto.items() if 'manichino' not in k and k not in ('piedistallo', 'capelli cima')), 'triangoli; in', round(time.time() - t0, 1), 's')
# I colori per Unity: nome del materiale, colore, ombra e se è piatto (senza ombra né contorno).
import json
json.dump({**{k: dict(colore=f'#{a:06X}', ombra=f'#{b:06X}', piatto=False) for k, (a, b) in PIENI.items()}, **{k: dict(colore=f'#{v_:06X}', ombra='#FFFFFF', piatto=True) for k, v_ in PIATTI.items()}, 'legno': dict(colore='#EBD3AC', ombra='#D3B4A2', piatto=False)}, open(os.path.join(fuori, 'colori.json'), 'w'), indent=1)
