using Sumi.Aspetto;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>L'anello magenta che si chiude: quanto resta per parare o schivare, e da dove arriva il colpo.</summary>
    public class SegnaleDifesa : VisualElement
    {
        readonly Label destro = new(), ctrl = new(), nome = new();
        float resta;
        bool perfetta, conSchivata, conParata;
        float direzione;

        public SegnaleDifesa()
        {
            AddToClassList("segnale");
            destro.AddToClassList("segnale-tasto");
            ctrl.AddToClassList("segnale-tasto");
            nome.AddToClassList("segnale-nome");
            Add(destro);
            Add(ctrl);
            Add(nome);
            generateVisualContent += Disegna;
            pickingMode = PickingMode.Ignore;
        }

        public void ImpostaTasti(string parata, string schivata) { destro.Scrivi(parata); ctrl.Scrivi(schivata); }

        /// <summary>Quanto va da 1, appena aperta, a 0. L'angolo è quello da cui arriva il colpo, rispetto allo schermo.</summary>
        public void Imposta(float quanto, bool eIlMomentoPerfetto, bool parataPronta, bool schivataPronta, float angolo, string spell)
        {
            conParata = parataPronta;
            resta = quanto;
            perfetta = eIlMomentoPerfetto;
            conSchivata = schivataPronta;
            direzione = angolo;
            ctrl.style.display = conSchivata ? DisplayStyle.Flex : DisplayStyle.None;
            destro.style.display = conParata ? DisplayStyle.Flex : DisplayStyle.None;
            destro.style.left = conSchivata ? 46 : 80;
            ctrl.style.left = conParata ? 114 : 80;
            if (nome.text != spell) nome.text = spell;
            nome.style.display = spell.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            MarkDirtyRepaint();
        }

        void Disegna(MeshGenerationContext c)
        {
            Painter2D p = c.painter2D;
            var centro = new Vector2(110, 110);
            const float R = 92f;

            Vector2 verso = new Vector2(Mathf.Sin(direzione * Mathf.Deg2Rad), -Mathf.Cos(direzione * Mathf.Deg2Rad)), lato = new Vector2(-verso.y, verso.x);
            p.BeginPath();
            p.MoveTo(centro + verso * 138f);
            p.LineTo(centro + verso * 104f + lato * 19f);
            p.LineTo(centro + verso * 104f - lato * 19f);
            p.ClosePath();
            p.fillColor = Tavolozza.Difesa;
            p.Fill();
            p.strokeColor = Color.white;
            p.lineWidth = 4f;
            p.Stroke();

            Cerchio(p, centro, R, 0f, 360f);
            p.fillColor = Tavolozza.China.ConAlfa(0.88f);
            p.Fill();
            Cerchio(p, centro, R, 0f, 360f);
            p.strokeColor = Color.white.ConAlfa(0.25f);
            p.lineWidth = 17f;
            p.Stroke();
            if (resta > 0.002f)
            {
                p.BeginPath();
                p.Arc(centro, R, Angle.Degrees(-90f), Angle.Degrees(-90f + 360f * resta));
                p.strokeColor = perfetta ? Color.white : Tavolozza.Difesa;
                p.lineCap = LineCap.Butt;
                p.lineWidth = 19f;
                p.Stroke();
            }

            if (conParata) Icone.Disegna(p, Icone.Scudo, new Rect(centro.x - (conSchivata ? 66 : 28), centro.y - 42, 56, 56), Color.white, 2.2f);
            if (conSchivata) Icone.Disegna(p, Icone.Schivata, new Rect(centro.x + (conParata ? 6 : -28), centro.y - 42, 56, 56), Color.white, 2.2f);
        }

        static void Cerchio(Painter2D p, Vector2 centro, float r, float da, float a)
        {
            p.BeginPath();
            p.Arc(centro, r, Angle.Degrees(da), Angle.Degrees(a));
            p.ClosePath();
        }
    }
}
