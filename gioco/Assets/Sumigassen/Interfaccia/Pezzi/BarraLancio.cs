using Sumi.Aspetto;
using Sumi.Regole;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Quanto manca perché una spell parta. Il bordo magenta dice che la si può fermare adesso.</summary>
    public class BarraLancio : VisualElement
    {
        const float SecondiInterrotta = 0.7f;

        readonly Label nome = new(), tempo = new();
        string icona = "";
        Color colore;
        float quanto, interrottaFino;
        bool fermabile, interrotta;
        uint vista;

        public BarraLancio(string classe)
        {
            AddToClassList("lancio");
            AddToClassList(classe);
            nome.AddToClassList("lancio-nome");
            tempo.AddToClassList("lancio-tempo");
            Add(nome);
            Add(tempo);
            generateVisualContent += Disegna;
            pickingMode = PickingMode.Ignore;
        }

        /// <summary>Aggiorna la barra e dice se c'è qualcosa da mostrare.</summary>
        public bool Aggiorna(in StatoAzione a, in StatoCombattente s, uint ora, bool siPuoFermare, bool conNome)
        {
            // La prima volta si prende solo nota: un'interruzione vecchia non va mostrata.
            if (vista == 0 || s.interrottoIstante < vista) vista = s.interrottoIstante + 1;
            else if (s.interrottoIstante >= vista) { vista = s.interrottoIstante + 1; interrottaFino = Time.unscaledTime + SecondiInterrotta; }

            bool casta = a.StaCastando(ora);
            interrotta = !casta && Time.unscaledTime < interrottaFino;
            if (casta)
            {
                interrottaFino = 0f;
                Spell spell = Schede.Trova(a.azione);
                icona = Icone.Di(spell);
                colore = Tavolozza.Di(Schede.ElementoDi(spell.sottoclasse));
                quanto = Mathf.Clamp01((ora - a.inizio) / (float)Mathf.Max(1, a.impatto - a.inizio));
                nome.Scrivi(conNome ? spell.nome : "");
                tempo.Scrivi(Tempo.Mancano(a.impatto, ora).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ','));
            }
            else if (interrotta) { nome.Scrivi("Interrotto"); tempo.Scrivi(""); }
            fermabile = casta && siPuoFermare;
            this.Mostra(casta || interrotta);
            if (casta || interrotta) MarkDirtyRepaint();
            return casta || interrotta;
        }

        void Disegna(MeshGenerationContext c)
        {
            float w = layout.width, h = layout.height;
            if (!(w > 4f) || !(h > 4f)) return;
            Painter2D p = c.painter2D;
            Riquadro(p, 0f, 0f, w, h);
            p.fillColor = Tavolozza.China.ConAlfa(0.92f);
            p.Fill();
            if (interrotta || quanto > 0.004f)
            {
                Riquadro(p, 0f, 0f, interrotta ? w : w * quanto, h);
                p.fillColor = interrotta ? Tavolozza.Difesa : colore;
                p.Fill();
            }
            if (fermabile || interrotta)
            {
                Riquadro(p, 0f, 0f, w, h);
                p.strokeColor = interrotta ? Color.white : Tavolozza.Difesa;
                p.lineWidth = Mathf.Max(3f, h * 0.14f);
                p.Stroke();
            }
            if (!interrotta) Icone.Disegna(p, icona, new Rect(h * 0.16f, h * 0.16f, h * 0.68f, h * 0.68f), Color.white, 2f);
        }

        static void Riquadro(Painter2D p, float x, float y, float w, float h)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x, y));
            p.LineTo(new Vector2(x + w, y));
            p.LineTo(new Vector2(x + w, y + h));
            p.LineTo(new Vector2(x, y + h));
            p.ClosePath();
        }
    }
}
