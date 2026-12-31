"""Guanti, bracciali, fasce. Si costruisce il sinistro e si copia."""
import numpy as np
from sarta import *
from sarta import _norm
from p_armatura import dal_ronin
import completo as R_
BR, MA = C._braccio(), C._mano(); BRM = unione(.01, MA, BR); D_, PA = np.array(D, float), np.array(PALMO, float); LATO = np.array([0, 1., 0])
LO, HI = POLSO - v(.24, .09, .07), POLSO + v(.13, .09, .26); MLO, MHI = POLSO + v(-.08, -.09, -.15), POLSO + v(.13, .07, .08)
def lungo_di(x, y, z): return (x - POLSO[0])*D[0] + (z - POLSO[2])*D[2]
def tratto_(f, da, a): return insieme(f, lambda x, y, z: np.maximum(da - lungo_di(x, y, z), lungo_di(x, y, z) - a), .0035)   # metri dal polso, verso le dita
def guanto(m='primo', q=.0032, da=-.03, a=.25, n=1100): return (m, maglia('guanto', tratto_(gonfio(BRM, q), da, a), tuple(MLO), tuple(MHI), .0027, n), {})
def manicotto(m, q, da, a, n=600): return (m, maglia('manicotto', tratto_(gonfio(BR, q), da, a), tuple(LO), tuple(HI), .0042, n), {})
def punto(l, q, r=.05): k = np.radians(q); return np.array(POLSO, float) + D_*l + (-PA*np.cos(k) + LATO*-np.sin(k))*r     # q=0 è il dorso
def giro(m, f, l, largo, spesso=.004): return (m, nastro('giro', f, [punto(l, q) for q in np.linspace(0, 360, 26)], largo, spesso, 0, 26, chiuso=True), {})
def riga(m, f, q, da, a, largo, spesso=.004, **k): return (m, nastro('riga', f, [punto(l, q) for l in np.linspace(da, a, 7)], largo, spesso, 0, 11, **k), {})
def spir(m, f, da, a, giri, largo, spesso=.003): t = np.linspace(0, 1, int(18*giri)); return (m, nastro('benda', f, [punto(da + (a - da)*k, 360*giri*k) for k in t], largo, spesso, 0, len(t)), {})
def dorso(f, l, s, alto=0): p = poggia(f, [np.array(POLSO, float) + D_*l + LATO*s - PA*.04], alto)[0]; return p, normali(f, p[None])[0]
NOCCHE_ = ((.079, -.0275), (.084, -.0092), (.082, .0092), (.076, .0268))
P_ = lambda *p: coppia(list(p))

def ronin(): return dal_ronin(R_.guanti_())
def mezzi(): g = gonfio(BR, .008); return P_(guanto('primo', .0034, -.035, .108, 900), giro('accento', gonfio(BRM, .0034), -.026, .014, .005), *[('metallo', sfera(dorso(gonfio(BRM, .0034), l, s)[0], .0062, 7), {}) for l, s in NOCCHE_])
def eleganti(): f = gonfio(BR, .0036); return P_(guanto('chiaro', .0030, -.05, .25, 1100), manicotto('chiaro', .0036, -.22, -.03, 520), giro('oro', f, -.215, .009, .004), *[('oro', sfera(poggia(f, [punto(l, 180)], .002)[0], .0048, 6), {}) for l in (-.06, -.085, -.11)])
def bende(): f = gonfio(BRM, .003); return P_(guanto('chiaro', .0028, -.02, .100, 760), spir('chiaro', gonfio(BR, .0035), -.19, .0, 6.5, .040), ('chiaro', griglia_telo(lambda u, t: punto(-.02 + .02*u*.5, 200, .034 + .10*t) + np.array([0, .02*np.sin(t*5), -.05*t*t]), 8, 3, .004), {'rigido': 'Avambraccio.S'}))
def boxe():
    a = (v(0, 1, 0), D, PALMO); f = unione(.022, ellisse(POLSO + D*.098 + PALMO*.010, (.060, .082, .056), a), ellisse(POLSO + D*.060 + v(0, -.044, 0) + PALMO*.006, (.024, .040, .024), a)); w = lambda P: {'Mano.S': np.ones(len(P))}
    return P_(('primo', maglia('guantone', f, tuple(POLSO + v(-.10, -.11, -.18)), tuple(POLSO + v(.16, .09, .09)), .0045, 900), {'w': w}), manicotto('chiaro', .013, -.075, .030, 380), giro('primo', gonfio(BR, .013), -.066, .016, .005))
