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
    /// Uso: Portineria percorso-del-gioco [stanze al massimo]
    /// </summary>
    static class Portineria
    {
        const int Ascolto = 7970, PrimaPorta = 7980;
        const int DomandeAlMinuto = 20, StanzePerIndirizzo = 3, ParoleMassime = 64;
        static readonly TimeSpan Pazienza = TimeSpan.FromSeconds(5), Accensione = TimeSpan.FromSeconds(40);

        sealed class Stanza
        {
            public string codice, modo, diChi;
            public int porta;
            public Process processo;
            public readonly TaskCompletionSource<bool> pronta = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        static readonly Dictionary<string, Stanza> stanze = new();
        static readonly ConcurrentDictionary<string, (int quante, DateTime da)> domande = new();
        static string gioco;
        static int massimo = 8;

        static async Task<int> Main(string[] a)
        {
            if (a.Length < 1 || !File.Exists(a[0])) { Console.Error.WriteLine("Uso: Portineria percorso-del-gioco [stanze al massimo]"); return 2; }
            gioco = Path.GetFullPath(a[0]);
            if (a.Length > 1 && int.TryParse(a[1], out int m)) massimo = Math.Clamp(m, 1, 100);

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
                    string da = ((IPEndPoint)chi.Client.RemoteEndPoint).Address.ToString();
                    using NetworkStream canale = chi.GetStream();
                    using var tempo = new CancellationTokenSource(Pazienza);
                    string riga = await LeggiRiga(canale, tempo.Token);
                    string risposta = TroppeDomande(da) ? "NO Troppe richieste: aspetta un minuto." : await Rispondi(riga, da);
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

        static async Task<string> Rispondi(string riga, string da)
        {
            string[] p = riga.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (p.Length != 2) return "NO Richiesta non valida.";
            if (p[0] == "ENTRA")
            {
                lock (stanze)
                    return stanze.TryGetValue(CodiceStanza.Pulisci(p[1]), out Stanza s) ? Bene(s) : "NO Nessuna stanza con questo codice.";
            }
            if (p[0] != "CREA" || p[1] is not ("duello" or "torneo" or "squadre2" or "squadre3")) return "NO Richiesta non valida.";

            Stanza nuova;
            lock (stanze)
            {
                if (stanze.Count >= massimo) return "NO Il server è pieno: riprova tra poco.";
                if (stanze.Values.Count(x => x.diChi == da) >= StanzePerIndirizzo) return "NO Hai già troppe stanze aperte.";
                string codice;
                do codice = CodiceStanza.ACaso(RandomNumberGenerator.GetInt32); while (stanze.ContainsKey(codice));
                int porta = PrimaPorta;
                while (stanze.Values.Any(x => x.porta == porta)) porta++;
                nuova = new Stanza { codice = codice, porta = porta, modo = p[1], diChi = da };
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
