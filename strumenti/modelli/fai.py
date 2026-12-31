"""Costruisce i pezzi di un tipo, li fotografa addosso al corpo e li mette in modelli/pezzi. Uso: blender.sh fai.py TIPO [da-a | tutti] [foto|salva] [CARTELLA] [corporatura]"""
import sys, os, time; QUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, QUI); sys.dont_write_bytecode = True
import bpy; bpy.ops.wm.read_factory_settings(use_empty=True)
import numpy as np, corpi, ossa, foto, pose, viso, importlib; from scolpire import *; from sarta import *
a = sys.argv[sys.argv.index('--') + 1:]; TIPO = a[0]; quali = a[1] if len(a) > 1 else 'tutti'; modo = a[2] if len(a) > 2 else 'foto'; OUT = a[3] if len(a) > 3 else os.environ.get('TEMP', '.'); FORMA = int(a[4]) if len(a) > 4 else 1
DOVE = os.path.normpath(os.path.join(QUI, '..', '..', 'modelli', 'pezzi')); Z = np.load(os.path.join(DOVE, 'corpo.npz')); t0 = time.time(); sk = ossa.armatura('Scheletro')
def elenco(tipo):
    if tipo == 'espressioni': return [(n[0], lambda i=i: viso.espressione(i), {}) for i, n in enumerate(viso.ESPRESSIONI)]
    if tipo == 'manichino': import manichino; return [('Manichino', lambda: [('metallo' if 'asta' in o.name else 'legnochiaro', o, {'rigido': q or 'Bacino'}) for o, q in manichino.fai_manichino(.55)], {'scopre': True})]
    if tipo.endswith('_legno'): import manichino; return [(n[0], lambda i=i: (viso.espressione if tipo[0] == 'e' else viso.segno)(i, manichino.uovo), {'scopre': True}) for i, n in enumerate(viso.ESPRESSIONI if tipo[0] == 'e' else viso.SEGNI)]
    if tipo == 'segni': return [(n[0], lambda i=i: viso.segno(i), {}) for i, n in enumerate(viso.SEGNI)]
    return importlib.import_module('p_' + tipo).PEZZI
def pelle(k):
    G = Z['G'][Z['Q'][:, 0]]; r = []
    for n, si in (('pelle', G < 4), ('sotto', G > 3)): o = da_punti('corpo ' + n, Z['P'][k], Z['Q'][si]); liscia(o.data, Z['N'][k]); o.data.materials.append(mat(n)); ossa.lega(o, sk, w=ossa.pesi(Z['base_p'])); r.append(o)
    return r
if TIPO == 'corpi':
    foto.scena(); fs = []; tutti = [(pelle(k), k) for k in range(6)]; ogg = [q for o, _ in tutti for q in o]; occhi = [monta('viso', viso.espressione(0), sk), monta('sopra', [], sk) if False else None][0]; base = punti(occhi.data); foto.con_contorno(ogg + [occhi]); pose.metti(sk, 'riposo')
    for vista in ((0, -6, 1.0), (-3, -5, 1.3), (5, 0, 1.2), (2.5, 5, 1.4)):
        for o, k in tutti:
            for q in ogg: q.hide_render = q not in o
            occhi.data.vertices.foreach_set('co', corpi.porta(k, base).astype(F).ravel()); occhi.data.update(); s = corpi.FORME[k].get('alto', 1); f = os.path.join(OUT, f'c{len(fs)}.png'); foto.scatta(f, vista, (0, 0, .90), 330, 700, orto=1.95/s); fs.append(f)
    foto.foglio(os.path.join(OUT, 'corpi.png'), fs, 4); sys.exit()

L = elenco(TIPO); i0, i1 = (0, len(L)) if quali == 'tutti' else (int(quali.split('-')[0]) - 1, int(quali.split('-')[-1])); fatti = []
for i in range(i0, min(i1, len(L))):
    n, f, k = L[i]; t = time.time(); o = monta(f'{TIPO} {i + 1}', f(), sk); fatti.append((i, n, o, k)); print(f'{i + 1:3} {n:24} {sum(len(p.vertices) - 2 for p in o.data.polygons):6} triangoli {time.time() - t:.1f} s', flush=True)
