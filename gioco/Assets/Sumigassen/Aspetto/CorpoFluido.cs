using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Un proiettile di materia molle: una testa densa e una coda che la insegue lungo la strada già fatta.
    /// La coda è lunga quanto la materia è elastica, e trema quanto è nervosa.
    /// </summary>
    public sealed class CorpoFluido
    {
        readonly Fluido fluido = new();
        readonly List<Goccia> gocce = new(64);
        readonly List<(Vector3 dove, float quando)> strada = new();
        readonly Material pelle;
        readonly Transform corpo;
        readonly Peso peso;
        readonly float raggio, seme;
        readonly bool onda;

        /// <param name="onda">Larga e bassa invece che tonda: le onde e le lame.</param>
        public CorpoFluido(Shader materia, Sottoclasse chi, float raggio, float seme, bool onda)
        {
            this.raggio = raggio;
            this.seme = seme;
            this.onda = onda;
            peso = Peso.Di(chi);
            pelle = Peso.Pelle(materia, chi);
            pelle.SetFloat("_Spessore", 0.013f);
            corpo = Forme.Pezzo(new GameObject("Proiettile fluido").transform, "Massa", fluido.superficie, pelle).parent;
        }

        /// <param name="mano">Se c'è, la materia resta attaccata a chi l'ha lanciata: catene e fruste.</param>
        public void Aggiorna(Vector3 dove, Vector3 verso, float eta, float cresce, Vector3? mano = null)
        {
            strada.Add((dove, Time.time));
            float ricorda = Mathf.Lerp(0.08f, 0.34f, peso.molla);
            while (strada.Count > 2 && Time.time - strada[0].quando > ricorda) strada.RemoveAt(0);

            gocce.Clear();
            Vector3 lato = Vector3.Cross(Vector3.up, verso).normalized;
            float r = raggio * cresce;
            if (mano is { } m) Catena(m, dove, lato, r, eta); else if (onda) Onda(dove, verso, lato, r, eta); else Palla(dove, lato, r, eta);
            fluido.Aggiorna(gocce, Mathf.Clamp(r * 0.17f, 0.045f, 0.16f));
            pelle.SetFloat("_Scorre", eta * 2f + seme * 9f);
            pelle.SetVector("_Centro", new Vector4(dove.x, dove.y, dove.z, 30f));
        }

        void Palla(Vector3 dove, Vector3 lato, float r, float eta)
        {
            float batte = 1f + 0.08f * Mathf.Sin(eta * peso.ritmo + seme * 6f);
            gocce.Add(new Goccia(dove, r * batte));
            // La coda ripassa dove la testa è già stata, sempre più sottile.
            float lunga = 0f;
            for (int i = 1; i < strada.Count; i++) lunga += Vector3.Distance(strada[i].dove, strada[i - 1].dove);
            int quante = Mathf.Clamp(Mathf.CeilToInt(lunga / (r * 0.35f)), 3, 34);
            for (int i = 1; i <= quante; i++)
            {
                float u = i / (float)quante;
                Vector3 p = Indietro(u * lunga) + lato * (Mathf.Sin(u * 8f - eta * peso.ritmo + seme * 5f) * peso.trema * u * r * 1.6f) + Vector3.up * (Mathf.Cos(u * 7f + eta * peso.ritmo) * peso.trema * u * r);
                gocce.Add(new Goccia(p, r * Mathf.Lerp(0.8f, 0.2f, u)));
                for (int f = 0; f < peso.fili; f++)
                {
                    float giro = u * 6f + f * 6.28f / peso.fili + eta * peso.ritmo * 0.4f;
                    gocce.Add(new Goccia(Indietro(u * lunga) + (lato * Mathf.Cos(giro) + Vector3.up * Mathf.Sin(giro)) * (r * 0.95f * Mathf.Sin(u * 2.6f + 0.4f)), r * 0.22f * (1.1f - u)));
                }
            }
            for (int i = 0; i < peso.stille; i++)
            {
                float giu = Mathf.Repeat(eta * 1.7f + i / (float)peso.stille, 1f);
                gocce.Add(new Goccia(Indietro(giu * lunga * 1.1f) + Vector3.down * (r * 0.6f + giu * giu * 0.9f) + lato * (Mathf.Sin(i * 2.4f) * r * 0.5f), r * 0.24f * (1f - giu)));
            }
        }

        // Un cordone teso con dei nodi, come anelli fusi, che vibra finché corre.
        void Catena(Vector3 mano, Vector3 dove, Vector3 lato, float r, float eta)
        {
            float lunga = Vector3.Distance(mano, dove);
            int quante = Mathf.Clamp(Mathf.CeilToInt(lunga / (r * 0.3f)), 4, 90);
            for (int i = 0; i <= quante; i++)
            {
                float u = i / (float)quante, x = u * lunga, anello = 0.5f + 0.5f * Mathf.Sin(x * 9f);
                Vector3 p = Vector3.Lerp(mano, dove, u) + (lato * Mathf.Sin(x * 2f - eta * 30f) + Vector3.up * Mathf.Cos(x * 1.6f + eta * 24f)) * (0.09f * Mathf.Sin(u * Mathf.PI));
                gocce.Add(new Goccia(p, r * Mathf.Lerp(0.26f, 0.42f, anello)));
            }
            gocce.Add(new Goccia(dove, r * 0.95f));
            for (int i = 0; i < 3; i++) gocce.Add(new Goccia(dove + Quaternion.Euler(0f, 0f, i * 120f + eta * 700f) * lato * r * 0.8f, r * 0.45f));
        }

        // Una cresta che avanza: alta davanti, con le punte che restano indietro.
        void Onda(Vector3 dove, Vector3 verso, Vector3 lato, float r, float eta)
        {
            const int File = 13;
            for (int i = 0; i < File; i++)
            {
                float u = i / (File - 1f) * 2f - 1f, alta = 1f - u * u * 0.55f;
                Vector3 p = dove + lato * (u * r * 1.05f) - verso * (u * u * r * 0.55f) + Vector3.up * (0.06f * Mathf.Sin(u * 9f + eta * 16f));
                gocce.Add(new Goccia(p, r * 0.3f * alta, 1.35f));
                gocce.Add(new Goccia(p - verso * r * 0.28f + Vector3.down * r * 0.22f, r * 0.3f * alta));
                if (i % 3 == 0) gocce.Add(new Goccia(p + Vector3.up * (r * 0.34f + 0.1f * Mathf.Abs(Mathf.Sin(eta * 14f + i))) + verso * r * 0.12f, r * 0.12f));
            }
        }

        Vector3 Indietro(float metri)
        {
            for (int i = strada.Count - 1; i > 0; i--)
            {
                float passo = Vector3.Distance(strada[i].dove, strada[i - 1].dove);
                if (metri <= passo) return Vector3.Lerp(strada[i].dove, strada[i - 1].dove, passo > 0f ? metri / passo : 0f);
                metri -= passo;
            }
            return strada[0].dove;
        }

        public void Distruggi()
        {
            fluido.Distruggi();
            Object.Destroy(pelle);
            if (corpo != null) Object.Destroy(corpo.gameObject);
        }
    }
}
