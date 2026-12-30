using Sumi.Aspetto;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// Il nome di un'ultimate scritto su una pennellata che entra da sinistra. Resta fuori dal centro:
    /// lì c'è la barra di lancio, che serve a chi vuole fermarla.
    /// </summary>
    public class Pennellata : VisualElement
    {
        const float Dura = 1.5f, Corre = 0.22f;

        readonly Label nome = new(), chi = new();
        float nata = -9f, seme;
        Color colore;

        public Pennellata()
        {
            AddToClassList("pennellata");
            nome.AddToClassList("pennellata-nome");
            chi.AddToClassList("pennellata-chi");
            Add(nome);
            Add(chi);
            pickingMode = nome.pickingMode = chi.pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
            this.Mostra(false);
        }

        public bool Visibile => Time.unscaledTime - nata < Dura;

        public void Scrivi(string spell, string autore, Color c)
        {
            nome.Scrivi(spell);
            chi.Scrivi(autore);
            colore = c;
            nata = Time.unscaledTime;
            seme = Random.value * 100f;
        }

        public void Aggiorna()
        {
            float t = Time.unscaledTime - nata;
            this.Mostra(t < Dura);
            if (t >= Dura) return;
            float entra = Mathf.Clamp01((t - 0.08f) / 0.14f), esce = Mathf.Clamp01((Dura - t) / 0.25f);
            nome.style.opacity = chi.style.opacity = entra * esce;
            // Il nome arriva grande e si ferma di colpo, come un timbro.
            nome.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.5f, 1f, 1f - Mathf.Pow(1f - entra, 3f)));
            style.opacity = esce;
            MarkDirtyRepaint();
        }

        void Disegna(MeshGenerationContext c)
        {
            float w = layout.width, h = layout.height, t = Time.unscaledTime - nata;
            if (!(w > 10f)) return;
            float fin = w * (1f - Mathf.Pow(1f - Mathf.Clamp01(t / Corre), 2f));
            Painter2D p = c.painter2D;
            // Setole sovrapposte: i bordi restano irregolari e la punta sfrangiata.
            for (int strato = 0; strato < 2; strato++)
            {
                p.BeginPath();
                const int Passi = 26;
                float alto = strato == 0 ? 0.06f : 0.16f;
                for (int i = 0; i <= Passi; i++)
                {
                    float u = i / (float)Passi;
                    var v = new Vector2(fin * u, h * (alto + 0.09f * Mathf.PerlinNoise(u * 7f, seme + strato) + 0.1f * u * u));
                    if (i == 0) p.MoveTo(v); else p.LineTo(v);
                }
                for (int i = 0; i <= 8; i++) p.LineTo(new Vector2(fin - (i % 2) * 46f * Mathf.PerlinNoise(i * 0.7f, seme) - strato * 26f, h * Mathf.Lerp(0.2f, 0.86f, i / 8f)));
                for (int i = Passi; i >= 0; i--)
                {
                    float u = i / (float)Passi;
                    p.LineTo(new Vector2(fin * u, h * (1f - alto - 0.1f * Mathf.PerlinNoise(u * 6f, seme + 9f + strato) - 0.04f * u)));
                }
                p.ClosePath();
                p.fillColor = strato == 0 ? Tavolozza.China : colore;
                p.Fill();
            }
        }
    }
}
