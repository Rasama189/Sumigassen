using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sumi.Regole;

namespace Sumi.Anagrafe
{
    /// <summary>
    /// Il servizio degli account di Sumigassen. Uso: Anagrafe [--dati cartella] [--porta 7971] [--ascolta 127.0.0.1] [--portineria 127.0.0.1:7970] [--attesa 60]
    /// Ascolta solo questo PC se non gli si dice altro. Su internet va messo dietro un server web con HTTPS: vedi docs/server.md.
    /// </summary>
    static class Programma
    {
        const string ChiaveServer = "X-Sumi-Chiave";

        sealed record Accesso(string Nome, string Parola);
        sealed record SoloParola(string Parola);
        sealed record SoloNome(string Nome);
        sealed record SoloArticolo(int Articolo);
        sealed record SoloModo(string Modo);
        sealed record PrimeDue(int Prima, int Seconda);
        sealed record SoloPezzo(int Capo, int Quale, int Sottoclasse);
        sealed record Vestito(int Sottoclasse, string Abito);
        sealed record Recupero(string Nome, string Codice, string Parola);
        sealed record Presenza(string Dove, string Codice);
        sealed record Invito(string Id, string Codice);
        sealed record SoloBiglietto(string Biglietto);

        static Archivio archivio;
        static Coda coda;
        static byte[] chiave;

        // Cose che durano poco e possono andare perse a un riavvio.
        static readonly ConcurrentDictionary<string, (string id, DateTime fino)> biglietti = new();
        static readonly ConcurrentDictionary<string, (string dove, string codice, DateTime quando)> presenze = new();
        static readonly ConcurrentDictionary<string, List<(string da, string codice, DateTime quando)>> inviti = new();
        static readonly ConcurrentDictionary<string, (int quanti, DateTime da)> sbagliati = new();
        static readonly ConcurrentDictionary<string, DateTime> partiteViste = new();
        static readonly ConcurrentDictionary<string, List<object>> premi = new();