def manopole():
    r = [guanto('scuro', .0030, -.03, .25, 1000)]; f = gonfio(MA, .005); pol = solido(POLSO - D*.105, POLSO + D*.020, av, [(0, .062, .068), (.5, .046, .052), (.85, .034, .042), (1, .036, .046)], tappo=.004); r.append(('metallo', maglia('campana', meno(pol, solido(POLSO - D*.12, POLSO - D*.05, av, [(0, .060, .066), (1, .038, .044)], tappo=.003), .002), tuple(LO), tuple(HI), .0042, 620), {}))
    for i, l in enumerate((.022, .046, .070)): r.append(('metallo', maglia('lama', insieme(tratto_(gonfio(MA, .008 + .001*i), l - .013, l + .015), lambda x, y, z: -((x - POLSO[0])*-PALMO[0] + (z - POLSO[2])*-PALMO[2]) + .002, .003), tuple(MLO), tuple(MHI), .0032, 260), {}))
    for (l, s) in NOCCHE_: b, n = dorso(MA, l + .012, s); r.append(('metallo', sfera(b, (.0105, .014, .008), 8, (LATO, D_, n)), {})); b, n = dorso(MA, l + .045, s*1.03, .002); r.append(('metallo', sfera(b, (.0090, .014, .006), 8, (LATO, D_, n)), {}))
    return coppia(r + [giro('oro', gonfio(pol, .0), -.098, .010, .005)])
def bracciali_oro(): f = gonfio(BR, .003); return P_(*[giro('oro', f, l, .016, .009) for l in (-.030, -.052, -.074)], giro('oro', f, -.170, .030, .008), ('accento', sfera(poggia(f, [punto(-.170, 0)], .008)[0], (.010, .010, .010), 8), {}))
def borchie(): f = gonfio(BR, .008); return P_(manicotto('scuro', .008, -.110, -.020, 520), *[('metallo', scheggia(b, b + n*.030, .011, 6, .2, .1), {}) for l in (-.040, -.065, -.090) for q in range(0, 360, 60) for b, n in [(lambda p: (p, normali(f, p[None])[0]))(poggia(f, [punto(l, q + (30 if l == -.065 else 0))], .002)[0])]])
def kote():
    f = gonfio(BR, .010); r = [manicotto('scuro', .006, -.235, .02, 560), guanto('scuro', .003, -.03, .105, 700)]
    for l0, l1, w_ in ((-.215, -.165, 70), (-.155, -.105, 70), (-.095, -.045, 70)): r.append(('primo', maglia('lamina', insieme(tratto_(f, l0, l1), lambda x, y, z: -((x - POLSO[0])*-PALMO[0] + (z - POLSO[2])*-PALMO[2]) + .004, .003), tuple(LO), tuple(HI), .0042, 240), {}))
    b, n = dorso(MA, .045, 0, .006); r.append(('primo', sfera(b, (.034, .040, .010), 12, (LATO, D_, n)), {})); r.append(('oro', sfera(b + n*.008, (.010, .010, .006), 8, (LATO, D_, n)), {})); return coppia(r + [giro('accento', gonfio(BR, .010), l, .008, .005) for l in (-.160, -.100, -.038)])
def artigli():
    r = [guanto('scuro', .0032, -.03, .105, 800), manicotto('primo', .010, -.150, -.025, 460), giro('metallo', gonfio(BR, .010), -.034, .014, .006)]; b0, n = dorso(MA, .050, 0, .007); r.append(('metallo', sfera(b0, (.040, .020, .009), 10, (LATO, D_, n)), {}))
    for s in (-.026, 0, .026): b = b0 + LATO*s; r.append(('metallo', tubo([b, b + D_*.08 + n*.014, b + D_*.175 - n*.010], lambda t: .0085*(1 - t)**.8 + .0006, 6, 9, piatto=1.4, verso=n), {'rigido': 'Mano.S'}))
    return coppia(r)
