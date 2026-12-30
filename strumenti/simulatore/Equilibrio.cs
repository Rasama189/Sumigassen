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
        public static int Tutte(string[] a)
        {
            int quanti = a.Length > 1 ? int.Parse(a[1]) : 100;
            var tutte = (Sottoclasse[])Enum.GetValues(typeof(Sottoclasse));
            int n = tutte.Length;
            var vinte = new float[n, n];
            var durata = new double[n, n];
            var cadute = new int[n];
            Parallel.For(0, n * n, k =>
            {
                int i = k / n, j = k % n;
                if (i >= j) return;
                for (int d = 0; d < quanti; d++)
                {
                    var caso = new Random(d * 7919 + k);
                    SetSpell si = Set(tutte[i], d, caso), sj = Set(tutte[j], d, caso);
                    bool scambia = d % 4 >= 2;
                    var e = scambia ? EquilibrioTest.Gioca(tutte[j], sj, tutte[i], si, 1000 + d * 31) : EquilibrioTest.Gioca(tutte[i], si, tutte[j], sj, 1000 + d * 31);
                    bool primo = (e.vincitore == 1) != scambia;
                    lock (durata)
                    {
                        if (primo) vinte[i, j]++; else vinte[j, i]++;
                        durata[i, j] += e.durata; durata[j, i] += e.durata;
                        if (e.caduta) cadute[primo ? j : i]++;
                    }
                }
            });
            Console.WriteLine("Percentuale di vittorie della riga contro la colonna, " + quanti + " duelli per coppia");
            Console.Write(new string(' ', 14));
            for (int j = 0; j < n; j++) Console.Write($"{tutte[j].ToString()[..Math.Min(5, tutte[j].ToString().Length)],6}");
            Console.WriteLine("  | contro tutte  durata  cadute");
            int fuori = 0;
            for (int i = 0; i < n; i++)
            {
                Console.Write($"{tutte[i],-14}");
                float v = 0; double t = 0;
                for (int j = 0; j < n; j++)
                {
                    if (i == j) { Console.Write("     ·"); continue; }
                    v += vinte[i, j]; t += durata[i, j];
                    Console.Write($"{100f * vinte[i, j] / quanti,6:F0}");
                }
                float quota = 100f * v / (quanti * Math.Max(1, n - 1));
                bool ok = quota is >= 40f and <= 60f;
                if (!ok) fuori++;
                Console.WriteLine($"  | {quota,5:F1}% {(ok ? " " : "!")}  {t / (quanti * Math.Max(1, n - 1)),6:F0} s  {100f * cadute[i] / (quanti * Math.Max(1, n - 1)),4:F0}%");
            }
            Console.WriteLine(fuori == 0 ? "Tutte tra il 40% e il 60%." : fuori + " fuori dalla fascia 40-60%.");
            return fuori == 0 ? 0 : 1;
        }

        // Un terzo con il set di base, un terzo con quello avanzato, un terzo a caso.
        static SetSpell Set(Sottoclasse s, int d, Random caso) => (d % 3) switch
        {
            0 => Schede.SetIniziale(s),
            1 => Schede.SetAvanzato(s),
            _ => Scelta.ACaso(caso, s).set
        };
    }
}
