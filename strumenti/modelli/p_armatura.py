"""Quello che si porta sul busto: giacche, corazze, tuniche, cappotti."""
import numpy as np
from sarta import *
from sarta import _norm
import completo as R_
K_ = dict(indaco='primo', carta='chiaro', inchiostro='scuro', vermiglio='accento', lacca='metallo', oro='oro', paglia='paglia', pantaloni='secondo', cuoio='cuoio', acciaio='metallo')
def dal_ronin(p): return [(K_.get(m, m), o, k) for m, o, k in p]
_brac = C._braccio(); DENTRO = R_._dentro_falde; G = {'gonna': .05}

# ---------- stoffe di base ----------
def tronco(q=.013, z0=.985, z1=None): f = insieme(gonfio(unione(.03, C.busto, C.gamba), q), piano((0, 0, z0), (0, 0, -1)), .004); return f if z1 is None else insieme(f, piano((0, 0, z1), (0, 0, 1)), .004)
def aderente(q, fine=.52): return insieme(gonfio(_brac, q), piano(SPALLA + D*fine, D), .003)       # manica stretta lunga 'fine' metri
def larga(sez, fino=GOMITO, vuota=.10):
    f = solido(SPALLA, fino, av, sez, tappo=.006, piega=lambda a, t: 1 + .030*np.sin(a*7)*np.clip(t*1.4 - .3, 0, 1)); L = float(np.linalg.norm(fino - SPALLA)); t1, a1, b1 = sez[-1][:3]; d = norma(fino - SPALLA); e = SPALLA + d*(L*t1)
    return f, solido(e - d*vuota, e + d*.05, av, [(0, a1*.60, b1*.58), (vuota/(vuota + .05), a1 - .011, b1 - .014), (1, a1 + .001, b1 - .002)], tappo=.003)
def V(basso, k=2.55): return lambda x, y, z: np.maximum((basso + np.abs(x)*k - z)/np.sqrt(1 + k*k), y - .035)
collo_tondo = ellisse((0, .010, 1.53), (.072, .075, .085)); collo_largo = ellisse((0, -.02, 1.53), (.098, .11, .105))
def colletto(z0=1.435, z1=1.520, r=.060, largo=.010, apre=0.0):
    f = solido((0, .012, z0), (0, .004, z1), av, [(0, r + .020, r + .022), (.35, r + .004, r + .008), (1, r, r + .004)], tappo=.003); f = meno(f, solido((0, .012, z0 - .02), (0, .004, z1 + .02), av, [(0, r + .012, r + .014), (.4, r - .003, r + .001), (1, r - .007, r - .003)], tappo=.002), .002)
    return meno(f, lambda x, y, z: np.maximum(np.abs(x) - apre*(z - z0)/(z1 - z0) - .002, y), .002) if apre else f
def abito(busto, maniche=None, scolli=(collo_tondo,), n=3600, m='primo', nome='abito', passo=.005):
    f = busto
    if maniche is not None:
        s, buco = maniche if isinstance(maniche, tuple) else (maniche, None); f = unione(.045, f, specchio(s)); f = meno(f, specchio(buco), .003) if buco else f
    for q in scolli: f = meno(f, q, .003)
    f = insieme(f, piano((0, 0, 1.480), (0, 0, 1)), .003)
    return (m, maglia(nome, f, (0, -.24, .90), (.56, .24, 1.56), passo, n, True), {}), f
def camicia(m='chiaro', q=.007): return (m, maglia('camicia', insieme(insieme(gonfio(C.senza_testa, q), piano((0, 0, 1.18), (0, 0, -1)), .002), ellisse((0, -.06, 1.36), (.105, .11, .15)), .002), (0, -.2, 1.16), (.15, .1, 1.52), .005, 600, True), {})
def incrocio(f, m='chiaro', largo=.030, basso=1.276, alto=.001):
    r = []
    for s in (1, -1): r.append((m, nastro('colletto', f, [(0.0, .075, 1.462), (.050*s, .055, 1.462), (.074*s, .0, 1.445), (.064*s, -.070, 1.398), (.030*s, -.100, 1.320), (-.012*s, -.105, basso)], largo, .006, alto + (.0015 if s < 0 else 0), 30), {}))
    return r
def cintura(z, meta, m='accento', q=.026, n=700): f = gonfio(unione(.05, C.busto, C.gamba), q); return (m, maglia('fascia', insieme(f, lambda x, y, zz: np.abs(zz - z) - meta, .003), (0, -.2, z - meta - .02), (.24, .2, z + meta + .02), .005, n, True), {}), f
def giro(f, z, largo, m='oro', spesso=.004, **k): return (m, anello(f, z, largo, spesso, 0, 40, **k), {})
def gonne(pezzi, m='primo', **k): return [(m, o, G) for a0, a1, f in pezzi for o in telo(DENTRO, a0, a1, 1.015, f, **k)]
def bottoni(f, punti_, r=.0075, m='oro'): return [(m, sfera(C.appoggia(f, [x], [z], .003)[0], (r, r*.6, r), 8), {}) for x, z in punti_]
def corda(f, Q, largo=.012, m='cuoio', spesso=.005, n=36, alto=0): return (m, nastro('cinghia', f, Q, largo, spesso, alto, n), {})
def fibbia(f, x, z, l=.018, m='oro'): c = C.appoggia(f, [x], [z], .006)[0]; return (m, tubo([c + np.array(q) for q in ((-l, 0, -l*.8), (l, 0, -l*.8), (l, 0, l*.8), (-l, 0, l*.8))], .0034, 5, 18, chiuso=True), {})
def piastra(f, taglio, n=1500, m='metallo', box=((0, -.24, .95), (.26, .24, 1.50)), passo=.0045): return (m, maglia('piastra', insieme(f, taglio, .004), *box, passo, n, True), {})

