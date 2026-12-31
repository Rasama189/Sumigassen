"""Pantaloni, gonne, cosciali."""
import numpy as np
from sarta import *
from sarta import _norm
from p_armatura import macchia_su, dal_ronin, corda, fibbia
import completo as R_
G = {'gonna': .05}; fianco = insieme(gonfio(unione(.05, C.busto, C.gamba), .010), piano((0, 0, 1.02), (0, 0, 1)), .003); PIENI = R_._pantaloni_pieni
def pant(sez, fine=.09, n=2800, m='primo', pieghe=.0, passo=.006, extra=None, ritorna=False, q=.010):
    """sez: (t lungo la gamba, larghezza, profondità[, avanti]); fine è la quota dell'orlo."""
    g = solido(ANCA + v(0, 0, .04), CAVIGLIA, av, sez, tappo=.012, piega=(lambda a, t: 1 + pieghe*np.sin(a*8 + 1)*np.clip((t - .1)*3, 0, 1)) if pieghe else None); f = unione(.03, specchio(g), insieme(gonfio(unione(.05, C.busto, C.gamba), q), piano((0, 0, 1.02), (0, 0, 1)), .003))
    if extra: f = extra(f)
    f = insieme(f, piano((0, 0, fine), (0, 0, -1)), .004); r = (m, maglia('pantaloni', f, (0, -.26, fine - .02), (.34, .26, 1.04), passo, n, True), {}); return (r, f) if ritorna else r
def stretti(q=.007, fine=.10, n=2600, m='primo'): f = insieme(insieme(gonfio(unione(.05, C.busto, C.gamba), q), piano((0, 0, 1.02), (0, 0, 1)), .003), piano((0, 0, fine), (0, 0, -1)), .003); return (m, maglia('calzamaglia', f, (0, -.2, fine - .02), (.25, .2, 1.04), .0055, n, True), {}), f
def orlo(f, z, largo=.02, m='accento', spesso=.005, r=.12): return coppia([(m, giro_gamba(f, z, largo, spesso), {})])
def striscia(f, x, z0, z1, m='accento', largo=.018, avanti=False, y=0): return coppia([(m, nastro('striscia', f, [((.30 if not avanti else asse_gamba(z)[0] + x), (y if not avanti else -.2), z) for z in np.linspace(z0, z1, 14)], largo, .003, 0, 26), {})])
def tasca(f, z, lungo=.055, m='secondo'): # tasconi di lato
    g = gonfio(f, .014); q = insieme(g, lambda x, y, zz: np.maximum(np.maximum(np.abs(zz - z) - lungo, np.abs(y + .005) - .046), .118 - x), .006); return coppia([(m, maglia('tasca', q, (.08, -.09, z - .09), (.26, .09, z + .09), .006, 300), {}), (m, maglia('patta', insieme(gonfio(f, .019), lambda x, y, zz: np.maximum(np.maximum(np.abs(zz - z - lungo + .012) - .014, np.abs(y + .005) - .050), .118 - x), .004), (.08, -.09, z), (.27, .09, z + .10), .006, 200), {})])
RONIN = [(0, .070, .090, 0), (.15, .088, .102, .002), (.40, .094, .100, .004), (.52, .092, .098, .002), (.59, .080, .086, -.002), (.645, .058, .064, -.006), (.70, .052, .057, -.006)]
DRITTI = [(0, .070, .090), (.15, .082, .096), (.45, .070, .080, .004), (.70, .066, .074, -.004), (1.0, .066, .074)]

def ronin(): return dal_ronin([(m if m != 'pantaloni' else 'indaco', o, k) for m, o, k in R_.gambali_()])
def hakama():
    r = [stretti(.006, .60, 1300, 'scuro')[0]]; d = lambda x, y, z: np.minimum(gonfio(C.gamba, .020)(x, y, z), gonfio(C.busto, .014)(x, y, z))
    for s in (1, -1): r += [('primo', o, G) for o in telo(d, 0 if s > 0 else 180, 180 if s > 0 else 360, 1.02, .115, 15, 23, .0095, .010, 2.2, stacco=.004, tondo=0)]
    c = maglia('vita', insieme(gonfio(unione(.05, C.busto, C.gamba), .020), lambda x, y, z: np.abs(z - 1.020) - .018, .003), (0, -.2, .98), (.22, .2, 1.06), .005, 420, True); return r + [('secondo', c, {})]
