"""Spallacci e altre cose sulle spalle. Si costruisce la sinistra e si copia, quando servono tutte e due."""
import numpy as np
from sarta import *
from sarta import _norm
from p_armatura import dal_ronin
import completo as R_
SP, D_, FU = np.array(SPALLA, float), np.array(D, float), -np.array(PALMO, float); LATO = np.array([0, 1., 0]); SU = _norm(FU*.55 + np.array([0, 0, .8]))
W = {'w': lambda P: {'Clavicola.S': np.full(len(P), .45), 'Braccio.S': np.full(len(P), .55)}}
def guscio(m, r, t0, t1, n=520, apre=0.0, meta=.012):
    a, b = SP + D_*t0, SP + D_*t1; g = solido(a, b, av, [(0, r*.80, r*.80), (.45, r*.96, r*.96), (1, r + apre, r + apre)], tappo=.003); f = meno(g, solido(a - D_*.03, b + D_*.03, av, [(0, r*.62, r*.62), (.03/(np.linalg.norm(b - a) + .06), r*.80 - .010, r*.80 - .010), (.55, r*.96 - .009, r*.96 - .009), (1, r + apre - .008, r + apre - .008)], tappo=.002), .001); f = insieme(f, piano(SP + FU*meta, PALMO), .004); return (m, maglia('guscio', f, tuple(np.minimum(a, b) - .15), tuple(np.maximum(a, b) + .15), .0048, n), W), g
def bordo(m, g, t, r, largo=.011, k=78): return (m, nastro('bordo', g, [SP + D_*t + FU*np.cos(q)*r + LATO*np.sin(q)*r for q in np.radians(np.linspace(-k, k, 20))], largo, .005, 0, 22), W)
def tonda(m, c=.020, r=(.092, .088, .080), n=700, taglio=.010): f = ellisse(SP + D_*c + FU*.004, r, (D, (0, 1, 0), PALMO)); f = insieme(f, piano(SP + FU*taglio, PALMO), .004); f = meno(f, gonfio(ellisse(SP + D_*c + FU*.004, r, (D, (0, 1, 0), PALMO)), -.010), .001); return (m, maglia('cupola', f, tuple(SP - .14), tuple(SP + .16), .0048, n), W), ellisse(SP + D_*c + FU*.004, r, (D, (0, 1, 0), PALMO))
def sulla(f, l, s, alto=0.0): p = poggia(f, [SP + D_*l + LATO*s + FU*.10], alto)[0]; return p, normali(f, p[None])[0]
P_ = lambda *p: coppia(list(p))

def ronin(): return dal_ronin(R_.spalle_())
def singolo():
    r = []; 
    for i, (t0, t1, q) in enumerate(((-.05, .035, .100), (.020, .085, .106), (.070, .130, .110))): g, f = guscio('primo' if i != 1 else 'secondo', q, t0, t1); r += [g, bordo('oro', f, t1 - .006, q)]
    e = sulla(tonda('primo')[1], .0, 0)[0]; r.append(('oro', sfera(SP + D_*-.005 + FU*.098, (.020, .020, .012), 10, (D_, LATO, FU)), W)); r.append(('cuoio', nastro('cinghia', gonfio(C.senza_testa, .022), [(.13, -.07, 1.41), (.05, -.12, 1.33), (-.06, -.13, 1.21), (-.14, -.05, 1.12), (-.12, .07, 1.14), (.0, .12, 1.27), (.10, .08, 1.40), (.14, .02, 1.45)], .026, .005, 0, 46), {})); return r
def cavaliere(): (g, f), (h, k) = tonda('metallo'), guscio('metallo', .096, .055, .125); return P_(g, h, bordo('oro', k, .118, .096), ('oro', nastro('costa', f, [SP + D_*l + FU*.1 for l in np.linspace(-.05, .09, 6)], .014, .009, 0, 12), W), ('oro', sfera(sulla(f, .02, 0, .004)[0], .013, 8), W))
def spuntoni(): g, f = tonda('scuro'); return P_(g, *[('metallo', scheggia(p - n*.006, p + _norm(n + D_*.1)*a, .017, 6, .2, .12), W) for l, s, a in ((.02, 0, .115), (-.02, .035, .075), (-.02, -.035, .075), (.065, .032, .075), (.065, -.032, .075)) for p, n in [sulla(f, l, s)]])
def pelo():
    r = []; f = ellisse(SP + D_*.010 + FU*.004, (.100, .094, .074), (D, (0, 1, 0), PALMO))
    for j, l in enumerate((.075, .035, -.010, -.055)):
        for i in range(6): s = (-.075 + .030*i)*(1 - .1*j) + (.012 if j % 2 else 0); p, n = sulla(f, l, s, -.006); r.append(('pelo', ciocca('pelo', [p - D_*.030, p + n*.018, p + n*.012 + D_*.062 + LATO*s*.25], .050, .015, lambda _, n=n: n, 6), W))
    return coppia(r) + [('oro', sfera((0, -.112, 1.375), (.018, .010, .018), 10), {}), ('cuoio', nastro('cinghia', gonfio(C.senza_testa, .018), [(-.12, -.07, 1.43), (-.06, -.11, 1.39), (0, -.12, 1.375), (.06, -.11, 1.39), (.12, -.07, 1.43)], .014, .005, 0, 22), {})]
