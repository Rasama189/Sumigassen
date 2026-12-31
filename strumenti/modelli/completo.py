"""Il completo di prova, «Ronin dell'inchiostro»: un pezzo per ogni posto del guardaroba."""
import numpy as np
from scolpire import *
from ossa import *
import corpo as C, capelli

TAVOLOZZA = dict(indaco=(0x343F6B, 0x8F88B8), carta=(0xF4EBD9, 0xC9BBC4), inchiostro=(0x1F212B, 0x9A94B4), vermiglio=(0xD2452F, 0xA87088), lacca=(0x2A2B38, 0x9A94B4), oro=(0xD6AE52, 0xB98C7C), paglia=(0xDDC183, 0xBE9A84),
                 pantaloni=(0x474D66, 0x9A94B8), cuoio=(0x6B4B3A, 0xA08494), acciaio=(0xCFD6E2, 0x9AA0C4), capelli=(0xE9E6EC, 0xA9A3CC))

fetta = lambda f, p, n, meta: insieme(f, lambda x, y, z: np.abs(x*n[0] + y*n[1] + z*n[2] - float(np.dot(p, n))) - meta, .002)
su = v(0, 0, 1); av = v(0, -1, 0)

# ---------- armatura: giacca incrociata, corazza, fascia e falde ----------
_manica = solido(SPALLA, GOMITO, av, [(-.05, .060, .062), (.2, .066, .068), (.6, .074, .080), (1.10, .088, .098)], tappo=.006, piega=lambda a, t: 1 + .035*np.sin(a*7)*np.clip(t*1.4 - .3, 0, 1))
_tronco = insieme(gonfio(unione(.03, C.busto, C.gamba), .015), piano((0, 0, .985), (0, 0, -1)), .004)
_giacca = unione(.05, _tronco, specchio(_manica))
_giacca = meno(_giacca, specchio(solido(GOMITO - D*.055, GOMITO + D*.10, av, [(0, .058, .064), (.4, .072, .080), (1, .080, .090)], tappo=.004)), .003)
_scollo = lambda x, y, z: np.maximum((1.255 + np.abs(x)*2.55 - z)/2.7, y - .035)
giacca = meno(meno(_giacca, _scollo, .003), ellisse((0, .010, 1.53), (.072, .075, .085)), .004)
_sotto_giacca = _giacca
_corazza_piena = gonfio(unione(.05, C.busto), .027)
corazza = insieme(insieme(_corazza_piena, piano((0, 0, 1.095), (0, 0, -1)), .005), lambda x, y, z: (z - (1.300 - .22*np.abs(x) + .55*np.maximum(np.abs(x) - .085, 0)))*.9, .005)

def armatura_():
    r = [('indaco', maglia('giacca', giacca, (0, -.2, .97), (.48, .2, 1.52), .005, 4200, True), {})]
    camicia = insieme(insieme(gonfio(C.senza_testa, .007), piano((0, 0, 1.20), (0, 0, -1)), .002), ellisse((0, -.06, 1.36), (.105, .11, .15)), .002)
    r.append(('carta', maglia('camicia', camicia, (0, -.2, 1.17), (.15, .1, 1.52), .0045, 700, True), {}))
    # Il bordo chiaro del colletto gira dietro il collo e s'incrocia davanti.
    for s in (1, -1):
        Q = [(.074*s, -.055, 1.418), (.062*s, -.075, 1.395), (.030*s, -.100, 1.320), (.008*s, -.105, 1.276)]
        r.append(('carta', nastro('colletto', _sotto_giacca, Q, .030, .006, .001 + (.0015 if s < 0 else 0), 24), {}))
    r.append(('lacca', maglia('corazza', corazza, (0, -.2, 1.07), (.22, .2, 1.40), .0045, 2200, True), {}))
    anello = lambda z, da=0, a=360, n=48: [(.19*np.sin(q), -.15*np.cos(q), z(q) if callable(z) else z) for q in np.radians(np.linspace(da, a, n))]
    r.append(('oro', nastro('filo alto', _corazza_piena, anello(lambda q: 1.293 - .22*min(abs(.146*np.sin(q)), .085) + .10*max(abs(.146*np.sin(q)) - .085, 0)), .010, .004, 0, 56, True), {}))
    r.append(('oro', nastro('filo basso', _corazza_piena, anello(1.102), .010, .004, 0, 40, True), {}))
    for z in (1.150, 1.205): r.append(('vermiglio', nastro('laccio', _corazza_piena, anello(z), .007, .003, 0, 40, True), {}))
    fascia = gonfio(unione(.05, C.busto, C.gamba), .034); r.append(('vermiglio', maglia('fascia', fetta(fascia, (0, 0, 1.045), su, .042), (0, -.2, .98), (.22, .2, 1.11), .005, 900, True), {}))
    r.append(('carta', nastro('corda', gonfio(fascia, 0), anello(1.047), .013, .006, 0, 44, True), {}))
    for s in (1, -1): r.append(('carta', nastro('fiocco', gonfio(fascia, .004), [(0, -.14, 1.047), (.018*s, -.145, 1.030), (.030*s, -.15, .995), (.034*s, -.15, .955)], .012, .005, .001, 12), {}))
    r.append(('oro', maglia('nodo', ellisse((0, -.136, 1.047), (.019, .013, .015)), (-.03, -.17, 1.02), (.03, -.10, 1.07), .0035, 160), {}))
    r += [('indaco', o, {'gonna': .05}) for o in falde()]
    return r

