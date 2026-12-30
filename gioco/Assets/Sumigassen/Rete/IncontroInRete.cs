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
        /// <summary>Gli incontri si contano da 1. Il numero dice anche dove sta la sua arena.</summary>
        public int numero;
        public int arena;
        public int fase;
        /// <summary>L'istante in cui la fase finisce. Zero se non ha scadenza.</summary>
        public uint fine;
        /// <summary>Numero di rete di chi ha vinto, zero in caso di parità.</summary>
        public int vincitore;
        /// <summary>Come è finito, nella forma di <see cref="Regole.Motivo"/>.</summary>
        public int motivo;
        public int durata;
        public int ripresa;
        /// <summary>Cambia ogni volta che si torna a scegliere: chi era pronto prima non lo è più. Parte da 1.</summary>
        public int scelta;
        /// <summary>Quanti giocatori per squadra. Uno nel duello.</summary>
        public int taglia;
        /// <summary>La squadra che ha vinto, zero in parità.</summary>
        public int squadraVincente;
        /// <summary>Quanti secondi prima del conto alla rovescia dura l'ingresso nel foglio.</summary>
        public int ingresso;
    }

    /// <summary>
    /// L'arbitro di un incontro. Sul server fa girare il combattimento, crea ciò che le spell lasciano nell'arena e decide chi vince.
    /// Sui client si limita a raccontare a che punto è. Possono essercene più di uno insieme, ognuno sul suo foglio.
    /// </summary>
    [AutoStaticsCleanup]
    [DefaultExecutionOrder(100)]
    public partial class IncontroInRete : GhostBehaviour
    {
        const float SecondiContoAllaRovescia = 3f;
        /// <summary>Quanto dura l'ingresso nel foglio: intero la prima volta, poi solo un ritocco. Uguale per tutti.</summary>
        const int Ingresso = 6, IngressoBreve = 2;
        /// <summary>Quanto resta la schermata finale se nessuno preme Continua.</summary>
        public const float SecondiDopoLaFine = 20f;

        /// <summary>Per quanto dopo il Via, e dopo la fine, un inchino conta come saluto. Passato questo tempo il risultato è definitivo.</summary>
        public const float SecondiPerIlSaluto = 6f;

        [SerializeField] GameObject prefabEntita;

        GhostField<StatoIncontro> stato;

        Combattimento arena;
        ArenaInScena foglio;
        bool daSolo = true;
        readonly Dictionary<PersonaggioInRete, Combattente> combattenti = new();
        readonly Dictionary<Entita, EntitaInRete> inScena = new();
        readonly List<Entita> daMostrare = new();
        readonly List<EntitaInRete> daTogliere = new();
        readonly System.Random caso = new();

        static readonly List<IncontroInRete> tutti = new();
        public static IReadOnlyList<IncontroInRete> Tutti => tutti;
        /// <summary>L'incontro che si sta guardando da spettatori. Zero se si guarda il proprio.</summary>
        public static int Osservato { get; set; }
        /// <summary>L'incontro che questo PC mostra: quello osservato, altrimenti quello del proprio personaggio.</summary>
        public static IncontroInRete Attuale => Trova(Osservato != 0 ? Osservato : PersonaggioInRete.Locale != null ? PersonaggioInRete.Locale.Incontro : 0);

        public static IncontroInRete Trova(int numero)
        {
            foreach (IncontroInRete i in tutti) if (i.Stato.numero == numero) return i;
            return null;
        }

        /// <summary>Vero mentre il disegnatore traccia l'arena: nessuno è ancora sul foglio. Dice anche da quanti secondi.</summary>
        public bool StaEntrando(uint ora, out float da)
        {
            float manca = Fase == Fase.ContoAllaRovescia ? Tempo.Mancano(stato.Value.fine, ora) - SecondiContoAllaRovescia : 0f;
            da = stato.Value.ingresso - manca;
            return manca > 0f;
        }

        public StatoIncontro Stato => stato.Value;
        public Fase Fase => (Fase)stato.Value.fase;
        public Motivo Motivo => (Motivo)stato.Value.motivo;
        public Arena Foglio => Arene.Trova(stato.Value.arena);
        public Vector3 Centro => Arena.Centro(stato.Value.numero);

        /// <summary>Solo sul server: per le prove e per misurare i duelli.</summary>
        public Combattimento Giudice => arena;

        /// <summary>Solo sul server: ciò che ognuno ha fatto nell'ultimo match, dal momento in cui è finito.</summary>
        public IReadOnlyDictionary<PersonaggioInRete, Fatti> Fatti => fatti;
        /// <summary>Solo sul server: il match è finito e il risultato non cambia più. Una volta sola per match.</summary>
        public event Action<IncontroInRete> Concluso;

        Cronaca cronaca;
        readonly Dictionary<PersonaggioInRete, Fatti> fatti = new();
        readonly HashSet<PersonaggioInRete> salutato = new(), staccati = new();
        uint concludiA;

        /// <summary>
        /// Solo sul server, appena creato. Con daSolo l'incontro passa da sé dalla scelta al duello e viceversa;
        /// altrimenti lo comanda il torneo.
        /// </summary>
        public void Prepara(int numero, int qualeArena, bool daSolo, int taglia = 1)
        {
            this.daSolo = daSolo;
            stato.Value = new StatoIncontro { numero = numero, arena = qualeArena, scelta = 1, taglia = taglia };
        }

        /// <summary>I posti pari stanno da una parte, i dispari dall'altra. I compagni partono fianco a fianco.</summary>
        public Vector3 Partenza(int posto)
        {
            int taglia = Mathf.Max(1, stato.Value.taglia), fila = posto / 2;
            Vector3 lato = Vector3.right * ((fila - (taglia - 1) / 2f) * 2.6f);
            return Centro + Foglio.partenze[posto % Foglio.partenze.Length] + (taglia > 1 ? lato : default);
        }

        public bool ASquadre => stato.Value.taglia > 1;
        int Previsti => Mathf.Max(1, stato.Value.taglia) * 2;

        public bool HaVinto(PersonaggioInRete p) => ASquadre ? stato.Value.squadraVincente != 0 && stato.Value.squadraVincente == p.Squadra : stato.Value.vincitore == p.Numero;
        public bool Pari => stato.Value.vincitore == 0 && stato.Value.squadraVincente == 0;

        public override void OnGhostSpawn()
        {
            tutti.Add(this);
            if (!IsServer) return;
            arena = new Combattimento(new MondoUnity(), System.Environment.TickCount);
            arena.Nata += e => daMostrare.Add(e);
            arena.Cambiata += e => { if (inScena.TryGetValue(e, out EntitaInRete vista) && vista != null) vista.Imposta(e.dati, stato.Value.numero); };
            arena.Finita += e =>
            {
                if (daMostrare.Remove(e) || !inScena.Remove(e, out EntitaInRete vista)) return;
                daTogliere.Add(vista);
                if (vista != null) vista.Spegni();
            };
        }

        // Il numero arriva un attimo dopo la nascita, sia sul server sia dalla rete.
        void Monta()
        {
            if (foglio != null || stato.Value.numero == 0) return;
            foglio = ArenaInScena.Monta(stato.Value.arena, stato.Value.numero);
            if (arena == null) return;
            arena.centro = Centro;
            cronaca = new Cronaca(arena, Mathf.Max(1, stato.Value.taglia), Foglio.elemento);
        }

        void Update() => Monta();

        public override void OnGhostDespawn() => Smonta();
        public override void OnDestroy()
        {
            Smonta();
            base.OnDestroy();
        }

        void Smonta()
        {
            if (!tutti.Remove(this)) return;
            Concluso = null;
            if (foglio != null) Destroy(foglio.gameObject);
            foreach (EntitaInRete vista in inScena.Values) if (vista != null) Destroy(vista.gameObject);
            inScena.Clear();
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
            Monta();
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

        // Tiene l'elenco dei combattenti uguale a quello dei personaggi di questo incontro.
        void Allinea()
        {
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
            {
                if (p.Incontro != stato.Value.numero || combattenti.ContainsKey(p)) continue;
                var c = new Combattente(p.Numero, p.Sottoclasse, p.Set) { squadra = p.Squadra, doti = p.Doti };
                // Con i talenti la vita massima cambia: si parte da quella, non da quella di base.
                c.Ricomincia();
                combattenti[p] = c;
                fuoriDa.Remove(p);
                arena.Aggiungi(c);
                p.Scrivi(c);
                if (daSolo) CambiaFase(Fase.Attesa, 0);
            }

            PersonaggioInRete uscito = null;
            foreach (PersonaggioInRete p in combattenti.Keys) if (p == null || p.Incontro != stato.Value.numero || !Contiene(PersonaggioInRete.Tutti, p)) uscito = p;
            if (uscito is null) return;
            arena.Togli(combattenti[uscito]);
            combattenti.Remove(uscito);
            if (daSolo) CambiaFase(Fase.Attesa, 0);
        }

        // Vale solo la conferma data per questa scelta, e solo con un set completo.
        void LeggiChiEPronto()
        {
            if (!daSolo) return;
            foreach (PersonaggioInRete p in combattenti.Keys)
                p.ImpostaPronto(p.Bot != null || p.ProntoChiesto == stato.Value.scelta && p.SceltaChiesta.Completa && p.Puo(p.SceltaChiesta.sottoclasse));
        }

        bool TuttiPronti()
        {
            foreach (PersonaggioInRete p in combattenti.Keys) if (!p.Pronto) return false;
            return true;
        }

        // L'avversario scopre personaggio e spell solo da qui in poi: prima li conosce soltanto il server.
        void Vesti(PersonaggioInRete p, Combattente c)
        {
            Scelta scelta = p.Bot != null ? Scelta.ACaso(caso) : p.SceltaChiesta.Riempita();
            // Allo scadere del tempo si può avere in mano una sottoclasse che non si possiede: si gioca con la prima delle proprie.
            if (p.Bot == null && !p.Puo(scelta.sottoclasse)) { var sua = (Sottoclasse)Artista.Concessa(p.Permessi, (int)scelta.sottoclasse); scelta = new Scelta(sua, Schede.SetIniziale(sua)); }
            if (p.Bot != null && ASquadre) scelta = new Scelta(scelta.sottoclasse, TutteLeCombo.ConLeSue(scelta.set, scelta.sottoclasse));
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

        void CambiaFase(Fase fase, uint fine)
        {
            if (Fase == Fase.Finito) Concludi();
            StatoIncontro i = stato.Value;
            if (fase == Fase.ContoAllaRovescia) i.ripresa++;
            i.fase = (int)fase;
            i.fine = fine;
            if (fase != Fase.Finito) { i.vincitore = 0; i.motivo = 0; i.squadraVincente = 0; }
            stato.Value = i;
        }

        void AvanzaFase(uint ora)
        {
            switch (Fase)
            {
                case Fase.Attesa:
                    if (!daSolo) TieniFermi(ora);
                    else if (combattenti.Count < Previsti) Allenamento();
                    else if (TuttiPronti()) Comincia(ora);
                    else CambiaFase(Fase.Scelta, ora + Tempo.Istanti(Numeri.TempoDiScelta));
                    break;

                case Fase.Scelta:
                    TieniFermi(ora);
                    if (TuttiPronti() || ora >= stato.Value.fine) Comincia(ora);
                    break;

                case Fase.ContoAllaRovescia:
                    foreach (Combattente c in combattenti.Values) c.s.scopertoFino = stato.Value.fine;
                    Saluti(ora);
                    if (ora < stato.Value.fine) break;
                    cronaca.Comincia(ora);
                    CambiaFase(Fase.InCorso, ora + Tempo.Istanti(Numeri.DurataMatch));
                    break;

                case Fase.InCorso:
                    cronaca.Istante(ora);
                    if (Numeri.DurataMatch - Tempo.Mancano(stato.Value.fine, ora) < SecondiPerIlSaluto) Saluti(ora);
                    Giudica(ora);
                    break;

                case Fase.Finito:
                    // Chi ha vinto resta in piedi ma nessuno può più colpire.
                    foreach (Combattente c in combattenti.Values) c.s.scopertoFino = ora + 2;
                    if (concludiA != 0) SalutiFinali(ora);
                    if (daSolo && (ora >= stato.Value.fine || TuttiAvanti())) TornaAScegliere(ora);
                    break;
            }
        }

        void Saluti(uint ora)
        {
            foreach (var (p, c) in combattenti) if (c.a.inchinoFino > ora) salutato.Add(p);
        }

        void SalutiFinali(uint ora)
        {
            foreach (var (p, c) in combattenti)
            {
                if (c.a.inchinoFino <= ora || !fatti.TryGetValue(p, out Fatti f) || f.inchinoDopo) continue;
                f.inchinoDopo = true;
                p.ImpostaMedaglie(Medaglie.DelMatch(f));
            }
            if (ora >= concludiA) Concludi();
        }

        void Concludi()
        {
            if (concludiA == 0) return;
            concludiA = 0;
            // Chi se n'è andato mentre si combatteva e non è tornato ha abbandonato, anche se il match è finito prima dei venti secondi.
            foreach (PersonaggioInRete p in staccati) if (p != null && p.Assente != 0 && fatti.TryGetValue(p, out Fatti f)) f.abbandono = true;
            Concluso?.Invoke(this);
        }

        // Il match è appena finito: si tirano le somme e si danno le medaglie.
        void Premia(uint ora)
        {
            fatti.Clear();
            staccati.Clear();
            var persone = new Dictionary<Combattente, PersonaggioInRete>();
            foreach (var (p, c) in combattenti) persone[c] = p;
            foreach (var (c, f) in cronaca.Chiudi(c => HaVinto(persone[c]), Pari, Motivo, c => persone[c].Assente != 0 && ora >= persone[c].Assente))
            {
                PersonaggioInRete p = persone[c];
                f.inchinoPrima = salutato.Contains(p);
                fatti[p] = f;
                if (p.Assente != 0) staccati.Add(p);
                p.ImpostaMedaglie(Medaglie.DelMatch(f));
            }
            concludiA = ora + Tempo.Istanti(SecondiPerIlSaluto);
        }

        // Nessuno può colpire chi sta ancora scegliendo.
        void TieniFermi(uint ora)
        {
            foreach (var (p, c) in combattenti)
            {
                c.s.scopertoFino = ora + 2;
                if (!InPiedi(c)) { c.Ricomincia(); p.TornaAllaPartenza(); }
            }
        }

        bool TuttiAvanti()
        {
            foreach (PersonaggioInRete p in combattenti.Keys) if (p.Bot == null && p.Assente == 0 && p.ContinuaChiesto != stato.Value.ripresa) return false;
            return true;
        }

        readonly List<FineMatch.Posizione> posizioni = new();
        /// <summary>In squadra: da quando ognuno è fuori, e se è uscito cadendo dal foglio.</summary>
        readonly Dictionary<PersonaggioInRete, (uint da, bool caduto)> fuoriDa = new();
        const float SecondiPrimaDiSparire = 2.5f;

        void Giudica(uint ora)
        {
            posizioni.Clear();
            foreach (var (p, c) in combattenti)
            {
                bool giaFuori = fuoriDa.TryGetValue(p, out var fuori);
                var q = new FineMatch.Posizione
                {
                    id = c.id, squadra = c.squadra, vita = c.s.vita / c.VitaMassima, danni = c.r.danni, caduto = giaFuori ? fuori.caduto : c.posizione.y <= Arena.QuotaEliminazione,
                    assente = p.Assente != 0 && ora >= p.Assente
                };
                posizioni.Add(q);
                if (!ASquadre || !q.Eliminato) continue;
                // Il match va avanti senza di lui: resta un attimo a terra, poi la gomma lo cancella dal foglio.
                c.s.vita = 0f;
                if (!giaFuori) fuoriDa[p] = (ora, q.caduto);
                else if (ora == fuori.da + Tempo.Istanti(SecondiPrimaDiSparire)) c.teletrasporto = Centro + Vector3.down * 40f;
            }
            FineMatch.Esito esito;
            if (!(ASquadre ? FineMatch.DecidiSquadre(posizioni, ora >= stato.Value.fine, out esito) : FineMatch.Decidi(posizioni, ora >= stato.Value.fine, out esito))) return;

            for (int i = 0; i < posizioni.Count; i++)
                if (posizioni[i].Eliminato) foreach (Combattente c in combattenti.Values) if (c.id == posizioni[i].id) c.s.vita = 0f;
            StatoIncontro s = stato.Value;
            s.vincitore = esito.vincitore;
            s.squadraVincente = esito.squadra;
            s.motivo = (int)esito.motivo;
            s.durata = Mathf.RoundToInt(Numeri.DurataMatch - Tempo.Mancano(s.fine, ora));
            stato.Value = s;
            Premia(ora);
            arena.Sgombra();
            CambiaFase(Fase.Finito, ora + Tempo.Istanti(SecondiDopoLaFine));
        }

        static bool InPiedi(Combattente c) => c.Vivo && c.posizione.y > Arena.QuotaEliminazione;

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
            Via(ora, stato.Value.ripresa == 0);
        }

        /// <summary>Rimette tutti al posto di partenza, fa disegnare l'arena e poi parte il conto alla rovescia.</summary>
        public void Via(uint ora, bool primaVolta)
        {
            Monta();
            Allinea();
            fuoriDa.Clear();
            salutato.Clear();
            arena.Ricomincia();
            foreach (var (p, c) in combattenti) { p.TornaAllaPartenza(); p.Scrivi(c); p.ImpostaMedaglie(Array.Empty<int>()); }
            StatoIncontro i = stato.Value;
            i.ingresso = primaVolta ? Ingresso : IngressoBreve;
            stato.Value = i;
            CambiaFase(Fase.ContoAllaRovescia, ora + Tempo.Istanti(i.ingresso + SecondiContoAllaRovescia));
        }

        /// <summary>Solo sul server: il combattente di un personaggio, se è in questo incontro.</summary>
        public Combattente Di(PersonaggioInRete p) => combattenti.GetValueOrDefault(p);

        // ---------- cose da vedere ----------

        // Va fatto qui dentro e non a fine fotogramma: un oggetto di rete creato dopo il calcolo delle posizioni
        // può essere mostrato, e poi trasmesso, nell'origine e con scala zero.
        void MettiInScena()
        {
            foreach (Entita e in daMostrare)
            {
                GameObject g = Instantiate(prefabEntita, e.posizione, Quaternion.LookRotation(e.verso));
                EntitaInRete vista = g.GetComponent<EntitaInRete>();
                vista.Imposta(e.dati, stato.Value.numero);
                inScena[e] = vista;
            }
            daMostrare.Clear();

            foreach (EntitaInRete vista in daTogliere) if (vista != null) Destroy(vista.gameObject);
            daTogliere.Clear();

            foreach (var (e, vista) in inScena)
                if (e.SiMuove && vista != null) vista.transform.SetPositionAndRotation(e.posizione, Quaternion.LookRotation(e.verso));
        }

        // ---------- avversario di prova ----------

        /// <summary>Il computer decide per un personaggio. Lo chiama il personaggio stesso, sul server.</summary>
        public void FaiDecidere(PersonaggioInRete p, uint ora, ref RichiestaMovimento richiesta, ref ComandoCombattimento ordine, ref int bersaglio)
        {
            richiesta = default;
            ordine = default;
            if (Fase != Fase.InCorso || !combattenti.TryGetValue(p, out Combattente io)) return;

            p.Leggi(io);
            Combattente altro = p.Bot.Scegli(io, arena.Combattenti, arena.Nemico, ora);
            if (altro == null) return;
            ordine = p.Bot.Decidi(io, altro, ora, out Vector3 direzione, out bool scatta);
            float distanza = Vector3.Distance(io.posizione, altro.posizione);
            richiesta.direzione = direzione;
            richiesta.scatta = scatta;
            richiesta.salta = p.Bot.Salta;
            richiesta.siAggrappa = p.Bot.Aggrappato;
            richiesta.avvicina = distanza > 1.5f && distanza < 4f;
            bersaglio = altro.id;
        }
    }
}
