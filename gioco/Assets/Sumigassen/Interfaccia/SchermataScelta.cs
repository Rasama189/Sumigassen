using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// Prima di ogni duello: si sceglie la sottoclasse, sei spell e un'ultimate tra tutte e dodici, e il tasto di ognuna.
    /// Qui si prepara solo una richiesta: è il server a controllarla e a far cominciare il duello.
    /// </summary>
    [NoAutoStaticsCleanup]
    [DefaultExecutionOrder(-30)]
    [RequireComponent(typeof(UIDocument))]
    public class SchermataScelta : MonoBehaviour
    {
        int tastiLetti;
        static string TastoDi(int posto) => Tasti.Nome(Tasti.Spell[posto - 1]);

        [SerializeField] StyleSheet stileComune;
        [SerializeField] StyleSheet stile;
        [SerializeField] Ritratto ritratto;

        const float Larghezza = 1920f, Altezza = 1080f;

        VisualElement schermo, foglio, fascia, griglia, ultimate, corpo, scelteASinistra;
        Label nome, ruolo, conto, tempo, titoloDettagli, testoDettagli, avversario, titoloAvversario;
        Button pronto, computer, cambiaSquadra;
        bool inSquadra;
        readonly List<CartaSpell> carte = new();
        readonly List<(Sottoclasse chi, Button bottone)> personaggi = new();
        readonly Slot[] posti = new Slot[SetSpell.Posti];

        PersonaggioInRete io;
        Scelta scelta;
        Spell sottoMouse;
        int postoAttivo;
        string avviso = "", titoloAvviso = "";
        float avvisoFino;
        /// <summary>Vero dopo Pronto, mentre l'avversario sceglie ancora: non si tocca nulla finché non si torna indietro.</summary>
        bool aperta, aspetta;
        VisualElement gruppi, sezioneAvversario;
        /// <summary>La sottoclasse che si vorrebbe usare, anche se ora il server non la concede.</summary>
        Sottoclasse voluta;
        int permessiVisti = -1;

        // ---------- le regole del torneo, quando se ne gioca uno ----------

        static TorneoInRete Torneo => TorneoInRete.Attuale;
        /// <summary>Il turno per cui si sta scegliendo, contato come crescita del personaggio.</summary>
        static int Turno => Torneo.Fase == FaseTorneo.Scelta ? 1 : Torneo.Crescita(Mathf.Min(Tabellone.Turni, Torneo.Stato.turno + 1));
        Cammino Cammino => RegoleTorneo.Ripulisci(io.CamminoScelto, io.CamminoConfermato, Turno);
        bool VintoBene => (Torneo.Stato.vintoBene >> Mathf.Max(0, Torneo.PostoDi(io)) & 1) != 0;
        int Concesse => Torneo == null || io == null ? Scelta.Normali : RegoleTorneo.NormaliConcesse(Turno, Cammino);
        bool SiPuo(Spell s) => Torneo == null || io == null || RegoleTorneo.Disponibile(s, Turno, Cammino, VintoBene);

        void OnEnable()
        {
            VisualElement radice = GetComponent<UIDocument>().rootVisualElement;
            radice.Clear();
            radice.styleSheets.Add(stileComune);
            radice.styleSheets.Add(stile);
            radice.pickingMode = PickingMode.Ignore;
            schermo = Dentro(radice, new VisualElement(), "scelta");
            // Il foglio misura sempre 1920 per 1080 e si rimpicciolisce tutto insieme: così niente si accavalla, con qualsiasi finestra.
            foglio = Dentro(schermo, new VisualElement { pickingMode = PickingMode.Ignore }, "scelta-foglio");
            schermo.RegisterCallback<GeometryChangedEvent>(_ => Adatta());
            fascia = Dentro(foglio, new VisualElement { pickingMode = PickingMode.Ignore }, "scelta-fascia");
            fascia.generateVisualContent += DisegnaFascia;
            Dentro(foglio, new Image { image = ritratto.Immagine, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }, "scelta-figura");

            corpo = Dentro(foglio, new VisualElement { pickingMode = PickingMode.Ignore }, "scelta-corpo");
            CostruisciSinistra();
            CostruisciTitolo();
            CostruisciDestra();
            schermo.style.display = DisplayStyle.None;
        }

        void OnDisable()
        {
            if (io != null) io.ComandiSospesi = false;
        }

        void Adatta()
        {
            float w = schermo.layout.width, h = schermo.layout.height;
            if (!(w > 1f) || !(h > 1f)) return;
            float scala = Mathf.Min(w / Larghezza, h / Altezza);
            foglio.style.scale = new Scale(new Vector3(scala, scala, 1f));
            foglio.style.left = (w - Larghezza) / 2f;
            foglio.style.top = (h - Altezza) / 2f;
        }

        static T Dentro<T>(VisualElement padre, T figlio, string classe) where T : VisualElement
        {
            figlio.AddToClassList(classe);
            padre.Add(figlio);
            return figlio;
        }

        static Button Bottone(string testo, System.Action quando)
        {
            var b = new Button(quando) { text = testo };
            b.ClearClassList();
            return b;
        }

        static void Mostra(VisualElement e, bool si) => e.style.display = si ? DisplayStyle.Flex : DisplayStyle.None;

        void DisegnaFascia(MeshGenerationContext c)
        {
            // Esce di 400 punti sopra e sotto il foglio, per riempire anche le finestre più alte di 16:9.
            const float Fuori = 400f, h = Altezza;
            Painter2D p = c.painter2D;
            p.BeginPath();
            Vector2 Punto(float sopra, float sotto, float y) => new(Mathf.LerpUnclamped(sopra, sotto, y / h), y + Fuori);
            p.MoveTo(Punto(150, 0, -Fuori));
            p.LineTo(Punto(560, 450, -Fuori));
            p.LineTo(Punto(560, 450, h + Fuori));
            p.LineTo(Punto(150, 0, h + Fuori));
            p.ClosePath();
            p.fillColor = Tavolozza.Di(Schede.ElementoDi(scelta.sottoclasse));
            p.Fill();
            // Una pennellata ai piedi della figura.
            p.BeginPath();
            p.MoveTo(new Vector2(70, h - 62 + Fuori));
            p.QuadraticCurveTo(new Vector2(230, h - 96 + Fuori), new Vector2(420, h - 70 + Fuori));
            p.strokeColor = Tavolozza.China;
            p.lineWidth = 13f;
            p.lineCap = LineCap.Round;
            p.Stroke();
        }

        // ---------- costruzione ----------

        void CostruisciSinistra()
        {
            var colonna = Dentro(corpo, new VisualElement { pickingMode = PickingMode.Ignore }, "scelta-sinistra");
            Dentro(colonna, new Label("Scegli chi disegnare"), "scelta-titolo");
            scelteASinistra = Dentro(colonna, new VisualElement { pickingMode = PickingMode.Ignore }, "scelte");
            // Una riga per elemento: il colore e l'icona dicono a chi appartengono le tre sottoclassi.
            foreach (Elemento e in System.Enum.GetValues(typeof(Elemento)))
            {
                var riga6 = Dentro(scelteASinistra, new VisualElement { pickingMode = PickingMode.Ignore }, "elemento");
                var icona = Dentro(riga6, new VisualElement { pickingMode = PickingMode.Ignore }, "elemento-icona");
                icona.generateVisualContent += c => Icone.Disegna(c.painter2D, Icone.Di(e), new Rect(0, 0, icona.layout.width, icona.layout.height), Tavolozza.Di(e));
                foreach (Sottoclasse s in System.Enum.GetValues(typeof(Sottoclasse)))
                {
                    if (Schede.ElementoDi(s) != e) continue;
                    Sottoclasse chi = s;
                    Button b = Dentro(riga6, Bottone(Schede.NomeDi(chi), () => { voluta = chi; Cambia(OpzioniGioco.SceltaDi(chi)); }), "carta");
                    b.AddToClassList("personaggio");
                    personaggi.Add((chi, b));
                }
            }

            gruppi = Dentro(scelteASinistra, new VisualElement { pickingMode = PickingMode.Ignore }, "gruppi");
            Dentro(gruppi, new Label("Parti da un gruppo pronto"), "scelta-sezione");
            var riga = Dentro(gruppi, new VisualElement { pickingMode = PickingMode.Ignore }, "riga");
            Dentro(riga, Bottone("Di base", () => Cambia(new Scelta(scelta.sottoclasse, Schede.SetIniziale(scelta.sottoclasse)))), "piccolo-bottone");
            Dentro(riga, Bottone("Avanzato", () => Cambia(new Scelta(scelta.sottoclasse, Schede.SetAvanzato(scelta.sottoclasse)))), "piccolo-bottone");
            Dentro(riga, Bottone("Svuota", () => Cambia(new Scelta(scelta.sottoclasse, default))), "piccolo-bottone");

            Dentro(colonna, new VisualElement { pickingMode = PickingMode.Ignore }, "spinge");
            sezioneAvversario = Dentro(colonna, new VisualElement { pickingMode = PickingMode.Ignore }, "gruppi");
            titoloAvversario = Dentro(sezioneAvversario, new Label(), "scelta-sezione");
            avversario = Dentro(sezioneAvversario, new Label(), "scelta-avversario");
            computer = Dentro(sezioneAvversario, Bottone("", () => AvvioSessione.Attuale.Ordina(inSquadra ? Ordine.CominciaSquadre : Ordine.Computer)), "piccolo-bottone");
            cambiaSquadra = Dentro(sezioneAvversario, Bottone("Passa all'altra squadra", () => AvvioSessione.Attuale.Ordina(Ordine.CambiaSquadra)), "piccolo-bottone");
        }

        void CostruisciTitolo()
        {
            var centro = Dentro(corpo, new VisualElement { pickingMode = PickingMode.Ignore }, "scelta-centro");
            nome = Dentro(centro, new Label(), "scelta-nome");
            ruolo = Dentro(centro, new Label(), "scelta-ruolo");
        }

        void CostruisciDestra()
        {
            var colonna = Dentro(corpo, new VisualElement { pickingMode = PickingMode.Ignore }, "scelta-destra");
            var testa = Dentro(colonna, new VisualElement { pickingMode = PickingMode.Ignore }, "riga");
            testa.AddToClassList("tra");
            conto = Dentro(testa, new Label(), "scelta-conto");
            tempo = Dentro(testa, new Label(), "scelta-tempo");
            griglia = Dentro(colonna, new VisualElement { pickingMode = PickingMode.Ignore }, "scelta-griglia");
            Dentro(colonna, new Label("Ultimate, una sola"), "scelta-sezione");
            ultimate = Dentro(colonna, new VisualElement { pickingMode = PickingMode.Ignore }, "scelta-griglia");

            var dettagli = Dentro(colonna, new Foglietto(21), "scelta-dettagli");
            titoloDettagli = Dentro(dettagli, new Label(), "dettagli-titolo");
            testoDettagli = Dentro(dettagli, new Label(), "dettagli-testo");

            var piede = Dentro(colonna, new VisualElement { pickingMode = PickingMode.Ignore }, "scelta-piede");
            for (int i = 0; i < SetSpell.Posti; i++)
            {
                int posto = i + 1;
                bool grande = posto == SetSpell.Posti;
                Slot s = Dentro(piede, new Slot(TastoDi(posto), grande ? "grande" : "normale", grande) { pickingMode = PickingMode.Position }, "scelta-slot");
                s.RegisterCallback<PointerDownEvent>(e => { if (e.button == 1) Cambia(scelta.Togli(scelta.set[posto])); else ToccaPosto(posto); });
                s.RegisterCallback<PointerEnterEvent>(_ => sottoMouse = Schede.Trova(scelta.set[posto]));
                s.RegisterCallback<PointerLeaveEvent>(_ => sottoMouse = null);
                posti[i] = s;
            }
            Dentro(piede, new VisualElement { pickingMode = PickingMode.Ignore }, "spinge");
            pronto = Dentro(piede, Bottone("Pronto", Conferma), "pronto");
        }

        void RiempiCarte()
        {
            griglia.Clear();
            ultimate.Clear();
            carte.Clear();
            sottoMouse = null;
            foreach (Spell s in Schede.Di(scelta.sottoclasse))
            {
                var carta = new CartaSpell(s);
                carta.clicked += () => Tocca(s);
                carta.RegisterCallback<PointerEnterEvent>(_ => sottoMouse = s);
                carta.RegisterCallback<PointerLeaveEvent>(_ => { if (sottoMouse == s) sottoMouse = null; });
                carta.RegisterCallback<FocusInEvent>(_ => sottoMouse = s);
                (s.Ultimate ? ultimate : griglia).Add(carta);
                carte.Add(carta);
            }
        }

        // ---------- mosse del giocatore ----------

        void Tocca(Spell s)
        {
            if (!SiPuo(s)) { Avvisa(s.superiore ? $"L'ultimate superiore si prende in anticipo prima {(Torneo.ASquadre ? "della semifinale" : "dei quarti")}, oppure come potenziamento prima della finale." : $"{s.nome} si può prendere {Tabellone.DalTurno(s.turno, Torneo.ASquadre).ToLowerInvariant()}."); return; }
            if (!s.Ultimate && scelta.PostoDi(s.id) == 0 && scelta.QuanteNormali >= Concesse && (postoAttivo == 0 || scelta.set[postoAttivo] == 0)) { Avvisa($"Per questo turno puoi portarne {Concesse}: togline una per cambiarla."); return; }
            if (postoAttivo != 0 && !s.Ultimate) { Cambia(scelta.Metti(s.id, postoAttivo)); return; }
            Scelta nuova = scelta.Commuta(s.id);
            if (nuova.Equals(scelta)) Avvisa("Hai già sei spell: togline una, oppure clicca prima il tasto a cui assegnarla.");
            else Cambia(nuova);
        }

        void ToccaPosto(int posto)
        {
            if (aspetta || posto > Scelta.Normali) return;
            if (postoAttivo == 0) postoAttivo = posto;
            else if (postoAttivo == posto) postoAttivo = 0;
            else { Cambia(scelta.Scambia(postoAttivo, posto)); return; }
            Aggiorna();
        }

        void Cambia(Scelta nuova, bool salva = true)
        {
            if (aspetta) return;
            bool altroPersonaggio = nuova.sottoclasse != scelta.sottoclasse || carte.Count == 0;
            scelta = nuova;
            postoAttivo = 0;
            avvisoFino = 0f;
            // Le scelte del torneo non toccano il set salvato per i duelli.
            if (salva && Torneo == null) OpzioniGioco.UltimaScelta = scelta;
            if (io != null) io.Scelta = scelta;
            if (altroPersonaggio)
            {
                RiempiCarte();
                ritratto.Mostra(scelta.sottoclasse, Anagrafe.Attuale?.Io?.InUso(Posto.Aspetto) ?? 0);
                fascia.MarkDirtyRepaint();
            }
            Aggiorna();
        }

        void Conferma()
        {
            if (io != null && Torneo != null)
            {
                io.ProntoPer = Torneo.Stato.scelta;
                Menu.SceglieSpell = false;
                return;
            }
            if (io == null || IncontroInRete.Attuale == null) return;
            bool giaPronto = io.ProntoPer == IncontroInRete.Attuale.Stato.scelta;
            io.ProntoPer = giaPronto || !scelta.Completa || !Concesso ? 0 : IncontroInRete.Attuale.Stato.scelta;
        }

        void Avvisa(string testo, string titolo = "Non c'è più posto", float secondi = 3f)
        {
            avviso = testo;
            titoloAvviso = titolo;
            avvisoFino = Time.unscaledTime + secondi;
        }

        // All'apertura: al primo turno si parte dall'ultimo personaggio usato, poi da ciò che si portava.
        void PreparaPerIlTorneo()
        {
            Sottoclasse chi = Turno == 1 ? (io.ProntoPer == Torneo.Stato.scelta ? scelta.sottoclasse : OpzioniGioco.UltimaScelta.sottoclasse) : io.Sottoclasse;
            Scelta tenuta = io.Scelta.sottoclasse == chi && io.Scelta.QuanteNormali > 0 ? io.Scelta : new Scelta(chi, default);
            for (int posto = 1; posto <= SetSpell.Posti; posto++) { Spell s = Schede.Trova(tenuta.set[posto]); if (s != null && !SiPuo(s)) tenuta = tenuta.Togli(s.id); }
            for (int posto = Scelta.Normali; posto >= 1 && tenuta.QuanteNormali > Concesse; posto--) if (tenuta.set[posto] != 0) tenuta = tenuta.Togli(tenuta.set[posto]);
            if (tenuta.set.s7 == 0) foreach (Spell s in Schede.Di(chi)) if (s.Ultimate && SiPuo(s)) tenuta = tenuta.PostoDi(s.id) == 0 ? tenuta.Commuta(s.id) : tenuta;
            Cambia(tenuta);
        }

        // Con il mouse su una spell, il suo nuovo tasto si sceglie premendolo.
        void Tastiera()
        {
            if (sottoMouse == null || sottoMouse.Ultimate) return;
            for (int i = 0; i < Scelta.Normali; i++)
                if (Tasti.Azione(Tasti.Spell[i]).WasPressedThisFrame())
                {
                    Scelta nuova = scelta.Metti(sottoMouse.id, i + 1);
                    if (SiPuo(sottoMouse) && nuova.QuanteNormali <= Concesse) Cambia(nuova);
                    return;
                }
        }

        // ---------- aggiornamento ----------

        void Update()
        {
            IncontroInRete incontro = IncontroInRete.Attuale;
            if (io != PersonaggioInRete.Locale)
            {
                io = PersonaggioInRete.Locale;
                // Dopo un rientro si riparte da ciò che si era già scelto.
                permessiVisti = -1;
                if (io != null) Cambia(io.Scelta.QuanteNormali > 0 ? io.Scelta : Torneo != null ? new Scelta(OpzioniGioco.UltimaScelta.sottoclasse, default) : OpzioniGioco.UltimaScelta, salva: false);
                voluta = scelta.sottoclasse;
            }
            if (io != null && io.Permessi != 0 && io.Permessi != permessiVisti && !aspetta) SeguiPermessi();

            bool confermato = io != null && incontro != null && io.ProntoPer == incontro.Stato.scelta;
            bool apri = io != null && io.Bot == null && incontro != null && incontro.Stato.scelta > 0
                && (incontro.Fase == Fase.Scelta || incontro.Fase == Fase.Attesa && !confermato);
            if (Torneo != null) apri = io != null && Menu.SceglieSpell;
            if (io != null) io.ComandiSospesi = apri || Menu.Aperto;
            if (apri != aperta) ApriOChiudi(apri);
            if (!aperta) return;

            aspetta = Torneo == null && confermato && incontro.Fase == Fase.Scelta;
            if (tastiLetti != Tasti.Versione) { tastiLetti = Tasti.Versione; Aggiorna(); }
            if (!aspetta && !Menu.Aperto) Tastiera();
            scelteASinistra.SetEnabled(!aspetta);
            griglia.SetEnabled(!aspetta);
            ultimate.SetEnabled(!aspetta);
            if (Torneo != null) AggiornaPerIlTorneo(); else AggiornaIncontro(incontro);
            AggiornaDettagli();
        }

        bool Concesso => io == null || Torneo != null && Turno > 1 || io.Puo(scelta.sottoclasse);

        // I permessi cambiano quando il server riconosce il conto o quando entra un'altra persona: si passa a una sottoclasse propria, e si torna a quella voluta appena si può.
        void SeguiPermessi()
        {
            permessiVisti = io.Permessi;
            if (Torneo != null && Turno > 1) return;
            var buona = (Sottoclasse)Artista.Concessa(io.Permessi, (int)voluta);
            if (buona != scelta.sottoclasse) Cambia(OpzioniGioco.SceltaDi(buona), salva: false); else Aggiorna();
            if (buona != voluta && !(Anagrafe.Attuale?.Io is { } mio && mio.Ha(voluta))) Avvisa($"{Schede.NomeDi(voluta)} non è ancora tua. Con altre persone si usano solo le proprie sottoclassi.", "Cambio di personaggio", 8f);
        }

        // Cosa serve per avere una sottoclasse che ora non si può usare.
        static string ComeSiPrende(Sottoclasse s) => Anagrafe.Attuale?.Io is not { } mio ? "Serve un account" : mio.livello < Artista.LivelloDi((int)s) ? $"Livello {Artista.LivelloDi((int)s)}" : $"{Artista.PrezzoDi((int)s)} gocce";

        void ApriOChiudi(bool apri)
        {
            aperta = apri;
            aspetta = false;
            Mostra(schermo, apri);
            postoAttivo = 0;
            sottoMouse = null;
            if (apri && Torneo != null) PreparaPerIlTorneo();
            if (apri) { ritratto.Mostra(scelta.sottoclasse, Anagrafe.Attuale?.Io?.InUso(Posto.Aspetto) ?? 0); Aggiorna(); }
            else { ritratto.Spegni(); PlayerPrefs.Save(); }
        }

        // Ciò che cambia solo quando cambia la scelta.
        void Aggiorna()
        {
            nome.text = Schede.NomeDi(scelta.sottoclasse);
            nome.EnableInClassList("lungo", nome.text.Length > 11);
            bool inProva = io != null && io.Puo(scelta.sottoclasse) && Anagrafe.Attuale?.Io is { } mio && !mio.Ha(scelta.sottoclasse);
            ruolo.text = Schede.RuoloDi(scelta.sottoclasse) + (inProva ? "\nIn prova: niente premi." : !Concesso ? $"\nBloccata. {ComeSiPrende(scelta.sottoclasse)}." : "");
            conto.text = $"{scelta.QuanteNormali} di {Concesse} spell" + (scelta.set.s7 != 0 ? " + ultimate" : ", manca l'ultimate");
            foreach (CartaSpell c in carte)
            {
                int posto = scelta.PostoDi(c.spell.id);
                c.Imposta(posto == 0 ? "" : TastoDi(posto));
                c.Blocca(SiPuo(c.spell) ? "" : c.spell.superiore ? "Potenziamento finale, o in anticipo" : Tabellone.DalTurno(c.spell.turno, Torneo != null && Torneo.ASquadre));
            }
            foreach (var (chi, b) in personaggi)
            {
                b.EnableInClassList("presa", chi == scelta.sottoclasse);
                b.SetEnabled(Torneo == null || io == null || Turno == 1 || chi == scelta.sottoclasse);
                bool chiusa = io != null && io.Permessi != 0 && !io.Puo(chi) && (Torneo == null || Turno == 1);
                b.EnableInClassList("chiusa", chiusa);
                b.Scrivi(chiusa ? $"{Schede.NomeDi(chi)}\n<size=14>{ComeSiPrende(chi)}</size>" : Schede.NomeDi(chi));
            }
            Color colore = Tavolozza.Di(Schede.ElementoDi(scelta.sottoclasse));
            for (int i = 0; i < posti.Length; i++)
            {
                Spell s = Schede.Trova(scelta.set[i + 1]);
                posti[i].ImpostaTasto(TastoDi(i + 1));
                posti[i].ImpostaLancio(s);
                posti[i].Imposta(s != null ? Icone.Di(s) : Icone.Vuoto, s != null ? colore : Tavolozza.Grigio, 0f, 0f, "", false, postoAttivo == i + 1);
            }
        }

        void AggiornaPerIlTorneo()
        {
            inSquadra = Torneo.ASquadre;
            Mostra(sezioneAvversario, inSquadra);
            Mostra(computer, false);
            Mostra(cambiaSquadra, false);
            Mostra(gruppi, false);
            if (inSquadra) Scrivi(titoloAvversario, "La tua squadra");
            if (inSquadra) Scrivi(avversario, string.Join("", Torneo.Linea(Torneo.LineaDi(io)).ConvertAll(p => p.Nome + (p == io ? " (tu)" : Turno > 1 ? " · " + Schede.NomeDi(p.Sottoclasse) : "") + "\n")).TrimEnd());
            int secondi = Mathf.CeilToInt(Tempo.Mancano(Torneo.Stato.fine, AnimaFigura.OraDi(io)));
            bool conTempo = Torneo.Stato.fine != 0;
            Scrivi(tempo, conTempo ? $"{secondi / 60}:{secondi % 60:00}" : "");
            tempo.EnableInClassList("fretta", conTempo && secondi <= 10);
            Scrivi(pronto, Turno == 1 ? "Pronto" : "Fatto");
            pronto.SetEnabled(scelta.QuanteNormali == Concesse && scelta.set.s7 != 0 && Concesso);
        }

        void AggiornaIncontro(IncontroInRete incontro)
        {
            Mostra(sezioneAvversario, true);
            Mostra(gruppi, true);
            inSquadra = incontro.ASquadre;
            Mostra(cambiaSquadra, inSquadra);
            Scrivi(titoloAvversario, inSquadra ? "Le squadre" : "Avversario");
            if (inSquadra) { AggiornaSquadre(incontro); return; }
            PersonaggioInRete altro = null;
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (io.Contro(p)) altro = p;
            bool colComputer = altro != null && altro.Proprietario == Stanza.Computer;

            Scrivi(avversario, altro == null ? (AvvioSessione.Attuale.Codice.Length > 0 ? "Codice da dare a un amico: " + CodiceStanza.Mostra(AvvioSessione.Attuale.Codice) + "\nIntanto puoi allenarti da solo." : "Nessuno. Puoi allenarti da solo finché non arriva.") : colComputer ? "Il computer è pronto." : altro.Pronto ? altro.Nome + " è pronto." : altro.Nome + " sta scegliendo.");
            Mostra(computer, (altro == null || colComputer));
            Scrivi(computer, colComputer ? "Manda via il computer" : "Sfida il computer");

            bool conTempo = incontro.Fase == Fase.Scelta;
            int secondi = conTempo ? Mathf.CeilToInt(Tempo.Mancano(incontro.Stato.fine, AnimaFigura.OraDi(io))) : 0;
            Scrivi(tempo, conTempo ? $"{secondi / 60}:{secondi % 60:00}" : "");
            tempo.EnableInClassList("fretta", conTempo && secondi <= 10);

            Scrivi(pronto, aspetta ? "Cambia" : altro == null ? "Allenati" : "Pronto");
            pronto.SetEnabled(scelta.Completa && Concesso || aspetta);
        }

        // Chi c'è e da che parte sta. Chi ha aperto la stanza decide quando i posti vuoti vanno al computer.
        void AggiornaSquadre(IncontroInRete incontro)
        {
            int posti = incontro.Stato.taglia * 2, dentro = 0;
            string noi = "", loro = "";
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
            {
                if (p.Incontro != incontro.Stato.numero) continue;
                dentro++;
                string riga = "\n   " + p.Nome + (p == io ? " (tu)" : p.Pronto && incontro.Fase == Fase.Scelta ? " · pronto" : "");
                if (p.Squadra == io.Squadra) noi += riga; else loro += riga;
            }
            bool pieni = dentro >= posti;
            string codice = AvvioSessione.Attuale.Codice;
            Scrivi(avversario, $"La tua squadra:{noi}\nGli altri:{(loro.Length > 0 ? loro : " ancora nessuno")}" + (pieni || codice.Length == 0 ? "" : "\nCodice per gli amici: " + CodiceStanza.Mostra(codice)));
            Mostra(computer, !pieni);
            Scrivi(computer, posti - dentro == 1 ? "Comincia con 1 computer" : $"Comincia con {posti - dentro} computer");

            bool conTempo = incontro.Fase == Fase.Scelta;
            int secondi = conTempo ? Mathf.CeilToInt(Tempo.Mancano(incontro.Stato.fine, AnimaFigura.OraDi(io))) : 0;
            Scrivi(tempo, conTempo ? $"{secondi / 60}:{secondi % 60:00}" : "");
            tempo.EnableInClassList("fretta", conTempo && secondi <= 10);
            Scrivi(pronto, aspetta ? "Cambia" : pieni ? "Pronto" : "Allenati");
            pronto.SetEnabled(scelta.Completa && Concesso || aspetta);
        }

        static void Scrivi(TextElement dove, string testo)
        {
            if (dove.text != testo) dove.text = testo;
        }

        void AggiornaDettagli()
        {
            titoloDettagli.EnableInClassList("attesa", aspetta);
            if (aspetta)
            {
                Scrivi(titoloDettagli, inSquadra ? "Aspettiamo gli altri" : "Aspettiamo l'avversario");
                Scrivi(testoDettagli, inSquadra ? "La partita comincia appena tutti sono pronti, o quando scade il tempo. Se ci hai ripensato, premi Cambia." : "Il duello comincia appena è pronto, o quando scade il tempo. Se ci hai ripensato, premi Cambia.");
                return;
            }
            if (Time.unscaledTime < avvisoFino) { Scrivi(titoloDettagli, titoloAvviso); Scrivi(testoDettagli, avviso); return; }
            Spell s = sottoMouse;
            if (postoAttivo != 0 && s == null)
            {
                Scrivi(titoloDettagli, "Tasto " + TastoDi(postoAttivo));
                Scrivi(testoDettagli, "Clicca la spell da metterci, oppure un altro tasto per scambiarli.");
                return;
            }
            if (s == null)
            {
                Scrivi(titoloDettagli, "Come si sceglie");
                Scrivi(testoDettagli, "Clicca una spell per prenderla o rimetterla giù. Con il mouse su una spell, premi il tasto con cui la vuoi lanciare.");
                return;
            }
            Scrivi(titoloDettagli, s.nome);
            string combo = !inSquadra || !TutteLeCombo.DaCombo(s) ? "" : s == TutteLeCombo.Reazione(s.sottoclasse) ? "\nCombo: chi viene colpito ha addosso il tuo ingrediente per 2 secondi." : "\nCombo: un compagno può caricarla con la sua energia mentre la lanci.";
            Scrivi(testoDettagli, $"{s.descrizione}.{combo}\n{ComeSiMira(s)}{(s.Castata ? $" Si casta in {s.cast:0.#} s: nel frattempo l'avversario può fermarla." : " Istantanea.")}\n{Costo(s)} e si ricarica in {Azioni.RicaricaDi(s, scelta.set, default):0} secondi.");
        }

        static string Costo(Spell s) => Schede.RisorsaDi(s.sottoclasse) == Risorsa.Potere
            ? s.Ultimate ? "Serve la barra di potere piena: se non colpisce resti senza forze per 3 secondi" : "Non costa nulla"
            : $"Costa {s.costo:0} di {Schede.RisorsaDi(s.sottoclasse).ToString().ToLowerInvariant()}";

        static string ComeSiMira(Spell s) => s.mira switch
        {
            ModoMira.Bersaglio => $"Cerca da sola l'avversario, fino a {s.portata:0.#} metri.",
            ModoMira.Punto => $"Cade nel punto a cui miri, fino a {s.portata:0.#} metri.",
            ModoMira.Direzione => $"Parte nella direzione a cui miri, per {s.portata:0.#} metri.",
            _ => "Si lancia su di sé, non serve mirare."
        };
    }
}
