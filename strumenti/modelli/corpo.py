"""Il corpo unico: busto, arti, mani e testa in stile anime. Tutto nasce da una forma sola, così i vestiti la possono copiare."""
import numpy as np
from scolpire import *
from ossa import *

CRANIO = v(0, .012, 1.690)

def _busto():
    t = lambda z: z  # le quote sono in metri: asse di un metro da 0 a 1 non serve, si usa direttamente z
    s = [(.84, .092, .072, -.012), (.90, .134, .092, -.014), (.96, .138, .092, -.010), (1.02, .127, .083, -.004), (1.08, .116, .077, .002), (1.15, .119, .081, .004), (1.24, .137, .092, .002), (1.32, .146, .094, -.004), (1.385, .130, .080, -.010), (1.43, .090, .058, -.014), (1.47, .048, .044, -.016)]
    busto = solido((0, 0, 0), (0, 0, 1), (0, -1, 0), s, spigolo=2.3, tappo=.03)
    collo = capsula((0, .022, 1.40), (0, .014, 1.590), .046, .042)
    trapezio = specchio(capsula((.018, .024, 1.480), (.130, .016, 1.418), .032, .030), .01)
    petto = specchio(ellisse((.066, -.052, 1.315), (.074, .040, .056)), .012)
    glutei = specchio(ellisse((.066, .052, .905), (.074, .066, .078)), .01)
    f = unione(.05, busto, trapezio); f = unione(.045, f, petto, glutei); return unione(.035, f, collo)

def _gamba():
    coscia = solido(ANCA + v(0, 0, .05), GINOCCHIO, (0, -1, 0), [(0, .040, .060, .0), (.14, .066, .080, .001), (.26, .073, .085, .002), (.5, .066, .075, .008), (.8, .055, .058, .008), (1.04, .049, .052, .008)], tappo=.03)
    polpaccio = solido(GINOCCHIO, CAVIGLIA, (0, -1, 0), [(-.06, .048, .052, .010), (.1, .049, .051, .004), (.3, .053, .057, -.008), (.55, .044, .047, -.008), (.85, .032, .036, -.002), (1.06, .032, .037, 0)], tappo=.02)
    piede = unione(.03, ellisse((.106, -.045, .034), (.038, .094, .032)), ellisse((.103, .034, .036), (.030, .036, .036)), capsula(CAVIGLIA, (.107, -.05, .040), .032, .024))
    piede = insieme(piede, piano((0, 0, .003), (0, 0, -1)), .008)
    return unione(.02, unione(.03, coscia, polpaccio), piede)

def _braccio():
    spalla = ellisse(SPALLA + D*.030, (.064, .050, .046), (D, (0, 1, 0), PALMO))
    sopra = solido(SPALLA, GOMITO, (0, -1, 0), [(-.02, .040, .044), (.25, .045, .049, .002), (.55, .042, .046, .004), (1.05, .036, .037)], tappo=.03)
    sotto = solido(GOMITO, POLSO, (0, -1, 0), [(-.08, .035, .037), (.12, .040, .041), (.35, .038, .039), (.75, .027, .030), (1.04, .021, .028)], tappo=.012)
    return unione(.02, unione(.045, spalla, sopra), sotto)

def _mano():
    a = (v(0, 1, 0), D, PALMO)      # larghezza, lunghezza, spessore
    q = lambda s, l, p: POLSO + v(0, s, 0) + D*l + PALMO*p
    palmo = unione(.018, scatola(q(0, .050, .001), (.034, .040, .012), .011, a), capsula(q(0, -.006, 0), q(0, .03, 0), .023, .022), ellisse(q(-.020, .032, .008), (.018, .026, .014), a))
    dita = None
    for s, l, r in ((-.0275, .064, .0088), (-.0092, .074, .0092), (.0092, .068, .0088), (.0268, .052, .0078)):
        k = .0855 - abs(s + .009)*.10; d1, d2, d3 = q(s, k - .012, .001), q(s*1.03, k + l*.46, .004), q(s*1.04, k + l*.94, .016)
        d = unione(.006, capsula(d1, d2, r, r*.94), capsula(d2, d3, r*.94, r*.80)); dita = d if dita is None else unione(.0035, dita, d)
    pollice = unione(.008, capsula(q(-.024, .022, .006), q(-.047, .050, .012), .0125, .0105), capsula(q(-.047, .050, .012), q(-.058, .080, .014), .0102, .0082))
    return unione(.010, unione(.009, palmo, dita), pollice)

