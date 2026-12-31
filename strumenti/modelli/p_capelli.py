"""Le acconciature. 'cima' segna le ciocche che spariscono sotto un cappello."""
import numpy as np
from sarta import *
from sarta import _norm
from capelli import su_testa, fuori, calotta, K, RA
def lunghi(P): z = np.asarray(P)[:, 2]; t = passa(z, 1.34, 1.52); return {'Testa': t, 'Petto': 1 - t}
def _fuori(p): p = np.asarray(p, float); return fuori(p) if p[2] > 1.60 else _norm(np.array([p[0], p[1] - .0, .0]) + 1e-6)
class Chioma:
    def __init__(s, liscia=1500, gonfia=0.0): s.r = []; s.caso = np.random.default_rng(3); f = calotta(); s.base(gonfio(f, gonfia) if gonfia else f, liscia)
    def base(s, f, n): s.r.append(('capelli', maglia('calotta', f, (0, -.16, 1.54), (.16, .19, 1.86), .0040, n, True), {'w': lunghi}))
    def metti(s, o, m='capelli', cima=False):
        for q in (o if isinstance(o, list) else [o]):
            if cima: q.vertex_groups.new(name='cima').add(list(range(len(q.data.vertices))), 1, 'REPLACE')
            s.r.append((m, q, {'w': lunghi}))
    def c(s, az, g0, g1, larga, coda=(0, 0, 0), spessa=.013, alto=(.004, .010), storto=0, punta=.8, n=9, cima=False):
        Q = [su_testa(az - storto*(1 - t), g0 + (g1 - g0)*t, alto[0] + (alto[1] - alto[0])*t) for t in np.linspace(0, 1, 5)]; k = np.array(coda, float); Q += [Q[-1] + k*.5 + (Q[-1] - Q[-2])*.25, Q[-1] + k]; s.metti(ciocca('ciocca', Q, larga, spessa, fuori, n, punta), cima=cima)
    def giu(s, az, fondo, larga, g0=30, onda=0.0, spessa=.015, stacco=.0, n=14, punta=.9, allarga=1.0, giro=0.0, apre=.0):
        """Una ciocca lunga: dalla sommità scende dietro o di lato fino alla quota 'fondo', senza entrare nella schiena."""
        Q = [su_testa(az, g, .005 + .003*i) for i, g in enumerate((g0, 60, 88))]; a = np.radians(az); d = np.array([np.sin(a), -np.cos(a)]); z = np.linspace(1.62, fondo, 6)
        for i, h in enumerate(z):
            t = (1.62 - h)/max(.02, 1.62 - fondo); ry = .122 + stacco + (.028 if h < 1.47 else .012)*min(1, (1.62 - h)/.12)*(d[1] > .2); rx = (.104 + stacco)*allarga + apre*t; o_ = onda*np.sin(t*7 + az*.05 + giro); Q.append(np.array([d[0]*rx + o_*np.cos(a), (.016 + d[1]*ry) + o_*np.sin(a), h]))
        s.metti(ciocca('lunga', Q, larga, spessa, _fuori, n, punta))
    def frangia(s, tipo='punte'):
        if tipo == 'punte':
            for az, g1, l, k, st in ((2, 76, .048, (.004, -.010, -.050), 26), (-22, 74, .048, (-.010, -.008, -.044), 18), (26, 74, .048, (.014, -.006, -.046), -6), (-46, 78, .046, (-.012, -.010, -.044), 10), (50, 78, .046, (.014, -.010, -.046), -12)): s.c(az, 18, g1, l, k, .012, (.004, .010), st)
        elif tipo == 'dritta':
            f = lambda q, t: su_testa(q*56, 5 + 73*min(1, t*1.5), .007 + .004*t) + np.array([0, -.004*t, -.050*max(0, t - .5)*(1 + .0*q)]); s.metti(stoffa('frangia', [[f(q, t) for q in np.linspace(-1, 1, 17)] for t in np.linspace(0, 1, 8)], .008))
        elif tipo == 'lato':
            for az, st, k, l in ((-38, -62, (-.022, -.012, -.030), .054), (-16, -56, (-.026, -.018, -.034), .056), (8, -44, (-.024, -.020, -.034), .054), (30, -26, (-.004, -.014, -.030), .048), (52, -8, (.012, -.010, -.040), .044)): s.c(az, 12, 72, l, k, .013, (.006, .014), st)
        elif tipo == 'indietro':
            for az in (-48, -24, 0, 24, 48): s.metti(ciocca('dietro', [su_testa(az, 76, .002), su_testa(az*.9, 55, .012), su_testa(az*.8, 28, .016), su_testa(az*.6, 2, .014), su_testa(180 - az*.6, 28, .010), su_testa(180 - az*.7, 52, .010)], .056, .012, fuori, 11, .6, .9))
        elif tipo == 'mezzo':
            for v_ in (1, -1):
                for az, k, l in ((10, (.034, -.010, -.050), .046), (30, (.026, -.010, -.074), .046), (52, (.010, -.010, -.080), .044)): s.c(az*v_, 10, 70, l, (k[0]*v_, k[1], k[2]), .012, (.004, .012), -16*v_)
        elif tipo == 'corta':
            for i, az in enumerate(range(-56, 57, 14)): s.c(az, 24, 62, .032, (.002, -.006, -.014 - .006*(i % 2)), .010, (.003, .008), 8)
    def lati(s, giu=-.070, largo=.042, ):
        for v_ in (1, -1): s.c(72*v_, 22, 88, largo, (.004*v_, -.014, giu), .012, (.004, .008), 8*v_); s.c(88*v_, 24, 92, largo*.95, (.010*v_, -.002, giu*.75), .012, (.004, .010), 6*v_)
    def dietro(s, file=((22, 66, -.036, .034, 6, .066), (52, 104, -.056, .022, 7, .056)), arco=180):
        for g0, g1, giu, ind, quante, larga in file:
            for i in range(quante): az = 180 + (i - (quante - 1)/2)*(arco/quante) + s.caso.uniform(-5, 5); a = np.radians(az); k = s.caso.uniform(.85, 1.2); s.c(az, g0, g1, larga, (np.sin(a)*ind*k, -np.cos(a)*ind*k, giu*k), .014, (.004, .012), s.caso.uniform(-12, 12))
    def liscio(s, quante=9, g1=100):  # copre i lati e la nuca con ciocche aderenti
        for i in range(quante): az = 62 + i*(236/(quante - 1)); s.c(az, 6, g1, .062, (0, 0, -.012), .010, (.003, .006), 0, .3, 8)
    def cima(s, quante=9, alta=.018, coda=.040, g1=56):
        for i in range(quante): az = 40 + i*280/(quante - 1); a = np.radians(az); s.c(az, -18, g1, .064, (np.sin(a)*coda, -np.cos(a)*coda, .000), .018, (.004, alta), 8, cima=True)
    def coda(s, da, Q, grossa=.075, quante=6, laccio='accento', punta=.7):
        da = np.array(da, float); Q = [da] + [np.array(q, float) for q in Q]
        for i in range(quante): a = i*2*np.pi/quante; o = np.array([np.cos(a), np.sin(a)*.6, np.sin(a)*.4]); s.metti(ciocca('coda', [q + o*grossa*.26*(.5 if j == 0 else 1 + .25*j if j < len(Q) - 1 else .5) for j, q in enumerate(Q)], grossa, grossa*.22, lambda p, o=o: _norm(o + 1e-6), 12, punta, .5))
        d = _norm(Q[1] - Q[0]); s.metti(tornito(da - d*.004, da + d*.026, [(0, .010), (0, .024), (.5, .028), (1, .024), (1, .010)], 14), laccio)
    def treccia(s, Q, r=.024, nodi=8, laccio='accento'):
        P = filo(np.array(Q, float), nodi*2 + 1); T = _norm(np.gradient(P, axis=0))
        for i in range(nodi*2):
            t = i/(nodi*2); k = r*(1 - .45*t); l = np.array([1., 0, 0]); l = _norm(l - T[i]*(l @ T[i])); f = np.cross(T[i], l); v_ = 1 if i % 2 else -1; m = (P[i] + P[i + 1])/2; s.metti(sfera(m + l*k*.42*v_, (k*1.0, k*.72, k*1.25), 8, (_norm(l + T[i]*.75*-v_), f, _norm(T[i] + l*.75*v_))))
        s.metti(sfera(P[-1], (.010, .010, .008), 8), laccio); s.metti(ciocca('punta', [P[-1], P[-1] + T[-1]*.025, P[-1] + T[-1]*.055], .026, .010, lambda p: np.array([0, 1., 0]) if P[-1][1] > 0 else np.array([0, -1., 0]), 6))
    def crocchia(s, c, r, laccio='accento'):
        c = np.array(c, float); d = _norm(c - K); s.metti(sfera(c, r, 12)); s.metti(tornito(c - d*r*.95, c - d*r*.55, [(0, r*.4), (0, r*.82), (.5, r*.92), (1, r*.82), (1, r*.4)], 14), laccio)
        for i in range(3): u = _norm(np.cross(d, (0, 0, 1) if abs(d[2]) < .9 else (0, 1, 0))); w = np.cross(d, u); a = i*2.1; e = u*np.cos(a) + w*np.sin(a); s.metti(tubo([c + (e*np.cos(q) + d*np.sin(q))*r*1.02 for q in np.linspace(-.6, 2.2, 7)], lambda t: r*.16*np.sin(t*np.pi)**.5 + .001, 6))
    def fine(s): return s.r