if modo == 'salva':
    V = np.unique(np.sort(np.concatenate([Z['Q'][:, [0, 1]], Z['Q'][:, [1, 2]], Z['Q'][:, [2, 0]]]), axis=1), axis=0); d = {}
    for i, n, o, k in fatti:
        m = o.data; m.calc_loop_triangles(); T = np.array([t.vertices[:] for t in m.loop_triangles]); M = np.zeros(len(m.vertices), int)
        for t in m.loop_triangles:
            for q in t.vertices: M[q] = t.material_index
        nomi = [q.name.split('.')[0] for q in o.data.materials]; J = np.zeros((len(M), 4), int); W = np.zeros((len(M), 4)); g = {q.index: q.name for q in o.vertex_groups if q.name != 'cima'}
        for q in m.vertices:
            for j, x in enumerate(sorted([x for x in q.groups if x.group in g], key=lambda x: -x.weight)[:4]): J[q.index, j] = list(sk.data.bones.keys()).index(g[x.group]); W[q.index, j] = x.weight
        d[f'{i}_P'] = punti(m); d[f'{i}_N'] = normali_di(m); d[f'{i}_T'] = T; d[f'{i}_M'] = np.array([nomi[q] for q in M]); d[f'{i}_J'] = J; d[f'{i}_W'] = W; d[f'{i}_nome'] = n; d[f'{i}_testa'] = k.get('capelli', 0)
        piatto = np.isin(d[f'{i}_M'], list(PIATTI)).all(); d[f'{i}_C'] = np.zeros(len(Z['base_p']), bool) if piatto or k.get('scopre') else coperti(o, Z['base_p'], Z['base_n'], V, k.get('lontano', .055))
        if k.get('cima') is not None: d[f'{i}_cima'] = np.array([q.co.z for q in m.vertices]) > 9
        d[f'{i}_cima'] = np.zeros(len(M), bool)
        if 'cima' in o.vertex_groups: gi = o.vertex_groups['cima'].index; d[f'{i}_cima'] = np.array([any(x.group == gi for x in q.groups) for q in m.vertices])
    np.savez_compressed(os.path.join(DOVE, f'{TIPO}_{i0 + 1:02}.npz'), **d); print('salvati', len(fatti), round(time.time() - t0, 1), 's')
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(DOVE, f'{TIPO}_{i0 + 1:02}.blend'), compress=True)
else:
    foto.scena(); corpo_ = pelle(FORMA); s = [monta('viso', viso.espressione(0), sk)] if TIPO not in ('espressioni',) else []; tutti = corpo_ + s + [o for _, _, o, _ in fatti]
    if FORMA != 1:
        for o in s + [o for _, _, o, _ in fatti]: p, n = corpi.porta(FORMA, punti(o.data), normali_di(o.data)); o.data.vertices.foreach_set('co', p.astype(F).ravel()); liscia(o.data, n)
    foto.con_contorno(tutti); pose.metti(sk, os.environ.get('POSA', 'guardia' if TIPO == 'armi' else 'riposo'), .4); testa = TIPO in ('espressioni', 'segni', 'capelli', 'cappello')
    VISTE = {'espressioni': [((-.5, -4, 1.66), (0, 0, 1.635), .30, (300, 300))], 'segni': [((1.6, -4, 1.72), (0, 0, 1.63), .34, (300, 300))], 'capelli': [((-1.8, -4, 1.9), (0, .02, 1.55), .74, (300, 380)), ((1.8, 4, 1.9), (0, .02, 1.42), 1.0, (300, 380))], 'cappello': [((-1.8, -4, 1.9), (0, .02, 1.68), .72, (330, 330))],
             'guanti': [((3.0, -4, 1.3), (.24, 0, .97), .62, (250, 400))], 'stivali': [((2.6, -4, 1.4), (0, 0, .24), .66, (380, 400))], 'gambali': [((-2.2, -5, 1.2), (0, 0, .60), 1.30, (300, 420))], 'spalle': [((-1.8, -5, 1.9), (0, 0, 1.40), .85, (360, 300))], 'armi': [((-2.6, -4.2, 1.5), (0, 0, 1.10), 2.35, (420, 420))], 'mantello': [((-1.8, -5, 1.4), (0, .05, 1.0), 2.1, (300, 420)), ((2.0, 5, 1.6), (0, .05, 1.0), 2.1, (300, 420))]}.get(TIPO, [((-2.2, -5, 1.3), (0, 0, 1.10), 1.40, (300, 420)), ((2.2, 5, 1.5), (0, 0, 1.10), 1.40, (300, 420))])
    fs = []
    for q in bpy.data.objects:
        if q.type == 'MESH' and q not in tutti: q.hide_render = True
    for i, n, o, k in fatti:
        for q in tutti: q.hide_render = q not in corpo_ + s + [o]
        for da_, a_, orto, (w, h) in VISTE: f = os.path.join(OUT, f'{TIPO}_{i}_{len(fs)}.png'); foto.scatta(f, da_, a_, w, h, orto=orto); fs.append(f)
    c = min(len(fs), 11 if len(VISTE) == 1 and len(fatti) > 10 else 12 if len(VISTE) == 2 else 8); foto.foglio(os.path.join(OUT, f'{TIPO}_{quali}.png'), fs, -(-len(fs)//c)); print('foto in', round(time.time() - t0, 1), 's')