# ---------- i pezzi ----------
def ronin(): return dal_ronin(R_.armatura_())
def kimono():
    a, f = abito(tronco(.015), larga([(-.05, .066, .068), (.12, .070, .072), (.35, .070, .084), (.7, .072, .120), (.96, .074, .165)], POLSO, .16), (V(1.262), collo_tondo), 3600); r = [a, camicia()] + incrocio(f, 'chiaro', .034, 1.250)
    c, g = cintura(1.085, .075, 'accento', .024, 900); r += [c, giro(g, 1.085, .016, 'oro'), giro(g, 1.150, .006, 'chiaro'), giro(g, 1.020, .006, 'chiaro')]; r += [('accento', scatola_o((0, .150, 1.10), (.058, .026, .052)), {}), ('oro', scatola_o((0, .156, 1.10), (.014, .026, .055)), {})]
    return r + gonne(((4, 128, .40), (132, 228, .40), (232, 368, .40)), 'primo', colonne=17, pieghe=.007, bordo=10)
def scatola_o(c, m, t=.010, assi=None): d = np.array(m)*1.25 + .01; return maglia('scatola', scatola(c, m, t, assi), tuple(np.array(c) - np.max(d) if assi is not None else np.array(c) - d), tuple(np.array(c) + np.max(d) if assi is not None else np.array(c) + d), .005, 260)
def gi():
    a, f = abito(tronco(.015), larga([(-.05, .060, .062), (.3, .070, .072), (.95, .084, .090)]), (V(1.180, 3.2), collo_tondo), 3300, 'chiaro'); r = [a] + incrocio(f, 'chiaro', .036, 1.150); c, g = cintura(1.030, .020, 'scuro', .024, 500); r.append(c); r.append(('scuro', sfera((0, -.125, 1.030), (.022, .014, .017), 8), {}))
    r += [('scuro', nastro('capo', gonfio(g, .002), [(0, -.14, 1.03), (.028*s, -.145, .985), (.040*s, -.15, .920)], .026, .005, .002, 10), {}) for s in (1, -1)]; r += [('primo', nastro('bordo', f, [(.115*s, -.1, 1.44 - .01), (.1*s, -.12, 1.36), (.088*s, -.12, 1.25)], .010, .003, 0, 14), {}) for s in (1, -1)]
    return r + gonne(((14, 86, .87), (94, 176, .87), (184, 266, .87), (274, 346, .87)), 'chiaro', righe=6)
def monaco():
    f = tronco(.016); obl = lambda x, y, z: (z - (1.395 + x*1.35))/1.68; v1 = insieme(f, obl, .004); r = [('primo', maglia('veste', v1, (-.24, -.24, .95), (.24, .24, 1.50), .005, 2300), {})]
    r.append(('accento', nastro('bordo', f, [(np.sin(a)*.2, -np.cos(a)*.16, 1.385 + np.clip(np.sin(a), -1, 1)*.155*1.02) for a in np.radians(np.linspace(0, 360, 48))], .022, .005, 0, 48, True), {})); c, g = cintura(1.040, .026, 'accento', .026, 500); r.append(c)
    r += [('legno', sfera(p, .0155, 8), {}) for p in poggia(gonfio(f, .004), [(np.sin(a)*.105, -.10*np.cos(a)*1.2, 1.435 - .20*max(0, np.cos(a))**1.2) for a in np.linspace(0, 2*np.pi, 23)[:-1]], .012)]
    return r + gonne(((10, 175, .36), (185, 350, .36)), 'primo', colonne=17, pieghe=.012) 
def samurai():
    a, _ = abito(tronco(.010), aderente(.010, .235), (collo_tondo,), 2300, 'scuro'); r = [a]; f = gonfio(unione(.05, C.busto), .026)
    for i in range(6): z = 1.080 + .043*i; q = gonfio(f, -.0010*i); r.append(('primo', maglia('lamina', insieme(insieme(q, lambda x, y, zz, z=z: np.abs(zz - z) - .0205, .003), lambda x, y, zz: np.abs(x) - (.30 if z < 1.27 else .112), .004), (0, -.2, z - .03), (.24, .2, z + .03), .005, 420, True), {})); r.append(giro(q, z + .015, .007, 'accento', .004) if z < 1.27 else ('accento', nastro('laccio', q, [(x, -.14, z + .015) for x in np.linspace(-.10, .10, 8)], .007, .004, 0, 14), {}))
    for s in (1, -1): r += [corda(gonfio(C.busto, .022), [(.082*s, -.10, 1.33), (.092*s, -.06, 1.42), (.090*s, .03, 1.45), (.085*s, .09, 1.36)], .036, 'primo', .007, 18), fibbia(f, .086*s, 1.325, .011)]
    r += [('oro', sfera((0, -.128, 1.250), (.026, .008, .026), 12), {})]
    for a0 in range(-28, 332, 60):
        for j in range(3): r += [('primo', o, G) for o in telo(DENTRO, a0 + 3, a0 + 53, 1.030 - .080*j, .955 - .080*j, 3, 7, .010, 0, stacco=.012 + .004*j, tondo=0, spesso=.007)]
    c, g = cintura(1.045, .018, 'accento', .034, 420); return r + [c]
