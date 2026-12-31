"""Gli attrezzi per fare i pezzi del guardaroba: superfici sul corpo, tubi, torniti, cristalli, gonne, copie a specchio."""
import bpy, numpy as np
from mathutils.bvhtree import BVHTree
from mathutils import Vector
from scolpire import *
from ossa import *
import corpo as C, foto

# Ogni parte ha il nome di un ruolo: il gioco lo colora con la tinta scelta. Qui servono solo per le fotografie.
RUOLI = dict(primo=(0x343F6B, 0x8F88B8), secondo=(0x7C86A8, 0x9A94B8), accento=(0xD2452F, 0xA87088), scuro=(0x23252F, 0x9A94B4), chiaro=(0xF4EBD9, 0xC9BBC4), metallo=(0xC3CAD8, 0x9AA0C4), oro=(0xD6AE52, 0xB98C7C), cuoio=(0x6B4B3A, 0xA08494),
             legno=(0xB98A5A, 0xB08C88), paglia=(0xDDC183, 0xBE9A84), pelo=(0xB59A7E, 0xA48C94), osso=(0xEDE3C8, 0xBCA6A8), pietra=(0x7E7A80, 0x9C94B0), luce=(0x7FE3F2, 0xFFFFFF), capelli=(0xE9E6EC, 0xA9A3CC), verde=(0x5F8F4E, 0x8C98A4), petalo=(0xF2A9BE, 0xC893B0),
             pelle=(0xF9DCC0, 0xD9A9A0), sotto=(0x3A3D4A, 0x9A94B4), palpebra=(0xEBC0A6, 0xD9A9A0), legnochiaro=(0xEBD3AC, 0xD3B4A2))
PIATTI = dict(bianco=0xFFFFFF, lucetta=0xFFFFFF, pupilla=0x14161C, iride=0x3FA7C9, iride2=0x1D4F70, ciglia=0x1B1C24, ciglio=0x8A8796, bocca=0x7A3B3B, lingua=0xE0707A, segno=0x1B1C24, segno2=0xC93A34, rossore=0xF2A79B, segno3=0xFBF6EA)
def mat(n):
    if n in PIATTI: return foto.materiale(n, PIATTI[n], luce=1, contorno=False)
    return foto.materiale(n, *RUOLI[n], luce=1 if n == 'luce' else 0)

su, av = v(0, 0, 1), v(0, -1, 0)
TESTA, PETTO, BACINO = ({'rigido': n} for n in ('Testa', 'Petto', 'Bacino'))
def ferma(n): return {'rigido': n}

def normali_di(m):
    """Le normali, una per vertice, come sono state scritte."""
    n = len(m.loops); a = np.empty(n*3, np.float32); m.corner_normals.foreach_get('vector', a); i = np.empty(n, np.int32); m.loops.foreach_get('vertex_index', i)
    N = np.zeros((len(m.vertices), 3)); np.add.at(N, i, a.reshape(-1, 3)); return N/np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)

def trasforma(o, R, t=(0, 0, 0)):
    """Gira e sposta un oggetto portandosi dietro le normali. R può anche specchiare."""
    R = np.asarray(R, float); N = normali_di(o.data) @ R.T; P = punti(o.data) @ R.T + np.asarray(t, float); o.data.vertices.foreach_set('co', P.astype(F).ravel())
    if np.linalg.det(R) < 0: o.data.flip_normals()
    o.data.update(); liscia(o.data, N/np.linalg.norm(N, axis=1, keepdims=True)); return o

def copia(o): c = o.copy(); c.data = o.data.copy(); bpy.context.scene.collection.objects.link(c); return c
def _solo_sinistra(P): P = np.asarray(P, float); return {n: q for n, q in pesi(np.c_[np.maximum(P[:, 0], .03), P[:, 1:]]).items() if not n.endswith(".D")}
def coppia(parti):
    """Le parti fatte a sinistra più le loro gemelle a destra."""
    parti = [(m, q, k) for m, o, k in parti for q in (o if isinstance(o, list) else [o])]; r = []
    for m, o, k in parti:   # la parte sinistra non deve mai seguire il lato destro, nemmeno dove passa oltre il centro
        k = dict(k); g_ = k.pop('gonna', 0.0) if not ('w' in k or 'rigido' in k) else 0; r.append((m, o, k if 'w' in k or 'rigido' in k else {'w': _solo_sinistra}))
    parti = list(r)
    for m, o, k in parti:
        k = dict(k)
        if 'rigido' in k: k['rigido'] = k['rigido'].replace('.S', '.D')
        if 'w' in k: f = k['w']; k['w'] = lambda P, f=f: {n.replace('.S', '.D') if n.endswith('.S') else n: q for n, q in f(np.asarray(P)*[-1, 1, 1]).items()}
        r.append((m, trasforma(copia(o), np.diag([-1., 1, 1])), k))
    return r

