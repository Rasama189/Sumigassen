"""Lo scheletro, uguale per personaggio e manichino, e quanto ogni punto segue ogni osso."""
import bpy, numpy as np
from mathutils import Vector
from scolpire import v, norma

R = float(np.sqrt(0.5))
D = v(R, 0, -R)            # il braccio a riposo scende a 45 gradi
PALMO = v(-R, 0, -R)       # dove guarda il palmo
SPALLA = v(0.163, 0.012, 1.405); GOMITO = SPALLA + D*0.272; POLSO = GOMITO + D*0.248; NOCCHE = POLSO + D*0.088; FALANGE = NOCCHE + D*0.036; DITA = NOCCHE + D*0.075
ANCA = v(0.086, 0.004, 0.90); GINOCCHIO = v(0.096, -0.006, 0.49); CAVIGLIA = v(0.102, 0.018, 0.085); PUNTA = v(0.112, -0.10, 0.022)

CENTRALI = {'Bacino': ((0, .006, .92), (0, .004, 1.03), None), 'Vita': ((0, .004, 1.03), (0, .004, 1.17), 'Bacino'), 'Petto': ((0, .004, 1.17), (0, .016, 1.45), 'Vita'),
            'Collo': ((0, .016, 1.45), (0, .004, 1.53), 'Petto'), 'Testa': ((0, .004, 1.53), (0, .004, 1.78), 'Collo'),
            'Mantello1': ((0, .10, 1.40), (0, .125, 1.12), 'Petto'), 'Mantello2': ((0, .125, 1.12), (0, .15, .84), 'Mantello1'), 'Mantello3': ((0, .15, .84), (0, .18, .56), 'Mantello2')}
IMPUGNA = POLSO + D*.074 + PALMO*.030
LATERALI = {'Arma': (IMPUGNA, IMPUGNA + v(0, -.15, 0), 'Mano'), 'Clavicola': ((.025, .008, 1.425), SPALLA, 'Petto'), 'Braccio': (SPALLA, GOMITO, 'Clavicola'), 'Avambraccio': (GOMITO, POLSO, 'Braccio'), 'Mano': (POLSO, NOCCHE, 'Avambraccio'),
            'Dita1': (NOCCHE, FALANGE, 'Mano'), 'Dita2': (FALANGE, DITA, 'Dita1'), 'Pollice': (POLSO + D*.03 + v(0, -.026, 0), POLSO + D*.078 + v(0, -.062, 0), 'Mano'),
            'Coscia': (ANCA, GINOCCHIO, 'Bacino'), 'Gamba': (GINOCCHIO, CAVIGLIA, 'Coscia'), 'Piede': (CAVIGLIA, PUNTA, 'Gamba')}

def armatura(nome='Scheletro'):
    a = bpy.data.armatures.new(nome); o = bpy.data.objects.new(nome, a); bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
    def osso(n, t, c, p, rollio):
        b = a.edit_bones.new(n); b.head, b.tail = Vector(map(float, t)), Vector(map(float, c)); b.parent = a.edit_bones[p] if p else None
        b.align_roll(Vector(rollio)); b.use_deform = True
    for n, (t, c, p) in CENTRALI.items(): osso(n, t, c, p, (0, -1, 0))
    for lato, s in (('S', 1), ('D', -1)):
        for n, (t, c, p) in sorted(LATERALI.items(), key=lambda q: q[0] == 'Arma'):
            m = np.array([s, 1, 1])
            osso(f'{n}.{lato}', np.array(t)*m, np.array(c)*m, p if p in CENTRALI else f'{p}.{lato}', (0, -1, 0) if n not in ('Piede', 'Arma') else (0, 0, 1))
    bpy.ops.object.mode_set(mode='OBJECT'); o.select_set(False); a.display_type = 'STICK'
    return o

def passa(x, da, a):
    t = np.clip((x - da)/(a - da), 0, 1); return t*t*(3 - 2*t)

