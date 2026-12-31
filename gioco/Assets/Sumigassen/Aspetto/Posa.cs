using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Una posizione del corpo: quanto è ruotato ogni perno, in gradi. X negativa porta un arto in avanti,
    /// X positiva piega il busto in avanti o il ginocchio all'indietro.
    /// </summary>
    public struct Posa
    {
        public Vector3 bacino, petto, testa, spallaS, gomitoS, spallaD, gomitoD, ancaS, ginocchioS, ancaD, ginocchioD;
        /// <summary>Quanto il bacino si alza o si abbassa, in metri.</summary>
        public float quota;
        /// <summary>Quanto il corpo si sposta in avanti, in metri.</summary>
        public float avanti;
        /// <summary>Dove punta l'arma rispetto al corpo: x in basso, y a destra. Zero è dritta in avanti.</summary>
        public Vector2 punta;

        public static Posa Tra(in Posa a, in Posa b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Posa
            {
                bacino = Vector3.LerpUnclamped(a.bacino, b.bacino, t), petto = Vector3.LerpUnclamped(a.petto, b.petto, t), testa = Vector3.LerpUnclamped(a.testa, b.testa, t),
                spallaS = Vector3.LerpUnclamped(a.spallaS, b.spallaS, t), gomitoS = Vector3.LerpUnclamped(a.gomitoS, b.gomitoS, t),
                spallaD = Vector3.LerpUnclamped(a.spallaD, b.spallaD, t), gomitoD = Vector3.LerpUnclamped(a.gomitoD, b.gomitoD, t),
                ancaS = Vector3.LerpUnclamped(a.ancaS, b.ancaS, t), ginocchioS = Vector3.LerpUnclamped(a.ginocchioS, b.ginocchioS, t),
                ancaD = Vector3.LerpUnclamped(a.ancaD, b.ancaD, t), ginocchioD = Vector3.LerpUnclamped(a.ginocchioD, b.ginocchioD, t),
                quota = Mathf.LerpUnclamped(a.quota, b.quota, t), avanti = Mathf.LerpUnclamped(a.avanti, b.avanti, t),
                punta = Vector2.LerpUnclamped(a.punta, b.punta, t)
            };
        }

        public void Applica(Figura f)
        {
            f.bacino.localPosition = new Vector3(0, 0.92f + quota, avanti);
            f.bacino.localRotation = Quaternion.Euler(bacino);
            f.petto.localRotation = Quaternion.Euler(petto);
            f.testa.localRotation = Quaternion.Euler(testa);
            f.spallaS.localRotation = Quaternion.Euler(spallaS);
            f.gomitoS.localRotation = Quaternion.Euler(gomitoS);
            f.spallaD.localRotation = Quaternion.Euler(spallaD);
            f.gomitoD.localRotation = Quaternion.Euler(gomitoD);
            f.ancaS.localRotation = Quaternion.Euler(ancaS);
            f.ginocchioS.localRotation = Quaternion.Euler(ginocchioS);
            f.ancaD.localRotation = Quaternion.Euler(ancaD);
            f.ginocchioD.localRotation = Quaternion.Euler(ginocchioD);
            if (f.Arma != null) f.Arma.rotation = f.radice.rotation * Quaternion.Euler(90f + punta.x, punta.y, 0f);
            f.Segui();
        }

        static Vector3 V(float x, float y = 0, float z = 0) => new Vector3(x, y, z);

        /// <summary>Il saluto prima e dopo un duello: piedi uniti, mani sui fianchi, busto in avanti.</summary>
        public static Posa Inchino => new()
        {
            punta = new Vector2(62, 0), bacino = V(14), petto = V(38), testa = V(12), avanti = -0.12f,
            spallaS = V(-30, 0, -8), gomitoS = V(-14), spallaD = V(-30, 0, 8), gomitoD = V(-14), ancaS = V(-14), ancaD = V(-14)
        };

        // ---------- pose di base ----------

        public static Posa Guardia(float t, bool lancia)
        {
            float respiro = Mathf.Sin(t * 2.2f);
            return new Posa
            {
                punta = new Vector2(-18, -8), quota = -0.05f + respiro * 0.008f, bacino = V(0, 18), petto = V(6 + respiro * 1.5f, -6), testa = V(-4, -12),
                spallaS = lancia ? V(-42, 25, 0) : V(-38, 0, -14), gomitoS = lancia ? V(-62) : V(-82),
                spallaD = lancia ? V(8, 0, 14) : V(-26, 0, 14), gomitoD = lancia ? V(-32) : V(-88),
                ancaS = V(-24, 0, -4), ginocchioS = V(26), ancaD = V(12, 0, 6), ginocchioD = V(22)
            };
        }

        public static Posa Corsa(float passo, float forza, bool lancia)
        {
            float s = Mathf.Sin(passo), c = Mathf.Cos(passo);
            return new Posa
            {
                punta = new Vector2(-28, 14), quota = -0.05f + Mathf.Abs(c) * 0.05f * forza, bacino = V(0, s * 7), petto = V(16 * forza, -s * 12), testa = V(-10 * forza, s * 5),
                spallaS = V(s * 48 * forza, 0, -9), gomitoS = V(-62), spallaD = lancia ? V(14, 0, 12) : V(-s * 48 * forza, 0, 9), gomitoD = lancia ? V(-24) : V(-62),
                ancaS = V(-s * 50 * forza - 6), ginocchioS = V(24 + Mathf.Max(0, -c) * 62 * forza), ancaD = V(s * 50 * forza - 6), ginocchioD = V(24 + Mathf.Max(0, c) * 62 * forza)
            };
        }

        public static Posa InAria(float salita) => new Posa
        {
            petto = V(salita > 0 ? -4 : 14), testa = V(salita > 0 ? -10 : 12), spallaS = V(salita > 0 ? 28 : -40, 0, -48), gomitoS = V(-38), spallaD = V(salita > 0 ? 28 : -40, 0, 48), gomitoD = V(-38),
            ancaS = V(-46), ginocchioS = V(72), ancaD = V(8), ginocchioD = V(38), punta = new Vector2(-40, 20)
        };

        public static Posa Parete(float t)
        {
            float s = Mathf.Sin(t * 13f);
            return new Posa
            {
                petto = V(-6), testa = V(-24), spallaS = V(-150 + s * 26, 0, -10), gomitoS = V(-34 + s * 22), spallaD = V(-150 - s * 26, 0, 10), gomitoD = V(-34 - s * 22),
                ancaS = V(-52 - s * 30), ginocchioS = V(78 + s * 18), ancaD = V(-52 + s * 30), ginocchioD = V(78 - s * 18), avanti = 0.1f
            };
        }

        public static Posa Scivolata(float lato) => new Posa
        {
            quota = -0.26f, bacino = V(0, 0, -16 * lato), petto = V(20, 0, -20 * lato), testa = V(-10, 0, 14 * lato), spallaS = V(-30, 0, -50), gomitoS = V(-70), spallaD = V(-30, 0, 50), gomitoD = V(-70),
            ancaS = V(-58, 0, -12), ginocchioS = V(84), ancaD = V(-20, 0, 26), ginocchioD = V(58)
        };

        public static Posa Parata => new Posa
        {
            punta = new Vector2(-75, -50), quota = -0.12f, bacino = V(0, 24), petto = V(12, -12), testa = V(10), spallaS = V(-96, 34, 0), gomitoS = V(-104), spallaD = V(-90, -34, 0), gomitoD = V(-112),
            ancaS = V(-34), ginocchioS = V(42), ancaD = V(20), ginocchioD = V(34)
        };

        // ---------- reazioni ----------

        public static Posa ColpitoTesta => new Posa
        {
            avanti = -0.1f, quota = -0.04f, bacino = V(-6), petto = V(-20, 10), testa = V(-42, 18), spallaS = V(18, 0, -34), gomitoS = V(-28), spallaD = V(22, 0, 34), gomitoD = V(-28),
            ancaS = V(-30), ginocchioS = V(20), ancaD = V(22), ginocchioD = V(16)
        };

        public static Posa ColpitoPancia => new Posa
        {
            avanti = -0.14f, quota = -0.13f, bacino = V(14), petto = V(46), testa = V(26), spallaS = V(-46, 24, 0), gomitoS = V(-86), spallaD = V(-46, -24, 0), gomitoD = V(-86),
            ancaS = V(-46), ginocchioS = V(58), ancaD = V(-14), ginocchioD = V(48)
        };

        public static Posa ColpitoForte => new Posa
        {
            avanti = -0.28f, quota = -0.1f, bacino = V(-18), petto = V(-34, 14), testa = V(-34), spallaS = V(-58, 0, -62), gomitoS = V(-14), spallaD = V(-58, 0, 62), gomitoD = V(-14),
            ancaS = V(-56), ginocchioS = V(32), ancaD = V(6), ginocchioD = V(44)
        };

        public static Posa Stordito(float t) => new Posa
        {
            quota = -0.12f, bacino = V(0, 0, Mathf.Sin(t * 5) * 5), petto = V(24, 0, Mathf.Sin(t * 5) * 9), testa = V(24, 0, Mathf.Sin(t * 5 + 0.7f) * 20), spallaS = V(-6, 0, -8), gomitoS = V(-10), spallaD = V(-6, 0, 8), gomitoD = V(-10),
            ancaS = V(-24), ginocchioS = V(40), ancaD = V(-6), ginocchioD = V(36)
        };

        public static Posa ATerra => new Posa
        {
            punta = new Vector2(0, 60), quota = -0.78f, bacino = V(-86), petto = V(-4), testa = V(-6, 28), spallaS = V(-14, 0, -70), gomitoS = V(-12), spallaD = V(-10, 0, 64), gomitoD = V(-20),
            ancaS = V(-8, 0, -12), ginocchioS = V(18), ancaD = V(-4, 0, 14), ginocchioD = V(6)
        };

        // ---------- attacchi: prima il caricamento, poi il colpo ----------

        public static (Posa carica, Posa colpo) AttaccoBase(int passo, Mosse mosse)
        {
            if (mosse == Mosse.Lama)
            {
                // Tagli che si alternano da destra a sinistra; il terzo dall'alto, l'ultimo il più ampio.
                (Posa destra, Posa sinistra) = AttaccoBase(2, Mosse.Asta);
                (Posa su, Posa giu) = AttaccoBase(4, Mosse.Asta);
                return passo switch { 1 => (sinistra, destra), 2 => (su, giu), 3 => AttaccoBase(0, Mosse.Asta), 4 => (su, giu), _ => (destra, sinistra) };
            }
            if (mosse == Mosse.Asta)
                return passo switch
                {
                    1 => (Affondo(-34, 40, 0.0f), Affondo(26, -96, 0.22f, alto: -14)),
                    2 => (new Posa { punta = new Vector2(0, 80), quota = -0.06f, bacino = V(0, 58), petto = V(0, 30), testa = V(0, -60), spallaS = V(-40, 40), gomitoS = V(-60), spallaD = V(-36, 74), gomitoD = V(-30), ancaS = V(-26), ginocchioS = V(26), ancaD = V(16), ginocchioD = V(20) },
                          new Posa { punta = new Vector2(0, -38), quota = -0.12f, avanti = 0.18f, bacino = V(0, -50), petto = V(10, -40), testa = V(0, 60), spallaS = V(-20, 0, -40), gomitoS = V(-30), spallaD = V(-84, -30), gomitoD = V(-8), ancaS = V(-40), ginocchioS = V(42), ancaD = V(24), ginocchioD = V(16) }),
                    3 => (Affondo(-34, 46, 0.0f), Affondo(30, -84, 0.26f, alto: 16)),
                    4 => (new Posa { punta = new Vector2(-120, 0), quota = 0.12f, avanti = 0.05f, petto = V(-24), testa = V(6), spallaS = V(-168, 14), gomitoS = V(-30), spallaD = V(-172, -14), gomitoD = V(-34), ancaS = V(-46), ginocchioS = V(76), ancaD = V(18), ginocchioD = V(50) },
                          new Posa { punta = new Vector2(38, 0), quota = -0.24f, avanti = 0.3f, petto = V(48), testa = V(-26), spallaS = V(-62, 12), gomitoS = V(-14), spallaD = V(-58, -12), gomitoD = V(-10), ancaS = V(-64), ginocchioS = V(74), ancaD = V(26), ginocchioD = V(40) }),
                    _ => (Affondo(-30, 40, 0.0f), Affondo(28, -90, 0.24f))
                };

            bool destro = passo % 2 == 0;
            if (passo == 4)
                return (new Posa { quota = 0.16f, petto = V(-26), testa = V(4), spallaS = V(-172, 16), gomitoS = V(-52), spallaD = V(-172, -16), gomitoD = V(-52), ancaS = V(-50), ginocchioS = V(84), ancaD = V(-20), ginocchioD = V(70) },
                        new Posa { quota = -0.34f, avanti = 0.26f, petto = V(60), testa = V(-34), spallaS = V(-52, 10), gomitoS = V(-6), spallaD = V(-52, -10), gomitoD = V(-6), ancaS = V(-76), ginocchioS = V(98), ancaD = V(-16), ginocchioD = V(92) });
            float alto = passo == 3 ? -34 : passo == 2 ? 18 : 0;
            return (Pugno(destro, false, alto), Pugno(destro, true, alto));
        }

        static Posa Affondo(float torsione, float spalla, float avanti, float alto = 0) => new Posa
        {
            punta = new Vector2(alto * 0.6f, 0),
            quota = avanti > 0 ? -0.14f : -0.07f, avanti = avanti, bacino = V(0, -torsione), petto = V(avanti > 0 ? 14 : 2, -torsione * 0.8f), testa = V(-4, torsione * 1.7f),
            spallaS = avanti > 0 ? V(-58 + alto, 30) : V(-46, 40), gomitoS = V(avanti > 0 ? -24 : -72), spallaD = V(spalla + alto, 0, 6), gomitoD = V(avanti > 0 ? -4 : -78),
            ancaS = V(avanti > 0 ? -50 : -20), ginocchioS = V(avanti > 0 ? 46 : 26), ancaD = V(avanti > 0 ? 32 : 10), ginocchioD = V(avanti > 0 ? 12 : 26)
        };

        static Posa Pugno(bool destro, bool colpo, float alto)
        {
            float v = destro ? 1 : -1;
            Vector3 attivaSpalla = colpo ? V(-88 + alto, -14 * v) : V(38, 0, 18 * v), attivoGomito = V(colpo ? -6 : -112);
            Vector3 altraSpalla = V(-34, 0, -14 * v), altroGomito = V(-96);
            var p = new Posa
            {
                quota = colpo ? -0.1f : -0.07f, avanti = colpo ? 0.2f : -0.04f, bacino = V(0, (colpo ? -34 : 24) * v), petto = V(colpo ? 14 : 0, (colpo ? -34 : 30) * v), testa = V(0, (colpo ? 56 : -44) * v),
                ancaS = V(destro == colpo ? -44 : -12), ginocchioS = V(36), ancaD = V(destro == colpo ? 26 : -20), ginocchioD = V(26)
            };
            if (destro) { p.spallaD = attivaSpalla; p.gomitoD = attivoGomito; p.spallaS = altraSpalla; p.gomitoS = altroGomito; }
            else { p.spallaS = attivaSpalla; p.gomitoS = attivoGomito; p.spallaD = altraSpalla; p.gomitoD = altroGomito; }
            return p;
        }

        /// <summary>Gesti comuni a tutte le spell: lanciare, colpire a terra, raccogliere forza, evocare con le braccia alte.</summary>
        public enum Gesto { Lancia, ATerra, SuDiSe, Evoca, Mischia }

        public static (Posa carica, Posa colpo) DiSpell(Gesto g) => g switch
        {
            Gesto.Lancia => (new Posa { punta = new Vector2(-70, 30), quota = -0.06f, bacino = V(0, 40), petto = V(-8, 24), testa = V(0, -56), spallaS = V(-70, 0, -10), gomitoS = V(-20), spallaD = V(44, 0, 30), gomitoD = V(-96), ancaS = V(-26), ginocchioS = V(26), ancaD = V(20), ginocchioD = V(24) },
                             new Posa { punta = new Vector2(-4, 0), quota = -0.12f, avanti = 0.16f, bacino = V(0, -30), petto = V(16, -26), testa = V(0, 48), spallaS = V(10, 0, -34), gomitoS = V(-50), spallaD = V(-94, -6), gomitoD = V(-4), ancaS = V(-44), ginocchioS = V(42), ancaD = V(26), ginocchioD = V(14) }),
            Gesto.ATerra => (new Posa { punta = new Vector2(80, 0), quota = 0.05f, petto = V(-20), testa = V(-6), spallaS = V(-160, 10), gomitoS = V(-40), spallaD = V(-160, -10), gomitoD = V(-40), ancaS = V(-20), ginocchioS = V(24), ancaD = V(6), ginocchioD = V(18) },
                             new Posa { punta = new Vector2(85, 0), quota = -0.42f, avanti = 0.1f, petto = V(56), testa = V(-30), spallaS = V(-56, 6), gomitoS = V(-4), spallaD = V(-56, -6), gomitoD = V(-4), ancaS = V(-92), ginocchioS = V(112), ancaD = V(-8), ginocchioD = V(104) }),
            Gesto.SuDiSe => (new Posa { quota = -0.16f, petto = V(26), testa = V(18), spallaS = V(-58, 44), gomitoS = V(-112), spallaD = V(-58, -44), gomitoD = V(-112), ancaS = V(-34, 0, -8), ginocchioS = V(50), ancaD = V(-34, 0, 8), ginocchioD = V(50) },
                             new Posa { punta = new Vector2(-85, 0), quota = 0.03f, petto = V(-16), testa = V(-18), spallaS = V(-14, 0, -66), gomitoS = V(-34), spallaD = V(-14, 0, 66), gomitoD = V(-34), ancaS = V(-8, 0, -12), ginocchioS = V(10), ancaD = V(-8, 0, 12), ginocchioD = V(10) }),
            Gesto.Evoca => (new Posa { quota = -0.12f, petto = V(16), testa = V(8), spallaS = V(-20, 0, -30), gomitoS = V(-70), spallaD = V(-20, 0, 30), gomitoD = V(-70), ancaS = V(-30), ginocchioS = V(44), ancaD = V(-10), ginocchioD = V(40) },
                            new Posa { punta = new Vector2(-80, 0), quota = 0.04f, petto = V(-14), testa = V(-14), spallaS = V(-150, 0, -26), gomitoS = V(-16), spallaD = V(-150, 0, 26), gomitoD = V(-16), ancaS = V(-14), ginocchioS = V(14), ancaD = V(4), ginocchioD = V(8) }),
            _ => AttaccoBase(4, Mosse.Pugni)
        };
    }
}
