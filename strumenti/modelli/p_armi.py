"""Gli aspetti delle armi: due per sottoclasse, nell'ordine dell'enum Sottoclasse. Restano del tipo di prima, perché da lì dipendono i colpi.
Ciò che si impugna nasce dritto lungo z, con la mano nell'origine e il filo verso -y. Ciò che si porta sulle mani nasce sulla mano sinistra."""
import numpy as np
from sarta import *
from sarta import _norm
from p_guanti import punto, dorso, BR, MA, BRM, D_, PA, LATO, NOCCHE_, giro as giro_polso
PO = np.array(POLSO, float); IM = np.array(IMPUGNA, float); Z = np.array([0, 0, 1.]); Y = np.array([0, 1., 0]); X = np.array([1., 0, 0])
PUGNO = PO + D_*.068 + PA*.022          # il centro del pugno chiuso
def piatte(p): return [(m, q, k) for m, o, k in p for q in (o if isinstance(o, list) else [o])]
def destra(p): return [(m, trasforma(o, np.eye(3), IM*[-1, 1, 1]), {'rigido': 'Arma.D'}) for m, o, _ in piatte(p)]
def due(p):
    p = piatte(p); s = [(m, trasforma(copia(o), np.diag([-1., 1, 1]), IM), {'rigido': 'Arma.S'}) for m, o, _ in p]; return destra(p) + s
def alla_mano(p, osso='Mano.S'): return coppia([(m, o, {'rigido': k.get('osso', osso)}) for m, o, k in piatte(p)])

def lama(L, w, s=.006, z0=.09, forma=lambda t: 1.0, curva=lambda t: 0.0, n=18, un_filo=False):
    """Una lama: due fili e una costola, o un filo solo con il dorso piatto."""
    P, N = [], []
    for t in np.linspace(0, 1, n):
        z, b, c = z0 + L*t, max(.0006, w*forma(t)), curva(t); sp = s*min(1, forma(t) + .1)
        giro = ((-b, 0, 0, -1), (-b*.15, sp, 1, -.25), (b, sp*.7, .85, .5), (b, -sp*.7, -.85, .5), (-b*.15, -sp, -1, -.25)) if un_filo else ((-b, 0, 0, -1), (0, sp, 1, 0), (b, 0, 0, 1), (0, -sp, -1, 0))
        for y, x, nx, ny in giro: P.append((x, y + c, z)); N.append(_norm(np.array([nx, ny, 0.])))
    m = len(giro); q = [(i*m + a, i*m + (a + 1) % m, (i + 1)*m + (a + 1) % m, (i + 1)*m + a) for i in range(n - 1) for a in range(m)] + [tuple(range(m))[::-1], tuple(range((n - 1)*m, n*m))]; o = da_punti('lama', P, q); facce_fuori(o.data, np.array(N)); liscia(o.data, np.array(N)); return o
punta = lambda da=.85, k=1.0: (lambda t: 1.0*k if t < da else k*max(0, 1 - (t - da)/(1 - da)))
def manico(a=-.12, b=.09, r=.0135, m='scuro', fasce='accento'):
    p = [(m, tornito((0, 0, a), (0, 0, b), [(0, 0), (0, r*1.1), (.5, r*.92), (1, r*1.1), (1, 0)], 10), {})]
    return p + ([(fasce, tubo([(np.cos(g)*r*1.12, np.sin(g)*r*1.12, z) for g, z in zip(np.linspace(0, 8*np.pi, 34), np.linspace(a + .015, b - .012, 34))], .0026, 4, 44), {})] if fasce else [])
def asta(a, b, r=.0165, m='scuro'): return (m, tornito((0, 0, a), (0, 0, b), [(0, 0), (0, r), (1, r*.92), (1, 0)], 10), {})
def fascetta(z, r=.021, h=.026, m='oro'): return (m, tornito((0, 0, z - h/2), (0, 0, z + h/2), [(0, r*.6), (0, r), (.5, r*1.14), (1, r), (1, r*.6)], 12), {})
def sagoma(m, c, spesso, z=0, y=0, x=0): return (m, lastra(c, spesso, (x, y, z), (0, -1, 0), (0, 0, 1)), {})     # un profilo visto di lato: prima coordinata verso il filo, seconda lungo l'arma
def sul_pugno(r=1.0): a = (v(0, 1, 0), D, PALMO); return unione(.02, ellisse(PUGNO, (.056*r, .060*r, .050*r), a), ellisse(PUGNO + v(0, -.030, 0) - D*.012, (.030*r, .040*r, .032*r), a))
def guscio(m, r=1.0, n=700): return (m, maglia('pugno', sul_pugno(r), tuple(PUGNO - .13), tuple(PUGNO + .13), .0055, n), {})
def bracciale(m, q, da, a, n=420): from p_guanti import tratto_, LO, HI; return (m, maglia('bracciale', tratto_(gonfio(BR, q), da, a), tuple(LO), tuple(HI), .0046, n), {'osso': 'Avambraccio.S'})
def fuori_dal_pugno(l, s, r=.052): return PUGNO + D_*l + LATO*s - PA*np.sqrt(max(.0004, r*r - (l*.8)**2 - (s*.75)**2))

