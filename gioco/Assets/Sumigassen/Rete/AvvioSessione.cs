using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Sumi.Regole;
using Unity.Collections;
using Unity.Netcode;
using Unity.Networking.Transport;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Rete
{
    public enum StatoSessione { Fuori, Collegamento, Dentro, Rientro }

    /// <summary>
    /// Apre una stanza o ci entra con un codice, e prova a rientrare se cade la connessione.
    /// Con -server sulla riga di comando questo programma fa solo da server, senza nessuno che gioca.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class AvvioSessione : MonoBehaviour
    {
        const float TraUnTentativoELAltro = 2.5f;
        const float PazienzaCollegamento = 8f;
        const float ServerVuotoSiChiudeDopo = 120f;

        [SerializeField] Stanza stanza;

        public static AvvioSessione Attuale { get; private set; }

        public StatoSessione Stato { get; private set; }
        /// <summary>Il codice della stanza in cui si è, da dare agli amici.</summary>
        public string Codice { get; private set; } = "";
        /// <summary>L'ultima cosa andata storta, da mostrare nel menu.</summary>
        public string Avviso { get; private set; } = "";
        public Modo Modo { get; private set; }
        /// <summary>Quanti secondi restano per rientrare.</summary>
        public float RestaPerRientrare => Mathf.Max(0f, rientroFino - Time.unscaledTime);
        public bool Ospito => Netcode.IsHostRole;

        /// <summary>L'indirizzo del server delle stanze, se c'è. Vuoto: si ospita dal proprio PC.</summary>
        public static string Server
        {
            get => PlayerPrefs.GetString("sumi.server", "");
            set => PlayerPrefs.SetString("sumi.server", (value ?? "").Trim());
        }

        public static string Nome
        {
            get => Anagrafe.Attuale?.Io?.nome ?? PlayerPrefs.GetString("sumi.nome", "");
            set => PlayerPrefs.SetString("sumi.nome", Stanza.Ripulisci(value));
        }

        NetworkEndpoint destinazione;
        float inizioCollegamento, rientroFino, prossimoTentativo, vuotoDa = -1f;
        bool cadutaVista, soloServer;
        ulong identita;
        Mutex unico;

        /// <summary>Falso se su questo PC il gioco era già aperto: la seconda copia tiene da parte la sua identità e il suo conto.</summary>
        public bool Prima { get; private set; }

        void Awake()
        {
            Attuale = this;
            identita = Identita();
            gameObject.AddComponent<Anagrafe>();
        }

        void OnEnable() => Netcode.OnConnectionEvent += QuandoCambia;
        void OnDisable() => Netcode.OnConnectionEvent -= QuandoCambia;

        void OnDestroy()
        {
            Netcode.Shutdown();
            unico?.Dispose();
            if (Attuale == this) Attuale = null;
        }

        void Start()
        {
            string[] a = Environment.GetCommandLineArgs();
            if (Array.IndexOf(a, "-server") < 0) return;
            soloServer = true;
            Application.targetFrameRate = Tempo.IstantiAlSecondo;
            string Dopo(string nome, string altrimenti) { int i = Array.IndexOf(a, nome); return i >= 0 && i + 1 < a.Length ? a[i + 1] : altrimenti; }
            Codice = Dopo("-codice", "");
            Modo = Modi.Da(Dopo("-modo", "duello"));
            ushort porta = ushort.TryParse(Dopo("-porta", ""), out ushort p) ? p : CodiceStanza.PrimaPorta;
            stanza.Apri(Modo);
            stanza.Attesi = int.TryParse(Dopo("-attesi", ""), out int n) ? Mathf.Clamp(n, 0, Tabellone.PostiMassimi) : 0;
            if (Netcode.Listen(NetworkEndpoint.AnyIpv4.WithPort(porta))) { Debug.Log($"SUMI server pronto, porta {porta}, {Modo}"); Stato = StatoSessione.Dentro; return; }
            Debug.LogError($"SUMI server: la porta {porta} è occupata");
            Application.Quit(3);
        }

        // ---------- chi sono ----------

        // Un numero segreto che resta su questo PC. Una seconda copia del gioco aperta insieme ne usa un altro.
        ulong Identita()
        {
            var b = new byte[8];
            using (var g = RandomNumberGenerator.Create()) g.GetBytes(b);
            ulong nuova = BitConverter.ToUInt64(b, 0) | 1;
            try { unico = new Mutex(true, "Sumigassen.identita", out bool primo); if (!primo) return nuova; }
            catch (Exception) { return nuova; }
            Prima = true;
            if (ulong.TryParse(PlayerPrefs.GetString("sumi.identita", ""), out ulong vecchia) && vecchia != 0) return vecchia;
            PlayerPrefs.SetString("sumi.identita", nuova.ToString());
            return nuova;
        }

        Presentazione Presentami(string biglietto = "") => new() { nome = new FixedString32Bytes(Stanza.Ripulisci(Nome)), identita = identita, versione = Stanza.Versione, biglietto = new FixedString32Bytes(biglietto) };

        // ---------- aprire ed entrare ----------

        /// <summary>Apre una stanza: sul server se ce n'è uno, altrimenti su questo PC.</summary>
        public async void Crea(Modo modo)
        {
            if (Stato != StatoSessione.Fuori) return;
            Modo = modo;
            if (Server.Length == 0) { Ospita(modo); return; }
            await Chiedi("CREA " + modo.Nome());
        }

        /// <summary>Questo PC fa da server e gioca anche lui.</summary>
        public void Ospita(Modo modo)
        {
            Avviso = "";
            Modo = modo;
            PersonaggioInRete.Dimentica();
            for (ushort i = 0; i < CodiceStanza.Porte; i++)
            {
                ushort porta = (ushort)(CodiceStanza.PrimaPorta + i);
                if (!PortaLibera(porta)) continue;
                stanza.Apri(modo);
                Connection mia = Netcode.StartAsHost(NetworkEndpoint.AnyIpv4.WithPort(porta));
                if (!Netcode.IsHostRole) { Netcode.Shutdown(); continue; }
                byte[] ip = MioIndirizzo();
                Codice = CodiceStanza.DaIndirizzo(ip[0], ip[1], ip[2], ip[3], porta);
                Stato = StatoSessione.Dentro;
                stanza.Entra(mia, Presentami());
                stanza.RiconosciOspite(mia.NetworkId.Value);
                return;
            }
            Avviso = "Non riesco ad aprire la stanza: le porte da 7979 a 7994 sono occupate.";
        }

        /// <summary>Una partita a squadre o un torneo da soli: tutti gli altri sono computer, e si passa subito alla scelta delle spell.</summary>
        public void OspitaConComputer(Modo modo)
        {
            if (Stato != StatoSessione.Fuori) return;
            Ospita(modo);
            if (Stato == StatoSessione.Dentro) Ordina(modo.ETorneo() ? Ordine.CominciaTorneo : Ordine.CominciaSquadre);
        }

        public async void EntraConCodice(string testo)
        {
            if (Stato != StatoSessione.Fuori) return;
            string codice = CodiceStanza.Pulisci(testo);
            if (CodiceStanza.Leggi(codice, out string ip, out ushort porta)) { Codice = codice; Collega(ip, porta); return; }
            if (codice.Length != CodiceStanza.LunghezzaServer) { Avviso = "Codice sbagliato: controlla le lettere e riprova."; return; }
            if (Server.Length == 0) { Avviso = "Questo codice appartiene a un server. Scrivi il suo indirizzo nelle opzioni."; return; }
            await Chiedi("ENTRA " + codice);
        }

        /// <summary>Entra nella stanza che la coda ha acceso, detta come la dice la portineria: codice, porta e modo.</summary>
        public async void EntraDallaCoda(string dove)
        {
            string[] p = dove.Split(' ');
            if (Stato != StatoSessione.Fuori || p.Length < 3 || !ushort.TryParse(p[1], out ushort porta)) return;
            Stato = StatoSessione.Collegamento;
            inizioCollegamento = Time.unscaledTime;
            Codice = p[0];
            Modo = Modi.Da(p[2]);
            string ip = await Cerca(Server.Length > 0 ? Server : "127.0.0.1");
            if (this == null || Stato != StatoSessione.Collegamento) return;
            if (ip != null) { Collega(ip, porta); return; }
            Stato = StatoSessione.Fuori;
            Avviso = "Non trovo il server della partita.";
        }

        static async Task<string> Cerca(string ospite)
        {
            try { foreach (IPAddress x in await Dns.GetHostAddressesAsync(ospite)) if (x.AddressFamily == AddressFamily.InterNetwork) return x.ToString(); }
            catch (Exception) { /* Senza indirizzo avvisa chi ha chiesto. */ }
            return null;
        }

        void Collega(string ip, ushort porta)
        {
            Avviso = "";
            if (!NetworkEndpoint.TryParse(ip, porta, out destinazione)) { Avviso = "Indirizzo non valido."; return; }
            PersonaggioInRete.Dimentica();
            Stato = StatoSessione.Collegamento;
            inizioCollegamento = Time.unscaledTime;
            cadutaVista = false;
            Netcode.Connect(destinazione);
        }

        // La portineria risponde con una riga: OK codice porta modo, oppure NO motivo.
        async Task Chiedi(string domanda)
        {
            Avviso = "";
            Stato = StatoSessione.Collegamento;
            inizioCollegamento = Time.unscaledTime;
            string risposta;
            string ospite = Server;
            try
            {
                using var filo = new TcpClient();
                Task collega = filo.ConnectAsync(ospite, 7970);
                if (await Task.WhenAny(collega, Task.Delay(4000)) != collega) throw new TimeoutException();
                await collega;
                filo.ReceiveTimeout = filo.SendTimeout = 4000;
                using NetworkStream canale = filo.GetStream();
                using var scrive = new StreamWriter(canale) { AutoFlush = true, NewLine = "\n" };
                using var legge = new StreamReader(canale);
                await scrive.WriteLineAsync(domanda);
                Task<string> attesa = legge.ReadLineAsync();
                // Una stanza nuova deve accendersi: può volerci qualche secondo.
                if (await Task.WhenAny(attesa, Task.Delay(45000)) != attesa) throw new TimeoutException();
                risposta = await attesa ?? "";
            }
            catch (Exception) { risposta = ""; }
            if (this == null || Stato != StatoSessione.Collegamento) return;

            string[] p = risposta.Split(' ');
            if (p.Length >= 4 && p[0] == "OK" && ushort.TryParse(p[2], out ushort porta))
            {
                Codice = p[1];
                Modo = Modi.Da(p[3]);
                string ip = await Cerca(ospite);
                if (ip != null) { Collega(ip, porta); return; }
            }
            Stato = StatoSessione.Fuori;
            Avviso = risposta.StartsWith("NO ") ? risposta[3..] : "Il server delle stanze non risponde.";
        }

        // Un personaggio previsto da questo PC può restare in scena anche dopo la chiusura della rete: si toglie a mano.
        static void ChiudiRete()
        {
            Netcode.Shutdown();
            foreach (PersonaggioInRete p in new System.Collections.Generic.List<PersonaggioInRete>(PersonaggioInRete.Tutti)) if (p != null) Destroy(p.gameObject);
            foreach (IncontroInRete i in new System.Collections.Generic.List<IncontroInRete>(IncontroInRete.Tutti)) if (i != null) Destroy(i.gameObject);
            foreach (EntitaInRete e in new System.Collections.Generic.List<EntitaInRete>(EntitaInRete.Tutte)) if (e != null) Destroy(e.gameObject);
        }

        public void Esci()
        {
            ChiudiRete();
            Stato = StatoSessione.Fuori;
            Codice = "";
            IncontroInRete.Osservato = 0;
        }

        /// <summary>Un ordine per la stanza: vale solo se l'ha aperta questo giocatore.</summary>
        public void Ordina(Ordine cosa)
        {
            if (Netcode.IsHostRole) stanza.Esegui(Netcode.LocalConnection.NetworkId.Value, cosa);
            else if (Netcode.IsClientRole) Netcode.RPC.Invoke(new OrdineStanza { cosa = (int)cosa }, Netcode.LocalConnection);
        }

        // ---------- connessione ----------

        void QuandoCambia(Connection c, NetcodeConnectionEvent evento)
        {
            if (c.World.IsServer()) return;
            if (evento.State == ConnectionState.State.Connected) Presentati(c);
            else if (evento.State == ConnectionState.State.Disconnected) cadutaVista = true;
        }

        // Con un conto si prende prima il biglietto. Se il servizio non risponde in fretta si entra lo stesso, senza premi.
        async void Presentati(Connection c)
        {
            string biglietto = Stato != StatoSessione.Rientro && Anagrafe.Attuale?.Io != null ? await Anagrafe.Attuale.Biglietto() : "";
            if (this == null || !Netcode.IsClientRole || cadutaVista) return;
            Netcode.RPC.Invoke(Presentami(biglietto), c);
        }

        void Update()
        {
            if (soloServer) { ChiudiSeVuoto(); return; }
            if (Stato == StatoSessione.Fuori || Netcode.IsHostRole) return;

            if (Netcode.IsClientRole)
                foreach (Diniego d in Netcode.RPC.Query<Diniego>())
                {
                    // "Già dentro" capita se si rientra prima che il server si accorga della caduta: si riprova.
                    if ((Rifiuto)d.motivo == Rifiuto.GiaDentro && Stato != StatoSessione.Collegamento) { cadutaVista = true; Stato = StatoSessione.Rientro; break; }
                    Esci();
                    Avviso = (Rifiuto)d.motivo switch
                    {
                        Rifiuto.StanzaPiena => "La stanza è piena, oppure il duello è già cominciato.",
                        Rifiuto.VersioneDiversa => "Tu e chi ospita avete versioni diverse del gioco.",
                        Rifiuto.TorneoCominciato => "Il torneo è già cominciato.",
                        _ => "Questo PC è già in quella stanza."
                    };
                    return;
                }

            if (PersonaggioInRete.Locale != null && !cadutaVista) Stato = StatoSessione.Dentro;

            if (Stato == StatoSessione.Collegamento)
            {
                if (!destinazione.IsValid) return;
                if (!cadutaVista && Time.unscaledTime - inizioCollegamento < PazienzaCollegamento) return;
                Esci();
                Avviso = "Non riesco a collegarmi. La stanza è ancora aperta? Chi ospita deve lasciar passare il gioco nel firewall.";
                return;
            }

            if (Stato == StatoSessione.Dentro && cadutaVista)
            {
                Stato = StatoSessione.Rientro;
                rientroFino = Time.unscaledTime + Stanza.SecondiPerRientrare;
                prossimoTentativo = 0f;
            }
            if (Stato != StatoSessione.Rientro) return;
            if (RestaPerRientrare <= 0f) { Esci(); Avviso = "La connessione è caduta e non sono riuscito a rientrare."; return; }
            if (Time.unscaledTime < prossimoTentativo) return;
            prossimoTentativo = Time.unscaledTime + TraUnTentativoELAltro;
            cadutaVista = false;
            ChiudiRete();
            Netcode.Connect(destinazione);
        }

        // Un server senza giocatori non serve a nessuno: libera il posto per un'altra stanza.
        void ChiudiSeVuoto()
        {
            if (!stanza.Vuota) { vuotoDa = -1f; return; }
            if (vuotoDa < 0f) vuotoDa = Time.unscaledTime;
            if (Time.unscaledTime - vuotoDa < ServerVuotoSiChiudeDopo) return;
            Debug.Log("SUMI server vuoto, chiudo");
            Application.Quit();
        }

        static bool PortaLibera(ushort porta)
        {
            try { using var u = new UdpClient(new IPEndPoint(IPAddress.Any, porta)); return true; }
            catch (SocketException) { return false; }
        }

        // L'indirizzo della scheda di rete che porta fuori. Collegare un canale UDP non spedisce niente: chiede solo la strada al sistema.
        static byte[] MioIndirizzo()
        {
            try
            {
                using var u = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                u.Connect(new IPEndPoint(IPAddress.Parse("192.0.2.1"), 9));
                return ((IPEndPoint)u.LocalEndPoint).Address.GetAddressBytes();
            }
            catch (SocketException) { return new byte[] { 127, 0, 0, 1 }; }
        }
    }
}