def ribelli(): s = Chioma(); s.frangia(); s.lati(); s.cima(10, .022, .046); s.dietro(((20, 62, -.034, .044, 6, .066), (44, 92, -.052, .036, 7, .058), (66, 112, -.060, .020, 6, .050))); return s.fine()
def corti(): s = Chioma(); s.frangia('corta'); s.liscio(9, 78); s.cima(8, .012, .012, 48); return s.fine()
def rasati(): s = Chioma(1800, -.0040); return s.fine()
def caschetto():
    s = Chioma(); s.frangia('dritta')
    for i in range(12): az = 66 + i*(228/11); s.giu(az, 1.555 + .004*(i % 2), .068, 14, spessa=.014, punta=-.45, n=11)
    return s.fine()
def coda_alta(): s = Chioma(); s.frangia(); s.lati(-.090); s.liscio(8, 86); s.coda((0, .098, 1.800), [(0, .165, 1.83), (.01, .225, 1.74), (.0, .235, 1.58), (-.015, .215, 1.40)], .080); return s.fine()
def coda_bassa(): s = Chioma(); s.frangia('mezzo'); s.liscio(9, 100); s.coda((0, .118, 1.585), [(0, .155, 1.54), (.0, .165, 1.42), (.01, .170, 1.28), (0, .160, 1.14)], .055, 5); return s.fine()
def chignon(): s = Chioma(); s.frangia('lato'); s.lati(-.085, .030); s.liscio(9, 92); s.crocchia((0, .150, 1.735), .056); s.metti([tubo([(-.10, .165, 1.79), (.10, .165, 1.70)], .0038, 6), sfera((.105, .165, 1.698), .011, 8)], 'oro'); return s.fine()
def due_code():
    s = Chioma(); s.frangia(); s.lati(-.055, .032); s.liscio(8, 84)
    for v_ in (1, -1): s.coda((.094*v_, .060, 1.765), [(.155*v_, .075, 1.78), (.205*v_, .09, 1.66), (.205*v_, .10, 1.48), (.175*v_, .085, 1.30)], .062, 5)
    return s.fine()