def _testa(naso=True, orecchie=True):
    # Il cranio è una palla larga dietro; il viso scende stretto fino a un mento piccolo e appuntito.
    cranio = ellisse(CRANIO + v(0, .006, .006), (.094, .106, .104))
    viso = solido((0, -.004, 1.705), (0, -.050, 1.541), (0, -1, 0), [(0, .088, .080, 0), (.25, .088, .083, .000), (.46, .083, .076, .000), (.64, .073, .064, .002), (.78, .058, .050, .004), (.89, .041, .036, .005), (.96, .026, .026, .005), (1.0, .015, .018, .004)], spigolo=2.1, tappo=.012)
    f = unione(.045, cranio, viso)
    if naso: f = unione(.012, f, capsula((0, -.090, 1.624), (0, -.1000, 1.6045), .0020, .0036))
    if orecchie:
        inc = norma(v(.35, .94, 0)); o = ellisse((.0915, .022, 1.640), (.008, .019, .029), (norma(v(.93, -.36, 0)), norma(v(.36, .93, -.12)), v(0, .12, .99)))
        f = unione(.010, f, specchio(meno(o, ellisse((.103, .012, 1.645), (.008, .010, .017)), .006)))
    return f

busto, gamba, braccio, mano = _busto(), specchio(_gamba()), specchio(_braccio()), specchio(_mano())
testa = _testa(); testa_liscia = _testa(naso=False, orecchie=False)
senza_testa = unione(.012, unione(.030, unione(.040, busto, gamba), braccio), mano)
corpo = unione(.016, senza_testa, testa)

# Per le ombre a gradino il viso usa normali più tonde della sua forma: niente macchie accanto a naso e bocca.
_palla = ellisse((0, .02, 1.655), (.100, .120, .150))
def viso_tondo(x, y, z):
    k = np.clip((-y - .015)/.05, 0, 1)*np.clip((z - 1.545)/.03, 0, 1)*np.clip((.10 - np.abs(x))/.03, 0, 1); k = k*k*(3 - 2*k)*.8
    q = np.clip(k*4, 0, 1)
    return (corpo(x, y, z)*(1 - q) + testa_liscia(x, y, z)*q)*(1 - k) + _palla(x, y, z)*k

def fai_corpo(passo=1.0, busto=9000, mani=1700, testa=5600):
    pezzi = [maglia('busto', senza_testa, (0, -.2, -.01), (.60, .2, 1.56), .005*passo, busto, True, tieni=lambda P: (P[:, 2] < 1.50) & (((np.abs(P) - POLSO*[1, 0, 1]) @ (D*[1, 0, 1]) < .040) | (np.abs(P[:, 0]) < .25))),
             maglia('testa', corpo, (0, -.15, 1.46), (.16, .15, 1.81), .0028*passo, testa, True, tieni=lambda P: P[:, 2] > 1.475, f_normali=viso_tondo)]
    pezzi[1:1] = [maglia('mani', senza_testa, tuple(POLSO + v(-.10, -.075, -.17)), tuple(POLSO + v(.13, .055, .06)), .0024*passo, mani, tieni=lambda P: ((P - POLSO) @ D > -.014))]
    import bpy
    o = pezzi[1]; P = punti(o.data); altra = da_punti('mano D', P*[-1, 1, 1], [tuple(reversed(p.vertices)) for p in o.data.polygons]); liscia(altra.data, normali(senza_testa, P*[-1, 1, 1])); pezzi.append(altra)
    return pezzi

# ---------- occhi, ciglia e bocca: figure piatte appoggiate sul viso ----------
def appoggia(f, X, Z, alto):
    """Dove una linea che arriva da davanti incontra la superficie, alzata di 'alto'."""
    X, Z = np.asarray(X, float), np.asarray(Z, float); y = np.full(X.shape, -.20)
    for _ in range(60): y = y + np.clip(f(X, y, Z) - alto, -.02, .02)*.8
    return np.stack([X, y, Z], -1)

def fascia(nome, f, xs, sopra, sotto, alto, righe=5):
    """Una figura tra due curve, sopra(x) e sotto(x), stesa sul viso."""
    xs = np.asarray(xs, float); t = np.linspace(0, 1, righe)
    X = np.repeat(xs[:, None], righe, 1); Z = np.stack([sotto(xs)*(1 - k) + sopra(xs)*k for k in t], 1)
    P = appoggia(f, X.ravel(), Z.ravel(), alto); q = []
    for i in range(len(xs) - 1):
        for j in range(righe - 1): a = i*righe + j; q.append((a, a + righe, a + righe + 1, a + 1))
    o = da_punti(nome, P, q); N = np.tile([0., -1., 0.], (len(P), 1)); facce_fuori(o.data, N); liscia(o.data, N); return o

def curva(punti_):
    a = np.array(punti_, float); g = morbida(a[:, 0], a[:, 1]); return lambda x: g(x).astype(float)

