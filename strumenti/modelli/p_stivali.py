"""Stivali, scarpe, sandali. Si costruisce il sinistro e si copia."""
import numpy as np
from sarta import *
from sarta import _norm
from p_armatura import macchia_su, dal_ronin
import completo as R_
SUOLA = R_._suola; PIEDE = lambda q: insieme(gonfio(C.gamba, q), piano((0, 0, .11), (0, 0, 1)), .01); BOX = ((.02, -.21, -.02), (.20, .13, .50))
def sin(f): return insieme(f, lambda x, y, z: .004 - x, 0)
def pezzo(m, f, n, box=BOX, passo=.0048, **k): return (m, maglia('parte', sin(f), *box, passo, n), k)
def gambale(q, z1, z0=.03, taglio=None): f = insieme(gonfio(C.gamba, q), piano((0, 0, z1), (0, 0, 1)), .004); return f if taglio is None else insieme(f, taglio, .004)
def scarpa(q=.0, alto=None, s=.022):
    f = gonfio(SUOLA, q); f = unione(s, f, gambale(.011 + q, alto)) if alto else f; return insieme(f, piano((0, 0, .001), (0, 0, -1)), .004)
def suola(f, m='scuro', q=.0045, alta=.026, n=480): return pezzo(m, insieme(insieme(gonfio(f, q), piano((0, 0, alta), (0, 0, 1)), .002), piano((0, 0, -.002), (0, 0, -1)), .002), n, ((.02, -.21, -.02), (.20, .13, alta + .03)), .0042)
def giro(m, q, z, largo, spesso=.005): return (m, giro_gamba(gonfio(C.gamba, q), z, largo, spesso, n=26), {})
def lacci(f, z0, z1, n, m='chiaro', largo=.024): return [(m, nastro('laccio', f, [(.106 - largo, -.2, z), (.106, -.2, z + .002), (.106 + largo, -.2, z)], .006, .003, .001, 8), {}) for z in np.linspace(z0, z1, n)]
def su_collo(f, m, y0, y1, n, largo=.028): # lacci sul dorso del piede, che è quasi orizzontale
    r = []
    for y in np.linspace(y0, y1, n):
        P = poggia(f, [(.107 + k*largo, y, .11) for k in (-1, -.5, 0, .5, 1)], .0035); r.append((m, tubo(P, .0036, 5, 9), {}))
    return r
P_ = lambda *p: coppia(list(p))

def ronin(): return dal_ronin(R_.stivali_())
def geta():
    s = lambda y0, z0, z1, l=.047: scatola((.107, y0, (z0 + z1)/2), (l, .011, (z1 - z0)/2), .004); r = [pezzo('chiaro', insieme(gonfio(C.gamba, .006), piano((0, 0, .17), (0, 0, 1)), .003), 900)]
    r += [('legno', maglia('tavola', scatola((.107, -.028, .002), (.049, .125, .010), .008), (.04, -.17, -.02), (.17, .11, .02), .005, 260), {}), ('legno', maglia('dente', s(-.085, -.050, -.002), (.04, -.11, -.06), (.17, -.06, .01), .005, 160), {}), ('legno', maglia('dente', s(.030, -.050, -.002), (.04, .0, -.06), (.17, .06, .01), .005, 160), {})]
    g = gonfio(C.gamba, .008); r += [('accento', tubo(poggia(g, [(.110, -.098, .06), (.107 + .024*k, -.060, .09), (.107 + .040*k, -.010, .07), (.107 + .044*k, .025, .03)], .002), .0062, 6, 14), {}) for k in (1, -1)]; return coppia([(m, trasforma(o, np.eye(3), (0, 0, .0)), k) for m, o, k in r])
