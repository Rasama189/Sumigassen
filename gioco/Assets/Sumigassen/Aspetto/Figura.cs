using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Il personaggio provvisorio, costruito dal codice: uno scheletro di perni e i pezzi attaccati.
    /// Quando arriveranno i modelli veri basterà sostituire questa classe e <see cref="AnimaFigura"/>.
    /// </summary>
    public sealed class Figura
    {
        public readonly Transform radice, bacino, petto, testa, spallaS, gomitoS, manoS, spallaD, gomitoD, manoD, ancaS, ginocchioS, ancaD, ginocchioD;
        /// <summary>L'arma o l'oggetto in mano, se c'è.</summary>
        public Transform Arma { get; private set; }

        readonly List<Material> materiali = new();
        readonly List<Renderer> pezzi = new();
        static readonly int LampoId = Shader.PropertyToID("_Lampo"), ContornoId = Shader.PropertyToID("_Contorno"), SpessoreId = Shader.PropertyToID("_Spessore"), ColoreId = Shader.PropertyToID("_BaseColor");
        readonly Dictionary<Material, Color> colori = new();

        public Figura(Transform padre, Shader inchiostro, Sottoclasse chi, int aspetto = 0)
        {
            Stile stile = Stili.Di(chi, aspetto);
            inchiostroSuo = inchiostro;
            Material pelle = Nuovo(inchiostro, new Color(0.976f, 0.862f, 0.752f), new Color(0.93f, 0.76f, 0.7f));
            Material abito = Nuovo(inchiostro, stile.abito, stile.abitoOmbra);
            Material scuro = Nuovo(inchiostro, new Color(0.19f, 0.2f, 0.25f), new Color(0.6f, 0.58f, 0.7f));
            Material capelli = Nuovo(inchiostro, stile.capelli, new Color(0.6f, 0.55f, 0.72f));
            Material vivo = Nuovo(inchiostro, stile.vivo, Color.white * 0.8f, luce: 0.7f);
            Material materia = Nuovo(inchiostro, stile.materiale, new Color(0.62f, 0.6f, 0.75f), luce: stile.luce);

            radice = Perno(padre, "Figura", Vector3.zero);
            bacino = Perno(radice, "Bacino", new Vector3(0, 0.92f, 0));
            petto = Perno(bacino, "Petto", new Vector3(0, 0.05f, 0));
            testa = Perno(petto, "Testa", new Vector3(0, 0.55f, 0.01f));
            spallaS = Perno(petto, "Spalla S", new Vector3(-0.22f, 0.45f, 0));
            spallaD = Perno(petto, "Spalla D", new Vector3(0.22f, 0.45f, 0));
            gomitoS = Perno(spallaS, "Gomito S", new Vector3(0, -0.28f, 0));
            gomitoD = Perno(spallaD, "Gomito D", new Vector3(0, -0.28f, 0));
            manoS = Perno(gomitoS, "Mano S", new Vector3(0, -0.27f, 0));
            manoD = Perno(gomitoD, "Mano D", new Vector3(0, -0.27f, 0));
            ancaS = Perno(bacino, "Anca S", new Vector3(-0.1f, -0.02f, 0));
            ancaD = Perno(bacino, "Anca D", new Vector3(0.1f, -0.02f, 0));
            ginocchioS = Perno(ancaS, "Ginocchio S", new Vector3(0, -0.42f, 0));
            ginocchioD = Perno(ancaD, "Ginocchio D", new Vector3(0, -0.42f, 0));

            // Busto e giacca
            Pezzo(petto, Forme.Tornito("busto", 16, new Vector2(0, -0.08f), new Vector2(0.15f, -0.06f), new Vector2(0.145f, 0.06f), new Vector2(0.2f, 0.32f), new Vector2(0.2f, 0.44f), new Vector2(0.09f, 0.52f), new Vector2(0, 0.53f)), abito, default, new Vector3(1.08f, 1, 0.78f));
            Pezzo(bacino, Forme.Tornito("falda", 16, new Vector2(0.3f, -0.42f), new Vector2(0.285f, -0.41f), new Vector2(0.21f, -0.1f), new Vector2(0.155f, 0.08f), new Vector2(0, 0.09f)), abito, default, new Vector3(1, 1, 0.82f));
            Pezzo(bacino, Forme.Tornito("cintura", 16, new Vector2(0.15f, 0), new Vector2(0.175f, 0.01f), new Vector2(0.175f, 0.07f), new Vector2(0.15f, 0.08f)), scuro, new Vector3(0, 0.01f, 0), new Vector3(1.02f, 1, 0.84f));
            Pezzo(petto, Forme.Tornito("sciarpa", 14, new Vector2(0.08f, 0), new Vector2(0.15f, 0.02f), new Vector2(0.155f, 0.08f), new Vector2(0.09f, 0.12f)), vivo, new Vector3(0, 0.45f, 0), default, new Vector3(6, 0, 0));
            Pezzo(petto, Forme.Punta, vivo, new Vector3(0.05f, 0.5f, -0.13f), new Vector3(0.12f, 0.42f, 0.07f), new Vector3(-140, 0, 12));

            // Testa, viso e capelli
            Pezzo(testa, Forme.Arto(0.08f, 0.055f, 0.055f), pelle, new Vector3(0, 0.03f, 0));
            Pezzo(testa, Forme.Uovo, pelle, new Vector3(0, 0.17f, 0.01f), new Vector3(0.15f, 0.18f, 0.16f));
            for (int lato = -1; lato <= 1; lato += 2)
            {
                Pezzo(testa, Forme.Uovo, vivo, new Vector3(0.058f * lato, 0.165f, 0.155f), new Vector3(0.022f, 0.036f, 0.012f));
                Pezzo(testa, Forme.Uovo, scuro, new Vector3(0.058f * lato, 0.213f, 0.157f), new Vector3(0.034f, 0.008f, 0.01f), new Vector3(0, 0, -8 * lato));
            }
            if (stile.cappuccio) Cappuccio(abito); else Capelli(capelli, stile.capigliatura);

            // Braccia e gambe
            foreach (var (spalla, gomito, mano) in new[] { (spallaS, gomitoS, manoS), (spallaD, gomitoD, manoD) })
            {
                Pezzo(spalla, Forme.Arto(0.28f, 0.078f, 0.06f), abito);
                Pezzo(gomito, Forme.Arto(0.24f, 0.066f, 0.058f), abito);
                Pezzo(mano, Forme.Uovo, pelle, new Vector3(0, -0.03f, 0), new Vector3(0.048f, 0.062f, 0.052f));
            }
            foreach (var (anca, ginocchio) in new[] { (ancaS, ginocchioS), (ancaD, ginocchioD) })
            {
                Pezzo(anca, Forme.Arto(0.42f, 0.095f, 0.07f), scuro);
                Pezzo(ginocchio, Forme.Arto(0.38f, 0.072f, 0.056f), scuro);
                Pezzo(ginocchio, Forme.Uovo, scuro, new Vector3(0, -0.43f, 0.045f), new Vector3(0.062f, 0.05f, 0.12f));
            }

            Arma_(stile.arma, materia, vivo, scuro);
        }

        void Capelli(Material m, int come)
        {
            Pezzo(testa, Forme.Uovo, m, new Vector3(0, 0.225f, -0.025f), new Vector3(0.172f, 0.165f, 0.175f));
            for (int i = -2; i <= 2; i++) Pezzo(testa, Forme.Punta, m, new Vector3(0.055f * i, 0.29f, 0.12f), new Vector3(0.075f, 0.13f + 0.02f * (i & 1), 0.05f), new Vector3(168, 0, 9 * i));
            if (come == 0)
            {
                var ciuffi = new[]
                {
                    new Vector4(0, 0.36f, -0.02f, -10), new Vector4(-0.08f, 0.34f, 0, 25), new Vector4(0.09f, 0.34f, -0.01f, -30),
                    new Vector4(-0.13f, 0.28f, -0.06f, 60), new Vector4(0.13f, 0.28f, -0.06f, -60), new Vector4(0, 0.3f, -0.14f, 0)
                };
                foreach (Vector4 c in ciuffi) Pezzo(testa, Forme.Punta, m, new Vector3(c.x, c.y, c.z), new Vector3(0.11f, 0.17f, 0.11f), new Vector3(c.z < -0.1f ? -70 : -14, 0, c.w));
                return;
            }
            if (come == 1)
            {
                Pezzo(testa, Forme.Uovo, m, new Vector3(0, 0.36f, -0.13f), new Vector3(0.07f, 0.07f, 0.07f));
                for (int i = -1; i <= 1; i++) Pezzo(testa, Forme.Punta, m, new Vector3(0.03f * i, 0.36f, -0.16f), new Vector3(0.08f, 0.34f, 0.06f), new Vector3(-125, 14 * i, 0));
                return;
            }
            for (int i = -3; i <= 3; i++) Pezzo(testa, Forme.Punta, m, new Vector3(0.045f * i, 0.24f, -0.1f - 0.03f * (3 - Mathf.Abs(i)) * 0.5f), new Vector3(0.1f, 0.42f + 0.05f * (i & 1), 0.07f), new Vector3(-172, 0, 4 * i));
        }

        void Cappuccio(Material m)
        {
            Pezzo(testa, Forme.Tornito("cappuccio", 14, new Vector2(0.2f, -0.02f), new Vector2(0.21f, 0.1f), new Vector2(0.2f, 0.24f), new Vector2(0.13f, 0.38f), new Vector2(0, 0.46f)), m, new Vector3(0, 0, -0.045f), new Vector3(1, 1, 0.95f), new Vector3(-7, 0, 0));
            Pezzo(testa, Forme.Punta, m, new Vector3(0, 0.36f, -0.12f), new Vector3(0.16f, 0.24f, 0.16f), new Vector3(-75, 0, 0));
        }

        // ---------- armi ----------

        void Arma_(Arma quale, Material m, Material vivo, Material scuro)
        {
            Transform[] mani = { manoS, manoD };
            switch (quale)
            {
                case Aspetto.Arma.Guanti:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Roccia, m, new Vector3(0, -0.03f, 0), new Vector3(0.115f, 0.13f, 0.115f), new Vector3(0, 20, 0));
                        Pezzo(mano, Forme.Roccia, m, new Vector3(0, 0.11f, 0), new Vector3(0.088f, 0.09f, 0.088f), new Vector3(0, 50, 0));
                        Pezzo(mano, Forme.Cristallo, vivo, new Vector3(0, -0.04f, 0.09f), new Vector3(0.05f, 0.09f, 0.05f), new Vector3(20, 0, 0));
                        Pezzo(mano, Forme.Cristallo, vivo, new Vector3(0.06f, 0.03f, 0.06f), new Vector3(0.035f, 0.07f, 0.035f), new Vector3(0, 0, -25));
                    }
                    break;
                case Aspetto.Arma.PugniGrandi:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Uovo, m, new Vector3(0, -0.05f, 0), new Vector3(0.17f, 0.19f, 0.17f));
                        Pezzo(mano, Forme.Uovo, m, new Vector3(0.05f, 0.1f, 0.03f), new Vector3(0.12f, 0.13f, 0.12f));
                        Pezzo(mano, Forme.Punta, m, new Vector3(-0.08f, -0.14f, 0.02f), new Vector3(0.07f, 0.14f, 0.07f), new Vector3(180, 0, 0));
                        Pezzo(mano, Forme.Uovo, vivo, new Vector3(0.1f, 0.12f, 0.08f), new Vector3(0.03f, 0.03f, 0.03f));
                    }
                    break;
                case Aspetto.Arma.Pietre:
                    foreach (Transform mano in mani) Pezzo(mano, Forme.Roccia, m, new Vector3(0, 0.1f, 0), new Vector3(0.085f, 0.09f, 0.085f));
                    foreach (Transform piede in new[] { ginocchioS, ginocchioD })
                    {
                        Pezzo(piede, Forme.Roccia, m, new Vector3(0, -0.4f, 0.03f), new Vector3(0.12f, 0.1f, 0.16f));
                        Pezzo(piede, Forme.Roccia, m, new Vector3(0, -0.2f, 0.05f), new Vector3(0.09f, 0.12f, 0.07f), new Vector3(0, 40, 0));
                    }
                    Pezzo(petto, Forme.Roccia, m, new Vector3(-0.26f, 0.5f, 0), new Vector3(0.13f, 0.09f, 0.13f));
                    Pezzo(petto, Forme.Roccia, m, new Vector3(0.26f, 0.5f, 0), new Vector3(0.13f, 0.09f, 0.13f), new Vector3(0, 40, 0));
                    Pezzo(petto, Forme.Cristallo, vivo, new Vector3(0, 0.3f, 0.16f), new Vector3(0.05f, 0.08f, 0.03f));
                    break;
                case Aspetto.Arma.Palmi:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Tornito("anello del polso", 16, new Vector2(0.075f, -0.015f), new Vector2(0.095f, 0), new Vector2(0.075f, 0.015f)), vivo, new Vector3(0, 0.04f, 0));
                        Pezzo(mano, Forme.Uovo, vivo, new Vector3(0, -0.05f, 0.05f), new Vector3(0.03f, 0.03f, 0.03f));
                    }
                    break;
                case Aspetto.Arma.Sfere:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Uovo, m, new Vector3(0, -0.13f, 0.05f), new Vector3(0.1f, 0.1f, 0.1f));
                        Pezzo(mano, Forme.Tornito("bracciale d'acqua", 16, new Vector2(0.07f, -0.05f), new Vector2(0.1f, 0), new Vector2(0.07f, 0.05f)), vivo, new Vector3(0, 0.08f, 0));
                    }
                    break;
                case Aspetto.Arma.Artigli:
                case Aspetto.Arma.ArtigliDOsso:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Roccia, m, new Vector3(0, 0.02f, 0), new Vector3(0.075f, 0.1f, 0.075f));
                        for (int i = -1; i <= 1; i++) Pezzo(mano, Forme.Punta, m, new Vector3(0.035f * i, -0.06f, 0.03f), new Vector3(0.045f, 0.24f, 0.045f), new Vector3(165, 0, 9 * i));
                    }
                    if (quale == Aspetto.Arma.Artigli)
                        for (int i = 0; i < 3; i++) Pezzo(petto, Forme.Punta, vivo, new Vector3(0, 0.42f - 0.15f * i, -0.13f), new Vector3(0.05f, 0.24f - 0.04f * i, 0.13f), new Vector3(-60, 0, 0));
                    else
                        foreach (int v in new[] { -1, 1 }) Pezzo(testa, Forme.Punta, m, new Vector3(0.13f * v, 0.34f, -0.02f), new Vector3(0.07f, 0.3f, 0.07f), new Vector3(-20, 0, -38 * v));
                    break;
                case Aspetto.Arma.Bracciali:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Tornito("bracciale", 12, new Vector2(0.07f, -0.06f), new Vector2(0.088f, -0.05f), new Vector2(0.088f, 0.05f), new Vector2(0.07f, 0.06f)), scuro, new Vector3(0, 0.11f, 0));
                        for (int i = 0; i < 3; i++) Pezzo(mano, Forme.Cristallo, m, Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 0.1f + Vector3.up * 0.08f, new Vector3(0.025f, 0.12f, 0.025f), new Vector3(24, i * 120, 12));
                    }
                    break;
                case Aspetto.Arma.Nastri:
                    foreach (Transform mano in mani)
                        for (int i = 0; i < 4; i++) Pezzo(mano, Forme.Cristallo, m, new Vector3(0.05f * (i % 2 == 0 ? 1 : -1), -0.06f - 0.1f * i, 0.02f * i), new Vector3(0.05f, 0.12f, 0.008f), new Vector3(10 * i, 25 * i, i % 2 == 0 ? 20 : -20));
                    Pezzo(testa, Forme.Cristallo, m, new Vector3(0, 0.27f, 0.17f), new Vector3(0.05f, 0.11f, 0.006f));
                    break;
                case Aspetto.Arma.Lancia:
                    Impugna("Lancia");
                    Pezzo(Arma, Forme.Tornito("asta", 8, new Vector2(0, -0.75f), new Vector2(0.018f, -0.74f), new Vector2(0.022f, 0.7f), new Vector2(0, 0.72f)), vivo);
                    Pezzo(Arma, Forme.Cristallo, m, new Vector3(0, 0.98f, 0), new Vector3(0.1f, 0.34f, 0.05f));
                    Pezzo(Arma, Forme.Cristallo, m, new Vector3(0.05f, 0.78f, 0), new Vector3(0.05f, 0.15f, 0.04f), new Vector3(0, 0, -35));
                    Pezzo(Arma, Forme.Cristallo, m, new Vector3(-0.05f, 0.78f, 0), new Vector3(0.05f, 0.15f, 0.04f), new Vector3(0, 0, 35));
                    break;
                case Aspetto.Arma.Bastone:
                    Impugna("Bastone");
                    Pezzo(Arma, Forme.Tornito("asta", 8, new Vector2(0, -0.75f), new Vector2(0.018f, -0.74f), new Vector2(0.022f, 0.7f), new Vector2(0, 0.72f)), scuro);
                    Pezzo(Arma, Forme.Tornito("corona", 20, new Vector2(0.15f, -0.02f), new Vector2(0.19f, 0), new Vector2(0.15f, 0.02f)), m, new Vector3(0, 0.92f, 0), default, new Vector3(90, 0, 0));
                    Pezzo(Arma, Forme.Uovo, vivo, new Vector3(0, 0.92f, 0), new Vector3(0.07f, 0.07f, 0.07f));
                    foreach (int v in new[] { -1, 1 }) Pezzo(Arma, Forme.Punta, m, new Vector3(0.14f * v, 0.82f, 0), new Vector3(0.05f, 0.14f, 0.05f), new Vector3(0, 0, 150 * v));
                    break;
                case Aspetto.Arma.Spada:
                    Impugna("Spada");
                    Lama(Arma, m, scuro, 1.05f, 0.05f);
                    Pezzo(Arma, Forme.Cristallo, vivo, new Vector3(0, 0.06f, 0), new Vector3(0.09f, 0.025f, 0.05f));
                    break;
                case Aspetto.Arma.LameFluide:
                    Impugna("Lama");
                    for (int i = 0; i < 6; i++) Pezzo(Arma, Forme.Cristallo, i % 2 == 0 ? m : vivo, new Vector3(0.05f * Mathf.Sin(i * 0.9f) * i * 0.6f, 0.12f + 0.15f * i, 0), new Vector3(0.09f - 0.01f * i, 0.13f, 0.045f), new Vector3(0, 0, -9 * i));
                    Pezzo(manoS, Forme.Uovo, vivo, new Vector3(0, -0.08f, 0.03f), new Vector3(0.07f, 0.07f, 0.07f));
                    break;
                case Aspetto.Arma.DueSpade:
                    Impugna("Spada");
                    Lama(Arma, m, vivo, 0.95f, 0.075f);
                    Lama(Seconda(), m, vivo, 0.95f, 0.075f);
                    break;
                case Aspetto.Arma.Pugnali:
                    Impugna("Pugnale");
                    Lama(Arma, m, vivo, 0.42f, 0.05f);
                    Lama(Seconda(), m, vivo, 0.42f, 0.05f);
                    break;
                case Aspetto.Arma.LameDiLuce:
                    Impugna("Lama di luce");
                    foreach (Transform t in new[] { Arma, Seconda() })
                    {
                        Pezzo(t, Forme.Cristallo, m, new Vector3(0, 0.38f, 0), new Vector3(0.07f, 0.4f, 0.035f));
                        Pezzo(t, Forme.Cristallo, vivo, new Vector3(0, 0.02f, 0), new Vector3(0.09f, 0.09f, 0.05f));
                    }
                    for (int i = 0; i < 3; i++) Pezzo(petto, Forme.Cristallo, m, new Vector3(0.24f * (i - 1), 0.55f + (i == 1 ? 0.18f : 0), -0.26f), new Vector3(0.06f, 0.16f, 0.03f), new Vector3(-12, 0, -18 * (i - 1)));
                    break;
                case Aspetto.Arma.MartelloEScudo:
                    Impugna("Martello");
                    Pezzo(Arma, Forme.Tornito("manico", 8, new Vector2(0, -0.35f), new Vector2(0.022f, -0.34f), new Vector2(0.025f, 0.6f), new Vector2(0, 0.62f)), scuro);
                    Pezzo(Arma, Forme.Roccia, m, new Vector3(0, 0.66f, 0), new Vector3(0.13f, 0.12f, 0.24f));
                    Pezzo(Arma, Forme.Cristallo, vivo, new Vector3(0, 0.66f, 0), new Vector3(0.15f, 0.07f, 0.1f));
                    Pezzo(gomitoS, Forme.Tornito("scudo", 24, new Vector2(0, -0.05f), new Vector2(0.27f, -0.02f), new Vector2(0.3f, 0.02f), new Vector2(0.12f, 0.06f), new Vector2(0, 0.08f)), m, new Vector3(-0.09f, -0.18f, 0.04f), default, new Vector3(0, 0, 90));
                    Pezzo(gomitoS, Forme.Cristallo, vivo, new Vector3(-0.16f, -0.18f, 0.04f), new Vector3(0.05f, 0.16f, 0.16f));
                    break;
            }
        }

        void Impugna(string nome)
        {
            Arma = Perno(manoD, nome, new Vector3(0, -0.04f, 0.02f));
            Arma.localRotation = Quaternion.Euler(90, 0, 0);
        }

        // L'arma della mano sinistra: resta puntata in avanti rispetto alla mano.
        Transform Seconda()
        {
            Transform t = Perno(manoS, "Seconda", new Vector3(0, -0.04f, 0.02f));
            t.localRotation = Quaternion.Euler(75, 0, 0);
            return t;
        }

        void Lama(Transform t, Material lama, Material elsa, float lunga, float larga)
        {
            Pezzo(t, Forme.Cristallo, lama, new Vector3(0, 0.08f + lunga / 2f, 0), new Vector3(larga, lunga / 2f, larga * 0.35f));
            Pezzo(t, Forme.Uovo, elsa, new Vector3(0, 0.07f, 0), new Vector3(larga * 1.6f, 0.018f, 0.04f));
            Pezzo(t, Forme.Uovo, elsa, new Vector3(0, -0.05f, 0), new Vector3(0.022f, 0.1f, 0.022f));
        }

        Transform Perno(Transform padre, string nome, Vector3 posizione)
        {
            var t = new GameObject(nome).transform;
            t.SetParent(padre, false);
            t.localPosition = posizione;
            return t;
        }

        void Pezzo(Transform padre, Mesh forma, Material m, Vector3 posizione = default, Vector3 scala = default, Vector3 rotazione = default) =>
            pezzi.Add(Forme.Pezzo(padre, forma.name, forma, m, posizione, scala, rotazione).GetComponent<Renderer>());

        Material Nuovo(Shader shader, Color colore, Color ombra, float luce = 0f)
        {
            var m = new Material(shader) { hideFlags = HideFlags.DontSave };
            m.SetColor(ColoreId, colore);
            m.SetColor("_Ombra", ombra);
            m.SetFloat("_Luce", luce);
            materiali.Add(m);
            colori[m] = colore;
            return m;
        }

        /// <summary>Lampo bianco di quando si viene colpiti, da 0 a 1.</summary>
        public void Lampeggia(float quanto) { foreach (Material m in materiali) m.SetFloat(LampoId, quanto); }

        public void Contorna(Color colore, float spessore) { foreach (Material m in materiali) { m.SetColor(ContornoId, colore); m.SetFloat(SpessoreId, spessore); } }

        /// <summary>Vela tutti i colori verso uno: il gelo, il basalto, il bozzolo.</summary>
        public void Tingi(Color verso, float quanto) { foreach (Material m in materiali) m.SetColor(ColoreId, Color.Lerp(colori[m], verso, quanto)); }

        /// <summary>Alza la figura da terra e la ingrandisce, solo per l'occhio: gli urti restano dove sono.</summary>
        public void Solleva(float metri, float scala)
        {
            radice.localPosition = Vector3.up * metri;
            radice.localScale = Vector3.one * scala;
        }

        Scheletro scheletro;
        Shader inchiostroSuo;

        /// <summary>Per un attimo il corpo diventa una sagoma e si vedono le ossa.</summary>
        public void Radiografa(bool si, bool rovescio)
        {
            if (!si && scheletro == null) return;
            scheletro ??= new Scheletro(this, inchiostroSuo, pezzi);
            scheletro.Mostra(si, rovescio);
        }

        bool mostrata = true;
        public void Mostra(bool visibile) 
        {
            if (visibile == mostrata) return;
            mostrata = visibile;
            foreach (Renderer r in pezzi) r.enabled = visibile;
        }

        /// <summary>
        /// Trasforma la figura, nella posa in cui è, in una statuina ferma: un pezzo solo per ogni materiale.
        /// Forme e materiali vanno distrutti da chi la riceve.
        /// </summary>
        public Transform Fondi(Transform padre, List<Object> daButtare)
        {
            var statuina = new GameObject("Miniatura").transform;
            statuina.SetParent(padre, false);
            var perMateriale = new Dictionary<Material, List<CombineInstance>>();
            foreach (Renderer r in pezzi)
            {
                Material m = r.sharedMaterial;
                if (!perMateriale.TryGetValue(m, out List<CombineInstance> suoi)) perMateriale[m] = suoi = new List<CombineInstance>();
                suoi.Add(new CombineInstance { mesh = r.GetComponent<MeshFilter>().sharedMesh, transform = radice.worldToLocalMatrix * r.transform.localToWorldMatrix });
            }
            foreach (var (m, suoi) in perMateriale)
            {
                var forma = new Mesh { name = "Miniatura", hideFlags = HideFlags.DontSave };
                forma.CombineMeshes(suoi.ToArray(), true, true);
                Forme.Pezzo(statuina, "Parte", forma, m);
                daButtare.Add(forma);
            }
            daButtare.AddRange(materiali);
            Object.Destroy(radice.gameObject);
            return statuina;
        }

        public void Distruggi()
        {
            scheletro?.Distruggi();
            foreach (Material m in materiali) Object.Destroy(m);
            if (radice != null) Object.Destroy(radice.gameObject);
        }
    }
}