_dentro_falde = lambda x, y, z: np.minimum(gonfio(_pantaloni_pieni, .010)(x, y, z), gonfio(C.busto, .022)(x, y, z))
def falde():
    """Quattro lembi che scendono dalla cintura, aperti davanti, di lato e dietro. Stanno sempre fuori dai pantaloni."""
    r = []
    for i, (a0, a1, fondo) in enumerate(((8, 78, .60), (98, 176, .50), (184, 262, .50), (282, 352, .60))):
        a = np.linspace(a0, a1, 13); z = np.linspace(1.015, fondo, 12); P = np.zeros((12, 13, 3)); prima = np.zeros(13)
        for j, h in enumerate(z):
            for k, q in enumerate(np.radians(a)):
                d = np.array([np.sin(q), -np.cos(q)]); t = np.linspace(.05, .42, 75); val = _dentro_falde(d[0]*t, d[1]*t + .0, np.full(75, h)); idx = np.nonzero(val < 0)[0]
                raggio = (t[idx[-1]] if len(idx) else .10) + .006; raggio = max(raggio, prima[k] + .0026); prima[k] = raggio
                e = (k/12)*2 - 1; piega_ = .010*np.sin(k*1.5 + i)*(j/11); orlo = h - (j/11)*(.030*(1 - e*e))
                P[j, k] = (d[0]*(raggio + piega_), d[1]*(raggio + piega_), orlo)
        r += stoffa('falda', P, .006)
    return r

# ---------- gambali: pantaloni larghi, stretti sotto il ginocchio ----------
_gambale = solido(ANCA + v(0, 0, .04), CAVIGLIA, av, [(0, .070, .090, 0), (.15, .088, .102, .002), (.40, .094, .100, .004), (.52, .092, .098, .002), (.59, .080, .086, -.002), (.645, .058, .064, -.006), (.70, .052, .057, -.006)], tappo=.015, piega=lambda a, t: 1 + .030*np.sin(a*8 + 1)*np.clip((t - .1)*3, 0, 1)*np.clip((.66 - t)*8, 0, 1))
_pantaloni_pieni = unione(.03, specchio(_gambale), insieme(gonfio(unione(.05, C.busto, C.gamba), .010), piano((0, 0, 1.02), (0, 0, 1)), .003))
_pantaloni_pieni = insieme(_pantaloni_pieni, piano((0, 0, .388), (0, 0, -1)), .006)
def gambali_():
    r = [('pantaloni', maglia('pantaloni', _pantaloni_pieni, (0, -.2, .32), (.26, .2, 1.04), .006, 4200, True), {})]
    return r

