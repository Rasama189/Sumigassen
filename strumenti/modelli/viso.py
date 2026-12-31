"""Espressioni e segni sul viso: figure piatte stese sulla testa."""
import numpy as np
from scolpire import *
from sarta import *
import corpo as C
E_, H_, M_ = .0405, 1.6335, 1.5785     # centro dell'occhio e altezza della bocca
_su = C.curva([(-.0215, .0015), (-.015, .0135), (-.003, .0195), (.010, .0180), (.019, .0105), (.0235, .0030)]); _giu = C.curva([(-.0215, .0005), (-.015, -.0095), (-.004, -.0155), (.008, -.0150), (.018, -.0070), (.0235, .0015)])
_ciglia = C.curva([(-.0235, .0010), (-.015, .0030), (-.003, .0042), (.010, .0050), (.020, .0060), (.0300, .0006)])

def nel_viso(X, Z): lim = np.interp(Z, [1.540, 1.555, 1.575, 1.60, 1.63, 1.70, 1.76], [.018, .036, .056, .068, .074, .077, .052]); return np.clip(X, -lim, lim)
def tratto(f, Q, largo, alto=.0014, n=16, fine=None):
    """Una pennellata sul viso lungo i punti (x, z). fine(t) dà lo spessore da 0 a 1."""
    q = filo(np.array([(x, 0, z) for x, z in Q], float), n) if len(Q) > 2 else np.linspace((Q[0][0], 0, Q[0][1]), (Q[1][0], 0, Q[1][1]), n); T = np.gradient(q, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); B = np.stack([-T[:, 2], T[:, 0]], 1); t = np.linspace(0, 1, n); g = np.array([(fine or (lambda k: np.sqrt(max(0, np.sin(k**.6*np.pi)))))(k) for k in t])*largo/2 + .00012
    X = np.concatenate([q[:, 0] + B[:, 0]*g*s for s in (-1, 0, 1)]); Z = np.concatenate([q[:, 2] + B[:, 1]*g*s for s in (-1, 0, 1)]); P = C.appoggia(f, nel_viso(X, Z), Z, alto); fa = [(r*n + i, r*n + i + 1, (r + 1)*n + i + 1, (r + 1)*n + i) for r in range(2) for i in range(n - 1)]; o = da_punti('tratto', P, fa); N = np.tile([0., -1., 0.], (len(P), 1)); facce_fuori(o.data, N); liscia(o.data, N); return o
def macchia(f, contorno, alto=.0014, anelli=3):
    """Una macchia piena: contorno di punti (x, z) visto dal centro."""
    c = np.array(contorno, float); m = c.mean(0); n = len(c); K = [m[None]] + [m + (c - m)*k for k in np.linspace(0, 1, anelli + 1)[1:]]; A = np.vstack(K); P = C.appoggia(f, nel_viso(A[:, 0], A[:, 1]), A[:, 1], alto); q = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)] + [(1 + a*n + i, 1 + (a + 1)*n + i, 1 + (a + 1)*n + (i + 1) % n, 1 + a*n + (i + 1) % n) for a in range(anelli - 1) for i in range(n)]
    o = da_punti('macchia', P, q); N = np.tile([0., -1., 0.], (len(P), 1)); facce_fuori(o.data, N); liscia(o.data, N); return o
def tondo(cx, cz, rx, rz=None, n=18): g = np.arange(n)*2*np.pi/n; return np.c_[cx + rx*np.cos(g), cz + (rz or rx)*np.sin(g)]

