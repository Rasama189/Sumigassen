using System.Collections.Generic;
using Sumi.Regole;
using Unity.Collections;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sumi.Rete
{
    /// <summary>
    /// Un personaggio online: si muove, attacca, lancia spell e si difende. Il client del proprietario prevede subito
    /// il risultato, il server lo ricalcola con le stesse regole e ha l'ultima parola.
    /// Chi viene colpito lo decide solo <see cref="IncontroInRete"/>, sul server.
    /// </summary>
    [AutoStaticsCleanup]
    [RequireComponent(typeof(CharacterController))]
    public partial class PersonaggioInRete : GhostBehaviour
    {
        const float PortataParete = 0.25f;
        static readonly string[] NomiSpell = { "Spell1", "Spell2", "Spell3", "Spell4", "Spell5", "Spell6", "Ultimate" };

        [SerializeField] ParametriMovimento parametri = ParametriMovimento.Base;
        [Tooltip("Gradi al secondo")]
        [SerializeField] float velocitaRotazione = 900f;

        GhostInput<ComandoGiocatore> comando;

        // Tutto ciò che serve a ricalcolare un istante passato deve stare in un GhostField:
        // è quello che la rete riporta indietro quando il client si corregge.
        GhostField<StatoMovimento> corsa;
        GhostField<StatoAzione> azione;
        GhostField<StatoCombattente> combattente;
        GhostField<SetSpell> set;
        GhostField<int> sottoclasse;
        GhostField<int> bersaglio;
        GhostField<int> squadra;
        GhostField<int> compagno;
        GhostField<Vector3> partenza;
        GhostField<bool> pronto;
        GhostField<int> incontro;
        GhostField<FixedString32Bytes> nome;
        GhostField<uint> assenza;
        GhostField<Riepilogo> riepilogo;
        GhostField<Doti> doti;
        GhostField<int> cammino;
        GhostField<int> aspetto;
        GhostField<ulong> abitoA, abitoB;
        GhostField<ulong> medaglie;
        GhostField<int> permessi;

        CharacterController controller;
        GhostObject fantasma;
        InputAction muovi, diagonaleSinistra, diagonaleDestra, salta, scatta, attacca, para, schiva, annulla, chiama, suDiMe, inchina;
        InputAction[] spell;

        /// <summary>Il personaggio comandato da questo PC, se c'è.</summary>
        public static PersonaggioInRete Locale { get; private set; }
        /// <summary>Tutti i personaggi in gioco, su questo PC.</summary>
        public static IReadOnlyList<PersonaggioInRete> Tutti => tutti;
        static readonly List<PersonaggioInRete> tutti = new();

        // ---------- impostati in locale da telecamera, mira e aggancio ----------

        // Le scelte di chi gioca su questo PC. Non stanno nel personaggio perché dopo una caduta della connessione
        // se ne riceve uno nuovo, e spell e talenti già scelti andrebbero persi.
        static (Scelta scelta, int pronto, Cammino cammino, int continua) ricordo;

        /// <summary>Da chiamare quando si entra in un'altra stanza.</summary>
        public static void Dimentica() => ricordo = default;

        public float AngoloVista { get; set; }
        public int BersaglioScelto { get; set; }
        /// <summary>Il compagno a cui vanno cure e protezioni, zero se decide il gioco.</summary>
        public int CompagnoScelto { get; set; }
        public Vector3 Mira { get; set; }
        public float AngoloAttacco { get; set; }
        public bool Avvicina { get; set; }
        /// <summary>Ciò che il giocatore ha scelto finora nella schermata di scelta, anche se incompleto.</summary>
        public Scelta Scelta { get => ricordo.scelta; set => ricordo.scelta = value; }
        /// <summary>Il numero della scelta confermata con Pronto, zero se si sta ancora scegliendo.</summary>
        public int ProntoPer { get => ricordo.pronto; set => ricordo.pronto = value; }
        /// <summary>I talenti scelti finora nel torneo, da confermare al prossimo turno.</summary>
        public Cammino CamminoScelto { get => ricordo.cammino; set => ricordo.cammino = value; }
        /// <summary>Il numero della ripresa di cui si è chiusa la schermata finale.</summary>
        public int ContinuaPer { get => ricordo.continua; set => ricordo.continua = value; }
        /// <summary>Vero mentre è aperta una schermata: il personaggio non riceve comandi e il mouse è libero.</summary>
        public bool ComandiSospesi { get; set; }
        /// <summary>Un bit per ogni posto la cui spell non arriva al bersaglio: premerla non fa nulla e non spreca risorsa.</summary>
        public int PostiFuoriPortata { get; set; }
        public bool FuoriPortata(int posto) => (PostiFuoriPortata & 1 << posto) != 0;

        // ---------- stato, in sola lettura ----------

        public int Numero => Fantasma.GhostId;
        public int Proprietario => Fantasma.OwnerNetworkId.Value;
        public StatoMovimento Corsa => corsa.Value;
        public StatoAzione Azione => azione.Value;
        public StatoCombattente Combattente => combattente.Value;
        public SetSpell Set => set.Value;
        public Sottoclasse Sottoclasse => (Sottoclasse)sottoclasse.Value;
        /// <summary>Ha confermato la sua scelta ed è pronto a combattere.</summary>
        public bool Pronto => pronto.Value;
        /// <summary>L'avversario agganciato secondo il server: è quello che conta per colpi e spell.</summary>
        public int Bersaglio => bersaglio.Value;
        /// <summary>Zero se ognuno gioca per sé, altrimenti il numero della sua squadra: 1 o 2.</summary>
        public int Squadra => squadra.Value;
        /// <summary>Vero se è un avversario nello stesso incontro.</summary>
        public bool Contro(PersonaggioInRete altro) => altro != null && altro != this && altro.Incontro == Incontro && (Squadra == 0 || altro.Squadra != Squadra);
        /// <summary>Vero se è un compagno di squadra, diverso da sé.</summary>
        public bool Con(PersonaggioInRete altro) => altro != null && altro != this && altro.Incontro == Incontro && Squadra != 0 && altro.Squadra == Squadra;
        /// <summary>L'incontro a cui partecipa, zero se sta solo guardando.</summary>
        public int Incontro => incontro.Value;
        public string Nome => nome.Value.ToString();
        /// <summary>Se ha perso la connessione, l'istante entro cui deve rientrare. Altrimenti zero.</summary>
        public uint Assente => assenza.Value;
        public Riepilogo Riepilogo => riepilogo.Value;
        /// <summary>Le scelte del torneo che il server ha confermato.</summary>
        public Cammino CamminoConfermato => Cammino.Da(cammino.Value);
        /// <summary>L'articolo del negozio con cui si veste, zero se non ne usa.</summary>
        public int Aspetto => aspetto.Value;
        /// <summary>Come è fatto e vestito. Se non ha scelto niente vale l'aspetto di partenza della sottoclasse.</summary>
        public Abito Abito => new() { a = abitoA.Value, b = abitoB.Value };
        /// <summary>Le medaglie dell'ultimo match: un bit per ognuna, dalla numero 1.</summary>
        public ulong Medaglie => medaglie.Value;
        /// <summary>Le sottoclassi che può usare in questa stanza, un bit per ognuna. Lo decide il server.</summary>
        public int Permessi => permessi.Value;
        public bool Puo(Sottoclasse s) => Artista.Ha(permessi.Value, (int)s);
        /// <summary>I vantaggi presi con i talenti.</summary>
        public Doti Doti => doti.Value;
        GhostObject Fantasma => fantasma != null ? fantasma : fantasma = GetComponent<GhostObject>();

        /// <summary>Se è impostato, sul server il personaggio obbedisce al computer invece che al giocatore.</summary>
        public Bot Bot { get; set; }

        /// <summary>Solo sul server: ciò che il giocatore ha chiesto. Può essere incompleto o sbagliato: va sempre passato da Riempita.</summary>
        public Scelta SceltaChiesta { get; private set; }
        public Abito AbitoChiesto { get; private set; }
        /// <summary>Solo sul server: i pezzi del guardaroba che può mostrare in questa stanza.</summary>
        public Possesso Possiede { get; set; } = Possesso.SenzaConto;
        public int ProntoChiesto { get; private set; }
        public int ContinuaChiesto { get; private set; }
        public Cammino CamminoChiesto { get; private set; }

        public override void OnGhostSpawn()
        {
            tutti.Add(this);
            int istanti = Netcode.ClientServerTickRate.SimulationTickRate;
            if (istanti != Tempo.IstantiAlSecondo)
                Debug.LogError($"La rete gira a {istanti} istanti al secondo, le regole a {Tempo.IstantiAlSecondo}: le ricariche sarebbero sbagliate.");
        }

        public override void OnDestroy()
        {
            tutti.Remove(this);
            base.OnDestroy();
        }

        public override void OnGhostDespawn()
        {
            tutti.Remove(this);
            if (Locale == this) Locale = null;
        }

        // ---------- solo server ----------

        /// <summary>Decide chi è e con quali spell gioca.</summary>
        public void Configura(Scelta scelta)
        {
            sottoclasse.Value = (int)scelta.sottoclasse;
            set.Value = scelta.set;
            // Un computer ha sempre la stessa faccia per tutto il torneo. Chi cambia sottoclasse senza volerlo la trova vestita come nasce.
            Abito a = Bot != null ? Guardaroba.DiComputer(scelta.sottoclasse, new System.Random(Numero * 7919 + (int)scelta.sottoclasse)) : SceltaChiesta.sottoclasse == scelta.sottoclasse ? Sblocchi.Lecito(AbitoChiesto, (int)scelta.sottoclasse, Possiede) : default;
            (abitoA.Value, abitoB.Value) = (a.a, a.b);
        }

        public void ImpostaCammino(Cammino c) => cammino.Value = c.Codice;
        public void ImpostaDoti(Doti d) => doti.Value = d;
        public void ImpostaPronto(bool si) => pronto.Value = si;

        public void ImpostaNome(string n) => nome.Value = new FixedString32Bytes(n);
        public void ImpostaAssenza(uint fino) => assenza.Value = fino;
        public void ImpostaAspetto(int articolo) => aspetto.Value = Negozio.Trova(articolo) is { posto: Posto.Aspetto } ? articolo : 0;
        public void ImpostaPermessi(int insieme) { if (permessi.Value != insieme) permessi.Value = insieme; }
        public void ImpostaMedaglie(IEnumerable<int> prese)
        {
            ulong m = 0;
            foreach (int id in prese) m |= 1UL << (id - 1);
            medaglie.Value = m;
        }

        /// <summary>Assegna il personaggio a un incontro. Zero lo toglie di scena.</summary>
        public void ImpostaIncontro(int numero, Vector3 posizione)
        {
            incontro.Value = numero;
            partenza.Value = posizione;
            if (numero != 0) TornaAllaPartenza();
        }

        public void ImpostaSquadra(int quale, Vector3 posizione)
        {
            squadra.Value = quale;
            partenza.Value = posizione;
        }

        /// <summary>Esce dal foglio e aspetta il prossimo incontro.</summary>
        public void TogliDiScena()
        {
            incontro.Value = 0;
            transform.position = Stanza.FuoriScena(Mathf.Abs(Proprietario) % 32);
            corsa.Value = default;
        }

        /// <summary>Riporta il personaggio al punto di partenza, come nuovo.</summary>
        public void TornaAllaPartenza()
        {
            transform.position = partenza.Value;
            Vector3 centro = Arena.Centro(incontro.Value) - partenza.Value;
            centro.y = 0f;
            if (centro.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(centro);
            corsa.Value = default;
        }

        /// <summary>Passa all'arbitro lo stato di questo istante.</summary>
        public void Leggi(Combattente c)
        {
            c.a = azione.Value;
            c.s = combattente.Value;
            c.posizione = transform.position;
            c.fronte = transform.forward;
            c.bersaglio = bersaglio.Value;
            c.squadra = squadra.Value;
            c.compagno = compagno.Value;
            c.doti = doti.Value;
        }

        /// <summary>Riceve dall'arbitro lo stato deciso.</summary>
        public void Scrivi(Combattente c)
        {
            azione.Value = c.a;
            combattente.Value = c.s;
            riepilogo.Value = c.r;
            if (c.teletrasporto is not { } dove) return;
            c.teletrasporto = null;
            transform.position = dove;
            Physics.SyncTransforms();
        }

        // ---------- comandi: gira solo sul PC di chi comanda questo personaggio ----------

        (IncontroInRete incontro, int ripresa) guardatoPer;

        // A ogni match si riparte guardando il centro del foglio, dove sta l'avversario: nei turni del torneo si cambia lato.
        void GuardaIlCentro()
        {
            if (IncontroInRete.Trova(Incontro) is not { Fase: Fase.ContoAllaRovescia } i || guardatoPer == (i, i.Stato.ripresa)) return;
            Vector3 d = i.Centro - partenza.Value;
            guardatoPer = (i, i.Stato.ripresa);
            AngoloVista = AngoloAttacco = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        public override void PredictionGatherInput(PredictionGatherInputContext context)
        {
            if (Locale != this) DiventaLocale();
            GuardaIlCentro();

            ComandoGiocatore nuovo = comando.PrepareToCapture();
            nuovo.sceltaSottoclasse = (int)Scelta.sottoclasse;
            nuovo.sceltaSpell = Scelta.Codice;
            Abito mio = Armadio.Di(Scelta.sottoclasse);
            (nuovo.abitoA, nuovo.abitoB) = (mio.a, mio.b);
            nuovo.prontoPer = ProntoPer;
            nuovo.continuaPer = ContinuaPer;
            nuovo.cammino = CamminoScelto.Codice;
            nuovo.vista = AngoloVista;
            nuovo.angolo = AngoloAttacco;
            if (!ComandiSospesi) RaccogliMosse(ref nuovo);
            // Il saluto dopo la fine si fa con il foglio dei risultati già aperto.
            if (inchina.WasPressedThisFrame() && (!ComandiSospesi || IncontroInRete.Trova(Incontro) is { Fase: Fase.Finito })) nuovo.inchina.Set();
            comando.Capture(nuovo);
        }

        void RaccogliMosse(ref ComandoGiocatore nuovo)
        {
            Vector2 passo = muovi.ReadValue<Vector2>();
            if (diagonaleSinistra.IsPressed()) passo += new Vector2(-1f, 1f);
            if (diagonaleDestra.IsPressed()) passo += Vector2.one;
            nuovo.muovi = Vector2.ClampMagnitude(passo, 1f);
            nuovo.siAggrappa = salta.IsPressed();
            nuovo.bersaglio = BersaglioScelto;
            nuovo.compagno = suDiMe.IsPressed() ? -1 : CompagnoScelto;
            nuovo.mira = Mira;
            nuovo.avvicina = Avvicina;
            if (salta.WasPressedThisFrame()) nuovo.salta.Set();
            if (scatta.WasPressedThisFrame()) nuovo.scatta.Set();
            if (attacca.WasPressedThisFrame()) nuovo.attacca.Set();
            if (para.WasPressedThisFrame()) nuovo.para.Set();
            if (schiva.WasPressedThisFrame()) nuovo.schiva.Set();
            if (annulla.WasPressedThisFrame()) nuovo.annulla.Set();
            if (Squadra != 0 && chiama.WasPressedThisFrame()) nuovo.chiama.Set();
            for (int i = 0; i < spell.Length; i++)
            {
                // Lo stesso tasto annulla il lancio, anche se nel frattempo l'avversario si è allontanato.
                bool laSto = Azione.azione > 0 && Azione.posto == i + 1, combo = Combattente.comboTipo != 0 && Combattente.comboPosto == i + 1;
                if (spell[i].WasPressedThisFrame() && (laSto || combo || !FuoriPortata(i + 1))) nuovo.PremiSpell(i + 1);
            }
        }

        void DiventaLocale()
        {
            Locale = this;
            AngoloVista = AngoloAttacco = transform.eulerAngles.y;
            muovi = Tasto("Move");
            diagonaleSinistra = Tasto("DiagonaleSinistra");
            diagonaleDestra = Tasto("DiagonaleDestra");
            annulla = Tasto("Annulla");
            chiama = Tasto("Combo");
            suDiMe = Tasto("Spiega");
            inchina = Tasto("Inchino");
            salta = Tasto("Jump");
            scatta = Tasto("Sprint");
            attacca = Tasto("Attack");
            para = Tasto("Para");
            schiva = Tasto("Schiva");
            spell = System.Array.ConvertAll(NomiSpell, Tasto);
        }

        static InputAction Tasto(string nome)
        {
            InputAction a = InputSystem.actions.FindAction("Player/" + nome, true);
            a.Enable();
            return a;
        }

        // ---------- simulazione: gira sul server e sul client che prevede, anche più volte per lo stesso istante ----------

        public override void PredictionUpdate(PredictionUpdateContext context)
        {
            if (controller == null) controller = GetComponent<CharacterController>();
            ComandoGiocatore c = comando.GetForCurrentTick();

            // Se il server è in affanno la rete unisce più istanti: qui si contano comunque uno per uno.
            int istanti = Mathf.Max(1, Mathf.RoundToInt(context.TickedDeltaTime * Tempo.IstantiAlSecondo));
            uint ultimo = Netcode.Tick.TickIndexForValidTick;
            for (int i = 0; i < istanti; i++) Istante(c, ultimo - (uint)(istanti - 1 - i), i == 0);
        }

        void Istante(ComandoGiocatore c, uint ora, bool primo)
        {
            StatoAzione a = azione.Value;
            StatoCombattente s = combattente.Value;
            StatoMovimento m = corsa.Value;

            Ripulisci(ref c);
            Vector3 direzione = Movimento.Direzione(c.muovi, c.vista);
            var richiesta = new RichiestaMovimento
            {
                direzione = direzione,
                scatta = primo && c.scatta.IsSet,
                salta = primo && c.salta.IsSet,
                siAggrappa = c.siAggrappa,
                avvicina = c.avvicina
            };
            var ordine = new ComandoCombattimento
            {
                attacca = primo && c.attacca.IsSet,
                para = primo && c.para.IsSet,
                schiva = primo && c.schiva.IsSet,
                spell = primo ? c.SpellPremuta() : 0,
                annulla = primo && c.annulla.IsSet,
                chiama = primo && c.chiama.IsSet,
                inchina = primo && c.inchina.IsSet,
                mira = c.mira,
                angolo = c.angolo,
                direzione = direzione
            };
            int scelto = c.bersaglio;
            if (IsServer)
            {
                SceltaChiesta = Scelta.Da(c.sceltaSottoclasse, c.sceltaSpell);
                AbitoChiesto = new Abito { a = c.abitoA, b = c.abitoB };
                ProntoChiesto = c.prontoPer;
                ContinuaChiesto = c.continuaPer;
                CamminoChiesto = Cammino.Da(c.cammino);
            }
            // Fuori dagli incontri non c'è niente da calcolare, nemmeno la caduta. Lo stesso per chi è già stato tolto dal foglio.
            if (incontro.Value == 0 || squadra.Value != 0 && s.vita <= 0f && transform.position.y < Arena.QuotaEliminazione - 10f) return;
            compagno.Value = c.compagno;
            // Chi ha perso la connessione resta fermo: i suoi ultimi comandi non valgono più.
            if (assenza.Value != 0 || IncontroInRete.Trova(incontro.Value) is { } i && i.StaEntrando(ora, out _)) { richiesta = default; ordine = default; }
            if (Bot != null) IncontroInRete.Trova(Incontro)?.FaiDecidere(this, ora, ref richiesta, ref ordine, ref scelto);

            EseguiAzioni(ref a, s, ordine, ora);

            // Chi era nella lava quando è diventata roccia ne esce in cima: uguale sul server e su chi prevede.
            EntitaInRete.Assesta(incontro.Value, ora);
            Vector3 qui = transform.position;
            if (EntitaInRete.Rialza(incontro.Value, ora, ref qui)) { transform.position = qui; m.velocita.y = 0f; }

            // La rete può aver riportato indietro la posizione: il CharacterController se ne accorge solo così.
            Physics.SyncTransforms();
            richiesta.fronte = transform.forward;
            Vector3 cerca = richiesta.direzione.sqrMagnitude > 0.01f ? richiesta.direzione.normalized : transform.forward;
            richiesta.pareteDavanti = richiesta.siAggrappa && PareteDavanti(cerca);
            Sumi.Regole.Azioni.Vincola(ref richiesta, a, s, ora, doti.Value);

            Vector3 spostamento = Movimento.Avanza(ref m, richiesta, parametri, ora, Tempo.Istante);
            m.aTerra = (controller.Move(spostamento) & CollisionFlags.Below) != 0;
            Gira(a, s, richiesta.direzione, ora);

            azione.Value = a;
            corsa.Value = m;
            bersaglio.Value = scelto;
        }

        // I comandi arrivano da fuori: un numero impossibile finirebbe nelle posizioni di tutti.
        void Ripulisci(ref ComandoGiocatore c)
        {
            static bool Buono(float x) => float.IsFinite(x) && Mathf.Abs(x) < 100000f;
            if (!Buono(c.muovi.x) || !Buono(c.muovi.y)) c.muovi = default;
            if (!Buono(c.vista)) c.vista = 0f;
            if (!Buono(c.angolo)) c.angolo = 0f;
            if (!Buono(c.mira.x) || !Buono(c.mira.y) || !Buono(c.mira.z)) c.mira = transform.position;
        }

        void EseguiAzioni(ref StatoAzione a, in StatoCombattente s, ComandoCombattimento ordine, uint ora) =>
            Sumi.Regole.Azioni.Avanza(ref a, s, ordine, Sottoclasse, set.Value, ora, doti.Value);

        void Gira(in StatoAzione a, in StatoCombattente s, Vector3 direzione, uint ora)
        {
            if (s.Bloccato(ora) || ora < s.spintaFino) return;
            Quaternion verso;
            if (a.azione != 0) verso = Quaternion.Euler(0f, a.angolo, 0f);
            else if (direzione.sqrMagnitude > 0.01f) verso = Quaternion.LookRotation(direzione);
            else return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, verso, velocitaRotazione * Tempo.Istante);
        }

        // Cerca all'altezza dei piedi, così la presa dura finché non si è superato il bordo.
        bool PareteDavanti(Vector3 verso)
        {
            float raggio = controller.radius * 0.8f;
            Vector3 piedi = transform.position + Vector3.up * (raggio + 0.05f);
            float distanza = controller.radius - raggio + controller.skinWidth + PortataParete;
            return Physics.SphereCast(piedi, raggio, verso, out RaycastHit urto, distanza, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(urto.normal.y) < 0.3f
                && urto.collider is not CharacterController;
        }
    }
}
