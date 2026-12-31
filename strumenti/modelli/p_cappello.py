"""Cappelli, elmi, maschere e altre cose da testa. capelli: 0 restano tutti, 1 sparisce la cima, 2 spariscono tutti."""
import numpy as np
from sarta import *
from sarta import _norm
from capelli import su_testa, fuori, K, RA
import completo
T = TESTA; cranio = ellisse(K, RA + .012)        # la testa con i capelli sotto
def intorno(z, largo, m, q=.0, spesso=.005, f=None, **k): return (m, anello(gonfio(f or cranio, q), z, largo, spesso, 0, 44, rx=.16, ry=.17, cy=.016, **k), T)
def cupola(alto=.014, taglio=1.70, n=900, m='primo', dietro=None): f = insieme(ellisse(K, RA + alto), lambda x, y, z: (taglio if dietro is None else taglio + (dietro - taglio)*np.clip((y + .02)/.10, 0, 1)) - z, .003); return (m, maglia('cupola', f, (0, -.16, 1.50), (.16, .18, 1.86), .0050, n, True), T)
def paglia(): return [({'paglia': 'paglia', 'vermiglio': 'accento', 'cuoio': 'cuoio'}[m], o, T) for m, o, k in completo.cappello_()]
def kabuto():
    r = [cupola(.016, 1.700, 900, 'primo')]; r += [('oro', nastro('costa', ellisse(K, RA + .016), [su_testa(az, g, .02) for g in (70, 40, 6)], .006, .004, 0, 14), T) for az in range(-75, 285, 30)]; r.append(('oro', sfera(K + np.array([0, 0, .130]), (.022, .022, .012), 12), T)); r.append(intorno(1.706, .024, 'secondo', .006))
    for i, (z0, z1, q) in enumerate(((1.705, 1.655, .010), (1.668, 1.615, .026), (1.628, 1.572, .044))): r.append(('primo', griglia_telo(lambda u, t, z0=z0, z1=z1, q=q: np.array([np.sin(u*2.0 + np.pi)*-(.118 + q + .020*t), .016 - np.cos(u*2.0 + np.pi)*(.130 + q + .020*t), z0 + (z1 - z0)*t]), 4, 17, .006), T)); r.append(('accento', tubo([np.array([np.sin(u*2.0 + np.pi)*-(.139 + q), .016 - np.cos(u*2.0 + np.pi)*(.151 + q), z1]) for u in np.linspace(-1, 1, 13)], .0042, 5, 30), T))
    r.append(('primo', griglia_telo(lambda u, t: np.array([np.sin(u*1.0)*(.120 + .040*t), .016 - np.cos(u*1.0)*(.130 + .050*t), 1.716 - .012*t]), 3, 13, .005), T))
    for s in (1, -1): r.append(('oro', tubo([(.018*s, -.128, 1.735), (.060*s, -.150, 1.790), (.085*s, -.150, 1.870), (.070*s, -.140, 1.960)], lambda t: .019*(1 - t)**.7 + .001, 6, 14, piatto=.35, verso=(0, 1, 0)), T)); r.append(('accento', nastro('laccio', C.testa_liscia, [(.090*s, .006, 1.68), (.084*s, -.004, 1.62), (.052*s, -.02, 1.553), (.002*s, -.045, 1.540)], .008, .004, .002, 16), T))
    r.append(('oro', sfera((0, -.146, 1.742), (.022, .010, .022), 12), T)); return r
def elmo():
    f = unione(.02, ellisse(K, RA + .014), solido((0, .010, 1.70), (0, .012, 1.548), av, [(0, .115, .128), (.5, .108, .122), (1, .100, .112)], tappo=.006)); f = meno(f, scatola((0, -.13, 1.612), (.066, .10, .066), .014), .006); f = meno(f, gonfio(C.testa, .004), .002)
    r = [('metallo', maglia('elmo', f, (0, -.18, 1.53), (.16, .18, 1.86), .0050, 1900, True), T)]; r.append(('oro', nastro('costa', ellisse(K, RA + .014), [su_testa(0, 62), su_testa(0, 30), su_testa(180, 10), su_testa(180, 60), su_testa(180, 92)], .012, .008, 0, 24), T))
    r += [('accento', tubo([(0, .10, 1.822), (0, .185, 1.875), (0, .255, 1.79), (0, .270, 1.66), (x, .255, 1.54)], lambda t: .012 + .024*np.sin(min(1, t*1.3)*np.pi*.62), 7, 14, piatto=.5, verso=(1, 0, 0)), T) for x in (-.02, .02)]; return r
