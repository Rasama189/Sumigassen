using System;

namespace Sumi.Regole
{
    /// <summary>
    /// Le sette leghe: sei con tre divisioni da cento punti, poi il Capolavoro, che è una classifica unica.
    /// I punti sono un numero solo che cresce da zero: lega e divisione si leggono da lì.
    /// </summary>
    public static class Leghe
    {
        public const int PerDivisione = 100, Divisioni = 3, PerLega = PerDivisione * Divisioni, Capolavoro = 6;
        /// <summary>Quanti tornei decidono la lega di partenza.</summary>
        public const int Piazzamenti = 5;
        /// <summary>Per quanti tornei chi è appena salito non può scendere di lega.</summary>
        public const int Cuscinetto = 3;
        /// <summary>Dopo quanti secondi in coda si accettano avversari della lega vicina. Mai oltre.</summary>
        public const int SecondiPerAllargare = 30;

        static readonly string[] nomi = { "Scarabocchio", "Schizzo", "Matita", "Carboncino", "Inchiostro", "Colore", "Capolavoro" };
        static readonly string[] numeri = { "III", "II", "I" };

        public static int Lega(int punti) => Math.Min(Capolavoro, Math.Max(0, punti) / PerLega);
        public static string NomeLega(int lega) => nomi[Math.Clamp(lega, 0, Capolavoro)];
        public static int Quante => nomi.Length;

        /// <summary>Per esempio "Matita II", oppure "Capolavoro, 45 punti".</summary>
        public static string Nome(int punti)
        {
            int l = Lega(punti);
            return l == Capolavoro ? $"Capolavoro, {punti - Capolavoro * PerLega} punti" : $"{nomi[l]} {numeri[Math.Max(0, punti) % PerLega / PerDivisione]}";
        }

        /// <summary>I punti dentro la divisione, da 0 a 99.</summary>
        public static int NellaDivisione(int punti) => Lega(punti) == Capolavoro ? punti - Capolavoro * PerLega : Math.Max(0, punti) % PerDivisione;

        /// <summary>
        /// I punti di un torneo secondo l'ultimo turno giocato, da 1 a 4. I posti dati al computer fanno valere meno i guadagni, mai le perdite.
        /// </summary>
        /// <param name="umani">Quanti giocatori veri c'erano.</param>
        /// <param name="posti">Su quanti: sedici da soli, di più a squadre.</param>
        public static int Punti(int turno, bool campione, int umani, int posti = 16)
        {
            int p = campione ? 60 : turno switch { 4 => 35, 3 => 20, 2 => 5, _ => -20 };
            return p <= 0 ? p : Math.Max(1, (int)Math.Round(p * (0.25 + 0.75 * Math.Clamp(umani - 1, 0, posti - 1) / (posti - 1.0))));
        }

        /// <summary>Da dove si comincia dopo i tornei di piazzamento: chi li vince tutti parte dal Carboncino.</summary>
        public static int Partenza(int sommaDeiPunti)
        {
            double media = sommaDeiPunti / (double)Piazzamenti, quota = Math.Clamp((media + 20) / 80.0, 0, 1);
            return (int)Math.Round(quota * 9) * PerDivisione;
        }

        /// <summary>Applica un risultato a chi ha già una lega. Restituisce i nuovi punti e quanto cuscinetto resta.</summary>
        public static (int punti, int cuscinetto) Applica(int punti, int cuscinetto, int guadagno)
        {
            int prima = Lega(punti), nuovi = Math.Max(0, punti + guadagno), dopo = Lega(nuovi);
            if (dopo > prima) return (nuovi, Cuscinetto);
            if (dopo < prima && cuscinetto > 0) return (prima * PerLega, cuscinetto - 1);
            return (nuovi, Math.Max(0, cuscinetto - 1));
        }

        public static bool Insieme(int legaA, int legaB, double secondiInCoda) => Math.Abs(legaA - legaB) <= (secondiInCoda >= SecondiPerAllargare ? 1 : 0);

        /// <summary>
        /// Il punteggio nascosto, con cui la coda abbina dentro la lega. Sale se si arriva più avanti di quanto ci si aspettava contro quel campo.
        /// </summary>
        public static double Bravura(double mia, double mediaDegliAltri, int turno, bool campione)
        {
            double atteso = 1.0 / (1.0 + Math.Pow(10, (mediaDegliAltri - mia) / 400.0)), fatto = campione ? 1.0 : (turno - 1) / 4.0 + 0.1;
            return mia + 48 * (fatto - (0.1 + 0.55 * atteso));
        }
    }

    /// <summary>Chi abbandona aspetta, ogni volta di più. Finire i tornei fa scendere di nuovo.</summary>
    public static class Penalita
    {
        public const int TorneiPerScendere = 5;

        public static TimeSpan Attesa(int livello) => livello switch
        {
            <= 0 => TimeSpan.Zero,
            1 => TimeSpan.FromMinutes(10),
            2 => TimeSpan.FromMinutes(30),
            3 => TimeSpan.FromDays(1),
            _ => TimeSpan.FromDays(2)
        };
    }
}
