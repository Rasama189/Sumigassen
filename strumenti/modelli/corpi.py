"""Le sei corporature. Ogni forma è uno spostamento dello spazio intorno al corpo di base (l'uomo normale):
lo stesso spostamento muove pelle, vestiti e ossa, così ogni pezzo sta bene addosso a tutti senza rifarlo sei volte."""
import numpy as np
from scolpire import *
from ossa import *
import corpo as C

# Misure in metri da aggiungere alla mezza larghezza (o alla mezza profondità) del corpo di base.
FORME = [
 dict(nome='Uomo magro', alto=.99, spalle=-.014, torace=-.015, vita=-.012, fianchi=-.011, fondo=-.010, petto_av=-.004, braccio=-.0085, avam=-.0055, coscia=-.0105, polpaccio=-.0065, collo=-.0055, mento=-.004, seno=0, mano=.97, glutei=-.006),
 dict(nome='Uomo normale'),
 dict(nome='Uomo muscoloso', alto=1.035, spalle=.034, torace=.026, vita=.010, fianchi=.008, fondo=.012, petto_av=.012, braccio=.0175, avam=.011, coscia=.017, polpaccio=.011, collo=.013, mento=.005, seno=0, mano=1.07, glutei=.004, muscoli=1.0),
 dict(nome='Donna magra', alto=.95, spalle=-.026, torace=-.024, vita=-.028, fianchi=-.001, fondo=-.012, petto_av=-.004, braccio=-.0135, avam=-.0085, coscia=-.0065, polpaccio=-.0080, collo=-.0115, mento=-.0065, seno=.017, mano=.90, glutei=.004),
 dict(nome='Donna normale', alto=.96, spalle=-.021, torace=-.018, vita=-.024, fianchi=.012, fondo=-.008, petto_av=-.002, braccio=-.0105, avam=-.0070, coscia=.0040, polpaccio=-.0045, collo=-.0105, mento=-.0065, seno=.028, mano=.91, glutei=.010),
 dict(nome='Donna muscolosa', alto=1.0, spalle=.002, torace=-.002, vita=-.012, fianchi=.012, fondo=.000, petto_av=.004, braccio=.0040, avam=.0015, coscia=.0140, polpaccio=.0045, collo=-.0040, mento=-.0045, seno=.024, mano=.95, glutei=.010, muscoli=.55)]
CHIAVI = ('spalle', 'torace', 'vita', 'fianchi', 'fondo', 'petto_av', 'braccio', 'avam', 'coscia', 'polpaccio', 'collo', 'mento', 'seno', 'glutei')

def _pieno(u): return u/(1 + np.abs(u)**5)**.2      # cresce fino al bordo del corpo, poi resta uguale: i vestiti larghi si spostano senza gonfiarsi
def _c(xs, ys): f = morbida(xs, ys); return lambda x: np.asarray(f(np.asarray(x, float)), float)

