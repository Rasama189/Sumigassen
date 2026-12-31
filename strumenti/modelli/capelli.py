"""I capelli: una calotta aderente e tante ciocche a punta che partono dalla sommità."""
import numpy as np
from scolpire import *
import corpo as C

K = np.array([0, .016, 1.694]); RA = np.array([.103, .116, .113])
def su_testa(azimut, giu, alto=0.0):
    """Un punto sulla calotta: azimut 0 è la fronte, 90 la sinistra del personaggio, 180 la nuca; giu 0 è la cima."""
    a, g = np.radians(azimut), np.radians(giu); d = np.array([np.sin(a)*np.sin(g), -np.cos(a)*np.sin(g), np.cos(g)]); return K + d*(RA + alto)
def fuori(p): d = (np.asarray(p) - K)/RA**2; return d/np.linalg.norm(d)

def calotta():
    f = ellisse(K, RA)
    f = insieme(f, piano((0, -.050, 1.665), (0, -.088, -.050)), .006); f = insieme(f, piano((0, .06, 1.585), (0, -.25, -1)), .010)
    return f

def ribelli(seme=4):
    r = np.random.default_rng(seme); o = [maglia('calotta', calotta(), (0, -.14, 1.55), (.13, .16, 1.83), .0036, 1500, True)]
    def c(az, g0, g1, larga, coda=(0, 0, 0), spessa=.013, alto=(.004, .012), storto=0, punta=.8, n=12):
        Q = [su_testa(az - storto*(1 - t), g0 + (g1 - g0)*t, alto[0] + (alto[1] - alto[0])*t) for t in np.linspace(0, 1, 5)]; coda = np.array(coda, float)
        Q += [Q[-1] + coda*.5 + (Q[-1] - Q[-2])*.25, Q[-1] + coda]; o.append(ciocca(f'ciocca {len(o)}', Q, larga, spessa, fuori, n, punta))
    # Frangia: cinque punte sulla fronte, quella in mezzo arriva tra gli occhi.
    for az, g1, l, coda, st in ((2, 76, .048, (.004, -.010, -.052), 26), (-22, 74, .048, (-.010, -.008, -.044), 18), (26, 74, .048, (.014, -.006, -.046), -6), (-46, 78, .046, (-.012, -.010, -.044), 10), (50, 78, .046, (.014, -.010, -.046), -12), (-11, 66, .034, (.004, -.012, -.030), 30), (14, 66, .034, (-.002, -.012, -.026), -4)):
        c(az, 18, g1, l, coda, .012, (.004, .010), st)
    # Ciocche lunghe davanti alle orecchie.
    for s in (1, -1):
        c(72*s, 22, 88, .044, (.004*s, -.016, -.078), .012, (.004, .008), 8*s); c(86*s, 24, 92, .040, (.010*s, -.004, -.052), .012, (.004, .010), 6*s); c(102*s, 26, 98, .046, (.026*s, .010, -.036), .014, (.004, .014), 4*s)
    # Cima: ciocche lunghe che partono dal vortice e coprono i lati; restano fuori quando c'è un cappello.
    base = len(o)
    for az, g0, g1, l, coda, al in ((150, -24, 58, .070, (.020, .046, -.004), .020), (-150, -24, 58, .070, (-.020, .046, -.004), .020), (180, -30, 50, .072, (.004, .056, .010), .024), (112, -20, 60, .066, (.044, .018, -.008), .020), (-112, -20, 60, .066, (-.044, .018, -.008), .020),
                                    (76, -16, 58, .062, (.044, -.008, -.010), .018), (-76, -16, 58, .062, (-.044, -.008, -.010), .018), (44, -18, 52, .058, (.030, -.030, -.010), .016), (-40, -18, 52, .058, (-.026, -.032, -.010), .016), (8, -24, 50, .056, (-.012, -.036, -.008), .016),
                                    (165, -30, 14, .050, (.012, .040, .036), .022), (-140, -26, 16, .046, (-.026, .030, .030), .020), (60, -24, 12, .044, (.024, -.012, .034), .018)):
        c(az, g0, g1, l, coda, .019, (.004, al), 8)
    cima = o[base:]; del o[base:]
    # Dietro: tre file che si sovrappongono e finiscono a punta sul collo.
    for fila, (g0, g1, giu, indietro, quante, larga) in enumerate(((20, 62, -.034, .046, 7, .064), (40, 88, -.052, .040, 8, .058), (62, 112, -.066, .022, 8, .050))):
        for i in range(quante):
            az = 180 + (i - (quante - 1)/2)*(180/quante) + r.uniform(-5, 5); a = np.radians(az); k = r.uniform(.85, 1.2)
            c(az, g0, g1, larga, (np.sin(a)*indietro*k, -np.cos(a)*indietro*k, giu*k), .015, (.004, .014), r.uniform(-12, 12))
    return [unisci('capelli', o), unisci('capelli cima', cima)]