# ---------- stivali ----------
_stinco = gonfio(C.gamba, .011)
_suola = unione(.02, ellisse((.107, -.052, .030), (.048, .108, .040)), ellisse((.103, .034, .036), (.041, .046, .046)))
_stivale = insieme(insieme(unione(.022, insieme(_stinco, piano((0, 0, .39), (0, 0, 1)), .004), _suola), piano((0, 0, .001), (0, 0, -1)), .004), lambda x, y, z: -x + .004, 0)
_parastinco = insieme(insieme(gonfio(C.gamba, .021), piano((.10, -.004, .3), (0, 1, 0)), .004), lambda x, y, z: np.maximum(z - (.380 - 5.5*np.maximum(np.abs(x - .098) - .004, 0)**1.35), .135 - z), .005)
_risvolto = solido((.098, .010, .365), (.097, .009, .414), av, [(0, .066, .074), (.5, .073, .083), (1, .077, .087)], tappo=.006)
def stivali_():
    r = []
    for s in (1, -1):
        g = (lambda f: f) if s > 0 else sinistra
        def m(nome, f, da, a, passo, tri):
            if s > 0: return maglia(nome, f, da, a, passo, tri)
            return maglia(nome, sinistra(f), (-a[0], da[1], da[2]), (-da[0], a[1], a[2]), passo, tri)
        r.append(('cuoio', m('stivale', _stivale, (.03, -.2, -.01), (.19, .12, .42), .0048, 1500), {}))
        r.append(('inchiostro', m('suola', insieme(insieme(gonfio(_stivale, .0045), piano((0, 0, .026), (0, 0, 1)), .002), piano((0, 0, -.002), (0, 0, -1)), .002), (.03, -.2, -.01), (.19, .12, .05), .0038, 700), {}))
        r.append(('carta', m('risvolto', _risvolto, (.01, -.12, .34), (.20, .12, .44), .0045, 460), {}))
        r.append(('lacca', m('parastinco', _parastinco, (.03, -.14, .12), (.18, .04, .44), .004, 700), {}))
        for z in (.200, .285):
            Q = [(s*(.099 + .075*np.sin(q)), -.004 - .075*np.cos(q), z) for q in np.radians(np.linspace(0, 360, 40))]; r.append(('vermiglio', nastro('cinghia', g(gonfio(C.gamba, .021)), Q, .012, .004, 0, 28, True), {}))
    return r

# ---------- spalle, guanti ----------
def spalle_():
    r = []; f_ = -PALMO
    for i, (t, raggio, lungo) in enumerate(((-.030, .098, .072), (.035, .104, .070), (.095, .110, .070))):
        a, b = SPALLA + D*t, SPALLA + D*(t + lungo); g = solido(a, b, av, [(0, raggio - .010, raggio - .012), (.5, raggio - .003, raggio - .005), (1, raggio, raggio - .002)], tappo=.003)
        guscio = meno(g, gonfio(solido(a - D*.02, b + D*.02, av, [(0, raggio - .018, raggio - .020), (.5, raggio - .012, raggio - .014), (1, raggio - .009, raggio - .011)], tappo=.002), 0), .001); guscio = insieme(guscio, piano(SPALLA + f_*.012, PALMO), .004)
        for s in (1, -1):
            h = guscio if s > 0 else sinistra(guscio); m = v(s, 1, 1); w = lambda P, s=s: {('Clavicola.S' if s > 0 else 'Clavicola.D'): np.full(len(P), .35), ('Braccio.S' if s > 0 else 'Braccio.D'): np.full(len(P), .65)}
            lo, hi = np.minimum(a*m, b*m) - .13, np.maximum(a*m, b*m) + .13; r.append(('lacca' if i != 1 else 'lacca', maglia('piastra', h, tuple(lo), tuple(hi), .0045, 620), {'w': w}))
            ang = np.radians(np.linspace(-78, 78, 24)); fine = b - D*.006; Q = [(fine + f_*np.cos(q)*raggio + v(0, np.sin(q)*raggio, 0))*m for q in ang]; r.append(('vermiglio' if i < 2 else 'oro', nastro('bordo', g if s > 0 else sinistra(g), Q, .010, .004, 0, 26), {'w': w}))
    return r

