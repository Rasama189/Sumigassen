using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Sumi.Regole;

namespace Sumi.Portineria
{
    /// <summary>
    /// Assegna le stanze. Ascolta sulla porta 7970, accende un server del gioco per ogni stanza e ne ricorda il codice.
    /// Una domanda e una risposta per collegamento, una riga ciascuna:
    ///   CREA duello        (oppure torneo, squadre2, squadre3)
    ///                      risponde  OK CODICE PORTA MODO   oppure  NO motivo
    ///   ENTRA CODICE       risponde  OK CODICE PORTA MODO   oppure  NO motivo
    ///   CREA duello 2      solo da questo PC: è la coda del servizio account che accende una partita classificata per due persone
    /// Uso: Portineria percorso-del-gioco [stanze al massimo] [file con la chiave del servizio account] [indirizzo del servizio account]
    /// </summary>
    static class Portineria
    {
        const int Ascolto = 7970, PrimaPorta = 7980;
        const int DomandeAlMinuto = 20, StanzePerIndirizzo = 3, ParoleMassime = 64;
        static readonly TimeSpan Pazienza = TimeSpan.FromSeconds(5), Accensione = TimeSpan.FromSeconds(40);

        sealed class Stanza
        {
            public string codice, modo, diChi;
            public int porta, attesi;
            public Process processo;
            public readonly TaskCompletionSource<bool> pronta = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        static readonly Dictionary<string, Stanza> stanze = new();
        static readonly ConcurrentDictionary<string, (int quante, DateTime da)> domande = new();
        static string gioco, chiave, anagrafe = "http://127.0.0.1:7971";
        static int massimo = 8;

        static async Task<int> Main(string[] a)
        {
            if (a.Length < 1 || !File.Exists(a[0])) { Console.Error.WriteLine("Uso: Portineria percorso-del-gioco [stanze al massimo]"); return 2; }
            gioco = Path.GetFullPath(a[0]);
            if (a.Length > 1 && int.TryParse(a[1], out int m)) massimo = Math.Clamp(m, 1, 100);
            if (a.Length > 2 && File.Exists(a[2])) chiave = File.ReadAllText(a[2]).Trim();
            if (a.Length > 3) anagrafe = a[3];

            using var fine = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; fine.Cancel(); };
            AppDomain.CurrentDomain.ProcessExit += (_, _) => SpegniTutte();

            var porta = new TcpListener(IPAddress.Any, Ascolto);
            porta.Start();
            Scrivi($"aperta sulla porta {Ascolto}, al massimo {massimo} stanze");
            try
            {
                while (true)
                {
                    TcpClient chi = await porta.AcceptTcpClientAsync(fine.Token);
                    _ = Servi(chi);
                }
            }
            catch (OperationCanceledException) { }
            porta.Stop();
            SpegniTutte();
            return 0;
        }

        static async Task Servi(TcpClient chi)
        {
            using (chi)
                try
                {
                    IPAddress indirizzo = ((IPEndPoint)chi.Client.RemoteEndPoint).Address;
                    string da = indirizzo.ToString();
                    bool diCasa = IPAddress.IsLoopback(indirizzo);
                    using NetworkStream canale = chi.GetStream();
                    using var tempo = new CancellationTokenSource(Pazienza);
                    string riga = await LeggiRiga(canale, tempo.Token);
                    string risposta = !diCasa && TroppeDomande(da) ? "NO Troppe richieste: aspetta un minuto." : await Rispondi(riga, da, diCasa);
                    await canale.WriteAsync(Encoding.UTF8.GetBytes(risposta + "\n"));
                }
                catch (Exception e) when (e is IOException or OperationCanceledException or SocketException) { }
                catch (Exception e) { Scrivi("errore: " + e.Message); }
        }

        // Legge al massimo una riga corta: chi manda altro non può riempire la memoria.
        static async Task<string> LeggiRiga(NetworkStream canale, CancellationToken basta)
        {
            var b = new byte[ParoleMassime];
            int n = 0;
            while (n < b.Length)
            {
                int letti = await canale.ReadAsync(b.AsMemory(n), basta);
                if (letti == 0) break;
                n += letti;
                if (Array.IndexOf(b, (byte)'\n', 0, n) >= 0) break;
            }
            return Encoding.ASCII.GetString(b, 0, n).Split('\n')[0].Trim();
        }

