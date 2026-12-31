using System;
using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// Il menu dello studio: a sinistra chi si è e dove si può andare, accanto la pagina aperta. Dietro si vede sempre la stanza.
    /// </summary>
    public partial class FoglioStudio : VisualElement
    {
        enum Pagina { Nessuna, Accesso, Partita, Amici, Medaglie, Negozio, Classifica, Conto, Personaggi, Codice, Recupero, Guardaroba }

        readonly VisualElement colonna, voci, foglio, avvisi;
        readonly Label chi, lega, artista, gocce, avviso;
        readonly Button accedi;
        readonly VisualElement punti, puntiPieni, esperienza, esperienzaPiena;
        readonly Dictionary<Pagina, Button> bottoni = new();
        readonly Action opzioni;

        Pagina aperta = Pagina.Accesso;
        string chiave = "";
        bool visto;
        /// <summary>L'amico da invitare appena la stanza è pronta.</summary>
        string daInvitare;

        static Anagrafe Servizio => Anagrafe.Attuale;
        static Anagrafe.Profilo Io => Anagrafe.Attuale != null ? Anagrafe.Attuale.Io : null;

        public FoglioStudio(Action opzioni)
        {
            this.opzioni = opzioni;
            AddToClassList("menu-foglio");
            colonna = this.Dentro(new VisualElement(), "studio-colonna");
            colonna.Dentro(new Label("Sumigassen"), "studio-titolo");

            var carta = colonna.Dentro(new Foglietto(31) { pickingMode = PickingMode.Position }, "studio-carta");
            chi = carta.Dentro(new Label(), "studio-chi");
            lega = carta.Dentro(new Label(), "studio-lega");
            punti = carta.Dentro(new VisualElement(), "studio-punti");
            puntiPieni = punti.Dentro(new VisualElement(), "studio-punti-pieni");
            artista = carta.Dentro(new Label(), "studio-lega");
            esperienza = carta.Dentro(new VisualElement(), "studio-punti");
            esperienzaPiena = esperienza.Dentro(new VisualElement(), "studio-punti-pieni");
            esperienzaPiena.AddToClassList("esperienza");
            gocce = carta.Dentro(new Label(), "studio-gocce");
            accedi = carta.Dentro(Pezzi.Bottone("", () => Apri(Io != null ? Pagina.Conto : Pagina.Accesso)), "studio-link");

            voci = colonna.Dentro(new VisualElement(), "studio-voci");
            Voce(Pagina.Partita, "Nuova partita").AddToClassList("prima");
            Voce(Pagina.Personaggi, "Personaggi");
            Voce(Pagina.Guardaroba, "Guardaroba");
            Voce(Pagina.Amici, "Amici");
            Voce(Pagina.Medaglie, "Medaglie");
            Voce(Pagina.Negozio, "Negozio");
            Voce(Pagina.Classifica, "Leghe");
            voci.Dentro(Pezzi.Bottone("Opzioni", opzioni), "studio-voce");
            voci.Dentro(Pezzi.Bottone("Esci dal gioco", Application.Quit), "studio-voce");

            foglio = this.Dentro(new Foglietto(12) { pickingMode = PickingMode.Position }, "studio-pagina");
            avvisi = this.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "studio-avvisi");
            avviso = this.Dentro(new Label { pickingMode = PickingMode.Ignore }, "studio-avviso");
        }

        Button Voce(Pagina dove, string nome)
        {
            var b = voci.Dentro(Pezzi.Bottone(nome, () => Apri(aperta == dove ? Pagina.Nessuna : dove)), "studio-voce");
            bottoni[dove] = b;
            return b;
        }

        void Apri(Pagina quale)
        {
            // Uscendo dal negozio la stanza torna com'è davvero.
            if (aperta is Pagina.Negozio or Pagina.Personaggi or Pagina.Guardaroba && quale != aperta) LasciaNegozio();
            aperta = quale;
            chiave = "";
        }

        /// <summary>Chiude la pagina aperta. Falso se non ce n'erano.</summary>
        public bool Indietro()
        {
            if (aperta is Pagina.Nessuna or Pagina.Accesso) return false;
            if (aperta == Pagina.Codice) return true;
            Apri(aperta == Pagina.Recupero ? Pagina.Accesso : Pagina.Nessuna);
            return true;
        }

        public void Aggiorna(AvvioSessione s)
        {
            // La prima volta si decide se far accedere o se il PC si ricorda già di chi gioca.
            if (!visto && Servizio != null && !Servizio.Ricorda)
            {
                visto = true;
                if (Io != null || AvvioSessione.Nome.Length > 0) Apri(Pagina.Nessuna);
            }
            // Il codice di recupero si vede una volta sola: finché non è copiato non si fa altro. Poi, se è un conto nuovo, si scelgono le prime due.
            if (Io != null && Servizio.CodiceNuovo.Length > 0) { if (aperta != Pagina.Codice) Apri(Pagina.Codice); }
            else if (Io != null && aperta is Pagina.Accesso or Pagina.Codice or Pagina.Recupero && Io != null) Apri(Io.DaIniziare ? Pagina.Personaggi : Pagina.Nessuna);
            if (Io == null && aperta is Pagina.Conto or Pagina.Amici or Pagina.Codice && Io == null) Apri(Pagina.Accesso);

            Carta();
            Arreda();
            foreach (var (dove, b) in bottoni) b.EnableInClassList("aperta", dove == aperta);
            int richieste = Servizio != null ? Servizio.Ultime.richieste.Length : 0;
            bottoni[Pagina.Amici].Scrivi(richieste > 0 ? $"Amici ({richieste})" : "Amici");

            bool collega = s.Stato == StatoSessione.Collegamento;
            colonna.SetEnabled(!collega);
            foglio.SetEnabled(!collega && (Servizio == null || !Servizio.Occupata));
            string testo = collega ? "Mi sto collegando..." : s.Avviso.Length > 0 ? s.Avviso : Servizio != null ? Servizio.Avviso : "";
            avviso.Scrivi(testo);
            avviso.Mostra(testo.Length > 0);

            bool disegna = SeguiIlDisegno();
            Avvisi(s);
            foglio.Mostra(aperta != Pagina.Nessuna && !disegna);
            // La pagina si rifà solo quando cambia qualcosa: altrimenti i campi si svuoterebbero mentre si scrive.
            string nuova = $"{aperta} {Io?.id} {ChiaveDi(aperta)}";
            if (nuova != chiave) { chiave = nuova; Riempi(); }
            if (aperta == Pagina.Negozio) SeguiNegozio();
            if (aperta == Pagina.Personaggi) SeguiPersonaggi();
            if (aperta == Pagina.Guardaroba) SeguiGuardaroba();
        }

        /// <summary>Va chiamato anche mentre si è in una stanza: l'invito parte quando c'è un codice da mandare.</summary>
        public void Fuori(AvvioSessione s)
        {
            if (daInvitare == null || s.Stato != StatoSessione.Dentro || s.Codice.Length == 0) return;
            Servizio.Invita(daInvitare);
            daInvitare = null;
        }

        string ChiaveDi(Pagina p) => p switch
        {
            Pagina.Amici => ChiaveAmici(),
            Pagina.Medaglie or Pagina.Classifica => $"{Io?.partite} {Io?.crediti} {primi?.posti.Length}",
            Pagina.Partita => $"{Servizio?.InCoda} {Io?.DaIniziare}",
            Pagina.Personaggi => $"{guardato} {string.Join(",", scelti)} {Io?.possedute} {Io?.crediti} {Io?.livello}",
            Pagina.Codice => Servizio.CodiceNuovo,
            Pagina.Guardaroba => $"{guardato} {reparto} {Io?.crediti} {Io?.pezzi.Length} {Io?.livello}",
            Pagina.Negozio => $"{posto} {provato} {Io?.crediti} {Io?.comprati.Length} {(Io != null ? string.Join(",", Io.indossa) : "")}",
            _ => ""
        };

        void Carta()
        {
            Anagrafe.Profilo io = Io;
            chi.Scrivi(io != null ? io.nome : AvvioSessione.Nome.Length > 0 ? AvvioSessione.Nome : "Senza nome");
            lega.Scrivi(io != null ? io.singolo.nome : "Giochi senza account");
            gocce.Scrivi(io != null ? $"<b>{io.crediti}</b> {Premi.Moneta}" : "");
            gocce.Mostra(io != null);
            bool conPunti = io != null && io.singolo.piazzato;
            punti.Mostra(conPunti);
            if (conPunti) puntiPieni.style.width = Length.Percent(Mathf.Clamp(Leghe.NellaDivisione(io.singolo.punti), 0, 100));
            artista.Mostra(io != null);
            esperienza.Mostra(io != null && io.livello < Artista.LivelloMassimo);
            if (io != null)
            {
                string titolo = Artista.Titolo(io.livello);
                artista.Scrivi(titolo.Length > 0 ? $"<b>{titolo}</b>" : $"Artista di livello <b>{io.livello}</b>");
                (int fatti, int servono) = Artista.NelLivello(io.esperienza);
                if (servono > 0) esperienzaPiena.style.width = Length.Percent(100f * fatti / servono);
            }
            accedi.Scrivi(io != null ? "Il tuo conto" : "Accedi o crea un account");
        }

        // ---------- costruire le pagine ----------

        void Riempi()
        {
            foglio.Clear();
            foglio.EnableInClassList("larga", aperta is Pagina.Medaglie or Pagina.Classifica);
            foglio.EnableInClassList("fitta", aperta is Pagina.Personaggi or Pagina.Guardaroba);
            switch (aperta)
            {
                case Pagina.Accesso: PaginaAccesso(); break;
                case Pagina.Partita: PaginaPartita(); break;
                case Pagina.Amici: PaginaAmici(); break;
                case Pagina.Medaglie: PaginaMedaglie(); break;
                case Pagina.Negozio: PaginaNegozio(); break;
                case Pagina.Classifica: PaginaClassifica(); break;
                case Pagina.Conto: PaginaConto(); break;
                case Pagina.Personaggi: PaginaPersonaggi(); break;
                case Pagina.Codice: PaginaCodice(); break;
                case Pagina.Guardaroba: PaginaGuardaroba(); break;
                case Pagina.Recupero: PaginaRecupero(); break;
            }
        }

        void Titolo(string testo, string sotto = "")
        {
            foglio.Dentro(new Label(testo), "studio-pagina-titolo");
            if (sotto.Length > 0) foglio.Dentro(new Label(sotto), "studio-nota");
        }

        static void Sezione(VisualElement dove, string testo) => dove.Dentro(new Label(testo), "studio-sezione");
        static void Nota(VisualElement dove, string testo) => dove.Dentro(new Label(testo), "studio-nota");

        static Button Grande(VisualElement dove, string testo, Action quando, bool chiaro = false)
        {
            var b = dove.Dentro(Pezzi.Bottone(testo, quando), "menu-bottone");
            if (chiaro) b.AddToClassList("chiaro");
            return b;
        }

        static Button Piccolo(VisualElement dove, string testo, Action quando, bool chiaro = false)
        {
            var b = Grande(dove, testo, quando, chiaro);
            b.AddToClassList("piccolo");
            return b;
        }

        static TextField Campo(VisualElement dove, string etichetta, int lungo, bool segreto = false, Action invio = null)
        {
            dove.Dentro(new Label(etichetta), "menu-etichetta");
            var c = dove.Dentro(new TextField { maxLength = lungo, isPasswordField = segreto }, "menu-campo");
            if (invio != null) c.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode is KeyCode.Return or KeyCode.KeypadEnter) invio(); }, TrickleDown.TrickleDown);
            return c;
        }

        // ---------- accesso e conto ----------

        void PaginaAccesso()
        {
            Titolo("Accedi", "Con un account tieni medaglie, gocce d'inchiostro, amici e lega, e li ritrovi su ogni PC.");
            TextField nome = null, parola = null;
            void Entra() => Servizio?.Accedi(nome.value, parola.value);
            nome = Campo(foglio, "Nome", 14, invio: Entra);
            nome.value = AvvioSessione.Nome;
            parola = Campo(foglio, "Parola d'ordine", 128, segreto: true, invio: Entra);
            Grande(foglio, "Entra", Entra);
            Grande(foglio, "Crea un account", () => Servizio?.Registra(nome.value, parola.value), chiaro: true);
            Nota(foglio, "La parola d'ordine ha almeno 8 caratteri. Alla creazione ricevi un codice per recuperarla.");
            foglio.Dentro(Pezzi.Bottone("Ho dimenticato la parola d'ordine", () => Apri(Pagina.Recupero)), "studio-link");
            Grande(foglio, "Gioca senza account", () => { if (AvvioSessione.Nome.Length == 0 && nome.value.Trim().Length > 0) AvvioSessione.Nome = nome.value; Apri(Pagina.Nessuna); }, chiaro: true).style.marginTop = 26;
        }

        void PaginaConto()
        {
            Titolo(Io.nome, $"{Io.partite} partite, {Io.vittorie} vinte. {Io.tornei} tornei, {Io.torneiVinti} vinti.");
            Grande(foglio, "Esci dal conto", () => Servizio.EsciDalConto());
            Sezione(foglio, "Codice di recupero");
            Nota(foglio, Io.haRecupero ? "Se hai perso il codice, qui ne fai uno nuovo. Quello vecchio non varrà più." : "Non hai ancora un codice: senza, una parola d'ordine dimenticata non si recupera.");
            TextField conferma = Campo(foglio, "Scrivi la parola d'ordine", 128, segreto: true);
            Grande(foglio, "Dammi un codice nuovo", () => { if (conferma.value.Length > 0) Servizio.ChiediCodice(conferma.value); }, chiaro: true);
            Sezione(foglio, "Cancellare l'account");
            Nota(foglio, "Spariscono per sempre nome, medaglie, gocce, amici e lega. Non si può tornare indietro.");
            TextField parola = Campo(foglio, "Scrivi la parola d'ordine per confermare", 128, segreto: true);
            Grande(foglio, "Cancella tutto", () => { if (parola.value.Length > 0) Servizio.Cancella(parola.value); }, chiaro: true);
        }

        // ---------- nuova partita ----------

        static readonly (Modo modo, string nome, string cerca)[] Modalita =
        {
            (Modo.Torneo, "Torneo da sedici", "un torneo da sedici"), (Modo.Duello, "Duello", "un duello"), (Modo.DueControDue, "2 contro 2", "una partita 2 contro 2"), (Modo.TreControTre, "3 contro 3", "una partita 3 contro 3")
        };

        void Vai(Action<AvvioSessione> mossa) { if (AvvioSessione.Attuale != null) mossa(AvvioSessione.Attuale); }

        void PaginaPartita()
        {
            Titolo("Nuova partita");
            if (Io == null)
            {
                TextField nome = Campo(foglio, "Come ti chiami", 14);
                nome.value = AvvioSessione.Nome;
                nome.RegisterValueChangedCallback(e => { if (e.newValue.Trim().Length > 0) AvvioSessione.Nome = e.newValue; });
            }
            Sezione(foglio, "Cerca avversari della tua lega");
            if (Io == null) Nota(foglio, "Serve un account.");
            else if (Io.DaIniziare) { Nota(foglio, "Prima scegli le tue prime due sottoclassi."); Grande(foglio, "Scegli", () => Apri(Pagina.Personaggi)); }
            else if (Servizio.InCoda != null) Nota(foglio, "Sei già in coda.");
            else
            {
                Quattro((m, n) => Servizio.Cerca(m));
                Nota(foglio, "Il torneo muove la tua lega. Se dopo un minuto manca qualcuno si parte lo stesso, con dei computer dichiarati.");
            }

            Sezione(foglio, "Apri una stanza per gli amici");
            Quattro((m, n) => Vai(s => s.Crea(m)));
            var riga = foglio.Dentro(new VisualElement(), "menu-riga");
            riga.style.marginTop = 8;
            TextField codice = null;
            void Entra() => Vai(s => s.EntraConCodice(codice.value));
            codice = riga.Dentro(new TextField { maxLength = 12 }, "menu-campo");
            codice.textEdition.placeholder = "Codice di un amico";
            codice.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode is KeyCode.Return or KeyCode.KeypadEnter) Entra(); }, TrickleDown.TrickleDown);
            Grande(riga, "Entra", Entra).AddToClassList("stretto");

            Sezione(foglio, "Da solo, con il computer");
            var soli = foglio.Dentro(new VisualElement(), "studio-griglia");
            Grande(soli, "1 contro 1", () => Vai(s => s.Ospita(Modo.Duello)), chiaro: true).AddToClassList("terzo");
            Grande(soli, "2 contro 2", () => Vai(s => s.OspitaConComputer(Modo.DueControDue)), chiaro: true).AddToClassList("terzo");
            Grande(soli, "3 contro 3", () => Vai(s => s.OspitaConComputer(Modo.TreControTre)), chiaro: true).AddToClassList("terzo");
            Nota(foglio, "In squadra il computer fa sia i compagni sia gli avversari. Con gli amici apri una stanza qui sopra: i posti che restano vuoti li prende lui.");
        }

        void Quattro(Action<Modo, string> quando)
        {
            var griglia = foglio.Dentro(new VisualElement(), "studio-griglia");
            foreach (var (modo, nome, _) in Modalita) Grande(griglia, nome, () => quando(modo, nome)).AddToClassList("meta");
        }

        // ---------- amici ----------

        static string ChiaveAmici()
        {
            if (Servizio == null) return "";
            string t = "";
            foreach (Anagrafe.Amico a in Servizio.Ultime.amici) t += a.id + a.inLinea + a.dove;
            foreach (Anagrafe.Chi r in Servizio.Ultime.richieste) t += r.id;
            return t;
        }

        void PaginaAmici()
        {
            Titolo("Amici");
            var riga = foglio.Dentro(new VisualElement(), "menu-riga");
            TextField nome = null;
            void Chiedi() { if (nome.value.Trim().Length > 0) { Servizio.ChiediAmicizia(nome.value); nome.value = ""; } }
            nome = riga.Dentro(new TextField { maxLength = 14 }, "menu-campo");
            nome.textEdition.placeholder = "Nome di chi vuoi aggiungere";
            nome.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode is KeyCode.Return or KeyCode.KeypadEnter) Chiedi(); }, TrickleDown.TrickleDown);
            Grande(riga, "Chiedi", Chiedi).AddToClassList("stretto");

            var elenco = foglio.Dentro(new ScrollView(), "studio-elenco");
            foreach (Anagrafe.Chi r in Servizio.Ultime.richieste)
            {
                string id = r.id;
                var x = Riga(elenco, r.nome, "vuole diventare tuo amico");
                Piccolo(x, "Accetta", () => Servizio.Accetta(id));
                Piccolo(x, "No", () => Servizio.Togli(id), chiaro: true);
            }
            var amici = new List<Anagrafe.Amico>(Servizio.Ultime.amici);
            amici.Sort((a, b) => a.inLinea != b.inLinea ? b.inLinea.CompareTo(a.inLinea) : string.Compare(a.nome, b.nome, StringComparison.CurrentCultureIgnoreCase));
            foreach (Anagrafe.Amico a in amici)
            {
                string id = a.id;
                var x = Riga(elenco, a.nome, $"{a.dove} · {a.lega}");
                x.EnableInClassList("spento", !a.inLinea);
                if (a.inLinea)
                {
                    Piccolo(x, "Sfida", () => Chiama(id, Modo.Duello));
                    Piccolo(x, "2 contro 2", () => Chiama(id, Modo.DueControDue));
                }
                Piccolo(x, "Togli", () => Servizio.Togli(id), chiaro: true);
            }
            if (amici.Count == 0) Nota(elenco, "Ancora nessuno. Scrivi qui sopra il nome di un amico: gli arriva una richiesta.");
        }

        void Chiama(string id, Modo modo)
        {
            daInvitare = id;
            Vai(s => s.Crea(modo));
        }

        static VisualElement Riga(VisualElement dove, string nome, string sotto)
        {
            var r = dove.Dentro(new VisualElement(), "studio-riga");
            var testi = r.Dentro(new VisualElement(), "studio-riga-testi");
            testi.Dentro(new Label(nome), "studio-riga-nome");
            testi.Dentro(new Label(sotto), "studio-riga-sotto");
            return r;
        }

        // ---------- medaglie ----------

        static readonly (Gruppo gruppo, string nome)[] Gruppi = { (Gruppo.Match, "Nel match"), (Gruppo.Squadra, "In squadra"), (Gruppo.Arena, "Nell'arena"), (Gruppo.Torneo, "Nel torneo"), (Gruppo.Sconfitta, "Anche quando va male"), (Gruppo.Segreta, "Segrete") };

        void PaginaMedaglie()
        {
            int prese = 0;
            foreach (Medaglia m in Medaglie.Tutte) if (Io != null && Io.Quante(m.id) > 0) prese++;
            Titolo("Medaglie", Io == null ? "Con un account l'album si riempie giocando." : $"Ne hai {prese} su {Medaglie.Tutte.Length}. Bronzo {Premi.Di(Livello.Bronzo)} gocce, argento {Premi.Di(Livello.Argento)}, oro {Premi.Di(Livello.Oro)}, leggendaria {Premi.Di(Livello.Leggendaria)}.");
            var elenco = foglio.Dentro(new ScrollView(), "studio-elenco");
            foreach (var (gruppo, nome) in Gruppi)
            {
                Sezione(elenco, nome);
                var griglia = elenco.Dentro(new VisualElement(), "studio-medaglie");
                foreach (Medaglia m in Medaglie.Tutte)
                {
                    if (m.gruppo != gruppo) continue;
                    int quante = Io?.Quante(m.id) ?? 0;
                    bool segreta = m.gruppo == Gruppo.Segreta && quante == 0;
                    var x = griglia.Dentro(new VisualElement(), "studio-medaglia");
                    x.EnableInClassList("spento", quante == 0);
                    x.Add(new Gettone(m, quante > 0, 54f));
                    var testi = x.Dentro(new VisualElement(), "studio-riga-testi");
                    testi.Dentro(new Label(segreta ? "Segreta" : quante > 1 ? $"{m.nome}  <b>x{quante}</b>" : m.nome), "studio-medaglia-nome");
                    testi.Dentro(new Label(segreta ? "Si scopre solo prendendola" : m.piuAvanti ? $"{m.come}. Arriverà più avanti" : m.come), "studio-medaglia-come");
                }
            }
        }

        // ---------- leghe ----------

        Anagrafe.Classifica primi;

        async void ChiediPrimi()
        {
            if (Io == null || primi != null) return;
            Anagrafe.Classifica c = await Servizio.Primi();
            primi = c ?? new Anagrafe.Classifica();
        }

        void PaginaClassifica()
        {
            Titolo("Leghe", "Sette leghe, da tre divisioni l'una fino al Capolavoro. Si sale e si scende con i tornei trovati in coda.");
            ChiediPrimi();
            var due = foglio.Dentro(new VisualElement(), "studio-due");
            var scala = due.Dentro(new VisualElement(), "studio-scala");
            for (int l = Leghe.Quante - 1; l >= 0; l--)
            {
                var g = scala.Dentro(new VisualElement(), "studio-gradino");
                g.style.width = Length.Percent(52f + (Leghe.Quante - 1 - l) * 8f);
                bool qui = Io != null && Io.singolo.piazzato && Io.singolo.lega == l;
                g.EnableInClassList("qui", qui);
                g.Dentro(new Label(Leghe.NomeLega(l)), "studio-gradino-nome");
                if (qui) g.Dentro(new Label($"Tu: {(l == Leghe.Capolavoro ? "" : Io.singolo.nome[(Leghe.NomeLega(l).Length + 1)..] + ", ")}{Leghe.NellaDivisione(Io.singolo.punti)} punti"), "studio-gradino-tu");
            }
            var destra = due.Dentro(new VisualElement(), "studio-primi");
            Sezione(destra, "Uno contro uno");
            Nota(destra, Io == null ? "Serve un account." : Io.singolo.piazzato ? Io.singolo.nome : $"{Io.singolo.nome}. Dopo {Leghe.Piazzamenti} tornei ricevi la tua lega.");
            Sezione(destra, "A squadre");
            Nota(destra, Io == null ? "Serve un account." : Io.squadre.nome);
            Sezione(destra, "I primi");
            if (primi == null || primi.posti.Length == 0) Nota(destra, Io == null ? "" : "Ancora nessuno ha finito i piazzamenti.");
            else for (int i = 0; i < Mathf.Min(8, primi.posti.Length); i++) Riga(destra, $"{i + 1}. {primi.posti[i].nome}", primi.posti[i].lega).EnableInClassList("mio", primi.posti[i].nome == Io?.nome);
        }

        // ---------- avvisi: coda, inviti, premi ----------

        string chiaveAvvisi = "";
        Label codaTempo, codaTesto;

        void Avvisi(AvvioSessione s)
        {
            if (Servizio == null) return;
            Modo? coda = Servizio.InCoda;
            Anagrafe.Premio premio = Servizio.Premi.Count > 0 ? Servizio.Premi[0] : null;
            string nuova = $"{coda} {premio?.GetHashCode()}";
            foreach (Anagrafe.Invito i in Servizio.Ultime.inviti) if (!rifiutati.Contains(i.da + i.codice)) nuova += i.da + i.codice;
            if (nuova != chiaveAvvisi)
            {
                chiaveAvvisi = nuova;
                avvisi.Clear();
                if (coda != null)
                {
                    var f = avvisi.Dentro(new Foglietto(5) { pickingMode = PickingMode.Position }, "studio-biglietto");
                    codaTesto = f.Dentro(new Label(), "studio-biglietto-testo");
                    codaTempo = f.Dentro(new Label(), "studio-biglietto-tempo");
                    Piccolo(f, "Lascia la coda", () => Servizio.LasciaLaCoda(), chiaro: true);
                }
                foreach (Anagrafe.Invito i in Servizio.Ultime.inviti)
                {
                    if (rifiutati.Contains(i.da + i.codice)) continue;
                    string quale = i.da + i.codice, codice = i.codice;
                    var f = avvisi.Dentro(new Foglietto(6) { pickingMode = PickingMode.Position }, "studio-biglietto");
                    f.Dentro(new Label($"{i.nome} ti invita"), "studio-biglietto-testo");
                    Piccolo(f, "Entra", () => { rifiutati.Add(quale); Servizio.LasciaLaCoda(); Vai(x => x.EntraConCodice(codice)); });
                    Piccolo(f, "No", () => rifiutati.Add(quale), chiaro: true);
                }
                if (premio != null)
                {
                    var f = avvisi.Dentro(new Foglietto(7) { pickingMode = PickingMode.Position }, "studio-biglietto");
                    f.AddToClassList("alto");
                    f.Add(new RigaPremi(premio));
                    Piccolo(f, "Bene", () => Servizio.Premi.RemoveAt(0));
                }
            }
            if (coda == null || codaTempo == null) return;
            Anagrafe.StatoCoda c = Servizio.Ultime.coda;
            int secondi = Mathf.FloorToInt(Time.unscaledTime - Servizio.InCodaDa);
            codaTempo.Scrivi($"{secondi / 60}:{secondi % 60:00}");
            string cerca = Array.Find(Modalita, m => m.modo == coda).cerca;
            codaTesto.Scrivi($"Cerco {cerca}" + (c != null && c.posti > 0 ? $"\nIn coda: {c.insieme}, ne servono {c.posti}" : ""));
        }

        readonly HashSet<string> rifiutati = new();
    }
}