# ---------- fuoco ----------
def lava1():
    c = np.random.default_rng(2); p = [guscio('primo', 1.02), bracciale('primo', .016, -.15, -.02)]
    for l, s in ((.045, -.03), (.05, 0), (.045, .03), (.01, -.035), (.01, .035)): b = fuori_dal_pugno(l, s, .046); p.append(('accento', scheggia(b, b + _norm(D_*.75 - PA*.55 + LATO*s*6)*.070, .019, 5, c.uniform(0, 1), .3), {}))
    return alla_mano(p + [('luce', giro_polso('luce', gonfio(BR, .017), l, .009)[1], {'osso': 'Avambraccio.S'}) for l in (-.055, -.10)])
def lava2():
    a = (LATO, D_, PA); c = PUGNO + D_*.022; p = [('scuro', maglia('maglio', scatola(c, (.072, .070, .066), .014, a), tuple(c - .14), tuple(c + .14), .0065, 420), {}), bracciale('secondo', .014, -.17, -.02)]; f = scatola(c, (.072, .070, .066), .014, a)
    p += [('primo', maglia('testa', scatola(c + D_*.060, (.082, .018, .076), .010, a), tuple(c - .16), tuple(c + .18), .0065, 300), {}), ('primo', maglia('testa', scatola(c - D_*.056, (.078, .012, .072), .008, a), tuple(c - .16), tuple(c + .16), .0065, 260), {})]
    for s in (-1, 1): p.append(('luce', nastro('crepa', f, [c + LATO*(.066*s) - PA*.09 + D_*l + LATO*np.sin(l*90)*.012*s*-1 for l in np.linspace(-.045, .045, 6)], .011, .004, 0, 12), {}))
    return alla_mano(p + [('luce', nastro('crepa', f, [c - PA*.10 + D_*l + LATO*np.sin(l*80)*.02 for l in np.linspace(-.045, .045, 6)], .012, .004, 0, 12), {})])
def ghiaccio1(): return destra([asta(-.72, .80, .017, 'accento'), fascetta(.74), fascetta(.55, .021, .016), sagoma('primo', [(.0, .84), (.05, .80), (.17, .74), (.21, .92), (.13, 1.04), (.06, .97), (.0, .96)], .016), sagoma('luce', [(-.01, .86), (-.10, .90), (-.13, .97), (-.05, .94), (-.01, .94)], .014), ('primo', scheggia((0, 0, .78), (0, 0, 1.28), .030, 4, 0, .22, .45, X), {}), ('primo', scheggia((0, 0, -.70), (0, 0, -.84), .020, 5), {})])
def ghiaccio2():
    p = [asta(-.74, .76, .016, 'scuro'), fascetta(.72, .024, .04, 'accento'), ('primo', scheggia((0, 0, .72), (0, 0, 1.30), .026, 6, .2, .25, .7), {}), ('primo', scheggia((0, 0, -.72), (0, 0, -.88), .022, 6), {})]
    for s in (1, -1): p += [('primo', tubo([(0, .012*s, .76), (0, .095*s, .82), (0, .105*s, .96), (0, .082*s, 1.14)], lambda t: .021*(1 - t)**.7 + .0008, 6, 12, piatto=.6, verso=(0, 1, 0)), {}), ('luce', scheggia((0, .02*s, .74), (0, .075*s, .66), .014, 5), {})]
    return destra(p)
def plasma1():
    q = lambda t: np.array([0, .10*np.sin(t*5.2)*t, .10 + .98*t]); p = manico(-.11, .085, .013, 'scuro', 'accento') + [fascetta(.09, .024, .02, 'accento')]
    for i in range(9): t = i/9; a, b = q(t), q(t + .098); p.append(('primo' if i % 2 == 0 else 'luce', scheggia(a, b + (b - a)*.35, .030*(1 - .6*t), 4, 0, .35, .35, X), {}))
    return destra(p) + [('accento', tubo([PUGNO + LATO*np.cos(a)*.075 + PA*np.sin(a)*.075 + D_*.02*np.sin(a*2) for a in np.linspace(0, 2*np.pi, 17)[:-1]], .0075, 6, 28, chiuso=True), {'rigido': 'Mano.S'}), ('luce', sfera(PUGNO + D_*.10, (.022, .022, .022), 10), {'rigido': 'Mano.S'})]
