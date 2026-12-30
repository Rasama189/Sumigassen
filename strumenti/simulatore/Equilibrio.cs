using System;
using System.Linq;
using System.Threading.Tasks;
using Sumi.Regole;
using Sumi.Regole.Test;

namespace Sumi.Simulatore
{
    /// <summary>Ogni sottoclasse contro tutte le altre: percentuale di vittorie e durata dei duelli.</summary>
    static class Equilibrio
    {
        static readonly Sottoclasse[] tutte = (Sottoclasse[])Enum.GetValues(typeof(Sottoclasse));
        static int N => tutte.Length;

        sealed class Conto
        {
            public readonly int[,] vinte = new int[N, N], giocate = new int[N, N];
            public readonly double[] durata = new double[N];
            public readonly int[] cadute = new int[N], scadute = new int[N];
            public int[,] perSet = new int[N, Tipi], giocateSet = new int[N, Tipi];

            /// <summary>Metà del peso ai set pieni, metà a quelli dei primi turni.</summary>
            public float Pesata(int i)
            {
                float pieni = 0f;
                for (int t = 0; t < 3; t++) pieni += 100f * perSet[i, t] / Math.Max(1, giocateSet[i, t]) / 3f;
                return (pieni + 100f * perSet[i, 3] / Math.Max(1, giocateSet[i, 3])) / 2f;
            }
            public float Quota(int i) { int v = 0, g = 0; for (int j = 0; j < N; j++) { v += vinte[i, j]; g += giocate[i, j]; } return 100f * v / Math.Max(1, g); }
            public int Giocate(int i) { int g = 0; for (int j = 0; j < N; j++) g += giocate[i, j]; return Math.Max(1, g); }
            public double Durata(int i) => durata[i] / Giocate(i);
            public double Media => durata.Sum() / Enumerable.Range(0, N).Sum(Giocate);
        }

        static Conto Gioca(int quanti, int seme)
        {
            var c = new Conto();
            Parallel.For(0, N * N, k =>
            {
                int i = k / N, j = k % N;
                if (i >= j) return;
                for (int d = 0; d < quanti; d++)
                {
                    var caso = new Random(d * 7919 + k + seme * 104729);
                    SetSpell si = Set(tutte[i], d, caso), sj = Set(tutte[j], d, caso);
                    bool scambia = d / Tipi % 2 == 1;
                    int s = 1000 + d * 31 + seme * 9973;
                    var e = scambia ? EquilibrioTest.Gioca(tutte[j], sj, tutte[i], si, s) : EquilibrioTest.Gioca(tutte[i], si, tutte[j], sj, s);
                    bool primo = (e.vincitore == 1) != scambia;
                    lock (c)
                    {
                        if (primo) c.vinte[i, j]++; else c.vinte[j, i]++;
                        c.giocate[i, j]++; c.giocate[j, i]++;
                        c.durata[i] += e.durata; c.durata[j] += e.durata;
                        c.giocateSet[i, d % Tipi]++; c.giocateSet[j, d % Tipi]++;
                        c.perSet[primo ? i : j, d % Tipi]++;
                        if (e.caduta) c.cadute[primo ? j : i]++;
                        if (e.durata >= Numeri.DurataMatch) { c.scadute[i]++; c.scadute[j]++; }
                    }
                }
            });
            return c;
        }

        public static int Tutte(string[] a)
        {
            int quanti = a.Length > 1 ? int.Parse(a[1]) : 100;
            Conto c = Gioca(quanti, 0);
            Console.WriteLine($"Vittorie della riga contro la colonna, {quanti} duelli per coppia");
            Console.Write(new string(' ', 17));
            for (int j = 0; j < N; j++) Console.Write($"{Sigla(j),5}");
            Console.WriteLine(" | tutte   base  avanz  misti  pochi  durata cadute scaduti");
            int fuori = 0;
            for (int i = 0; i < N; i++)
            {
                Console.Write($"{tutte[i],-17}");
                for (int j = 0; j < N; j++) Console.Write(i == j ? "    ·" : $"{100f * c.vinte[i, j] / quanti,5:F0}");
                float quota = c.Quota(i);
                bool ok = quota is >= 40f and <= 60f;
                if (!ok) fuori++;
                string S(int s) => $"{100f * c.perSet[i, s] / Math.Max(1, c.giocateSet[i, s]),6:F0}";
                Console.WriteLine($" | {quota,4:F0}%{(ok ? " " : "!")}{S(0)} {S(1)} {S(2)} {S(3)}  {c.Durata(i),5:F0} s {100f * c.cadute[i] / c.Giocate(i),4:F0}% {100f * c.scadute[i] / c.Giocate(i),4:F0}%");
            }
            Console.WriteLine($"Durata media {c.Media:F0} s. " + (fuori == 0 ? "Tutte tra il 40% e il 60%." : fuori + " fuori dalla fascia 40-60%."));
            return fuori == 0 ? 0 : 1;
        }

        /// <summary>
        /// Cerca da sé le tarature: chi vince troppo fa meno danno, chi perde ne fa di più, e tutte insieme portano la durata media
        /// verso i 90 secondi del documento. Stampa i numeri da copiare in Schede.cs.
        /// </summary>
        public static int Tara(string[] a)
        {
            int giri = a.Length > 1 ? int.Parse(a[1]) : 12, quanti = a.Length > 2 ? int.Parse(a[2]) : 24;
            double[] t = tutte.Select(s => (double)Schede.TaraturaDi(s)).ToArray();
            for (int g = 0; g < giri; g++)
            {
                Conto c = Gioca(quanti, g + 1);
                double passo = g < giri / 2 ? 0.9 : 0.45;
                double durata = Math.Pow(c.Media / 90.0, 0.7);
                for (int i = 0; i < N; i++)
                {
                    t[i] *= Math.Exp(passo * (50 - c.Pesata(i)) / 100.0) * durata;
                    t[i] = Math.Clamp(t[i], 0.4, 1.6);
                    Schede.Tara(tutte[i], (float)t[i]);
                }
                Console.WriteLine($"giro {g + 1}: durata {c.Media:F0} s, dal {Enumerable.Range(0, N).Min(c.Pesata):F0}% al {Enumerable.Range(0, N).Max(c.Pesata):F0}%");
            }
            for (int i = 0; i < N; i++) Console.WriteLine($"{tutte[i]} {t[i].ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}");
            return 0;
        }

        static string Sigla(int j) { string s = tutte[j].ToString(); return s[..Math.Min(4, s.Length)]; }

        // Quattro tipi di set: di base, avanzato, sei spell a caso, e quelli dei primi turni di un torneo, da tre a cinque spell.
        const int Tipi = 4;
        static SetSpell Set(Sottoclasse s, int d, Random caso) => (d % Tipi) switch
        {
            0 => Schede.SetIniziale(s),
            1 => Schede.SetAvanzato(s),
            2 => Scelta.ACaso(caso, s).set,
            _ => RegoleTorneo.ACaso(caso, s, d / Tipi % 3 + 1, default, false).Item1.set
        };
    }
}