_bracciale = lambda q, t0, t1: insieme(insieme(gonfio(C._braccio(), q), piano(GOMITO + D*.248*t0, -D), .004), piano(GOMITO + D*.248*t1, D), .004)
def guanti_():
    r = []; mani = gonfio(C._mano(), .0032); guanto = insieme(insieme(unione(.01, mani, gonfio(C._braccio(), .0035)), piano(POLSO - D*.03, -D), .002), piano(POLSO + D*.098, D), .002)
    for s in (1, -1):
        g = (lambda f: f) if s > 0 else sinistra
        def m(nome, f, da, a, passo, tri): return maglia(nome, g(f), tuple(da) if s > 0 else (-a[0], da[1], da[2]), tuple(a) if s > 0 else (-da[0], a[1], a[2]), passo, tri)
        r.append(('inchiostro', m('guanto', guanto, POLSO + v(-.08, -.08, -.14), POLSO + v(.12, .06, .08), .0026, 1000), {}))
        lo, hi = POLSO - v(.20, .07, .06), POLSO + v(.07, .07, .22)
        r.append(('cuoio', m('manicotto', _bracciale(.008, .22, .96), lo, hi, .004, 700), {}))
        for k in (-52, 0, 52):  # tre stecche laccate sul dorso
            q = np.radians(k); d = -PALMO*np.cos(q) + v(0, np.sin(q), 0); Q = [(GOMITO + D*.248*t + d*.05)*v(s, 1, 1) for t in np.linspace(.28, .90, 8)]; r.append(('lacca', nastro('stecca', g(gonfio(C._braccio(), .008)), Q, .022, .007, 0, 12, fine=lambda t: min(1, .45 + 3*min(t, 1 - t))), {}))
        for t in (.26, .92): r.append(('oro' if t > .5 else 'vermiglio', nastro('bordo', g(gonfio(C._braccio(), .009)), [(GOMITO + D*.248*t + (-PALMO*np.cos(q) + v(0, np.sin(q), 0))*.05)*v(s, 1, 1) for q in np.radians(np.linspace(0, 360, 30))], .012, .005, 0, 30, True), {}))
    return r

# ---------- mantello di carta con l'orlo intinto nella china, e sciarpa ----------
def _peso_mantello(P):
    z = np.asarray(P)[:, 2]; a = passa(-z, -1.40, -1.24); b = passa(-z, -1.17, -1.03); c = passa(-z, -.90, -.76); return {'Petto': 1 - a, 'Mantello1': a*(1 - b), 'Mantello2': a*b*(1 - c), 'Mantello3': a*b*c}
def mantello_():
    colonne, righe = 33, 30; u = np.linspace(-1, 1, colonne); r_ = np.random.default_rng(7)
    fuori_ = unione(.03, _giacca, gonfio(C.busto, .030)); P = np.zeros((righe, colonne, 3))
    orlo = .055*np.abs(np.sin(u*9.3 + .6)) + .030*np.abs(np.sin(u*21 + 1)) + .012*r_.uniform(-1, 1, colonne); china = .30 + .10*np.abs(np.sin(u*6.1 + .3))**.6 + .05*np.sin(u*17) + .02*r_.uniform(-1, 1, colonne)
    taglio = 19
    for k, q in enumerate(u):
        fondo = .46 + orlo[k] + .05*q*q; zc = fondo + china[k]*.9; z0 = 1.462 - .040*q*q; z = np.r_[np.linspace(z0, zc, taglio + 1), np.linspace(zc, fondo, righe - taglio)[1:]]
        for j, h in enumerate(z):
            t = (z0 - h)/(z0 - .46); largo = .135 + .035*np.sin(min(1, t*3)*np.pi/2) + .115*t**1.1; x = q*largo; y = .064 + .075*t + .085*t*t - .058*(abs(q)**2.6)*(1 - .5*t) + .016*np.sin(q*10.5 + .5)*min(1, t*1.8)
            P[j, k] = (x, y, h)
    # Mai dentro la schiena: ogni punto esce finché serve.
    for _ in range(12):
        d = fuori_(*P.reshape(-1, 3).T).reshape(righe, colonne); P[..., 1] += np.clip(.012 - d, 0, .02)
    a, b = stoffa('mantello', P, .006, taglio); r = [('carta', a, {'w': _peso_mantello}), ('inchiostro', b, {'w': _peso_mantello})]
    giro = solido((0, .010, 1.425), (0, -.004, 1.525), av, [(-.10, .096, .098), (.18, .112, .114, .004), (.50, .106, .110, .008), (.82, .084, .090, .008), (1, .064, .068, .006)], tappo=.02, piega=lambda a, t: 1 + .035*np.sin(a*3 + t*9) + .02*np.sin(a*5 - t*14))
    r.append(('vermiglio', maglia('sciarpa', giro, (-.13, -.14, 1.39), (.13, .14, 1.55), .0045, 1300), {'w': lambda P: {'Petto': np.full(len(P), .55), 'Collo': np.full(len(P), .45)}}))
    for s, lungo, x0 in ((1, .58, .030), (-1, .44, .062)):
        t = np.linspace(0, 1, 16); w = np.linspace(-1, 1, 5); Q = np.zeros((16, 5, 3))
        for j, a in enumerate(t):
            c = np.array([x0 + .10*a*s*.6 + .035*np.sin(a*5 + s), .118 + .19*a + .10*a*a + .022*np.sin(a*8), 1.475 - lungo*a - .02*np.sin(a*4)]); largo = .026 + .020*a
            for k, b in enumerate(w): Q[j, k] = c + np.array([b*largo, .010*np.sin(b*2 + a*6), -.05*max(0, a - .85)/.15*abs(b - .4*s)])
        r += [('vermiglio', o, {'w': _peso_mantello}) for o in stoffa('coda della sciarpa', Q, .006)]
    return r

