using Sumi.Aspetto;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Una barra a pennellata: il pieno finisce con setole d'inchiostro e lascia una scia rossa quando cala.</summary>
    public class Barra : VisualElement
    {
        static readonly float[] Setole = { 5, 0, 13, 2, 18, 4, 11, 0, 7 };

        float valore = 1f, scia = 1f;
        Color colore = Tavolozza.China;
        readonly Label sinistra = new(), destra = new();

        public Barra(string classe)
        {
            AddToClassList("barra");
            AddToClassList(classe);
            sinistra.AddToClassList("barra-testo");
            destra.AddToClassList("barra-testo");
            Add(sinistra);
            Add(destra);
            generateVisualContent += Disegna;
            pickingMode = PickingMode.Ignore;
        }

        /// <summary>La barra dei colpi del Fulmine: si riempie, e da piena conta quanto resta da fulminati. Si vede solo quando serve.</summary>
        public void Elettrica(in Sumi.Regole.StatoCombattente s, uint ora)
        {
            bool fulminato = s.Ha(Sumi.Regole.Stato.Fulminato, ora), carica = s.caricaFulmine > 0 && ora < s.caricaFulmineFino;
            this.Mostra(fulminato || carica);
            if (fulminato) Imposta(Sumi.Regole.Tempo.Mancano(s.stati[Sumi.Regole.Stato.Fulminato], ora) / Sumi.Regole.Numeri.FulminatoDura, Tavolozza.Saetta, "Fulminato!");
            else if (carica) Imposta(s.caricaFulmine / (float)Sumi.Regole.Numeri.CaricaFulmine, Tavolozza.Saetta, "Scossa");
        }

        public void Imposta(float quanto, Color c, string a = null, string b = null)
        {
            quanto = Mathf.Clamp01(quanto);
            if (sinistra.text != (a ?? "")) sinistra.text = a ?? "";
            if (destra.text != (b ?? "")) destra.text = b ?? "";
            // Dove finisce il pieno il testo diventa scuro, altrimenti sul grigio non si legge.
            sinistra.EnableInClassList("scuro", quanto < 0.2f);
            destra.EnableInClassList("scuro", quanto < 0.88f);
            float nuovaScia = quanto >= scia ? quanto : Mathf.MoveTowards(scia, quanto, Time.unscaledDeltaTime * 0.45f);
            if (Mathf.Approximately(quanto, valore) && Mathf.Approximately(nuovaScia, scia) && c == colore) return;
            valore = quanto;
            scia = nuovaScia;
            colore = c;
            MarkDirtyRepaint();
        }

        void Disegna(MeshGenerationContext c)
        {
            float w = layout.width, h = layout.height;
            if (w < 2 || h < 2) return;
            Painter2D p = c.painter2D;
            Rettangolo(p, w, h, Tavolozza.Grigio);
            if (scia > valore + 0.002f) Rettangolo(p, w * scia, h, Tavolozza.Sigillo.ConAlfa(0.55f));
            if (valore <= 0.001f) return;

            float fine = w * valore, setole = Mathf.Min(1f, fine / 40f) * h / 38f;
            p.BeginPath();
            p.MoveTo(new Vector2(0, 0));
            for (int i = 0; i < Setole.Length; i++) p.LineTo(new Vector2(Mathf.Max(0, fine - Setole[i] * setole * (valore > 0.995f ? 0f : 1f)), h * i / (Setole.Length - 1f)));
            p.LineTo(new Vector2(0, h));
            p.ClosePath();
            p.fillColor = colore;
            p.Fill();
        }

        static void Rettangolo(Painter2D p, float w, float h, Color c)
        {
            p.BeginPath();
            p.MoveTo(Vector2.zero);
            p.LineTo(new Vector2(w, 0));
            p.LineTo(new Vector2(w, h));
            p.LineTo(new Vector2(0, h));
            p.ClosePath();
            p.fillColor = c;
            p.Fill();
        }
    }
}