def visiera():
    f = unione(.02, ellisse(K, RA + .014), solido((0, .006, 1.70), (0, .004, 1.548), av, [(0, .115, .128), (.5, .106, .122), (1, .094, .112)], tappo=.006)); becco = solido((0, 0, 1.690), (0, 0, 1.555), av, [(0, .100, .122), (.45, .092, .158), (1, .070, .112)], spigolo=1.7, tappo=.008); f = unione(.006, f, becco); f = meno(f, scatola((0, -.16, 1.644), (.070, .06, .0058), .002), .001)
    for z in (1.606, 1.590, 1.574): f = meno(f, specchio(scatola((.034, -.15, z), (.014, .06, .0032), .001)), .001)
    r = [('metallo', maglia('elmo', f, (0, -.20, 1.53), (.16, .18, 1.86), .0045, 2400, True), T), ('scuro', maglia('buio', gonfio(C.testa_liscia, .010), (0, -.14, 1.55), (.12, .15, 1.70), .008, 400, True), T)]
    for s in (1, -1): r += [('oro', sfera((.114*s, .012, 1.690), (.012, .020, .020), 10), T), ('primo', scheggia((.114*s, .03, 1.70), (.165*s, .13, 1.86), .030, 4, .2, .3, .25, (1, 0, 0)), T)]
    return r
def mago():
    b = np.array([0, .010, 1.722]); f = lambda t: b + np.array([.035*np.sin(t*2.6), .050*t*t*1.6, .40*t - .10*t**4]); r = [('primo', tubo([f(t) for t in np.linspace(0, 1, 7)], lambda t: .128*(1 - t)**.85*(1 + .05*np.sin(t*26)) + .004, 18, 22), T)]
    r.append(('primo', tornito(b + np.array([0, 0, -.004]), b + np.array([0, 0, .046]), [(.30, .118), (.10, .17), (.0, .235), (.18, .282), (.05, .235), (.05, .13)], 32), T)); r.append(('accento', tornito(b + np.array([0, .003, .006]), b + np.array([0, .003, .044]), [(0, .118), (0, .133), (1, .124), (1, .11)], 24), T)); r.append(('oro', tubo([(x, -.130 + .004*abs(x)*50*0, b[2] + z) for x, z in ((-.020, .006), (.020, .006), (.020, .044), (-.020, .044))], .0042, 5, 20, chiuso=True), T))
    return r
def cappuccio():
    f = unione(.05, ellisse((0, .030, 1.700), (.128, .142, .134)), ellisse((0, .115, 1.760), (.060, .080, .070)), solido((0, .024, 1.68), (0, .010, 1.470), av, [(0, .124, .130), (.6, .116, .118), (1, .135, .125)], tappo=.01)); f = meno(f, unione(.03, ellisse((0, -.080, 1.660), (.092, .150, .124)), ellisse((0, -.02, 1.50), (.075, .10, .09))), .010); f = meno(f, gonfio(C.testa, .010), .004)
    return [('primo', maglia('cappuccio', f, (0, -.18, 1.45), (.18, .24, 1.87), .0060, 1900, True), {'w': lambda P: {'Testa': passa(P[:, 2], 1.48, 1.56), 'Petto': 1 - passa(P[:, 2], 1.48, 1.56)}})]
def fascia():
    r = [intorno(lambda a: 1.700 + .012*np.cos(np.radians(a))*-1 + .010, .034, 'accento', -.004)]
    for s in (1, -1): r.append(('accento', griglia_telo(lambda u, t, s=s: np.array([.012*s + .05*s*t + u*(.014 + .006*t), .140 + .10*t + .02*np.sin(t*6 + s), 1.712 - .24*t + .03*np.sin(t*4)]), 12, 4, .004), T))
    r.append(('accento', sfera((0, .143, 1.712), (.018, .012, .016), 8), T)); r.append(('metallo', lastra([(-.045, -.014), (.045, -.014), (.045, .014), (-.045, .014)], .006, (0, -.1235, 1.706), (1, 0, 0), (0, .15, 1)), T)); return r
