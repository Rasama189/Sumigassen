"""Le fotografie da giudicare: apre modelli/sumigassen.blend e scatta. Uso: blender.sh fotografa.py CARTELLA quale[,quale]"""
import sys, os; QUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, QUI); sys.dont_write_bytecode = True
import bpy; a = sys.argv[sys.argv.index('--') + 1:]; OUT, quali = a[0], a[1].split(',')
bpy.ops.wm.open_mainfile(filepath=os.path.join(QUI, '..', '..', 'modelli', 'sumigassen.blend'))
import numpy as np, foto, pose; from mathutils import Vector
O = bpy.data.objects; sk, km = O['Scheletro'], O['Scheletro manichino']
for m in bpy.data.materials:
    if m.name == 'contorno': foto._m['_contorno'] = m
VESTE = ['armatura', 'gambali', 'stivali', 'spalle', 'guanti', 'mantello', 'cappello', 'fodero', 'arma', 'segni', 'capelli']; NUDO = ['corpo', 'occhi', 'capelli', 'capelli cima']; LEGNO = ['manichino', 'piedistallo']
foto.con_contorno([o for o in O if o.type == 'MESH'])
def mostra(*nomi):
    for o in O:
        if o.type == 'MESH': o.hide_render = o.name not in nomi
def addosso(chi):
    for n in VESTE + ['capelli cima']:
        O[n].parent = chi; O[n].modifiers['Scheletro'].object = chi; O[n].matrix_parent_inverse.identity()
f = lambda n: f'{OUT}/{n}.png'
def giri(nome, viste, alta=1050, larga=760, orto=2.1, z=.93, righe=1):
    fs = []
    for i, d in enumerate(viste): q = f(f'{nome}_{i}'); foto.scatta(q, d, (0, 0, z), larga, alta, orto=orto); fs.append(q)
    foto.foglio(f(nome), fs, righe)
AV, TQ, LA, DI = (0, -6, 1.0), (-3, -5, 1.3), (6, 0, 1.2), (2.5, 5, 1.6)
if 'pose' in quali:
    mostra('corpo', 'occhi', *VESTE); fs = []
    for i, (p, d) in enumerate((('guardia', (-3, -5, 1.3)), ('corsa', (-5, -3, 1.2)), ('fendente alto', (-3.5, -5, 1.4)), ('affondo', (-5, -3.4, 1.5)), ('evoca', (-2, -5, 1.2)), ('a terra', (-4, -4, 1.4)), ('inchino', (-5, -3, 1.4)), ('corsa', (3, 5, 1.8)))):  # l'ultima di spalle, come la vede chi gioca
        pose.metti(sk, p, 1.0 if p == 'corsa' else .5); O['arma'].hide_render = i in (4, 5, 6); O['cappello'].hide_render = i in (2, 4); O['capelli cima'].hide_render = i not in (2, 4); q = f(f'pose_{i}'); foto.scatta(q, d, (0, -.05, 1.0), 720, 820, orto=2.6); fs.append(q)
    foto.foglio(f('pose'), fs, 2)
if 'corpo' in quali: pose.metti(sk, 'riposo'); mostra(*NUDO); giri('corpo', [AV, TQ, LA, DI], larga=500, z=.95)
if 'volto' in quali: pose.metti(sk, 'riposo'); mostra('corpo', 'occhi', 'segni', 'armatura', 'mantello', 'capelli', 'capelli cima'); giri('volto', [(0, -3, 1.72), (-2, -2.4, 1.8), (-3, -.2, 1.75), (1.4, 3, 2.0)], 640, 640, .54, 1.64)
if 'completo' in quali: pose.metti(sk, 'riposo'); mostra('corpo', 'occhi', *[q for q in VESTE if q != 'arma']); giri('completo', [AV, TQ, LA, DI], larga=620, z=.98)
if 'manichino' in quali: pose.metti(km, 'riposo'); mostra(*LEGNO); giri('manichino', [AV, TQ, LA, DI], larga=500, z=.88)
if 'indossato' in quali:
    addosso(km); pose.metti(km, 'riposo'); fs = []
    for i, n in enumerate((LEGNO, LEGNO + ['occhi manichino', 'segni manichino', 'capelli', 'capelli cima'], LEGNO + ['occhi manichino', 'segni manichino', 'capelli', 'capelli cima', 'gambali', 'stivali', 'armatura'], LEGNO + ['occhi manichino', 'segni manichino'] + [q for q in VESTE if q not in ('segni', 'arma')])):
        mostra(*n); q = f(f'indossato_{i}'); foto.scatta(q, TQ, (0, 0, .93), 640, 1050, orto=2.25); fs.append(q)
    foto.foglio(f('indossato'), fs)