# ---------- forme a pochi triangoli ----------
def _norm(a): return a/np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)
def tubo(Q, r, lati=8, quanti=None, piatto=1.0, verso=None, punta=False, chiuso=False):
    """Un tubo lungo i punti Q. r è un numero o r(t); piatto lo schiaccia nella direzione 'verso'."""
    Q = np.asarray(Q, float); n = quanti or max(4, 3*len(Q) - 2)
    if chiuso: C_ = filo(np.vstack([Q, Q[:1]]), n + 1)[:-1]; T = np.roll(C_, -1, 0) - np.roll(C_, 1, 0)
    else: C_ = filo(Q, n) if len(Q) > 2 else np.linspace(Q[0], Q[1], n); T = np.gradient(C_, axis=0)
    T = _norm(T); t = np.linspace(0, 1, n); R = np.array([r(k) for k in t]) if callable(r) else np.full(n, float(r)); U = np.zeros((n, 3))
    u = np.array(verso if verso is not None else (0, 0, 1) if abs(T[0][2]) < .9 else (0, 1, 0), float)
    for i in range(n):
        if verso is not None: u = np.array(verso, float)
        u = u - T[i]*(u @ T[i]); k = np.linalg.norm(u); u = U[i-1] if k < 1e-6 else u/k; U[i] = u
    W = np.cross(T, U); a = np.arange(lati)*2*np.pi/lati; c, s = np.cos(a), np.sin(a); P = C_[:, None] + (U[:, None]*c[None, :, None]*piatto + W[:, None]*s[None, :, None])*R[:, None, None]; N = _norm(U[:, None]*c[None, :, None]/max(piatto, .05) + W[:, None]*s[None, :, None]); N = _norm(N - T[:, None]*(np.gradient(R)/np.maximum(np.linalg.norm(np.gradient(C_, axis=0), axis=1), 1e-6))[:, None, None]*.8)
    q = [(i*lati + j, i*lati + (j + 1) % lati, ((i + 1) % n)*lati + (j + 1) % lati, ((i + 1) % n)*lati + j) for i in range(n if chiuso else n - 1) for j in range(lati)]; P, N = P.reshape(-1, 3), N.reshape(-1, 3)
    if not chiuso:
        for i, v_ in ((0, -1), (n - 1, 1)): P = np.vstack([P, C_[i] + T[i]*R[i]*.35*v_]); N = np.vstack([N, T[i]*v_]); k = len(P) - 1; q += [(i*lati + j, i*lati + (j + 1) % lati, k) if v_ > 0 else (i*lati + (j + 1) % lati, i*lati + j, k) for j in range(lati)]
    o = da_punti('tubo', P, q); o.data.validate(); facce_fuori(o.data, N); liscia(o.data, N); return o

def tornito(a, b, profilo, lati=20, schiaccia=1.0, verso=(0, -1, 0)):
    """Un profilo (t, raggio) che gira intorno all'asse da a a b. Può andare avanti e indietro: così si fanno orli e tese."""
    a, b = np.array(a, float), np.array(b, float); L = np.linalg.norm(b - a); T = (b - a)/L; w = np.array(verso if abs(np.dot(verso, T)) < .9 else (0, 0, 1), float); w = _norm(w - T*(w @ T)); l = np.cross(w, T); pr = np.array(profilo, float); g = np.arange(lati)*2*np.pi/lati
    cerchio = np.cos(g)[:, None]*w*schiaccia + np.sin(g)[:, None]*l; P = (a + T*L*pr[:, :1])[:, None] + cerchio[None]*pr[:, 1][:, None, None]; d = np.gradient(pr, axis=0); d[:, 0] *= L; d = _norm(d); N = _norm(cerchio[None]*d[:, 0][:, None, None] - T*d[:, 1][:, None, None])
    n = len(pr); q = [(i*lati + j, i*lati + (j + 1) % lati, (i + 1)*lati + (j + 1) % lati, (i + 1)*lati + j) for i in range(n - 1) for j in range(lati)]; o = da_punti('tornito', P.reshape(-1, 3), q); N = N.reshape(-1, 3)
    # Il verso giusto è quello in cui il volume chiuso dal profilo è positivo.
    area = float(np.sum(pr[:-1, 1]*pr[1:, 0] - pr[1:, 1]*pr[:-1, 0])) + 0; N = N*(1 if area >= 0 else -1); facce_fuori(o.data, N); liscia(o.data, N); return o

