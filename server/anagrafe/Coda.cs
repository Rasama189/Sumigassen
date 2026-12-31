using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Sumi.Regole;

namespace Sumi.Anagrafe
{
    /// <summary>
    /// Chi cerca una partita. Mette insieme giocatori della stessa lega, dopo un po' anche della vicina, e fa accendere una stanza alla portineria.
    /// Se dopo l'attesa massima non sono abbastanza si parte lo stesso: i posti vuoti vanno a computer dichiarati.
    /// </summary>
    public sealed class Coda
    {
        public sealed class Attesa
        {
            public string id, modo;
            public DateTime da;
            public int lega;
            public double bravura;
            /// <summary>Pronta quando la stanza è accesa: codice, porta e modo.</summary>
            public string stanza;
            public string errore;
            public bool inAccensione;
            public DateTime trovataA;
        }

        readonly Dictionary<string, Attesa> tutti = new();
        readonly string portineria;
        readonly double attesaMassima;
        public readonly object Lucchetto = new();

        public Coda(string portineria, double attesaMassima) { this.portineria = portineria; this.attesaMassima = attesaMassima; }

        public static int Posti(string modo) => modo switch { "duello" => 2, "squadre2" => 4, "squadre3" => 6, "torneo" => 16, "torneo2" => 16, "torneo3" => 24, _ => 0 };

        public void Entra(Conto c, string modo)
        {
            Classifica k = modo is "squadre2" or "squadre3" or "torneo2" or "torneo3" ? c.Squadre : c.Singolo;
            lock (Lucchetto) tutti[c.Id] = new Attesa { id = c.Id, modo = modo, da = DateTime.UtcNow, lega = k.Lega, bravura = k.Bravura };
        }

        public void Esci(string id) { lock (Lucchetto) if (tutti.TryGetValue(id, out Attesa a) && !a.inAccensione) tutti.Remove(id); }

        public object Stato(string id)
        {
            lock (Lucchetto)
            {
                if (!tutti.TryGetValue(id, out Attesa a)) return null;
                int insieme = tutti.Values.Count(x => x.modo == a.modo && x.stanza == null);
                var s = new { modo = a.modo, secondi = (int)(DateTime.UtcNow - a.da).TotalSeconds, insieme, posti = Posti(a.modo), stanza = a.stanza, errore = a.errore };
                // La risposta è arrivata: chi l'ha letta non è più in coda.
                if (a.errore != null || a.stanza != null && DateTime.UtcNow - a.trovataA > TimeSpan.FromSeconds(20)) tutti.Remove(id);
                return s;
            }
        }

        public async Task Gira(CancellationToken basta)
        {
            while (!basta.IsCancellationRequested)
            {
                foreach (List<Attesa> gruppo in Forma(DateTime.UtcNow)) _ = Accendi(gruppo);
                try { await Task.Delay(500, basta); } catch (OperationCanceledException) { }
            }
        }

        /// <summary>I gruppi pronti a partire adesso.</summary>
        public List<List<Attesa>> Forma(DateTime ora)
        {
            var pronti = new List<List<Attesa>>();
            lock (Lucchetto)
                foreach (var modo in tutti.Values.Where(a => !a.inAccensione && a.stanza == null && a.errore == null).GroupBy(a => a.modo).ToList())
                {
                    var liberi = modo.OrderBy(a => a.da).ToList();
                    int posti = Posti(modo.Key);
                    while (liberi.Count > 0)
                    {
                        // Comanda chi aspetta da più tempo: gli altri si scelgono vicini a lui per lega e per bravura.
                        Attesa primo = liberi[0];
                        double attesa = (ora - primo.da).TotalSeconds;
                        var gruppo = liberi.Skip(1).Where(a => Leghe.Insieme(primo.lega, a.lega, attesa)).OrderBy(a => Math.Abs(a.bravura - primo.bravura)).Take(posti - 1).Prepend(primo).ToList();
                        liberi.RemoveAt(0);
                        if (gruppo.Count < posti && attesa < attesaMassima) continue;
                        foreach (Attesa a in gruppo) { a.inAccensione = true; liberi.Remove(a); }
                        pronti.Add(gruppo);
                    }
                }
            return pronti;
        }

        async Task Accendi(List<Attesa> gruppo)
        {
            string risposta;
            try { risposta = await Chiedi($"CREA {gruppo[0].modo} {gruppo.Count}"); }
            catch (Exception e) when (e is SocketException or IOException or TimeoutException) { risposta = "NO Il server delle stanze non risponde."; }
            lock (Lucchetto)
                foreach (Attesa a in gruppo)
                {
                    a.inAccensione = false;
                    a.trovataA = DateTime.UtcNow;
                    if (risposta.StartsWith("OK ")) a.stanza = risposta[3..]; else a.errore = risposta.StartsWith("NO ") ? risposta[3..] : "La stanza non si è accesa.";
                }
        }

        async Task<string> Chiedi(string domanda)
        {
            using var filo = new TcpClient();
            string[] p = portineria.Split(':');
            await filo.ConnectAsync(p[0], int.Parse(p[1])).WaitAsync(TimeSpan.FromSeconds(4));
            using NetworkStream canale = filo.GetStream();
            using var scrive = new StreamWriter(canale) { AutoFlush = true, NewLine = "\n" };
            using var legge = new StreamReader(canale);
            await scrive.WriteLineAsync(domanda);
            return await legge.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(50)) ?? "";
        }
    }
}