def due_trecce():
    s = Chioma(); s.frangia('mezzo'); s.liscio(8, 96)
    for v_ in (1, -1): s.treccia([(.082*v_, .030, 1.605), (.100*v_, -.010, 1.54), (.098*v_, -.085, 1.45), (.088*v_, -.128, 1.33), (.080*v_, -.130, 1.20)], .023, 9)
    return s.fine()
def treccia_lunga(): s = Chioma(); s.frangia('lato'); s.lati(-.075, .032); s.liscio(9, 100); s.treccia([(0, .125, 1.620), (0, .150, 1.52), (0, .150, 1.36), (0, .145, 1.16), (0, .160, .98)], .034, 12); return s.fine()
def lunghi_lisci():
    s = Chioma(); s.frangia('mezzo')
    for i in range(11): az = 84 + i*19.2; s.giu(az, 1.12 + .03*abs(i - 5)/5, .072, 10, punta=.2, n=14)
    return s.fine()
def lunghi_mossi():
    s = Chioma(); s.frangia('lato')
    for i in range(12): az = 70 + i*20; s.giu(az, 1.20 + .05*(i % 3), .070, 8, onda=.016, spessa=.018, stacco=.006, n=16, giro=i, apre=.03)
    s.cima(7, .020, .01, 60); return s.fine()
