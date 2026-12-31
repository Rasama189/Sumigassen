using System.Collections.Generic;
using Sumi.Regole;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Sumi.Rete
{
    public enum Modo { Duello, Torneo, DueControDue, TreControTre, TorneoDue, TorneoTre }

    public static class Modi
    {
        /// <summary>Quanti giocatori per squadra.</summary>
        public static int Taglia(this Modo m) => m is Modo.DueControDue or Modo.TorneoDue ? 2 : m is Modo.TreControTre or Modo.TorneoTre ? 3 : 1;
        public static bool ETorneo(this Modo m) => m is Modo.Torneo or Modo.TorneoDue or Modo.TorneoTre;
        /// <summary>Una partita sola tra due squadre. I tornei a squadre non contano: hanno le loro regole.</summary>
        public static bool ASquadre(this Modo m) => m is Modo.DueControDue or Modo.TreControTre;
        public static int Posti(this Modo m) => m.ETorneo() ? Tabellone.Posti(m.Taglia()) : m.Taglia() * 2;
        /// <summary>Il nome che usano la portineria e la riga di comando.</summary>
        public static string Nome(this Modo m) => m switch { Modo.Torneo => "torneo", Modo.TorneoDue => "torneo2", Modo.TorneoTre => "torneo3", Modo.DueControDue => "squadre2", Modo.TreControTre => "squadre3", _ => "duello" };
        public static Modo Da(string nome) => nome switch { "torneo" => Modo.Torneo, "torneo2" => Modo.TorneoDue, "torneo3" => Modo.TorneoTre, "squadre2" => Modo.DueControDue, "squadre3" => Modo.TreControTre, _ => Modo.Duello };
    }

    /// <summary>
    /// Sul server: chi c'è nella stanza. Fa entrare chi si presenta, tiene il posto per 20 secondi a chi perde la connessione
    /// e chiama il computer quando serve.
    /// </summary>
    public class Stanza : MonoBehaviour
    {
        /// <summary>Va aumentata quando due copie del gioco non possono più giocare insieme.</summary>
        public const int Versione = 10;
        public const float SecondiPerRientrare = 20f;
        /// <summary>Il computer occupa posti con numeri che nessuna connessione può avere: -1, -2 e così via.</summary>
        public const int Computer = -1;
        const float BravuraComputer = 0.45f;
        const float SecondiPerPresentarsi = 7f;
        /// <summary>In una partita trovata in coda, quanto si aspetta chi non si è ancora collegato.</summary>
        const float SecondiPerGliAttesi = 25f;

        [SerializeField] GameObject prefabGiocatore;
        [SerializeField] GameObject prefabIncontro;
        [SerializeField] GameObject prefabTorneo;

        public sealed class Partecipante
        {
            /// <summary>Numero della connessione, negativo se è il computer, zero se ora è scollegato.</summary>
            public int connessione;
            public ulong identita;
            public string nome;
            /// <summary>Il conto a cui vanno i premi, se ne ha uno.</summary>
            public string conto;
            /// <summary>Le sottoclassi che possiede, un bit per ognuna.</summary>
            public int possedute = Artista.SenzaConto;
            /// <summary>I pezzi del guardaroba che possiede.</summary>
            public Possesso guardaroba = Possesso.SenzaConto;
            public int posto;
            public PersonaggioInRete personaggio;
            public bool Umano => identita != 0;
        }

        readonly List<Partecipante> partecipanti = new();
        readonly Dictionary<int, float> daPresentare = new();
        IncontroInRete incontro;
        TorneoInRete torneo;

        // I posti vuoti del torneo vanno a computer dichiarati: il nome lo dice subito.
        static readonly string[] NomiComputer = { "Pennino", "Macchia", "Sfumino", "Gomma", "Righello", "Compasso", "Grafite", "Tempera", "Pastello", "Calamaio", "Ritaglio", "Bozza", "Scarabeo", "Cornice", "Velina", "Puntina", "Timbro", "Taglierino", "Spillo", "Graffetta", "Fermaglio", "Acquerello", "Ghirigoro", "Quaderno" };

        public Modo Modo { get; private set; }
        public int ArenaScelta { get; private set; }
        /// <summary>Quanti giocatori ha messo insieme la coda. Zero se la stanza l'ha aperta un giocatore.</summary>
        public int Attesi { get; set; }
        bool avviata;
        float primoEntrato = -1f;
        public IReadOnlyList<Partecipante> Partecipanti => partecipanti;
        public GameObject PrefabIncontro => prefabIncontro;

        /// <summary>Vero mentre i posti sono fissati: chi cade può solo rientrare, nessun altro può entrare.</summary>
        bool InGioco => Modo.ETorneo() ? torneo != null && torneo.Fase != FaseTorneo.Iscrizione : incontro != null && incontro.Fase is Fase.ContoAllaRovescia or Fase.InCorso;

        /// <summary>
        /// Vero finché il posto di chi è caduto va tenuto. Nel duello dura anche per la schermata finale: se il personaggio sparisse subito,
        /// chi è rimasto non vedrebbe di aver vinto.
        /// </summary>
        bool PostiTenuti => InGioco || !Modo.ETorneo() && incontro != null && incontro.Fase == Fase.Finito;

        void OnEnable() => Netcode.OnConnectionEvent += QuandoCambiaUnaConnessione;
        void OnDisable() => Netcode.OnConnectionEvent -= QuandoCambiaUnaConnessione;

        public void Apri(Modo modo)
        {
            Modo = modo;
            ArenaScelta = Random.Range(0, Arene.Tutte.Count);
            Attesi = 0;
            avviata = false;
            primoEntrato = -1f;
            partecipanti.Clear();
            daPresentare.Clear();
        }

        // ---------- partite trovate in coda e premi ----------

        // Nessuno ha aperto questa stanza, quindi nessuno deve premere Comincia: si parte da soli.
        void AvviaDaSola()
        {
            if (Attesi == 0 || avviata) return;
            int umani = 0;
            foreach (Partecipante p in partecipanti) if (p.Umano && p.connessione != 0) umani++;
            if (umani == 0) return;
            if (primoEntrato < 0f) primoEntrato = Time.unscaledTime;
            if (umani < Attesi && Time.unscaledTime - primoEntrato < SecondiPerGliAttesi) return;
            avviata = true;
            if (Modo.ETorneo()) CominciaTorneo();
            else if (Modo.ASquadre()) CominciaSquadre();
            else if (partecipanti.Count == 1) CambiaComputer();
        }

        async void Riconosci(Partecipante p, string biglietto)
        {
            if (string.IsNullOrEmpty(biglietto) || Anagrafe.Attuale == null) return;
            Anagrafe.Chi chi = await Anagrafe.Attuale.Verifica(biglietto);
            if (this != null && chi != null) Riconosci(p, chi.id, chi.nome, chi.aspetto, chi.possedute, new Possesso { livello = chi.livello, possedute = chi.possedute, pezzi = chi.pezzi, medaglie = chi.medaglie });
        }

        void Riconosci(Partecipante p, string conto, string nome, int aspetto, int possedute, Possesso guardaroba)
        {
            // Lo stesso conto non può prendere i premi due volte nella stessa stanza.
            if (!partecipanti.Contains(p) || p.personaggio == null || partecipanti.Exists(x => x != p && x.conto == conto)) return;
            p.conto = conto;
            p.nome = nome;
            p.personaggio.ImpostaNome(nome);
            p.personaggio.ImpostaAspetto(aspetto);
            p.guardaroba = guardaroba;
            if (possedute != 0) p.possedute = possedute;
        }

        /// <summary>Chi ospita dal suo PC non ha bisogno del biglietto: sa già chi è.</summary>
        public void RiconosciOspite(int connessione)
        {
            Partecipante io = partecipanti.Find(p => p.connessione == connessione);
            if (io != null && Anagrafe.Attuale?.Io is { } mio) Riconosci(io, mio.id, mio.nome, mio.InUso(Posto.Aspetto), mio.possedute, mio.Possiede());
        }

        // Da soli contro il computer si provano tutte le sottoclassi. Appena c'è un'altra persona, o se la partita viene dalla coda, valgono solo le proprie.
        void DaiPermessi()
        {
            int umani = 0;
            foreach (Partecipante p in partecipanti) if (p.Umano) umani++;
            foreach (Partecipante p in partecipanti)
            {
                if (p.personaggio == null) continue;
                bool prova = !p.Umano || umani == 1 && Attesi == 0;
                p.personaggio.ImpostaPermessi(prova ? Artista.TutteQuante : p.possedute);
                p.personaggio.Possiede = prova ? Possesso.Tutto : p.guardaroba;
            }
        }

        /// <summary>Con una sottoclasse provata e non propria si gioca, ma non si guadagna.</summary>
        bool InProva(PersonaggioInRete p) => partecipanti.Find(x => x.personaggio == p) is { Umano: true } x && !Artista.Ha(x.possedute, (int)p.Sottoclasse);

        string ContoDi(PersonaggioInRete p) => partecipanti.Find(x => x.personaggio == p)?.conto;

        void Racconta(string numero, string modo, int umani, List<Anagrafe.Risultato> giocatori)
        {
            if (giocatori.Count > 0 && Anagrafe.Attuale != null)
                Anagrafe.Attuale.Racconta(new Anagrafe.Partita { numero = numero, modo = modo, umani = umani, classificata = Attesi > 0, giocatori = giocatori.ToArray() });
        }

        void Racconta(IncontroInRete i)
        {
            var g = new List<Anagrafe.Risultato>();
            int umani = 0;
            foreach (var (p, f) in i.Fatti)
            {
                if (p == null) continue;
                if (p.Bot == null) umani++;
                if (ContoDi(p) is { } conto && !InProva(p)) g.Add(new Anagrafe.Risultato { id = conto, vinto = f.vinto, abbandono = f.abbandono, medaglie = Medaglie.DelMatch(f).ToArray() });
            }
            Racconta(System.Guid.NewGuid().ToString("N"), Modo.Nome(), umani, g);
        }

        public void RaccontaTorneo(string numero, int umani, PersonaggioInRete p, FattiTorneo f, List<int> medaglie, List<PersonaggioInRete> battuti, List<PersonaggioInRete> eliminatoDa, bool abbandono)
        {
            if (ContoDi(p) is not { } conto || InProva(p)) return;
            Racconta($"{numero}.{conto}", Modo.Nome(), umani, new List<Anagrafe.Risultato>
            {
                new() { id = conto, abbandono = abbandono, turno = f.turno, campione = f.campione, medaglie = medaglie.ToArray(), battuti = battuti.ConvertAll(ContoDi).FindAll(c => c != null).ToArray(), eliminatoDa = eliminatoDa.ConvertAll(ContoDi).Find(c => c != null) }
            });
        }

        public void RaccontaPrimati(string numero, int umani, Dictionary<PersonaggioInRete, List<int>> premi)
        {
            var g = new List<Anagrafe.Risultato>();
            foreach (var (p, medaglie) in premi) if (ContoDi(p) is { } conto && !InProva(p)) g.Add(new Anagrafe.Risultato { id = conto, medaglie = medaglie.ToArray() });
            Racconta(numero + ".primati", "primati", umani, g);
        }

        void QuandoCambiaUnaConnessione(Connection connessione, NetcodeConnectionEvent evento)
        {
            if (!connessione.World.IsServer()) return;
            if (evento.State == ConnectionState.State.Disconnected) Uscito(evento.Id.Value);
            else if (evento.State == ConnectionState.State.Connected && !Presente(connessione.NetworkId.Value)) daPresentare[connessione.NetworkId.Value] = Time.unscaledTime;
        }

        bool Presente(int connessione) => partecipanti.Exists(p => p.connessione == connessione);

        void Update()
        {
            if (!Netcode.IsServerRole) return;
            foreach (Connection c in Netcode.AllConnections)
            {
                foreach (Presentazione p in Netcode.RPC.Query<Presentazione>(c)) Entra(c, p);
                foreach (OrdineStanza o in Netcode.RPC.Query<OrdineStanza>(c)) Esegui(c.NetworkId.Value, (Ordine)o.cosa);
                // Chi si collega e non dice chi è non può restare a occupare la porta.
                if (daPresentare.TryGetValue(c.NetworkId.Value, out float da) && Time.unscaledTime - da > SecondiPerPresentarsi) c.RequestDisconnect();
            }
            DaiPermessi();
            AvviaDaSola();
            // Se chi ha aperto il torneo se ne va, comanda il prossimo entrato.
            Partecipante capo = Attesi > 0 ? null : partecipanti.Find(p => p.Umano);
            if (torneo != null && capo?.personaggio != null && torneo.Stato.capo != capo.personaggio.Numero) torneo.ImpostaCapo(capo.personaggio.Numero);
            // Chiusa la schermata finale, chi non è rientrato lascia il posto.
            if (!Modo.ETorneo() && !PostiTenuti)
                for (int i = partecipanti.Count - 1; i >= 0; i--) if (partecipanti[i].connessione == 0) Togli(partecipanti[i]);
        }

        // ---------- entrare e uscire ----------

        public void Entra(Connection connessione, Presentazione p)
        {
            int numero = connessione.NetworkId.Value;
            daPresentare.Remove(numero);
            if (Presente(numero) || p.identita == 0) return;

            Partecipante vecchio = partecipanti.Find(x => x.identita == p.identita);
            if (vecchio != null)
            {
                if (vecchio.connessione != 0) { Rifiuta(connessione, Rifiuto.GiaDentro); return; }
                vecchio.connessione = numero;
                vecchio.personaggio.GetComponent<GhostObject>().OwnerNetworkId = connessione.NetworkId;
                vecchio.personaggio.ImpostaAssenza(0);
                return;
            }

            Rifiuto motivo = p.versione != Versione ? Rifiuto.VersioneDiversa : PostiLiberi() ? Rifiuto.Nessuno : Modo.ETorneo() && InGioco ? Rifiuto.TorneoCominciato : Rifiuto.StanzaPiena;
            if (motivo != Rifiuto.Nessuno) { Rifiuta(connessione, motivo); return; }

            string nome = Ripulisci(p.nome.ToString());
            // Un giocatore vero prende il posto del computer.
            if (Modo == Modo.Duello || Modo.ASquadre() && partecipanti.Count >= Modo.Taglia() * 2) Togli(partecipanti.Find(x => !x.Umano));
            Partecipante nuovo = Metti(numero, p.identita, nome);
            nuovo.personaggio.GetComponent<GhostObject>().OwnerNetworkId = connessione.NetworkId;
            Riconosci(nuovo, p.biglietto.ToString());
        }

        bool PostiLiberi()
        {
            if (InGioco) return false;
            int umani = 0;
            foreach (Partecipante p in partecipanti) if (p.Umano) umani++;
            return umani < Modo.Posti();
        }

        // Il messaggio ha qualche secondo per arrivare, poi il collegamento si chiude: chi non entra non resta a guardare.
        void Rifiuta(Connection c, Rifiuto motivo)
        {
            Netcode.RPC.Invoke(new Diniego { motivo = (int)motivo }, c);
            daPresentare[c.NetworkId.Value] = Time.unscaledTime;
        }

        /// <summary>Un nome arriva da fuori: si tolgono i segni che l'interfaccia leggerebbe come comandi.</summary>
        public static string Ripulisci(string nome)
        {
            var b = new System.Text.StringBuilder();
            foreach (char c in nome ?? "") if (b.Length < 14 && (char.IsLetterOrDigit(c) || c is ' ' or '_' or '-' or '.' or '\'')) b.Append(c);
            string s = b.ToString().Trim();
            // Il computer si dichiara nel nome: nessun giocatore può spacciarsi per lui.
            while (s.StartsWith("Bot", System.StringComparison.OrdinalIgnoreCase) && (s.Length == 3 || !char.IsLetter(s[3]))) s = s[3..].Trim();
            // In rete ci sono 29 byte: le lettere non latine ne occupano più di uno.
            while (System.Text.Encoding.UTF8.GetByteCount(s) > 28) s = s[..^1];
            return s.Length > 0 ? s : "Senza nome";
        }

        void Uscito(int connessione)
        {
            daPresentare.Remove(connessione);
            Partecipante p = partecipanti.Find(x => x.connessione == connessione && x.Umano);
            if (p == null) return;
            if (!PostiTenuti) { Togli(p); return; }
            // Il personaggio resta lì, fermo, e può essere colpito.
            p.connessione = 0;
            p.personaggio.GetComponent<GhostObject>().OwnerNetworkId = new NetworkId { Value = Computer - 100 };
            // Nel torneo, tra un incontro e l'altro, si può rientrare con calma: il conto parte quando tocca a lui.
            if (p.personaggio.Incontro != 0) p.personaggio.ImpostaAssenza(Netcode.Tick.TickIndexForValidTick + Tempo.Istanti(SecondiPerRientrare));
        }

        /// <summary>Vero se è il personaggio di un giocatore che ora non è collegato.</summary>
        public bool Scollegato(PersonaggioInRete p) => partecipanti.Exists(x => x.personaggio == p && x.Umano && x.connessione == 0);

        Partecipante Metti(int connessione, ulong identita, string nome)
        {
            int posto = PrimoPostoLibero(sparsi: Attesi > 0 && identita != 0);
            var nuovo = new Partecipante { connessione = connessione, identita = identita, nome = nome, posto = posto };
            partecipanti.Add(nuovo);
            if (Modo.ETorneo())
            {
                if (torneo == null) { torneo = Instantiate(prefabTorneo).GetComponent<TorneoInRete>(); torneo.Prepara(this, 0, Modo.Taglia()); }
                // In attesa sta fuori scena: entra in campo quando comincia il suo incontro.
                nuovo.personaggio = Crea(nome, 0, FuoriScena(posto));
                SegnaSquadra(nuovo);
                return nuovo;
            }
            if (incontro == null)
            {
                incontro = Instantiate(prefabIncontro).GetComponent<IncontroInRete>();
                incontro.Prepara(1, ArenaScelta, daSolo: true, Modo.Taglia());
                incontro.Concluso += Racconta;
            }
            nuovo.personaggio = Crea(nome, 1, incontro.Partenza(posto));
            if (Modo.ASquadre()) nuovo.personaggio.ImpostaSquadra(posto % 2 + 1, incontro.Partenza(posto));
            return nuovo;
        }

        // I posti pari sono la prima squadra, i dispari la seconda. Se di là è tutto pieno si fa cambio con un computer.
        void CambiaSquadra(Partecipante chi)
        {
            if (chi != null && Modo.ETorneo() && Modo.Taglia() > 1 && !InGioco) { ProssimaSquadra(chi); return; }
            if (chi == null || !Modo.ASquadre() || InGioco || incontro == null) return;
            int altra = 1 - chi.posto % 2;
            for (int posto = altra; posto < Modo.Taglia() * 2; posto += 2)
            {
                Partecipante occupa = partecipanti.Find(p => p.posto == posto);
                if (occupa != null && occupa.Umano) continue;
                if (occupa != null) Siedi(occupa, chi.posto);
                Siedi(chi, posto);
                return;
            }

            void Siedi(Partecipante p, int posto)
            {
                p.posto = posto;
                p.personaggio.ImpostaSquadra(posto % 2 + 1, incontro.Partenza(posto));
                p.personaggio.TornaAllaPartenza();
            }
        }

        // Durante le iscrizioni di un torneo a squadre la squadra si legge dal personaggio: si contano da 1.
        void SegnaSquadra(Partecipante p)
        {
            if (Modo.Taglia() > 1) p.personaggio.ImpostaSquadra(p.posto / Modo.Taglia() + 1, FuoriScena(p.posto));
        }

        // Si passa alla squadra dopo che ha ancora un posto, e dall'ultima si torna alla prima.
        void ProssimaSquadra(Partecipante chi)
        {
            int taglia = Modo.Taglia(), mia = chi.posto / taglia;
            for (int passo = 1; passo < Tabellone.Squadre; passo++)
                for (int k = 0; k < taglia; k++)
                {
                    int posto = (mia + passo) % Tabellone.Squadre * taglia + k;
                    if (partecipanti.Exists(p => p.posto == posto)) continue;
                    chi.posto = posto;
                    SegnaSquadra(chi);
                    return;
                }
        }

        // Riempie i posti vuoti con computer dichiarati: da qui si passa alla scelta delle spell.
        void CominciaSquadre()
        {
            if (!Modo.ASquadre() || InGioco) return;
            var caso = new System.Random();
            var nomi = new List<string>(NomiComputer);
            for (int n = 1; partecipanti.Count < Modo.Taglia() * 2; n++)
            {
                int quale = caso.Next(nomi.Count);
                Partecipante bot = Metti(-n, 0, "Bot " + nomi[quale]);
                nomi.RemoveAt(quale);
                bot.personaggio.GetComponent<GhostObject>().OwnerNetworkId = new NetworkId { Value = -n };
                bot.personaggio.Bot = new Bot(BravuraComputer + 0.15f * (float)caso.NextDouble(), caso.Next());
            }
        }

        /// <summary>Dove aspetta chi non sta giocando: lontano da ogni foglio.</summary>
        public static Vector3 FuoriScena(int posto) => new(posto * 3f, -300f, 0f);

        PersonaggioInRete Crea(string nome, int quale, Vector3 partenza)
        {
            GameObject g = Instantiate(prefabGiocatore, partenza, Quaternion.identity);
            var p = g.GetComponent<PersonaggioInRete>();
            p.ImpostaNome(nome);
            p.ImpostaIncontro(quale, partenza);
            p.ImpostaPermessi(Artista.SenzaConto);
            // Un punto di partenza valido: poi decide il giocatore nella schermata di scelta.
            p.Configura(default(Scelta).Riempita());
            return p;
        }

        void Togli(Partecipante p)
        {
            if (p == null || !partecipanti.Remove(p)) return;
            if (p.personaggio != null) Destroy(p.personaggio.gameObject);
        }

        // Gli amici che entrano insieme finiscono nella stessa squadra. Chi arriva dalla coda invece si sparge: una persona per squadra, poi la seconda.
        int PrimoPostoLibero(bool sparsi)
        {
            int posto = 0, taglia = Modo.Taglia();
            if (sparsi && Modo.ETorneo() && taglia > 1)
                for (int i = 0; i < Modo.Posti(); i++)
                {
                    posto = i % Tabellone.Squadre * taglia + i / Tabellone.Squadre;
                    if (!partecipanti.Exists(p => p.posto == posto)) return posto;
                }
            posto = 0;
            while (partecipanti.Exists(p => p.posto == posto)) posto++;
            return posto;
        }

        // ---------- ordini di chi ha aperto la stanza ----------

        public void Esegui(int connessione, Ordine ordine)
        {
            if (ordine == Ordine.CambiaSquadra) { CambiaSquadra(partecipanti.Find(p => p.Umano && p.connessione == connessione)); return; }
            // In una partita trovata in coda non comanda nessuno.
            if (Attesi > 0) return;
            Partecipante capo = partecipanti.Find(p => p.Umano);
            if (capo == null || capo.connessione != connessione) return;
            if (ordine == Ordine.Computer) CambiaComputer();
            if (ordine == Ordine.CominciaSquadre) CominciaSquadre();
            if (ordine == Ordine.CominciaTorneo && Modo.ETorneo() && torneo != null) CominciaTorneo();
        }

        // Riempie i posti vuoti con il computer e parte. Se il torneo è finito, lo stesso ordine riapre le iscrizioni.
        void CominciaTorneo()
        {
            if (torneo.Fase == FaseTorneo.Finito)
            {
                for (int i = partecipanti.Count - 1; i >= 0; i--) if (partecipanti[i].connessione <= 0) Togli(partecipanti[i]);
                ArenaScelta = Random.Range(0, Arene.Tutte.Count);
                torneo.Ricomincia();
                return;
            }
            if (torneo.Fase != FaseTorneo.Iscrizione) return;
            var caso = new System.Random();
            var nomi = new List<string>(NomiComputer);
            for (int n = 1; partecipanti.Count < Modo.Posti(); n++)
            {
                int quale = caso.Next(nomi.Count);
                Partecipante bot = Metti(-n, 0, "Bot " + nomi[quale]);
                nomi.RemoveAt(quale);
                bot.personaggio.GetComponent<GhostObject>().OwnerNetworkId = new NetworkId { Value = -n };
                bot.personaggio.Bot = new Bot(0.35f + 0.35f * (float)caso.NextDouble(), caso.Next());
            }
            // A squadre conta il posto, che dice con chi si sta. Da soli conta chi è arrivato prima.
            var iscritti = new List<Partecipante>(partecipanti);
            if (Modo.Taglia() > 1) iscritti.Sort((a, b) => a.posto.CompareTo(b.posto));
            torneo.Comincia(iscritti.ConvertAll(p => p.personaggio), Netcode.Tick.TickIndexForValidTick);
        }

        /// <summary>Chiama o manda via l'avversario di prova.</summary>
        void CambiaComputer()
        {
            if (Modo != Modo.Duello || InGioco) return;
            Partecipante computer = partecipanti.Find(p => !p.Umano);
            if (computer != null) { Togli(computer); return; }
            if (partecipanti.Count >= 2) return;
            Partecipante nuovo = Metti(Computer, 0, "Computer");
            nuovo.personaggio.GetComponent<GhostObject>().OwnerNetworkId = new NetworkId { Value = Computer };
            nuovo.personaggio.Bot = new Bot(BravuraComputer, System.Environment.TickCount);
        }

        /// <summary>Il server vede da qui se la stanza si è svuotata.</summary>
        public bool Vuota => !partecipanti.Exists(p => p.Umano && p.connessione != 0);
    }
}
