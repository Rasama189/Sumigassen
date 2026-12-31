"""Il manichino snodato da disegnatore: stesso scheletro e stesse misure del corpo, ma a pezzi rigidi di legno."""
import numpy as np
from scolpire import *
from ossa import *
import corpo as C

def pezzi():
    """(nome, forma, osso, scatola, triangoli); i pezzi con .S si copiano a destra."""
    su = (0, 0, 1); av = (0, -1, 0); p = []
    def lungo(q, a, b): return v(a) + (v(b) - v(a))*q
    # Testa a uovo: la stessa fronte del corpo, ma liscia e tagliata piatta sotto il mento.
    uovo = unione(.05, ellisse((0, .010, 1.694), (.093, .108, .102)), solido((0, .004, 1.70), (0, -.014, 1.552), av, [(0, .090, .092), (.35, .087, .087), (.7, .070, .070), (1, .046, .048)], tappo=.010))
    p.append(('testa', uovo, 'Testa', ((0, -.15, 1.52), (.13, .15, 1.82)), 1400))
    p.append(('collo', solido((0, .012, 1.455), (0, .004, 1.560), av, [(0, .040, .040), (.5, .037, .037), (1, .040, .040)], tappo=.006), 'Collo', ((0, -.08, 1.43), (.08, .1, 1.58)), 420))
    petto = solido((0, 0, 0), su, av, [(1.165, .100, .066, .002), (1.20, .110, .073, .002), (1.30, .130, .082, 0), (1.385, .132, .072, -.006), (1.425, .104, .054, -.012), (1.458, .058, .040, -.014)], spigolo=3.0, tappo=.018)
    p.append(('petto', petto, 'Petto', ((0, -.14, 1.14), (.17, .14, 1.48)), 1200))
    p.append(('vita', solido((0, 0, 0), su, av, [(1.045, .080, .056, .002), (1.075, .094, .066, .002), (1.115, .098, .069, .002), (1.155, .094, .066, .002), (1.185, .080, .056, .002)], spigolo=2.4, tappo=.008), 'Vita', ((0, -.1, 1.02), (.13, .1, 1.21)), 620))
    bacino = solido((0, 0, 0), su, av, [(.845, .112, .062, -.004), (.90, .126, .078, -.006), (.97, .124, .078, -.006), (1.03, .110, .070, -.002), (1.062, .098, .062, 0)], spigolo=3.2, tappo=.016)
    # Gli incavi tondi dove girano le cosce.
    bacino = meno(bacino, specchio(capsula((.082, -.16, .842), (.082, -.052, .842), .050)), .006)
    bacino = meno(bacino, specchio(capsula((.082, .066, .842), (.082, .18, .842), .050)), .006)
    p.append(('bacino', bacino, 'Bacino', ((0, -.13, .82), (.16, .13, 1.08)), 1500))
    # Braccia
    p.append(('perno spalla.S', unione(.012, capsula(SPALLA - v(.030, 0, 0), SPALLA + v(.010, 0, 0), .036), ellisse(SPALLA + v(.006, 0, .002), (.040, .040, .038))), 'Clavicola.S', None, 420))
    a = lambda t: lungo(t, SPALLA, GOMITO); b = lambda t: lungo(t, GOMITO, POLSO)
    taglio = lambda f, dove, asse, k=.0022: meno(f, scatola(dove, (.0022, .10, .022), .0005, (np.cross(v(0, 1, 0), asse), v(0, 1, 0), asse)), .001)
    sopra = solido(SPALLA, GOMITO, av, [(.105, .026, .030), (.17, .036, .040), (.35, .041, .044), (.65, .038, .041), (.88, .033, .035), (.945, .026, .028)], spigolo=2.2, tappo=.008)
    p.append(('braccio.S', sopra, 'Braccio.S', None, 720))
    p.append(('gomito.S', capsula(GOMITO - v(0, .017, 0), GOMITO + v(0, .017, 0), .0235), 'Braccio.S', None, 300))
    sotto = solido(GOMITO, POLSO, av, [(.065, .024, .026), (.12, .032, .034), (.30, .035, .036), (.65, .029, .030), (.88, .022, .024), (.935, .017, .019)], spigolo=2.2, tappo=.007)
    p.append(('avambraccio.S', sotto, 'Avambraccio.S', None, 640))
    p.append(('polso.S', ellisse(POLSO, (.0185,)*3), 'Avambraccio.S', None, 220))
    ass = (v(0, 1, 0), D, PALMO)
    mano = unione(.014, ellisse(POLSO + D*.060 + PALMO*.002, (.036, .048, .015), ass), ellisse(POLSO + D*.112 + PALMO*.010, (.026, .054, .011), ass)); mano = unione(.010, mano, capsula(POLSO + D*.040 + v(0, -.022, 0), POLSO + D*.078 + v(0, -.046, 0) + PALMO*.008, .0115, .0085))
    p.append(('mano.S', mano, 'Mano.S', None, 620))
    # Gambe
    c = lambda t: lungo(t, ANCA, GINOCCHIO); d = lambda t: lungo(t, GINOCCHIO, CAVIGLIA)
    p.append(('anca.S', ellisse(ANCA - v(0, 0, .040), (.034, .034, .034)), 'Bacino.S' if False else 'Bacino', None, 300))
    p.append(('coscia.S', solido(ANCA, GINOCCHIO, av, [(.175, .042, .046), (.23, .058, .064), (.40, .062, .068), (.68, .053, .057), (.88, .042, .045), (.935, .033, .036)], spigolo=2.2, tappo=.010), 'Coscia.S', None, 860))
    p.append(('ginocchio.S', capsula(GINOCCHIO - v(.017, 0, 0), GINOCCHIO + v(.017, 0, 0), .0295), 'Coscia.S', None, 320))
    p.append(('gamba.S', solido(GINOCCHIO, CAVIGLIA, av, [(.070, .032, .034), (.12, .041, .044), (.32, .045, .050, -.005), (.60, .037, .041, -.005), (.87, .026, .029), (.925, .020, .022)], spigolo=2.2, tappo=.009), 'Gamba.S', None, 760))
    p.append(('caviglia.S', ellisse(CAVIGLIA, (.0235,)*3), 'Gamba.S', None, 240))
    piede = insieme(unione(.026, ellisse((.106, -.040, .036), (.037, .092, .032)), ellisse((.102, .022, .040), (.030, .038, .034))), piano((0, 0, .004), (0, 0, -1)), .010)
    p.append(('piede.S', meno(piede, ellisse(CAVIGLIA, (.0265,)*3), .002), 'Piede.S', None, 760))
    return p