def cresta():
    s = Chioma(1700, -.0040)
    for i, g in enumerate(np.linspace(-66, 100, 12)):
        az, q = (0, -g) if g < 0 else (180, g); p = su_testa(az, q, -.004); d = _norm(p - K) ; e = .085 + .030*np.sin((i + 1)/12*np.pi); r = _norm(np.array([0, .55, .35])); s.metti(ciocca('cresta', [p - d*.01, p + d*e*.5, p + d*e*.8 + r*e*.18, p + d*e + r*e*.45], .058, .020, lambda x: np.array([1., 0, 0]), 8, .5, .9), cima=True)
    return s.fine()
def samurai(): s = Chioma(1500); s.frangia('indietro'); s.liscio(8, 92); s.crocchia((0, .085, 1.835), .032); s.coda((0, .095, 1.850), [(0, .115, 1.905), (.0, .165, 1.90), (0, .205, 1.85)], .034, 4); s.lati(-.045, .022); return s.fine()
def ciuffo():
    s = Chioma(1700, -.0035); 
    for az, st, k, l in ((-52, -70, (-.034, -.004, -.044), .058), (-34, -70, (-.036, -.016, -.046), .060), (-14, -64, (-.034, -.024, -.040), .060), (8, -58, (-.030, -.026, -.030), .058), (28, -46, (-.020, -.022, -.016), .054)): s.c(az, 2, 68, l, k, .018, (.012, .026), st, cima=False)
    for az in (120, 150, 180, 210, 240): s.c(az, -14, 44, .060, (0, .010, -.012), .014, (.008, .012), 10, cima=True)
    return s.fine()
def ricci():
    s = Chioma(900, .010); a = np.pi*(3 - 5**.5)
    for i in range(80):
        z = 1 - (i + .5)/80*1.55; r = np.sqrt(max(0, 1 - z*z)); g = i*a; d = np.array([r*np.sin(g), -r*np.cos(g), z]); p = K + d*(RA + .020 + .006*(i % 3))
        if p[1] < -.030 and p[2] < 1.700 or p[2] < 1.585 or abs(p[0]) > .05 and p[1] < .0 and p[2] < 1.66: continue
        s.metti(sfera(p, .030 + .005*(i % 4), 7), cima=p[2] > 1.76)
    return s.fine()
def leone():
    s = Chioma(); s.frangia(); s.cima(11, .026, .062, 60)
    for f, (g1, l, k) in enumerate(((78, .072, .075), (100, .068, .060), (116, .062, .046))):
        for i in range(9): az = 74 + i*26.5 + 9*f; a = np.radians(az); q = s.caso.uniform(.85, 1.2); s.c(az, 26 + 14*f, g1, l, (np.sin(a)*k*q, -np.cos(a)*k*q, -.070 - .055*f*q), .018, (.006, .020), s.caso.uniform(-10, 10), n=9)
    return s.fine()