def piastre():
    a, _ = abito(tronco(.010), aderente(.010, .30), (collo_tondo,), 2200, 'scuro'); f = unione(.05, gonfio(C.busto, .024), specchio(ellisse((.050, -.075, 1.300), (.085, .050, .085)), .02)); f = unione(.012, f, capsula((0, -.135, 1.36), (0, -.118, 1.14), .010)); f = meno(f, collo_largo, .006)
    r = [a, piastra(f, lambda x, y, z: np.maximum(1.105 - z, z - (1.455 - 1.0*np.maximum(np.abs(x) - .085, 0)*3)), 2300)]; r += [giro(f, 1.112, .014), ('oro', nastro('filo', f, [(np.sin(q)*.115, -.13*np.cos(q), 1.425 - .055*max(0, np.cos(q))) for q in np.linspace(-1.5, 1.5, 24)], .010, .005, 0, 30), {})]
    for i in range(3): q = gonfio(unione(.05, C.busto, C.gamba), .026 + .007*i); r.append(piastra(q, lambda x, y, z, i=i: np.abs(z - (1.082 - .042*i)) - .025, 620, box=((0, -.2, .92), (.25, .2, 1.13)))); r.append(giro(q, 1.064 - .042*i, .006, 'oro', .003))
    r += [('metallo', o, G) for s in (1, -1) for o in telo(DENTRO, 40*s - 28, 40*s + 28, .985, .800, 6, 9, .006, 0, stacco=.016, tondo=.045, spesso=.009)]; r.append(('metallo', maglia('gorgiera', colletto(1.425, 1.500, .066), (0, -.12, 1.40), (.12, .13, 1.52), .0045, 500, True), {})); return r
def maglia_ferro():
    a, f = abito(tronco(.012), larga([(-.05, .056, .058), (.5, .058, .060), (1.0, .064, .068)]), (collo_tondo,), 2300, 'metallo'); r = [a]; r += [('metallo', o, G) for o in telo(DENTRO, 0, 360, 1.01, .76, 8, 33, .003, .004, 1.0, tondo=0)]; r += [('scuro', o, G) for o in telo(DENTRO, 0, 360, .772, .757, 2, 33, .001, 0, stacco=.010, tondo=0)]
    g = gonfio(f, .008); t = insieme(insieme(g, lambda x, y, z: np.abs(x) - .098, .003), piano((0, 0, 1.0), (0, 0, -1)), .003); t = meno(t, meno(collo_largo, lambda x, y, z: x*0 + 1), .003); r.append(('primo', maglia('tabarro', t, (0, -.24, .98), (.13, .24, 1.50), .005, 1300, True), {}))
    r += [('primo', o, G) for a0 in (0, 180) for o in telo(DENTRO, a0 - 40, a0 + 40, 1.02, .56, 10, 9, .003, .006, stacco=.024)]; r += [('accento', macchia_su(g, [(0, 1.37), (.018, 1.31), (.062, 1.292), (.018, 1.274), (0, 1.20), (-.018, 1.274), (-.062, 1.292), (-.018, 1.31)]), {})]
    c, k = cintura(1.030, .017, 'cuoio', .030, 420); return r + [c, fibbia(k, 0, 1.030, .020)]
def macchia_su(f, c, alto=.0025, anelli=4):
    c = np.array(c, float); n0 = len(c); c = np.vstack([c[i] + (c[(i + 1) % n0] - c[i])*k for i in range(n0) for k in (0, .5)]); m = c.mean(0); n = len(c); A = np.vstack([m[None]] + [m + (c - m)*k for k in np.linspace(0, 1, anelli + 1)[1:]]); P = np.stack([A[:, 0], np.full(len(A), -.20), A[:, 1]], 1); y = np.full(len(A), -.30)
    for _ in range(70): y = y + np.clip(f(A[:, 0], y, A[:, 1]) - alto, -.02, .02)*.8
    P[:, 1] = y; q = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)] + [(1 + a*n + i, 1 + (a + 1)*n + i, 1 + (a + 1)*n + (i + 1) % n, 1 + a*n + (i + 1) % n) for a in range(anelli - 1) for i in range(n)]; o = da_punti('macchia', P, q); N = normali(f, P); facce_fuori(o.data, N); liscia(o.data, N); return o
