using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Regole
{
    /// <summary>
    /// Il livello artista: si gioca, si prende esperienza e a certi livelli si possono comprare altre sottoclassi.
    /// Qui le sottoclassi sono numeri, nell'ordine dell'enum Sottoclasse: il servizio degli account non conosce le spell.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class Artista
    {
        public const int LivelloMassimo = 30, Quante = 18, DaScegliere = 2;
        /// <summary>L'esperienza che le amichevoli possono dare in un giorno: circa sei ore di gioco.</summary>
        public const int TettoAmichevoli = 6000;

        /// <summary>Lava, Ghiaccio, Fulmine, Ossidiana, Ombra, Paladino del sole: una per elemento. Le prime due si scelgono tra queste.</summary>
        public static readonly int[] Semplici = { 0, 1, 6, 11, 14, 17 };

        // A che livello ogni sottoclasse diventa acquistabile e quanto costa.
        static readonly (int livello, int prezzo, int[] chi)[] gradini =
        {
            (3, 150, Semplici),
            (6, 200, new[] { 2, 9 }),    // Plasma, Fango
            (9, 250, new[] { 7, 5 }),    // Lama del vento, Bestie marine
            (13, 300, new[] { 3, 15 }),  // Cenere, Sacerdote
            (17, 350, new[] { 10, 13 }), // Geomante, Maledizioni
            (21, 400, new[] { 8, 16 }),  // Vuoto, Prisma
            (25, 450, new[] { 4, 12 })   // Profondità marine, Warlock
        };

        // ---------- livelli ----------

        /// <summary>I punti che servono per passare da un livello al successivo.</summary>
        public static int Serve(int livello) => livello >= LivelloMassimo ? 0 : 100 + 85 * (livello - 1);

        /// <summary>Il titolo da mostrare, per chi è arrivato in fondo. Vuoto finché non lo si ha.</summary>
        public static string Titolo(int livello) => livello >= LivelloMassimo ? "Maestro d'inchiostro" : "";

        public static int Livello(int esperienza)
        {
            int livello = 1;
            while (livello < LivelloMassimo && esperienza >= Serve(livello)) esperienza -= Serve(livello++);
            return livello;
        }

        /// <summary>I punti già fatti dentro il livello e quanti ne servono in tutto. Al massimo sono zero e zero.</summary>
        public static (int fatti, int servono) NelLivello(int esperienza)
        {
            int livello = Livello(esperienza);
            if (livello >= LivelloMassimo) return (0, 0);
            for (int l = 1; l < livello; l++) esperienza -= Serve(l);
            return (Math.Max(0, esperienza), Serve(livello));
        }

        // ---------- esperienza ----------

        /// <summary>I modi sono quelli con cui si racconta una partita. I primati sono solo medaglie: la partita è già stata contata.</summary>
        public static int Esperienza(string modo, bool vinto, int turno, bool campione) => modo switch
        {
            "duello" => vinto ? 60 : 40,
            "squadre2" or "squadre3" => vinto ? 75 : 50,
            "torneo" or "torneo2" or "torneo3" => campione ? 350 : turno switch { 4 => 280, 3 => 220, 2 => 170, _ => 120 },
            _ => 0
        };

        /// <summary>Contro soli computer vale metà. Il tetto del giorno ferma chi racconta partite mai giocate.</summary>
        public static int Amichevole(int esperienza, int umani, int giaOggi) => Math.Clamp(umani > 1 ? esperienza : esperienza / 2, 0, Math.Max(0, TettoAmichevoli - giaOggi));

        // ---------- sottoclassi ----------

        static (int livello, int prezzo) Gradino(int sottoclasse)
        {
            foreach (var (livello, prezzo, chi) in gradini) if (Array.IndexOf(chi, sottoclasse) >= 0) return (livello, prezzo);
            return (int.MaxValue, int.MaxValue);
        }

        /// <summary>Il livello da cui si può comprare.</summary>
        public static int LivelloDi(int sottoclasse) => Gradino(sottoclasse).livello;
        public static int PrezzoDi(int sottoclasse) => Gradino(sottoclasse).prezzo;
        public static bool Esiste(int sottoclasse) => sottoclasse is >= 0 and < Quante;

        /// <summary>Le sottoclassi che diventano acquistabili passando da un livello a un altro.</summary>
        public static IEnumerable<int> SbloccateTra(int prima, int dopo)
        {
            foreach (var (livello, _, chi) in gradini)
                if (livello > prima && livello <= dopo) foreach (int s in chi) yield return s;
        }

        public static bool PrimeBuone(int a, int b) => a != b && Array.IndexOf(Semplici, a) >= 0 && Array.IndexOf(Semplici, b) >= 0;

        // ---------- ciò che si possiede, un bit per sottoclasse ----------

        public const int TutteQuante = (1 << Quante) - 1;
        /// <summary>Chi gioca senza account, con altre persone, usa Lava e Ghiaccio.</summary>
        public const int SenzaConto = 0b11;

        public static int Insieme(IEnumerable<int> sottoclassi)
        {
            int t = 0;
            if (sottoclassi != null) foreach (int s in sottoclassi) if (Esiste(s)) t |= 1 << s;
            return t;
        }

        public static bool Ha(int insieme, int sottoclasse) => Esiste(sottoclasse) && (insieme >> sottoclasse & 1) != 0;

        /// <summary>La sottoclasse chiesta se si può usare, altrimenti la prima che si possiede.</summary>
        public static int Concessa(int insieme, int chiesta)
        {
            if (Ha(insieme, chiesta)) return chiesta;
            for (int s = 0; s < Quante; s++) if (Ha(insieme, s)) return s;
            return 0;
        }
    }
}