def principessa():
    s = Chioma(); s.frangia('dritta')
    for v_ in (1, -1): s.giu(66*v_, 1.485, .046, 14, spessa=.012, punta=-.5, n=11, stacco=-.004); s.giu(78*v_, 1.485, .044, 14, spessa=.012, punta=-.5, n=11, stacco=-.004)
    for i in range(10): az = 96 + i*18.6; s.giu(az, .94, .078, 10, punta=-.4, n=16)
    return s.fine()
def corde():
    s = Chioma(1200)
    for i in range(24):
        az = -60 + i*360/24; dav = abs((az + 180) % 360 - 180) < 62; g = np.radians(az); fondo = 1.66 if dav else 1.40 + .05*(i % 3); q = [su_testa(az, 14, .004), su_testa(az, 45, .012), su_testa(az, 78 if not dav else 66, .012)]
        q += [np.array([np.sin(g)*.118, .016 - np.cos(g)*(.150 if np.cos(g) < 0 else .118), h]) for h in ((1.60, (1.60 + fondo)/2, fondo) if not dav else (1.700, 1.675))]; s.metti(tubo(q, lambda t: .0125*(1 + .12*np.sin(t*40)), 6, 16)); 
        if i % 4 == 0 and not dav: s.metti(sfera(np.array(q[-2]), .0165, 8), 'oro')
    return s.fine()
def verso_alto():
    s = Chioma(); 
    for az, g, l in ((0, 40, .15), (-26, 48, .12), (26, 48, .12), (-60, 56, .13), (60, 56, .13), (-95, 58, .13), (95, 58, .13), (-130, 60, .13), (130, 60, .13), (180, 62, .14), (-160, 34, .16), (160, 34, .16), (180, 8, .19), (-70, 24, .17), (70, 24, .17), (20, 14, .18), (-20, 14, .18)):
        p = su_testa(az, g, -.004); d = _norm(p - K); u = _norm(d*.8 + np.array([0, .12, .85])); s.metti(ciocca('punta', [su_testa(az, g + 22, .0), p + d*.012, p + d*.02 + u*l*.55, p + d*.012 + u*l], .076, .026, lambda x, d=d: _norm(d - u*(d @ u) + 1e-6), 9, .5, .8), cima=g < 50)
    s.dietro(((60, 98, -.02, .040, 7, .052),)); s.lati(-.035, .034); return s.fine()
def odango():
    s = Chioma(); s.frangia(); s.lati(-.080, .032); s.liscio(8, 90)
    for v_ in (1, -1): s.crocchia((.082*v_, .035, 1.818), .046); s.metti(ciocca('coda', [(.105*v_, .055, 1.80), (.150*v_, .07, 1.70), (.150*v_, .09, 1.50), (.125*v_, .10, 1.26)], .042, .014, lambda p, v_=v_: np.array([v_, .3, 0.]), 13))
    return s.fine()
def onda(): # davanti lunghi su un occhio
    s = Chioma(); 
    for az, st, k, l in ((-44, -50, (-.010, -.018, -.100), .060), (-22, -46, (-.016, -.022, -.110), .060), (2, -38, (-.012, -.022, -.080), .054), (26, -24, (.004, -.014, -.046), .046), (50, -6, (.014, -.010, -.060), .044)): s.c(az, 10, 74, l, k, .014, (.006, .014), st)
    s.lati(-.085); s.liscio(8, 96); s.dietro(((56, 108, -.075, .012, 7, .056),)); return s.fine()
PEZZI = [(n, f, {}) for n, f in (('Ribelli', ribelli), ('Corti', corti), ('Rasati', rasati), ('Caschetto', caschetto), ('Coda alta', coda_alta), ('Coda bassa', coda_bassa), ('Chignon', chignon), ('Due code', due_code), ('Due trecce', due_trecce), ('Treccia lunga', treccia_lunga), ('Lunghi lisci', lunghi_lisci), ('Lunghi mossi', lunghi_mossi),
  ('Cresta', cresta), ('Samurai', samurai), ('Ciuffo di lato', ciuffo), ('Ricci', ricci), ('Criniera', leone), ('Principessa', principessa), ('Corde', corde), ('Verso l\'alto', verso_alto), ('Due chignon', odango), ('Davanti a un occhio', onda))]