def sode():
    r = []; 
    for i in range(5): z0 = SP + np.array([.060 + .012*i, 0, .040 - .046*i]); r += [('primo', scatola_l(z0, .080, .026, .006), {'w': lambda P: {'Clavicola.S': np.full(len(P), .3), 'Braccio.S': np.full(len(P), .7)}}), ('accento', tubo([z0 + np.array([.010, y, .010]) for y in (-.074, 0, .074)], .0034, 5, 8), {'w': lambda P: {'Clavicola.S': np.full(len(P), .3), 'Braccio.S': np.full(len(P), .7)}})]
    r.append(('oro', scatola_l(SP + np.array([.048, 0, .072]), .078, .010, .008), W)); return coppia(r)
def scatola_l(c, l, h, s): return maglia('lamina', scatola(c, (s, l, h), .004), tuple(np.array(c) - (.03, l + .02, h + .02)), tuple(np.array(c) + (.03, l + .02, h + .02)), .005, 180)
def teschi():
    c = SP + D_*.018 + FU*.030; f = unione(.018, ellisse(c, (.062, .066, .058)), scatola(c + v(.018, -.030, -.040), (.030, .030, .020), .010)); r = [('osso', maglia('teschio', f, tuple(c - .12), tuple(c + .12), .0045, 800), W)]
    for s in (-1, 1): r.append(('scuro', sfera(c + np.array([.020 + .022*s, -.058 + .006*s, .002]), (.015, .012, .016), 8), W)); r.append(('osso', tubo([c + np.array([.0 + .045*s, .0, .042]), c + np.array([.03 + .075*s, -.01, .085]), c + np.array([.03 + .07*s, -.03, .135])], lambda t: .015*(1 - t)**.8 + .001, 7, 10), W))
    for i in range(4): r.append(('osso', scheggia(c + np.array([.002 + .012*i, -.058, -.050]), c + np.array([.002 + .012*i, -.062, -.074]), .006, 4), W))
    return coppia(r)
def ali():
    r = [tonda('oro', .010, (.074, .074, .066), 480)[0]]
    for i in range(6): a = np.radians(20 + 21*i); b = SP + FU*.050 + LATO*.02; d = np.array([.62*np.cos(a) + .10, .62, .85*np.sin(a) + .05]); d = _norm(d); l = .19 - .017*abs(i - 3); r.append(('chiaro', tubo([b, b + d*l*.55 + np.array([.012, 0, .012]), b + d*l], lambda t: .004 + .021*np.sin(min(1, t*1.02)*np.pi)**.6, 6, 11, piatto=.30, verso=(.4, -1, .3)), W))
    return coppia(r)
def cristalli():
    g, f = tonda('secondo', .014, (.080, .076, .068), 480); c = np.random.default_rng(8); return P_(g, *[('luce' if i % 4 == 1 else 'primo', scheggia(p - n*.012, p + _norm(n + np.array([.1, 0, .35]))*a, q, 5, c.uniform(0, 1), .35), W) for i, (l, s, a, q) in enumerate(((0, 0, .165, .030), (.045, .030, .105, .024), (.045, -.032, .115, .025), (-.040, .030, .095, .022), (-.040, -.028, .10, .022), (.075, 0, .075, .020))) for p, n in [sulla(f, l, s)]])
def rocce():
    c = np.random.default_rng(4); f = ellisse(SP + D_*.012, (.082, .078, .068), (D, (0, 1, 0), PALMO)); r = [tonda('pietra', .012, (.082, .078, .068), 380)[0]]
    for l, s in ((0, 0), (.05, .035), (.05, -.035), (-.045, .035), (-.045, -.03), (.075, 0), (0, .06), (0, -.06)): p, n = sulla(f, l, s, -.014); r.append(('pietra', scheggia(p, p + _norm(n + c.uniform(-.3, .3, 3))*.062, .040, 5, c.uniform(0, 1), .5, .9), W))
    return coppia(r + [('verde', sfera(sulla(f, -.02, .02, .030)[0], (.026, .022, .010), 7), W)])