def occhio(f, s, apri=1.0, linea=None, sotto=None, iride=1.0, pupilla=1.0, luci=True, tipo='aperto', guarda=(0, 0), piega=0.0):
    r = []; X = lambda g: (lambda x: H_ + g(x*s - E_))
    if tipo in ('chiuso', 'felice', 'stretto'):
        if tipo == 'chiuso': r.append(('ciglia', tratto(f, [(s*(E_ + x), H_ + z) for x, z in ((-.022, .001), (-.010, -.0065), (.004, -.0085), (.016, -.005), (.027, .003))], .0046, .0026, 18, lambda t: .35 + .65*np.sin(min(1, t*1.25)*np.pi*.62)))); r += [('ciglia', tratto(f, [(s*(E_ + a), H_ + b), (s*(E_ + c), H_ + d)], .0022, .0026, 5, lambda t: 1 - t*.8)) for a, b, c, d in ((.012, -.007, .017, -.0125), (.020, -.003, .027, -.006))]
        elif tipo == 'felice': r.append(('ciglia', tratto(f, [(s*(E_ + x), H_ + z) for x, z in ((-.022, -.008), (-.012, .004), (.002, .0085), (.015, .003), (.025, -.008))], .0050, .0026, 18, lambda t: .45 + .55*np.sin(t*np.pi))))
        else: r += [('ciglia', tratto(f, [(s*(E_ + .024), H_ + .011), (s*(E_ + .004), H_ + .004), (s*(E_ - .018), H_ - .001)], .0050, .0026, 12, lambda t: .5 + .5*t)), ('ciglia', tratto(f, [(s*(E_ + .024), H_ - .013), (s*(E_ + .004), H_ - .006), (s*(E_ - .018), H_ - .001)], .0046, .0026, 12, lambda t: .5 + .5*t))]
        return r
    su = lambda x: np.minimum(_su(x)*apri, 9 if linea is None else np.minimum(9, linea[0] + linea[1]*x)); giu = lambda x: np.minimum(np.maximum(_giu(x)*min(1.1, apri), -9 if sotto is None else sotto), su(x) - .0004); xs = np.sort(s*(E_ + np.linspace(-.0215, .0235, 25)))
    def dentro(cx, cz, rx, rz, n=19):
        u = np.linspace(-1, 1, n)*rx*.9999 + cx; u = np.clip(u, -.0213, .0233); h = rz*np.sqrt(np.maximum(0, 1 - ((u - cx)/rx)**2)); tu, tg = np.minimum(cz + h, su(u)), np.maximum(cz - h, giu(u)); tu = np.maximum(tu, tg); ku, kg = (lambda x: np.interp(x, u, tu)), (lambda x: np.interp(x, u, tg)); return np.sort(s*(E_ + u)), X(ku), X(kg)
    gx, gz = guarda[0]*s, guarda[1]
    r.append(('bianco', C.fascia('bianco', f, xs, X(su), X(giu), .0006))); r.append(('iride2', C.fascia('iride2', f, *dentro(gx + .0005, gz + .0015, .0132*iride, .0178*iride), .0011))); r.append(('iride', C.fascia('iride', f, *dentro(gx + .0005, gz - .0028*iride, .0112*iride, .0118*iride), .0015)))
    if pupilla: r.append(('pupilla', C.fascia('pupilla', f, *dentro(gx + .0005, gz + .0025*iride, .0056*pupilla, .0085*pupilla), .0019)))
    if luci: r.append(('lucetta', C.fascia('luce', f, *dentro(gx + .0005 - .0048*s, gz + .0088*iride, .0040, .0050), .0024))); r.append(('lucetta', C.fascia('luce', f, *dentro(gx + .0005 + .0050*s, gz - .0075*iride, .0020, .0024, 9), .0024)))
    largo = np.sort(s*(E_ + np.linspace(-.0235, .0300, 27))); base = lambda x: su(np.clip(x, -.0215, .0235)) - .0006 - np.maximum(0, x - .0235)*(-.35 if linea is None else -linea[1]*.6) - np.maximum(0, -.0215 - x)*1.0
    r.append(('ciglia', C.fascia('ciglia', f, largo, X(lambda x: base(x) + _ciglia(x)), X(base), .0028, 4)))
    ig = lambda x: giu(np.clip(x, -.0215, .0235)) - .0012 + np.maximum(0, x - .0235)*.6; r.append(('ciglia', C.fascia('ciglia', f, np.sort(s*(E_ + np.linspace(.002, .0245, 13))), X(lambda x: ig(x) + .0004 + .0016*np.clip((x - .002)/.02, 0, 1)), X(ig), .0028, 3)))
    if piega: r.append(('ciglia', tratto(f, [(s*(E_ - .012), H_ - .021), (s*(E_ + .004), H_ - .0235), (s*(E_ + .018), H_ - .018)], .0016*piega, .0016, 10)))
    return r