def perle(): f = gonfio(BR, .004); return P_(*[('legno' if i % 6 else 'accento', sfera(poggia(f, [punto(l + .006*np.sin(np.radians(q)), q)], .008)[0], .0105 if i % 6 else .013, 7), {}) for j, l in enumerate((-.022, -.046)) for i, q in enumerate(np.linspace(0, 360, 13)[:-1])], ('accento', tubo([poggia(f, [punto(-.02, 180)], .012)[0], punto(.01, 180, .05), punto(.03, 180, .052)], .004, 5), {}))
def muffole():
    a = (v(0, 1, 0), D, PALMO); f = unione(.020, ellisse(POLSO + D*.096 + PALMO*.008, (.050, .084, .036), a), capsula(POLSO + D*.030 + v(0, -.026, 0), POLSO + D*.080 + v(0, -.060, 0) + PALMO*.012, .021, .018)); w = lambda P: {n: q for n, q in pesi(P).items() if n.endswith('.S')}
    r = [('primo', maglia('muffola', f, tuple(POLSO + v(-.10, -.11, -.18)), tuple(POLSO + v(.16, .09, .09)), .0045, 800), {}), manicotto('primo', .010, -.05, .03, 260)]
    for i in range(12): q = i*30; b = poggia(gonfio(BR, .010), [punto(-.050, q)], .002)[0]; n = normali(BR, b[None])[0]; r.append(('pelo', ciocca('pelo', [b - D_*.018, b + n*.016, b + n*.014 + D_*.036], .036, .012, lambda _, n=n: n, 6), {}))
    return coppia(r)
def lavoro(): r = [guanto('cuoio', .0042, -.03, .25, 1100), manicotto('cuoio', .014, -.075, -.020, 420), giro('accento', gonfio(BR, .014), -.066, .012, .004)]; b, n = dorso(MA, .045, 0, .005); return coppia(r + [('accento', sfera(b, (.026, .028, .004), 10, (LATO, D_, n)), {})])
def cuoio(): f = gonfio(BR, .009); r = [manicotto('cuoio', .009, -.185, -.022, 640), giro('scuro', f, -.178, .010, .005), giro('scuro', f, -.030, .010, .005)]; return coppia(r + [('chiaro', nastro('laccio', f, [punto(l, 170), punto(l + .010, 190)], .005, .003, .001, 6), {}) for l in np.linspace(-.165, -.05, 6)] + [('chiaro', nastro('laccio', f, [punto(l + .010, 170), punto(l, 190)], .005, .003, .003, 6), {}) for l in np.linspace(-.165, -.05, 6)] + [('oro', nastro('ornamento', f, [punto(l, 28*np.sin((l + .165)*55)) for l in np.linspace(-.165, -.045, 14)], .007, .003, 0, 20), {})])
def catene():
    f = gonfio(BR, .006); r = [giro('metallo', gonfio(BR, .004), -.030, .034, .008), giro('metallo', gonfio(BR, .004), -.185, .026, .008)]; t = np.linspace(0, 1, 22); P = poggia(f, [punto(-.045 - .125*k, 360*2.0*k) for k in t], .006)
    for i in range(len(P) - 1): d = _norm(P[i + 1] - P[i]); n = normali(f, P[i:i + 1])[0]; u = _norm(np.cross(d, n)); w = u if i % 2 else n; m = (P[i] + P[i + 1])/2; r.append(('metallo', tubo([m + d*np.cos(a)*.0125 + w*np.sin(a)*.0075 for a in np.linspace(0, 2*np.pi, 9)[:-1]], .0024, 4, 10, chiuso=True), {}))
    return coppia(r)
def luminosi(): f, g = gonfio(BRM, .0034), gonfio(BR, .010); b, n = dorso(MA, .045, 0, .006); return P_(guanto('scuro', .0032, -.03, .25, 1100), manicotto('primo', .010, -.190, -.030, 600), giro('luce', g, -.045, .008), giro('luce', g, -.175, .008), riga('luce', g, 0, -.17, -.05, .009), ('luce', sfera(b, (.014, .014, .005), 10, (LATO, D_, n)), {}), *[('luce', nastro('linea', f, [dorso(f, l*.35 + .01, s*.4)[0], dorso(f, l, s)[0]], .0045, .002, .001, 8), {}) for l, s in NOCCHE_])
def ossa_():
    r = [guanto('scuro', .0030, -.03, .25, 1100), manicotto('scuro', .0045, -.22, -.02, 420)]; f = gonfio(BR, .006)
    for q in (-34, 34): r += [riga('osso', f, q, -.20, -.02, .017, .011, fine=lambda t: .75 + .5*abs(2*t - 1)**3)]
    for l, s in NOCCHE_:
        for a, b, w_ in ((.012, l - .008, .011), (l + .006, l + .032, .010), (l + .038, l + .058, .008)): p0, n = dorso(MA, a, s*(.55 + .45*min(1, a/l)), .004); p1, _ = dorso(MA, b, s*1.02, .004); r.append(('osso', sfera((p0 + p1)/2, (w_*.55, np.linalg.norm(p1 - p0)*.55, .005), 7, (LATO, D_, n)), {}))
    return coppia(r)
