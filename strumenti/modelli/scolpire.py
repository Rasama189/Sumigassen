"""Scolpire con le distanze: ogni forma è una funzione f(x, y, z) che vale zero sulla superficie, meno dentro, più fuori.
Le forme si uniscono in modo morbido e solo alla fine diventano una maglia di triangoli. Misure in metri, z in alto, il personaggio guarda verso -y."""
import bpy, numpy as np, openvdb

F = np.float32
def v(*a): return np.array(a if len(a) > 1 else a[0], dtype=F)
def norma(a): a = np.asarray(a, dtype=F); return a / np.linalg.norm(a)

# ---------- forme ----------
def ellisse(c, r, assi=None):
    """Ellissoide; assi sono tre vettori riga, se non è dritto."""
    c, r = v(c), v(r)
    def f(x, y, z):
        x, y, z = x - c[0], y - c[1], z - c[2]
        if assi is not None: x, y, z = (a[0]*x + a[1]*y + a[2]*z for a in np.asarray(assi, dtype=F))
        k0 = np.sqrt((x/r[0])**2 + (y/r[1])**2 + (z/r[2])**2)
        k1 = np.sqrt((x/r[0]**2)**2 + (y/r[1]**2)**2 + (z/r[2]**2)**2)
        return k0*(k0 - 1)/np.maximum(k1, 1e-6)
    return f

def capsula(a, b, ra, rb=None):
    a, b = v(a), v(b); rb = ra if rb is None else rb
    ab = b - a; l2 = float(ab @ ab)
    def f(x, y, z):
        px, py, pz = x - a[0], y - a[1], z - a[2]
        t = np.clip((px*ab[0] + py*ab[1] + pz*ab[2])/l2, 0, 1)
        return np.sqrt((px - t*ab[0])**2 + (py - t*ab[1])**2 + (pz - t*ab[2])**2) - (ra + (rb - ra)*t)
    return f

def morbida(xs, ys):
    """Curva dolce che passa per i punti (Catmull-Rom, pendenze limitate)."""
    xs, ys = np.asarray(xs, dtype=float), np.asarray(ys, dtype=float)
    d = np.diff(ys)/np.diff(xs); m = np.zeros(len(xs)); m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(xs) - 1): m[i] = 0 if d[i-1]*d[i] <= 0 else 2*d[i-1]*d[i]/(d[i-1] + d[i])
    def f(x):
        x = np.clip(x, xs[0], xs[-1]); i = np.clip(np.searchsorted(xs, x) - 1, 0, len(xs) - 2)
        h = xs[i+1] - xs[i]; t = (x - xs[i])/h
        return ((2*t**3 - 3*t**2 + 1)*ys[i] + (t**3 - 2*t**2 + t)*h*m[i] + (3*t**2 - 2*t**3)*ys[i+1] + (t**3 - t**2)*h*m[i+1]).astype(F)
    return f

def solido(a, b, avanti, sezioni, spigolo=2.0, tappo=0.012, piega=None):
    """Un arto o un busto: sezioni (t, larghezza, profondità[, spostamento in avanti]) lungo l'asse da a a b.
    'avanti' è la direzione della profondità; spigolo 2 è un'ellisse, di più è più squadrato. piega(angolo, t) allarga o stringe."""
    a, b = v(a), v(b); asse = b - a; lungo = float(np.linalg.norm(asse)); asse = asse/lungo
    av = v(avanti); av = norma(av - asse*(av @ asse)); lato = np.cross(av, asse)
    s = [tuple(q) + (0,)*(4 - len(q)) for q in sezioni]; ts = [q[0] for q in s]
    la, pr, sp = (morbida(ts, [q[i] for q in s]) for i in (1, 2, 3))
    def f(x, y, z):
        px, py, pz = x - a[0], y - a[1], z - a[2]
        h = px*asse[0] + py*asse[1] + pz*asse[2]; t = h/lungo
        u = px*lato[0] + py*lato[1] + pz*lato[2]; w = px*av[0] + py*av[1] + pz*av[2] - sp(t)
        A, B = la(t), pr(t)
        if piega is not None: g = piega(np.arctan2(w, u), t); A, B = A*g, B*g
        r = (np.abs(u/A)**spigolo + np.abs(w/B)**spigolo)**(1/spigolo)
        d = (r - 1)*np.minimum(A, B)
        fine = np.maximum(ts[0]*lungo - h, h - ts[-1]*lungo)
        return smax(d, fine, tappo)
    return f

