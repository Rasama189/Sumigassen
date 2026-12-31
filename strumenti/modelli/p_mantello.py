"""Quello che si porta sulla schiena e al collo: mantelli, sciarpe, ali, stendardi."""
import numpy as np
from sarta import *
from sarta import _norm
from p_armatura import dal_ronin, corda
import completo as R_
FUORI = unione(.03, R_._giacca, gonfio(C.busto, .034)); M = {'w': R_._peso_mantello}; SCH = {'w': lambda P: {'Petto': np.ones(len(P))}}
def collo_w(P): return {'Petto': np.full(len(P), .6), 'Collo': np.full(len(P), .4)}
def manto(largo=.135, apre=.115, fondo=.46, z0=1.462, righe=24, colonne=27, spesso=.006, orlo=None, taglio=None, pieghe=.016, fitte=10.5, da=-1, a=1, dietro=0.0, sm=None):
    """Un mantello che scende dalle spalle. orlo(q) alza o abbassa il bordo; da e a limitano i lati."""
    u = np.linspace(da, a, colonne); P = np.zeros((righe, colonne, 3))
    for k, q in enumerate(u):
        fine = fondo + (orlo(q) if orlo else 0) + .03*q*q; zt = z0 - .040*q*q
        for j, t0 in enumerate(np.linspace(0, 1, righe)):
            h = zt + (fine - zt)*t0; t = (zt - h)/(1.462 - .46); L = largo + .035*np.sin(min(1, t*3)*np.pi/2) + apre*max(t, 0)**1.1; P[j, k] = (q*L, dietro + .064 + .075*t + .085*t*t - .058*(abs(q)**2.6)*(1 - .5*t) + pieghe*np.sin(q*fitte + .5)*min(1, t*1.8), h)
    for _ in range(14): d = FUORI(*P.reshape(-1, 3).T.astype(F)).reshape(righe, colonne); P[..., 1] += np.clip(.012 - d, 0, .02)
    return stoffa('manto', P, spesso, taglio), P
def bordo_manto(P, riga=-1, r=.006): Q = P[riga]; return tubo(Q[::2] if len(Q) > 20 else Q, r, 5, len(Q))
def fermaglio(m='oro', z=1.425, catena=True): r = [(m, sfera((.075*s, -.080, z), (.016, .010, .016), 10), {}) for s in (1, -1)]; return r + ([(m, tubo([(-.072, -.090, z), (0, -.128, z - .040), (.072, -.090, z)], .0042, 5, 16), {})] if catena else [])
def sciarpa(m='accento', n=1000, gonfia=0.0): g = solido((0, .010, 1.425), (0, -.004, 1.525), av, [(-.10, .096 + gonfia, .098 + gonfia), (.18, .112 + gonfia, .114 + gonfia, .004), (.50, .106 + gonfia, .110 + gonfia, .008), (.82, .084, .090, .008), (1, .064, .068, .006)], tappo=.02, piega=lambda a, t: 1 + .035*np.sin(a*3 + t*9) + .02*np.sin(a*5 - t*14)); return (m, maglia('sciarpa', g, (-.15, -.16, 1.38), (.15, .16, 1.55), .0052, n), {'w': collo_w})
def coda(m, s, lungo, x0, largo=.026, righe=14, spesso=.006, taglio=None, avanti=False):
    P = np.zeros((righe, 5, 3))
    for j, a in enumerate(np.linspace(0, 1, righe)):
        c = np.array([x0 + .10*a*s*.6 + .035*np.sin(a*5 + s), .118 + .19*a + .10*a*a + .022*np.sin(a*8), 1.475 - lungo*a - .02*np.sin(a*4)]) if not avanti else np.array([x0 + .010*np.sin(a*4), -.125 - .030*np.sin(a*2.2), 1.440 - lungo*a])
        for k, b in enumerate(np.linspace(-1, 1, 5)): P[j, k] = c + np.array([b*(largo + .016*a), .010*np.sin(b*2 + a*6), -.05*max(0, a - .85)/.15*abs(b - .4*s)])
    return [(m, o, M if not avanti else {}) for o in stoffa('coda', P, spesso, taglio)]
def spezzato(q, k=1.0): return k*(.09*np.abs(np.sin(q*9.3 + .6)) + .06*np.abs(np.sin(q*21 + 1)))