        static bool TroppeDomande(string da)
        {
            DateTime ora = DateTime.UtcNow;
            if (domande.Count > 5000) domande.Clear();
            var v = domande.AddOrUpdate(da, (1, ora), (_, x) => ora - x.da > TimeSpan.FromMinutes(1) ? (1, ora) : (x.quante + 1, x.da));
            return v.quante > DomandeAlMinuto;
        }

        static async Task<string> Rispondi(string riga, string da, bool diCasa)
        {
            string[] p = riga.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int attesi = 0;
            if (p.Length == 3 && (!diCasa || p[0] != "CREA" || !int.TryParse(p[2], out attesi) || attesi is < 1 or > 24)) return "NO Richiesta non valida.";
            if (p.Length is not (2 or 3)) return "NO Richiesta non valida.";
            if (p[0] == "ENTRA")
            {
                lock (stanze)
                    return stanze.TryGetValue(CodiceStanza.Pulisci(p[1]), out Stanza s) ? Bene(s) : "NO Nessuna stanza con questo codice.";
            }
            if (p[0] != "CREA" || p[1] is not ("duello" or "torneo" or "torneo2" or "torneo3" or "squadre2" or "squadre3")) return "NO Richiesta non valida.";

            Stanza nuova;
            lock (stanze)
            {
                if (stanze.Count >= massimo) return "NO Il server è pieno: riprova tra poco.";
                if (!diCasa && stanze.Values.Count(x => x.diChi == da) >= StanzePerIndirizzo) return "NO Hai già troppe stanze aperte.";
                string codice;
                do codice = CodiceStanza.ACaso(RandomNumberGenerator.GetInt32); while (stanze.ContainsKey(codice));
                int porta = PrimaPorta;
                while (stanze.Values.Any(x => x.porta == porta)) porta++;
                nuova = new Stanza { codice = codice, porta = porta, modo = p[1], diChi = da, attesi = attesi };
                stanze[codice] = nuova;
            }

            Accendi(nuova);
            if (await Task.WhenAny(nuova.pronta.Task, Task.Delay(Accensione)) == nuova.pronta.Task && nuova.pronta.Task.Result) return Bene(nuova);
            Spegni(nuova);
            return "NO La stanza non si è accesa.";
        }

        static string Bene(Stanza s) => $"OK {s.codice} {s.porta} {s.modo}";

        static void Accendi(Stanza s)
        {
            var i = new ProcessStartInfo(gioco) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (string x in new[] { "-batchmode", "-nographics", "-logFile", "-", "-server", "-porta", s.porta.ToString(), "-codice", s.codice, "-modo", s.modo }) i.ArgumentList.Add(x);
            if (s.attesi > 0) { i.ArgumentList.Add("-attesi"); i.ArgumentList.Add(s.attesi.ToString()); }
            // La chiave passa dall'ambiente e non dalla riga di comando, che gli altri programmi possono leggere.
            if (chiave != null) { i.Environment["SUMI_CHIAVE"] = chiave; i.Environment["SUMI_ANAGRAFE"] = anagrafe; }
            s.processo = new Process { StartInfo = i, EnableRaisingEvents = true };
            s.processo.OutputDataReceived += (_, e) =>
            {
                if (e.Data == null || !e.Data.StartsWith("SUMI")) return;
                if (e.Data.Contains("pronto")) s.pronta.TrySetResult(true);
                Scrivi($"{s.codice}: {e.Data}");
            };
            s.processo.ErrorDataReceived += (_, _) => { };
            // Il server si spegne da solo quando resta vuoto: da quel momento il codice non vale più.
            s.processo.Exited += (_, _) => { s.pronta.TrySetResult(false); lock (stanze) stanze.Remove(s.codice); Scrivi($"{s.codice}: chiusa"); };
            s.processo.Start();
            s.processo.BeginOutputReadLine();
            s.processo.BeginErrorReadLine();
            Scrivi($"{s.codice}: accendo sulla porta {s.porta}, {s.modo}");
        }

        static void Spegni(Stanza s)
        {
            lock (stanze) stanze.Remove(s.codice);
            try { if (s.processo is { HasExited: false }) s.processo.Kill(true); } catch (InvalidOperationException) { }
        }

        static void SpegniTutte()
        {
            Stanza[] tutte;
            lock (stanze) tutte = stanze.Values.ToArray();
            foreach (Stanza s in tutte) Spegni(s);
        }

        // Nei registri non finiscono gli indirizzi di chi gioca.
        static void Scrivi(string testo) => Console.WriteLine($"{DateTime.Now:HH:mm:ss} {testo}");
    }
}