def scatola(c, meta, tondo=0.004, assi=None):
    c, meta = v(c), v(meta) - tondo
    def f(x, y, z):
        x, y, z = x - c[0], y - c[1], z - c[2]
        if assi is not None: x, y, z = (a[0]*x + a[1]*y + a[2]*z for a in np.asarray(assi, dtype=F))
        q = [np.abs(p) - m for p, m in zip((x, y, z), meta)]
        return np.sqrt(sum(np.maximum(p, 0)**2 for p in q)) + np.minimum(np.maximum(np.maximum(q[0], q[1]), q[2]), 0) - tondo
    return f

def piano(p, n):
    """Vale meno dalla parte opposta a n."""
    n = norma(n); k = float(v(p) @ n)
    return lambda x, y, z: x*n[0] + y*n[1] + z*n[2] - k

# ---------- unioni ----------
def smin(a, b, k):
    if k <= 0: return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0)/k
    return np.minimum(a, b) - h*h*h*k/6
def smax(a, b, k): return -smin(-a, -b, k)
def unione(k, *ff):
    def f(x, y, z):
        d = ff[0](x, y, z)
        for g in ff[1:]: d = smin(d, g(x, y, z), k)
        return d
    return f
def meno(f, g, k=0.0): return lambda x, y, z: smax(f(x, y, z), -g(x, y, z), k)
def insieme(f, g, k=0.0): return lambda x, y, z: smax(f(x, y, z), g(x, y, z), k)
def gonfio(f, q): return lambda x, y, z: f(x, y, z) - q
def specchio(f, dolce=0.0): return lambda x, y, z: f(np.sqrt(x*x + dolce*dolce) if dolce else np.abs(x), y, z)
def sinistra(f): return lambda x, y, z: f(-x, y, z)

# ---------- dalla distanza alla maglia ----------
def normali(f, P, e=0.0012):
    P = np.asarray(P, dtype=np.float64); x, y, z = P.T
    g = np.stack([f(x+e, y, z) - f(x-e, y, z), f(x, y+e, z) - f(x, y-e, z), f(x, y, z+e) - f(x, y, z-e)], 1)
    return g/np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)

def aderisci(f, P, giri=3):
    P = np.array(P, dtype=np.float64)
    for _ in range(giri):
        n = normali(f, P); P -= n*np.clip(f(*P.T), -0.004, 0.004)[:, None]
    return P

def maglia(nome, f, da, a, passo, triangoli=None, simmetrica=False, f_normali=None, tieni=None):
    """Fa la maglia di f dentro la scatola da-a. triangoli è quanti tenerne; tieni(P) dice quali punti restano."""
    da, a = np.array(da, dtype=float), np.array(a, dtype=float)
    i0 = np.floor(da/passo).astype(int); n = np.ceil(a/passo).astype(int) - i0 + 1
    if simmetrica: i0[0] = 0; n[0] = int(np.ceil(a[0]/passo)) + 1
    X, Y, Z = np.meshgrid(*[((np.arange(n[k]) + i0[k])*passo).astype(F) for k in range(3)], indexing='ij', sparse=True)
    d = np.broadcast_to(f(X, Y, Z), tuple(n)).astype(F)
    if simmetrica: d = np.concatenate([d[:0:-1], d], 0); i0[0] = -(n[0] - 1)
    banda = 4*passo; d = np.clip(d, -banda, banda)
    g = openvdb.FloatGrid(banda); g.copyFromArray(np.ascontiguousarray(d), ijk=tuple(int(q) for q in i0)); g.transform = openvdb.createLinearTransform(passo)
    P, T, Q = g.convertToPolygons(isovalue=0.0, adaptivity=0.0)
    m = bpy.data.meshes.new(nome); m.from_pydata(P.tolist(), [], Q.tolist() + T.tolist()); m.update()
    o = bpy.data.objects.new(nome, m); bpy.context.scene.collection.objects.link(o)
    if triangoli:
        quanti = sum(len(p.vertices) - 2 for p in m.polygons)
        if quanti > triangoli:
            q = o.modifiers.new('meno', 'DECIMATE'); q.ratio = triangoli/quanti
            applica(o)
    m = o.data
    if tieni is not None:
        import bmesh
        b = bmesh.new(); b.from_mesh(m); P = np.array([q.co for q in b.verts]); si = tieni(P)
        bmesh.ops.delete(b, geom=[q for q, s in zip(b.verts, si) if not s], context='VERTS'); b.to_mesh(m); b.free()
    P = aderisci(f, punti(m)); m.vertices.foreach_set('co', P.astype(F).ravel()); m.update()
    N = normali(f_normali or f, P)
    facce_fuori(m, N); liscia(m, N)
    return o

