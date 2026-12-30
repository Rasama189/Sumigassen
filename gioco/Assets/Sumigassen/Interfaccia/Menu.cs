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
        FoglioIniziale foglioIniziale;
        FoglioOpzioni opzioni;
        FoglioFine fine;
        Label testoRientro, codice, notaCodice;
        bool opzioniAperte;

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
            iniziale.AddToClassList("menu-carta");
            foglioIniziale = new FoglioIniziale(() => opzioniAperte = true);
            iniziale.Add(foglioIniziale);
            foglioIniziale.AdattaA(iniziale);

            velo = radice.Dentro(new VisualElement(), "menu");
            velo.AddToClassList("menu-velo");
            fine = new FoglioFine(Continua, Esci);
            opzioni = new FoglioOpzioni(() => opzioniAperte = false, Esci);
            velo.Add(fine);
            velo.Add(opzioni);

            rientro = radice.Dentro(new VisualElement(), "menu");
            rientro.AddToClassList("menu-velo");
            testoRientro = rientro.Dentro(new Foglietto(9), "menu-finestra").Dentro(new Label(), "finestra-titolo");
            testoRientro.style.whiteSpace = WhiteSpace.Normal;
        }

        void OnDisable() => Aperto = false;

        static void Continua()
        {
            PersonaggioInRete io = PersonaggioInRete.Locale;
            if (io != null && IncontroInRete.Attuale != null) io.ContinuaPer = IncontroInRete.Attuale.Stato.ripresa;
        }

        void Esci()
        {
            opzioniAperte = false;
            AvvioSessione.Attuale?.Esci();
        }

        void Update()
        {
            AvvioSessione s = AvvioSessione.Attuale;
            if (s == null) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) opzioniAperte = !opzioniAperte;

            bool fuori = s.Stato is StatoSessione.Fuori or StatoSessione.Collegamento;
            PersonaggioInRete io = PersonaggioInRete.Locale;
            IncontroInRete incontro = IncontroInRete.Attuale;
            bool finito = !fuori && io != null && incontro != null && incontro.Fase == Fase.Finito && io.Incontro == incontro.Stato.numero && s.Modo == Modo.Duello;

            iniziale.Mostra(fuori);
            if (fuori) foglioIniziale.Aggiorna(s);
            velo.Mostra(opzioniAperte || finito);
            opzioni.Mostra(opzioniAperte);
            if (opzioniAperte) opzioni.Prepara(!fuori);
            fine.Mostra(finito && !opzioniAperte);
            if (finito) fine.Aggiorna(incontro, io, Altro(io), AnimaFigura.OraDi(io));

            rientro.Mostra(s.Stato == StatoSessione.Rientro);
            if (s.Stato == StatoSessione.Rientro) testoRientro.Scrivi($"La connessione è caduta. Provo a rientrare, restano {Mathf.CeilToInt(s.RestaPerRientrare)} secondi.");

            // Il codice serve solo finché si aspetta qualcuno.
            bool aspetta = !fuori && incontro != null && incontro.Fase == Fase.Attesa && s.Codice.Length > 0 && s.Modo == Modo.Duello;
            codiceStanza.Mostra(aspetta && (io == null || !io.ComandiSospesi));
            if (aspetta)
            {
                codice.Scrivi(CodiceStanza.Mostra(s.Codice));
                notaCodice.Scrivi(s.Codice.Length == CodiceStanza.LunghezzaDiretta ? "Vale nella stessa rete di casa." : "Dallo a un amico per farlo entrare.");
            }

            Aperto = fuori || opzioniAperte || finito || s.Stato == StatoSessione.Rientro;
            if (io != null && Aperto) io.ComandiSospesi = true;
        }

        static PersonaggioInRete Altro(PersonaggioInRete io)
        {
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (p != io && p.Incontro == io.Incontro) return p;
            return null;
        }
    }
}