def _risvolti(f, basso, m, largo=.040): return [(m, nastro('risvolto', f, [(.030*s, .070, 1.472), (.060*s, .040, 1.468), (.076*s, -.030, 1.440), (.070*s, -.085, 1.385), (.050*s, -.115, 1.320), (.026*s, -.12, basso + .04), (.012*s, -.12, basso)], largo, .008, .001, 28, fine=lambda t: min(1, .85 + t) if t < .55 else max(.05, 1 - (t - .55)*2.0)), {}) for s in (1, -1)]
def cappotto():
    aperto = lambda x, y, z: np.maximum(np.abs(x) - (.012 + .06*np.clip(1.10 - z, 0, 1) + .9*np.maximum(z - 1.22, 0)*.55), y); a, f = abito(tronco(.020), larga([(-.05, .066, .068), (.12, .070, .072), (.4, .064, .068), (.98, .054, .058)], POLSO, .05), (aperto, collo_tondo), 3600, 'primo'); r = [a, camicia('chiaro', .009)] + _risvolti(f, 1.16, 'secondo')
    c, g = cintura(1.052, .020, 'cuoio', .028, 420); r += [c, fibbia(g, 0, 1.052, .022)]; r += [('primo', o, G) for a0, a1 in ((14, 172), (188, 346)) for o in telo(DENTRO, a0, a1, 1.02, .30, 13, 17, .0045, .012, 1.3, stacco=.012)]; r += bottoni(f, [(.052, 1.17), (.052, 1.115), (-.052, 1.17), (-.052, 1.115)]); return r + [('scuro', maglia('sotto', insieme(insieme(tronco(.008), C.busto if False else ellisse((0, -.06, 1.15), (.07, .12, .17)), .003), piano((0, 0, 1.0), (0, 0, -1)), .002), (0, -.2, .98), (.10, .1, 1.34), .006, 400, True), {})]
def giubbotto():
    zip_ = lambda x, y, z: np.maximum(np.abs(x) - (.006 + .70*np.maximum(z - 1.26, 0)), y); a, f = abito(tronco(.021, 1.06), larga([(-.05, .066, .070), (.12, .071, .074), (.5, .068, .072), (.90, .054, .058)], POLSO, .04), (zip_, collo_tondo), 3300, 'primo'); r = [a, camicia('chiaro', .010)]
    pelo = solido((0, .014, 1.425), (0, .004, 1.505), av, [(0, .082, .086), (.5, .108, .110), (1, .084, .086)], tappo=.02, piega=lambda q, t: 1 + .05*np.sin(q*13) + .03*np.sin(q*29 + t*9)); pelo = meno(pelo, unione(.02, solido((0, .0, 1.38), (0, 0, 1.54), av, [(0, .050, .054), (1, .070, .078)], tappo=.004), ellisse((0, -.11, 1.46), (.034, .07, .08))), .006); r.append(('pelo', maglia('pelo', pelo, (0, -.13, 1.39), (.13, .14, 1.53), .0048, 900, True), {}))
    k = gonfio(unione(.05, C.busto, C.gamba), .024); r.append(('scuro', maglia('fondo', insieme(k, lambda x, y, z: np.abs(z - 1.062) - .024, .004), (0, -.2, 1.02), (.23, .2, 1.10), .005, 460, True), {})); r += coppia([('scuro', giro_braccio(gonfio(C.braccio, .017), 1.62, .030, .006), {})]); r.append(('metallo', nastro('lampo', f, [(.010, -.12, 1.26), (.010, -.13, 1.16), (.010, -.12, 1.09)], .008, .004, 0, 12), {}))
    return r + [('accento', nastro('riga', f, [(s*.10, -.12, 1.35), (s*.105, -.12, 1.25), (s*.10, -.12, 1.10)], .014, .003, 0, 16), {}) for s in (1, -1)]
def felpa():
    a, f = abito(tronco(.021, .97), larga([(-.05, .066, .070), (.12, .071, .074), (.5, .070, .074), (.92, .054, .056)], POLSO, .04), (ellisse((0, -.004, 1.53), (.064, .070, .092)),), 3400, 'primo'); r = [a]
    capp = unione(.03, capsula((0, .110, 1.40), (0, .125, 1.445), .060), specchio(capsula((.0, .105, 1.445), (.088, .010, 1.462), .034, .024)), specchio(capsula((.088, .010, 1.462), (.024, -.085, 1.405), .024, .020))); r.append(('primo', maglia('cappuccio', capp, (0, -.13, 1.32), (.14, .22, 1.52), .005, 1100, True), {}))
    r += [('chiaro', tubo([(.018*s, -.112, 1.400), (.024*s, -.135, 1.33), (.022*s, -.138, 1.255)], .0036, 6), {}) for s in (1, -1)]; g = gonfio(f, .006); r.append(('primo', maglia('tasca', insieme(g, lambda x, y, z: np.maximum(np.maximum(np.abs(z - 1.105) - .052, np.abs(x) - (.098 - .55*np.maximum(z - 1.09, 0))), y), .004), (0, -.2, 1.04), (.13, .0, 1.18), .005, 420, True), {}))
    k = gonfio(unione(.05, C.busto, C.gamba), .023); r.append(('secondo', maglia('fondo', insieme(k, lambda x, y, z: np.abs(z - .978) - .020, .004), (0, -.2, .94), (.24, .2, 1.01), .005, 460, True), {})); r += coppia([('secondo', giro_braccio(gonfio(C.braccio, .017), 1.66, .030, .006), {})]); return r + [('accento', macchia_su(f, [(0, 1.31), (.030, 1.27), (.040, 1.235), (.024, 1.205), (0, 1.198), (-.024, 1.205), (-.040, 1.235), (-.030, 1.27)]), {})]
