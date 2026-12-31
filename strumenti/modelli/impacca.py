"""Mette corpo e pezzi in file compatti per il gioco: gioco/Assets/Sumigassen/Modelli/Resources/Guardaroba/*.bytes, più l'elenco dei nomi in C#. Uso: blender.sh impacca.py"""
import sys, os, glob, struct; QUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, QUI); sys.dont_write_bytecode = True
import numpy as np, corpi, ossa
RAD = os.path.normpath(os.path.join(QUI, '..', '..')); DA = os.path.join(RAD, 'modelli', 'pezzi'); G = os.path.join(RAD, 'gioco', 'Assets', 'Sumigassen'); FUORI = os.path.join(G, 'Modelli', 'Resources', 'Guardaroba'); os.makedirs(FUORI, exist_ok=True)
RUOLI = ['pelle', 'sotto', 'primo', 'secondo', 'accento', 'scuro', 'chiaro', 'metallo', 'oro', 'cuoio', 'legno', 'paglia', 'pelo', 'osso', 'pietra', 'luce', 'capelli', 'verde', 'petalo', 'bianco', 'lucetta', 'pupilla', 'iride', 'iride2', 'ciglia', 'ciglio', 'bocca', 'lingua', 'segno', 'segno2', 'rossore', 'segno3', 'legnochiaro']
TIPI = ['espressioni', 'segni', 'capelli', 'cappello', 'armatura', 'spalle', 'guanti', 'gambali', 'stivali', 'mantello', 'armi', 'espressioni_legno', 'segni_legno', 'manichino']; M = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], float); GR = 12000.0
def pos(P): q = np.round(np.asarray(P) @ M.T*GR); assert np.abs(q).max() < 32767; return q.astype('<i2').tobytes()
def nor(N):
    N = np.array(N, float) @ M.T; vuote = np.linalg.norm(N, axis=1) < .5; N[vuote] = (0, 1, 0)   # un punto schiacciato può restare senza normale
    return np.clip(np.round(N*127), -127, 127).astype('i1').tobytes()
def pesi(J, W): w = np.round(np.asarray(W)/np.maximum(np.asarray(W).sum(1, keepdims=True), 1e-9)*255).astype(int); w[:, 0] += 255 - w.sum(1); return np.asarray(J).astype('u1').tobytes() + w.astype('u1').tobytes()
nomi = list(ossa.CENTRALI); padri = {n: q[2] for n, q in ossa.CENTRALI.items()}; dove = {n: np.array(q[0], float) for n, q in ossa.CENTRALI.items()}
for l, s in (('S', 1), ('D', -1)):
    for n, (t, c, p) in ossa.LATERALI.items(): k = f'{n}.{l}'; nomi.append(k); padri[k] = p if p in ossa.CENTRALI else f'{p}.{l}'; dove[k] = np.array(t, float)*[s, 1, 1]
ordine = []
while len(ordine) < len(nomi): ordine += [n for n in nomi if n not in ordine and (padri[n] is None or padri[n] in ordine)]
Z = np.load(os.path.join(DA, 'corpo.npz')); nb = len(Z['base_p'])
import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); BL = list(ossa.armatura('S').data.bones.keys()); giu = np.array([ordine.index(n) for n in BL])
w = ossa.pesi(Z['base_p']); A = np.stack([np.broadcast_to(w[n], nb) if n in w else np.zeros(nb) for n in ordine], 1); J = np.argsort(-A, axis=1)[:, :4]; W = np.take_along_axis(A, J, 1); W[W < .01] = 0
with open(os.path.join(FUORI, 'corpo.bytes'), 'wb') as f:
    f.write(struct.pack('<iiiii', 1, len(ordine), nb, len(Z['Q']), len(corpi.FORME)))
    for n in ordine: b = n.encode(); f.write(struct.pack('<bB', -1 if padri[n] is None else ordine.index(padri[n]), len(b)) + b + struct.pack('<3f', *(M @ dove[n])))
    f.write(np.where(Z['G'] > 3, 1, 0).astype('u1').tobytes() + pesi(J, W) + Z['Q'][:, [0, 2, 1]].astype('<u2').tobytes())
    for k in range(len(corpi.FORME)): f.write(struct.pack('<f', corpi.FORME[k].get('alto', 1)) + pos(Z['P'][k]) + nor(Z['N'][k]))
    f.write(struct.pack('<iii4f', *corpi.QUANTI, corpi.PASSO, *corpi.DA))
    for k in range(len(corpi.FORME)): f.write(np.round(corpi.griglia(k)*GR).astype('<i2').tobytes())
elenchi, tot = {}, {}
for t in TIPI:
    d = {}
    for q in sorted(glob.glob(os.path.join(DA, t + '_*.npz'))): d.update({k: v for k, v in np.load(q).items()})
    n = 0
    while f'{n}_P' in d: n += 1
    corpi_, off = [], 0; elenchi[t] = [str(d[f'{i}_nome']) for i in range(n)]; tr = []
    for i in range(n):
        g = lambda k: d[f'{i}_{k}']; r = np.array([RUOLI.index(m) for m in g('M')]) | (g('cima').astype(int) << 7); T = g('T')[:, [0, 2, 1]]; tr.append(len(T)); assert len(r) < 65535 and len(g('C')) == nb, (t, i)
        corpi_.append(struct.pack('<iiB', len(r), len(T), int(g('testa'))) + pos(g('P')) + nor(g('N')) + r.astype('u1').tobytes() + pesi(giu[g('J')], g('W')) + T.astype('<u2').tobytes() + np.packbits(g('C'), bitorder='little').tobytes())
    with open(os.path.join(FUORI, t + '.bytes'), 'wb') as f:
        f.write(struct.pack('<ii', 1, n)); o = 8 + 4*n
        for c in corpi_: f.write(struct.pack('<i', o)); o += len(c)
        for c in corpi_: f.write(c)
    tot[t] = (n, int(np.mean(tr)), max(tr), o//1024)
print('ruoli', RUOLI == RUOLI, tot, 'corpo KB', os.path.getsize(os.path.join(FUORI, 'corpo.bytes'))//1024)
s = lambda l: ', '.join('"' + x + '"' for x in l)
armi = s(elenchi['armi'])
righe = '\n'.join(f'            [Capo.{c}] = new[] {{ {s(elenchi[t])} }},' for c, t in zip(('Espressione', 'Segno', 'Capelli', 'Cappello', 'Armatura', 'Spalle', 'Guanti', 'Gambali', 'Stivali', 'Mantello'), TIPI))
open(os.path.join(G, 'Regole', 'Progressi', 'NomiDeiPezzi.cs'), 'w', encoding='utf-8', newline='\n').write(f'''using System.Collections.Generic;

namespace Sumi.Regole
{{
    // Scritto da strumenti/modelli/impacca.py: non modificarlo a mano, si perderebbe alla prossima costruzione.
    public static partial class Guardaroba
    {{
        static readonly string[] corporature = {{ {s([q['nome'] for q in corpi.FORME])} }};
        static readonly string[] armi = {{ {armi} }};
        static readonly Dictionary<Capo, string[]> nomi = new()
        {{
{righe}
        }};
    }}
}}
''')