def _faccia(z0, z1, q, f=None): return insieme(insieme(gonfio(f or C.testa_liscia, q), lambda x, y, z: np.maximum(z - z1, z0 - z), .002), piano((0, -.005, 1.6), (0, 1, 0)), .003)
def volpe(lato=True):
    f = unione(.02, ellisse((0, -.030, 1.660), (.088, .070, .098)), capsula((0, -.08, 1.632), (0, -.140, 1.612), .034, .014)); f = insieme(meno(f, ellisse((0, .012, 1.655), (.092, .082, .115)), .003), piano((0, -.012, 1.6), (0, 1, 0)), .003); p = [('chiaro', maglia('volpe', f, (0, -.18, 1.54), (.11, .02, 1.79), .0040, 1300, True))]
    for s in (1, -1): p += [('chiaro', scheggia((.056*s, -.040, 1.720), (.080*s, -.030, 1.835), .030, 5, .2, .2, .45, (0, 1, 0))), ('accento', scheggia((.057*s, -.052, 1.728), (.077*s, -.042, 1.810), .018, 4, .2, .2, .35, (0, 1, 0))), ('scuro', tratto_su(f, [(.022*s, 1.652), (.045*s, 1.664), (.068*s, 1.680)], .010)), ('accento', tratto_su(f, [(.030*s, 1.690), (.050*s, 1.700), (.066*s, 1.716)], .008)), ('accento', tratto_su(f, [(.040*s, 1.622), (.060*s, 1.630)], .007)), ('accento', tratto_su(f, [(.038*s, 1.608), (.056*s, 1.612)], .006))]
    p.append(('scuro', sfera((0, -.152, 1.614), (.010, .008, .008), 8))); p.append(('accento', tratto_su(f, [(0, 1.735), (0, 1.700)], .012)))
    if lato:  # di lato sulla testa
        a = np.radians(68); R = np.array([[np.cos(a), -np.sin(a), 0], [np.sin(a), np.cos(a), 0], [0, 0, 1]]); I = np.array([[1, 0, 0], [0, np.cos(.35), np.sin(.35)], [0, -np.sin(.35), np.cos(.35)]]); c = np.array([0, .012, 1.66]); M = R @ I; k = K + np.array([.018, -.004, .034]); p = [(m, trasforma(o, M, k - M @ c)) for m, o in p]; p.append(('accento', nastro('laccio', gonfio(cranio, -.002), [K + np.array([np.sin(q)*.16, -np.cos(q)*.17, .02 + .045*np.sin(q)]) for q in np.radians(np.linspace(0, 360, 40))], .008, .004, 0, 44, True)))
    return [(m, o, T) for m, o in p]
def tratto_su(f, Q, largo, alto=.0015):
    import viso; q = filo(np.array([(x, 0, z) for x, z in Q], float), 12) if len(Q) > 2 else np.linspace((Q[0][0], 0, Q[0][1]), (Q[1][0], 0, Q[1][1]), 8); T_ = _norm(np.gradient(q, axis=0)); B = np.stack([-T_[:, 2], T_[:, 0]], 1); n = len(q); g = (np.sqrt(np.maximum(0, np.sin(np.linspace(0, 1, n)**.7*np.pi)))*largo/2 + .0002); X = np.concatenate([q[:, 0] + B[:, 0]*g*s for s in (-1, 0, 1)]); Z = np.concatenate([q[:, 2] + B[:, 1]*g*s for s in (-1, 0, 1)])
    o = da_punti('segno', C.appoggia(f, X, Z, alto), [(r*n + i, r*n + i + 1, (r + 1)*n + i + 1, (r + 1)*n + i) for r in range(2) for i in range(n - 1)]); N = np.tile([0., -1., 0.], (len(X), 1)); facce_fuori(o.data, N); liscia(o.data, N); return o