def plasma2(): c = lambda t: .055*t*t; return destra(manico(-.14, .085, .0135, 'scuro', 'accento') + [('accento', tornito((0, 0, .086), (0, 0, .098), [(0, 0), (0, .040), (1, .040), (1, 0)], 16, .75, Y), {}), ('primo', lama(.98, .019, .0048, .096, punta(.93), c, 22, True), {}), ('luce', lama(.90, .0075, .0062, .12, punta(.9), lambda t: c(t*.92) - .013, 16), {})] ) + [('accento', sfera(PUGNO + D_*.055, (.036, .036, .036), 12), {'rigido': 'Mano.S'}), ('luce', tubo([PUGNO + D_*.055 + LATO*np.cos(a)*.056 + (PA*.6 + D_*.8)*np.sin(a)*.056 for a in np.linspace(0, 2*np.pi, 15)[:-1]], .0040, 5, 24, chiuso=True), {'rigido': 'Mano.S'})]
def cenere1():
    c = PUGNO + np.array([.035, 0, -.165]); p = [('oro', tubo([PO - PA*.036, PO - PA*.045 + np.array([.03, 0, -.06]), c + Z*.045], .0034, 5, 8), {}), giro_polso('oro', gonfio(BR, .005), -.012, .016, .007), ('metallo', tornito(c - Z*.040, c + Z*.018, [(0, 0), (0, .022), (.35, .044), (.8, .046), (1, .038), (1, 0)], 14), {}), ('metallo', tornito(c + Z*.022, c + Z*.056, [(0, 0), (0, .040), (.6, .024), (1, .006), (1, 0)], 14), {}), ('luce', tornito(c + Z*.014, c + Z*.025, [(0, .0), (0, .036), (1, .036), (1, 0)], 14), {})]
    return alla_mano([(m, o, {}) for m, o, _ in p] + [('accento', tubo([c + Z*.055 + np.array([.012*np.sin(t*5), .012*np.cos(t*4), .075*t]) for t in np.linspace(0, 1, 6)], lambda t: .011*(1 - t) + .001, 6, 10), {})])
def cenere2():
    c = PUGNO + D_*.01; u, w = LATO, _norm(PA*.25 + D_); p = [('scuro', tubo([c + (u*np.cos(a) + PA*np.sin(a))*.088 for a in np.linspace(0, 2*np.pi, 19)[:-1]], .0095, 6, 32, chiuso=True), {})]
    for i in range(8): a = i*np.pi/4; r = u*np.cos(a) + PA*np.sin(a); b = c + r*.090; p.append(('accento' if i % 2 == 0 else 'luce', tubo([b, b + r*.030 + D_*.014, b + r*.040 + D_*.052], lambda t: .013*(1 - t)**.8 + .0007, 6, 8), {}))
    return alla_mano(p)
# ---------- acqua ----------
def mare1():
    p = [giro_polso('accento', gonfio(BR, .006), l, .012, .008) for l in (-.02, -.045)]; c = PUGNO + D_*.055
    for i in range(3): a = i*2.094; q = c + (LATO*np.cos(a) + PA*np.sin(a))*.070 + D_*.03*np.sin(a*2); p += [('primo', sfera(q, .034 - .004*i, 12), {}), ('chiaro', sfera(q - PA*.020 - LATO*.012, .008, 7), {})]
    return alla_mano([(m, o, {}) for m, o, _ in p] + [('accento', tubo([c + (LATO*np.cos(a) + PA*np.sin(a))*.070 + D_*.03*np.sin(a*2) for a in np.linspace(0, 2*np.pi, 17)[:-1]], .0036, 5, 30, chiuso=True), {})])
def mare2():
    p = []; b = PUGNO - PA*.052 - D_*.050
    for i in range(9): g = np.radians(-68 + 17*i); d = _norm(D_*np.cos(g) + LATO*np.sin(g)); p.append(('primo' if i % 2 else 'accento', tubo([b, b + d*.075 - PA*.030, b + d*.155 - PA*(.004 - .012*abs(np.sin(g)))], lambda t: .006 + .019*t**.7 if t < .93 else .014, 7, 8), {}))
    return alla_mano(p + [('chiaro', sfera(b - PA*.012, .019, 10), {}), giro_polso('accento', gonfio(BR, .005), -.02, .014, .006)])
def bestie1():
    p = [guscio('secondo', .92, 460), bracciale('primo', .010, -.17, -.015)]
    for i, l in enumerate((-.145, -.10, -.055)): b = np.array(punto(l, 0, .044)); p.append(('primo', lastra([(0, -.018), (.095 - .012*i, -.062), (.070 - .01*i, -.012), (0, .030)], .007, b, -PA, D_), {'osso': 'Avambraccio.S'}))
    for s in (-.030, 0, .030): b = fuori_dal_pugno(.040, s, .044); p.append(('osso', tubo([b, b + D_*.075 - PA*.012, b + D_*.165 + PA*.010], lambda t: .012*(1 - t)**.75 + .0006, 6, 9, piatto=1.5, verso=-PA), {}))
    return alla_mano(p)
def bestie2():
    p = [guscio('primo', 1.0, 460), bracciale('secondo', .012, -.15, -.015)]; c = PUGNO + D_*.040
    for s, l, k in ((-1, .215, .040), (1, .180, .032)): p.append(('primo', tubo([c + LATO*.022*s, c + LATO*.085*s + D_*.055, c + LATO*.070*s + D_*.135, c + LATO*.012*s + D_*l], lambda t, k=k: k*(1 - t)**.6*(.75 + .6*np.sin(min(1, t*1.6)*np.pi)) + .0008, 7, 14, piatto=.62, verso=-PA), {})); p += [('chiaro', scheggia(q, q - LATO*s*.020, .009, 4), {}) for t in (.45, .62, .78) for q in [c + LATO*(.060 - .045*t)*s + D_*(.03 + .19*t)]]
    return alla_mano(p + [('accento', sfera(fuori_dal_pugno(-.005, s, .050), .012, 8), {}) for s in (-.02, .02)])