# ---------- cappello, segni, arma ----------
def cappello_():
    cima = v(0, .034, 1.905); basso = v(0, .008, 1.728); asse = norma(basso - cima); la_ = v(1, 0, 0); pr_ = norma(np.cross(asse, la_))
    sez = [(0, .006, .006), (.10, .048, .048), (.5, .150, .150), (1.0, .262, .262)]
    # Tornito: fuori dalla punta all'orlo, poi dentro dall'orlo alla punta.
    largo = morbida([q[0] for q in sez], [q[1] for q in sez]); testa_ = lambda P: {'Testa': np.ones(len(P))}; asse_ = np.array(basso - cima, float); giri = np.radians(np.linspace(0, 360, 49)[:-1]); P, N = [], []
    for t, dentro in [(q, 0) for q in (.0, .05, .12, .25, .4, .55, .7, .85, 1)] + [(q, 1) for q in (1, .7, .4, .15, .02)]:
        ra = float(largo(np.array([t]))[0]) - .004*dentro; p = float(largo(np.array([min(1, t + .03)]))[0] - largo(np.array([max(0, t - .03)]))[0])/((min(1, t + .03) - max(0, t - .03))*np.linalg.norm(asse_)); segno_ = -1 if dentro else 1
        for q in giri: f_ = np.array(la_, float)*np.sin(q) + np.array(pr_, float)*np.cos(q); P.append(np.array(cima, float) + asse_*t + np.array(asse, float)*.013*dentro + f_*ra); n_ = f_ - np.array(asse, float)*p; N.append(n_/np.linalg.norm(n_)*segno_)
    q_ = [(a*48 + k, a*48 + (k + 1) % 48, (a + 1)*48 + (k + 1) % 48, (a + 1)*48 + k) for a in range(13) for k in range(48)]; cappello = da_punti('cappello', P, q_); facce_fuori(cappello.data, np.array(N)); liscia(cappello.data, np.array(N)); r = [('paglia', cappello, {'w': testa_})]
    cn = solido(cima, basso, av, sez, tappo=.004)
    for t, l, m in ((.978, .014, 'vermiglio'), (.62, .006, 'cuoio'), (.30, .006, 'cuoio')):
        ra = float(morbida([q[0] for q in sez], [q[1] for q in sez])(np.array([t]))[0]); c = cima + (basso - cima)*t; r.append((m, nastro('giro', cn, [c + la_*ra*np.sin(q) + pr_*ra*np.cos(q) for q in np.radians(np.linspace(0, 360, 60))], l, .0045, 0, 44, True), {'w': testa_}))
    r.append(('vermiglio', maglia('puntale', ellisse(cima - v(0, 0, .004), (.022, .022, .014)), tuple(cima - .03), tuple(cima + .03), .003, 200), {'w': testa_}))
    for s in (1, -1): r.append(('vermiglio', nastro('laccio', gonfio(C.testa, 0), [(.088*s, .006, 1.70), (.087*s, .0, 1.66), (.080*s, -.004, 1.60), (.050*s, -.020, 1.552), (.002*s, -.045, 1.538)], .007, .003, .001, 20), {'w': testa_}))
    return r