def ronin(): return dal_ronin(R_.mantello_())
def regale():
    (o,), P = manto(.140, .150, .18, righe=22); r = [('accento', o, M), ('chiaro', bordo_manto(P, -1, .020), M)]; r.append(('chiaro', maglia('ermellino', meno(solido((0, .012, 1.395), (0, .002, 1.500), av, [(0, .172, .118), (.4, .150, .122), (.8, .100, .105), (1, .078, .085)], tappo=.02, piega=lambda q, t: 1 + .03*np.sin(q*15 + t*4)), unione(.02, solido((0, .0, 1.38), (0, 0, 1.54), av, [(0, .050, .054), (1, .066, .074)], tappo=.004), ellisse((0, -.13, 1.42), (.045, .08, .10))), .006), (-.20, -.16, 1.37), (.20, .16, 1.53), .0055, 1000), {}))
    for x, z in ((.12, 1.445), (.09, 1.42), (-.12, 1.445), (-.09, 1.42)): r.append(('scuro', sfera((x, -.108 + abs(x)*.25, z), (.006, .005, .012), 6), {}))
    return r + fermaglio()
def mantellina(): (o,), P = manto(.150, .20, 1.02, righe=12); (d1,), P1 = manto(.150, .0, 1.02, righe=2, colonne=3); r = [('primo', o, SCH), ('oro', bordo_manto(P, -1, .005), SCH)]; r.append(('primo', maglia('davanti', colletto_(), (-.13, -.13, 1.41), (.13, .13, 1.53), .005, 480), {'w': collo_w})); return r + fermaglio(catena=False) + [('oro', tubo([(-.075, -.088, 1.425), (.075, -.088, 1.425)], .0045, 5, 4), {})]
def colletto_(): f = solido((0, .012, 1.430), (0, .012, 1.515), av, [(0, .098, .098), (.35, .080, .086), (1, .084, .092)], tappo=.004); f = meno(f, solido((0, .012, 1.41), (0, .010, 1.54), av, [(0, .088, .088), (.45, .072, .078), (1, .078, .086)], tappo=.003), .002); return meno(f, ellisse((0, -.10, 1.49), (.050, .06, .08)), .003)
def mezzo():
    (o,), P = manto(.150, .11, .56, righe=20, colonne=17, da=-.25, a=1.25); r = [('primo', o, M), ('oro', bordo_manto(P, -1, .0055), M)]; r.append(('primo', griglia_telo(lambda u, t: np.array([.150 + .058*np.cos(u*1.5) + .035*t, -.004 - .105*np.sin(-u*1.5) - 0*t, 1.470 - .030*abs(u) - .26*t + .012*np.sin(u*9)]), 8, 13, .006), {'w': lambda P: {'Clavicola.S': np.full(len(P), .5), 'Braccio.S': np.full(len(P), .5)}}))
    r.append(corda(gonfio(C.senza_testa, .022), [(.13, -.06, 1.42), (.05, -.12, 1.35), (-.06, -.13, 1.24), (-.14, -.05, 1.16), (-.12, .07, 1.17), (.0, .12, 1.28)], .014, 'oro', .005, 34)); return r + [('oro', sfera((.105, -.090, 1.405), (.022, .012, .022), 12), {}), ('accento', sfera((.105, -.101, 1.405), (.011, .006, .011), 8), {})]
def pellegrino():
    (o,), P = manto(.150, .125, .34, righe=22); r = [('primo', o, M)]; f = unione(.03, capsula((0, .125, 1.36), (0, .135, 1.43), .070), specchio(capsula((0, .115, 1.445), (.100, .010, 1.465), .040, .028)), specchio(capsula((.100, .010, 1.465), (.030, -.092, 1.405), .028, .022))); r.append(('primo', maglia('cappuccio', f, (-.16, -.14, 1.26), (.16, .24, 1.54), .0055, 1100), {})); return r + [('legno', tubo([(-.030, -.120, 1.385), (.030, -.120, 1.385)], .008, 6, 4), {}), ('cuoio', tubo([(-.05, -.105, 1.392), (0, -.128, 1.385), (.05, -.105, 1.392)], .004, 5, 10), {})]