def gilet():
    ap = lambda x, y, z: np.maximum(np.abs(x) - (.034 + .035*np.clip(1.14 - z, -1, 1) + .55*np.maximum(z - 1.24, 0)), y); giromanica = specchio(capsula(SPALLA - D*.03, SPALLA + D*.30, .070, .074)); a, f = abito(tronco(.018, 1.01), None, (ap, collo_tondo, giromanica), 2200, 'primo'); r = [a] + coppia([('accento', nastro('bordo', f, [np.array(SPALLA) + D*.036 + np.array(v(0, np.sin(q), 0))*.074 + (-np.array(PALMO)*np.cos(q))*.072 for q in np.radians(np.linspace(0, 360, 28))], .012, .005, 0, 28, True), {})])
    b = gonfio(C.busto, .008); r += [('chiaro', nastro('benda', b, [(np.sin(q)*.2, -.16*np.cos(q), 1.10 + .24*q/(2*np.pi*4.6)) for q in np.linspace(0, 2*np.pi*4.6, 140)], .058, .003, 0, 140), {})]
    c, g = cintura(1.020, .024, 'accento', .027, 420); return r + [c, ('oro', sfera((.05, -.128, 1.02), (.018, .010, .018), 10), {})]
def bende():
    b = gonfio(C.busto, .008); r = [('chiaro', nastro('benda', b, [(np.sin(q)*.2, -.16*np.cos(q), 1.205 + .150*q/(2*np.pi*3.4)) for q in np.linspace(0, 2*np.pi*3.4, 120)], .060, .003, 0, 120), {})]; r.append(('chiaro', nastro('spalla', gonfio(C.senza_testa, .009), [(-.10, -.12, 1.27), (-.02, -.13, 1.34), (.075, -.09, 1.42), (.095, .01, 1.455), (.06, .09, 1.40), (-.04, .12, 1.30), (-.12, .08, 1.24)], .046, .004, .002, 40), {}))
    r.append(('chiaro', maglia('sotto', insieme(gonfio(C.busto, .0075), lambda x, y, z: np.abs(z - 1.280) - .078, .003), (0, -.2, 1.18), (.22, .2, 1.38), .006, 700, True), {})); c, g = cintura(1.040, .034, 'accento', .020, 600); r.append(c); r += [('accento', nastro('capo', gonfio(g, .003), [(.07, -.12, 1.04), (.09, -.14, .97), (.085 + .02*s, -.15, .86)], .030, .005, .001, 12), G) for s in (0, 1)]; r.append(('chiaro', spirale(gonfio(C.braccio, .005), lambda k, g_: al_braccio(.55 + .35*k, g_), 2.4, .030, .003), {})); return r
def mago():
    a, f = abito(tronco(.016), larga([(-.05, .066, .068), (.12, .069, .072), (.35, .067, .076), (.75, .074, .100), (1.0, .088, .140)], POLSO, .16), (V(1.36, 1.6), collo_tondo), 3500, 'primo'); r = [a, camicia('scuro', .009), ('primo', maglia('collo', colletto(1.43, 1.535, .068, apre=.05), (0, -.13, 1.40), (.13, .13, 1.56), .0045, 700, True), {})]
    r += [('oro', o, G) for a0 in (0,) for o in telo(DENTRO, -14, 14, 1.012, .20, 12, 5, .003, 0, stacco=.018, tondo=-.03)]; r.append(('oro', nastro('banda', f, [(0, -.12, 1.345), (0, -.13, 1.20), (0, -.12, 1.03)], .046, .005, .001, 16), {})); r += [('primo', o, G) for a0, a1 in ((6, 176), (184, 354)) for o in telo(DENTRO, a0, a1, 1.02, .16, 14, 17, .0050, .014, 1.2, stacco=.010, bordo=12)]
    c, g = cintura(1.055, .024, 'secondo', .024, 460); r += [c, ('luce', sfera((0, -.128, 1.055), (.019, .012, .023), 10), {}), ('oro', tornito((0, -.112, 1.055), (0, -.124, 1.055), [(0, .02), (0, .034), (1, .030), (1, .02)], 16), {})]; return r
def sacerdote():
    a, f = abito(tronco(.018), larga([(-.05, .066, .068), (.12, .070, .072), (.4, .074, .088), (.95, .086, .130)], POLSO, .16), (collo_tondo,), 3300, 'chiaro'); r = [a, ('oro', maglia('collo', colletto(1.43, 1.495, .064), (0, -.12, 1.41), (.11, .13, 1.51), .005, 420, True), {})]; r += [('chiaro', o, G) for o in telo(DENTRO, 0, 360, 1.02, .13, 13, 33, .0050, .012, 1.57, stacco=.008, tondo=0)]
    for s in (1, -1): r.append(('primo', nastro('stola', f, [(.045*s, .060, 1.475), (.080*s, .0, 1.460), (.074*s, -.080, 1.40), (.062*s, -.12, 1.28), (.060*s, -.12, 1.15), (.060*s, -.12, 1.02)], .056, .006, .002, 30), {})); r += [('primo', o, G) for o in telo(DENTRO, 26*s - 13, 26*s + 13, 1.03, .32, 10, 5, .0052, .0, stacco=.018, tondo=0)]; r += [('oro', macchia_su(gonfio(f, .008), [(.061*s, z + .030), (.061*s + .007, z + .007), (.061*s + .020, z), (.061*s + .007, z - .007), (.061*s, z - .030), (.061*s - .007, z - .007), (.061*s - .020, z), (.061*s - .007, z + .007)], .002, 2), {}) for z in (1.28,)]
    c, g = cintura(1.045, .012, 'oro', .026, 380); return r + [c]