def volpe_viso(): return [(m, trasforma(o, np.eye(3), (0, -.012, 0)), k) for m, o, k in volpe(False)] + [('accento', nastro('laccio', gonfio(cranio, -.004), [K + np.array([np.sin(q)*.16, -np.cos(q)*.17, -.010]) for q in np.radians(np.linspace(75, 285, 26))], .008, .004, 0, 28), T)]
def oni():
    f = _faccia(1.545, 1.622, .010); f = insieme(f, lambda x, y, z: z - (1.594 + .9*np.maximum(np.abs(x) - .030, 0) + .012*np.exp(-(x/.016)**2)), .002); r = [('primo', maglia('mascella', unione(.010, f, insieme(capsula((0, -.095, 1.605), (0, -.108, 1.600), .012, .014), piano((0, 0, 1.592), (0, 0, -1)), .003)), (0, -.15, 1.53), (.10, .02, 1.66), .0036, 1100, True), T)]
    r.append(('scuro', tratto_su(f, [(-.040, 1.578), (0, 1.572), (.040, 1.578)], .014), T))
    for x in (-.030, -.018, -.006, .006, .018, .030): y = float(C.appoggia(f, [x], [1.577], .002)[0][1]); a = abs(x) > .02; r.append(('chiaro', scheggia((x, y + .004, 1.572 if a else 1.584), (x, y - .006, 1.604 if a else 1.572), .0060 if a else .0048, 4), T))
    for s in (1, -1): r.append(('accento', nastro('laccio', gonfio(C.testa_liscia, .004), [(.080*s, -.02, 1.625), (.094*s, .02, 1.632), (.07*s, .09, 1.64), (.0, .12, 1.645)], .008, .004, .004, 18), T))
    return r
def corona():
    c = np.array([0, .014, 1.752]); n = 48; r = [('oro', tornito(c, c + np.array([0, .004, .030]), [(0, .108), (0, .119), (.5, .121), (1, .121), (1, .110)], 32), T)]
    for i in range(8): a = i*np.pi/4; d = np.array([np.sin(a), -np.cos(a), 0]); b = c + d*.115 + np.array([0, 0, .026]); alto = .070 if i == 0 else .050; r.append(('oro', scheggia(b, b + d*.012 + np.array([0, 0, alto]), .026, 4, 0, .25, .25, d), T)); r.append(('oro', sfera(b + d*.012 + np.array([0, 0, alto]), .0075, 8), T)); r.append(('accento' if i % 2 == 0 else 'chiaro', sfera(c + d*.121 + np.array([0, 0, .015]), (.009, .009, .010), 8), T))
    return r
def tricorno():
    b = np.array([0, .012, 1.735])
    def f(u, t): a = u*np.pi; k = .5 + .5*np.cos(3*a); r = .118 + (.10 + .055*k)*t; return b + np.array([np.sin(a)*r, -np.cos(a)*r, (.085*(1 - k) + .010)*t**1.5])
    r = [cupola(.018, 1.725, 700, 'primo'), ('primo', griglia_telo(f, 6, 49, .006), T)]; r.append(('oro', tubo([f(u, 1) for u in np.linspace(-1, 1, 37)[:-1]], .0052, 5, 60, chiuso=True), T)); r.append(('chiaro', tubo([f(.36, .55), f(.40, .9) + np.array([.03, .05, .07]), f(.45, 1) + np.array([.06, .14, .09]), f(.5, 1) + np.array([.05, .22, .03])], lambda t: .004 + .026*np.sin(min(1, t*1.05)*np.pi)**.7, 7, 16, piatto=.25, verso=(1, 0, .4)), T)); r.append(('oro', sfera(f(.36, .75), (.014, .014, .014), 8), T)); return r
