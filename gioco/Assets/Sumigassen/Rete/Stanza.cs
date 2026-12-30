using System.Collections.Generic;
using Sumi.Regole;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Sumi.Rete
{
    public enum Modo { Duello, Torneo }

    /// <summary>
    /// Sul server: chi c'è nella stanza. Fa entrare chi si presenta, tiene il posto per 20 secondi a chi perde la connessione
    /// e chiama il computer quando serve.
    /// </summary>
    public class Stanza : MonoBehaviour
    {
        /// <summary>Va aumentata quando due copie del gioco non possono più giocare insieme.</summary>
        public const int Versione = 1;
        public const float SecondiPerRientrare = 20f;
        /// <summary>Il computer occupa posti con numeri che nessuna connessione può avere: -1, -2 e così via.</summary>
        public const int Computer = -1;
        const float BravuraComputer = 0.45f;
        const float SecondiPerPresentarsi = 5f;

        [SerializeField] GameObject prefabGiocatore;
        [SerializeField] GameObject prefabIncontro;

        public sealed class Partecipante
        {
            /// <summary>Numero della connessione, negativo se è il computer, zero se ora è scollegato.</summary>
            public int connessione;
            public ulong identita;
            public string nome;
            public int posto;
            public PersonaggioInRete personaggio;
            public bool Umano => identita != 0;
        }

        readonly List<Partecipante> partecipanti = new();
        readonly Dictionary<int, float> daPresentare = new();
        IncontroInRete incontro;

        public Modo Modo { get; private set; }
        public int ArenaScelta { get; private set; }
        public IReadOnlyList<Partecipante> Partecipanti => partecipanti;
        public GameObject PrefabIncontro => prefabIncontro;

        /// <summary>Vero mentre i posti sono fissati: chi cade può solo rientrare, nessun altro può entrare.</summary>
        bool InGioco => incontro != null && incontro.Fase is Fase.ContoAllaRovescia or Fase.InCorso;

        void OnEnable() => Netcode.OnConnectionEvent += QuandoCambiaUnaConnessione;
        void OnDisable() => Netcode.OnConnectionEvent -= QuandoCambiaUnaConnessione;

        public void Apri(Modo modo)
        {
            Modo = modo;
            ArenaScelta = 0;
            partecipanti.Clear();
            daPresentare.Clear();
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
            // Finito il match, chi non è rientrato lascia il posto.
            if (Modo == Modo.Duello && !InGioco)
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

            Rifiuto motivo = p.versione != Versione ? Rifiuto.VersioneDiversa : PostiLiberi() ? Rifiuto.Nessuno : Rifiuto.StanzaPiena;
            if (motivo != Rifiuto.Nessuno) { Rifiuta(connessione, motivo); return; }

            string nome = Ripulisci(p.nome.ToString());
            if (Modo == Modo.Duello) Togli(partecipanti.Find(x => !x.Umano));
            Partecipante nuovo = Metti(numero, p.identita, nome);
            nuovo.personaggio.GetComponent<GhostObject>().OwnerNetworkId = connessione.NetworkId;
        }

        bool PostiLiberi()
        {
            if (InGioco) return false;
            int umani = 0;
            foreach (Partecipante p in partecipanti) if (p.Umano) umani++;
            return umani < 2;
        }

        static void Rifiuta(Connection c, Rifiuto motivo) => Netcode.RPC.Invoke(new Diniego { motivo = (int)motivo }, c);

        /// <summary>Un nome arriva da fuori: si tolgono i segni che l'interfaccia leggerebbe come comandi.</summary>
        public static string Ripulisci(string nome)
        {
            var b = new System.Text.StringBuilder();
            foreach (char c in nome ?? "") if (b.Length < 14 && (char.IsLetterOrDigit(c) || c is ' ' or '_' or '-' or '.' or '\'')) b.Append(c);
            string s = b.ToString().Trim();
            return s.Length > 0 ? s : "Senza nome";
        }

        void Uscito(int connessione)
        {
            daPresentare.Remove(connessione);
            Partecipante p = partecipanti.Find(x => x.connessione == connessione && x.Umano);
            if (p == null) return;
            if (!InGioco) { Togli(p); return; }
            // Il personaggio resta lì, fermo, e può essere colpito.
            p.connessione = 0;
            p.personaggio.GetComponent<GhostObject>().OwnerNetworkId = new NetworkId { Value = Computer - 100 };
            p.personaggio.ImpostaAssenza(Netcode.Tick.TickIndexForValidTick + Tempo.Istanti(SecondiPerRientrare));
        }

        Partecipante Metti(int connessione, ulong identita, string nome)
        {
            if (incontro == null)
            {
                incontro = Instantiate(prefabIncontro).GetComponent<IncontroInRete>();
                incontro.Prepara(1, ArenaScelta, daSolo: true);
            }
            int posto = PrimoPostoLibero();
            var nuovo = new Partecipante { connessione = connessione, identita = identita, nome = nome, posto = posto };
            nuovo.personaggio = Crea(nome, 1, incontro.Partenza(posto));
            partecipanti.Add(nuovo);
            return nuovo;
        }

        PersonaggioInRete Crea(string nome, int quale, Vector3 partenza)
        {
            GameObject g = Instantiate(prefabGiocatore, partenza, Quaternion.identity);
            var p = g.GetComponent<PersonaggioInRete>();
            p.ImpostaNome(nome);
            p.ImpostaIncontro(quale, partenza);
            // Un punto di partenza valido: poi decide il giocatore nella schermata di scelta.
            p.Configura(default(Scelta).Riempita());
            return p;
        }

        void Togli(Partecipante p)
        {
            if (p == null || !partecipanti.Remove(p)) return;
            if (p.personaggio != null) Destroy(p.personaggio.gameObject);
        }

        int PrimoPostoLibero()
        {
            int posto = 0;
            while (partecipanti.Exists(p => p.posto == posto)) posto++;
            return posto;
        }

        // ---------- ordini di chi ha aperto la stanza ----------

        public void Esegui(int connessione, Ordine ordine)
        {
            Partecipante capo = partecipanti.Find(p => p.Umano);
            if (capo == null || capo.connessione != connessione) return;
            if (ordine == Ordine.Computer) CambiaComputer();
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
        public bool Vuota => !partecipanti.Exists(p => p.Umano);
    }
}
