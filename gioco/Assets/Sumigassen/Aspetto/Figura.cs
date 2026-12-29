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

        public Figura(Transform padre, Shader inchiostro, Sottoclasse chi)
        {
            bool lava = chi == Sottoclasse.Lava;
            Material pelle = Nuovo(inchiostro, new Color(0.976f, 0.862f, 0.752f), new Color(0.93f, 0.76f, 0.7f));
            Material abito = Nuovo(inchiostro, lava ? new Color(0.77f, 0.2f, 0.16f) : new Color(0.91f, 0.95f, 0.98f), lava ? new Color(0.55f, 0.35f, 0.42f) : new Color(0.62f, 0.72f, 0.88f));
            Material scuro = Nuovo(inchiostro, new Color(0.19f, 0.2f, 0.25f), new Color(0.6f, 0.58f, 0.7f));
            Material capelli = Nuovo(inchiostro, lava ? new Color(0.49f, 0.12f, 0.12f) : new Color(0.66f, 0.86f, 0.96f), lava ? new Color(0.5f, 0.35f, 0.45f) : new Color(0.55f, 0.68f, 0.88f));
            Material vivo = Nuovo(inchiostro, lava ? Tavolozza.Fuoco : Tavolozza.Acqua, Color.white * 0.8f, luce: 0.7f);
            Material materia = Nuovo(inchiostro, lava ? Tavolozza.Basalto : Tavolozza.Gelo, lava ? new Color(0.55f, 0.45f, 0.55f) : new Color(0.65f, 0.8f, 0.95f), luce: lava ? 0f : 0.35f);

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
            Pezzo(testa, Forme.Uovo, capelli, new Vector3(0, 0.225f, -0.025f), new Vector3(0.172f, 0.165f, 0.175f));
            var ciuffi = new[]
            {
                new Vector4(0, 0.36f, -0.02f, -10), new Vector4(-0.08f, 0.34f, 0, 25), new Vector4(0.09f, 0.34f, -0.01f, -30),
                new Vector4(-0.13f, 0.28f, -0.06f, 60), new Vector4(0.13f, 0.28f, -0.06f, -60), new Vector4(0, 0.3f, -0.14f, 0)
            };
            foreach (Vector4 c in ciuffi) Pezzo(testa, Forme.Punta, capelli, new Vector3(c.x, c.y, c.z), new Vector3(0.11f, 0.17f, 0.11f), new Vector3(c.z < -0.1f ? -70 : -14, 0, c.w));
            for (int i = -2; i <= 2; i++) Pezzo(testa, Forme.Punta, capelli, new Vector3(0.055f * i, 0.29f, 0.12f), new Vector3(0.075f, 0.13f + 0.02f * (i & 1), 0.05f), new Vector3(168, 0, 9 * i));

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

            if (lava) GuantiDiRoccia(materia, vivo); else Lancia(materia, vivo);
        }

        void GuantiDiRoccia(Material roccia, Material lava)
        {
            foreach (Transform mano in new[] { manoS, manoD })
            {
                Pezzo(mano, Forme.Roccia, roccia, new Vector3(0, -0.03f, 0), new Vector3(0.115f, 0.13f, 0.115f), new Vector3(0, 20, 0));
                Pezzo(mano, Forme.Roccia, roccia, new Vector3(0, 0.11f, 0), new Vector3(0.088f, 0.09f, 0.088f), new Vector3(0, 50, 0));
                Pezzo(mano, Forme.Cristallo, lava, new Vector3(0, -0.04f, 0.09f), new Vector3(0.05f, 0.09f, 0.05f), new Vector3(20, 0, 0));
                Pezzo(mano, Forme.Cristallo, lava, new Vector3(0.06f, 0.03f, 0.06f), new Vector3(0.035f, 0.07f, 0.035f), new Vector3(0, 0, -25));
            }
        }

        void Lancia(Material ghiaccio, Material vivo)
        {
            Arma = Perno(manoD, "Lancia", new Vector3(0, -0.04f, 0.02f));
            Arma.localRotation = Quaternion.Euler(90, 0, 0);
            Pezzo(Arma, Forme.Tornito("asta", 8, new Vector2(0, -0.75f), new Vector2(0.018f, -0.74f), new Vector2(0.022f, 0.7f), new Vector2(0, 0.72f)), vivo);
            Pezzo(Arma, Forme.Cristallo, ghiaccio, new Vector3(0, 0.98f, 0), new Vector3(0.1f, 0.34f, 0.05f));
            Pezzo(Arma, Forme.Cristallo, ghiaccio, new Vector3(0.05f, 0.78f, 0), new Vector3(0.05f, 0.15f, 0.04f), new Vector3(0, 0, -35));
            Pezzo(Arma, Forme.Cristallo, ghiaccio, new Vector3(-0.05f, 0.78f, 0), new Vector3(0.05f, 0.15f, 0.04f), new Vector3(0, 0, 35));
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

        public void Mostra(bool visibile) { foreach (Renderer r in pezzi) r.enabled = visibile; }

        public void Distruggi()
        {
            foreach (Material m in materiali) Object.Destroy(m);
            if (radice != null) Object.Destroy(radice.gameObject);
        }
    }
}