def uniforme():
    a, f = abito(tronco(.016), aderente(.013, .50), (collo_tondo,), 3400, 'primo'); r = [a, ('primo', maglia('collo', colletto(1.43, 1.510, .062), (0, -.12, 1.41), (.11, .13, 1.53), .0045, 480, True), {}), ('oro', tubo([(np.sin(q)*.0635, .004 - np.cos(q)*.0675, 1.511) for q in np.linspace(0, 2*np.pi, 21)[:-1]], .0038, 5, 34, chiuso=True), {})]
    r += bottoni(f, [(s*(.052 - .012*(1 - i/4)), 1.345 - .062*i) for s in (1, -1) for i in range(5)]); r += [('oro', nastro('cordone', f, [(-.13, -.07, 1.42), (-.09, -.12, 1.33 - .03*i), (-.03, -.13, 1.33 - .012*i), (-.038, -.12, 1.36)], .007, .005, .002 + .002*i, 20), {}) for i in range(3)]; r += [('chiaro', nastro('banda', f, [(.13, -.06, 1.43), (.06, -.12, 1.33), (-.05, -.13, 1.17), (-.13, -.06, 1.06)], .034, .004, .001, 26), {})]
    c, g = cintura(1.040, .022, 'cuoio', .026, 420); r += [c, fibbia(g, 0, 1.040, .024)]; r += gonne(((12, 172, .80), (188, 348, .80)), 'primo', righe=7, colonne=15, pieghe=.006); r += coppia([('oro', giro_braccio(gonfio(C.braccio, .013), t, .010, .004), {}) for t in (1.62, 1.72)]); return r
def shinobi():
    a, f = abito(tronco(.009), aderente(.009, .22), (V(1.33, 2.1), collo_tondo), 2500, 'primo'); r = [a, camicia('scuro', .0065)] + incrocio(f, 'secondo', .024, 1.31); g = gonfio(C.senza_testa, .012)
    for s in (1, -1): r.append(corda(g, [(.105*s, -.05, 1.43), (.05*s, -.12, 1.33), (-.05*s, -.13, 1.20), (-.12*s, -.07, 1.10)], .024, 'cuoio', .005, 26, .001 + .002*(s > 0))); r.append(corda(g, [(.105*s, .02, 1.45), (.05*s, .12, 1.36), (-.05*s, .12, 1.22), (-.12*s, .06, 1.10)], .024, 'cuoio', .005, 26, .001 + .002*(s > 0)))
    r.append(fibbia(g, 0, 1.265, .020, 'metallo')); c, k = cintura(1.050, .032, 'accento', .021, 560); r.append(c); r += [('metallo', scheggia(C.appoggia(k, [x], [1.075], .008)[0], C.appoggia(k, [x], [1.02], .014)[0], .010, 4, 0, .3, .5, (1, 0, 0)), {}) for x in (.055, .08, .105)]
    return r + gonne(((-22, 22, .70), (150, 210, .70)), 'primo', colonne=9, pieghe=.006) + coppia([('accento', giro_braccio(gonfio(C.braccio, .010), .76, .016, .004), {})])
def ossa_():
    a, f = abito(tronco(.009), aderente(.009, .23), (collo_tondo,), 2200, 'scuro'); r = [a]; g = gonfio(C.busto, .012); r.append(('osso', nastro('sterno', g, [(0, -.12, 1.385), (0, -.13, 1.28), (0, -.12, 1.19)], .030, .012, 0, 12, fine=lambda t: 1 - .5*t), {}))
    for i in range(5): z = 1.375 - .044*i; r += [('osso', nastro('costola', g, [(np.sin(q)*.2*s, -.16*np.cos(q), z + .045*np.sin(min(q, 1.7)) - .035*max(0, q - 1.5)) for q in np.linspace(.10, 2.75 - .12*i, 14)], .021 - .0016*i, .013, 0, 24, fine=lambda t: min(1, .55 + 4*min(t, 1 - t))), {}) for s in (1, -1)]
    r += [('osso', scheggia((0, .112, 1.40 - .055*i), (0, .165, 1.375 - .055*i), .021, 5, .2, .3, 1), {}) for i in range(6)]; r.append(('osso', sfera((0, -.118, 1.058), (.040, .024, .034), 12), {})); r += [('scuro', sfera((.016*s, -.139, 1.062), (.010, .006, .010), 8), {}) for s in (1, -1)]; c, k = cintura(1.040, .020, 'cuoio', .024, 380); return r + [c] + gonne(((-30, 30, .66), (150, 210, .62)), 'accento', colonne=9, pieghe=.012)