def strappato(): c = np.random.default_rng(2); (o, b), P = manto(.140, .13, .36, righe=26, colonne=41, orlo=lambda q: spezzato(q, 1.35), taglio=19); return [('scuro', o, M), ('primo', b, M), ('scuro', maglia('collo', colletto_(), (-.13, -.13, 1.41), (.13, .13, 1.53), .005, 480), {'w': collo_w})] + fermaglio('metallo')
def sciarpone(): return [sciarpa('accento', 1100, .008)] + coda('accento', 1, .82, .030, .034, 18) + coda('accento', -1, .68, .066, .034, 16)
def poncho():
    def f(u, t): q = u*np.pi; d = np.array([np.sin(q), -np.cos(q)]); r = .066 + .30*t**.9; punta = .10*(abs(np.cos(q))**6); return np.array([d[0]*(r*1.02), .010 + d[1]*(r*.78), 1.490 - .035*t - (.42 + punta)*t**2.1 - .02*np.sin(q*8)*t])
    W_ = lambda P: poncho_w(P); r = [('primo', o, {'w': W_}) for o in griglia_telo(f, 12, 37, .006)]
    for t0, t1, m in ((.60, .66, 'accento'), (.74, .78, 'chiaro'), (.90, .96, 'accento')): r += [(m, o, {'w': W_}) for o in griglia_telo(lambda u, t, a=t0, b=t1: f(u, a + (b - a)*t) + np.array([np.sin(u*np.pi)*.005, -np.cos(u*np.pi)*.005, .003]), 2, 37, .005)]
    return r
def poncho_w(P):
    w = pesi(P); br = np.clip((np.abs(P[:, 0]) - .13)/.14, 0, 1)*.55; s = P[:, 0] > 0; return {'Petto': 1 - br, 'Braccio.S': br*s, 'Braccio.D': br*~s}
def rondine():
    r = []; 
    for s in (1, -1): (o,), P = manto(.140, .10, .20, righe=22, colonne=13, da=.03 if s > 0 else -1, a=1 if s > 0 else -.03, orlo=lambda q: .30*(1 - abs(q))**1.2 if False else .26*abs(abs(q) - .45)); r += [('primo', o, M), ('accento', bordo_manto(P, -1, .005), M)]
    return r + [('primo', maglia('collo', colletto_(), (-.13, -.13, 1.41), (.13, .13, 1.53), .005, 480), {'w': collo_w})] + fermaglio(catena=False)
def _piuma(b, d, l, larga, verso): d = _norm(d); return tubo([b, b + d*l*.5, b + d*l], lambda t: .004 + larga*np.sin(min(1, t*1.02 + .06)*np.pi)**.55, 6, 10, piatto=.25, verso=verso)
def ali(m1='chiaro', m2='chiaro'):
    r = []
    for s in (1, -1):
        a, b, c = np.array([.045*s, .125, 1.345]), np.array([.225*s, .205, 1.52]), np.array([.40*s, .245, 1.40]); r.append((m1, tubo([a, b, c], lambda t: .026*(1 - .55*t), 7, 12), SCH))
        for i in range(9): t = i/8; p = (a*(1 - t)**2 + 2*b*t*(1 - t)*1.0 + c*t*t); d = np.array([s*(.10 + .55*t), .10 + .05*t, -1 + .35*t]); r.append((m1, _piuma(p, d, .34 + .16*np.sin(t*2.4), .031, (0, -1, .15)), SCH))
        for i in range(7): t = .04 + i/6*.9; p = (a*(1 - t)**2 + 2*b*t*(1 - t) + c*t*t) + np.array([0, .018, .004]); r.append((m2, _piuma(p, np.array([s*(.10 + .55*t), .10, -1 + .30*t]), .20, .028, (0, -1, .15)), SCH))
    return r
def stendardo():
    b = np.array([.0, .150, 1.10]); r = [('legno', tubo([b, b + np.array([0, .010, 1.02])], .009, 7, 4), SCH), ('legno', tubo([b + np.array([0, .010, 1.0]), b + np.array([.26, .010, 1.0])], .007, 6, 4), SCH), ('oro', sfera(b + np.array([0, .010, 1.03]), .015, 8), SCH), ('cuoio', maglia('attacco', scatola((0, .128, 1.24), (.040, .022, .075), .010), (-.08, .08, 1.14), (.08, .18, 1.34), .006, 240), SCH)]
    f = lambda u, t: b + np.array([.012 + .120*(u + 1), .012 + .020*np.sin(t*7 + u*2)*t, .985 - .60*t]); r += [('primo', o, SCH) for o in griglia_telo(f, 12, 7, .004)]; r += [('chiaro', o, SCH) for o in griglia_telo(lambda u, t: f(u*.80, .10 + .16*t) + np.array([0, -.005, 0]), 3, 5, .003)]; r.append(('accento', tubo([f(np.cos(a)*.52, .52 + np.sin(a)*.115) + np.array([0, -.006, 0]) for a in np.linspace(0, 2*np.pi, 15)[:-1]], .010, 5, 24, piatto=.5, verso=(0, 1, 0), chiuso=True), SCH)); r.append(('accento', tubo([f(np.cos(a)*.52, .52 + np.sin(a)*.115) + np.array([0, .008, 0]) for a in np.linspace(0, 2*np.pi, 15)[:-1]], .010, 5, 24, piatto=.5, verso=(0, 1, 0), chiuso=True), SCH)); return r + [corda(gonfio(C.senza_testa, .020), [(s*.10, .07, 1.43), (s*.11, -.02, 1.455), (s*.085, -.10, 1.36), (s*.10, -.09, 1.22), (s*.13, .02, 1.16), (s*.05, .11, 1.18)], .018, 'cuoio', .005, 30) for s in (1, -1)]