def calzamaglia(): r, f = stretti(.007, .10, 2600); return [r] + striscia(f, 0, .92, .16, 'accento', .014)
def jeans(): r, f = pant(DRITTI, .100, 2600, 'primo', .012, ritorna=True); g = f; return [r] + coppia([('secondo', maglia('risvolto', insieme(gonfio(f, .006), lambda x, y, z: np.maximum(np.abs(z - .135) - .028, .012 - x), .003), (.0, -.12, .09), (.22, .12, .18), .005, 460), {}), ('oro', nastro('cucitura', g, [(.06, -.2, .965), (.10, -.2, .940), (.17, -.1, .930)], .004, .002, 0, 12), {})])
def cargo(): r, f = pant([(0, .072, .092), (.15, .092, .104), (.45, .084, .092, .004), (.70, .078, .086, -.004), (.92, .070, .078), (1.0, .052, .060)], .100, 2600, 'primo', .022, ritorna=True); return [r] + tasca(f, .62) + orlo(f, .125, .034, 'scuro', .006)
def corti(): r, f = pant([(0, .072, .092), (.15, .088, .102), (.45, .092, .102, .004), (.56, .094, .104)], .500, 1700, 'primo', .015, ritorna=True); return [r] + orlo(f, .518, .022, 'accento') + striscia(f, 0, .96, .53, 'accento', .016)
def sirwal():
    f0 = lambda f: unione(.05, f, ellisse((0, .0, .70), (.10, .10, .16))); r, f = pant([(0, .074, .094), (.18, .108, .118), (.45, .128, .132, .006), (.70, .118, .122), (.86, .080, .086), (.94, .050, .058), (1.0, .046, .054)], .112, 2700, 'primo', .040, extra=f0, ritorna=True); return [r] + orlo(gonfio(C.gamba, .010), .150, .040, 'accento', .008) + [('accento', maglia('vita', insieme(gonfio(unione(.05, C.busto, C.gamba), .018), lambda x, y, z: np.abs(z - 1.000) - .028, .003), (0, -.2, .95), (.22, .2, 1.05), .005, 460, True), {})]
def gonnella():
    r, f = stretti(.006, .30, 1900, 'scuro'); d = gonfio(unione(.04, C.busto, C.gamba), .010); return [r] + [('primo', o, G) for o in telo(d, 0, 360, 1.015, .700, 7, 49, .0080, .009, 1.57, tondo=0, stacco=.004)] + [('accento', anello(gonfio(unione(.05, C.busto, C.gamba), .012), 1.012, .026, .006, 0, 36), {})]
def kilt():
    d = gonfio(unione(.04, C.busto, C.gamba), .012); T_ = telo(d, 0, 360, 1.015, .560, 9, 49, .0058, .008, 1.57, tondo=0, stacco=.004); r = [('primo', o, G) for o in T_]; P = telo(d, 0, 360, 1.015, .560, 9, 49, .0058, .008, 1.57, tondo=0, stacco=.004, ritorna=True); fuori_ = np.stack([np.sin(np.radians(np.linspace(0, 360, 49))), -np.cos(np.radians(np.linspace(0, 360, 49))), np.zeros(49)], 1)
    for t0, t1, m_ in ((.22, .27, 'accento'), (.50, .56, 'accento'), (.60, .62, 'chiaro'), (.80, .86, 'accento')): r += [(m_, o, G) for o in stoffa('riga', [P[int(t*8)]*(1 - t*8 % 1) + P[min(8, int(t*8) + 1)]*(t*8 % 1) + fuori_*.0045 for t in (t0, t1)], .003)]
    for c in range(2, 49, 6): r += [('accento', o, G) for o in stoffa('riga', np.stack([P[:, c] - .0 + fuori_[c]*.0045, (P[:, c]*.72 + P[:, c + 1]*.28) + fuori_[c]*.0045], 1), .003)]
    r += [('secondo', anello(gonfio(unione(.05, C.busto, C.gamba), .014), 1.010, .036, .006, 0, 36), {}), ('pelo', sfera((0, -.205, .80), (.036, .020, .045), 10), G)]; return r
