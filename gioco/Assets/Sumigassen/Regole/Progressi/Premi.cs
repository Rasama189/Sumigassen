using System;
using System.Collections.Generic;

namespace Sumi.Regole
{
    /// <summary>Quante gocce d'inchiostro si guadagnano. La moneta si ottiene solo giocando.</summary>
    public static class Premi
    {
        public const string Moneta = "gocce d'inchiostro";
        /// <summary>Il massimo che si può guadagnare in un giorno con le partite amichevoli, ospitate da un giocatore.</summary>
        public const int TettoAmichevoli = 200;

        public static int Di(Livello l) => l switch { Livello.Bronzo => 5, Livello.Argento => 15, Livello.Oro => 40, _ => 150 };

        public static int Medaglie(IEnumerable<int> medaglie)
        {
            int t = 0;
            foreach (int id in medaglie) if (Sumi.Regole.Medaglie.Trova(id) is { } m) t += Di(m.livello);
            return t;
        }

        /// <summary>Più avanti si arriva più si riceve, con differenze contenute. Anche chi esce subito prende qualcosa.</summary>
        public static int Torneo(int turno, bool campione) => campione ? 90 : turno switch { 4 => 60, 3 => 45, 2 => 30, _ => 20 };
        public static int Partita(bool vinta) => vinta ? 10 : 5;

        /// <summary>Un'amichevole vale la metà e si ferma al tetto del giorno.</summary>
        public static int Amichevole(int crediti, int giaOggi) => Math.Clamp(crediti / 2, 0, Math.Max(0, TettoAmichevoli - giaOggi));
    }
}