def waraji(): r = [pezzo('scuro', insieme(gonfio(C.gamba, .005), piano((0, 0, .20), (0, 0, 1)), .003), 900), suola(scarpa(-.004), 'paglia', .003, .018)]; g = gonfio(C.gamba, .006); r += su_collo(g, 'paglia', -.085, -.030, 3) + [giro('paglia', .006, z, .011, .006) for z in (.105, .125)]; return coppia(r)
def cavaliere(): f = scarpa(.001, .470); return P_(pezzo('primo', f, 1700), suola(f), pezzo('secondo', R_.solido((.098, .006, .42), (.097, .002, .480), av, [(0, .064, .072), (.5, .070, .080), (1, .076, .088, .006)], tappo=.006), 460), giro('oro', .012, .100, .012), ('oro', sfera((.107, .058, .10), (.010, .016, .010), 8), {}))
def scarponi(): f = scarpa(.006, .235, .026); g = gonfio(f, .002); return P_(pezzo('primo', f, 1300), suola(f, 'scuro', .006, .038, 620), pezzo('secondo', insieme(gonfio(f, .005), lambda x, y, z: np.maximum(y + .098, z - .075), .004), 260), giro('scuro', .018, .222, .024, .008), *su_collo(f, 'oro', -.070, -.030, 3), *lacci(gonfio(C.gamba, .017), .120, .200, 4, 'oro'))
def sneakers(alte=False):
    f = scarpa(.003, .165 if alte else .098, .024); r = [pezzo('primo', f, 1200), suola(f, 'chiaro', .006, .032, 560), pezzo('chiaro', insieme(gonfio(f, .003), lambda x, y, z: np.maximum(y + .112, z - .062), .004), 240)]; r += su_collo(f, 'chiaro', -.075, -.035, 4, .022); r += lacci(gonfio(C.gamba, .015), .105, .150, 3) if alte else []
    r += [('accento', macchia_lato(f, [(-.075, .034), (-.02, .052), (.045, .072), (.030, .050), (-.01, .036)], s), {}) for s in (1, -1)]; r.append(giro('accento' if alte else 'secondo', .014, .158 if alte else .092, .012)); return coppia(r)
def macchia_lato(f, c, s):
    c = np.array(c, float); c = np.vstack([c[i] + (c[(i + 1) % len(c)] - c[i])*k for i in range(len(c)) for k in (0, .5)]); A = np.vstack([c.mean(0)[None], c]); n = len(c); P = poggia(f, np.c_[np.full(len(A), .107 + s*.06), A], .0022); o = da_punti('macchia', P, [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)]); N = normali(f, P); facce_fuori(o.data, N); liscia(o.data, N); return o
def sneakers_alte(): return sneakers(True)
def ferro():
    f = scarpa(.004, .12); r = [pezzo('scuro', insieme(gonfio(C.gamba, .009), piano((0, 0, .44), (0, 0, 1)), .003), 700)]
    for i, y in enumerate((-.118, -.082, -.046, -.010)): r.append(pezzo('metallo', insieme(gonfio(f, .002 + .0012*i), lambda x, yy, z, y=y, i=i: np.maximum(yy - y - .021, (y - .021 - yy) if i else -1), .004), 260, ((.02, y - .10, -.02), (.20, y + .04, .14))))
    r += [suola(f, 'scuro', .001, .016, 400), pezzo('metallo', insieme(gambale(.020, .430), lambda x, y, z: np.maximum(.105 - z, y - .040), .004), 900), ('oro', nastro('costa', gonfio(C.gamba, .020), [(.103, -.2, z) for z in np.linspace(.43, .12, 12)], .014, .008, 0, 18), {}), ('metallo', sfera((.097, -.058, .462), (.046, .034, .044), 12), {}), giro('oro', .020, .422, .012), giro('oro', .020, .118, .012)]; return coppia(r)
def pelliccia():
    f = scarpa(.006, .300, .026); r = [pezzo('cuoio', f, 1100), suola(f, 'scuro', .004, .022)]
    for j, z in enumerate((.325, .275)):
        for i in range(10): q = i*2*np.pi/10 + j*.3; a = asse_gamba(z); d = np.array([np.sin(q), -np.cos(q), 0]); b = np.array([a[0], a[1], z]) + d*.066; r.append(('pelo', ciocca('pelo', [b + np.array([0, 0, .022]) - d*.004, b + d*.022, b + d*.020 + np.array([0, 0, -.055])], .046, .013, lambda _, d=d: d, 6), {}))
    r += [('chiaro', spirale_gamba(gonfio(C.gamba, .017), .24, .11, 3, .009, .005), {})]; return coppia(r)
