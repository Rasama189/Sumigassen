using Sumi.Aspetto;
using Sumi.Regole;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Una medaglia disegnata: il metallo dice quanto vale, il segno a che gruppo appartiene.</summary>
    public class Gettone : VisualElement
    {
        readonly Medaglia medaglia;
        readonly bool presa;

        public Gettone(Medaglia medaglia, bool presa, float lato)
        {
            this.medaglia = medaglia;
            this.presa = presa;
            style.width = style.height = lato;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
        }

        public static Color Metallo(Livello l) => l switch
        {
            Livello.Bronzo => new Color(0.77f, 0.5f, 0.3f), Livello.Argento => new Color(0.71f, 0.75f, 0.8f), Livello.Oro => Tavolozza.Oro, _ => new Color(0.61f, 0.36f, 0.9f)
        };

        static string Segno(Gruppo g) => g switch
        {
            Gruppo.Match => Icone.Danno, Gruppo.Squadra => Icone.Luce, Gruppo.Arena => Icone.Terra, Gruppo.Torneo => Icone.Ultimate, Gruppo.Sconfitta => Icone.Scudo, _ => Icone.Oscurita
        };

        void Disegna(MeshGenerationContext c)
        {
            float w = layout.width, r = w / 2f;
            if (w < 4f) return;
            Painter2D p = c.painter2D;
            var centro = new Vector2(r, r);
            Color metallo = presa ? Metallo(medaglia.livello) : new Color(0.85f, 0.84f, 0.8f);
            // Le leggendarie hanno il bordo a punte.
            p.BeginPath();
            int punte = medaglia.livello == Livello.Leggendaria ? 24 : 40;
            for (int i = 0; i <= punte; i++)
            {
                float a = i * Mathf.PI * 2f / punte, q = r * (medaglia.livello == Livello.Leggendaria && i % 2 == 1 ? 0.82f : 0.95f);
                Vector2 v = centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * q;
                if (i == 0) p.MoveTo(v); else p.LineTo(v);
            }
            p.ClosePath();
            p.fillColor = metallo;
            p.Fill();
            p.strokeColor = presa ? Tavolozza.China : new Color(0.7f, 0.69f, 0.66f);
            p.lineWidth = Mathf.Max(1.5f, w * 0.05f);
            p.Stroke();
            if (medaglia.gruppo == Gruppo.Segreta && !presa) return;
            float l = w * 0.56f;
            Icone.Disegna(p, Segno(medaglia.gruppo), new Rect(r - l / 2f, r - l / 2f, l, l), presa ? Tavolozza.China : new Color(0.7f, 0.69f, 0.66f));
        }
    }
}
