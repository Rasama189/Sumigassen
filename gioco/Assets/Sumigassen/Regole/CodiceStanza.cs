using System;
using System.Text;

namespace Sumi.Regole
{
    /// <summary>
    /// I codici da dare a un amico. Ce ne sono di due lunghezze: cinque lettere quando c'è il server, che conosce la stanza;
    /// otto quando si ospita dal proprio PC, e allora il codice contiene l'indirizzo a cui collegarsi.
    /// </summary>
    public static class CodiceStanza
    {
        // Senza I, O, 0 e 1: a voce e a mano si confondono.
        const string Lettere = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        public const int LunghezzaServer = 5, LunghezzaDiretta = 8;
        /// <summary>Si ospita su una di sedici porte, a partire da questa.</summary>
        public const ushort PrimaPorta = 7979;
        public const int Porte = 16;

        /// <summary>Toglie spazi e trattini e rende maiuscolo ciò che il giocatore ha scritto.</summary>
        public static string Pulisci(string testo)
        {
            var b = new StringBuilder();
            foreach (char c in (testo ?? "").ToUpperInvariant()) if (Lettere.IndexOf(c) >= 0) b.Append(c);
            return b.ToString();
        }

        public static string Mostra(string codice) => codice.Length == LunghezzaDiretta ? codice[..4] + "-" + codice[4..] : codice;

        /// <summary>Un codice di cinque lettere tirato a sorte. Passare un generatore sicuro: indovinarlo non deve essere facile.</summary>
        public static string ACaso(Func<int, int> sorteggia)
        {
            var c = new char[LunghezzaServer];
            for (int i = 0; i < c.Length; i++) c[i] = Lettere[sorteggia(Lettere.Length)];
            return new string(c);
        }

        /// <summary>Il codice di chi ospita dal proprio PC.</summary>
        public static string DaIndirizzo(byte a, byte b, byte c, byte d, ushort porta)
        {
            int scarto = porta - PrimaPorta;
            if (scarto < 0 || scarto >= Porte) throw new ArgumentOutOfRangeException(nameof(porta));
            ulong n = (ulong)a << 32 | (ulong)b << 24 | (ulong)c << 16 | (ulong)d << 8 | (ulong)scarto << 4;
            n |= Controllo(n);
            var testo = new char[LunghezzaDiretta];
            for (int i = 0; i < testo.Length; i++) testo[i] = Lettere[(int)(n >> 5 * (testo.Length - 1 - i) & 31)];
            return new string(testo);
        }

        /// <summary>Rilegge l'indirizzo. Falso se il codice è sbagliato: un errore di battitura su sedici può sfuggire, non di più.</summary>
        public static bool Leggi(string codice, out string ip, out ushort porta)
        {
            ip = null;
            porta = 0;
            codice = Pulisci(codice);
            if (codice.Length != LunghezzaDiretta) return false;
            ulong n = 0;
            foreach (char c in codice) n = n << 5 | (uint)Lettere.IndexOf(c);
            if ((n & 15) != Controllo(n & ~15UL)) return false;
            ip = $"{n >> 32 & 255}.{n >> 24 & 255}.{n >> 16 & 255}.{n >> 8 & 255}";
            porta = (ushort)(PrimaPorta + (int)(n >> 4 & 15));
            return true;
        }

        static ulong Controllo(ulong n)
        {
            ulong s = 9;
            for (n >>= 4; n != 0; n >>= 4) s = s * 5 + (n & 15) + 3;
            return (s ^ s >> 4 ^ s >> 9) & 15;
        }
    }
}