def gladiatore(): g = gonfio(C.gamba, .003); r = [suola(scarpa(-.004), 'cuoio', .003, .018)] + su_collo(g, 'cuoio', -.095, -.025, 4, .034) + [giro('cuoio', .003, z, .013, .005) for z in (.105, .175, .245, .315, .385)] + [('cuoio', nastro('striscia', g, [(.104, -.2, z) for z in np.linspace(.39, .10, 12)], .016, .006, 0, 18), {}), ('oro', sfera((.100, -.058, .385), (.016, .010, .016), 8), {})]; return coppia(r)
def tabi(): f = insieme(gonfio(C.gamba, .009), piano((0, 0, .36), (0, 0, 1)), .004); f = meno(f, scatola((.090, -.135, .03), (.0035, .040, .06), .001), .003); f = insieme(f, piano((0, 0, .001), (0, 0, -1)), .003); return P_(pezzo('scuro', f, 1500), suola(f, 'secondo', .002, .012, 420), *[giro('primo', .010, z, .022) for z in (.335, .150, .118)], *[('oro', sfera((.106, .058 + .004*0, .19 + .04*i), .006, 6), {}) for i in range(4)])
def punta():
    f = unione(.02, scarpa(.002, .125, .024), capsula((.110, -.125, .030), (.112, -.165, .040), .026, .016)); r = [pezzo('primo', f, 1300, ((.02, -.24, -.02), (.20, .13, .2))), suola(f, 'oro', .003, .014, 420), ('primo', tubo([(.112, -.155, .038), (.113, -.200, .062), (.113, -.200, .105), (.113, -.172, .112)], lambda t: .017*(1 - t*.72), 8, 14), {}), ('oro', sfera((.113, -.166, .106), .011, 8), {}), giro('oro', .013, .118, .016, .007)]
    r += [('oro', nastro('filo', f, [(.107 + .03*s, -.02, .10), (.107 + .025*s, -.07, .08), (.108, -.11, .07)], .006, .003, 0, 12), {}) for s in (1, -1)]; return coppia(r)
def pirata(): f = scarpa(.002, .40); return P_(pezzo('primo', f, 1500), suola(f, 'scuro', .004, .028), pezzo('secondo', solido((.098, .008, .315), (.097, .002, .430), av, [(0, .092, .102), (.25, .088, .098), (.7, .076, .086), (1, .074, .084)], tappo=.008), 620, ((.0, -.14, .28), (.21, .14, .46))), ('oro', tubo([(.075, -.070, .092), (.139, -.066, .092), (.139, -.074, .062), (.075, -.078, .062)], .0055, 6, 20, chiuso=True), {}), giro('cuoio', .014, .100, .020))
def ali():
    f = scarpa(.002, .130, .024); r = [pezzo('chiaro', f, 1200), suola(f, 'oro', .003, .018), giro('oro', .013, .124, .014, .006)]
    for i, (l, a) in enumerate(((.150, .95), (.125, .62), (.098, .30))): b = np.array([.150, .020, .105 + .006*i]); d = _norm(np.array([.22, .75, a])); r.append(('chiaro', tubo([b, b + d*l*.5 + np.array([.02, 0, .012]), b + d*l], lambda t: .004 + .021*np.sin(min(1, t*1.02)*np.pi)**.6, 6, 12, piatto=.28, verso=(1, 0, 0)), {}))
    return coppia(r)
def drago():
    f = insieme(gonfio(C.gamba, .012), piano((0, 0, .34), (0, 0, 1)), .005); r = [pezzo('primo', insieme(f, piano((0, 0, .001), (0, 0, -1)), .003), 1400)]
    for x, y in ((.080, -.118), (.107, -.130), (.134, -.112)): r.append(('osso', scheggia((x, y, .030), (x + (x - .107)*.35, y - .062, .006), .017, 6, .2, .3), {}))
    r.append(('osso', scheggia((.103, .052, .036), (.103, .105, .010), .015, 6), {})); g = gonfio(C.gamba, .012)
    for j in range(5):
        for i in range(3): z = .31 - .050*j; a = asse_gamba(z); q = np.radians(-42 + 42*i + (21 if j % 2 else 0) - 10); d = np.array([np.sin(q), -np.cos(q), 0]); b = poggia(g, [np.array([a[0], a[1], z]) + d*.08], .002)[0]; r.append(('secondo', lastra([(-.018, .010), (0, .016), (.018, .010), (.015, -.018), (0, -.036), (-.015, -.018)], .007, b + d*.003, np.array([np.cos(q), np.sin(q), 0]), _norm(np.array([-d[0]*.2, -d[1]*.2, 1]))), {}))
    return coppia(r)