def sfera(c, r, lati=10, assi=None):
    r = np.array((r, r, r) if np.isscalar(r) else r, float); g, h = np.arange(lati)*2*np.pi/lati, np.linspace(0, np.pi, max(5, lati//2 + 1))[1:-1]; S = np.array([(np.sin(k)*np.cos(j), np.sin(k)*np.sin(j), np.cos(k)) for k in h for j in g] + [(0, 0, 1), (0, 0, -1)]); A = np.eye(3) if assi is None else np.asarray(assi, float)
    m = len(h); q = [(i*lati + j, i*lati + (j + 1) % lati, (i + 1)*lati + (j + 1) % lati, (i + 1)*lati + j) for i in range(m - 1) for j in range(lati)] + [((j + 1) % lati, j, m*lati) for j in range(lati)] + [((m - 1)*lati + j, (m - 1)*lati + (j + 1) % lati, m*lati + 1) for j in range(lati)]
    N = _norm(S/r) @ A; o = da_punti('sfera', np.array(c, float) + (S*r) @ A, q); facce_fuori(o.data, N); liscia(o.data, N); return o

def scheggia(a, b, r, lati=5, giro=0.3, vita=.3, piatto=1.0, verso=None):
    """Un cristallo o una punta: facce piane, con lo spigolo che resta spigolo."""
    a, b = np.array(a, float), np.array(b, float); T = _norm(b - a); w = np.array(verso if verso is not None else (0, 0, 1) if abs(T[2]) < .8 else (0, 1, 0), float); w = _norm(w - T*(w @ T)); l = np.cross(w, T); g = np.arange(lati)*2*np.pi/lati + giro
    an = [a + (b - a)*k + (np.cos(q)*w*piatto + np.sin(q)*l)*r*s for k, s in ((0, .72), (vita, 1)) for q in g]; P, q = [], []
    def faccia(*pp): i = len(P); P.extend(pp); q.append(tuple(range(i, i + len(pp))))
    for j in range(lati): k = (j + 1) % lati; faccia(an[j], an[k], an[lati + k], an[lati + j]); faccia(an[lati + j], an[lati + k], b)
    faccia(*[an[j] for j in range(lati)][::-1]); P = np.array(P); c = a + (b - a)*vita; N = np.zeros_like(P)
    # Normali un poco arrotondate: il contorno resta chiuso.
    for f in q: n = np.cross(P[f[1]] - P[f[0]], P[f[2]] - P[f[0]]); n = _norm(n)*(1 if n @ (P[list(f)].mean(0) - c) >= 0 else -1); N[list(f)] = [_norm(n*.62 + _norm(P[i] - c)*.38) for i in f]
    o = da_punti('scheggia', P, q); facce_fuori(o.data, N); liscia(o.data, N); return o

def lastra(contorno, spesso, o_, x_, y_, gonfia=0.0, lisce=False):
    """Una sagoma piatta con spessore: contorno in due dimensioni, messo nello spazio con origine o_ e assi x_, y_."""
    from mathutils.geometry import tessellate_polygon
    c = np.array(contorno, float); o_, x_, y_ = (np.array(k, float) for k in (o_, x_, y_)); n = _norm(np.cross(x_, y_)); m = c.mean(0); B = o_ + c[:, :1]*x_ + c[:, 1:2]*y_; k = len(c); area = np.sum(c[:, 0]*np.roll(c[:, 1], -1) - np.roll(c[:, 0], -1)*c[:, 1]); 
    if area < 0: B = B[::-1]; c = c[::-1]
    f = _norm((c - m)[:, :1]*x_ + (c - m)[:, 1:2]*y_); P = np.vstack([B + n*spesso/2, B - n*spesso/2]); N = np.vstack([_norm(n + f*.45), _norm(-n + f*.45)]); t = tessellate_polygon([[Vector((*q, 0)) for q in c]]); q = []
    for a in t: s = np.cross(np.append(c[a[1]] - c[a[0]], 0), np.append(c[a[2]] - c[a[0]], 0))[2]; a = a if s > 0 else a[::-1]; q += [tuple(a), tuple(i + k for i in a[::-1])]
    q += [(i, i + k, (i + 1) % k + k, (i + 1) % k) for i in range(k)]; o = da_punti('lastra', P, q); m_ = o.data; 
    if gonfia: pass
    facce_fuori(m_, N); liscia(m_, N); return o

# ---------- nastri e anelli sul corpo ----------
def esci(f, c, q, z, alto=0.0, massimo=.42):
    """Dal centro c si va in fuori lungo l'angolo q finché si esce dalla superficie, senza cambiare quota."""
    T = np.linspace(.004, massimo, 160); d = np.stack([np.sin(q), -np.cos(q)], 1); X, Y = c[:, :1] + d[:, :1]*T, c[:, 1:2] + d[:, 1:2]*T; val = f(X.astype(F), Y.astype(F), np.repeat(np.asarray(z, float)[:, None], len(T), 1).astype(F)) > alto
    r = np.where(val.any(1), T[val.argmax(1)], .10); return np.c_[c + d*r[:, None], z]
def anello(f, z, largo, spesso=.004, alto=0.0, n=44, da=0, a=360, rx=.21, ry=.17, cy=0.0, fine=None):
    """Un giro intorno al busto o alla testa; z può essere una funzione dell'angolo (0 davanti, 90 a sinistra)."""
    q = np.radians(np.linspace(da, a, n)); h = [z(np.degrees(k)) if callable(z) else z for k in q]; Q = esci(f, np.tile([0, cy], (n, 1)), q, np.array(h, float), alto); return nastro('giro', f, Q, largo, spesso, alto, n, chiuso=abs(a - da) >= 359.9, fine=fine)
def al_braccio(t, q=0, r=.06): """Un punto intorno al braccio: t da 0 alla spalla a 1 al gomito, poi fino a 2 al polso; q=0 è fuori."""; k = np.radians(q); c = SPALLA + (GOMITO - SPALLA)*t if t <= 1 else GOMITO + (POLSO - GOMITO)*(t - 1); return np.array(c + (-PALMO*np.cos(k) + v(0, -np.sin(k), 0))*r, float)
def giro_braccio(f, t, largo, spesso=.004, alto=0.0, n=26): return nastro('giro', f, [al_braccio(t, q) for q in np.linspace(0, 360, n)], largo, spesso, alto, n, chiuso=True)
def asse_gamba(z): return np.array([np.interp(z, [.085, .49, .90], [.102, .096, .086]), np.interp(z, [.085, .49, .90], [.018, -.006, .004])])
def solo_sinistra(f): return lambda x, y, z: np.maximum(f(x, y, z), .003 - x)
def spirale_gamba(f, z0, z1, giri, largo, spesso=.003, n=None): n = n or int(17*giri); g = solo_sinistra(f); h = np.linspace(z0, z1, n); q = np.linspace(0, 2*np.pi*giri, n); return nastro('benda', g, esci(g, np.array([asse_gamba(k) for k in h]), q, h), largo, spesso, 0, n)
def giro_gamba(f, z, largo, spesso=.004, alto=0.0, n=30, r=.09, da=0, a=360):
    g = solo_sinistra(f); q = np.radians(np.linspace(da, a, n)); h = np.array([z(np.degrees(k)) if callable(z) else z for k in q], float); Q = esci(g, np.array([asse_gamba(k) for k in h]), q, h, alto); f = g; return nastro('giro', f, Q, largo, spesso, alto, n, chiuso=abs(a - da) >= 359.9)
def spirale(f, punto, giri, largo, spesso=.003, alto=0.0, n=None): t = np.linspace(0, 1, n or int(26*giri)); return nastro('benda', f, [punto(k, 360*giri*k) for k in t], largo, spesso, alto, len(t))

def telo(dentro, a0, a1, alto, basso, righe=12, colonne=13, svaso=.0026, pieghe=.010, fitte=1.5, stacco=.006, fase=0.0, spesso=.006, bordo=None, centro=(0, 0), tondo=.030, massimo=.60, ritorna=False):
    """Un lembo di gonna che scende stando sempre fuori da 'dentro'. alto e basso possono dipendere dalla colonna (0..1)."""
    al = alto if callable(alto) else (lambda k: alto); ba = basso if callable(basso) else (lambda k: basso); k = np.linspace(0, 1, colonne); ang = np.radians(a0 + (a1 - a0)*k); intero = abs(a1 - a0) >= 359.9; T = np.linspace(.04, massimo, 100); d = np.stack([np.sin(ang), -np.cos(ang)], 1); P = np.zeros((righe, colonne, 3)); prima = np.zeros(colonne)
    for j in range(righe):
        t = j/(righe - 1); z = np.array([al(q) + (ba(q) - al(q))*t for q in k]); X = centro[0] + d[:, :1]*T; Y = centro[1] + d[:, 1:2]*T; val = dentro(X.astype(F), Y.astype(F), np.repeat(z[:, None], len(T), 1).astype(F)); ultimo = np.where(val < 0, T, .0).max(1); r = np.maximum(np.maximum(ultimo, .08) + stacco, prima + (svaso if j else 0))
        if not intero: r = np.maximum(r, .5*(np.r_[r[1:], r[-1]] + np.r_[r[0], r[:-1]]) - .004)
        prima = r; e = 2*k - 1; piega = pieghe*np.sin(np.arange(colonne)*fitte + fase)*t; giu = 0 if intero else t*tondo*(1 - e*e); P[j] = np.stack([centro[0] + d[:, 0]*(r + piega), centro[1] + d[:, 1]*(r + piega), z - giu], 1)
    return P if ritorna else stoffa('telo', P, spesso, bordo)

def griglia_telo(f, righe, colonne, spesso=.006, taglio=None): """Un telo da una funzione f(u, t) -> punto, con u da -1 a 1 e t da 0 a 1."""; return stoffa('telo', [[f(u, t) for u in np.linspace(-1, 1, colonne)] for t in np.linspace(0, 1, righe)], spesso, taglio)

# ---------- montare un pezzo ----------
def monta(nome, parti, sk):
    """Unisce le parti in un oggetto solo legato allo scheletro, con un materiale per ruolo."""
    ogg = []
    for m, o, k in parti:
        for q in (o if isinstance(o, list) else [o]):
            nn = normali_di(q.data); male = sum(float(np.dot(p.normal, nn[list(p.vertices)].sum(0))) < -.2 for p in q.data.polygons)
            if male > .03*len(q.data.polygons) and m not in PIATTI: print('   facce rovesciate:', nome, m, q.name, male, 'su', len(q.data.polygons))
            q.data.materials.clear(); q.data.materials.append(mat(m)); k_ = dict(k); w = k_.pop('w', None); lega(q, sk, w=w(punti(q.data)) if w else None, rigido=k_.pop('rigido', None), **k_); ogg.append(q)
    return unisci(nome, ogg)

def coperti(o, P, N, vicini, lontano=.055, anelli=1):
    """Quali punti del corpo stanno sotto questo pezzo: da lì si guarda fuori in cinque direzioni e il pezzo c'è sempre."""
    b = BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get()) if False else BVHTree.FromPolygons([q.co[:] for q in o.data.vertices], [p.vertices[:] for p in o.data.polygons]); T = _norm(np.cross(N, np.where(np.abs(N[:, 2:3]) < .8, [[0, 0, 1.]], [[0, 1., 0]]))); U = np.cross(N, T); si = np.ones(len(P), bool)
    lo, hi = np.array([q.co[:] for q in o.data.vertices]).min(0) - .03, np.array([q.co[:] for q in o.data.vertices]).max(0) + .03; si &= np.all((P > lo) & (P < hi), axis=1)
    for a, c in ((0, 0), (.55, 0), (-.55, 0), (0, .55), (0, -.55)):
        d = _norm(N + T*a + U*c)
        for i in np.nonzero(si)[0]:
            if b.ray_cast(Vector(P[i] - N[i]*.003), Vector(d[i]), lontano)[0] is None: si[i] = False
    for _ in range(anelli): e = np.ones(len(P), bool); i, j = vicini.T; e[i[~si[j]]] = False; e[j[~si[i]]] = False; si &= e
    return si