        static void Main(string[] a)
        {
            string Dopo(string nome, string altrimenti) { int i = Array.IndexOf(a, nome); return i >= 0 && i + 1 < a.Length ? a[i + 1] : altrimenti; }
            string dati = Path.GetFullPath(Dopo("--dati", Path.Combine(AppContext.BaseDirectory, "dati")));
            Directory.CreateDirectory(dati);
            archivio = new Archivio(dati);
            chiave = LeggiChiave(Path.Combine(dati, "chiave.txt"));
            coda = new Coda(Dopo("--portineria", "127.0.0.1:7970"), double.Parse(Dopo("--attesa", "60"), System.Globalization.CultureInfo.InvariantCulture));

            var b = WebApplication.CreateSlimBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
            b.Logging.ClearProviders();
            b.WebHost.UseUrls($"http://{Dopo("--ascolta", "127.0.0.1")}:{Dopo("--porta", "7971")}");
            b.WebHost.ConfigureKestrel(k => { k.Limits.MaxRequestBodySize = 32 * 1024; k.AddServerHeader = false; });
            b.Services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = 429;
                o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "", _ => new FixedWindowRateLimiterOptions { PermitLimit = 240, Window = TimeSpan.FromMinutes(1) }));
            });
            WebApplication app = b.Build();
            app.UseRateLimiter();
            // Un errore imprevisto non racconta niente di sé a chi chiama.
            app.Use(async (c, avanti) =>
            {
                try { await avanti(c); }
                catch (BadHttpRequestException) { c.Response.StatusCode = 400; }
                catch (Exception e) when (!c.Response.HasStarted) { Scrivi("errore: " + e.GetType().Name + " " + e.Message); c.Response.StatusCode = 500; }
            });
            Strade(app);
            using var fine = new CancellationTokenSource();
            _ = coda.Gira(fine.Token);
            Scrivi($"pronta su {string.Join(", ", app.Urls.DefaultIfEmpty("la porta scelta"))}, {archivio.Quanti} conti");
            app.Run();
            fine.Cancel();
        }

        static byte[] LeggiChiave(string file)
        {
            if (!File.Exists(file)) File.WriteAllText(file, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
            return Encoding.UTF8.GetBytes(File.ReadAllText(file).Trim());
        }

        static IResult No(int codice, string motivo) => Results.Json(new { motivo }, statusCode: codice);
        static string Gettone(HttpContext c) => c.Request.Headers.Authorization.ToString() is { } h && h.StartsWith("Bearer ") ? h[7..] : null;
        static bool DalServer(HttpContext c) => CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(c.Request.Headers[ChiaveServer].ToString())), SHA256.HashData(chiave));

        // Trova chi chiama e fa il lavoro con l'archivio fermo: due richieste insieme non possono spendere due volte gli stessi crediti.
        static IResult Con(HttpContext c, Func<Conto, IResult> cosa)
        {
            lock (archivio.Lucchetto)
                return archivio.DaGettone(Gettone(c)) is { } io ? cosa(io) : No(401, "Devi accedere di nuovo.");
        }

        static void Strade(WebApplication app)
        {
            app.MapGet("/", () => Results.Json(new { servizio = "Sumigassen", versione = 1 }));

            // ---------- conto ----------
            app.MapPost("/conti", (Accesso x) =>
            {
                if (!Archivio.NomeBuono(x?.Nome)) return No(400, "Il nome deve avere da 3 a 14 lettere o cifre.");
                if (ParolaCattiva(x.Nome, x.Parola) is { } motivo) return No(400, motivo);
                lock (archivio.Lucchetto)
                {
                    if (archivio.PerNome(x.Nome) != null) return No(409, "Questo nome è già preso.");
                    Conto c = archivio.Crea(x.Nome, x.Parola);
                    string recupero = archivio.NuovoRecupero(c);
                    return Results.Json(new { gettone = archivio.Apri(c), profilo = c.Profilo(), recupero });
                }
            });
            // Chi ha perso la parola d'ordine ne sceglie un'altra con il codice ricevuto alla nascita del conto, e ne riceve uno nuovo.
            app.MapPost("/recupero", (HttpContext http, Recupero x) =>
            {
                string chi = "recupero|" + (x?.Nome ?? "").ToUpperInvariant() + "|" + http.Connection.RemoteIpAddress;
                if (Aspetti(chi)) return No(429, "Troppi tentativi: riprova tra dieci minuti.");
                if (ParolaCattiva(x?.Nome, x?.Parola) is { } motivo) return No(400, motivo);
                lock (archivio.Lucchetto)
                {
                    Conto c = archivio.PerNome(x.Nome);
                    if (!Archivio.RecuperoGiusto(c, x.Codice)) { Sbagliato(chi); return No(401, "Nome o codice di recupero sbagliati."); }
                    sbagliati.TryRemove(chi, out _);
                    archivio.CambiaParola(c, x.Parola);
                    string recupero = archivio.NuovoRecupero(c);
                    return Results.Json(new { gettone = archivio.Apri(c), profilo = c.Profilo(), recupero });
                }
            });
            app.MapPost("/io/recupero", (HttpContext http, SoloParola x) => Con(http, io => Archivio.ParolaGiusta(io, x?.Parola) ? Results.Json(new { recupero = archivio.NuovoRecupero(io) }) : No(403, "Parola d'ordine sbagliata.")));
            app.MapPost("/accessi", (HttpContext http, Accesso x) =>
            {
                string chi = (x?.Nome ?? "").ToUpperInvariant() + "|" + http.Connection.RemoteIpAddress;
                if (Aspetti(chi)) return No(429, "Troppi tentativi: riprova tra dieci minuti.");
                Conto c;
                lock (archivio.Lucchetto) c = archivio.PerNome(x?.Nome);
                if (!Archivio.ParolaGiusta(c, x?.Parola))
                {
                    Sbagliato(chi);
                    return No(401, "Nome o parola d'ordine sbagliati.");
                }
                sbagliati.TryRemove(chi, out _);
                lock (archivio.Lucchetto) return Results.Json(new { gettone = archivio.Apri(c), profilo = c.Profilo() });
            });
            app.MapDelete("/accessi", (HttpContext http) => Con(http, io => { archivio.Chiudi(io, Gettone(http)); presenze.TryRemove(io.Id, out _); coda.Esci(io.Id); return Results.Ok(); }));
            app.MapGet("/io", (HttpContext http) => Con(http, io => Results.Json(io.Profilo())));
            // Cancellare il conto toglie davvero tutto, e chiede di nuovo la parola d'ordine.
            app.MapPost("/io/cancella", (HttpContext http, SoloParola x) => Con(http, io =>
            {
                if (!Archivio.ParolaGiusta(io, x?.Parola)) return No(403, "Parola d'ordine sbagliata.");
                archivio.Elimina(io);
                coda.Esci(io.Id);
                presenze.TryRemove(io.Id, out _);
                return Results.Ok();
            }));

            // ---------- amici ----------
            app.MapPost("/amici", (HttpContext http, SoloNome x) => Con(http, io =>
            {
                Conto altro = archivio.PerNome(x?.Nome);
                if (altro == null) return No(404, "Nessuno si chiama così.");
                if (altro == io) return No(400, "Sei già tuo amico.");
                if (io.Amici.Contains(altro.Id)) return No(409, "Siete già amici.");
                if (io.Amici.Count >= 200) return No(400, "Hai troppi amici.");
                // Se l'aveva già chiesto lui, ci si è scelti a vicenda.
                if (io.Richieste.Remove(altro.Id)) { Lega(io, altro); return Results.Json(new { amici = true }); }
                if (altro.Richieste.Count >= 100) return No(400, "Ha già troppe richieste.");
                if (!altro.Richieste.Contains(io.Id)) { altro.Richieste.Add(io.Id); archivio.Salva(altro); }
                return Results.Json(new { amici = false });
            }));
            app.MapPost("/amici/{id}/accetta", (HttpContext http, string id) => Con(http, io =>
            {
                Conto altro = archivio.Trova(id);
                if (altro == null || !io.Richieste.Remove(id)) return No(404, "La richiesta non c'è più.");
                Lega(io, altro);
                return Results.Ok();
            }));
            app.MapDelete("/amici/{id}", (HttpContext http, string id) => Con(http, io =>
            {
                io.Richieste.Remove(id);
                if (io.Amici.Remove(id) && archivio.Trova(id) is { } altro) { altro.Amici.Remove(io.Id); archivio.Salva(altro); }
                archivio.Salva(io);
                return Results.Ok();
            }));
            app.MapPost("/inviti", (HttpContext http, Invito x) => Con(http, io =>
            {
                if (x?.Codice is not { Length: > 3 and < 13 } || !x.Codice.All(char.IsLetterOrDigit)) return No(400, "Codice non valido.");
                if (!io.Amici.Contains(x.Id ?? "")) return No(403, "Puoi invitare solo i tuoi amici.");
                var suoi = inviti.GetOrAdd(x.Id, _ => new());
                lock (suoi) { suoi.RemoveAll(i => i.da == io.Id); suoi.Add((io.Id, x.Codice.ToUpperInvariant(), DateTime.UtcNow)); }
                return Results.Ok();
            }));

            // ---------- cosa succede: il gioco lo chiede ogni pochi secondi ----------
            app.MapPost("/novita", (HttpContext http, Presenza x) => Con(http, io =>
            {
                string dove = x?.Dove is { Length: <= 40 } d ? d : "";
                presenze[io.Id] = (dove, x?.Codice, DateTime.UtcNow);
                var arrivati = new List<object>();
                if (inviti.TryGetValue(io.Id, out var suoi))
                    lock (suoi)
                    {
                        suoi.RemoveAll(i => DateTime.UtcNow - i.quando > TimeSpan.FromMinutes(3));
                        arrivati.AddRange(suoi.Select(i => (object)new { da = i.da, nome = archivio.Trova(i.da)?.Nome, codice = i.codice }));
                    }
                premi.TryRemove(io.Id, out var guadagni);
                return Results.Json(new
                {
                    crediti = io.Crediti,
                    amici = io.Amici.Select(archivio.Trova).Where(c => c != null).Select(Mostra).ToArray(),
                    richieste = io.Richieste.Select(archivio.Trova).Where(c => c != null).Select(c => new { id = c.Id, nome = c.Nome }).ToArray(),
                    inviti = arrivati, coda = coda.Stato(io.Id), premi = guadagni ?? new List<object>()
                });
            }));

            // ---------- negozio ----------
            app.MapPost("/negozio/compra", (HttpContext http, SoloArticolo x) => Con(http, io =>
            {
                Articolo a = Negozio.Trova(x?.Articolo ?? 0);
                if (a == null) return No(404, "Non esiste.");
                if (Negozio.Suo(a.id, io.Comprati)) return No(409, "Ce l'hai già.");
                if (io.Crediti < a.prezzo) return No(402, $"Ti mancano {a.prezzo - io.Crediti} {Premi.Moneta}.");
                io.Crediti -= a.prezzo;
                io.Comprati.Add(a.id);
                io.Indossa[a.posto] = a.id;
                archivio.Salva(io);
                return Results.Json(io.Profilo());
            }));
            app.MapPost("/negozio/usa", (HttpContext http, SoloArticolo x) => Con(http, io =>
            {
                if (!Negozio.Suo(x?.Articolo ?? 0, io.Comprati)) return No(403, "Prima devi prenderlo.");
                io.Indossa[Negozio.Trova(x.Articolo).posto] = x.Articolo;
                archivio.Salva(io);
                return Results.Json(io.Profilo());
            }));

            // ---------- livello artista ----------
            app.MapPost("/artista/inizia", (HttpContext http, PrimeDue x) => Con(http, io =>
            {
                if (io.Personaggi.Count > 0) return No(409, "Hai già scelto le tue prime sottoclassi.");
                if (x == null || !Artista.PrimeBuone(x.Prima, x.Seconda)) return No(400, "Scegline due diverse tra le sei iniziali.");
                io.Personaggi.Add(x.Prima);
                io.Personaggi.Add(x.Seconda);
                archivio.Salva(io);
                return Results.Json(io.Profilo());
            }));
            app.MapPost("/artista/compra", (HttpContext http, SoloArticolo x) => Con(http, io =>
            {
                int chi = x?.Articolo ?? -1;
                if (!Artista.Esiste(chi)) return No(404, "Non esiste.");
                if (io.Personaggi.Count == 0) return No(403, "Prima scegli le tue prime due.");
                if (io.Personaggi.Contains(chi)) return No(409, "Ce l'hai già.");
                if (Artista.Livello(io.Esperienza) < Artista.LivelloDi(chi)) return No(403, $"Serve il livello artista {Artista.LivelloDi(chi)}.");
                if (io.Crediti < Artista.PrezzoDi(chi)) return No(402, $"Ti mancano {Artista.PrezzoDi(chi) - io.Crediti} {Premi.Moneta}.");
                io.Crediti -= Artista.PrezzoDi(chi);
                io.Personaggi.Add(chi);
                archivio.Salva(io);
                return Results.Json(io.Profilo());
            }));

            // ---------- guardaroba ----------
            app.MapPost("/guardaroba/compra", (HttpContext http, SoloPezzo x) => Con(http, io =>
            {
                if (x == null || !Sblocchi.Esiste((Capo)x.Capo, x.Quale, x.Sottoclasse)) return No(404, "Non esiste.");
                var capo = (Capo)x.Capo;
                if (io.Possiede().Ha(capo, x.Quale, x.Sottoclasse)) return No(409, "Ce l'hai già.");
                (Origine come, int quanto) = Sblocchi.Di(capo, x.Quale, x.Sottoclasse);
                if (come == Origine.Livello) return No(403, $"Si riceve al livello artista {quanto}.");
                if (come == Origine.Medaglia) return No(403, $"Si riceve con la medaglia {Medaglie.Trova(quanto).nome}.");
                if (io.Crediti < quanto) return No(402, $"Ti mancano {quanto - io.Crediti} {Premi.Moneta}.");
                io.Crediti -= quanto;
                io.Pezzi.Add(Sblocchi.Codice(capo, x.Quale, x.Sottoclasse));
                archivio.Salva(io);
                return Results.Json(io.Profilo());
            }));
            app.MapPost("/guardaroba/abito", (HttpContext http, Vestito x) => Con(http, io =>
            {
                if (x == null || !Artista.Esiste(x.Sottoclasse)) return No(404, "Non esiste.");
                Abito a = Abito.Da(x.Abito);
                if (a.Fatto) io.Abiti[x.Sottoclasse] = a.ToString(); else io.Abiti.Remove(x.Sottoclasse);
                archivio.Salva(io);
                return Results.Json(io.Profilo());
            }));

            // ---------- coda ----------
            app.MapPost("/coda", (HttpContext http, SoloModo x) => Con(http, io =>
            {
                if (Coda.Posti(x?.Modo) == 0) return No(400, "Modalità sconosciuta.");
                if (io.Personaggi.Count == 0) return No(403, "Prima scegli le tue prime due sottoclassi, nella pagina Personaggi.");
                if (io.BloccatoFino > DateTime.UtcNow) return No(403, "Hai abbandonato una partita: " + Aspetta(io.BloccatoFino - DateTime.UtcNow));
                coda.Entra(io, x.Modo);
                return Results.Ok();
            }));
            app.MapDelete("/coda", (HttpContext http) => Con(http, io => { coda.Esci(io.Id); return Results.Ok(); }));

            // ---------- giocare ----------
            // Il biglietto dice al server del gioco chi sta entrando, senza dargli la sessione. Vale una volta e per un minuto.
            app.MapPost("/biglietto", (HttpContext http) => Con(http, io =>
            {
                foreach (var v in biglietti) if (v.Value.fino < DateTime.UtcNow) biglietti.TryRemove(v.Key, out _);
                string b = Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
                biglietti[b] = (io.Id, DateTime.UtcNow.AddMinutes(1));
                return Results.Json(new { biglietto = b });
            }));
            app.MapPost("/partite/verifica", (HttpContext http, SoloBiglietto x) =>
            {
                lock (archivio.Lucchetto)
                {
                    if (!DalServer(http) && archivio.DaGettone(Gettone(http)) == null) return No(401, "Chi sei?");
                    if (x?.Biglietto == null || !biglietti.TryRemove(x.Biglietto, out var v) || v.fino < DateTime.UtcNow || archivio.Trova(v.id) is not { } c) return No(404, "Biglietto non valido.");
                    return Results.Json(new { id = c.Id, nome = c.Nome, aspetto = c.InUso(Posto.Aspetto), possedute = Artista.Insieme(c.Personaggi), livello = Artista.Livello(c.Esperienza), pezzi = c.Pezzi.ToArray(), medaglie = c.Medaglie.Keys.ToArray(), lega = c.Singolo.Nome });
                }
            });
            app.MapPost("/partite", (HttpContext http, Partita p) =>
            {
                if (!Esiti.Buona(p)) return No(400, "Risultato non valido.");
                lock (archivio.Lucchetto)
                {
                    // Il nostro server decide tutto. Chi ospita dal suo PC può raccontare solo un'amichevole a cui ha partecipato.
                    bool nostro = DalServer(http), classificata = nostro && p.Classificata;
                    Conto chi = nostro ? null : archivio.DaGettone(Gettone(http));
                    if (!nostro && (chi == null || p.Giocatori.All(g => g.Id != chi.Id))) return No(401, "Non puoi raccontare questa partita.");
                    foreach (var v in partiteViste) if (DateTime.UtcNow - v.Value > TimeSpan.FromHours(6)) partiteViste.TryRemove(v.Key, out _);
                    if (!partiteViste.TryAdd(p.Numero, DateTime.UtcNow)) return No(409, "Già contata.");
                    var esiti = new List<object>();
                    foreach (Risultato r in p.Giocatori)
                    {
                        if (archivio.Trova(r.Id) is not { } c) continue;
                        // Gli altri devono essere amici di chi ospita: nessuno può scrivere sul conto di uno sconosciuto.
                        if (!nostro && c != chi && !chi.Amici.Contains(c.Id)) continue;
                        object e = Esiti.Applica(c, p, r, classificata);
                        archivio.Salva(c);
                        var suoi = premi.GetOrAdd(c.Id, _ => new());
                        lock (suoi) { if (suoi.Count >= 5) suoi.RemoveAt(0); suoi.Add(e); }
                        esiti.Add(e);
                    }
                    return Results.Json(esiti);
                }
            });
            app.MapGet("/classifica", (HttpContext http) => Con(http, _ => Results.Json(new { posti = archivio.Tutti.Where(c => c.Singolo.Piazzato).OrderByDescending(c => c.Singolo.Punti).Take(50).Select(c => new { nome = c.Nome, lega = c.Singolo.Nome, punti = c.Singolo.Punti, tornei = c.TorneiVinti }).ToArray() })));
        }

        static string ParolaCattiva(string nome, string parola) =>
            parola is not { Length: >= 8 and <= 128 } ? "La parola d'ordine deve avere almeno 8 caratteri." : string.Equals(parola, nome, StringComparison.OrdinalIgnoreCase) ? "La parola d'ordine non può essere il tuo nome." : null;

        // Dopo otto errori si aspettano dieci minuti.
        static bool Aspetti(string chi) => sbagliati.TryGetValue(chi, out var s) && s.quanti >= 8 && DateTime.UtcNow - s.da < TimeSpan.FromMinutes(10);
        static void Sbagliato(string chi)
        {
            if (sbagliati.Count > 10000) sbagliati.Clear();
            sbagliati.AddOrUpdate(chi, (1, DateTime.UtcNow), (_, v) => DateTime.UtcNow - v.da > TimeSpan.FromMinutes(10) ? (1, DateTime.UtcNow) : (v.quanti + 1, v.da));
        }

        static void Lega(Conto a, Conto b)
        {
            a.Richieste.Remove(b.Id);
            b.Richieste.Remove(a.Id);
            if (!a.Amici.Contains(b.Id)) a.Amici.Add(b.Id);
            if (!b.Amici.Contains(a.Id)) b.Amici.Add(a.Id);
            archivio.Salva(a);
            archivio.Salva(b);
        }

        static object Mostra(Conto c)
        {
            bool inLinea = presenze.TryGetValue(c.Id, out var p) && DateTime.UtcNow - p.quando < TimeSpan.FromSeconds(30);
            return new { id = c.Id, nome = c.Nome, inLinea, dove = inLinea ? p.dove : "non in linea", lega = c.Singolo.Nome };
        }

        static string Aspetta(TimeSpan t) => t.TotalHours >= 1 ? $"riprova tra {Math.Ceiling(t.TotalHours)} ore." : $"riprova tra {Math.Ceiling(t.TotalMinutes)} minuti.";

        // Nei registri non finiscono nomi né indirizzi.
        static void Scrivi(string testo) => Console.WriteLine($"{DateTime.Now:HH:mm:ss} anagrafe: {testo}");
    }
}