def basco(): f = unione(.02, ellisse((.022, .018, 1.782), (.142, .146, .044), (norma(v(1, 0, -.22)), v(0, 1, 0), norma(v(.22, 0, 1)))), insieme(ellisse(K, RA + .024), piano((0, 0, 1.738), (0, 0, -1)), .003)); return [("primo", maglia("basco", f, (-.15, -.16, 1.70), (.20, .20, 1.86), .0055, 1000), T), intorno(1.742, .018, "accento", .013), ('primo', tubo([(.02, .018, 1.822), (.026, .020, 1.850)], .005, 6), T)]
def berretto(): f = insieme(unione(.02, ellisse(K + v(0, .006, .012), RA + .027), ellisse((0, .070, 1.790), (.080, .080, .060))), lambda x, y, z: 1.705 - z - .0*y, .003); return [('primo', maglia('berretto', f, (0, -.16, 1.69), (.17, .20, 1.88), .0052, 900, True), T), intorno(1.720, .040, "accento", .016, .010), ('chiaro', sfera((0, .085, 1.868), .034, 9), T)]
def gatto():
    r = [('scuro', tubo([(np.sin(a)*.112, .006, 1.694 + np.cos(a)*.124) for a in np.linspace(-1.5, 1.5, 11)], .0065, 6, 24, piatto=.6), T)]
    for s in (1, -1): r += [('primo', scheggia((.062*s, .008, 1.785), (.092*s, .000, 1.895), .040, 5, .3, .15, .45, (0, 1, 0)), T), ('petalo', scheggia((.063*s, -.008, 1.793), (.089*s, -.012, 1.872), .025, 4, .3, .15, .25, (0, 1, 0)), T)]
    return r
def corna():
    r = []
    for s in (1, -1): r.append(('osso', tubo([(.060*s, -.052, 1.765), (.105*s, -.070, 1.815), (.135*s, -.050, 1.880), (.120*s, -.010, 1.950)], lambda t: .024*(1 - t)**.8*(1 + .07*np.sin(t*46)) + .001, 8, 22), T)); r.append(('accento', tornito((.056*s, -.050, 1.758), (.070*s, -.055, 1.775), [(0, .02), (0, .029), (1, .028), (1, .02)], 12), T))
    return r
def aureola(): c = np.array([0, .035, 1.925]); r = [('luce', tubo([c + np.array([np.cos(a)*.125, np.sin(a)*.125, .020*np.sin(a)]) for a in np.linspace(0, 2*np.pi, 25)[:-1]], .0075, 7, 40, chiuso=True), T)]; return r + [('oro', scheggia(c + np.array([np.cos(a), np.sin(a), .16*np.sin(a)])*.137, c + np.array([np.cos(a), np.sin(a), .16*np.sin(a)])*.185, .011, 4), T) for a in np.arange(12)*np.pi/6]
def cilindro(): b = np.array([.006, .012, 1.735]); d = _norm(np.array([.10, .02, 1.])); return [('primo', tornito(b, b + d*.215, [(.03, .10), (.0, .185), (.05, .190), (.06, .122), (.5, .112), (.94, .126), (1, .122), (1, .0)], 32), T), ('accento', tornito(b + d*.012, b + d*.055, [(0, .110), (0, .124), (1, .121), (1, .108)], 28), T), ('oro', tubo([b + d*.03 + np.array([.118, -.02, 0]), b + d*.12 + np.array([.150, .02, 0]), b + d*.20 + np.array([.150, .09, 0])], lambda t: .003 + .015*np.sin(t*np.pi)**.8, 6, 12, piatto=.25, verso=(1, 0, 0)), T)]
def turbante():
    r = [cupola(.012, 1.735, 500, 'accento')]
    for i, (z, q, g) in enumerate(((1.728, .010, .030), (1.752, .014, .031), (1.778, .008, .030), (1.800, -.006, .027))): s = 1 if i % 2 else -1; r.append(('primo' if i % 2 == 0 else 'secondo', tubo([K + np.array([np.sin(a)*(RA[0] + q)*np.sqrt(max(.1, 1 - ((z - K[2])/.15)**2)), -np.cos(a)*(RA[1] + q)*np.sqrt(max(.1, 1 - ((z - K[2])/.15)**2)), z - K[2] + s*.017*np.cos(a)]) for a in np.linspace(0, 2*np.pi, 19)[:-1]], g, 8, 28, piatto=1), T))
    r += [('oro', sfera((0, -.150, 1.755), (.020, .012, .024), 10), T), ('luce', sfera((0, -.160, 1.755), (.011, .008, .014), 8), T), ('chiaro', tubo([(0, -.146, 1.775), (0, -.150, 1.85), (.012, -.115, 1.91)], lambda t: .003 + .020*np.sin(t*np.pi)**.7, 7, 12, piatto=.25, verso=(0, 1, 0)), T)]; return r