def segni_(f, sopra=0.0):
    """Due pennellate di china sotto l'occhio sinistro."""
    r = []
    for x0, x1, z0, z1, g in ((.030, .066, 1.602, 1.612, .0036), (.034, .060, 1.592, 1.600, .0026)):
        c = lambda x: z0 + (z1 - z0)*(x - x0)/(x1 - x0); s = lambda x: g*np.sqrt(np.maximum(0, np.sin(np.clip((x - x0)/(x1 - x0), 0, 1)**.6*np.pi))) + .0001
        r.append(('segno', C.fascia('segno', f, np.linspace(x0, x1, 15), lambda x: c(x) + s(x)/2, lambda x: c(x) - s(x)/2, sopra + .0012, 3), {'w': lambda P: {'Testa': np.ones(len(P))}}))
    return r

def spada():
    """Una katana dritta lungo z, con l'impugnatura intorno allo zero: si aggancia alla mano."""
    r = []; n, L = 26, .86; P, N, q = [], [], []
    for i, t in enumerate(np.linspace(0, 1, n)):
        z = .115 + L*t; curva_ = .045*t*t; largo = .0165*(1 - .15*t); 
        if t > .93: k = (t - .93)/.07; filo_ = -largo + 2*largo*k*.98
        else: filo_ = -largo
        for y, x, nx, ny in ((filo_, 0, 0, -1), (filo_*.2 + largo*.1, .0042, 1, -.35), (largo, .0030, .8, .6), (largo, -.0030, -.8, .6), (filo_*.2 + largo*.1, -.0042, -1, -.35)): P.append((x, y + curva_, z)); N.append(norma((nx, ny, 0)))
    for i in range(n - 1):
        for a in range(5): q.append((i*5 + a, i*5 + (a + 1) % 5, (i + 1)*5 + (a + 1) % 5, (i + 1)*5 + a))
    q += [tuple(range(5)), tuple(range((n - 1)*5, n*5))]; o = da_punti('lama', P, q); facce_fuori(o.data, np.array(N)); liscia(o.data, np.array(N)); r.append(('acciaio', o))
    manico = solido((0, 0, -.13), (0, 0, .10), (0, -1, 0), [(0, .0125, .0165), (.5, .0115, .0150), (1, .0130, .0170)], tappo=.004); r.append(('inchiostro', maglia('manico', manico, (-.03, -.03, -.14), (.03, .03, .11), .0028, 420)))
    for g in (0, np.pi):
        Q = [(.016*np.sin(a + g), -.020*np.cos(a + g), z) for a, z in zip(np.linspace(0, 6*np.pi, 60), np.linspace(-.115, .088, 60))]; r.append(('vermiglio', nastro('treccia', manico, Q, .008, .0028, 0, 54)))
    r.append(('oro', maglia('elsa', solido((0, 0, .100), (0, 0, .110), (0, -1, 0), [(0, .034, .040), (1, .034, .040)], spigolo=2.8, tappo=.003), (-.05, -.05, .09), (.05, .05, .12), .003, 420)))
    r.append(('oro', maglia('pomolo', ellisse((0, 0, -.132), (.0150, .0190, .010)), (-.03, -.03, -.15), (.03, .03, -.11), .003, 160)))
    return r

def fodero_():
    a, b = v(.172, -.13, 1.080), v(.345, .50, .800); g = solido(a, b, (0, 0, -1), [(0, .016, .023), (.06, .0145, .021), (.9, .013, .019), (1, .011, .016)], tappo=.005); w = lambda P: {'Bacino': np.ones(len(P))}
    r = [('lacca', maglia('fodero', g, (.12, -.17, .75), (.39, .54, 1.12), .0042, 700), {'w': w})]; asse = norma(b - a)
    for t, m in ((.05, 'oro'), (.22, 'vermiglio'), (.27, 'vermiglio'), (.95, 'oro')): r.append((m, maglia('anello', fetta(gonfio(g, .004), tuple(a + (b - a)*t), tuple(asse), .010), tuple(a + (b - a)*t - .04), tuple(a + (b - a)*t + .04), .003, 220), {'w': w}))
    return r

POSTI = {'armatura': armatura_, 'gambali': gambali_, 'stivali': stivali_, 'spalle': spalle_, 'guanti': guanti_, 'mantello': mantello_, 'cappello': cappello_, 'fodero': fodero_}