def fai_viso(f, sopra=0.0):
    """Occhi, sopracciglia e bocca su una testa qualunque: anche quella del manichino. Restituisce parti con il nome del colore."""
    parti = []; E = .0405; H = 1.6335   # centro dell'occhio
    su = curva([(-.0215, .0015), (-.015, .0135), (-.003, .0195), (.010, .0180), (.019, .0105), (.0235, .0030)])
    giu = curva([(-.0215, .0005), (-.015, -.0095), (-.004, -.0155), (.008, -.0150), (.018, -.0070), (.0235, .0015)])
    for s in (1, -1):
        X = lambda g: (lambda x: H + g(x*s - E)); xs = np.sort(s*(E + np.linspace(-.0215, .0235, 25)))
        def dentro(cx, cz, rx, rz, n=19, g_su=su, g_giu=giu):
            u = np.linspace(-1, 1, n)*rx*.9999 + cx; h = rz*np.sqrt(np.maximum(0, 1 - ((u - cx)/rx)**2))
            tu, tg = np.minimum(cz + h, g_su(u) if g_su else 9), np.maximum(cz - h, g_giu(u) if g_giu else -9); tu = np.maximum(tu, tg)
            ku, kg = curva(np.c_[u, tu]), curva(np.c_[u, tg]); x = np.sort(s*(E + u)); return x, X(ku), X(kg)
        parti.append(('bianco', fascia('bianco', f, xs, X(su), X(giu), sopra + .0006)))
        parti.append(('iride scura', fascia('iride scura', f, *dentro(.0005, .0015, .0132, .0178), sopra + .0011)))
        parti.append(('iride', fascia('iride', f, *dentro(.0005, -.0028, .0112, .0118), sopra + .0015)))
        parti.append(('pupilla', fascia('pupilla', f, *dentro(.0005, .0025, .0056, .0085), sopra + .0019)))
        lx = .0045*s  # la luce sta dalla stessa parte in tutti e due gli occhi
        parti.append(('luce', fascia('luce', f, *dentro(.0005 - .0048*s*1, .0088, .0040, .0050), sopra + .0024)))
        parti.append(('luce', fascia('luce', f, *dentro(.0005 + .0050*s*1, -.0075, .0020, .0024, 9), sopra + .0024)))
        # Ciglia: un tratto di china che si ingrossa verso l'esterno e finisce a punta.
        cg = curva([(-.0235, -.0012), (-.015, .0128), (-.003, .0190), (.010, .0176), (.020, .0098), (.0300, .0075)])
        cs = curva([(-.0235, .0000), (-.015, .0160), (-.003, .0234), (.010, .0228), (.020, .0160), (.0300, .0082)])
        parti.append(('ciglia', fascia('ciglia', f, np.sort(s*(E + np.linspace(-.0235, .0300, 27))), X(cs), X(cg), sopra + .0028, 4)))
        ig = curva([(.004, -.0170), (.012, -.0142), (.020, -.0062), (.0245, .0005)]); is_ = curva([(.004, -.0165), (.012, -.0124), (.020, -.0040), (.0245, .0020)])
        parti.append(('ciglia', fascia('ciglia', f, np.sort(s*(E + np.linspace(.004, .0245, 13))), X(is_), X(ig), sopra + .0028, 3)))
        bs = curva([(-.0235, .0290), (-.012, .0345), (.006, .0395), (.0215, .0375), (.0320, .0310)]); bg = curva([(-.0235, .0240), (-.012, .0290), (.006, .0350), (.0215, .0350), (.0320, .0305)])
        parti.append(('sopracciglia', fascia('sopracciglia', f, np.sort(s*(E + np.linspace(-.0235, .0320, 21))), X(bs), X(bg), sopra + .0030, 4)))
    M = 1.5785; bx = np.linspace(-.0165, .0165, 21); c = lambda x: M + .9*np.abs(x)**1.5*.55
    sp = lambda x: .00045 + .0011*(1 - (np.abs(x)/.0166)**2)
    parti.append(('bocca', fascia('bocca', f, bx, lambda x: c(x) + sp(x)*.5, lambda x: c(x) - sp(x)*.5, sopra + .0012, 3)))
    return parti

def fai_sottotuta():
    """Quello che si vede quando non si indossa niente: canottiera e calzoncini scuri."""
    c = gonfio(senza_testa, .0065)
    sopra = insieme(insieme(c, piano((0, 0, .99), (0, 0, -1)), .002), specchio(piano((.128, 0, 1.40), (1, 0, .35))), .002)
    sopra = meno(sopra, ellisse((0, -.03, 1.52), (.085, .12, .115)), .002)
    sotto = insieme(insieme(gonfio(senza_testa, .0055), piano((0, 0, 1.005), (0, 0, 1)), .002), piano((0, 0, .66), (0, 0, -1)), .002)
    return [maglia('canottiera', sopra, (0, -.2, .97), (.25, .2, 1.5), .005, 2200, True), maglia('calzoncini', sotto, (0, -.2, .64), (.25, .2, 1.03), .005, 1800, True)]
