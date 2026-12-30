using System;
using System.Collections.Generic;
using Sumi.Regole;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>Attesa: c'è un solo giocatore, che può allenarsi. Scelta: ci sono tutti e si decidono le spell.</summary>
    public enum Fase { Attesa, Scelta, ContoAllaRovescia, InCorso, Finito }

    [Serializable]
    public struct StatoIncontro
    {
        public int fase;
        /// <summary>L'istante in cui la fase finisce. Zero se non ha scadenza.</summary>
        public uint fine;
        /// <summary>Numero di rete di chi ha vinto, zero in caso di parità.</summary>
        public int vincitore;
        public int ripresa;
        /// <summary>Cambia ogni volta che si torna a scegliere: chi era pronto prima non lo è più. Parte da 1.</summary>
        public int scelta;
    }

    /// <summary>
    /// L'arbitro. Sul server fa girare il combattimento, crea ciò che le spell lasciano nell'arena e decide chi vince.
    /// Sui client si limita a raccontare a che punto è l'incontro.
    /// </summary>
    [AutoStaticsCleanup]
    [DefaultExecutionOrder(100)]
    public partial class IncontroInRete : GhostBehaviour
    {
        const float QuotaEliminazione = -4f;
        const float SecondiContoAllaRovescia = 3f;
        const float SecondiDopoLaFine = 4f;

        [SerializeField] GameObject prefabEntita;

        GhostField<StatoIncontro> stato;

        Combattimento arena;
        readonly Dictionary<PersonaggioInRete, Combattente> combattenti = new();
        readonly Dictionary<Entita, EntitaInRete> inScena = new();
        readonly List<Entita> daMostrare = new();
        readonly List<EntitaInRete> daTogliere = new();
        readonly Dictionary<Combattente, float> dannoInflitto = new();
        readonly System.Random caso = new();

        public static IncontroInRete Attuale { get; private set; }
        public StatoIncontro Stato => stato.Value;
        public Fase Fase => (Fase)stato.Value.fase;

        /// <summary>Solo sul server: per le prove e per misurare i duelli.</summary>
        public Combattimento Arena => arena;

        public override void OnGhostSpawn()
        {
            Attuale = this;
            if (!IsServer) return;
            stato.Value = new StatoIncontro { scelta = 1 };
            arena = new Combattimento(new MondoUnity());
            arena.Nata += e => daMostrare.Add(e);
            arena.Finita += e =>
            {
                if (!daMostrare.Remove(e) && inScena.Remove(e, out EntitaInRete vista)) daTogliere.Add(vista);
            };
            arena.Danneggiato += (chi, _, danno, _) => dannoInflitto[chi] = dannoInflitto.GetValueOrDefault(chi) + danno;
        }

        public override void OnGhostDespawn()
        {
            if (Attuale == this) Attuale = null;
        }

        /// <summary>Quanto ritardo di rete va compensato per ogni personaggio, in istanti.</summary>
        static int RitardoDi(PersonaggioInRete p)
        {
            if (p.Bot != null) return 0;
            foreach (Connection c in Netcode.AllConnections)
            {
                if (c.NetworkId.Value != p.Proprietario) continue;
                // Oltre al viaggio di andata e ritorno ci sono circa due istanti di margine sui comandi.
                float istanti = c.RTT / 1000f * Tempo.IstantiAlSecondo;
                return istanti < 0.2f ? 0 : Mathf.Min(Numeri.RitardoCompensato, Mathf.CeilToInt(istanti) + 2);
            }
            return 0;
        }

        public override void PredictionUpdate(PredictionUpdateContext context)
        {
            if (!IsServer || arena == null) return;
            int istanti = Mathf.Max(1, Mathf.RoundToInt(context.TickedDeltaTime * Tempo.IstantiAlSecondo));
            uint ultimo = Netcode.Tick.TickIndexForValidTick;
            for (int i = istanti - 1; i >= 0; i--) Istante(ultimo - (uint)i);
            MettiInScena();
        }

        void Istante(uint ora)
        {
            Allinea();
            LeggiChiEPronto();
            foreach (var (p, c) in combattenti)
            {
                p.Leggi(c);
                c.sottoclasse = p.Sottoclasse;
                c.set = p.Set;
                c.ritardo = RitardoDi(p);
            }

            arena.Avanza(ora);
            AvanzaFase(ora);
            foreach (var (p, c) in combattenti) p.Scrivi(c);
        }

        // Tiene l'elenco dei combattenti uguale a quello dei personaggi in gioco.
        void Allinea()
        {
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
            {
                if (combattenti.ContainsKey(p)) continue;
                var c = new Combattente(p.Numero, p.Sottoclasse, p.Set);
                combattenti[p] = c;
                arena.Aggiungi(c);
                p.Scrivi(c);
                CambiaFase(Fase.Attesa, 0);
            }

            PersonaggioInRete uscito = null;
            foreach (PersonaggioInRete p in combattenti.Keys) if (p == null || !Contiene(PersonaggioInRete.Tutti, p)) uscito = p;
            if (uscito is null) return;
            arena.Togli(combattenti[uscito]);
            combattenti.Remove(uscito);
            CambiaFase(Fase.Attesa, 0);
        }

        // Vale solo la conferma data per questa scelta, e solo con un set completo.
        void LeggiChiEPronto()
        {
            foreach (PersonaggioInRete p in combattenti.Keys)
                p.ImpostaPronto(p.Bot != null || p.ProntoChiesto == stato.Value.scelta && p.SceltaChiesta.Completa);
        }

        bool TuttiPronti()
        {
            foreach (PersonaggioInRete p in combattenti.Keys) if (!p.Pronto) return false;
            return true;
        }

        // L'avversario scopre personaggio e spell solo da qui in poi: prima li conosce soltanto il server.
        void Vesti(PersonaggioInRete p, Combattente c)
        {
            Scelta scelta = p.Proprietario == GeneratoreGiocatori.Computer ? Scelta.ACaso(caso) : p.SceltaChiesta.Riempita();
            p.Configura(scelta);
            c.sottoclasse = scelta.sottoclasse;
            c.set = scelta.set;
        }

        // Da soli ci si allena: ogni nuova conferma vale subito e si riparte come nuovi.
        void Allenamento()
        {
            foreach (var (p, c) in combattenti)
            {
                bool nuova = p.Pronto && !p.SceltaChiesta.Riempita().Equals(new Scelta(p.Sottoclasse, p.Set));
                if (nuova) Vesti(p, c);
                if (!nuova && InPiedi(c)) continue;
                c.Ricomincia();
                p.TornaAllaPartenza();
            }
        }

        static bool Contiene(IReadOnlyList<PersonaggioInRete> elenco, PersonaggioInRete p)
        {
            for (int i = 0; i < elenco.Count; i++) if (elenco[i] == p) return true;
            return false;
        }

        // ---------- andamento dell'incontro ----------

        void CambiaFase(Fase fase, uint fine, int vincitore = 0)
        {
            StatoIncontro i = stato.Value;
            if (fase == Fase.ContoAllaRovescia) i.ripresa++;
            i.fase = (int)fase;
            i.fine = fine;
            i.vincitore = vincitore;
            stato.Value = i;
        }

        void AvanzaFase(uint ora)
        {
            switch (Fase)
            {
                case Fase.Attesa:
                    if (combattenti.Count < 2) Allenamento();
                    else if (TuttiPronti()) Comincia(ora);
                    else CambiaFase(Fase.Scelta, ora + Tempo.Istanti(Numeri.TempoDiScelta));
                    break;

                case Fase.Scelta:
                    // Nessuno può colpire chi sta ancora scegliendo.
                    foreach (var (p, c) in combattenti)
                    {
                        c.s.scopertoFino = ora + 2;
                        if (!InPiedi(c)) { c.Ricomincia(); p.TornaAllaPartenza(); }
                    }
                    if (TuttiPronti() || ora >= stato.Value.fine) Comincia(ora);
                    break;

                case Fase.ContoAllaRovescia:
                    foreach (Combattente c in combattenti.Values) c.s.scopertoFino = stato.Value.fine;
                    if (ora >= stato.Value.fine) CambiaFase(Fase.InCorso, ora + Tempo.Istanti(Numeri.DurataMatch));
                    break;

                case Fase.InCorso:
                    bool qualcunoFuori = false;
                    foreach (Combattente c in combattenti.Values)
                    {
                        if (InPiedi(c)) continue;
                        c.s.vita = 0f;
                        qualcunoFuori = true;
                    }
                    if (qualcunoFuori || ora >= stato.Value.fine) CambiaFase(Fase.Finito, ora + Tempo.Istanti(SecondiDopoLaFine), Vincitore());
                    break;

                case Fase.Finito:
                    if (ora >= stato.Value.fine) TornaAScegliere(ora);
                    break;
            }
        }

        static bool InPiedi(Combattente c) => c.Vivo && c.posizione.y > QuotaEliminazione;

        void TornaAScegliere(uint ora)
        {
            StatoIncontro i = stato.Value;
            i.scelta++;
            stato.Value = i;
            CambiaFase(Fase.Scelta, ora + Tempo.Istanti(Numeri.TempoDiScelta));
        }

        void Comincia(uint ora)
        {
            foreach (var (p, c) in combattenti) Vesti(p, c);
            Prepara(ora);
        }

        /// <summary>Rimette tutti al posto di partenza e fa partire il conto alla rovescia.</summary>
        void Prepara(uint ora)
        {
            arena.Ricomincia();
            dannoInflitto.Clear();
            foreach (PersonaggioInRete p in combattenti.Keys) p.TornaAllaPartenza();
            CambiaFase(Fase.ContoAllaRovescia, ora + Tempo.Istanti(SecondiContoAllaRovescia));
        }

        // Vince chi ha più vita. A parità, chi ha inflitto più danni.
        int Vincitore()
        {
            Combattente primo = null;
            bool pari = false;
            foreach (Combattente c in combattenti.Values)
            {
                if (primo == null) { primo = c; continue; }
                float confronto = c.s.vita - primo.s.vita;
                if (Mathf.Approximately(confronto, 0f)) confronto = dannoInflitto.GetValueOrDefault(c) - dannoInflitto.GetValueOrDefault(primo);
                if (confronto > 0f) { primo = c; pari = false; }
                else if (Mathf.Approximately(confronto, 0f)) pari = true;
            }
            return pari || primo == null ? 0 : primo.id;
        }

        // ---------- cose da vedere ----------

        // Va fatto qui dentro e non a fine fotogramma: un oggetto di rete creato dopo il calcolo delle posizioni
        // può essere mostrato, e poi trasmesso, nell'origine e con scala zero.
        void MettiInScena()
        {
            foreach (Entita e in daMostrare)
            {
                GameObject g = Instantiate(prefabEntita, e.posizione, Quaternion.LookRotation(e.verso));
                EntitaInRete vista = g.GetComponent<EntitaInRete>();
                vista.Imposta(e.dati);
                inScena[e] = vista;
            }
            daMostrare.Clear();

            foreach (EntitaInRete vista in daTogliere) if (vista != null) Destroy(vista.gameObject);
            daTogliere.Clear();

            foreach (var (e, vista) in inScena)
                if (e.dati.genere == (int)GenereEntita.Proiettile && vista != null) vista.transform.position = e.posizione;
        }

        // ---------- avversario di prova ----------

        /// <summary>Il computer decide per un personaggio. Lo chiama il personaggio stesso, sul server.</summary>
        public void FaiDecidere(PersonaggioInRete p, uint ora, ref RichiestaMovimento richiesta, ref ComandoCombattimento ordine, ref int bersaglio)
        {
            richiesta = default;
            ordine = default;
            if (Fase != Fase.InCorso || !combattenti.TryGetValue(p, out Combattente io)) return;

            Combattente altro = null;
            foreach (Combattente c in combattenti.Values)
                if (c != io && (altro == null || Vector3.Distance(c.posizione, io.posizione) < Vector3.Distance(altro.posizione, io.posizione))) altro = c;
            if (altro == null) return;

            p.Leggi(io);
            ordine = p.Bot.Decidi(io, altro, ora, out Vector3 direzione, out bool scatta);
            float distanza = Vector3.Distance(io.posizione, altro.posizione);
            richiesta.direzione = direzione;
            richiesta.scatta = scatta;
            richiesta.avvicina = distanza > 1.5f && distanza < 4f;
            bersaglio = altro.id;
        }
    }
}