def shimenawa():
    q = np.linspace(0, 2*np.pi, 25)[:-1]; g = gonfio(C.senza_testa, .040); r = []; base = lambda a: np.array([np.sin(a)*.150, .012 - np.cos(a)*.128, 1.452 - .075*max(0, np.cos(a))**1.4 - .05*max(0, -np.cos(a))])
    for k in range(3): r.append(('paglia', tubo([base(a) + (np.array([np.sin(a), -np.cos(a), 0])*np.cos(a*7 + k*2.094) + np.array([0, 0, 1])*np.sin(a*7 + k*2.094))*.014 for a in np.linspace(0, 2*np.pi, 57)[:-1]], .0165, 6, 72, chiuso=True), {'w': collo_w}))
    for a in np.radians((-62, -30, 30, 62, 150, 210)): p = base(a) + np.array([np.sin(a), -np.cos(a), 0])*.016 - np.array([0, 0, .014]); u = np.array([np.cos(a), np.sin(a), 0]); r.append(('chiaro', lastra([(-.012, 0), (.012, 0), (.012, -.032), (.030, -.032), (.030, -.070), (.048, -.070), (.048, -.115), (.022, -.115), (.022, -.078), (.004, -.078), (.004, -.040), (-.012, -.040)], .003, p, u, (0, 0, 1)), {}))
    r += [('chiaro', tubo([(.0 + .0, .165, 1.40), (.012, .185, 1.33), (.0, .180, 1.25)], lambda t: .008 + .010*t, 6, 8), SCH)]; return r
def rotolo(): a, b = np.array([-.20, .165, 1.16]), np.array([.17, .175, 1.42]); d = _norm(b - a); r = [('chiaro', tornito(a, b, [(0, .0), (0, .048), (1, .048), (1, .0)], 18), SCH), ('accento', tornito(a + d*.13, a + d*.20, [(0, .04), (0, .052), (1, .052), (1, .04)], 18), SCH), ('accento', tornito(a + d*.27, a + d*.34, [(0, .04), (0, .052), (1, .052), (1, .04)], 18), SCH)]; r += [('legno', tornito(p - d*.035, p + d*.035, [(0, 0), (0, .026), (1, .026), (1, 0)], 12), SCH) for p in (a, b)]; return r + [corda(gonfio(C.senza_testa, .020), [(.13, .05, 1.42), (.10, -.05, 1.43), (.02, -.12, 1.32), (-.08, -.12, 1.20), (-.14, -.02, 1.14), (-.11, .08, 1.14)], .024, 'cuoio', .005, 34)]
def velo():
    r = []; f = lambda s: [np.array([.16*s, .02, 1.02]), np.array([.30*s, .10, 1.14]), np.array([.30*s, .24, 1.42]), np.array([.17*s, .26, 1.72]), np.array([0, .25, 1.84])]; Q = f(1) + f(-1)[::-1][1:]; P = filo(np.array(Q), 40); T = _norm(np.gradient(P, axis=0)); g = np.zeros((40, 5, 3))
    for i in range(40):
        n = _norm(np.cross(T[i], (0, 1, 0)) if abs(T[i][1]) < .95 else np.array([0, 0, 1.])); w = _norm(np.array([0, 1., .15]) - T[i]*(np.array([0, 1., .15]) @ T[i]))
        for k, u in enumerate(np.linspace(-1, 1, 5)): g[i, k] = P[i] + w*u*.040 + n*.008*np.sin(i*.6 + u)
    r += [('luce', o, SCH) for o in stoffa('velo', g, .004)]
    for s in (1, -1): r += [('luce', o, M) for o in griglia_telo(lambda u, t, s=s: np.array([(.16 + .10*np.sin(t*3.2))*s, .02 + .20*t + u*.034, 1.02 - .62*t + .05*np.sin(t*6)]), 14, 5, .004)]
    return r