# Gli occhi si dipingono sull'uovo; la parrucca si appoggia alla stessa testa.
uovo = pezzi()[0][1]

def fai_manichino(quanto=1.0):
    """Restituisce [(oggetto, osso)], più asta e base che non seguono nessun osso."""
    r = []
    for nome, f, osso, scat, tri in pezzi():
        if scat: r.append((maglia('M ' + nome, f, scat[0], scat[1], .0042, int(tri*quanto), True), osso)); continue
        t = {'spalla': SPALLA, 'bracci': (SPALLA + GOMITO)/2, 'gomito': GOMITO, 'avambr': (GOMITO + POLSO)/2, 'polso.': POLSO, 'mano.S': POLSO + D*.08, 'anca.S': ANCA, 'coscia': (ANCA + GINOCCHIO)/2, 'ginocc': GINOCCHIO, 'gamba.': (GINOCCHIO + CAVIGLIA)/2, 'cavigl': CAVIGLIA, 'piede.': v(.105, -.03, .04)}[nome.replace('perno ', '')[:6]]
        m = {'coscia': (.09, .09, .22), 'gamba.': (.08, .09, .22), 'piede.': (.06, .13, .05), 'bracci': (.15, .07, .15), 'avambr': (.14, .07, .14), 'mano.S': (.09, .08, .09)}.get(nome[:6], (.075,)*3)
        o = maglia('M ' + nome, f, t - v(m), t + v(m), .0036, int(tri*quanto)); r.append((o, osso))
        P = punti(o.data)*[-1, 1, 1]; k = da_punti('M ' + nome.replace('.S', '.D'), P, [tuple(reversed(q.vertices)) for q in o.data.polygons]); liscia(k.data, normali(sinistra(f), P)); r.append((k, osso.replace('.S', '.D')))
    base = solido((0, .10, -.105), (0, .10, -.025), (0, -1, 0), [(0, .285, .285), (.12, .300, .300), (.80, .300, .300), (1, .285, .285)], tappo=.012)
    r.append((maglia('M base', base, (0, -.23, -.115), (.32, .42, -.01), .006, 1400, True), None))
    asta = unione(.004, capsula((0, .135, -.03), (0, .135, .90), .0085), capsula((0, .135, .90), (0, .065, .925), .0085))
    r.append((maglia('M asta', asta, (0, .04, -.04), (.02, .16, .95), .003, 700, True), None))
    return r