# ---------- aria ----------
def fulmine1():
    c = np.array(punto(-.075, 0, .078)); n = -PA; f = lambda a, r: c + (LATO*np.cos(a) + D_*np.sin(a))*r
    p = [bracciale('scuro', .010, -.15, -.02), ('accento', tornito(c - n*.034, c + n*.034, [(0, 0), (0, .052), (.14, .062), (.5, .066), (.86, .062), (1, .052), (1, 0)], 18), {'osso': 'Avambraccio.S'}), ('chiaro', tornito(c + n*.034, c + n*.038, [(0, .0), (0, .050), (1, .048), (1, 0)], 18), {'osso': 'Avambraccio.S'}), ('scuro', lastra([(-.006, .034), (.018, .030), (.004, .006), (.018, .004), (-.010, -.036), (-.002, -.006), (-.016, -.004)], .006, c + n*.040, LATO, D_), {'osso': 'Avambraccio.S'})]
    return alla_mano(p + [('oro', sfera(f(a, .064) + n*k, .0065, 6), {'osso': 'Avambraccio.S'}) for a in np.arange(8)*np.pi/4 for k in (-.022, .022)] + [('luce', tubo([PUGNO - PA*.03 + D_*.04, PUGNO - PA*.05 + D_*.075 + LATO*.02, PUGNO - PA*.035 + D_*.10 - LATO*.015, PUGNO - PA*.05 + D_*.15], lambda t: .009*(1 - t) + .001, 4, 7), {})])
def fulmine2():
    p = [bracciale('oro', .010, -.17, -.03)]
    for g in (-55, 0, 55): b = np.array(punto(-.10, g, .040)); d = _norm(b - (PO - D_*.10)); e = b + d*.018 + D_*.235; p += [('metallo', tubo([b, b + d*.022 + D_*.03, e], lambda t: .0085*(1 - .75*t), 6, 9), {'osso': 'Avambraccio.S'}), ('luce', sfera(e, .012, 7), {'osso': 'Avambraccio.S'})]
    return alla_mano(p + [('accento', tubo([np.array(punto(l, g, .044)) for g, l in zip(np.linspace(0, 360*5, 46), np.linspace(-.155, -.045, 46))], .0042, 4, 60), {'osso': 'Avambraccio.S'})])
def vento1(): c = lambda t: .060*t*t; return destra(manico(-.15, .085, .0135, 'chiaro', 'accento') + [('oro', tornito((0, 0, .086), (0, 0, .097), [(0, 0), (0, .038), (1, .038), (1, 0)], 18, .78, Y), {}), ('metallo', lama(1.02, .0185, .0044, .096, punta(.93), c, 22, True), {}), ('accento', tubo([(0, .012, -.145), (.012, .05, -.19), (-.006, .09, -.27)], lambda t: .009 - .004*t, 5, 9), {}), ('accento', tubo([(0, .012, -.145), (-.012, .03, -.20), (.008, .05, -.29)], lambda t: .009 - .004*t, 5, 9), {})])
def vento2():
    f = lambda t: 1 + 1.5*np.sin(min(1, t*1.25)*np.pi*.62)**2 if t < .8 else (1 + 1.5*np.sin(.62*np.pi)**2)*max(0, 1 - (t - .8)/.2); c = lambda t: .10*t*t - .02
    return destra(manico(-.22, .10, .0145, 'scuro', 'accento') + [fascetta(.105, .030, .022, 'oro'), ('primo', lama(.92, .030, .0065, .11, f, c, 24, True), {}), ('accento', lama(.60, .008, .0085, .20, punta(.7), lambda t: c(t*.65 + .1) + .012, 12), {})] + [('oro', tubo([(np.cos(a)*.019, .052 + .018 + np.sin(a)*.019, z) for a in np.linspace(0, 2*np.pi, 11)[:-1]], .0032, 5, 14, chiuso=True), {}) for z in (.52, .62, .72)])
def vuoto1():
    c = PUGNO + D_*.030; p = []
    for i, (r, g) in enumerate(((.110, .15), (.085, .75), (.060, 1.35))): u, w = _norm(LATO*np.cos(g) + PA*np.sin(g)*.4), _norm(PA*np.cos(g) + D_*np.sin(g)); p.append((('primo', 'accento', 'luce')[i], tubo([c + (u*np.cos(a) + w*np.sin(a))*r for a in np.linspace(0, 2*np.pi, 21)[:-1]], .0062 - .0008*i, 6, 34, piatto=.5, chiuso=True), {}))
    return alla_mano(p)
def vuoto2():
    c = np.random.default_rng(11); p = [('scuro', sfera(PUGNO + D_*.115, (.020, .020, .020), 10), {})]
    for i in range(9): a = i*2.4; r = LATO*np.cos(a) + PA*np.sin(a); b = PUGNO + D_*(.02 + .017*i) + r*(.085 - .004*i); p.append(('primo' if i % 3 else 'luce', scheggia(b, b + _norm(D_ + r*.4)*(.050 + .012*(i % 2)), .013, 4, c.uniform(0, 1), .4, .6), {}))
    return alla_mano(p)
