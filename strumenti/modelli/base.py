"""Il corpo nelle sei forme: una sola rete di triangoli, sei posizioni. Scrive modelli/pezzi/corpo.npz e corpo.blend. Uso: blender.sh base.py"""
import sys, os, time; QUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, QUI); sys.dont_write_bytecode = True
import bpy; bpy.ops.wm.read_factory_settings(use_empty=True)
import numpy as np, corpo as C, corpi, ossa; from scolpire import *; from sarta import *
DOVE = os.path.normpath(os.path.join(QUI, '..', '..', 'modelli', 'pezzi')); os.makedirs(DOVE, exist_ok=True); t0 = time.time()
b, m1, te, m2 = C.fai_corpo(busto=5000, mani=950, testa=3600); s1, s2 = corpi.sottotuta(C.senza_testa); can = maglia('canottiera', s1, (0, -.2, .97), (.25, .2, 1.5), .005, 1500, True); cal = maglia('calzoncini', s2, (0, -.2, .64), (.25, .2, 1.03), .005, 1300, True)
P, N, Q, W, G = [], [], [], [], []; k = 0
for g, o in enumerate((b, m1, m2, te, can, cal)):
    p = punti(o.data); P.append(p); N.append(normali_di(o.data)); W += [('sotto' if g > 3 else 'pelle')]*len(p); G += [g]*len(p); t = []
    for f in o.data.polygons: v_ = [i + k for i in f.vertices]; t += [(v_[0], v_[i], v_[i + 1]) for i in range(1, len(v_) - 1)]
    Q += t; k += len(p)
P, N, Q, G = np.vstack(P), np.vstack(N), np.array(Q), np.array(G)
# La pelle sotto la canottiera non si vede mai: tolta, non può bucarla.
V = np.unique(np.sort(np.concatenate([Q[:, [0, 1]], Q[:, [1, 2]], Q[:, [2, 0]]]), axis=1), axis=0); sotto = unisci('sotto', [copia(can), copia(cal)]); via = coperti(sotto, P, N, V, .03, 0) & (G < 4); Q = Q[~via[Q].all(1)]; usati = np.unique(Q); nuovo = np.full(len(P), -1); nuovo[usati] = np.arange(len(usati)); P, N, G, Q = P[usati], N[usati], G[usati], nuovo[Q]
fuori_p, fuori_n = [], []
for i in range(len(corpi.FORME)):
    p, n = corpi.porta(i, P, N); fuori_p.append(p); fuori_n.append(n)
np.savez_compressed(os.path.join(DOVE, 'corpo.npz'), P=np.array(fuori_p), N=np.array(fuori_n), base_p=P, base_n=N, Q=Q, G=G)
print('corpo', len(P), 'punti', len(Q), 'triangoli', round(time.time() - t0, 1), 's')