def pesi(P, gonna=0.0):
    """Quanto ogni punto segue ogni osso: dipende solo da dov'è, così il vestito segue il corpo che copre.
    gonna allarga il passaggio tra una gamba e l'altra, per le stoffe che pendono davanti."""
    x, y, z = np.asarray(P, dtype=float).T; ax = np.abs(x); w = {}
    p = np.stack([ax, y, z], 1)
    lungo = (p - SPALLA) @ D
    braccio = passa(lungo, -0.045, 0.055)*passa(ax, 0.105, 0.165)*(z > 0.6)
    # Sotto l'ascella decide la distanza dall'asse del braccio, non solo la posizione.
    fuori = np.linalg.norm(p - SPALLA - np.outer(np.clip(lungo, 0, .6), D), axis=1); limite = .080 + .040*passa(lungo, .10, .25) + .100*passa(lungo, .22, .40); braccio = braccio*(1 - passa(fuori, limite, limite + .045))
    clav = passa(ax, 0.05, 0.15)*passa(z, 1.33, 1.42)*(1 - braccio)*0.6
    gambe = passa(-z, -0.945, -0.815)*(ax < .5)
    destra = passa(x, -0.012 - gonna, 0.012 + gonna)
    centro = np.maximum(0, 1 - braccio - clav); bassi = np.minimum(gambe, centro)*(1 - braccio); alto = centro - bassi
    b = passa(z, .98, 1.08); c = passa(z, 1.12, 1.24); d = passa(z, 1.435, 1.485); e = passa(z, 1.505, 1.555)
    w['Bacino'] = alto*(1 - b); w['Vita'] = alto*b*(1 - c); w['Petto'] = alto*c*(1 - d); w['Collo'] = alto*d*(1 - e); w['Testa'] = alto*e
    g = passa(lungo, .272 - .04, .272 + .04); h = passa(lungo, .52 - .022, .52 + .022); i = passa(lungo, .608 - .012, .608 + .012); l = passa(lungo, .644 - .01, .644 + .01)
    s = y; asse_p = LATERALI['Pollice']; pa, pb = np.array(asse_p[0], float), np.array(asse_p[1], float); dp = norma(pb - pa)
    lp = (p - pa) @ dp; dist = np.linalg.norm(p - pa - np.outer(np.clip(lp, 0, .08), dp), axis=1)
    pol = passa(lp, .0, .022)*(1 - passa(dist, .017, .024))*passa(-s, .026, .034)*(lungo > .52)
    k = passa(-z, -.535, -.445); n = passa(-z, -.125, -.075)
    for lato, segno in (('S', destra), ('D', 1 - destra)):
        mio = (x > 0) if lato == 'S' else (x <= 0)
        br = braccio*mio
        w['Clavicola.'+lato] = clav*mio; w['Braccio.'+lato] = br*(1 - g); w['Avambraccio.'+lato] = br*g*(1 - h); resto = br*h
        w['Pollice.'+lato] = resto*pol; resto = resto*(1 - pol); w['Mano.'+lato] = resto*(1 - i); w['Dita1.'+lato] = resto*i*(1 - l); w['Dita2.'+lato] = resto*i*l
        ga = bassi*segno; w['Coscia.'+lato] = ga*(1 - k); w['Gamba.'+lato] = ga*k*(1 - n); w['Piede.'+lato] = ga*k*n
    return w

def lega(o, scheletro, w=None, rigido=None, **k):
    """Aggancia un oggetto allo scheletro: con i pesi calcolati, con quelli dati o tutto a un osso solo."""
    n = len(o.data.vertices); P = np.empty(n*3, dtype=np.float32); o.data.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
    if rigido: w = {rigido: np.ones(n)}
    elif w is None: w = pesi(P, **k)
    nomi = list(w); M = np.stack([np.broadcast_to(w[q], n) for q in nomi], 1).copy()
    if len(nomi) > 4: M[M < np.sort(M, axis=1)[:, -4][:, None]] = 0
    M[M < .01] = 0; M /= np.maximum(M.sum(1, keepdims=True), 1e-9)
    for j, q in enumerate(nomi):
        idx = np.nonzero(M[:, j] > 0)[0]
        if not len(idx): continue
        g = o.vertex_groups.get(q) or o.vertex_groups.new(name=q)
        for i in idx: g.add([int(i)], float(M[i, j]), 'REPLACE')
    o.parent = scheletro
    if not any(q.type == 'ARMATURE' for q in o.modifiers):
        q = o.modifiers.new('Scheletro', 'ARMATURE'); q.object = scheletro
    return o