# ---------- terra ----------
def fango1():
    c, e = PUGNO - D_*.060, PUGNO + D_*.120; p = [('primo', tornito(c, e, [(0, 0), (0, .050), (.10, .058), (.45, .100), (.72, .096), (.9, .066), (1, .060), (1, 0)], 20), {}), ('secondo', tornito(e - D_*.012, e + D_*.016, [(0, .05), (0, .072), (1, .072), (1, .046), (.5, 0)], 18), {})]
    return alla_mano(p + [('accento', tubo([c + D_*.18*t + (LATO*np.cos(a) + PA*np.sin(a))*r for a in np.linspace(0, 2*np.pi, 19)[:-1]], .0065, 5, 30, chiuso=True), {}) for t, r in ((.36, .098), (.62, .100))] + [bracciale('secondo', .012, -.12, -.02)])
def fango2():
    c = np.random.default_rng(6); p = [guscio('secondo', 1.08, 460)]
    for i in range(9): a = i*.7 + .2; r0 = LATO*np.cos(a) + PA*np.sin(a); r1 = LATO*np.cos(a + 1.5) + PA*np.sin(a + 1.5); b = PO - D_*.12 + r0*.036; p.append(('primo' if i % 3 else 'legno', tubo([b, PO + r0*.052, PUGNO + r1*.078, PUGNO + D_*.075 + _norm(r1 + D_)*.055, PUGNO + D_*(.115 + .02*(i % 3)) + r1*.03], lambda t: .017*(1 - .62*t), 6, 14), {}))
    return alla_mano(p + [('verde', sfera(PUGNO + D_*.05 - PA*.085 + LATO*s, (.024, .014, .007), 7, (LATO, D_, -PA)), {}) for s in (-.03, .035)])
def pietre1():
    p = []; a = (LATO, D_, PA)
    for l, r in ((-.165, .056), (-.115, .062), (-.065, .068)): c = PO + D_*l; p.append(('primo', tornito(c - D_*.021, c + D_*.021, [(0, .03), (0, r*.92), (.2, r), (.8, r), (1, r*.92), (1, .03)], 6, 1.0, -PA), {'osso': 'Avambraccio.S'}))
    c = PUGNO + D_*.030; p += [('primo', tornito(c - D_*.050, c + D_*.052, [(0, .02), (0, .064), (.15, .072), (.85, .078), (1, .068), (1, 0)], 6, 1.0, -PA), {}), ('accento', tornito(c + D_*.052, c + D_*.060, [(0, 0), (0, .040), (1, .030), (1, 0)], 6, 1.0, -PA), {})]
    for s in (1, -1): p.append(('accento', scheggia(PUGNO - PA*.05 + LATO*.045*s, PUGNO - PA*.12 + LATO*.07*s - D_*.02, .015, 5), {}))
    piedi = [('primo', tornito((.107, .02, .10), (.107, .016, .24), [(0, .03), (0, .066), (.2, .074), (.8, .070), (1, .062), (1, .03)], 6), {'rigido': 'Gamba.S'}), ('accento', sfera((.107, -.062, .17), (.016, .010, .022), 8), {'rigido': 'Gamba.S'})]
    return alla_mano(p) + coppia(piedi)
def pietre2():
    c = np.random.default_rng(4); f = sul_pugno(1.05); p = [guscio('scuro', 1.0, 420), bracciale('scuro', .010, -.17, -.02)]; toni = ('primo', 'accento', 'secondo', 'chiaro')
    for i in range(26):
        a, l = i*2.399, -.045 + .110*((i*.618) % 1); q = poggia(f, [PUGNO + D_*l + (LATO*np.cos(a) + PA*np.sin(a))*.07], .003)[0]; n = normali(f, q[None])[0]; u = _norm(np.cross(n, D_)); w = np.cross(n, u); k = .014 + .004*c.uniform(); p.append((toni[i % 4], lastra([(-k, -k*.8), (k*.9, -k), (k, k*.7), (-k*.7, k)], .008, q, u, w), {}))
    for i in range(18): g, l = i*137.5, -.155 + .125*((i*.618) % 1); q = np.array(punto(l, g, .0)) + 0; q = poggia(gonfio(BR, .010), [punto(l, g, .05)], .002)[0]; n = normali(BR, q[None])[0]; u = _norm(np.cross(n, D_)); w = np.cross(n, u); k = .012; p.append((toni[(i + 1) % 4], lastra([(-k, -k*.8), (k*.9, -k), (k, k*.7), (-k*.7, k)], .007, q, u, w), {'osso': 'Avambraccio.S'}))
    return alla_mano(p)
def ossidiana1():
    p = manico(-.11, .085, .013, 'cuoio', 'accento') + [fascetta(.092, .026, .018, 'accento'), ('scuro', lama(.80, .020, .008, .10, punta(.9), lambda t: 0, 14), {})]
    for i in range(8): z = .16 + .088*i; k = 1 - .05*i; p += [('primo', lastra([(0, -.036), (.052*k, .004), (0, .044)], .010, (0, -.014*s, z), (0, -s, 0), (0, 0, 1)), {}) for s in (1, -1)]
    return due(p + [('primo', scheggia((0, 0, .86), (0, 0, 1.0), .024, 4, 0, .3, .4, X), {})])
