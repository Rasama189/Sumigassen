using Sumi.Aspetto;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Il riquadro di una spell o di una mossa: icona, tasto, costo e ricarica.</summary>
    public class Slot : VisualElement
    {
        readonly Label tasto = new(), costo = new(), secondi = new(), lancio = new();
        readonly bool tondo;
        string icona = "";
        Color colore = Tavolozza.China;
        float ricarica;
        bool spenta, accesa, istantanea;

        public Slot(string testoTasto, string classe, bool tondo = false)
        {
            this.tondo = tondo;
            AddToClassList("slot");
            AddToClassList(classe);
            tasto.text = testoTasto;
            tasto.AddToClassList("slot-tasto");
            costo.AddToClassList("slot-costo");
            secondi.AddToClassList("slot-secondi");
            Add(secondi);
            Add(costo);
            Add(tasto);
            lancio.AddToClassList("slot-lancio");
            Add(lancio);
            generateVisualContent += Disegna;
            pickingMode = PickingMode.Ignore;
        }

        public void ImpostaTasto(string nome) => tasto.Scrivi(nome);

        bool oro;
        /// <summary>Il tasto da premere adesso per completare una combo.</summary>
        public void Accendi(bool si)
        {
            if (oro == si) return;
            oro = si;
            EnableInClassList("oro", si);
            MarkDirtyRepaint();
        }

        /// <summary>Un fulmine se la spell parte subito, i secondi di lancio se si casta.</summary>
        public void ImpostaLancio(Sumi.Regole.Spell s)
        {
            lancio.Scrivi(s == null || !s.Castata ? "" : s.cast.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "s");
            bool subito = s != null && !s.Castata;
            if (istantanea == subito) return;
            istantanea = subito;
            MarkDirtyRepaint();
        }

        /// <summary>Ricarica va da 0, pronta, a 1, appena usata.</summary>
        public void Imposta(string quale, Color c, float frazione, float mancano, string quantoCosta, bool sbiadita, bool evidenziata)
        {
            string s = mancano <= 0f ? "" : mancano < 1f ? mancano.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') : Mathf.CeilToInt(mancano).ToString();
            if (secondi.text != s) secondi.text = s;
            if (costo.text != quantoCosta) costo.text = quantoCosta;
            costo.EnableInClassList("manca", sbiadita && mancano <= 0f);
            if (icona == quale && c == colore && Mathf.Approximately(frazione, ricarica) && spenta == sbiadita && accesa == evidenziata) return;
            icona = quale;
            colore = c;
            ricarica = frazione;
            spenta = sbiadita;
            accesa = evidenziata;
            MarkDirtyRepaint();
        }

        void Disegna(MeshGenerationContext c)
        {
            float w = layout.width, h = layout.height;
            if (w < 4 || icona.Length == 0) return;
            Painter2D p = c.painter2D;
            var centro = new Vector2(w / 2f, h / 2f);

            if (oro) { Contorno(p, w, h, 9f); p.fillColor = Tavolozza.Oro; p.Fill(); }
            if (accesa) { Contorno(p, w, h, 5f); p.fillColor = Tavolozza.Oro; p.Fill(); }
            Contorno(p, w, h, 0f);
            p.fillColor = Tavolozza.Carta;
            p.Fill();

            float lato = w * (tondo ? 0.56f : 0.6f);
            Icone.Disegna(p, icona, new Rect(centro.x - lato / 2f, centro.y - lato / 2f, lato, lato), spenta ? colore.ConAlfa(0.28f) : colore, 2.4f);

            if (istantanea) Icone.Disegna(p, Icone.Fulmineo, tondo ? new Rect(w * 0.2f, h * 0.72f, w * 0.16f, w * 0.16f) : new Rect(6f, h - 23f, 17f, 17f), Tavolozza.Oro);

            if (ricarica > 0.001f)
            {
                p.BeginPath();
                p.MoveTo(centro);
                float raggio = tondo ? w / 2f : w * 0.72f;
                p.Arc(centro, raggio, Angle.Degrees(-90f), Angle.Degrees(-90f + 360f * Mathf.Clamp01(ricarica)));
                p.ClosePath();
                p.fillColor = Tavolozza.China.ConAlfa(0.8f);
                p.Fill();
            }

            Contorno(p, w, h, 0f);
            p.strokeColor = Tavolozza.China;
            p.lineWidth = tondo && w < 60 ? 3f : 4f;
            p.Stroke();
        }

        void Contorno(Painter2D p, float w, float h, float fuori)
        {
            p.BeginPath();
            if (tondo) { p.Arc(new Vector2(w / 2f, h / 2f), w / 2f - 2f + fuori, Angle.Degrees(0), Angle.Degrees(360)); p.ClosePath(); return; }
            float a = 2f - fuori, bx = w - 2f + fuori, by = h - 2f + fuori;
            p.MoveTo(new Vector2(a + 7, a));
            p.LineTo(new Vector2(bx - 15, a));
            p.QuadraticCurveTo(new Vector2(bx, a), new Vector2(bx, a + 15));
            p.LineTo(new Vector2(bx, by - 8));
            p.QuadraticCurveTo(new Vector2(bx, by), new Vector2(bx - 8, by));
            p.LineTo(new Vector2(a + 14, by));
            p.QuadraticCurveTo(new Vector2(a, by), new Vector2(a, by - 14));
            p.LineTo(new Vector2(a, a + 7));
            p.QuadraticCurveTo(new Vector2(a, a), new Vector2(a + 7, a));
            p.ClosePath();
        }
    }
}