def fasce(): g = gonfio(C.gamba, .003); r = [('chiaro', spirale_gamba(g, .30, .10, 5.5, .046), {}), pezzo('chiaro', insieme(gonfio(C.gamba, .0035), lambda x, y, z: np.maximum(np.maximum(z - .12, -.070 - y), .002 - z), .003), 520)]; r += su_collo(g, 'accento', -.060, -.035, 2, .034); return coppia(r)
def pioggia(): f = scarpa(.008, .330, .030); return P_(pezzo('primo', f, 1300), suola(f, 'chiaro', .004, .022), giro('chiaro', .019, .322, .016, .007), giro('secondo', .019, .29, .010, .004))
def fibbie():
    f = scarpa(.003, .440); r = [pezzo('scuro', f, 1500), suola(f, 'scuro', .009, .050, 620)]
    for z in (.135, .205, .275, .345, .410): r += [giro('primo', .014, z, .020, .006), ('metallo', tubo([np.array([asse_gamba(z)[0] + .034 + a, float(poggia(gonfio(C.gamba, .014), [(asse_gamba(z)[0] + .034, asse_gamba(z)[1] - .08, z)], .009)[0][1]), z + b]) for a, b in ((-.012, -.013), (.012, -.013), (.012, .013), (-.012, .013))], .0032, 5, 14, chiuso=True), {})]
    return coppia(r)
def roccia():
    c = np.random.default_rng(9); r = [pezzo('pietra', scarpa(.006, .30, .02), 900)]; f = scarpa(.004, .30, .02)
    for x, y, z, l in ((.09, -.13, .03, .036), (.13, -.12, .03, .034), (.07, -.05, .05, .036), (.145, -.05, .045, .036), (.107, -.075, .085, .034), (.07, .04, .05, .034), (.145, .04, .05, .034), (.107, -.06, .15, .036), (.15, .0, .15, .034), (.06, .0, .16, .032), (.105, -.06, .23, .038), (.15, .0, .24, .036), (.055, .0, .24, .034), (.10, .07, .20, .036), (.105, -.07, .30, .034), (.148, .0, .31, .032)):
        b = poggia(f, [(x, y, z)], -.012)[0]; d = _norm(normali(f, b[None])[0] + c.uniform(-.3, .3, 3)); r.append(('pietra' if c.uniform() < .75 else 'secondo', scheggia(b, b + d*l, .032, 5, c.uniform(0, 1), .45, .9), {}))
    r += [('luce', nastro('crepa', gonfio(f, .004), [(.075, -.2, .27), (.115, -.2, .22), (.095, -.2, .16), (.12, -.2, .11)], .008, .003, 0, 14), {})]; return coppia(r)
def stringate(): f = scarpa(-.001, .092, .020); return P_(pezzo('primo', f, 1100), suola(f, 'scuro', .003, .020), pezzo('scuro', insieme(scatola((.104, .030, .008), (.034, .030, .012), .003), piano((0, 0, 0), (0, 0, -1)), .001), 160), pezzo('secondo', insieme(gonfio(f, .0025), lambda x, y, z: np.maximum(y + .090 + 5*(x - .108)**2*4, z - .07), .003), 260), *su_collo(f, 'scuro', -.060, -.035, 3, .018), pezzo('chiaro', insieme(gonfio(C.gamba, .006), lambda x, y, z: np.maximum(z - .135, .08 - z), .003), 260))
def tacchi():
    f = scarpa(.001, .430); return P_(pezzo('primo', f, 1600), suola(f, 'accento', .002, .014), pezzo('accento', insieme(solido((.103, .036, .040), (.103, .042, -.0), av, [(0, .030, .032), (.5, .018, .020), (1, .014, .015)], tappo=.003), piano((0, 0, 0), (0, 0, -1)), .001), 200), giro('accento', .012, .420, .020, .006), *lacci(gonfio(C.gamba, .012), .130, .400, 8, 'accento', .020))
PEZZI = [(n, f, {}) for n, f in (('Stivali del ronin', ronin), ('Geta', geta), ('Sandali di paglia', waraji), ('Stivali alti', cavaliere), ('Scarponi', scarponi), ('Scarpe da ginnastica', sneakers), ('Scarpe da ginnastica alte', sneakers_alte), ('Schinieri', ferro), ('Stivali di pelo', pelliccia), ('Sandali da gladiatore', gladiatore), ('Tabi', tabi), ('Babbucce a punta', punta), ('Stivali da pirata', pirata),
  ('Scarpe alate', ali), ('Zampe di drago', drago), ('Piedi fasciati', fasce), ('Stivali da pioggia', pioggia), ('Stivali con le fibbie', fibbie), ('Stivali di roccia', roccia), ('Scarpe eleganti', stringate), ('Stivali col tacco', tacchi))]