def gonna():
    d = gonfio(unione(.04, C.busto, C.gamba), .012); r = [stretti(.006, .62, 1200, 'scuro')[0]]; r += [('primo', o, G) for o in telo(d, 32, 372, 1.015, .10, 14, 37, .0075, .010, 1.2, tondo=0, stacco=.004, bordo=12)]; return r + [('accento', anello(gonfio(unione(.05, C.busto, C.gamba), .013), 1.008, .030, .006, 0, 36), {})]
def bende(): r, f = pant([(0, .072, .092), (.15, .086, .100), (.45, .086, .096, .004), (.54, .080, .090)], .520, 1700, 'primo', .02, ritorna=True); g = gonfio(C.gamba, .004); return [r] + coppia([('chiaro', spirale_gamba(g, .50, .12, 7, .058), {})])
def _piastra_gamba(q, z0, z1, m='metallo', n=700, curva=0.0): return (m, maglia('piastra', insieme(insieme(gonfio(C.gamba, q), lambda x, y, z: np.maximum(z - z1 + curva*(x - .10)**2*20, z0 - z), .004), lambda x, y, z: y - .030 - (x - .10)*.4, .004), (.0, -.16, z0 - .03), (.24, .12, z1 + .03), .005, n), {})
def cosciali(): r, f = stretti(.008, .10, 2300, 'scuro'); return [r] + coppia([_piastra_gamba(.020, .640, .860), _piastra_gamba(.027, .600, .680, 'oro', 360), ('metallo', sfera((.098, -.058, .498), (.042, .032, .046), 12), {}), ('oro', sfera((.098, -.088, .498), (.013, .010, .013), 8), {}), ('cuoio', giro_gamba(gonfio(C.gamba, .010), .700, .018, .005), {})])
def haidate():
    r, f = pant(RONIN, .388, 2300, 'scuro', .03, ritorna=True); r = [r]
    for s in (1, -1):
        for j in range(4): r += [('primo' if j % 2 == 0 else 'secondo', o, {}) for o in telo(gonfio(PIENI, .004), 28*s - 26, 28*s + 26, .860 - .088*j, .766 - .088*j, 4, 7, .004, 0, stacco=.010 + .004*j, tondo=.012, spesso=.008)]
    return r
def zampa(): r, f = pant([(0, .068, .088), (.15, .078, .092), (.45, .060, .070, .004), (.60, .058, .066), (.80, .084, .096, .002), (1.03, .124, .142, .010)], .045, 2800, 'primo', .015, ritorna=True); return [r] + orlo(f, .075, .030, 'accento', .004, .16) + striscia(f, 0, .93, .14, 'secondo', .020)
def strappati():
    def ex(f):
        for c, q in (((.105, -.09, .70), (.040, .04, .016)), ((.085, -.09, .52), (.045, .05, .024)), ((-.10, -.09, .60), (.045, .04, .018)), ((-.09, -.07, .36), (.040, .05, .016))): f = meno(f, ellisse(c, q), .003)
        return f
    g = solido(ANCA + v(0, 0, .04), CAVIGLIA, av, DRITTI, tappo=.012); f = ex(unione(.03, specchio(g), fianco)); f = meno(f, gonfio(unione(.05, C.busto, C.gamba), .0035), .001); a = lambda x, y, z: (.135 + .035*np.abs(np.sin(np.arctan2(y, np.abs(x) - .10)*3.5))) - z; f = insieme(f, a, .002)
    return [('primo', maglia('pantaloni', f, (-.24, -.2, .10), (.24, .2, 1.04), .0058, 3800), {}), ('cuoio', anello(gonfio(unione(.05, C.busto, C.gamba), .010), 1.0, .030, .006, 0, 36), {}), fibbia(gonfio(unione(.05, C.busto, C.gamba), .014), 0, 1.0, .018)]