def punti(m):
    P = np.empty(len(m.vertices)*3, dtype=F); m.vertices.foreach_get('co', P); return P.reshape(-1, 3).astype(np.float64)

def facce_fuori(m, N):
    if not len(m.polygons): return
    s = 0.0
    for p in list(m.polygons)[::max(1, len(m.polygons)//400)]: s += float(np.dot(p.normal, N[p.vertices[0]]))
    if s < 0: m.flip_normals(); m.update()

def liscia(m, N):
    m.polygons.foreach_set('use_smooth', [True]*len(m.polygons)); m.normals_split_custom_set_from_vertices(np.asarray(N, dtype=float).tolist()); m.update()

def applica(o):
    bpy.context.view_layer.objects.active = o
    for q in list(o.modifiers): _applica(o, q)
def _applica(o, q):
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o]): bpy.ops.object.modifier_apply(modifier=q.name)

def da_punti(nome, P, facce, N=None):
    m = bpy.data.meshes.new(nome); m.from_pydata([tuple(map(float, p)) for p in P], [], [tuple(int(i) for i in q) for q in facce]); m.update()
    o = bpy.data.objects.new(nome, m); bpy.context.scene.collection.objects.link(o)
    if N is not None: liscia(m, N)
    else: m.polygons.foreach_set('use_smooth', [True]*len(m.polygons))
    return o

def unisci(nome, oggetti):
    """Più oggetti in uno, tenendo i materiali e le normali."""
    oggetti = [o for o in oggetti if o is not None]
    with bpy.context.temp_override(object=oggetti[0], active_object=oggetti[0], selected_objects=oggetti, selected_editable_objects=oggetti): bpy.ops.object.join()
    oggetti[0].name = nome; oggetti[0].data.name = nome
    return oggetti[0]

# ---------- strisce, stoffe e ciocche ----------
def poggia(f, P, alto, giri=14):
    """Porta i punti sulla superficie di f, alzati di 'alto'."""
    P = np.array(P, dtype=np.float64)
    for _ in range(giri):
        n = normali(f, P); P -= n*np.clip(f(*P.T) - alto, -.03, .03)[:, None]
    return P

def filo(Q, quanti):
    """Una linea morbida per i punti dati, a passi uguali."""
    Q = np.asarray(Q, float); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))]; g = [morbida(s, Q[:, k]) for k in range(3)]
    return np.stack([q(np.linspace(0, s[-1], quanti)) for q in g], 1).astype(float)

def nastro(nome, f, Q, largo, spesso=.004, alto=0.0, quanti=40, chiuso=False, fine=None):
    """Una striscia stesa sopra una superficie: colletti, corde, bordi. fine(t) cambia la larghezza lungo la striscia."""
    Q = np.array(Q, float); lontani = Q[:, 1] <= -.195          # y = -.2 vuol dire: vieni da davanti e fermati sulla superficie
    if lontani.any():
        y = np.full(len(Q), -.26)
        for _ in range(70): y = y + np.clip(f(Q[:, 0], y, Q[:, 2]) - alto, -.02, .02)*.8
        Q[lontani, 1] = y[lontani]
    C = poggia(f, filo(Q, quanti), alto); n = len(C)
    if chiuso: C = C[:-1]; n -= 1
    T = np.roll(C, -1, 0) - np.roll(C, 1, 0)
    if not chiuso: T[0], T[-1] = C[1] - C[0], C[-1] - C[-2]
    N = normali(f, C); B = np.cross(T, N); B /= np.linalg.norm(B, axis=1, keepdims=True)
    k = np.ones(n) if fine is None else np.array([fine(q) for q in np.linspace(0, 1, n)]); righe, norme = [], []
    for u, h, bn in ((-1, -.003, -.9), (-.92, spesso*.9, -.35), (0, spesso*1.12, 0), (.92, spesso*.9, .35), (1, -.003, .9)):
        base = poggia(f, C + B*(u*largo/2*k)[:, None], alto, 5); nn = normali(f, base); righe.append(base + nn*h); q = nn + B*bn; norme.append(q/np.linalg.norm(q, axis=1, keepdims=True))
    m = len(righe); P, NN = np.stack(righe, 1).reshape(-1, 3), np.stack(norme, 1).reshape(-1, 3); q = []
    for i in range(n if chiuso else n - 1):
        j = (i + 1) % n
        for a in range(m - 1): q.append((i*m + a, i*m + a + 1, j*m + a + 1, j*m + a))
    if not chiuso: q += [tuple(range(m)), tuple(reversed(range((n - 1)*m, n*m)))]
    o = da_punti(nome, P, q); facce_fuori(o.data, NN); liscia(o.data, NN); return o