def fiori():
    r = [('verde', tubo([(np.sin(a)*.118, .016 - np.cos(a)*.128, 1.745 + .010*np.cos(a)*-1) for a in np.linspace(0, 2*np.pi, 19)[:-1]], .0085, 6, 36, chiuso=True), T)]
    for i in range(11):
        a = i*2*np.pi/11; d = np.array([np.sin(a), -np.cos(a)*1.08, .25]); d = _norm(d); c = np.array([np.sin(a)*.126, .016 - np.cos(a)*.136, 1.752 - .010*np.cos(a)]); u = _norm(np.cross(d, (0, 0, 1))); w = np.cross(u, d); k = .8 if i % 2 else 1.1; m = ('petalo', 'chiaro', 'accento')[i % 3]
        r += [(m, sfera(c + d*.008 + (u*np.cos(q) + w*np.sin(q))*.016*k, (.013*k, .010*k, .005), 6, (u*np.cos(q) + w*np.sin(q), -u*np.sin(q) + w*np.cos(q), d)), T) for q in np.arange(5)*2*np.pi/5]; r.append(('oro', sfera(c + d*.014, .0075*k, 6), T))
        if i % 2: r.append(('verde', sfera(c + w*-.022, (.020, .008, .004), 6, (_norm(u - w*.5), w, d)), T))
    return r
def occhialoni():
    f = gonfio(cranio, -.004); r = [('cuoio', anello(f, lambda a: 1.722 + .004*np.cos(np.radians(a)), .022, .005, 0, 44, rx=.16, ry=.17, cy=.016), T)]
    for s in (1, -1): c = np.array([.040*s, -.110, 1.735]); d = _norm(np.array([.30*s, -1, .28])); r += [('oro', tornito(c, c + d*.030, [(0, .020), (0, .036), (.8, .037), (1, .033), (.7, .028)], 18), T), ('luce', tornito(c, c + d*.024, [(0, .001), (0, .031), (.8, .029), (1, .001)], 16), T)]
    r.append(('cuoio', tubo([(-.014, -.134, 1.738), (.014, -.134, 1.738)], .007, 6), T)); return r
def cowboy():
    b = np.array([0, .014, 1.732]); f = lambda u, t: b + np.array([np.sin(u*np.pi)*(.118 + (.105 + .02*abs(np.sin(u*np.pi)))*t), -np.cos(u*np.pi)*(.128 + .100*t), .085*t**1.8*np.sin(u*np.pi)**2*1.0 - .022*t*np.cos(u*np.pi)**2]); g = insieme(ellisse(K + v(0, 0, .016), RA + v(.016, .016, .040)), piano((0, 0, 1.728), (0, 0, -1)), .004); g = meno(g, capsula((0, -.11, 1.875), (0, .11, 1.880), .030), .03); g = meno(g, specchio(ellisse((.080, -.095, 1.850), (.035, .05, .045))), .025)
    return [('primo', maglia('corona', g, (0, -.16, 1.71), (.16, .19, 1.90), .0055, 900, True), T), ('primo', griglia_telo(f, 6, 41, .006), T), intorno(1.742, .022, 'accento', .012), ('oro', sfera((0, -.150, 1.744), (.013, .007, .013), 8), T)]
def cuffie():
    r = [('scuro', tubo([(np.sin(a)*.122, .014, 1.690 + np.cos(a)*.136) for a in np.linspace(-1.55, 1.55, 11)], .010, 6, 24, piatto=.5, verso=(0, 1, 0)), T), ('primo', tubo([(np.sin(a)*.128, .014, 1.690 + np.cos(a)*.143) for a in np.linspace(-.8, .8, 9)], .014, 6, 18, piatto=.45, verso=(0, 1, 0)), T)]
    for s in (1, -1): a, b = np.array([.096*s, .016, 1.650]), np.array([.140*s, .016, 1.654]); r += [('primo', tornito(a, b, [(0, .02), (0, .038), (.5, .043), (.9, .040), (1, .030), (1, .001)], 18), T), ('luce', tornito(b - (b - a)*.05, b + (b - a)*.06, [(0, .022), (1, .021), (1, .001)], 14), T)]
    return r
