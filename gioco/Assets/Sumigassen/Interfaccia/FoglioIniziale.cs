using Sumi.Aspetto;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>La prima schermata: come ci si chiama, e se aprire una stanza o entrare in quella di un amico.</summary>
    public class FoglioIniziale : VisualElement
    {
        readonly TextField nome, codice;
        readonly Label avviso;
        readonly VisualElement mosse;

        public FoglioIniziale(System.Action opzioni)
        {
            AddToClassList("menu-foglio");
            var macchia = this.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "menu-macchia");
            macchia.generateVisualContent += Dipingi;

            var colonna = this.Dentro(new VisualElement(), "menu-colonna");
            colonna.Dentro(new Label("Sumigassen"), "menu-titolo");
            colonna.Dentro(new Label("La battaglia d'inchiostro"), "menu-sotto");

            colonna.Dentro(new Label("Come ti chiami"), "menu-etichetta");
            nome = colonna.Dentro(new TextField { maxLength = 14, value = AvvioSessione.Nome }, "menu-campo");
            nome.RegisterValueChangedCallback(e => { if (e.newValue.Trim().Length > 0) AvvioSessione.Nome = e.newValue; });

            mosse = colonna.Dentro(new VisualElement(), "menu-mosse");
            mosse.Dentro(Pezzi.Bottone("Apri una stanza per un duello", () => Vai(s => s.Crea(Modo.Duello))), "menu-bottone");
            var squadre = mosse.Dentro(new VisualElement(), "menu-riga");
            var due = squadre.Dentro(Pezzi.Bottone("2 contro 2", () => Vai(s => s.Crea(Modo.DueControDue))), "menu-bottone");
            due.AddToClassList("meta");
            var tre = squadre.Dentro(Pezzi.Bottone("3 contro 3", () => Vai(s => s.Crea(Modo.TreControTre))), "menu-bottone");
            tre.AddToClassList("meta");
            tre.style.marginLeft = 14;
            mosse.Dentro(Pezzi.Bottone("Apri un torneo da sedici", () => Vai(s => s.Crea(Modo.Torneo))), "menu-bottone");
            mosse.Dentro(Pezzi.Bottone("Allenati o sfida il computer", () => Vai(s => s.Ospita(Modo.Duello))), "menu-bottone");

            mosse.Dentro(new Label("Codice di un amico"), "menu-etichetta");
            var riga = mosse.Dentro(new VisualElement(), "menu-riga");
            codice = riga.Dentro(new TextField { maxLength = 12 }, "menu-campo");
            codice.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode is KeyCode.Return or KeyCode.KeypadEnter) Entra(); }, TrickleDown.TrickleDown);
            var entra = riga.Dentro(Pezzi.Bottone("Entra", Entra), "menu-bottone");
            entra.AddToClassList("stretto");

            var piede = mosse.Dentro(new VisualElement(), "menu-riga");
            var o = piede.Dentro(Pezzi.Bottone("Opzioni", opzioni), "menu-bottone");
            o.AddToClassList("chiaro");
            o.AddToClassList("meta");
            var esci = piede.Dentro(Pezzi.Bottone("Esci dal gioco", Application.Quit), "menu-bottone");
            esci.AddToClassList("chiaro");
            esci.AddToClassList("meta");
            esci.style.marginLeft = 14;
            avviso = colonna.Dentro(new Label(), "menu-avviso");
        }

        void Vai(System.Action<AvvioSessione> mossa)
        {
            if (AvvioSessione.Nome.Length == 0) AvvioSessione.Nome = nome.value;
            if (AvvioSessione.Attuale != null) mossa(AvvioSessione.Attuale);
        }

        void Entra() => Vai(s => s.EntraConCodice(codice.value));

        public void Aggiorna(AvvioSessione s)
        {
            bool collega = s.Stato == StatoSessione.Collegamento;
            mosse.SetEnabled(!collega);
            avviso.Scrivi(collega ? "Mi sto collegando..." : s.Avviso);
        }

        // Una grande pennellata sulla destra, con due guerrieri appena accennati che si affrontano.
        static void Dipingi(MeshGenerationContext c)
        {
            Painter2D p = c.painter2D;
            p.BeginPath();
            p.MoveTo(new Vector2(1010, -300));
            p.BezierCurveTo(new Vector2(900, 200), new Vector2(1180, 500), new Vector2(930, 1400));
            p.LineTo(new Vector2(2600, 1400));
            p.LineTo(new Vector2(2600, -300));
            p.ClosePath();
            p.fillColor = Tavolozza.China;
            p.Fill();

            void Tratto(Color colore, float grosso, params float[] n)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(n[0], n[1]));
                for (int i = 2; i + 3 < n.Length; i += 4) p.QuadraticCurveTo(new Vector2(n[i], n[i + 1]), new Vector2(n[i + 2], n[i + 3]));
                p.strokeColor = colore;
                p.lineWidth = grosso;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                p.Stroke();
            }

            void Guerriero(float x, float v, Color colore)
            {
                Tratto(Tavolozza.Carta, 30, x, 470, x + 26 * v, 560, x - 10 * v, 660);
                Tratto(Tavolozza.Carta, 26, x - 10 * v, 660, x + 90 * v, 720, x + 60 * v, 850);
                Tratto(Tavolozza.Carta, 26, x - 10 * v, 660, x - 90 * v, 740, x - 130 * v, 850);
                Tratto(Tavolozza.Carta, 20, x + 4 * v, 500, x + 90 * v, 540, x + 150 * v, 470);
                Tratto(Tavolozza.Carta, 20, x + 4 * v, 510, x - 80 * v, 540, x - 100 * v, 620);
                p.BeginPath();
                p.Arc(new Vector2(x + 8 * v, 418), 38, Angle.Degrees(0), Angle.Degrees(360));
                p.fillColor = Tavolozza.Carta;
                p.Fill();
                Tratto(colore, 16, x - 6 * v, 470, x - 100 * v, 440, x - 190 * v, 500);
                Tratto(colore, 12, x - 10 * v, 478, x - 80 * v, 480, x - 150 * v, 550);
            }

            Guerriero(1310, 1, Tavolozza.Sigillo);
            Guerriero(1690, -1, Tavolozza.Acqua);
            Tratto(Tavolozza.Oro, 7, 1500, 380, 1492, 420, 1500, 455);
            Tratto(Tavolozza.Oro, 7, 1455, 410, 1466, 440, 1484, 462);
            Tratto(Tavolozza.Oro, 7, 1545, 410, 1534, 440, 1516, 462);
            Tratto(Tavolozza.Carta, 10, 1090, 872, 1500, 900, 1900, 866);
        }
    }
}