def sposta(k, P):
    """Di quanto si sposta ogni punto del corpo di base per diventare la forma k."""
    q = FORME[k]; P = np.asarray(P, float); fuori = np.zeros_like(P)
    if k == 1: return fuori
    g = {c: q.get(c, 0.0) for c in CHIAVI}; segno = np.where(P[:, 0] < 0, -1.0, 1.0); p = P*np.stack([segno, np.ones(len(P)), np.ones(len(P))], 1); x, y, z = p.T
    w = pesi(np.c_[np.maximum(x, .02), y, z]); br = sum(w[n + '.S'] for n in ('Braccio', 'Avambraccio', 'Mano', 'Dita1', 'Dita2', 'Pollice')); ga = sum(w[n + '.S'] for n in ('Coscia', 'Gamba', 'Piede')); testa = w['Testa']
    # Busto: larghezza e profondità cambiano con l'altezza.
    zz = [.80, .92, 1.03, 1.09, 1.17, 1.28, 1.405, 1.46, 1.53]
    ox = _c(zz, [g['fianchi']*.8, g['fianchi'], (g['fianchi'] + g['vita'])*.55, g['vita'], (g['vita'] + g['torace'])*.55, g['torace'], g['spalle'], g['collo'], g['collo']])(z)
    oy = _c(zz, [g['fondo']*.4, g['fondo']*.6, g['fondo'], g['fondo'], g['fondo'], g['fondo'], g['fondo']*.7, g['collo'], g['collo']])(z)
    hw = _c(zz, [.11, .136, .125, .116, .122, .143, .163, .06, .045])(z); hd = _c(zz, [.08, .09, .082, .077, .081, .093, .075, .05, .045])(z)
    dt = np.stack([ox*_pieno(x/hw), oy*_pieno(y/hd), 0*z], 1); davanti = passa(-y, -.01, .05)
    dt[:, 1] -= davanti*g['petto_av']*np.exp(-((z - 1.32)/.07)**2)*np.exp(-(x/.12)**4)
    dt[:, 1] -= davanti*g['seno']*np.exp(-(((x - .062)/.047)**2 + ((z - 1.292)/.046)**2)**1.15); dt[:, 1] += passa(y, -.01, .05)*g['glutei']*np.exp(-((x - .06)/.06)**2 - ((z - .90)/.075)**2)
    # Braccio: segue la spalla e si allarga intorno al suo asse. La mano cresce o cala dal polso.
    lu = (p - SPALLA) @ D; r = p - SPALLA - np.outer(lu, D); d = np.linalg.norm(r, axis=1); Rb = _c([-.05, .05, .15, .30, .40, .52, .60, .75], [.050, .048, .044, .038, .038, .026, .030, .030])(lu); ob = _c([-.05, .03, .14, .25, .34, .50, .54, .75], [g['braccio']*.6, g['braccio'], g['braccio'], g['braccio']*.6, g['avam'], g['avam']*.4, 0, 0])(lu)
    db = np.array([g['spalle'], 0, 0]) + r*((ob/Rb)/(1 + (d/Rb)**5)**.2)[:, None]; m = passa(lu, .50, .56)*(q.get('mano', 1) - 1); db += (p - POLSO)*m[:, None]*(1/(1 + (np.linalg.norm(p - POLSO, axis=1)/.20)**4)**.25)[:, None]
    # Gamba: si apre con i fianchi e torna dritta al piede; all'interno cresce meno, così le cosce non si incrociano.
    ax = _c([.0, .085, .49, .90], [.107, .102, .096, .086])(z); ay = _c([.0, .085, .49, .90], [.01, .018, -.006, .004])(z); Rg = _c([.0, .085, .20, .35, .49, .70, .90], [.036, .036, .040, .054, .050, .072, .082])(z)
    og = _c([.0, .085, .20, .34, .49, .62, .78, .90], [0, 0, g['polpaccio']*.5, g['polpaccio'], g['polpaccio']*.6, g['coscia']*.7, g['coscia'], g['coscia']*.8])(z); tx = _c([.0, .10, .49, .90], [g['fianchi']*.10, g['fianchi']*.12, g['fianchi']*.4, g['fianchi']*.55])(z)
    ux, uy = (x - ax)/Rg, (y - ay)/Rg; n = (1 + np.hypot(ux, uy)**5)**.2; dg = np.stack([tx + og*ux/n*np.where(ux < 0, .45, 1), og*uy/n, 0*z], 1)
    # Testa: cambiano solo mascella e collo.
    me = _c([1.45, 1.53, 1.555, 1.59, 1.66, 1.75], [g['collo'], g['collo'], (g['collo'] + g['mento'])*.5, g['mento'], g['mento']*.35, 0])(z); dh = np.stack([me*_pieno(x/.055), np.where(z < 1.55, g['collo']*_pieno((y - .01)/.045)*(1 - passa(z, 1.50, 1.55)), 0), g['mento']*.35*passa(-z, -1.60, -1.54)*np.exp(-(x/.03)**2)*testa*-1], 1)
    resto = np.maximum(0, 1 - br - ga - testa); fuori = dt*resto[:, None] + db*br[:, None] + dg*ga[:, None] + dh*testa[:, None]
    fuori[:, 0] *= np.clip(np.abs(P[:, 0])/.02, 0, 1)*segno; return fuori