def stoffa(nome, P, spesso=.005, taglio=None):
    """Un telo da una griglia di punti (righe, colonne, 3), con spessore. taglio divide le righe in due pezzi di colore diverso."""
    P = np.asarray(P, float); du, dv_ = np.gradient(P, axis=1), np.gradient(P, axis=0); N = np.cross(du, dv_); N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-9)
    r, c = P.shape[:2]; pezzi = [(0, r)] if taglio is None else [(0, taglio + 1), (taglio, r)]; fuori = []
    for j, (a, b) in enumerate(pezzi):
        A, NA = P[a:b], N[a:b]; h = b - a; V = np.concatenate([(A + NA*spesso/2).reshape(-1, 3), (A - NA*spesso/2).reshape(-1, 3)]); W = np.concatenate([NA.reshape(-1, 3), -NA.reshape(-1, 3)]); k = h*c; q = []
        for i in range(h - 1):
            for l in range(c - 1): s = i*c + l; q += [(s, s + 1, s + c + 1, s + c), (k + s, k + s + c, k + s + c + 1, k + s + 1)]
        giro = [l for l in range(c)] + [i*c + c - 1 for i in range(1, h)] + [(h - 1)*c + l for l in range(c - 2, -1, -1)] + [i*c for i in range(h - 2, 0, -1)]
        for x, y in zip(giro, giro[1:] + giro[:1]): q.append((y, x, k + x, k + y))
        o = da_punti(f'{nome} {j}', V, q); facce_fuori(o.data, W); liscia(o.data, W); fuori.append(o)
    return fuori

def ciocca(nome, Q, larga, spessa, fuori, quanti=12, punta=.8, attacco=.55):
    """Una ciocca di capelli: segue la linea Q, larga in mezzo e a punta in fondo. fuori(p) dice da che parte guarda la testa."""
    C = filo(Q, quanti); T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); O = np.array([fuori(p) for p in C])
    O -= T*np.sum(O*T, 1, keepdims=True); O /= np.linalg.norm(O, axis=1, keepdims=True); B = np.cross(T, O); t = np.linspace(0, 1, quanti)
    k = np.where(t < .35, attacco + (1 - attacco)*np.sin(t/.35*np.pi/2), np.maximum(0, 1 - (np.maximum(t - .35, 0)/.65)**(1 + punta))); k[-1] = .001
    giro = [(-1, 0), (-.55, .75), (0, 1.15), (.55, .75), (1, 0), (0, -.55)]; P, N = [], []
    for u, h in giro:
        P.append(C + B*(u*larga/2*k)[:, None] + O*(h*spessa*(k**.7))[:, None]); q = B*(u*.75) + O*(.75 if h > 0 else .15 if h == 0 else -1); N.append(q/np.linalg.norm(q, axis=1, keepdims=True))
    m = len(giro); P, N = np.stack(P, 1).reshape(-1, 3), np.stack(N, 1).reshape(-1, 3); q = [(i*m + a, i*m + (a + 1) % m, (i + 1)*m + (a + 1) % m, (i + 1)*m + a) for i in range(quanti - 1) for a in range(m)] + [tuple(range(m))]
    o = da_punti(nome, P, q); facce_fuori(o.data, N); liscia(o.data, N); return o