def giullare():
    r = []; n = 9
    def f(u, t): q = u*np.pi; d = np.array([np.sin(q), -np.cos(q)]); return d
    for i in range(n): a = i*2*np.pi/n; d = np.array([np.sin(a), -np.cos(a)*.82, 0]); u = np.array([np.cos(a), np.sin(a)*.82, 0]); c = np.array([0, .012, 0]); m = 'primo' if i % 2 else 'accento'; w = np.pi/n; P = [[c + np.array([np.sin(a + k*w*(1 - .0*t))*(.070 + .135*t), -np.cos(a + k*w)*(.070 + .115*t), 1.490 - .030*t - .10*t*t]) if t < .8 else c + (d*(.070 + .125*t) + u*k*w*.17*(1 - (t - .8)/.2) + np.array([0, 0, 1.490 - .030*t - .10*t*t - .02*(t - .8)*5])) for k in np.linspace(-1, 1, 5)] for t in np.linspace(0, 1, 8)]; r += [(m, o, {'w': poncho_w}) for o in stoffa('punta', P, .007)]; r.append(('oro', sfera(c + d*.200 + np.array([0, 0, 1.330]), .014, 8), {'w': poncho_w}))
    return r
def foglie():
    c = np.random.default_rng(6); r = []; (o,), P = manto(.135, .10, .52, righe=20); r.append(('scuro', manto(.128, .085, .58, righe=10, colonne=11)[0][0], M))
    for j in range(8):
        for i in range(9 - j % 2): a = P[min(19, 1 + int(j*2.35)), int((i + .5*(j % 2))/8*26)]; p = a + np.array([0, .008, .02]); d = _norm(np.array([c.uniform(-.25, .25), .28, -1])); r.append(('verde' if c.uniform() < .72 else 'accento' if c.uniform() < .5 else 'primo', tubo([p, p + d*.055 + np.array([0, .012, 0]), p + d*.125], lambda t: .002 + .027*np.sin(min(1, t**.8)*np.pi)**.9, 5, 6, piatto=.16, verso=(0, 1, .2)), M))
    return r + fermaglio('legno')
def pelle():
    r = []; (o,), P = manto(.150, .06, .74, righe=16, orlo=lambda q: .10*abs(np.sin(q*4.7))); r.append(('pelo', o, M)); c = np.random.default_rng(1)
    for j in range(6):
        for i in range(9): a = P[min(15, 1 + j*3), min(26, int((i + .5*(j % 2))/8.5*26))]; r.append(('pelo', ciocca('pelo', [a + np.array([0, .002, .02]), a + np.array([0, .028, -.02]), a + np.array([c.uniform(-.01, .01), .024, -.105])], .060, .013, lambda _: np.array([0, 1., 0]), 6), M))
    for s in (1, -1): r.append(('pelo', tubo([(.13*s, .03, 1.475), (.115*s, -.075, 1.44), (.050*s, -.125, 1.36), (.030*s, -.140, 1.27)], lambda t: .026*(1 - .45*t), 7, 13), {})); r += [('osso', scheggia((.030*s + k*.009, -.142, 1.262), (.030*s + k*.012, -.150, 1.228), .006, 4), {}) for k in (-1, 0, 1)]
    return r
def faretra():
    a, b = np.array([.10, .165, 1.05]), np.array([-.085, .170, 1.43]); d = _norm(b - a); r = [('cuoio', tornito(a, b, [(0, 0), (0, .046), (.5, .050), (1, .056), (1, .046), (.9, .044), (.9, 0)], 16), SCH), ('oro', tornito(b - d*.030, b - d*.004, [(0, .05), (0, .060), (1, .061), (1, .05)], 16), SCH)]; u = _norm(np.cross(d, (0, 1, 0))); w = np.cross(d, u)
    for i in range(6): q = i*1.05; p = b + (u*np.cos(q) + w*np.sin(q))*.028*(i > 0) - d*.03; e = p + d*(.17 + .015*(i % 3)); r.append(('legno', tubo([p, e], .0036, 5, 3), SCH)); r += [('accento' if k else 'chiaro', lastra([(0, 0), (.016, .012), (.016, .055), (0, .062)], .003, e - d*.06, (u*np.cos(k*2.1) + w*np.sin(k*2.1)), d), SCH) for k in range(3)]
    return r + [corda(gonfio(C.senza_testa, .020), [(-.12, .06, 1.42), (-.10, -.04, 1.44), (-.02, -.12, 1.33), (.08, -.12, 1.19), (.14, -.02, 1.12), (.11, .08, 1.13)], .024, 'cuoio', .005, 34)]