def piume():
    f = ellisse(SP + D_*.008, (.090, .086, .068), (D, (0, 1, 0), PALMO)); r = []
    for j, l in enumerate((.070, .030, -.012, -.05)):
        for i in range(7): s = -.078 + .026*i; p, n = sulla(f, l, s*(1 - .08*j), .0); r.append(('primo' if j % 2 == 0 else 'secondo', tubo([p - D_*.02, p + n*.014 + D_*.03, p + D_*(.095 - .010*j) + n*.004 + LATO*s*.3], lambda t: .003 + .017*np.sin(min(1, t*1.03)*np.pi)**.7, 5, 8, piatto=.3, verso=n), W))
    return coppia(r + [('oro', sfera(sulla(f, -.065, 0, .006)[0], .016, 8), W)])
def spalline():
    b = SP + np.array([-.010, 0, .066]); r = [('oro', maglia('spallina', insieme(ellisse(b + np.array([.012, 0, -.004]), (.075, .060, .017), (norma(v(1, 0, -.42)), v(0, 1, 0), norma(v(.42, 0, 1)))), piano(b - np.array([.055, 0, 0]), (-1, 0, 0)), .003), tuple(b - .1), tuple(b + .1), .0045, 420), W)]
    for i in range(15): q = np.radians(-88 + 12.6*i); p = b + np.array([.018 + np.cos(q)*.062, np.sin(q)*.056, -.020 - .018*np.cos(q)]); r.append(('oro', tubo([p, p + np.array([.010*np.cos(q), .004*np.sin(q), -.030]), p + np.array([.012*np.cos(q), .004*np.sin(q), -.062])], .0062, 5, 5), W))
    return coppia(r + [('accento', sfera(b + np.array([.010, 0, .014]), (.014, .014, .006), 8), W)])
def cuoio(): (g, f), (h, k) = guscio('cuoio', .098, -.045, .055), guscio('cuoio', .104, .040, .110); return P_(g, h, bordo('scuro', f, .049, .098), bordo('scuro', k, .104, .104), *[('metallo', sfera(poggia(k2, [SP + D_*l + FU*np.cos(q)*.1 + LATO*np.sin(q)*.1], .003)[0], .0075, 6), W) for k2, l in ((f, .030), (k, .086)) for q in np.radians((-60, -30, 0, 30, 60))])
def drago():
    f = ellisse(SP + D_*.018, (.092, .088, .074), (D, (0, 1, 0), PALMO)); r = [tonda('secondo', .018, (.092, .088, .074), 420)[0]]
    for j in range(4):
        for i in range(5 - (j == 0)): s = (-.056 + .028*i + (.014 if j == 0 else .0) + (.0 if j % 2 else .010))*(1.12); p, n = sulla(f, -.050 + .036*j, s, .003); y = _norm(D_ + n*-.10); y = _norm(y - n*(y @ n)*.6); r.append(('primo', lastra([(-.020, -.014), (0, -.020), (.020, -.014), (.017, .018), (0, .040), (-.017, .018)], .008, p + n*.003, _norm(np.cross(y, n)), y), W))
    return coppia(r + [('osso', scheggia(p, p + _norm(n + D_*.4)*.07, .014, 5), W) for p, n in [sulla(f, -.045, 0)]])
def conchiglie():
    r = []; b = SP + FU*.020 - D_*.045
    for i in range(9): q = np.radians(-72 + 18*i); d = _norm(D_*np.cos(q) + LATO*np.sin(q)); r.append(('petalo' if i % 2 else 'chiaro', tubo([b + FU*.030, b + d*.075 + FU*.072, b + d*.150 + FU*(.030 - .02*abs(np.sin(q)))], lambda t: .006 + .017*t**.7 if t < .93 else .012, 7, 9), W))
    return coppia(r + [('oro', sfera(b + FU*.040, .017, 9), W)])
def ossa_():
    r = []; 
    for i in range(4): l = -.045 + .040*i; r.append(('osso', tubo([SP + D_*l + FU*np.cos(q)*(.094 + .004*i) + LATO*np.sin(q)*(.090 + .004*i) for q in np.radians(np.linspace(-95, 95, 9))], lambda t: .004 + .0085*np.sin(t*np.pi)**.5, 6, 14), W))
    r += [('osso', sfera(SP + D_*(-.045 + .040*i) + FU*(.098 + .004*i), (.014, .014, .012), 7), W) for i in range(4)]; return coppia(r + [('osso', scheggia(SP + D_*-.02 + FU*.095, SP + D_*-.02 + FU*.13 + np.array([.03, 0, .12]), .017, 6), W)])