def cavallerizzo(): r, f = pant([(0, .072, .092), (.16, .104, .100), (.32, .118, .100, .0), (.48, .084, .084, .002), (.58, .058, .062), (.75, .056, .062, -.006), (1.0, .040, .046)], .110, 2600, 'primo', .008, ritorna=True); return [r] + coppia([('cuoio', maglia('toppa', insieme(gonfio(f, .004), lambda x, y, z: np.maximum(np.abs(z - .56) - .10, x - .085), .003), (.0, -.12, .43), (.12, .12, .69), .005, 420), {})])
def tuta(): r, f = pant([(0, .070, .090), (.15, .086, .098), (.45, .076, .084, .004), (.75, .068, .076, -.004), (.90, .054, .062), (1.0, .044, .052)], .105, 2500, 'primo', .014, ritorna=True); return [r] + striscia(f, 0, .97, .16, 'chiaro', .010, y=-.012) + striscia(f, 0, .97, .16, 'chiaro', .010, y=.014) + [('chiaro', tubo([(.014*s, -.115, 1.0), (.020*s, -.128, .95), (.016*s, -.128, .90)], .0034, 5), {}) for s in (1, -1)]
def scaglie():
    r, f = stretti(.008, .10, 2200, 'secondo'); r = [r]; p = []
    for j in range(9):
        z = .86 - .075*j
        for i in range(5): q = np.radians(-95 + 47*i + (23 if j % 2 else 0)); a = asse_gamba(z); d = np.array([np.sin(q), -np.cos(q), 0]); b = poggia(f, [np.array([a[0], a[1], z]) + d*.09], .002)[0]; p.append(('primo', lastra([(-.024, .012), (0, .020), (.024, .012), (.021, -.022), (0, -.046), (-.021, -.022)], .007, b + d*.004, np.array([np.cos(q), np.sin(q), 0]), _norm(np.array([d[0]*-.14, d[1]*-.14, 1]))), {}))
    return r + coppia(p)
def pelo():
    r, f = stretti(.012, .30, 1700, 'cuoio'); r = [r]; p = []
    for j in range(5):
        z = .80 - .115*j
        for i in range(8): q = np.radians(i*45 + 22*(j % 2)); a = asse_gamba(z); d = np.array([np.sin(q), -np.cos(q), 0]); b = np.array([a[0], a[1], z]) + d*(.088 - .008*j); b = poggia(f, [b], .004)[0]; p.append(('pelo', ciocca('pelo', [b + np.array([0, 0, .035]), b + d*.018 + np.array([0, 0, -.02]), b + d*.022 + np.array([0, 0, -.085])], .066, .014, lambda _, d=d: d, 6), {}))
    return r + coppia(p)
def perizoma():
    r, f = stretti(.0065, .60, 1300, 'scuro'); d = gonfio(unione(.04, C.busto, C.gamba), .012); r = [r] + [('primo', o, G) for a in (0, 180) for o in telo(d, a - 27, a + 27, 1.02, .26, 13, 9, .0030, .010, 1.4, stacco=.006, tondo=-.04, bordo=11)]; r += [('secondo', anello(gonfio(unione(.05, C.busto, C.gamba), .014), 1.005, .046, .008, 0, 40), {})]
    r += [('oro', sfera((np.sin(q)*.158, -np.cos(q)*.122, 1.004), (.012, .012, .015), 8), {}) for q in np.radians([-60, -35, 0, 35, 60])]; return r
def alchimista(): r, f = pant(RONIN, .388, 2500, 'primo', .035, ritorna=True); g = gonfio(C.gamba, .010); return [r] + coppia([('secondo', maglia('ghetta', insieme(insieme(g, piano((0, 0, .425), (0, 0, 1)), .003), piano((0, 0, .12), (0, 0, -1)), .003), (.0, -.12, .10), (.2, .12, .45), .005, 700), {})] + [('oro', sfera((.155 - .010*i, -.006, .36 - .05*i), .0085, 6), {}) for i in range(5)] + [('cuoio', giro_gamba(gonfio(C.gamba, .016), .405, .024, .006), {})])
PEZZI = [(n, f, {}) for n, f in (('Pantaloni del ronin', ronin), ('Hakama', hakama), ('Calzamaglia', calzamaglia), ('Jeans', jeans), ('Pantaloni con le tasche', cargo), ('Pantaloni corti', corti), ('Sirwal', sirwal), ('Gonna a pieghe', gonnella), ('Kilt', kilt), ('Gonna lunga', gonna), ('Bende alle gambe', bende), ('Cosciali di ferro', cosciali),
  ('Haidate', haidate), ('A zampa', zampa), ('Strappati', strappati), ('Da cavallerizzo', cavallerizzo), ('Da ginnastica', tuta), ('Scaglie', scaglie), ('Pelliccia', pelo), ('Panni cerimoniali', perizoma), ('Da alchimista', alchimista))]