def farfalla():
    r = []
    for s in (1, -1):
        o_ = np.array([.030*s, .135, 1.30]); x, y = _norm(np.array([s, .42, 0])), np.array([0, .05, 1.]); su_ = np.array([(0, 0), (.06, .12), (.20, .30), (.36, .38), (.46, .33), (.45, .20), (.36, .08), (.20, .0)]); giu_ = np.array([(0, 0), (.18, -.01), (.32, -.05), (.36, -.16), (.28, -.29), (.20, -.35), (.15, -.26), (.07, -.13)])
        for c, m, q in ((su_, 'primo', 0), (giu_, 'secondo', .004)):
            i = c.mean(0); r += [('scuro', lastra(c, .006, o_ + np.array([0, q, 0]), x, y), SCH), (m, lastra(i + (c - i)*.80, .010, o_ + np.array([0, q, 0]), x, y), SCH), ('luce', lastra(i + np.c_[np.cos(np.arange(8)*np.pi/4), np.sin(np.arange(8)*np.pi/4)]*.045, .014, o_ + np.array([0, q, 0]), x, y), SCH)]
    return r
def catene():
    (o,), P = manto(.140, .10, .50, righe=20, orlo=lambda q: .05*np.cos(q*np.pi*2)); r = [('scuro', o, M), ('metallo', bordo_manto(P, -1, .006), M)]
    for k, (x0, z0, giu) in enumerate(((.085, 1.425, .11), (.10, 1.40, .19))):
        Q = filo(np.array([(-x0, -.085, z0), (-x0*.5, -.135, z0 - giu*.75), (0, -.150, z0 - giu), (x0*.5, -.135, z0 - giu*.75), (x0, -.085, z0)]), 17 + 4*k); Q = poggia(gonfio(C.senza_testa, .034), Q, .003)
        for i in range(len(Q) - 1): d = _norm(Q[i + 1] - Q[i]); n = np.array([0, -1., 0]); u = _norm(np.cross(d, n)); w = u if i % 2 else n; m_ = (Q[i] + Q[i + 1])/2; r.append(('metallo', tubo([m_ + d*np.cos(a)*.0115 + w*np.sin(a)*.007 for a in np.linspace(0, 2*np.pi, 9)[:-1]], .0024, 4, 9, chiuso=True), {}))
    return r + fermaglio('metallo', catena=False) + [('scuro', maglia('collo', colletto_(), (-.13, -.13, 1.41), (.13, .13, 1.53), .005, 480), {'w': collo_w})]
def corvo(): return ali('scuro', 'primo')
def sciarpa_lana(): r = [sciarpa('primo', 1100, .012)]; r += coda('primo', 1, .40, .045, .034, 10, .012, avanti=True); return r + [('chiaro', tubo([(.022 + .012*i, -.150, 1.045), (.022 + .012*i, -.152, 1.000)], .0042, 4, 3), {}) for i in range(5)] + [('chiaro', o, {}) for z in (1.16, 1.11) for o in griglia_telo(lambda u, t, z=z: np.array([.045 + .010*np.sin((1.44 - z)/.40*4) + u*.046, -.133 - .030*np.sin((1.44 - z)/.40*2.2), z - .018*t]), 2, 3, .010)]
PEZZI = [(n, f, {}) for n, f in (('Mantello di carta e sciarpa', ronin), ('Mantello reale', regale), ('Mantellina', mantellina), ('Mezzo mantello', mezzo), ('Mantello da viandante', pellegrino), ('Mantello strappato', strappato), ('Sciarpa lunga', sciarpone), ('Sciarpa di lana', sciarpa_lana), ('Poncho', poncho), ('Coda di rondine', rondine), ('Ali bianche', ali), ('Ali di corvo', corvo),
  ('Stendardo', stendardo), ('Corda sacra', shimenawa), ('Rotolo', rotolo), ('Velo celeste', velo), ('Colletto da giullare', giullare), ('Mantello di foglie', foglie), ('Pelle d\'orso', pelle), ('Faretra', faretra), ('Ali di farfalla', farfalla), ('Mantello con le catene', catene))]
