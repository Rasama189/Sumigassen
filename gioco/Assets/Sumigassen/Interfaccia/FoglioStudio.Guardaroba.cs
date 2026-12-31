using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// "Personalizza il tuo schizzo": si toccano pezzi e tinte e il manichino sulla scrivania cambia subito. Alla conferma il disegnatore lo copia sul foglio.
    /// Ciò che non si possiede si può provare lo stesso: da soli contro il computer si porta, con altre persone no.
    /// </summary>
    public partial class FoglioStudio
    {
        const int PerRiga = 6;

        static readonly (Capo capo, string nome, int inquadra)[] RepartiAbiti =
        {
            (Capo.Corporatura, "Corpo", 0), (Capo.Espressione, "Viso", 1), (Capo.Capelli, "Capelli", 1), (Capo.Segno, "Segni", 1), (Capo.Cappello, "Testa", 1), (Capo.Armatura, "Busto", 2),
            (Capo.Spalle, "Spalle", 2), (Capo.Guanti, "Mani", 5), (Capo.Gambali, "Gambe", 3), (Capo.Stivali, "Piedi", 3), (Capo.Mantello, "Schiena", 4), (Capo.Arma, "Arma", 0)
        };

        Capo reparto = Capo.Corporatura;
        readonly List<VisualElement> bottoniPezzi = new(), bottoniTinte = new();
        Label nomeTinta, avvisoPezzi;
        Button prendi, disegnalo;
        VisualElement presa;
        Button salta;

        // Ciò che si sta provando addosso al manichino: diventa l'abito vero solo quando lo si fa disegnare.
        Abito bozza;
        Sottoclasse? bozzaDi;

        Abito AbitoMio => Guardaroba.Vero(Armadio.Di(guardato), guardato);

        void PaginaGuardaroba()
        {
            if (bozzaDi != guardato) { bozza = AbitoMio; bozzaDi = guardato; }
            foglio.Dentro(new Label("Personalizza il tuo schizzo"), "studio-pagina-titolo").AddToClassList("piccolo");
            var riga = foglio.Dentro(new VisualElement(), "guardaroba-chi");
            riga.Dentro(Pezzi.Bottone("<", () => Sposta(-1)), "guardaroba-freccia");
            riga.Dentro(new Label(Schede.NomeDi(guardato)), "guardaroba-nome");
            riga.Dentro(Pezzi.Bottone(">", () => Sposta(1)), "guardaroba-freccia");
            if (Io != null) riga.Dentro(new Label($"{Io.crediti} {Premi.Moneta}"), "guardaroba-gocce");

            var reparti = foglio.Dentro(new VisualElement(), "studio-reparti");
            foreach (var (capo, nome, inquadra) in RepartiAbiti)
                reparti.Dentro(Pezzi.Bottone(nome, () => { reparto = capo; if (Studio.Attuale != null) Studio.Attuale.Inquadra(inquadra); }), "studio-reparto").EnableInClassList("aperto", capo == reparto);

            bottoniPezzi.Clear();
            var elenco = foglio.Dentro(new ScrollView(), "guardaroba-pezzi");
            elenco.AddToClassList("studio-elenco");
            Texture2D figurine = Resources.Load<Texture2D>("Guardaroba/figurine_" + reparto);
            // Nella tavola delle armi ogni sottoclasse ha le sue, una dopo l'altra.
            int quanti = Guardaroba.Quanti(reparto), prima = reparto == Capo.Arma ? (int)guardato * quanti : 0, righe = Mathf.CeilToInt((reparto == Capo.Arma ? quanti * Artista.Quante : quanti) / (float)PerRiga);
            Possesso mio = Armadio.Mio;
            for (int i = 0; i < quanti; i++)
            {
                int quale = i, n = prima + i;
                var b = elenco.Dentro(Pezzi.Bottone("", () => Prova(reparto, quale)), "guardaroba-pezzo");
                b.Dentro(new Image { image = figurine, uv = new Rect(n % PerRiga / (float)PerRiga, 1f - (n / PerRiga + 1f) / righe, 1f / PerRiga, 1f / righe), scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }, "guardaroba-figurina");
                b.Dentro(new Label(NomePezzo(reparto, i)) { pickingMode = PickingMode.Ignore }, "guardaroba-pezzo-nome");
                if (!mio.Ha(reparto, i, (int)guardato)) { b.AddToClassList("chiuso"); b.Dentro(new Label(InBreve(reparto, i)) { pickingMode = PickingMode.Ignore }, "guardaroba-prezzo"); }
                bottoniPezzi.Add(b);
            }

            Capo tinta = Guardaroba.TintaDi(reparto);
            Stile stile = Stili.Di(guardato, InUso(Posto.Aspetto));
            var sopra = foglio.Dentro(new VisualElement(), "guardaroba-riga");
            nomeTinta = sopra.Dentro(new Label(), "studio-nota");
            sopra.Dentro(Pezzi.Bottone("Usa questa tinta per tutto", TintaPerTutto), "studio-link");
            bottoniTinte.Clear();
            var tinte = foglio.Dentro(new VisualElement(), "guardaroba-tinte");
            for (int i = 0; i < Guardaroba.Quanti(tinta); i++)
            {
                int quale = i;
                var b = tinte.Dentro(Pezzi.Bottone("", () => Prova(tinta, quale)), "guardaroba-tinta");
                b.EnableInClassList("chiuso", !mio.Ha(tinta, i, (int)guardato));
                foreach (Color c in Tinte.Campioni(tinta, i, stile)) b.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "studio-colore").style.backgroundColor = c;
                bottoniTinte.Add(b);
            }

            var stato = foglio.Dentro(new VisualElement(), "guardaroba-riga");
            avvisoPezzi = stato.Dentro(new Label(), "studio-nota");
            avvisoPezzi.AddToClassList("guardaroba-avviso");
            prendi = Piccolo(stato, "", Prendi);
            var piede = foglio.Dentro(new VisualElement(), "guardaroba-piede");
            Grande(piede, "A caso", () => bozza = Guardaroba.ACaso(new System.Random()), chiaro: true);
            Grande(piede, "Come nasce", () => bozza = Guardaroba.DiPartenza(guardato), chiaro: true);
            disegnalo = Grande(piede, "Disegnalo", Conferma);
        }

        string NomePezzo(Capo c, int quale) => c == Capo.Arma ? Guardaroba.NomeArma(guardato, quale) : Guardaroba.ETinta(c) ? "la tinta " + Tinte.Vestiti[quale].nome : Guardaroba.Nome(c, quale);

        string InBreve(Capo c, int quale)
        {
            (Origine come, int quanto) = Sblocchi.Di(c, quale, (int)guardato);
            return come switch { Origine.Livello => $"Livello {quanto}", Origine.Medaglia => "Medaglia", _ => $"{quanto}" };
        }

        string ComeSiOttiene(Capo c, int quale)
        {
            (Origine come, int quanto) = Sblocchi.Di(c, quale, (int)guardato);
            return come switch { Origine.Livello => $"in regalo al livello artista {quanto}", Origine.Medaglia => $"con la medaglia \"{Medaglie.Trova(quanto).nome}\": {Medaglie.Trova(quanto).come.ToLowerInvariant()}", _ => $"{quanto} {Premi.Moneta}" };
        }

        void Sposta(int di)
        {
            int quante = System.Enum.GetValues(typeof(Sottoclasse)).Length;
            guardato = (Sottoclasse)(((int)guardato + di + quante) % quante);
        }

        void Prova(Capo capo, int quale) => bozza = bozza.Con(capo, quale);

        // La tinta del posto aperto passa a tutti i vestiti. Dal corpo o dal viso si usa quella del busto.
        void TintaPerTutto()
        {
            int tinta = bozza[System.Array.IndexOf(Guardaroba.Vestiti, reparto) >= 0 ? Guardaroba.TintaDi(reparto) : Capo.TintaArmatura];
            foreach (Capo c in Guardaroba.Vestiti) bozza = bozza.Con(Guardaroba.TintaDi(c), tinta);
        }

        /// <summary>Il pezzo o la tinta del reparto aperto che si sta provando e non si possiede. Prima il pezzo.</summary>
        (Capo capo, int quale)? DaPrendere()
        {
            Possesso mio = Armadio.Mio;
            foreach (Capo c in new[] { reparto, Guardaroba.TintaDi(reparto) }) if (!mio.Ha(c, bozza[c], (int)guardato)) return (c, bozza[c]);
            return null;
        }

        void Prendi() { if (DaPrendere() is var (capo, quale) && Io != null) Servizio.CompraPezzo(capo, quale, guardato); }

        void Conferma()
        {
            Armadio.Metti(guardato, bozza);
            if (Studio.Attuale == null) return;
            Studio.Attuale.Disegna(guardato, InUso(Posto.Aspetto), bozza);
        }

        static string NomeTinta(Capo tinta, int quale) => tinta switch
        {
            Capo.Pelle => "Colore della pelle", Capo.Iride => quale == 0 ? "Colore degli occhi: quello della sottoclasse" : "Colore degli occhi", Capo.TintaCapelli => quale == 0 ? "Colore dei capelli: quello della sottoclasse" : "Colore dei capelli",
            Capo.TintaSegno => quale == 0 ? "Tinta: la sua" : "Tinta: " + Tinte.Vestiti[quale].nome, _ => "Tinta: " + Tinte.Vestiti[quale].nome
        };

        void SeguiGuardaroba()
        {
            if (bozzaDi != guardato) return;
            if (Studio.Attuale != null && !Studio.Attuale.StaDisegnando) Studio.Attuale.Personalizza(guardato, InUso(Posto.Aspetto), bozza);
            Capo tinta = Guardaroba.TintaDi(reparto);
            for (int i = 0; i < bottoniPezzi.Count; i++) bottoniPezzi[i].EnableInClassList("scelto", i == bozza[reparto]);
            for (int i = 0; i < bottoniTinte.Count; i++) bottoniTinte[i].EnableInClassList("scelto", i == bozza[tinta]);
            nomeTinta.Scrivi(NomeTinta(tinta, bozza[tinta]));

            var manca = DaPrendere();
            bool siCompra = false;
            if (manca is var (capo, quale))
            {
                (Origine come, int quanto) = Sblocchi.Di(capo, quale, (int)guardato);
                siCompra = come == Origine.Gocce && Io != null;
                string nome = NomePezzo(capo, quale);
                avvisoPezzi.Scrivi($"<b>{char.ToUpper(nome[0])}{nome[1..]}</b>: {ComeSiOttiene(capo, quale)}.");
                if (siCompra) { prendi.Scrivi(Io.crediti >= quanto ? $"Prendi per {quanto}" : $"Mancano {quanto - Io.crediti}"); prendi.SetEnabled(Io.crediti >= quanto); }
            }
            else avvisoPezzi.Scrivi(Armadio.Mio.Tutto_(bozza, (int)guardato) ? "" : "Alcuni pezzi non sono ancora tuoi: li porti da solo contro il computer. Con altre persone si vedono quelli di partenza.");
            prendi.Mostra(siCompra);
            disegnalo.Scrivi(bozza.Equals(AbitoMio) ? "Ridisegnalo" : "Disegnalo");
        }

        // ---------- girare il manichino, saltare il disegno ----------

        /// <summary>Va chiamato a ogni fotogramma. Vero mentre il disegnatore lavora: allora non si vede nient'altro.</summary>
        bool SeguiIlDisegno()
        {
            Studio s = Studio.Attuale;
            if (presa == null)
            {
                presa = new VisualElement();
                presa.AddToClassList("guardaroba-presa");
                Insert(0, presa);
                SiGira(presa, gradi => { if (Studio.Attuale != null) Studio.Attuale.GiraManichino(gradi); });
                salta = this.Dentro(Pezzi.Bottone("Salta", () => { if (Studio.Attuale != null) Studio.Attuale.SaltaIlDisegno(); }), "menu-bottone");
                salta.AddToClassList("guardaroba-salta");
            }
            bool disegna = s != null && s.StaDisegnando, veste = aperta == Pagina.Guardaroba && !disegna;
            presa.Mostra(veste);
            salta.Mostra(disegna);
            colonna.Mostra(!disegna);
            if (s != null && !veste) s.LasciaManichino();
            return disegna;
        }

        // Trascinando sul personaggio lo si gira.
        static void SiGira(VisualElement e, System.Action<float> gira)
        {
            e.RegisterCallback<PointerDownEvent>(p => { if (p.button == 0) e.CapturePointer(p.pointerId); });
            e.RegisterCallback<PointerMoveEvent>(p => { if (e.HasPointerCapture(p.pointerId)) gira(-p.deltaPosition.x * 0.6f); });
            e.RegisterCallback<PointerUpEvent>(p => e.ReleasePointer(p.pointerId));
        }
    }
}