def cristalli():
    a, f = abito(tronco(.010), aderente(.010, .235), (V(1.35, 1.8), collo_tondo), 2300, 'secondo'); r = [a]; c0 = np.random.default_rng(5); g = gonfio(C.busto, .012)
    for x, z, l, q in ((0, 1.29, .085, .034), (.050, 1.335, .075, .030), (.098, 1.315, .070, .027), (.046, 1.235, .070, .028), (.092, 1.235, .062, .025), (.0, 1.190, .062, .026), (.060, 1.160, .055, .023), (.110, 1.165, .05, .021), (.0, 1.115, .050, .021)):
        for s in ((1, -1) if x else (1,)): p = C.appoggia(g, [x*s], [z], -.012)[0]; n = normali(g, p[None])[0]; d = _norm(n*.75 + np.array([.25*s*(x > 0), 0, -.62])); r.append(('primo' if (z*1000) % 3 < 2 else 'luce', scheggia(p, p + d*l, q, 5, c0.uniform(0, 1), .35, .7), {}))
    c, k = cintura(1.045, .022, 'accento', .024, 380); r += [c]
    for a0 in range(0, 360, 36): q = np.radians(a0); d = np.array([np.sin(q), -np.cos(q), 0]); b = np.array([d[0]*.150, d[1]*.118, 1.015]); r.append(('primo', scheggia(b, b + d*.035 + np.array([0, 0, -.13 - .04*(a0 % 72 == 0)]), .034, 5, .2, .3, .4, d), G))
    return r
def haori():
    ap = lambda x, y, z: np.maximum(np.abs(x) - (.046 + .02*np.clip(1.2 - z, -1, 1)), y); s_, f0 = abito(tronco(.011), None, (V(1.30, 2.3), collo_tondo), 1800, 'chiaro'); r = [s_] + incrocio(f0, 'secondo', .024, 1.27, .0005); a, f = abito(tronco(.026, .99), larga([(-.05, .066, .070), (.12, .074, .076), (.3, .076, .092), (.7, .078, .135), (.93, .082, .165)], POLSO, .16), (ap, collo_tondo), 3300, 'primo'); r.append(a)
    r += [('accento', nastro('bordo', f, [(.030*q, .075, 1.468), (.062*q, .040, 1.468), (.074*q, -.03, 1.440), (.058*q, -.095, 1.36), (.052*q, -.12, 1.22), (.054*q, -.12, 1.00)], .030, .007, .0, 28), {}) for q in (1, -1)]; r += [('primo', o, G) for a0, a1 in ((24, 176), (184, 336)) for o in telo(DENTRO, a0, a1, 1.015, .62, 10, 15, .0050, .010, 1.4, stacco=.018, bordo=8)]
    r += [('chiaro', tubo([(-.052, -.155, 1.20), (0, -.165, 1.178), (.052, -.155, 1.20)], .0048, 6), {}), ('chiaro', sfera((0, -.168, 1.176), (.014, .010, .014), 8), {})]; c, k = cintura(1.050, .030, 'scuro', .018, 480); return r + [c]
def gladiatore():
    f = unione(.04, gonfio(C.busto, .020), specchio(ellisse((.056, -.074, 1.315), (.068, .040, .046)), .008)); 
    for z in (1.225, 1.180, 1.137): f = unione(.010, f, specchio(ellisse((.027, -.090 + (1.225 - z)*.06, z), (.025, .020, .021)), .002))
    giro_m = specchio(capsula(SPALLA - D*.03, SPALLA + D*.3, .068, .072)); f = meno(meno(f, collo_largo, .005), giro_m, .004); r = [piastra(f, lambda x, y, z: 1.085 - z, 2600, 'cuoio')]; r += [giro(f, 1.093, .014), ('oro', sfera((.056, -.117, 1.312), (.010, .006, .010), 8), {}), ('oro', sfera((-.056, -.117, 1.312), (.010, .006, .010), 8), {})]
    r += [corda(gonfio(C.senza_testa, .020), [(.085*s, -.08, 1.385), (.096*s, -.03, 1.440), (.094*s, .04, 1.440), (.086*s, .09, 1.37)], .040, 'oro', .006, 16) for s in (1, -1)]; c, g = cintura(1.050, .036, 'accento', .024, 620); r.append(c); r += [('cuoio', o, G) for a0 in range(0, 360, 24) for o in telo(DENTRO, a0 - 9.5, a0 + 9.5, 1.022, .815, 5, 3, .005, 0, stacco=.010, tondo=.02, spesso=.007)]
    for a0 in range(0, 360, 24): q = np.radians(a0); r.append(('oro', sfera((np.sin(q)*.198, -np.cos(q)*.168 + .0, .860), .010, 6), G))
    return r
def marsina():
    ap = lambda x, y, z: np.maximum(np.abs(x) - (.020 + .55*np.maximum(z - 1.20, 0) + .5*np.maximum(1.12 - z, 0)), y); g_, f0 = abito(tronco(.012, 1.03), None, (V(1.32, 2.6), collo_tondo), 1700, 'secondo'); a, f = abito(tronco(.021, 1.05), aderente(.015, .49), (ap, collo_tondo), 3300, 'primo'); r = [g_, a, camicia('chiaro', .009)] + _risvolti(f, 1.20, 'scuro', .044) + bottoni(f0, [(0, 1.27 - .045*i) for i in range(5)], .006)
    r += [('accento', sfera((.022*s, -.092, 1.415), (.022, .010, .013), 8), {}) for s in (1, -1)] + [('accento', sfera((0, -.097, 1.415), (.008, .010, .009), 8), {})]; r += [('primo', o, G) for a0, a1 in ((104, 176), (184, 256)) for o in telo(DENTRO, a0, a1, 1.07, lambda k: .52, 11, 9, .0040, .006, 1.0, stacco=.016, tondo=.05)]; r += coppia([('chiaro', giro_braccio(gonfio(C.braccio, .010), 1.93, .022, .005), {})]); return r