def ciglio(f, s, alza=0.0, dentro=0.0, fuori=0.0, grosso=1.0, arco=0.0):
    x = [-.0235, -.012, .006, .0215, .0320]; z = [.0265, .0318, .0372, .0362, .0308]; k = lambda q: alza + (dentro*(1 - (q + .0235)/.0555) + fuori*((q + .0235)/.0555)) + arco*np.sin(np.clip((q + .0235)/.0555, 0, 1)*np.pi)
    g = np.array([.0025, .0028, .0024, .0014, .0003])*grosso; a, b = C.curva([(p, q + k(p) + h) for p, q, h in zip(x, z, g)]), C.curva([(p, q + k(p) - h) for p, q, h in zip(x, z, g)]); return ('ciglio', C.fascia('ciglio', f, np.sort(s*(E_ + np.linspace(-.0235, .0320, 21))), lambda t: H_ + a(t*s - E_), lambda t: H_ + b(t*s - E_), .0030, 4))

def bocca(f, tipo='linea', largo=.0165, c=0.0, storta=0.0, spessa=.0011, aperta=.010):
    r = []; xs = np.linspace(-largo, largo, 23); u = lambda x: x/largo; cur = lambda x: M_ + c*(u(x)**2 - .45) + storta*u(x)
    if tipo == 'linea': return [('bocca', C.fascia('bocca', f, xs, lambda x: cur(x) + spessa*(.35 + .65*(1 - u(x)**2)), lambda x: cur(x) - spessa*(.35 + .65*(1 - u(x)**2)), .0012, 3))]
    if tipo == 'gatto': return [('bocca', tratto(f, [(-.018, M_ + .003), (-.012, M_ - .003), (-.004, M_ - .002), (0, M_ + .0025), (.004, M_ - .002), (.012, M_ - .003), (.018, M_ + .003)], .0024, .0012, 26, lambda t: .6 + .4*np.sin(t*np.pi)))]
    if tipo == 'o': return [('bocca', macchia(f, tondo(0, M_ - .003, largo, aperta), .0012)), ('lingua', macchia(f, tondo(0, M_ - .003 - aperta*.45, largo*.6, aperta*.38), .0018))]
    su = lambda x: cur(x) + .0008; giu = lambda x: su(x) - aperta*np.sqrt(np.maximum(0, 1 - np.abs(u(x))**2.4)) - .0004
    r.append(('bocca', C.fascia('bocca', f, xs, lambda x: su(x) + .0010, lambda x: giu(x) - .0010, .0012, 5)))
    if tipo == 'denti':
        r.append(('bianco', C.fascia('denti', f, xs*.93, lambda x: su(x) - .0002, lambda x: giu(x) + .0002, .0017, 5))); meta = lambda x: (su(x) + giu(x))/2; r.append(('bocca', C.fascia('riga', f, xs*.90, lambda x: meta(x) + .0005, lambda x: meta(x) - .0005, .0022, 3))); r += [('bocca', tratto(f, [(x, su(x)), (x, giu(x))], .0009, .0022, 4, lambda t: 1)) for x in np.linspace(-.6, .6, 5)*largo]; return r
    denti = lambda x: np.maximum(giu(x), su(x) - aperta*.30); r.append(('bianco', C.fascia('denti', f, xs*.90, lambda x: su(x) - .0002, denti, .0017, 3)))
    lx = np.linspace(-.62, .62, 13)*largo; fondo = lambda x: giu(x) + .0002; r.append(('lingua', C.fascia('lingua', f, lx, lambda x: fondo(x) + aperta*.42*np.sqrt(np.maximum(0, 1 - (x/largo/.63)**2)), fondo, .0018, 3)))
    if tipo in ('zanne', 'zanna'): r += [('bianco', macchia(f, [(x - .0026, su(x) - .0004), (x + .0026, su(x) - .0004), (x + .0004, su(x) - aperta*.72), (x - .0004, su(x) - aperta*.72)], .0022, 2)) for x in ((-largo*.62, largo*.62) if tipo == 'zanne' else (largo*.55,))]
    if tipo == 'lingua': r += [('lingua', macchia(f, tondo(.004, giu(0) - .0015, .0068, .0095), .0026)), ('bocca', tratto(f, [(.004, giu(0) + .004), (.0042, giu(0) - .005)], .0010, .0031, 5))]
    return r

