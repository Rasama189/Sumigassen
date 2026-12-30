using Sumi.Aspetto;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// La striscia oro a destra del personaggio: quale tasto premere, per quale combo e con chi. Si consuma insieme al tempo che resta.
    /// Non somiglia in nulla al segnale di difesa: altro colore, altra forma, altro lato.
    /// </summary>
    public class SegnaleCombo : VisualElement
    {
        readonly Label tasto = new(), nome = new(), chi = new();
        float resta;

        public SegnaleCombo()
        {
            AddToClassList("combo");
            tasto.AddToClassList("combo-tasto");
            nome.AddToClassList("combo-nome");
            chi.AddToClassList("combo-chi");
            Add(tasto);
            var colonna = new VisualElement { pickingMode = PickingMode.Ignore };
            colonna.Add(nome);
            colonna.Add(chi);
            Add(colonna);
            generateVisualContent += Disegna;
            pickingMode = PickingMode.Ignore;
        }

        public void Imposta(string quale, string combo, string compagno, float quanto, bool aLato)
        {
            tasto.Scrivi(quale);
            nome.Scrivi(combo);
            chi.Scrivi(compagno);
            resta = Mathf.Clamp01(quanto);
            // Se arriva un colpo la difesa viene prima: la combo si fa da parte, ma resta leggibile.
            EnableInClassList("di-lato", aLato);
            MarkDirtyRepaint();
        }

        void Disegna(MeshGenerationContext c)
        {
            float w = layout.width, h = layout.height;
            if (!(w > 10f)) return;
            Painter2D p = c.painter2D;
            void Striscia(float lunga, Color colore, float giu)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(0f, giu));
                p.LineTo(new Vector2(lunga, giu + 4f));
                for (int i = 0; i <= 5; i++) p.LineTo(new Vector2(lunga - (i % 2) * 14f, giu + 4f + (h - 8f) * i / 5f));
                p.LineTo(new Vector2(6f, h + giu));
                p.ClosePath();
                p.fillColor = colore;
                p.Fill();
            }
            Striscia(w, Tavolozza.China.ConAlfa(0.9f), 5f);
            Striscia(w * Mathf.Max(0.02f, resta), Tavolozza.Oro, 0f);
        }
    }
}