def fiamme():
    g, f = tonda('scuro', .014, (.080, .076, .068), 420); r = [g]
    for i, (l, s, a) in enumerate(((0, 0, .19), (.04, .035, .13), (.04, -.035, .14), (-.035, .032, .13), (-.035, -.03, .125), (.07, .0, .11))): p, n = sulla(f, l, s, -.004); r.append(('accento' if i % 2 == 0 else 'oro', tubo([p, p + n*a*.35 + LATO*.012, p + n*a*.45 + np.array([0, -.014, a*.38]), p + n*a*.42 + np.array([0, .010, a*.80])], lambda t: .027*(1 - t)**.75*(1 + .25*np.sin(t*7)) + .0008, 6, 13), W))
    return coppia(r)
def dischi(): c = SP + np.array([.060, 0, .020]); n = _norm(np.array([1., 0, .42])); return P_(('metallo', tornito(c, c + n*.030, [(0, .02), (0, .094), (.2, .098), (.45, .082), (.55, .078), (.85, .030), (1, .0)], 26), W), ('primo', tornito(c + n*.010, c + n*.020, [(0, .05), (.4, .078), (1, .070), (1, .04)], 26), W), ('oro', sfera(c + n*.030, (.018, .018, .010), 10), W), ('oro', tubo([c + n*.004 + (LATO*np.cos(a) + np.cross(n, LATO)*np.sin(a))*.097 for a in np.linspace(0, 2*np.pi, 21)[:-1]], .005, 5, 32, chiuso=True), W))
def bandoliera():
    g = gonfio(C.senza_testa, .026); r = []
    for s in (1, -1): r.append(('cuoio', nastro('cinghia', g, [(.115*s, -.05, 1.44), (.05*s, -.12, 1.33), (-.05*s, -.13, 1.20), (-.13*s, -.06, 1.09), (-.12*s, .07, 1.10), (0, .12, 1.25), (.10*s, .08, 1.40), (.12*s, .01, 1.46)], .034, .006, .001 + .004*(s > 0), 50), {}))
    for t in np.linspace(.14, .86, 6): x = .115 - .245*t; z = 1.44 - .35*t; p = poggia(g, [(x, -.14, z)], .014)[0]; r.append(('metallo' if int(t*10) % 2 else 'oro', tubo([p + np.array([.010, 0, .016]), p + np.array([-.010, 0, -.018])], .0095, 7, 4), {}))
    return r + [('metallo', sfera(poggia(g, [(0, -.14, 1.265)], .012)[0], (.024, .008, .024), 12), {})]
def corna(): g, f = tonda('primo'); r = [g, bordo('oro', f, .085, .070, .010, 85)]; p, n = sulla(f, -.01, 0); return coppia(r + [('osso', tubo([p - n*.01, p + n*.06 + np.array([.03, 0, .02]), p + n*.08 + np.array([.05, -.01, .10]), p + n*.05 + np.array([.03, -.02, .19])], lambda t: .026*(1 - t)**.8*(1 + .06*np.sin(t*44)) + .001, 8, 20), W), ('oro', tornito(p - n*.004, p + n*.016, [(0, .02), (0, .033), (1, .029), (1, .02)], 12), W)])
def foglie():
    f = ellisse(SP + D_*.008, (.088, .084, .068), (D, (0, 1, 0), PALMO)); r = []
    for j, l in enumerate((.060, .020, -.022, -.055)):
        for i in range(5): s = -.066 + .033*i + (.016 if j % 2 else 0); p, n = sulla(f, l, s*(1 - .06*j)); r.append(('verde' if (i + j) % 3 else 'accento', tubo([p - D_*.012, p + n*.022 + D_*.028, p + D_*.082 + n*.010 + LATO*s*.4], lambda t: .002 + .023*np.sin(min(1, t**.8)*np.pi)**.9, 5, 8, piatto=.22, verso=n), W))
    return coppia(r)
PEZZI = [(n, f, {}) for n, f in (('Spallacci del ronin', ronin), ('Spallaccio solo', singolo), ('Spallacci da cavaliere', cavaliere), ('Spuntoni', spuntoni), ('Pelliccia', pelo), ('Sode', sode), ('Teschi cornuti', teschi), ('Ali', ali), ('Cristalli', cristalli), ('Rocce', rocce), ('Piume', piume), ('Spalline con le frange', spalline), ('Spallacci di cuoio', cuoio), ('Scaglie di drago', drago),
  ('Conchiglie', conchiglie), ('Ossa', ossa_), ('Fiamme', fiamme), ('Scudi tondi', dischi), ('Bandoliera', bandoliera), ('Corna', corna), ('Foglie', foglie))]