def ossidiana2():
    a = np.linspace(-1.15, 1.15, 13); fuori_ = [(.05 + .15*np.cos(q), .30 + .30*np.sin(q)) for q in a]; dentro = [(-.015 + .13*np.cos(q), .30 + .235*np.sin(q)) for q in a[::-1]]
    return due(manico(-.11, .10, .013, 'scuro', 'accento') + [fascetta(.10, .024, .022, 'oro'), ('scuro', tubo([(0, 0, .10), (0, .012, .20), (0, -.03, .31)], .012, 6, 8), {}), sagoma('primo', fuori_ + dentro, .012), sagoma('luce', [(x*1.0 + .004, z) for x, z in fuori_[2:-2]] + [(x - .016, z) for x, z in fuori_[2:-2]][::-1], .015)])
# ---------- oscurità ----------
def warlock1():
    p = [bracciale('scuro', .006, -.16, -.02)]
    for l, s in NOCCHE_:
        a = PO + D_*l*.45 + LATO*s*.8 - PA*.034; b = PO + D_*(l + .02) + LATO*s*1.25 - PA*.048; c = b + D_*.075 - PA*.010; e = c + D_*.080 + PA*.020
        for q0, q1, r in ((a, b, .011), (b, c, .010), (c, e, .009)): p.append(('osso', tubo([q0, q0 + (q1 - q0)*.5, q1], lambda t, r=r: r*(.72 + .55*abs(2*t - 1)**2.5), 6, 7), {}))
        p.append(('osso', scheggia(e, e + D_*.045 + PA*.022, .0085, 5), {}))
    return alla_mano(p + [('luce', sfera(PUGNO - PA*.050 - D_*.012, (.016, .016, .009), 9), {}), ('osso', tubo([PO + LATO*np.cos(a)*.040 + PA*np.sin(a)*.040 - D_*.01 for a in np.linspace(0, 2*np.pi, 13)[:-1]], .008, 6, 20, chiuso=True), {})])
def warlock2():
    p = [bracciale('cuoio', .009, -.17, -.02), guscio('scuro', .88, 420)]
    for g, k in ((0, 1.0), (60, .82), (-60, .82)): b = np.array(punto(-.10, g, .040)); d = _norm(b - (PO - D_*.10)); p.append(('osso', tubo([b, b + d*.055 + D_*.05*k, b + d*.060 + D_*.16*k, b + d*.012 + D_*.27*k], lambda t, k=k: .021*k*(1 - t)**.75*(1 + .07*np.sin(t*50)) + .0008, 7, 20), {'osso': 'Avambraccio.S'}))
    return alla_mano(p + [('osso', scheggia(fuori_dal_pugno(.04, s, .042), fuori_dal_pugno(.04, s, .042) + D_*.050 - PA*.006, .011, 5), {}) for s in (-.026, 0, .026)])
def maledizioni1():
    p = [giro_polso('accento', gonfio(BR, .005), -.02, .012, .006)]
    for i in range(6): a = np.radians(-75 + 30*i); r = LATO*np.sin(a) - PA*np.cos(a); b = PUGNO - D_*.045 + r*.062 + D_*.018*(i % 2); y = _norm(D_ + r*(.10 + .08*(i % 3))); x = _norm(np.cross(y, r)); p += [('chiaro', lastra([(-.019, 0), (.019, 0), (.019, .112), (.0, .126), (-.019, .112)], .0036, b, x, y), {}), ('accento', lastra([(-.005, .012), (.005, .012), (.003, .070), (-.003, .070)], .0062, b, x, y), {}), ('accento', lastra([(-.012, .078), (.012, .078), (.012, .086), (-.012, .086)], .0062, b, x, y), {})]
    return alla_mano([(m, o, {}) for m, o, _ in p])
def maledizioni2():
    c = PUGNO + D_*.035; p = [('legno', tornito(c - LATO*.060, c + LATO*.060, [(0, 0), (0, .036), (.10, .036), (.14, .020), (.86, .020), (.90, .036), (1, .036), (1, 0)], 14), {}), ('accento', tornito(c - LATO*.042, c + LATO*.042, [(0, 0), (0, .030), (.5, .034), (1, .030), (1, 0)], 14), {})]
    for k in range(3): p.append(('accento', tubo([c + LATO*(.02*(k - 1)) - PA*.030, c + LATO*(.05*(k - 1)) - PA*.030 + D_*.09, c + LATO*(.03*(1 - k)) + D_*.17 + PA*.01, c + LATO*(.06*(k - 1)) + D_*.26 - PA*.03], .0036, 4, 16), {})); p.append(('metallo', scheggia(c + LATO*(.06*(k - 1)) + D_*.255 - PA*.03, c + LATO*(.06*(k - 1)) + D_*.33 - PA*.035, .0065, 5), {}))
    return alla_mano(p)
