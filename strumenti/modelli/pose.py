"""Mette lo scheletro nelle pose del gioco (Aspetto/Posa.cs): stessi numeri, stessi perni, stessi assi."""
import numpy as np
from mathutils import Matrix, Vector, Quaternion
from ossa import *

M = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float)   # dagli assi di Unity a quelli di Blender
def eulero(q):
    x, y, z = np.radians(q); cx, sx, cy, sy, cz, sz = np.cos(x), np.sin(x), np.cos(y), np.sin(y), np.cos(z), np.sin(z)
    R = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]) @ np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]); return M @ R @ M.T
def giro(asse, gradi): return np.array(Quaternion(Vector([float(k) for k in asse]), np.radians(gradi)).to_matrix())
def tra(a, b):
    a, b = Vector([float(k) for k in a]).normalized(), Vector([float(k) for k in b]).normalized(); return np.array(a.rotation_difference(b).to_matrix())
def parte(R, k): q = Quaternion().slerp(Matrix(R.tolist()).to_quaternion(), k); return np.array(q.to_matrix())

POSE = {
 'riposo': dict(spallaS=(0, 0, -9), spallaD=(0, 0, 9), gomitoS=(-10, 0, 0), gomitoD=(-10, 0, 0)),
 'guardia': dict(punta=(-18, -8), quota=-.05, bacino=(0, 18, 0), petto=(6, -6, 0), testa=(-4, -12, 0), spallaS=(-38, 0, -14), gomitoS=(-82, 0, 0), spallaD=(-26, 0, 14), gomitoD=(-88, 0, 0), ancaS=(-24, 0, -4), ginocchioS=(26, 0, 0), ancaD=(12, 0, 6), ginocchioD=(22, 0, 0), pugni=1),
 'corsa': dict(punta=(-28, 14), quota=-.03, bacino=(0, 7, 0), petto=(16, -12, 0), testa=(-10, 5, 0), spallaS=(48, 0, -9), gomitoS=(-62, 0, 0), spallaD=(-48, 0, 9), gomitoD=(-62, 0, 0), ancaS=(-56, 0, 0), ginocchioS=(24, 0, 0), ancaD=(44, 0, 0), ginocchioD=(50, 0, 0), pugni=1),
 'fendente alto': dict(punta=(-120, 0), quota=.12, avanti=.05, petto=(-24, 0, 0), testa=(6, 0, 0), spallaS=(-168, 14, 0), gomitoS=(-30, 0, 0), spallaD=(-172, -14, 0), gomitoD=(-34, 0, 0), ancaS=(-46, 0, 0), ginocchioS=(76, 0, 0), ancaD=(18, 0, 0), ginocchioD=(50, 0, 0), pugni=1),
 'affondo': dict(punta=(0, 0), quota=-.14, avanti=.24, bacino=(0, -28, 0), petto=(14, -22.4, 0), testa=(-4, 47.6, 0), spallaS=(-58, 30, 0), gomitoS=(-24, 0, 0), spallaD=(-90, 0, 6), gomitoD=(-4, 0, 0), ancaS=(-50, 0, 0), ginocchioS=(46, 0, 0), ancaD=(32, 0, 0), ginocchioD=(12, 0, 0), pugni=1),
 'evoca': dict(punta=(-80, 0), quota=.04, petto=(-14, 0, 0), testa=(-14, 0, 0), spallaS=(-150, 0, -26), gomitoS=(-16, 0, 0), spallaD=(-150, 0, 26), gomitoD=(-16, 0, 0), ancaS=(-14, 0, 0), ginocchioS=(14, 0, 0), ancaD=(4, 0, 0), ginocchioD=(8, 0, 0)),
 'a terra': dict(quota=-.42, avanti=.1, petto=(56, 0, 0), testa=(-30, 0, 0), spallaS=(-56, 6, 0), gomitoS=(-4, 0, 0), spallaD=(-56, -6, 0), gomitoD=(-4, 0, 0), ancaS=(-92, 0, 0), ginocchioS=(112, 0, 0), ancaD=(-8, 0, 0), ginocchioD=(104, 0, 0)),
 'inchino': dict(punta=(62, 0), bacino=(14, 0, 0), petto=(38, 0, 0), testa=(12, 0, 0), avanti=-.12, spallaS=(-30, 0, -8), gomitoS=(-14, 0, 0), spallaD=(-30, 0, 8), gomitoD=(-14, 0, 0), ancaS=(-14, 0, 0), ancaD=(-14, 0, 0)),
}