# ---------- i muscoli in più: rilievi sul corpo di base ----------
def senza_testa(k):
    f = C.senza_testa; m = FORME[k].get('muscoli', 0)
    if not m: return f
    a = v(0, 1, 0); q = lambda c, r, assi=None: ellisse(c, r, assi)
    s = .6 + .4*m
    pett = specchio(q((.066, -.066, 1.322), (.072*s, .036*s, .044*s)), .006) if m > .8 else None
    delt = specchio(q(SPALLA + D*.045 - PALMO*.012, (.066, .052*s, .048*s), (D, (0, 1, 0), PALMO))); bici = specchio(q(SPALLA + D*.155 + v(0, -.022, 0), (.062, .034*s, .036*s), (D, (0, 1, 0), PALMO))); tric = specchio(q(SPALLA + D*.145 + v(0, .024, 0), (.066, .034*s, .038*s), (D, (0, 1, 0), PALMO)))
    trap = specchio(capsula((.024, .030, 1.488), (.120, .020, 1.428), .036*s, .034*s), .01); avam = specchio(q(GOMITO + D*.060, (.066, .042*s, .040*s), (D, (0, 1, 0), PALMO))); quad = specchio(q((.102, -.034, .70), (.050*s, .052*s, .125))); polp = specchio(q((.100, .030, .37), (.046*s, .042*s, .085)))
    g = [delt, bici, tric, trap, avam, quad, polp] + ([pett] if pett else [])
    for h in g: f = unione(.014, f, h)
    if m > .8:  # addominali: due file di piccoli cuscini
        for z in (1.215, 1.165, 1.118): f = unione(.010, f, specchio(q((.027, -.066 + (1.215 - z)*.05, z), (.025, .017, .023)), .002))
    return f

def sottotuta(f):
    c = gonfio(f, .0065); s = insieme(insieme(c, piano((0, 0, .99), (0, 0, -1)), .002), specchio(piano((.128, 0, 1.40), (1, 0, .35))), .002); s = meno(meno(s, ellisse((0, -.03, 1.52), (.085, .12, .115)), .002), specchio(capsula(SPALLA - D*.02 + v(.012, 0, .012), SPALLA + D*.30, .070, .074)), .002)
    return s, insieme(insieme(gonfio(f, .0055), piano((0, 0, 1.005), (0, 0, 1)), .002), piano((0, 0, .66), (0, 0, -1)), .002)

_forme = {}
def tutto(k, P):
    """Muscoli e forma insieme: prima il rilievo dei muscoli spinge in fuori, poi si cambia corporatura."""
    P = np.asarray(P, float); m = np.zeros_like(P)
    if FORME[k].get('muscoli'):
        f = _forme.setdefault(k, senza_testa(k)); q = P*[1, 1, 1]; b_ = C.senza_testa(*q.T); di = (np.clip(b_ - f(*q.T), 0, .03)*passa(b_, -.022, -.004))[:, None]; m = normali(C.senza_testa, q)*di
    return m + sposta(k, P + m)

def porta(k, P, N=None, e=.004):
    """Punti e normali del corpo di base portati nella forma k."""
    d = tutto(k, P)
    if N is None: return P + d
    J = np.stack([(tutto(k, P + e*np.eye(3)[i]) - tutto(k, P - e*np.eye(3)[i]))/(2*e) for i in range(3)], 1)   # J[:, i, j] = derivata di d_j lungo i
    n = N - np.einsum('nij,nj->ni', J, N); return P + d, n/np.linalg.norm(n, axis=1, keepdims=True)

# ---------- la griglia per il gioco ----------
PASSO = .03; DA = np.array([0, -.36, -.03]); QUANTI = (27, 34, 72)
def griglia(k):
    g = np.stack(np.meshgrid(*[DA[i] + PASSO*np.arange(QUANTI[i]) for i in range(3)], indexing='ij'), -1).reshape(-1, 3); return tutto(k, g)
