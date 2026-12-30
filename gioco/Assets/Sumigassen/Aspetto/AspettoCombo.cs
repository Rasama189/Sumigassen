using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Una combo che scoppia. I due ingredienti si avvitano l'uno sull'altro e si aprono insieme, ognuno con la sua materia e i suoi colori.
    /// Le dieci leggendarie aggiungono una scena loro.
    /// </summary>
    public sealed class AspettoCombo
    {
        const float Stringe = 0.28f, Apre = 0.5f;
        delegate void Muovi(float t);

        readonly Transform radice;
        readonly System.Func<Color, float, Material> pieno;
        readonly System.Func<Color, float, float, Material> velato;
        readonly float raggio;
        readonly List<Muovi> moti = new();
        readonly Stile a, b;
        bool scoppiata;

        public AspettoCombo(Transform radice, Combo combo, float raggio, System.Func<Color, float, Material> pieno, System.Func<Color, float, float, Material> velato)
        {
            this.radice = radice;
            this.pieno = pieno;
            this.velato = velato;
            this.raggio = raggio;
            a = Stili.Di(combo.a);
            b = Stili.Di(combo.b);
            Avvita();
            Corona(a, 0f);
            Corona(b, 180f);
            Onde();
            if (combo.leggendaria) Scena(combo.nome);
        }

        static Mesh Forma(Stile s) => s.materia switch
        {
            Materia.Cristallo or Materia.Lampo or Materia.Luce or Materia.Vento => Forme.Cristallo,
            Materia.Osso => Forme.Punta,
            Materia.Roccia or Materia.Fango => Forme.Roccia,
            _ => Forme.Uovo
        };

        static bool Aguzza(Stile s) => s.materia is Materia.Cristallo or Materia.Lampo or Materia.Luce or Materia.Osso or Materia.Vento;

        // Due scie si inseguono in cerchio e si stringono verso il centro.
        void Avvita()
        {
            const int Quanti = 14;
            for (int lato = 0; lato < 2; lato++)
            {
                Stile s = lato == 0 ? a : b;
                Material m = pieno(s.effetto, Mathf.Max(0.3f, s.luce));
                for (int i = 0; i < Quanti; i++)
                {
                    Transform p = Forme.Pezzo(radice, "Scia", Forma(s), m);
                    float dietro = i / (float)Quanti;
                    int da = lato;
                    moti.Add(t =>
                    {
                        float k = Mathf.Clamp01(t / Stringe - dietro * 0.4f), giro = da * 180f + k * 560f, r = raggio * 0.95f * (1f - k * k);
                        p.localPosition = Quaternion.Euler(0f, giro, 0f) * Vector3.forward * r + Vector3.up * (0.4f + k * 1.1f);
                        float g = t > Stringe + 0.06f || k <= 0f ? 0f : 0.24f * (1f - dietro * 0.7f);
                        p.localScale = Aguzza(s) ? new Vector3(g * 0.5f, g * 1.8f, g * 0.5f) : Vector3.one * g;
                        p.localRotation = Quaternion.Euler(90f, giro + 90f, 0f);
                    });
                }
            }
        }

        // Ogni ingrediente esplode a modo suo: punte che escono da terra, o masse che volano in fuori.
        void Corona(Stile s, float sfasa)
        {
            int quanti = Mathf.RoundToInt(9 + raggio * 2.5f);
            Material uno = pieno(s.effetto, Mathf.Max(0.15f, s.luce)), due = pieno(s.chiaro, 0.5f);
            for (int i = 0; i < quanti; i++)
            {
                Transform p = Forme.Pezzo(radice, "Scoppio", Forma(s), i % 3 == 0 ? due : uno);
                float giro = sfasa + i * 360f / quanti + Random.Range(-9f, 9f), lontano = raggio * Random.Range(0.35f, 0.95f), alto = Random.Range(0.8f, 1.7f), grande = Random.Range(0.2f, 0.4f) * (0.8f + raggio * 0.12f);
                Vector3 fuori = Quaternion.Euler(0f, giro, 0f) * Vector3.forward;
                moti.Add(t =>
                {
                    float k = Mathf.Clamp01((t - Stringe) / 0.22f), via = Mathf.Clamp01((t - Stringe - Apre) / 0.5f), su = 1f - Mathf.Pow(1f - k, 3f);
                    if (k <= 0f) { p.localScale = Vector3.zero; return; }
                    if (Aguzza(s))
                    {
                        p.localPosition = fuori * lontano + Vector3.up * grande;
                        p.localRotation = Quaternion.LookRotation(fuori) * Quaternion.Euler(28f, 0f, 0f);
                        p.localScale = new Vector3(grande, grande * 3.4f * alto * su, grande) * (1f - via);
                        return;
                    }
                    p.localPosition = fuori * (lontano * su * 1.15f) + Vector3.up * (0.3f + alto * 1.6f * Mathf.Sin(Mathf.Min(1f, k * 0.5f + via * 0.6f) * Mathf.PI));
                    p.localScale = Vector3.one * (grande * (1f - via));
                    p.Rotate(new Vector3(240f, 170f, 0f) * Time.deltaTime);
                });
            }
        }

        void Onde()
        {
            foreach ((Stile s, float quanto) in new[] { (a, 1f), (b, 0.72f) })
            {
                Material m = velato(s.effetto, 0.55f, 0.5f);
                Transform onda = Forme.Pezzo(radice, "Onda", Forme.Anello, m, Vector3.up * 0.07f), cupola = Forme.Pezzo(radice, "Cupola", Forme.Cupola, m);
                moti.Add(t =>
                {
                    float k = Mathf.Clamp01((t - Stringe) / 0.3f), r = raggio * 1.25f * quanto * (1f - Mathf.Pow(1f - k, 3f));
                    onda.localScale = new Vector3(r, 1f, r);
                    cupola.localScale = new Vector3(r * 0.8f, r * 0.55f, r * 0.8f);
                    m.SetFloat("_Sciolto", t < Stringe ? 1f : Mathf.InverseLerp(Stringe + 0.12f, Stringe + 0.8f, t));
                });
            }
        }

        // ---------- le leggendarie ----------

        static float Entra(float t, float da, float dura) => Mathf.SmoothStep(0f, 1f, (t - da) / dura);
        static float Esce(float t) => 1f - Mathf.SmoothStep(0f, 1f, (t - 1.15f) / 0.4f);

        void Scena(string nome)
        {
            float r = Mathf.Max(3f, raggio);
            switch (nome)
            {
                case "Shock termico": Guglie(Tavolozza.Gelo, 10, r, 3.2f); Colonna(Tavolozza.Fuoco, Tavolozza.Brace, 1.3f, 6f); Nubi(Color.white, 16, r); break;
                case "Tempesta vulcanica": Colonna(Tavolozza.Fuoco, Tavolozza.Brace, 1.7f, 9f); Fulmini(7, r * 1.3f); break;
                case "Elettro-ghiaccio": Guglie(Tavolozza.Gelo, 14, r * 0.9f, 2.6f); Fulmini(9, r); break;
                case "Supernova": Sole(new Color(1f, 0.85f, 0.4f), 2.6f); Raggi(new Color(1f, 0.6f, 0.75f), 14, r * 2f); break;
                case "Zero assoluto": Sole(new Color(0.8f, 0.92f, 1f), -2.4f); Guglie(new Color(0.75f, 0.85f, 1f), 18, r, 2.2f); break;
                case "Gli annegati": Mani(new Color(0.55f, 0.75f, 0.7f), 12, r); Nubi(new Color(0.2f, 0.45f, 0.75f), 12, r); break;
                case "Cuore della montagna": Monte(new Color(0.42f, 0.36f, 0.35f), 4.6f); Colonna(Tavolozza.Fuoco, Tavolozza.Brace, 0.9f, 7f); break;
                case "Angelo caduto": Ali(new Color(0.96f, 0.94f, 0.86f), new Color(0.3f, 0.75f, 0.25f)); Mani(new Color(0.9f, 0.87f, 0.75f), 8, r); break;
                case "Eclissi totale": Sole(new Color(0.06f, 0.05f, 0.09f), 2.2f); Raggi(new Color(1f, 0.75f, 0.25f), 18, r * 1.8f); break;
                case "Voragine": Sole(new Color(0.1f, 0.08f, 0.14f), -2.6f); Orbita(new Color(0.55f, 0.47f, 0.38f), 18, r); break;
            }
        }

        void Guglie(Color c, int quante, float r, float alte)
        {
            Material m = pieno(c, 0.45f);
            for (int i = 0; i < quante; i++)
            {
                Transform p = Forme.Pezzo(radice, "Guglia", Forme.Cristallo, m);
                float giro = i * 137.5f, dove = r * Mathf.Sqrt((i + 0.5f) / quante), alta = alte * Mathf.Lerp(1f, 0.45f, dove / r);
                Vector3 fuori = Quaternion.Euler(0f, giro, 0f) * Vector3.forward;
                moti.Add(t =>
                {
                    float su = Entra(t, Stringe + dove * 0.03f, 0.16f) * Esce(t);
                    p.localPosition = fuori * dove + Vector3.up * alta * 0.35f * su;
                    p.localRotation = Quaternion.LookRotation(fuori) * Quaternion.Euler(16f * dove / r, giro, 0f);
                    p.localScale = new Vector3(0.62f, alta, 0.62f) * su;
                });
            }
        }

        void Colonna(Color fuori, Color dentro, float larga, float alta)
        {
            Transform p = Forme.Pezzo(radice, "Getto", Forme.Colonna, pieno(fuori, 0.7f)), q = Forme.Pezzo(radice, "Cuore", Forme.Colonna, pieno(dentro, 1.3f));
            moti.Add(t =>
            {
                float su = Entra(t, Stringe, 0.12f), stretta = Esce(t) * (1f + 0.08f * Mathf.Sin(t * 50f));
                p.localScale = new Vector3(larga * stretta, alta * su, larga * stretta);
                q.localScale = new Vector3(larga * 0.55f * stretta, alta * 1.08f * su, larga * 0.55f * stretta);
            });
        }

        void Fulmini(int quanti, float r)
        {
            Material m = pieno(new Color(1f, 0.95f, 0.45f), 1.6f);
            for (int i = 0; i < quanti; i++)
            {
                var g = new GameObject("Fulmine");
                g.transform.SetParent(radice, false);
                var l = g.AddComponent<LineRenderer>();
                l.useWorldSpace = false;
                l.sharedMaterial = m;
                l.positionCount = 9;
                float quando = Stringe + i * 0.09f;
                Vector3 giu = Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * r * Mathf.Sqrt((i + 0.5f) / quanti);
                moti.Add(t =>
                {
                    float vivo = t < quando ? 0f : Mathf.Clamp01(1f - (t - quando) / 0.22f);
                    l.enabled = vivo > 0f;
                    l.widthMultiplier = 0.2f * vivo;
                    if (vivo > 0f) for (int k = 0; k < 9; k++) l.SetPosition(k, giu + Vector3.up * (k * 1.1f) + (k == 0 ? default : Random.insideUnitSphere * 0.55f));
                });
            }
        }

        // Una sfera che cresce; con la misura negativa invece risucchia: nasce grande e si chiude.
        void Sole(Color c, float grande)
        {
            Material m = pieno(c, c.grayscale > 0.3f ? 1.2f : 0f);
            Transform p = Forme.Pezzo(radice, "Sfera", Forme.Uovo, m);
            moti.Add(t =>
            {
                float k = Entra(t, Stringe - 0.1f, 0.35f), misura = grande > 0f ? grande * k * (1f + 0.05f * Mathf.Sin(t * 30f)) : -grande * k * (1f - Mathf.Clamp01((t - 0.7f) / 0.5f));
                p.localPosition = Vector3.up * 2.1f;
                p.localScale = Vector3.one * misura * Esce(t);
            });
        }

        void Raggi(Color c, int quanti, float lunghi)
        {
            Material m = velato(c, 0.7f, 0.4f);
            for (int i = 0; i < quanti; i++)
            {
                Transform p = Forme.Pezzo(radice, "Raggio", Forme.Cristallo, m);
                Vector3 fuori = Quaternion.Euler(Random.Range(-50f, 10f), i * 360f / quanti, 0f) * Vector3.forward;
                moti.Add(t =>
                {
                    float k = Entra(t, Stringe + 0.05f, 0.25f) * Esce(t);
                    p.localPosition = Vector3.up * 2.1f + fuori * lunghi * 0.45f * k;
                    p.localRotation = Quaternion.LookRotation(fuori) * Quaternion.Euler(90f, 0f, 0f);
                    p.localScale = new Vector3(0.22f, lunghi * 0.5f * k, 0.22f);
                });
            }
        }

        void Nubi(Color c, int quante, float r)
        {
            Material m = pieno(c, 0.1f);
            m.SetFloat("_Spessore", 0f);
            for (int i = 0; i < quante; i++)
            {
                Transform p = Forme.Pezzo(radice, "Nube", Forme.Uovo, m);
                Vector3 fuori = Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * r * Mathf.Sqrt((i + 0.5f) / quante);
                float g = Random.Range(0.4f, 0.8f);
                moti.Add(t =>
                {
                    float k = Mathf.Clamp01((t - Stringe) / 1.1f);
                    p.localPosition = fuori * (0.6f + k * 0.6f) + Vector3.up * (0.3f + k * 2.2f);
                    p.localScale = Vector3.one * (g * Mathf.Sin(k * Mathf.PI));
                });
            }
        }

        void Mani(Color c, int quante, float r)
        {
            Material m = pieno(c, 0.1f);
            for (int i = 0; i < quante; i++)
            {
                var mano = new GameObject("Mano").transform;
                mano.SetParent(radice, false);
                Forme.Pezzo(mano, "Braccio", Forme.Colonna, m, default, new Vector3(0.14f, 1.1f, 0.14f));
                for (int d = 0; d < 4; d++) Forme.Pezzo(mano, "Dito", Forme.Punta, m, new Vector3((d - 1.5f) * 0.09f, 1.05f, 0f), new Vector3(0.1f, 0.42f, 0.1f), new Vector3(0f, 0f, (1.5f - d) * 15f));
                Vector3 fuori = Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * r * Mathf.Sqrt((i + 0.5f) / quante);
                float fase = Random.value * 6f, quando = Stringe + i * 0.02f;
                moti.Add(t =>
                {
                    mano.localPosition = fuori + Vector3.up * (-1.4f + 1.5f * Entra(t, quando, 0.25f) * Esce(t));
                    mano.localRotation = Quaternion.Euler(Mathf.Sin(t * 9f + fase) * 14f, i * 50f, Mathf.Cos(t * 8f + fase) * 14f);
                });
            }
        }

        void Monte(Color c, float alto)
        {
            Material m = pieno(c, 0f);
            for (int i = 0; i < 5; i++)
            {
                Transform p = Forme.Pezzo(radice, "Monte", Forme.Punta, m);
                Vector3 fuori = i == 0 ? default : Quaternion.Euler(0f, i * 90f + 20f, 0f) * Vector3.forward * 1.6f;
                float mio = i == 0 ? alto : alto * 0.55f;
                moti.Add(t => { float su = Entra(t, Stringe + i * 0.03f, 0.2f) * Esce(t); p.localPosition = fuori; p.localScale = new Vector3(mio * 0.75f, mio * su, mio * 0.75f) * Mathf.Min(1f, su * 4f); });
            }
        }

        void Ali(Color chiara, Color marcia)
        {
            Material m = pieno(chiara, 0.7f), n = pieno(marcia, 0.5f);
            for (int lato = -1; lato <= 1; lato += 2)
                for (int i = 0; i < 8; i++)
                {
                    Transform p = Forme.Pezzo(radice, "Penna", Forme.Cristallo, i % 3 == 2 ? n : m);
                    int l = lato, k = i;
                    moti.Add(t =>
                    {
                        float apre = Entra(t, Stringe, 0.35f), batte = Mathf.Sin(t * 7f) * 8f;
                        Quaternion q = Quaternion.Euler(0f, 0f, -l * (Mathf.Lerp(8f, 26f + k * 13f, apre) + batte));
                        p.localRotation = q;
                        p.localPosition = Vector3.up * 1.7f + q * Vector3.up * (1.2f + k * 0.12f);
                        p.localScale = new Vector3(0.24f, 1.35f - k * 0.07f, 0.1f) * (apre * Esce(t));
                    });
                }
        }

        void Orbita(Color c, int quanti, float r)
        {
            Material m = pieno(c, 0f);
            for (int i = 0; i < quanti; i++)
            {
                Transform p = Forme.Pezzo(radice, "Masso", Forme.Roccia, m);
                float g = Random.Range(0.2f, 0.5f), alto = Random.Range(0.6f, 3.4f);
                int k = i;
                moti.Add(t =>
                {
                    float dentro = 1f - Mathf.Clamp01((t - 0.3f) / 0.95f), giro = k * 360f / quanti + t * t * 420f;
                    p.localPosition = Quaternion.Euler(0f, giro, 0f) * Vector3.forward * (r * 1.2f * dentro) + Vector3.up * Mathf.Lerp(2.1f, alto, dentro);
                    p.localScale = Vector3.one * (g * Mathf.Min(1f, dentro * 3f) * Entra(t, 0.05f, 0.2f));
                    p.Rotate(200f * Time.deltaTime, 140f * Time.deltaTime, 0f);
                });
            }
        }

        public void Aggiorna(float t)
        {
            foreach (Muovi m in moti) m(t);
            if (scoppiata || t < Stringe) return;
            scoppiata = true;
            Scossa.Dai(raggio > 3f ? 0.4f : 0.25f);
            Scintille.Scoppio(radice.position, raggio, a.effetto, a.chiaro, 40);
            Scintille.Scoppio(radice.position, raggio, b.effetto, b.chiaro, 40);
        }
    }
}