def ombra1(): return due([('scuro', tornito((0, 0, -.095), (0, 0, .06), [(0, 0), (0, .011), (1, .012), (1, 0)], 8), {}), ('metallo', tubo([(0, np.cos(a)*.024, -.119 + np.sin(a)*.024) for a in np.linspace(0, 2*np.pi, 13)[:-1]], .0055, 6, 18, chiuso=True), {}), ('accento', tubo([(np.cos(g)*.014, np.sin(g)*.014, z) for g, z in zip(np.linspace(0, 7*np.pi, 28), np.linspace(-.08, .05, 28))], .0030, 4, 34), {}), ('primo', lama(.34, .042, .011, .055, lambda t: (t/.22 if t < .22 else max(0, 1 - (t - .22)/.78)) + .06*(t < .05), lambda t: 0, 14), {})])
def ombra2():
    a = np.linspace(-.35, 2.25, 14); q = [(.135 - .150*np.cos(k), .20 + .150*np.sin(k)) for k in a]; d = [(.135 - (.150 - .050*(1 - i/13)**.7)*np.cos(k), .205 + (.150 - .050*(1 - i/13)**.7)*np.sin(k)) for i, k in enumerate(a)][::-1]
    return due(manico(-.12, .10, .012, 'scuro', 'accento') + [fascetta(.10, .020, .024, 'accento'), sagoma('primo', q + d, .009), ('metallo', tubo([(0, .0, -.12), (0, .012, -.15), (.006, .0, -.185), (0, .014, -.22)], .0040, 5, 12), {}), ('primo', scheggia((0, .012, -.215), (0, .014, -.275), .011, 5), {})])
# ---------- luce ----------
def sacerdote1():
    c = np.array([0, -.085, .84]); p = [asta(-.74, .92, .0155, 'legno'), fascetta(.55), ('oro', tubo([(0, 0, .90), (0, .015, .99), (0, -.045, 1.02), (0, -.085, .95)], lambda t: .0125*(1 - .4*t), 6, 12), {}), ('oro', tornito(c + Z*.062, c + Z*.092, [(0, 0), (0, .058), (.7, .020), (1, .006), (1, 0)], 8), {}), ('oro', tornito(c - Z*.078, c - Z*.062, [(0, 0), (0, .040), (1, .054), (1, 0)], 8), {}), ('luce', tornito(c - Z*.060, c + Z*.060, [(0, 0), (0, .032), (.5, .042), (1, .032), (1, 0)], 10), {})]
    return destra(p + [('oro', tubo([c + np.array([np.cos(a)*.050, np.sin(a)*.050, z]) for z in (-.064, .066)], .0042, 5, 3), {}) for a in np.arange(6)*np.pi/3 + .3])
def sacerdote2():
    c = np.array([0, 0, .96]); p = [asta(-.74, .84, .0155, 'chiaro'), fascetta(.80, .026, .04), ('oro', tubo([c + np.array([0, np.cos(a), np.sin(a)])*.092 for a in np.linspace(0, 2*np.pi, 23)[:-1]], .0095, 6, 36, chiuso=True), {}), ('luce', sfera(c, (.030, .062, .062), 14), {})]
    for i in range(12): a = i*np.pi/6; d = np.array([0, np.cos(a), np.sin(a)]); p.append(('primo' if i % 2 else 'oro', scheggia(c + d*.098, c + d*(.195 if i % 2 == 0 else .150), .017, 4, 0, .2, .5, X), {}))
    return destra(p + [('primo', scheggia((0, 0, -.72), (0, 0, -.82), .018, 6), {})])
def prisma1():
    p = [('oro', sfera((0, 0, 0), (.018, .018, .024), 10), {}), ('scuro', tornito((0, 0, -.09), (0, 0, .03), [(0, 0), (0, .011), (1, .014), (1, 0)], 8), {})]
    for i in range(7): g = np.radians(-60 + 20*i); d = np.array([0, np.sin(g), np.cos(g)]); y = np.array([0, np.cos(g), -np.sin(g)]); p.append((('primo', 'luce', 'accento')[i % 3], lastra([(-.010, .0), (.010, .0), (.040, .30), (.0, .345), (-.040, .30)], .0075, d*.03 + X*.004*(i % 2), y, d), {}))
    return due(p)