def cristalli():
    f = gonfio(BR, .003); r = [giro('primo', f, -.030, .020, .007), giro('primo', f, -.19, .020, .007)]; c = np.random.default_rng(3)
    for l, q, a in ((-.165, 0, .075), (-.14, 38, .06), (-.14, -38, .06), (-.115, 8, .072), (-.09, 42, .055), (-.09, -36, .058), (-.065, 0, .062), (-.17, 75, .045), (-.12, -78, .045)): b = poggia(f, [punto(l, q)], -.008)[0]; n = normali(f, b[None])[0]; r.append(('luce' if c.uniform() < .35 else 'primo', scheggia(b, b + _norm(n*.8 - D_*.65)*a, .016, 5, c.uniform(0, 1), .35), {}))
    return coppia(r)
def scaglie():
    f = gonfio(BR, .007); r = [manicotto('secondo', .007, -.20, -.015, 480), guanto('secondo', .003, -.03, .105, 700)]
    for j in range(6):
        for i in range(5): q = -90 + 45*i + (22 if j % 2 else 0); b = poggia(f, [punto(-.030 - .028*j, q)], .003)[0]; n = normali(f, b[None])[0]; y = _norm(-D_ + n*-.18); r.append(('primo', lastra([(-.015, -.012), (0, -.018), (.015, -.012), (.013, .012), (0, .028), (-.013, .012)], .006, b, _norm(np.cross(y, n)), y), {}))
    return coppia(r)
def nastri():
    f = gonfio(BR, .003); r = [spir('accento', f, -.19, -.02, 2.6, .020, .003), spir('primo', f, -.02, -.19, 2.6, .012, .004)]
    for k in (0, 1): r.append(('accento' if k else 'primo', griglia_telo(lambda u, t, k=k: punto(-.02 - .02*k, 150 + 60*k, .036) + np.array([.02*t, .03*np.sin(t*5 + k*2) + .02*t, -.20*t]) + LATO*u*(.010 + .004*t), 10, 3, .003), {'rigido': 'Avambraccio.S'}))
    return coppia(r)
def pizzo(): f = gonfio(BR, .004); r = [guanto('scuro', .0026, -.03, .108, 760), manicotto('scuro', .004, -.12, -.02, 360)]; return coppia(r + [('chiaro', scheggia_piatta(f, l, q), {}) for l in (-.118,) for q in range(0, 360, 36)] + [giro('chiaro', f, -.112, .010, .004), ('accento', sfera(dorso(BR, -.02, 0, .008)[0], (.012, .012, .010), 8), {}), giro('accento', gonfio(BR, .0035), -.02, .008, .004)])
def scheggia_piatta(f, l, q): b = poggia(f, [punto(l, q)], .004)[0]; n = normali(f, b[None])[0]; y = _norm(-D_ + n*.35); return sfera(b + y*.010, (.013, .018, .003), 8, (_norm(np.cross(y, n)), y, _norm(np.cross(np.cross(y, n), y))))
def scudetto(): f = gonfio(BR, .010); b = poggia(f, [punto(-.12, 0)], .012)[0]; n = normali(f, b[None])[0]; return P_(manicotto('cuoio', .009, -.18, -.04, 480), giro('scuro', gonfio(BR, .009), -.155, .016), giro('scuro', gonfio(BR, .009), -.075, .016), ('metallo', tornito(b - n*.002, b + n*.022, [(0, .02), (0, .080), (.3, .083), (.75, .050), (1, .0)], 22), {'rigido': 'Avambraccio.S'}), ('oro', tubo([b + n*.005 + (LATO*np.cos(a) + D_*np.sin(a))*.081 for a in np.linspace(0, 2*np.pi, 17)[:-1]], .0045, 5, 28, chiuso=True), {'rigido': 'Avambraccio.S'}), ('accento', sfera(b + n*.022, (.016, .016, .008), 10, (LATO, D_, n)), {'rigido': 'Avambraccio.S'}))
PEZZI = [(n, f, {}) for n, f in (('Bracciali del ronin', ronin), ('Mezzi guanti', mezzi), ('Guanti lunghi', eleganti), ('Mani bendate', bende), ('Guantoni', boxe), ('Manopole di ferro', manopole), ('Bracciali d\'oro', bracciali_oro), ('Polsini borchiati', borchie), ('Kote', kote), ('Artigli', artigli), ('Bracciale di perle', perle), ('Muffole', muffole), ('Guanti da lavoro', lavoro),
  ('Bracciali di cuoio', cuoio), ('Catene', catene), ('Guanti luminosi', luminosi), ('Mani d\'osso', ossa_), ('Bracciali di cristallo', cristalli), ('Scaglie', scaglie), ('Nastri', nastri), ('Guanti di pizzo', pizzo), ('Scudetti', scudetto))]