ESPRESSIONI = [
 ('Calmo', dict(), dict(), dict(c=.0008)),
 ('Sorriso gentile', dict(apri=.98), dict(alza=.002), dict(c=.0065, largo=.0180)),
 ('Concentrato', dict(linea=(.0135, .16)), dict(alza=-.003, dentro=-.004, fuori=.001, grosso=1.1), dict(c=-.0012, largo=.0140)),
 ('Furia', dict(linea=(.0095, .42), iride=.82, pupilla=.7), dict(alza=-.006, dentro=-.0085, fuori=.007, grosso=1.35), dict(tipo='denti', c=.001, largo=.0205, aperta=.0115)),
 ('Ghigno', dict(linea=(.0125, .14)), dict(alza=-.002, dentro=-.003, fuori=.003, grosso=1.1), dict(c=.0045, largo=.0175, storta=.0042, spessa=.0014)),
 ('Risata', dict(tipo='felice'), dict(alza=.004), dict(tipo='aperta', c=.0050, largo=.0205, aperta=.0165)),
 ('Occhi chiusi', dict(tipo='chiuso'), dict(alza=-.001), dict(c=.0025)),
 ('Annoiato', dict(linea=(.0058, 0)), dict(alza=.000, dentro=.001, fuori=-.003), dict(c=-.0030, largo=.0145)),
 ('Assonnato', dict(linea=(.0050, -.22), sotto=-.0105, piega=1), dict(alza=.003, dentro=.004, fuori=-.004), dict(tipo='o', largo=.0052, aperta=.0062)),
 ('Triste', dict(linea=(.0125, -.30)), dict(alza=.001, dentro=.0085, fuori=-.0045), dict(c=-.0060, largo=.0135)),
 ('Sorpreso', dict(apri=1.16, iride=.74, pupilla=.75), dict(alza=.0085, arco=.002), dict(tipo='o', largo=.0088, aperta=.0120)),
 ('Occhiolino', dict(), dict(alza=.001), dict(tipo='aperta', c=.0050, largo=.0165, aperta=.0085)),
 ('Zanna', dict(linea=(.0140, .20)), dict(alza=-.002, dentro=-.004, fuori=.004, grosso=1.15), dict(tipo='zanna', c=.0045, largo=.0185, aperta=.0095)),
 ('Broncio', dict(linea=(.0110, .10), guarda=(.004, 0)), dict(alza=-.002, dentro=-.004, fuori=.002), dict(c=-.0052, largo=.0095, spessa=.0014)),
 ('Folle', dict(apri=1.14, iride=.46, pupilla=.40, luci=False, piega=1.3), dict(alza=.004, dentro=-.005, fuori=.006, grosso=1.1), dict(tipo='denti', c=.0085, largo=.0265, aperta=.0110)),
 ('Vuoto', dict(linea=(.0125, 0), pupilla=0, luci=False), dict(alza=.001), dict(c=0, largo=.0125, spessa=.0009)),
 ('Linguaccia', dict(tipo='stretto'), dict(alza=.001, dentro=-.002, fuori=.002), dict(tipo='lingua', c=.0040, largo=.0165, aperta=.0080)),
 ('Denti stretti', dict(linea=(.0150, .22), sotto=-.0115), dict(alza=-.004, dentro=-.006, fuori=.003, grosso=1.2), dict(tipo='denti', c=-.0025, largo=.0180, aperta=.0085)),
 ('Sognante', dict(apri=1.08, iride=1.14, pupilla=1.25), dict(alza=.006, arco=.003, grosso=.8), dict(c=.0050, largo=.0120)),
 ('Micio', dict(apri=1.02, linea=(.0185, .10), iride=1.05, pupilla=.55), dict(alza=.002, fuori=.003), dict(tipo='gatto')),
 ('Diffidente', dict(linea=(.0062, .05), sotto=-.0090, guarda=(-.005, 0)), dict(alza=-.003, dentro=-.002, fuori=.000, grosso=1.1), dict(c=-.0015, largo=.0145, storta=-.0022)),
 ('Demone', dict(linea=(.0118, .34), iride=.95, pupilla=.45, luci=False, piega=1), dict(alza=-.004, dentro=-.007, fuori=.009, grosso=1.4), dict(tipo='zanne', c=.0075, largo=.0240, aperta=.0125))]

