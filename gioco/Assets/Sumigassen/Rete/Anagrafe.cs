using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>
    /// Parla con il servizio degli account: chi sono, amici, coda, negozio e premi. Senza account il gioco funziona lo stesso.
    /// Su un nostro server di gioco serve invece a controllare i biglietti e a raccontare com'è finita.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class Anagrafe : MonoBehaviour
    {
        // I nomi sono quelli che usa il servizio: JsonUtility li cerca uguali.
        [Serializable] public class Presa { public int id, quante; }
        [Serializable] public class Posizione { public int punti, lega; public string nome; public bool piazzato; }
        [Serializable]
        public class Profilo
        {
            public string id, nome;
            public int crediti, partite, vittorie, tornei, torneiVinti, bloccatoPer, esperienza, livello = 1, possedute;
            public bool haRecupero;
            public int[] comprati = Array.Empty<int>(), indossa = Array.Empty<int>();
            public Presa[] medaglie = Array.Empty<Presa>();
            public int[] pezzi = Array.Empty<int>();
            public string[] abiti = Array.Empty<string>();
            public Posizione singolo = new(), squadre = new();

            public int InUso(Posto p) => (int)p < indossa.Length ? indossa[(int)p] : Negozio.DiBase(p).id;
            /// <summary>Vero se deve ancora scegliere le prime due sottoclassi.</summary>
            public bool DaIniziare => possedute == 0;
            public bool Ha(Sottoclasse s) => Artista.Ha(possedute, (int)s);
            public bool Suo(int articolo) => Negozio.Suo(articolo, comprati);
            Possesso possesso;
            /// <summary>Quali pezzi del guardaroba sono suoi.</summary>
            public Possesso Possiede() => possesso ??= new Possesso { livello = livello, possedute = possedute, pezzi = pezzi, medaglie = Array.ConvertAll(medaglie, m => m.id) };
            public int Quante(int medaglia) { foreach (Presa m in medaglie) if (m.id == medaglia) return m.quante; return 0; }
        }
        [Serializable] public class Chi { public string id, nome; public int aspetto, possedute, livello = 1; public int[] pezzi = Array.Empty<int>(), medaglie = Array.Empty<int>(); }
        [Serializable] public class Amico { public string id, nome, dove, lega; public bool inLinea; }
        [Serializable] public class Invito { public string da, nome, codice; }
        [Serializable] public class StatoCoda { public string modo, stanza, errore; public int secondi, insieme, posti; }
        [Serializable] public class Premio { public int crediti, punti, totale, esperienza, livelloPrima, livello; public int[] medaglie = Array.Empty<int>(), nuove = Array.Empty<int>(); public string prima, dopo; }
        [Serializable]
        public class Novita
        {
            public int crediti;
            public Amico[] amici = Array.Empty<Amico>();
            public Chi[] richieste = Array.Empty<Chi>();
            public Invito[] inviti = Array.Empty<Invito>();
            public StatoCoda coda;
            public Premio[] premi = Array.Empty<Premio>();
        }
        [Serializable]
        public class Risultato
        {
            public string id, eliminatoDa;
            public bool vinto, abbandono, campione;
            public int turno;
            public int[] medaglie = Array.Empty<int>();
            public string[] battuti = Array.Empty<string>();
        }
        [Serializable] public class Partita { public string numero, modo; public int umani; public bool classificata; public Risultato[] giocatori; }

        [Serializable] public class InClassifica { public string nome, lega; public int punti, tornei; }
        [Serializable] public class Classifica { public InClassifica[] posti = Array.Empty<InClassifica>(); }

        [Serializable] class Accesso { public string gettone, recupero; public Profilo profilo; }
        [Serializable] class Domanda { public string nome, parola, modo, id, codice, dove, biglietto, abito; public int articolo, prima, seconda, capo, quale, sottoclasse; }
        [Serializable] class No { public string motivo; }

        const float OgniTanto = 5f, Spesso = 1f;

        public static Anagrafe Attuale { get; private set; }

        /// <summary>Il proprio conto, null se si gioca senza.</summary>
        public Profilo Io { get; private set; }
        public Novita Ultime { get; private set; } = new();
        /// <summary>L'ultima cosa andata storta, da mostrare a chi gioca.</summary>
        public string Avviso { get; private set; } = "";
        /// <summary>Vero mentre si aspetta una risposta a qualcosa che il giocatore ha chiesto.</summary>
        public bool Occupata { get; private set; }
        /// <summary>Vero se all'avvio c'è un accesso salvato e non si sa ancora se vale.</summary>
        public bool Ricorda { get; private set; }
        /// <summary>Il codice di recupero appena ricevuto, da far copiare a chi gioca. Vuoto se non ce n'è uno nuovo.</summary>
        public string CodiceNuovo { get; private set; } = "";
        /// <summary>I premi ancora da mostrare, dal più vecchio.</summary>
        public readonly List<Premio> Premi = new();
        /// <summary>Cambia a ogni novità: chi disegna gli elenchi li rifà solo allora.</summary>
        public int Versione { get; private set; }

        /// <summary>La modalità per cui si è in coda, null se non lo si è.</summary>
        public Modo? InCoda { get; private set; }
        public float InCodaDa { get; private set; }

        HttpClient filo;
        readonly CancellationTokenSource fine = new();
        string gettone = "", chiave, base_;
        float prossima, spessoFino;
        bool chiede;

        /// <summary>Un nostro server di gioco, con la chiave per raccontare le partite classificate.</summary>
        bool DaServer => chiave != null;

        string DoveGettone => AvvioSessione.Attuale != null && AvvioSessione.Attuale.Prima ? "sumi.gettone" : "sumi.gettone.2";

        // Le parole d'ordine viaggiano in chiaro solo dentro questo PC o nella rete di casa. Verso internet si parla solo cifrato.
        static string Indirizzo()
        {
            string ospite = AvvioSessione.Server.Length > 0 ? AvvioSessione.Server : "127.0.0.1";
            return Vicino(ospite) ? $"http://{ospite}:7971" : $"https://{ospite}";
        }

        public static bool Vicino(string ospite)
        {
            if (ospite == "localhost") return true;
            if (!IPAddress.TryParse(ospite, out IPAddress ip)) return false;
            if (IPAddress.IsLoopback(ip)) return true;
            byte[] b = ip.GetAddressBytes();
            return b.Length == 4 && (b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] is >= 16 and <= 31);
        }

        void Awake()
        {
            Attuale = this;
            filo = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(8) };
        }

        void OnDestroy()
        {
            fine.Cancel();
            filo.Dispose();
            if (Attuale == this) Attuale = null;
        }

        async void Start()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-server") >= 0)
            {
                chiave = Environment.GetEnvironmentVariable("SUMI_CHIAVE");
                base_ = Environment.GetEnvironmentVariable("SUMI_ANAGRAFE") ?? "http://127.0.0.1:7971";
                return;
            }
            gettone = PlayerPrefs.GetString(DoveGettone, "");
            if (gettone.Length == 0) return;
            Ricorda = true;
            (int codice, Profilo p, string _) = await Chiama<Profilo>("GET", "/io");
            if (this == null) return;
            Ricorda = false;
            if (codice == 200) Io = p;
            else if (codice == 401) Dimentica();
            else Avviso = NonRisponde;
        }

        const string NonRisponde = "Il servizio degli account non risponde. Puoi giocare lo stesso, senza premi.";

        void Dimentica()
        {
            gettone = "";
            Io = null;
            CodiceNuovo = "";
            Ultime = new Novita();
            Premi.Clear();
            InCoda = null;
            PlayerPrefs.DeleteKey(DoveGettone);
            Versione++;
        }

        async Task<(int codice, T cosa, string motivo)> Chiama<T>(string metodo, string dove, object corpo = null) where T : class
        {
            try
            {
                using var r = new HttpRequestMessage(new HttpMethod(metodo), (base_ ?? Indirizzo()) + dove);
                if (gettone.Length > 0) r.Headers.TryAddWithoutValidation("Authorization", "Bearer " + gettone);
                if (chiave != null) r.Headers.TryAddWithoutValidation("X-Sumi-Chiave", chiave);
                if (corpo != null) r.Content = new StringContent(JsonUtility.ToJson(corpo), Encoding.UTF8, "application/json");
                using HttpResponseMessage risposta = await filo.SendAsync(r, fine.Token);
                string testo = await risposta.Content.ReadAsStringAsync();
                int codice = (int)risposta.StatusCode;
                if (codice is >= 200 and < 300) return (codice, testo.StartsWith("{") ? JsonUtility.FromJson<T>(testo) : null, "");
                string motivo = testo.StartsWith("{") ? JsonUtility.FromJson<No>(testo).motivo : null;
                return (codice, null, string.IsNullOrEmpty(motivo) ? codice == 429 ? "Troppe richieste: aspetta un minuto." : "Qualcosa non ha funzionato: riprova." : motivo);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or OperationCanceledException or ObjectDisposedException or UriFormatException or InvalidOperationException or ArgumentException) { return (0, null, NonRisponde); }
        }

        // Una cosa chiesta dal giocatore: una alla volta, e se va storta si dice perché.
        async Task<T> Chiedi<T>(string metodo, string dove, object corpo = null) where T : class
        {
            if (Occupata) return null;
            Occupata = true;
            Avviso = "";
            (int codice, T cosa, string motivo) = await Chiama<T>(metodo, dove, corpo);
            if (this == null) return null;
            Occupata = false;
            Avviso = motivo;
            if (codice == 401 && Io != null) Dimentica();
            prossima = 0f;
            Versione++;
            return codice is >= 200 and < 300 ? cosa ?? Activator.CreateInstance<T>() : null;
        }

        // ---------- conto ----------

        async Task Entra(string dove, string nome, string parola, string codice = "")
        {
            Accesso a = await Chiedi<Accesso>("POST", dove, new Domanda { nome = (nome ?? "").Trim(), parola = parola, codice = codice });
            if (a?.profilo == null || string.IsNullOrEmpty(a.gettone)) return;
            gettone = a.gettone;
            Io = a.profilo;
            CodiceNuovo = a.recupero ?? "";
            PlayerPrefs.SetString(DoveGettone, gettone);
            PlayerPrefs.Save();
        }

        public async void Accedi(string nome, string parola) => await Entra("/accessi", nome, parola);
        public async void Registra(string nome, string parola) => await Entra("/conti", nome, parola);

        /// <summary>Sceglie una parola d'ordine nuova con il codice di recupero.</summary>
        public async void Recupera(string nome, string codice, string parola) => await Entra("/recupero", nome, parola, codice);

        public async void ChiediCodice(string parola)
        {
            if (await Chiedi<Accesso>("POST", "/io/recupero", new Domanda { parola = parola }) is not { } a || Io == null) return;
            CodiceNuovo = a.recupero ?? "";
            Io.haRecupero = true;
        }

        /// <summary>Chi gioca ha detto di aver copiato il codice.</summary>
        public void CodiceCopiato() => CodiceNuovo = "";

        public async void EsciDalConto()
        {
            await Chiedi<No>("DELETE", "/accessi");
            if (this == null) return;
            Dimentica();
            Avviso = "";
        }

        public async void Cancella(string parola)
        {
            if (await Chiedi<No>("POST", "/io/cancella", new Domanda { parola = parola }) != null) Dimentica();
        }

        /// <summary>I primi cinquanta nel torneo uno contro uno. Null se il servizio non risponde.</summary>
        public async Task<Classifica> Primi() => (await Chiama<Classifica>("GET", "/classifica")).cosa;

        // ---------- amici, negozio, coda ----------

        public async void ChiediAmicizia(string nome) => await Chiedi<No>("POST", "/amici", new Domanda { nome = (nome ?? "").Trim() });
        public async void Accetta(string id) => await Chiedi<No>("POST", $"/amici/{id}/accetta");
        /// <summary>Toglie un amico, oppure rifiuta la sua richiesta.</summary>
        public async void Togli(string id) => await Chiedi<No>("DELETE", $"/amici/{id}");
        public async void Invita(string id) => await Chiedi<No>("POST", "/inviti", new Domanda { id = id, codice = AvvioSessione.Attuale.Codice });

        public async void Compra(int articolo) { if (await Chiedi<Profilo>("POST", "/negozio/compra", new Domanda { articolo = articolo }) is { } p) Io = p; }
        public async void Usa(int articolo) { if (await Chiedi<Profilo>("POST", "/negozio/usa", new Domanda { articolo = articolo }) is { } p) Io = p; }

        /// <summary>Le prime due sottoclassi, scelte tra le sei semplici.</summary>
        public async void Inizia(Sottoclasse a, Sottoclasse b) { if (await Chiedi<Profilo>("POST", "/artista/inizia", new Domanda { prima = (int)a, seconda = (int)b }) is { } p) Io = p; }
        public async void Sblocca(Sottoclasse s) { if (await Chiedi<Profilo>("POST", "/artista/compra", new Domanda { articolo = (int)s }) is { } p) Io = p; }

        /// <summary>Prende un pezzo del guardaroba con le gocce.</summary>
        public async void CompraPezzo(Capo capo, int quale, Sottoclasse per) { if (await Chiedi<Profilo>("POST", "/guardaroba/compra", new Domanda { capo = (int)capo, quale = quale, sottoclasse = (int)per }) is { } p) Io = p; }
        /// <summary>Salva nel conto come si veste una sottoclasse. Intanto vale già qui.</summary>
        public async void SalvaAbito(Sottoclasse s, Abito a)
        {
            if (Io == null) return;
            if ((int)s < Io.abiti.Length) Io.abiti[(int)s] = a.Fatto ? a.ToString() : "";
            (int codice, Profilo p, string motivo) = await Chiama<Profilo>("POST", "/guardaroba/abito", new Domanda { sottoclasse = (int)s, abito = a.Fatto ? a.ToString() : "" });
            if (this == null || Io == null) return;
            if (codice == 200 && p != null) Io = p; else Avviso = motivo;
            Versione++;
        }

        public async void Cerca(Modo modo)
        {
            if (InCoda != null || await Chiedi<No>("POST", "/coda", new Domanda { modo = modo.Nome() }) == null) return;
            InCoda = modo;
            InCodaDa = Time.unscaledTime;
        }

        public async void LasciaLaCoda()
        {
            InCoda = null;
            await Chiama<No>("DELETE", "/coda");
        }

        // ---------- novità ----------

        /// <summary>Un match è appena finito: i premi stanno per arrivare.</summary>
        public void AspettaPremi() => spessoFino = Time.unscaledTime + 15f;

        async void Update()
        {
            if (Io == null || chiede || Time.unscaledTime < prossima) return;
            AvvioSessione s = AvvioSessione.Attuale;
            bool dentro = s != null && s.Stato == StatoSessione.Dentro;
            string dove = !dentro ? InCoda != null ? "in coda" : "nello studio" : s.Modo switch { Modo.Torneo or Modo.TorneoDue or Modo.TorneoTre => "in un torneo", Modo.Duello => "in un duello", _ => "in squadra" };
            chiede = true;
            (int codice, Novita n, string _) = await Chiama<Novita>("POST", "/novita", new Domanda { dove = dove, codice = dentro ? s.Codice : "" });
            if (this == null) return;
            chiede = false;
            prossima = Time.unscaledTime + (InCoda != null || Time.unscaledTime < spessoFino ? Spesso : OgniTanto);
            if (codice == 401) { Dimentica(); Avviso = "Devi accedere di nuovo."; return; }
            if (codice != 200 || n == null || Io == null) return;
            Ultime = n;
            Io.crediti = n.crediti;
            Versione++;
            if (n.premi.Length > 0) { Premi.AddRange(n.premi); Rileggi(); }
            if (InCoda == null || string.IsNullOrEmpty(n.coda?.modo)) return;
            if (!string.IsNullOrEmpty(n.coda.errore)) { Avviso = n.coda.errore; InCoda = null; }
            else if (!string.IsNullOrEmpty(n.coda.stanza) && !dentro) { LasciaLaCoda(); s.EntraDallaCoda(n.coda.stanza); }
        }

        async void Rileggi()
        {
            (int codice, Profilo p, string _) = await Chiama<Profilo>("GET", "/io");
            if (this == null || codice != 200 || Io == null) return;
            Io = p;
            Versione++;
        }

        // ---------- partite ----------

        public async Task<string> Biglietto()
        {
            Task<(int, Domanda cosa, string)> chiesto = Chiama<Domanda>("POST", "/biglietto");
            return await Task.WhenAny(chiesto, Task.Delay(3000)) == chiesto ? (await chiesto).cosa?.biglietto ?? "" : "";
        }

        /// <summary>Solo per chi fa da server: a chi appartiene un biglietto. Null se non vale o se non lo si può sapere.</summary>
        public async Task<Chi> Verifica(string biglietto) => DaServer || Io != null ? (await Chiama<Chi>("POST", "/partite/verifica", new Domanda { biglietto = biglietto })).cosa : null;

        /// <summary>Solo per chi fa da server. Se il servizio non risponde si riprova: chi ha giocato non deve perdere i premi.</summary>
        public async void Racconta(Partita p)
        {
            if (!DaServer && Io == null) return;
            for (int i = 0; i < 5; i++)
            {
                (int codice, No _, string motivo) = await Chiama<No>("POST", "/partite", p);
                if (this == null) return;
                if (codice is not (0 or 429) and < 500)
                {
                    if (codice is < 200 or >= 300) Debug.LogWarning($"SUMI il risultato non è stato accettato: {codice} {motivo}");
                    return;
                }
                await Task.Delay(3000 * (i + 1));
                if (this == null) return;
            }
            Debug.LogWarning("SUMI il servizio degli account non risponde: un risultato è andato perso.");
        }
    }
}
