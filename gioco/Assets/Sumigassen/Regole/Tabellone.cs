using System;
using System.Collections.Generic;

namespace Sumi.Regole
{
    /// <summary>
    /// Il tabellone di un torneo da sedici, a eliminazione diretta. I partecipanti hanno un posto da 0 a 15;
    /// gli incontri si contano da 0 a 14: otto ottavi, quattro quarti, due semifinali e la finale.
    /// Sta in pochi numeri, così la rete lo manda a tutti senza fatica.
    /// </summary>
    [Serializable]
    public struct Tabellone
    {
        public const int Partecipanti = 16, Turni = 4, Incontri = 15;
        /// <summary>A squadre sono otto: ognuna occupa una linea ogni due e si parte direttamente dai quarti.</summary>
        public const int Squadre = 8, TagliaMassima = 3, PostiMassimi = Squadre * TagliaMassima;

        /// <summary>Il tabellone di un torneo a squadre: gli ottavi risultano già giocati, così dai quarti in poi è tutto uguale.</summary>
        public static Tabellone PerSquadre => new() { giocati = (1 << Squadre) - 1 };

        /// <summary>Quante persone servono per riempirlo.</summary>
        public static int Posti(int taglia) => taglia <= 1 ? Partecipanti : Squadre * taglia;
        public static int PrimoTurno(int taglia) => taglia <= 1 ? 1 : 2;
        /// <summary>Dal posto di una persona alla sua linea nel tabellone. In un torneo da soli sono la stessa cosa.</summary>
        public static int LineaDi(int posto, int taglia) => taglia <= 1 || posto < 0 ? posto : posto / taglia * 2;
        /// <summary>I posti delle persone che stanno su una linea.</summary>
        public static IEnumerable<int> PostiDi(int linea, int taglia)
        {
            if (linea < 0) yield break;
            if (taglia <= 1) { yield return linea; yield break; }
            for (int k = 0; k < taglia; k++) yield return linea / 2 * taglia + k;
        }

        /// <summary>Un bit per incontro: è stato giocato, e ha vinto chi sta sotto.</summary>
        public int giocati, sotto;

        public static string NomeTurno(int turno) => turno switch { 1 => "Ottavi", 2 => "Quarti", 3 => "Semifinale", 4 => "Finale", _ => "" };

        /// <summary>Da quale turno arriva una spell. A squadre i turni sono tre, e l'ultimo porta tutto ciò che resta.</summary>
        public static string DalTurno(int turno, bool squadre = false) => (squadre && turno > 1 ? Math.Min(4, turno + 1) : turno) switch { 2 => "Dai quarti", 3 => "Dalla semifinale", 4 => "Dalla finale", _ => "Subito" };

        /// <summary>Quanti incontri ha un turno: 8, 4, 2, 1.</summary>
        public static int QuantiIncontri(int turno) => Partecipanti >> turno;
        /// <summary>Il numero del primo incontro di un turno: 0, 8, 12, 14.</summary>
        public static int PrimoIncontro(int turno) => Partecipanti - (Partecipanti >> turno - 1);
        public static int TurnoDi(int incontro) => incontro < 8 ? 1 : incontro < 12 ? 2 : incontro < 14 ? 3 : 4;

        public readonly bool Giocato(int incontro) => (giocati >> incontro & 1) != 0;

        /// <summary>I due posti che si affrontano. -1 se non si sa ancora.</summary>
        public readonly (int sopra, int sotto) Sfidanti(int incontro)
        {
            int turno = TurnoDi(incontro), i = incontro - PrimoIncontro(turno);
            if (turno == 1) return (i * 2, i * 2 + 1);
            int prima = PrimoIncontro(turno - 1) + i * 2;
            return (Vincitore(prima), Vincitore(prima + 1));
        }

        /// <summary>Il posto di chi ha vinto, -1 se l'incontro non è stato giocato.</summary>
        public readonly int Vincitore(int incontro)
        {
            if (!Giocato(incontro)) return -1;
            (int su, int giu) = Sfidanti(incontro);
            return (sotto >> incontro & 1) != 0 ? giu : su;
        }

        public void Segna(int incontro, int vincitore)
        {
            (int su, int giu) = Sfidanti(incontro);
            if (Giocato(incontro)) throw new InvalidOperationException($"L'incontro {incontro} è già stato giocato");
            if (su < 0 || giu < 0) throw new InvalidOperationException($"L'incontro {incontro} aspetta ancora un avversario");
            if (vincitore != su && vincitore != giu) throw new ArgumentException($"Il posto {vincitore} non gioca l'incontro {incontro}");
            giocati |= 1 << incontro;
            if (vincitore == giu) sotto |= 1 << incontro;
        }

        public readonly bool TurnoFinito(int turno)
        {
            for (int i = 0; i < QuantiIncontri(turno); i++) if (!Giocato(PrimoIncontro(turno) + i)) return false;
            return true;
        }

        public readonly int Campione => Vincitore(Incontri - 1);

        /// <summary>L'incontro di un partecipante in un turno. Vale anche prima di sapere se ci arriverà.</summary>
        public static int IncontroDi(int posto, int turno) => PrimoIncontro(turno) + (posto >> turno);

        /// <summary>Il turno in cui è uscito, zero se è ancora in gara.</summary>
        public readonly int UscitoAl(int posto)
        {
            for (int t = 1; t <= Turni; t++)
            {
                int i = IncontroDi(posto, t);
                if (!Giocato(i)) return 0;
                if (Vincitore(i) != posto) return t;
            }
            return 0;
        }

        /// <summary>
        /// I possibili avversari in un turno: uno solo se è già deciso, altrimenti i due che si stanno giocando il posto.
        /// </summary>
        public readonly List<int> ProssimiAvversari(int posto, int turno)
        {
            var possibili = new List<int>();
            if (turno == 1) { possibili.Add(posto ^ 1); return possibili; }
            int mio = IncontroDi(posto, turno - 1), altro = mio ^ 1;
            altro = PrimoIncontro(turno - 1) + ((mio - PrimoIncontro(turno - 1)) ^ 1);
            int v = Vincitore(altro);
            if (v >= 0) { possibili.Add(v); return possibili; }
            (int a, int b) = Sfidanti(altro);
            if (a >= 0) possibili.Add(a);
            if (b >= 0) possibili.Add(b);
            return possibili;
        }

        /// <summary>
        /// L'ordine in cui assegnare i posti: chi entra insieme finisce in zone lontane, così gli amici si incontrano il più tardi possibile.
        /// </summary>
        public static readonly int[] OrdineDeiPosti = { 0, 8, 4, 12, 2, 10, 6, 14, 1, 9, 5, 13, 3, 11, 7, 15 };
        /// <summary>Lo stesso per le otto squadre: le prime due si trovano solo in finale.</summary>
        public static readonly int[] OrdineDelleSquadre = { 0, 4, 2, 6, 1, 5, 3, 7 };
    }
}