def espressione(i, f=None):
    f = f or C.testa; n, oc, ci, bo = ESPRESSIONI[i]; r = []
    for s in (1, -1):
        o = dict(oc)
        if n == 'Occhiolino' and s < 0: o = dict(tipo='felice')
        r += occhio(f, s, **o); c = dict(ci)
        if n == 'Diffidente' and s > 0: c['alza'] = .0055
        if n == 'Ghigno' and s < 0: c['alza'] = .0030
        r.append(ciglio(f, s, **c))
    r += bocca(f, **bo)
    if n in ('Risata', 'Sognante', 'Linguaccia', 'Micio'): r += [('rossore', macchia(f, tondo(s*.056, 1.597, .0115, .0058), .0008)) for s in (1, -1)]
    return [(m, o, TESTA) for m, o in r]

# ---------- segni ----------
def _due(f, Q, largo, **k): return [tratto(f, [(s*x, z) for x, z in Q], largo, **k) for s in (1, -1)]
_dritto = lambda t: 1.0
_punta = lambda t: 1 - t
def _baffi(f):
    r = []
    for s in (1, -1): r.append(('capelli', tubo([C.appoggia(f, [s*x], [z], .002)[0] for x, z in ((.001, 1.5935), (.010, 1.5925), (.021, 1.5880), (.030, 1.5905))], lambda t: .0048*(1 - t)**.6 + .0006, 7, 12)))
    return r
def _barba(f, lunga=0.0):
    g = insieme(gonfio(C.testa_liscia, .0048), lambda x, y, z: np.maximum(np.maximum(z - (1.5700 + .55*np.maximum(np.abs(x) - .018, 0) + 14*np.maximum(np.abs(x) - .052, 0)**1.5), y + .012), -(np.sqrt((x/.0185)**2 + ((z - 1.5800)/.0085)**2) - 1)*.008), .003); r = [('capelli', maglia('barba', g, (0, -.12, 1.52), (.10, .02, 1.66), .0032, 900, True))]
    for x, q in ((0, 1), (.016, .85), (-.016, .85), (.030, .6), (-.030, .6)): r.append(('capelli', ciocca('punta', [(x, -.062, 1.556), (x*1.05, -.074, 1.540), (x*.8, -.072 - lunga*.1, 1.532 - .008*q - lunga*q)], .024 + lunga*.1, .009, lambda p: np.array([p[0]*3, -1., -.2])/np.linalg.norm([p[0]*3, -1, -.2]), 8)))
    return r