def pelliccia():
    f = insieme(gonfio(unione(.03, C.busto, C.gamba), .010), lambda x, y, z: np.maximum(z - (1.300 + x*1.1), .99 - z), .004); r = [('cuoio', maglia('veste', f, (-.24, -.2, .97), (.24, .2, 1.50), .005, 1800), {})]; c, g = cintura(1.045, .030, 'cuoio', .026, 460); r += [c, ('osso', sfera((0, -.128, 1.045), (.030, .014, .026), 10), {})]; h = gonfio(C.senza_testa, .012)
    for i in range(26): t = i/25; q = np.array([.155 - .30*t, -.14, 1.455 - .33*t]) if i < 26 else 0; p = poggia(h, [q], .004)[0]; n = normali(h, p[None])[0]; r.append(('pelo', ciocca('pelo', [p + np.array([0, 0, .02]), p + n*.016 + np.array([-.01, 0, -.020]), p + n*.012 + np.array([-.012, 0, -.065])], .036, .010, lambda _, n=n: n, 6), {}))
    for i in range(22): t = i/21; p = poggia(h, [np.array([.155 - .30*t, .15, 1.455 - .30*t])], .004)[0]; n = normali(h, p[None])[0]; r.append(('pelo', ciocca('pelo', [p + np.array([0, 0, .02]), p + n*.016 + np.array([-.01, 0, -.020]), p + n*.012 + np.array([-.012, 0, -.065])], .036, .010, lambda _, n=n: n, 6), {}))
    for a0 in range(0, 360, 15): q = np.radians(a0); d = np.array([np.sin(q), -np.cos(q), 0]); r.append(('pelo', ciocca('pelo', [np.array([d[0]*.150, d[1]*.120, 1.030]), np.array([d[0]*.185, d[1]*.155, .960]), np.array([d[0]*.200, d[1]*.172, .82 - .03*(a0 % 30 == 0)])], .062, .014, lambda _, d=d: d, 7), G))
    return r
def tuta_():
    a, f = abito(tronco(.009, .97), aderente(.009, .50), (ellisse((0, .008, 1.56), (.062, .066, .075)),), 3000, 'scuro'); r = [a, ('scuro', maglia('collo', colletto(1.44, 1.522, .054), (0, -.11, 1.42), (.10, .12, 1.54), .0045, 420, True), {})]; g = gonfio(C.busto, .016); p = unione(.02, g, specchio(ellisse((.055, -.066, 1.320), (.060, .038, .046)), .008)); r.append(piastra(p, lambda x, y, z: np.maximum(np.maximum(np.abs(z - 1.325) - (.070 - .25*np.maximum(np.abs(x) - .06, 0)), np.abs(x) - .118), y - .0), 1000, 'primo'))
    r.append(piastra(g, lambda x, y, z: np.maximum(np.maximum(np.abs(z - 1.30) - .090, np.abs(x) - (.10 - .3*np.abs(z - 1.30))), -y), 900, 'primo')); r.append(('luce', tornito((0, -.120, 1.315), (0, -.136, 1.315), [(0, .0), (0, .026), (1, .022), (1, .0)], 16), {})); r += [('luce', nastro('linea', f, [(.040*s, -.12, 1.245), (.070*s, -.11, 1.17), (.062*s, -.11, 1.08), (.100*s, -.09, .99)], .007, .003, .001, 22), {}) for s in (1, -1)]
    r += coppia([('primo', giro_braccio(gonfio(C.braccio, .010), .55, .060, .008), {}), ('luce', giro_braccio(gonfio(C.braccio, .012), .80, .007, .004), {})]); c, k = cintura(1.040, .024, 'metallo', .020, 460); return r + [c, ('luce', scatola_o((0, -.122, 1.040), (.020, .010, .010), .004), {})]
PEZZI = [(n, f, {}) for n, f in (('Giacca del ronin', ronin), ('Kimono', kimono), ('Gi da allenamento', gi), ('Veste del monaco', monaco), ('Corazza da samurai', samurai), ('Corazza a piastre', piastre), ('Cotta di maglia', maglia_ferro), ('Cappotto lungo', cappotto), ('Giubbotto', giubbotto), ('Felpa', felpa), ('Gilet aperto', gilet),
  ('Bende', bende), ('Tunica da mago', mago), ('Veste del sacerdote', sacerdote), ('Uniforme', uniforme), ('Tenuta da ninja', shinobi), ('Corazza di ossa', ossa_), ('Corazza di cristalli', cristalli), ('Haori', haori), ('Corazza da gladiatore', gladiatore), ('Marsina', marsina), ('Pelliccia', pelliccia), ('Tuta corazzata', tuta_))]
