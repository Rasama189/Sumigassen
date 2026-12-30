using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Ciò che gli stati mettono attorno a un personaggio: la bolla di chi annega, lo specchio, le lame che girano, il campo elettrico,
    /// la roccia sotto chi vola, le schegge conficcate. Ogni pezzo nasce la prima volta che serve.
    /// </summary>
    public sealed class Bolla
    {
        static readonly Color Giallo = new(0.96f, 0.85f, 0.2f), Viola = new(0.6f, 0.25f, 0.85f), Verde = new(0.55f, 0.85f, 0.45f), Spento = new(0.45f, 0.45f, 0.55f);

        readonly Transform padre;
        readonly Shader inchiostro, velo;
        readonly List<Material> materiali = new();
        readonly Dictionary<string, Transform> pezzi = new();
        float prossima;

        public Bolla(Transform padre, Shader inchiostro, Shader velo)
        {
            this.padre = padre;
            this.inchiostro = inchiostro;
            this.velo = velo;
        }

        public void Spegni() { foreach (Transform t in pezzi.Values) if (t.gameObject.activeSelf) t.gameObject.SetActive(false); }

        public void Distruggi() { foreach (Material m in materiali) Object.Destroy(m); }

        Material Velato(Color c, float bordo, float onda = 0f)
        {
            var m = new Material(velo);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Bordo", bordo);
            m.SetFloat("_Onda", onda);
            materiali.Add(m);
            return m;
        }

        Material Pieno(Color c, float luce = 0f)
        {
            var m = new Material(inchiostro);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Luce", luce);
            materiali.Add(m);
            return m;
        }

        // Restituisce il pezzo solo se è acceso.
        Transform Pezzo(string nome, bool acceso, System.Action<Transform> crea)
        {
            if (!pezzi.TryGetValue(nome, out Transform t))
            {
                if (!acceso) return null;
                t = new GameObject(nome).transform;
                t.SetParent(padre, false);
                crea(t);
                pezzi[nome] = t;
            }
            if (t.gameObject.activeSelf != acceso) t.gameObject.SetActive(acceso);
            return acceso ? t : null;
        }

        public void Aggiorna(in StatoCombattente s, uint ora, Stile stile, bool siVede)
        {
            bool vivo = s.vita > 0f && siVede;
            float t = Time.time;

            Pezzo("Annega", vivo && s.Ha(Stato.Sospeso, ora), g => Forme.Pezzo(g, "bolla", Forme.Uovo, Velato(new Color(0.2f, 0.55f, 0.85f, 0.4f), 0.5f, 0.6f), Vector3.up * 1.6f, new Vector3(1.05f, 1.35f, 1.05f)));
            Pezzo("Specchio", vivo && s.Ha(Stato.Specchio, ora), g => Forme.Pezzo(g, "lastra", Forme.Cristallo, Velato(new Color(0.75f, 0.95f, 1f, 0.45f), 0.8f, 0.3f), new Vector3(0, 1.1f, 0.75f), new Vector3(1.3f, 1.2f, 0.12f)));
            Transform vento = Pezzo("Vento", vivo && (s.Ha(Stato.ParataDelVento, ora) || s.Ha(Stato.Deviazione, ora)), g =>
            {
                Material m = Velato(new Color(0.75f, 0.95f, 0.88f, 0.3f), 0.8f);
                for (int i = 0; i < 3; i++) Forme.Pezzo(g, "giro", Forme.Anello, m, Vector3.up * (0.5f + 0.55f * i), Vector3.one * (1.15f - 0.12f * i), new Vector3(14 * (i - 1), 0, 10 * (1 - i)));
            });
            if (vento != null) vento.localRotation = Quaternion.Euler(0, t * 540f, 0);

            Transform lame = Pezzo("Lame", vivo && s.Ha(Stato.TempestaDiSpade, ora), g =>
            {
                Material m = Pieno(new Color(0.86f, 0.95f, 0.92f), 0.5f);
                for (int i = 0; i < 14; i++) Forme.Pezzo(g, "lama", Forme.Cristallo, m, Quaternion.Euler(0, i * 360f / 14f, 0) * Vector3.forward * (2f + 0.45f * (i % 3)) + Vector3.up * (0.5f + 0.4f * (i % 4)), new Vector3(0.09f, 0.55f, 0.04f), new Vector3(90, i * 360f / 14f + 90, 0));
            });
            if (lame != null) lame.localRotation = Quaternion.Euler(0, t * 420f, 0);

            Pezzo("Isola", vivo && s.Ha(Stato.InVolo, ora), g =>
            {
                Forme.Pezzo(g, "zolla", Forme.Roccia, Pieno(new Color(0.63f, 0.55f, 0.45f)), new Vector3(0, 1.45f, 0), new Vector3(1.1f, 0.5f, 1.1f));
                Forme.Pezzo(g, "erba", Forme.Disco, Pieno(new Color(0.56f, 0.66f, 0.29f)), new Vector3(0, 1.9f, 0), new Vector3(0.95f, 1, 0.95f));
            });
            Pezzo("Angelo", vivo && s.Ha(Stato.Angelo, ora), g =>
            {
                Material m = Velato(new Color(1f, 0.93f, 0.65f, 0.35f), 0.8f, 0.3f);
                Forme.Pezzo(g, "aureola", Forme.Anello, m, Vector3.up * 2.25f, Vector3.one * 0.38f);
                foreach (int v in new[] { -1, 1 })
                    for (int i = 0; i < 4; i++) Forme.Pezzo(g, "piuma", Forme.Cristallo, m, new Vector3(0.35f * v + 0.2f * i * v, 1.35f + 0.1f * i, -0.3f), new Vector3(0.12f, 0.6f - 0.08f * i, 0.03f), new Vector3(0, 0, (-35 - 16 * i) * v));
            });

            // Le schegge restano piantate addosso: si contano a occhio prima di farle esplodere.
            for (int i = 0; i < Numeri.ScheggeMassime; i++)
            {
                int quale = i;
                Pezzo("Scheggia " + i, vivo && s.schegge > i, g => Forme.Pezzo(g, "scheggia", Forme.Cristallo, Pieno(new Color(0.14f, 0.11f, 0.17f), 0.05f), Quaternion.Euler(0, quale * 71f, 0) * Vector3.forward * 0.24f + Vector3.up * (0.75f + 0.17f * quale), new Vector3(0.05f, 0.2f, 0.05f), new Vector3(75, quale * 71f, 0)));
            }

            if (!vivo || Time.time < prossima) return;
            prossima = Time.time + 0.05f;
            Vector3 corpo = padre.position + Vector3.up * Random.Range(0.2f, 1.8f) + Random.insideUnitSphere * 0.4f, capo = padre.position + Vector3.up * 1.9f + Random.insideUnitSphere * 0.28f;
            if (s.Ha(Stato.CampoElettrico, ora) || s.Ha(Stato.ScudoVoltaico, ora) || s.Ha(Stato.CorpoDiFulmine, ora) || s.Ha(Stato.CaricaStatica, ora)) Goccia(corpo, Giallo, 0.09f, 0.14f, 6f);
            if (s.Ha(Stato.Sanguina, ora)) Goccia(corpo, Tavolozza.Sigillo, 0.08f, 0.4f, 0.6f);
            if (s.Ha(Stato.Maledetto, ora) || s.Ha(Stato.Condannato, ora) || s.Ha(Stato.Debole, ora)) Goccia(corpo, Viola, 0.11f, 0.5f, 0.8f);
            if (s.Ha(Stato.QuartoStato, ora)) Goccia(corpo, stile.effetto, 0.2f, 0.3f, 2.5f);
            if (s.Ha(Stato.Silenziato, ora) || s.Ha(Stato.Esausto, ora)) Goccia(capo, Spento, 0.12f, 0.4f, 0.3f);
            if (s.Ha(Stato.Accecato, ora)) Goccia(capo, Tavolozza.Oro, 0.13f, 0.3f, 1f);
            if (s.Ha(Stato.Rigenera, ora) || s.Ha(Stato.Respira, ora) || s.Ha(Stato.Angelo, ora)) Scintille.Goccia(padre.position + Random.insideUnitSphere * 0.5f, Vector3.up * 1.6f, Verde, 0.1f, 0.7f);
        }

        static void Goccia(Vector3 dove, Color c, float grande, float durata, float forza) => Scintille.Goccia(dove, Random.insideUnitSphere * forza, c, grande, durata);
    }
}