def metti(o, p, vento=0.0):
    p = POSE[p] if isinstance(p, str) else p; g = lambda n: eulero(p.get(n, (0, 0, 0))); W = {}; I = np.eye(3)
    W['Bacino'] = g('bacino'); petto = W['Bacino'] @ g('petto'); W['Vita'] = W['Bacino'] @ parte(g('petto'), .5); W['Petto'] = petto; W['Testa'] = petto @ g('testa'); W['Collo'] = petto @ parte(g('testa'), .45)
    for l, s, nome in (('S', 1, 'S'), ('D', -1, 'D')):
        appeso = tra((D*[s, 1, 1]), (0, 0, -1)); sp = petto @ g('spalla' + nome); go = sp @ g('gomito' + nome)
        # La clavicola sale con il braccio quando supera l'orizzontale: la spalla non si strozza.
        su_ = petto.T @ sp @ np.array([0, 0, -1]); alza = np.clip((su_[2] + .15)/1.1, 0, 1); W['Clavicola.' + l] = petto @ giro((0, 1, 0), -30*alza*s)
        W['Braccio.' + l] = sp @ appeso; W['Avambraccio.' + l] = go @ appeso; W['Mano.' + l] = W['Avambraccio.' + l]
        if p.get('pugni') and l == 'D' and 'punta' in p:
            lama = eulero((90 + p['punta'][0], p['punta'][1], 0)) @ M @ np.array([0, 1, 0]); R = tra(W['Mano.D'] @ np.array([0, -1, 0]), lama); q = Matrix(R.tolist()).to_quaternion(); lim = np.radians(75)
            if q.angle > lim: R = parte(R, lim/q.angle)
            W['Mano.D'] = R @ W['Mano.D']
        k = 1.0 if p.get('pugni') else .18; W['Dita1.' + l] = W['Mano.' + l] @ giro((0, 1, 0), 78*k*s); W['Dita2.' + l] = W['Dita1.' + l] @ giro((0, 1, 0), 88*k*s); W['Pollice.' + l] = W['Mano.' + l] @ giro(D*[s, 1, 1], -50*k*s) @ giro((0, 1, 0), 30*k*s); W['Arma.' + l] = W['Mano.' + l]
        W['Coscia.' + l] = W['Bacino'] @ g('anca' + nome); W['Gamba.' + l] = W['Coscia.' + l] @ g('ginocchio' + nome); W['Piede.' + l] = parte(W['Gamba.' + l], .35) if p.get('pugni') else W['Gamba.' + l] @ I
    # Il mantello segue la schiena quando ci si piega e si scosta dalla gamba che va indietro.
    b_, p_ = p.get('bacino', (0, 0, 0)), p.get('petto', (0, 0, 0)); schiena = b_[0] + p_[0]; indietro = 5 + .8*max(0, p.get('ancaS', (0,))[0], p.get('ancaD', (0,))[0])
    for j, (n, k, q) in enumerate((('Mantello1', 1, .5), ('Mantello2', .9, .9), ('Mantello3', .35, 1.1))): W[n] = eulero((max(k*schiena, q*indietro) + vento*(6 + 9*j), b_[1] + p_[1]*(.8 - .3*j), 0))
    mondo = {}
    for b in o.data.bones:   # i padri vengono prima dei figli
        riposo = np.array(b.matrix_local.to_3x3()); voluto = W[b.name] @ riposo
        if b.parent: rp = np.array(b.parent.matrix_local.to_3x3()); base = (rp.T @ riposo).T @ mondo[b.parent.name].T @ voluto
        else: base = riposo.T @ voluto
        mondo[b.name] = voluto; pb = o.pose.bones[b.name]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = Matrix(base.tolist()).to_quaternion(); pb.location = (0, 0, 0)
    r = np.array(o.data.bones['Bacino'].matrix_local.to_3x3()); o.pose.bones['Bacino'].location = Vector((r.T @ np.array([0, -p.get('avanti', 0), p.get('quota', 0)])).tolist())
