using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Sumi.Anagrafe
{
    /// <summary>
    /// I conti, in memoria e su disco. Ogni conto è un file: si scrive prima accanto e poi si scambia, così un blackout a metà non rovina niente.
    /// Un solo lucchetto per tutti: con poche migliaia di giocatori è più che sufficiente e non si sbaglia.
    /// </summary>
    public sealed class Archivio
    {
        const int Giri = 210_000;
        static readonly TimeSpan DurataSessione = TimeSpan.FromDays(30);
        static readonly JsonSerializerOptions comeScrivere = new() { WriteIndented = true };

        readonly string cartella;
        readonly Dictionary<string, Conto> perId = new();
        readonly Dictionary<string, string> perNome = new(StringComparer.Ordinal);
        readonly Dictionary<string, string> perSessione = new();
        public readonly object Lucchetto = new();

        public Archivio(string dati)
        {
            cartella = Path.Combine(dati, "conti");
            Directory.CreateDirectory(cartella);
            foreach (string f in Directory.EnumerateFiles(cartella, "*.json"))
            {
                Conto c = JsonSerializer.Deserialize<Conto>(File.ReadAllText(f));
                perId[c.Id] = c;
                perNome[Chiave(c.Nome)] = c.Id;
                foreach (string s in c.Sessioni.Keys) perSessione[s] = c.Id;
            }
        }

        public int Quanti { get { lock (Lucchetto) return perId.Count; } }

        /// <summary>Due nomi che si leggono uguali sono lo stesso nome.</summary>
        static string Chiave(string nome) => nome.Normalize(NormalizationForm.FormKC).ToUpperInvariant();

        public Conto Trova(string id) => id != null && perId.TryGetValue(id, out Conto c) ? c : null;
        public Conto PerNome(string nome) => perNome.TryGetValue(Chiave(nome ?? ""), out string id) ? perId[id] : null;
        public IEnumerable<Conto> Tutti => perId.Values;

        public void Salva(Conto c)
        {
            string f = Path.Combine(cartella, c.Id + ".json"), accanto = f + ".nuovo";
            File.WriteAllText(accanto, JsonSerializer.Serialize(c, comeScrivere));
            File.Move(accanto, f, overwrite: true);
        }

        // ---------- creare, entrare, uscire ----------

        /// <summary>Un nome va bene se ha da 3 a 14 lettere, cifre o segni semplici. "Bot" è riservato al computer.</summary>
        public static bool NomeBuono(string nome)
        {
            if (nome == null || nome != nome.Trim() || nome.Length is < 3 or > 14 || Encoding.UTF8.GetByteCount(nome) > 28) return false;
            if (nome.StartsWith("Bot", StringComparison.OrdinalIgnoreCase) && (nome.Length == 3 || !char.IsLetter(nome[3]))) return false;
            return nome.All(c => char.IsLetterOrDigit(c) || c is ' ' or '_' or '-' or '.' or '\'');
        }

        public Conto Crea(string nome, string parola)
        {
            byte[] sale = RandomNumberGenerator.GetBytes(16);
            var c = new Conto { Id = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant(), Nome = nome, Nato = DateTime.UtcNow, Sale = Convert.ToBase64String(sale), Impronta = Convert.ToBase64String(Impronta(parola, sale)) };
            perId[c.Id] = c;
            perNome[Chiave(nome)] = c.Id;
            return c;
        }

        // ---------- codice di recupero ----------

        // Niente I, L, O e U: copiando a mano si confondono con 1, 0 e V.
        const string Segni = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        /// <summary>Un codice nuovo, che toglie valore a quello di prima. Lo si legge una volta sola: qui ne resta l'impronta.</summary>
        public string NuovoRecupero(Conto c)
        {
            // Venti segni a caso sono cento bit: non si indovinano, quindi basta un'impronta semplice.
            string codice = RandomNumberGenerator.GetString(Segni, 20);
            c.Recupero = ImprontaGettone(codice);
            Salva(c);
            return string.Join("-", codice.Chunk(5).Select(p => new string(p)));
        }

        /// <summary>Vale anche in minuscolo, senza trattini, e con le lettere che si confondono con i numeri.</summary>
        public static bool RecuperoGiusto(Conto c, string codice)
        {
            string pulito = new((codice ?? "").ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).Select(x => x switch { 'O' => '0', 'I' or 'L' => '1', 'U' => 'V', _ => x }).ToArray());
            return c?.Recupero != null && pulito.Length == 20 && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(ImprontaGettone(pulito)), Encoding.ASCII.GetBytes(c.Recupero));
        }

        /// <summary>Cambia la parola d'ordine e chiude tutte le sessioni: chi era entrato con quella vecchia resta fuori.</summary>
        public void CambiaParola(Conto c, string parola)
        {
            byte[] sale = RandomNumberGenerator.GetBytes(16);
            c.Sale = Convert.ToBase64String(sale);
            c.Impronta = Convert.ToBase64String(Impronta(parola, sale));
            foreach (string s in c.Sessioni.Keys) perSessione.Remove(s);
            c.Sessioni.Clear();
            Salva(c);
        }

        static byte[] Impronta(string parola, byte[] sale) => Rfc2898DeriveBytes.Pbkdf2(parola, sale, Giri, HashAlgorithmName.SHA512, 32);

        static readonly byte[] saleFinto = RandomNumberGenerator.GetBytes(16);

        /// <summary>Il conto fa comunque lo stesso lavoro anche se il nome non esiste: dal tempo di risposta non si capisce chi è iscritto.</summary>
        public static bool ParolaGiusta(Conto c, string parola)
        {
            byte[] calcolata = Impronta(parola ?? "", c != null ? Convert.FromBase64String(c.Sale) : saleFinto);
            return c != null && CryptographicOperations.FixedTimeEquals(calcolata, Convert.FromBase64String(c.Impronta));
        }

        static string ImprontaGettone(string g) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(g)));

        /// <summary>Apre una sessione. Il gettone lo conosce solo chi entra: qui ne resta l'impronta.</summary>
        public string Apri(Conto c)
        {
            foreach (string vecchia in c.Sessioni.Where(s => s.Value < DateTime.UtcNow).Select(s => s.Key).ToList()) { c.Sessioni.Remove(vecchia); perSessione.Remove(vecchia); }
            // Al massimo dieci PC insieme: oltre, si chiude la sessione più vecchia.
            while (c.Sessioni.Count >= 10) { string prima = c.Sessioni.MinBy(s => s.Value).Key; c.Sessioni.Remove(prima); perSessione.Remove(prima); }
            string gettone = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            string i = ImprontaGettone(gettone);
            c.Sessioni[i] = DateTime.UtcNow + DurataSessione;
            perSessione[i] = c.Id;
            Salva(c);
            return gettone;
        }

        public Conto DaGettone(string gettone)
        {
            if (string.IsNullOrEmpty(gettone) || !perSessione.TryGetValue(ImprontaGettone(gettone), out string id)) return null;
            Conto c = Trova(id);
            return c != null && c.Sessioni.TryGetValue(ImprontaGettone(gettone), out DateTime fino) && fino > DateTime.UtcNow ? c : null;
        }

        public void Chiudi(Conto c, string gettone)
        {
            string i = ImprontaGettone(gettone);
            c.Sessioni.Remove(i);
            perSessione.Remove(i);
            Salva(c);
        }

        /// <summary>Cancella tutto di un giocatore, anche dagli elenchi degli altri.</summary>
        public void Elimina(Conto c)
        {
            foreach (string s in c.Sessioni.Keys) perSessione.Remove(s);
            perId.Remove(c.Id);
            perNome.Remove(Chiave(c.Nome));
            foreach (Conto a in perId.Values.ToList())
            {
                bool toccato = a.Amici.Remove(c.Id) | a.Richieste.Remove(c.Id);
                if (a.EliminatoDa == c.Id) { a.EliminatoDa = null; toccato = true; }
                if (toccato) Salva(a);
            }
            File.Delete(Path.Combine(cartella, c.Id + ".json"));
        }
    }
}