def _occhiali(f, tondi=True):
    r = []; y = -.104
    for s in (1, -1): r.append(('scuro' if tondi else 'accento', tubo([(s*E_ + .0265*np.cos(a), y + .010*np.abs(np.cos(a)*(1 if np.cos(a)*s > 0 else .2)), H_ - .001 + (.0245 if tondi else .0185)*np.sin(a)*(1 if tondi or np.sin(a) < 0 else .8)) for a in np.linspace(0, 2*np.pi, 17)[:-1]], .0017, 5, 26, chiuso=True))); r.append(('scuro' if tondi else 'accento', tubo([(s*(E_ + .0265), y + .010, H_ + .003), (s*.084, -.055, H_ + .008), (s*.092, -.004, H_ + .012)], .0016, 5)))
    r.append(('scuro' if tondi else 'accento', tubo([(-E_ + .0265, y, H_ + .002), (0, y - .003, H_ + .006), (E_ - .0265, y, H_ + .002)], .0016, 5))); return r
def _benda(f):
    g = gonfio(C.testa_liscia, .004); r = [('scuro', macchia(C.testa_liscia, [(E_ - .024, H_ + .018), (E_, H_ + .023), (E_ + .025, H_ + .016), (E_ + .027, H_ - .004), (E_ + .012, H_ - .022), (E_ - .006, H_ - .024), (E_ - .021, H_ - .010)], .0085))]; r.append(('scuro', nastro('laccio', C.testa_liscia, [(E_ - .02, -.10, H_ + .014), (0, -.10, H_ + .032), (-.06, -.08, H_ + .055), (-.095, .01, H_ + .055), (-.05, .11, H_ + .03), (.05, .11, H_ + .005), (.095, .02, H_ - .001), (.075, -.06, H_), (E_ + .022, -.09, H_ + .004)], .007, .003, .006, 60))); return r
def _stella(cx, cz, r, k=.42, n=5): a = np.arange(2*n)*np.pi/n + np.pi/2; q = np.where(np.arange(2*n) % 2 == 0, r, r*k); return np.c_[cx + q*np.cos(a), cz + q*np.sin(a)]

