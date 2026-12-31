using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// Decide quale foglio sta davanti al gioco: la schermata iniziale, le opzioni, la fine del match o l'attesa di rientrare.
    /// </summary>
    [AutoStaticsCleanup]
    [DefaultExecutionOrder(-35)]
    [RequireComponent(typeof(UIDocument))]
    public partial class Menu : MonoBehaviour
    {
        [SerializeField] StyleSheet stileComune;
        [SerializeField] StyleSheet stile;

        /// <summary>Vero mentre un foglio copre il gioco: il personaggio non riceve comandi e il mouse è libero.</summary>
        public static bool Aperto { get; private set; }

        VisualElement iniziale, velo, rientro, codiceStanza;
        FoglioStudio studio;
        Label svelata;
        FoglioOpzioni opzioni;
        FoglioFine fine;
        FoglioTasti tasti;
        bool tastiAperti;
        Label testoRientro, codice, notaCodice;
        bool opzioniAperte;
        VisualElement schermoTorneo, barraGuarda;
        FoglioTorneo torneo;
        Label testoGuarda;
        int sceltaAperta;

        /// <summary>Durante il torneo: si è aperta la schermata delle spell sopra il tabellone.</summary>
        public static bool SceglieSpell { get; set; }

        void OnEnable()
        {
            VisualElement radice = GetComponent<UIDocument>().rootVisualElement;
            radice.Clear();
            radice.styleSheets.Add(stileComune);
            radice.styleSheets.Add(stile);
            radice.pickingMode = PickingMode.Ignore;

            codiceStanza = radice.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "menu");
            var foglietto = codiceStanza.Dentro(new Foglietto(23), "stanza-codice");
            foglietto.Dentro(new Label("Codice della stanza"), "menu-etichetta");
            codice = foglietto.Dentro(new Label(), "codice-grande");
            notaCodice = foglietto.Dentro(new Label(), "menu-nota");

            iniziale = radice.Dentro(new VisualElement(), "menu");
            studio = new FoglioStudio(() => opzioniAperte = true);
            iniziale.Add(studio);
            studio.AdattaA(iniziale);
            svelata = radice.Dentro(new Label { pickingMode = PickingMode.Ignore }, "studio-svelata");

            schermoTorneo = radice.Dentro(new VisualElement(), "menu");
            schermoTorneo.AddToClassList("menu-carta");
            torneo = new FoglioTorneo(n => IncontroInRete.Osservato = n, () => SceglieSpell = true, Esci);
            schermoTorneo.Add(torneo);
            torneo.AdattaA(schermoTorneo);
            barraGuarda = radice.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "menu");
            testoGuarda = barraGuarda.Dentro(new Label { pickingMode = PickingMode.Ignore }, "guarda-testo");

            velo = radice.Dentro(new VisualElement(), "menu");
            velo.AddToClassList("menu-velo");
            fine = new FoglioFine(Continua, Esci);
            opzioni = new FoglioOpzioni(() => opzioniAperte = false, Esci, () => tastiAperti = true);
            tasti = new FoglioTasti(() => tastiAperti = false);
            velo.Add(fine);
            velo.Add(opzioni);
            velo.Add(tasti);

            rientro = radice.Dentro(new VisualElement(), "menu");
            rientro.AddToClassList("menu-velo");
            testoRientro = rientro.Dentro(new Foglietto(9), "menu-finestra").Dentro(new Label(), "finestra-titolo");
            testoRientro.style.whiteSpace = WhiteSpace.Normal;
        }

        void OnDisable() => Aperto = SceglieSpell = false;

        static void Continua()
        {
            PersonaggioInRete io = PersonaggioInRete.Locale;
            if (io != null && IncontroInRete.Attuale != null) io.ContinuaPer = IncontroInRete.Attuale.Stato.ripresa;
        }

        void Esci()
        {
            opzioniAperte = SceglieSpell = false;
            AvvioSessione.Attuale?.Esci();
        }

        void Update()
        {
            AvvioSessione s = AvvioSessione.Attuale;
            if (s == null) return;
            bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            // Esc chiude prima ciò che sta davanti: lo spettatore torna al tabellone.
            if (esc && tastiAperti) { if (!tasti.Ascolta) tastiAperti = false; }
            else if (esc && !opzioniAperte && IncontroInRete.Osservato != 0) IncontroInRete.Osservato = 0;
            else if (esc && !opzioniAperte && SceglieSpell) SceglieSpell = false;
            else if (esc && !opzioniAperte && s.Stato == StatoSessione.Fuori && studio.Indietro()) { }
            else if (esc) opzioniAperte = !opzioniAperte;

            bool fuori = s.Stato is StatoSessione.Fuori or StatoSessione.Collegamento;
            PersonaggioInRete io = PersonaggioInRete.Locale;
            IncontroInRete incontro = IncontroInRete.Attuale;
            bool finito = !fuori && io != null && incontro != null && incontro.Fase == Fase.Finito && io.Incontro == incontro.Stato.numero && TorneoInRete.Attuale == null;
            bool tabellone = AggiornaTorneo(s, io, fuori);

            iniziale.Mostra(fuori);
            if (Studio.Attuale != null) Studio.Attuale.Accendi(fuori);
            if (fuori) studio.Aggiorna(s); else studio.Fuori(s);
            string arena = Studio.Attuale != null ? Studio.Attuale.Svelata : "";
            svelata.Mostra(arena.Length > 0);
            svelata.Scrivi(arena);
            velo.Mostra(opzioniAperte || finito);
            if (!opzioniAperte) tastiAperti = false;
            opzioni.Mostra(opzioniAperte && !tastiAperti);
            tasti.Mostra(tastiAperti);
            if (tastiAperti) tasti.Aggiorna();
            if (opzioniAperte) opzioni.Prepara(!fuori);
            fine.Mostra(finito && !opzioniAperte);
            if (finito) fine.Aggiorna(incontro, io, Altro(io), AnimaFigura.OraDi(io));

            rientro.Mostra(s.Stato == StatoSessione.Rientro);
            if (s.Stato == StatoSessione.Rientro) testoRientro.Scrivi($"La connessione è caduta. Provo a rientrare, restano {Mathf.CeilToInt(s.RestaPerRientrare)} secondi.");

            // Il codice serve solo finché si aspetta qualcuno.
            bool aspetta = !fuori && incontro != null && incontro.Fase == Fase.Attesa && s.Codice.Length > 0 && TorneoInRete.Attuale == null;
            codiceStanza.Mostra(aspetta && (io == null || !io.ComandiSospesi));
            if (aspetta)
            {
                codice.Scrivi(CodiceStanza.Mostra(s.Codice));
                notaCodice.Scrivi(s.Codice.Length == CodiceStanza.LunghezzaDiretta ? "Vale nella stessa rete di casa." : "Dallo a un amico per farlo entrare.");
            }

            Aperto = fuori || opzioniAperte || finito || tabellone || s.Stato == StatoSessione.Rientro;
            TelecameraGiocatore.SchermataAperta = Aperto || SceglieSpell;
            if (io != null && Aperto) io.ComandiSospesi = true;
        }

        // Mostra il tabellone a chi non sta giocando, e i comandi a chi guarda un incontro. Vero se il tabellone copre lo schermo.
        bool AggiornaTorneo(AvvioSessione s, PersonaggioInRete io, bool fuori)
        {
            TorneoInRete t = TorneoInRete.Attuale;
            bool inAttesa = !fuori && t != null && io != null && io.Incontro == 0;
            if (!inAttesa) { SceglieSpell = false; if (IncontroInRete.Osservato != 0) IncontroInRete.Osservato = 0; }
            else
            {
                // La prima scelta si apre da sola, una volta.
                if (t.Fase == FaseTorneo.Scelta && sceltaAperta != t.Stato.scelta) { sceltaAperta = t.Stato.scelta; SceglieSpell = true; }
                bool siSceglie = t.Fase is FaseTorneo.Scelta or FaseTorneo.Pausa or FaseTorneo.Turno && t.Stato.tabellone.UscitoAl(t.LineaDi(io)) == 0;
                if (!siSceglie) SceglieSpell = false;
                IncontroInRete visto = IncontroInRete.Osservato != 0 ? IncontroInRete.Trova(IncontroInRete.Osservato) : null;
                if (visto == null || t.Fase != FaseTorneo.Turno) IncontroInRete.Osservato = 0;
            }

            bool guarda = inAttesa && IncontroInRete.Osservato != 0, tabellone = inAttesa && !guarda && !SceglieSpell;
            if (guarda) ComandiDaSpettatore(t);
            schermoTorneo.Mostra(tabellone);
            barraGuarda.Mostra(guarda);
            if (tabellone) torneo.Aggiorna(t, io, s.Codice, AnimaFigura.OraDi(io));
            if (guarda) testoGuarda.Scrivi("Tab  cambia combattente\nFrecce  cambia incontro\nEsc  torna al tabellone");
            return tabellone;
        }

        static void ComandiDaSpettatore(TorneoInRete t)
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.tabKey.wasPressedThisFrame) Vista.Seguito++;
            int passo = k.rightArrowKey.wasPressedThisFrame ? 1 : k.leftArrowKey.wasPressedThisFrame ? -1 : 0;
            int quanti = Tabellone.QuantiIncontri(t.Stato.turno);
            for (int i = 1; passo != 0 && i <= quanti; i++)
            {
                int altro = ((IncontroInRete.Osservato - 1 + passo * i) % quanti + quanti) % quanti + 1;
                IncontroInRete x = IncontroInRete.Trova(altro);
                if (x == null || x.Fase == Fase.Finito) continue;
                IncontroInRete.Osservato = altro;
                break;
            }
        }

        static PersonaggioInRete Altro(PersonaggioInRete io)
        {
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (p != io && p.Incontro == io.Incontro) return p;
            return null;
        }
    }
}