def prisma2(): return due([('scuro', tornito((0, 0, -.10), (0, 0, .07), [(0, 0), (0, .010), (.5, .013), (1, .010), (1, 0)], 8), {}), ('accento', sfera((0, 0, -.112), (.015, .015, .015), 8), {}), ('oro', tubo([(0, -.055, .105), (0, -.03, .075), (0, .03, .075), (0, .055, .105)], .0065, 6, 12), {}), ('primo', lama(.74, .017, .017, .08, lambda t: max(0, 1 - t)**.75, lambda t: 0, 12), {}), ('luce', scheggia((0, 0, .09), (0, 0, .34), .011, 4, .8), {})] + [('luce', scheggia((0, .045*s, .20), (0, .055*s, .30), .011, 4, 0, .4), {}) for s in (1, -1)])
def _scudo(parti): b = np.array(punto(-.11, 0, .060)); n = -PA; return b, n, [(m, o, {'rigido': 'Avambraccio.S'}) for m, o in parti(b, n)]
def paladino1():
    c = np.array([0, 0, .72]); p = [asta(-.32, .62, .018, 'cuoio'), fascetta(.60, .028, .05), fascetta(-.31, .022, .03), ('oro', sfera(c, .072, 14), {}), ('luce', tubo([c + np.array([np.cos(a), np.sin(a), 0])*.076 for a in np.linspace(0, 2*np.pi, 19)[:-1]], .0065, 5, 28, chiuso=True), {})]
    for i in range(8): a = i*np.pi/4; d = np.array([np.cos(a), np.sin(a), 0]); p.append(('primo', scheggia(c + d*.060, c + d*.140, .022, 4, 0, .15, .6, Z), {}))
    p.append(('primo', scheggia(c + Z*.06, c + Z*.17, .024, 6, 0, .15), {}))
    def s(b, n):
        r = [('primo', tornito(b, b + n*.044, [(0, .0), (0, .205), (.18, .212), (.5, .170), (.62, .10), (1, .0)], 30)), ('oro', tubo([b + n*.006 + (LATO*np.cos(a) + D_*np.sin(a))*.208 for a in np.linspace(0, 2*np.pi, 25)[:-1]], .0090, 6, 40, chiuso=True)), ('luce', sfera(b + n*.040, (.036, .036, .018), 12, (LATO, D_, n)))]
        return r + [('oro', lastra([(-.017, .055), (.017, .055), (0, .150)], .010, b + n*.026, np.cos(a)*LATO + np.sin(a)*D_, -np.sin(a)*LATO + np.cos(a)*D_)) for a in np.arange(8)*np.pi/4]
    return destra(p) + _scudo(s)[2]
def paladino2():
    c = np.array([0, 0, .68]); p = [asta(-.36, .78, .018, 'scuro'), fascetta(.56, .027, .05), fascetta(-.35, .022, .03), ('primo', maglia('testa', scatola(c - Y*.055, (.050, .078, .056), .008), (-.08, -.17, .58), (.08, .06, .78), .006, 380), {}), ('oro', maglia('faccia', scatola(c - Y*.140, (.060, .014, .066), .006), (-.09, -.18, .58), (.09, -.10, .78), .006, 220), {}), ('primo', scheggia(c + Y*.02, c + Y*.20 - Z*.04, .040, 4, .78, .15, .8), {}), ('primo', scheggia(c + Z*.07, c + Z*.24, .020, 4, 0, .2), {}), ('accento', sfera(c - Y*.055 + X*.050, (.008, .026, .026), 10), {}), ('accento', sfera(c - Y*.055 - X*.050, (.008, .026, .026), 10), {})]
    def s(b, n):
        b = b + D_*.03; f = lambda x, y: b + LATO*x + D_*y + n*(.030 - .9*x*x); g = [[f(u*.150*(1 if t < .72 else 1 - ((t - .72)/.28)**1.6*.92), -.22 + .50*t) for u in np.linspace(-1, 1, 11)] for t in np.linspace(0, 1, 16)]; r = [('primo', q) for q in stoffa('scudo', g, .018)]
        bordo = [g[0][i] for i in range(0, 11, 2)] + [g[i][-1] for i in range(1, 16, 2)] + [g[-1][5]] + [g[i][0] for i in range(14, 0, -2)]; return r + [('oro', tubo(bordo, .0100, 6, 60, chiuso=True)), ('oro', tubo([f(0, -.20) + n*.012, f(0, .24) + n*.012], .011, 6, 6)), ('oro', tubo([f(-.13, -.03) + n*.012, f(0, -.03) + n*.014, f(.13, -.03) + n*.012], .011, 6, 9)), ('luce', sfera(f(0, -.03) + n*.020, (.030, .030, .014), 12, (LATO, D_, n)))]
    return destra(p) + _scudo(s)[2]
PEZZI = [(n, f, {'scopre': True}) for n, f in (('Pugni di magma', lava1), ('Magli vulcanici', lava2), ('Alabarda di gelo', ghiaccio1), ('Tridente', ghiaccio2), ('Frusta di plasma', plasma1), ('Katana incandescente', plasma2), ('Incensieri', cenere1), ('Anelli di brace', cenere2), ('Perle abissali', mare1), ('Conchiglie da pugno', mare2), ('Pinne affilate', bestie1), ('Chele', bestie2),
  ('Tamburi del tuono', fulmine1), ('Aghi di rame', fulmine2), ('Katana del vento', vento1), ('Falcione ad anelli', vento2), ('Cerchi vuoti', vuoto1), ('Frammenti sospesi', vuoto2), ('Vasi d\'argilla', fango1), ('Radici', fango2), ('Colonne', pietre1), ('Mosaico', pietre2), ('Denti di vetro', ossidiana1), ('Mezzelune', ossidiana2),
  ('Dita di scheletro', warlock1), ('Corna da braccio', warlock2), ('Talismani di carta', maledizioni1), ('Filo rosso', maledizioni2), ('Kunai', ombra1), ('Falcetti', ombra2), ('Bastone con lanterna', sacerdote1), ('Bastone del sole', sacerdote2), ('Ventagli di vetro', prisma1), ('Stiletti', prisma2), ('Mazza e scudo del sole', paladino1), ('Martello e scudo a torre', paladino2))]