SEGNI = [
 ('Due pennellate', lambda f: [('segno', tratto(f, [(.030, 1.602), (.066, 1.612)], .0036)), ('segno', tratto(f, [(.034, 1.592), (.060, 1.600)], .0026))]),
 ('Cicatrice sull\'occhio', lambda f: [('segno2', tratto(f, [(.050, 1.690), (.044, 1.655), (.040, 1.622), (.046, 1.592)], .0042, .0034, 22))] + [('segno2', tratto(f, [(.045 + d - .006, z + .002), (.045 + d + .006, z - .002)], .0022, .0035, 6)) for d, z in ((.003, 1.676), (-.004, 1.612), (-.002, 1.603))]),
 ('Strisce di guerra', lambda f: [('segno2', o) for z in (1.609, 1.598, 1.587) for o in _due(f, [(.036, z), (.072, z + .006)], .0062, fine=lambda t: 1 - .55*t)]),
 ('Baffi di gatto', lambda f: [('segno', o) for a, b in ((1.606, 1.614), (1.596, 1.597), (1.586, 1.580)) for o in _due(f, [(.034, a), (.074, b)], .0026)]),
 ('Terzo occhio', lambda f: [('segno', macchia(f, [(0, 1.708), (.0075, 1.696), (.0095, 1.686), (.0075, 1.676), (0, 1.664), (-.0075, 1.676), (-.0095, 1.686), (-.0075, 1.696)], .0012)), ('iride', macchia(f, tondo(0, 1.686, .0062, .0095), .0018)), ('pupilla', macchia(f, tondo(0, 1.686, .0022, .0070, 10), .0024))]),
 ('Lacrime nere', lambda f: [('segno', o) for o in _due(f, [(.040, 1.615), (.042, 1.596), (.040, 1.570)], .0056, fine=lambda t: .4 + .6*t if t < .8 else (1 - t)*4)]),
 ('Stella', lambda f: [('segno2', macchia(f, _stella(.056, 1.600, .0125), .0014))]),
 ('Maschera kabuki', lambda f: [('segno2', o) for Q, l in (([(.018, 1.662), (.030, 1.676), (.058, 1.690), (.074, 1.712)], .0082), ([(.024, 1.612), (.044, 1.604), (.066, 1.620), (.080, 1.650)], .0078), ([(.012, 1.590), (.026, 1.572), (.034, 1.556)], .0062)) for o in _due(f, Q, l, fine=lambda t: 1 - .75*t)]),
 ('Fulmine', lambda f: [('segno2', o) for s in (1,) for o in [macchia(f, [(.058, 1.622), (.046, 1.603), (.053, 1.603), (.047, 1.582), (.064, 1.608), (.056, 1.608), (.066, 1.622)], .0014, 4)]]),
 ('Lentiggini', lambda f: [('rossore', macchia(f, tondo(x, z, .0019, n=8), .0012, 1)) for x, z in ((.022, 1.608), (.031, 1.603), (.040, 1.608), (.049, 1.602), (.036, 1.596), (.027, 1.597), (.058, 1.607), (-.022, 1.608), (-.031, 1.603), (-.040, 1.608), (-.049, 1.602), (-.036, 1.596), (-.027, 1.597), (-.058, 1.607), (.008, 1.612), (-.006, 1.609))]),
 ('Guance rosse', lambda f: [('rossore', macchia(f, tondo(s*.054, 1.598, .0140, .0072), .0010)) for s in (1, -1)] + [('segno2', tratto(f, [(s*(.050 + d), 1.602), (s*(.046 + d), 1.594)], .0018, .0016, 5, _dritto)) for s in (1, -1) for d in (0, .007, .014)]),
 ('Cerotto', lambda f: [('segno3', tratto(f, [(-.020, 1.616), (0, 1.6195), (.020, 1.616)], .0115, .0024, 14, _dritto)), ('rossore', tratto(f, [(-.006, 1.6190), (.006, 1.6190)], .0110, .0030, 6, _dritto))]),
 ('Fascia di china', lambda f: [('segno', tratto(f, [(-.082, 1.640), (-.04, 1.636), (0, 1.636), (.04, 1.636), (.082, 1.640)], .040, .0004, 40, _dritto))]),
 ('Luna sulla fronte', lambda f: [('oro', macchia(f, np.vstack([np.c_[.0135*np.cos(a), 1.690 + .0135*np.sin(a)] for a in [np.linspace(np.pi*.98, np.pi*2.02, 13)]] + [np.c_[.0115*np.cos(a), 1.6925 + .0085*np.sin(a)] for a in [np.linspace(np.pi*2, np.pi, 11)]]), .0014, 3))]),
 ('Metà nell\'ombra', lambda f: [('segno', C.fascia('ombra', f, np.linspace(.002, .070, 24), lambda x: 1.742 - 9*x*x + .004*np.sin(x*260), lambda x: np.interp(x, [0, .016, .030, .046, .060, .070], [1.5520, 1.5560, 1.566, 1.586, 1.612, 1.632]), .0004, 26))]),
 ('Baffi', lambda f: _baffi(f)),
 ('Barba corta', lambda f: _barba(f)),
 ('Barba lunga', lambda f: _barba(f, .075) + _baffi(f)),
 ('Occhiali tondi', lambda f: _occhiali(f)),
 ('Occhiali da maestro', lambda f: _occhiali(f, False)),
 ('Benda sull\'occhio', lambda f: _benda(f)),
 ('Crepe', lambda f: [('segno', tratto(f, Q, l, .0014, 14, _punta)) for Q, l in (([(-.080, 1.660), (-.062, 1.648), (-.056, 1.625), (-.038, 1.612), (-.030, 1.590)], .0036), ([(-.062, 1.648), (-.050, 1.655), (-.044, 1.668)], .0022), ([(-.056, 1.625), (-.066, 1.606), (-.060, 1.588)], .0024), ([(-.02, 1.742), (-.026, 1.715), (-.014, 1.700), (-.020, 1.682)], .0030), ([(-.026, 1.715), (-.042, 1.704)], .0020))])]
def segno(i, f=None): f = f or C.testa; return [(m, o, TESTA) for m, o in SEGNI[i][1](f)]