def lupo():
    f = unione(.03, ellisse(K + v(0, .006, .022), RA + .020), ellisse((0, -.110, 1.790), (.056, .080, .040))); f = insieme(f, lambda x, y, z: 1.735 - z + .55*np.maximum(-y - .08, 0) - .9*np.maximum(y, 0), .006); r = [('pelo', maglia('lupo', f, (0, -.21, 1.55), (.17, .19, 1.88), .0055, 1300, True), T), ('scuro', sfera((0, -.188, 1.797), (.016, .012, .012), 8), T)]
    for s in (1, -1):
        r += [('pelo', scheggia((.070*s, .010, 1.810), (.100*s, .030, 1.915), .038, 5, .3, .2, .5, (0, 1, 0)), T), ('luce', sfera((.044*s, -.125, 1.815), (.010, .007, .006), 6), T), ('chiaro', scheggia((.034*s, -.158, 1.770), (.036*s, -.160, 1.738), .007, 4), T)]
        for i in range(4): r.append(('pelo', ciocca('pelo', [(.104*s, .0 + i*.034, 1.720), (.122*s, .010 + i*.036, 1.665), (.120*s, .015 + i*.034, 1.600 - .01*i)], .040, .014, lambda p, s=s: _norm(np.array([s, .3, 0.])), 8), T))
    return r
def alloro():
    r = [('oro', tubo([(np.sin(a)*.114, .016 - np.cos(a)*.126, 1.735 + .022*(1 - np.cos(a))/2) for a in np.linspace(.35, 2*np.pi - .35, 19)], .0052, 5, 34), T)]
    for i in range(11):
        for s in (1, -1):
            a = (.30 + .235*i)*s; b = np.array([np.sin(a)*.116, .016 - np.cos(a)*.128, 1.737 + .022*(1 - np.cos(a))/2]); f = _norm(np.array([np.sin(a), -np.cos(a), 0])); d = _norm(np.array([-np.cos(a)*s, -np.sin(a)*s, .0]))
            r += [('oro', tubo([b, b + d*.026 + f*.012 + np.array([0, 0, .018*k]), b + d*.056 + f*.010 + np.array([0, 0, .030*k])], lambda t: .002 + .0125*np.sin(min(1, t**.85)*np.pi)**.9, 5, 6, piatto=.28, verso=f), T) for k in (1, -.35)]
    return r + [('luce', sfera((0, -.116, 1.738), (.012, .008, .012), 10), T), ('oro', tornito((0, -.108, 1.738), (0, -.115, 1.738), [(0, 0), (0, .019), (1, .017), (1, 0)], 12), T)]
PEZZI = [('Cappello di paglia', paglia, {'capelli': 1}), ('Elmo da samurai', kabuto, {'capelli': 1}), ('Elmo da soldato', elmo, {'capelli': 2}), ('Elmo con visiera', visiera, {'capelli': 2}), ('Cappello da mago', mago, {'capelli': 1}), ('Cappuccio', cappuccio, {'capelli': 2}), ('Fascia da ninja', fascia, {}),
  ('Maschera di volpe di lato', volpe, {}), ('Maschera di volpe', volpe_viso, {}), ('Maschera da oni', oni, {}), ('Corona', corona, {'capelli': 1}), ('Tricorno', tricorno, {'capelli': 1}), ('Basco', basco, {'capelli': 1}), ('Berretto di lana', berretto, {'capelli': 1}), ('Orecchie di gatto', gatto, {}), ('Corna', corna, {}), ('Aureola', aureola, {}),
  ('Cilindro', cilindro, {'capelli': 1}), ('Turbante', turbante, {'capelli': 1}), ('Corona di fiori', fiori, {}), ('Occhialoni', occhialoni, {}), ('Cappello da cowboy', cowboy, {'capelli': 1}), ('Cuffie', cuffie, {}), ('Testa di lupo', lupo, {'capelli': 1}), ('Alloro d\'oro', alloro, {'capelli': 1})]
