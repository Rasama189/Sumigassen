using System;
using System.Linq;
using System.Threading.Tasks;
using Sumi.Regole;
using Sumi.Regole.Test;

namespace Sumi.Simulatore
{
    /// <summary>Tornei interi tra computer: quanto durano, e se qualche scelta rende troppo o troppo poco.</summary>
    static class Tornei
    {
        public static int Gioca(string[] a)
        {
            int quanti = a.Length > 1 ? int.Parse(a[1]) : 200;
            var durate = new double[quanti];
            var classi = (Sottoclasse[])Enum.GetValues(typeof(Sottoclasse));
            var vinti = new int[classi.Length];
            // Vittorie e incontri giocati per ogni scelta: strade, passi, finali, anticipo.
            var peso = new (int v, int n)[24];
            Parallel.For(0, quanti, g =>
            {
                var caso = new Random(g * 31 + 5);
                var chi = Enumerable.Range(0, 16).Select(_ => classi[caso.Next(classi.Length)]).ToArray();
                var cammini = new Cammino[16];
                var set = new SetSpell[16];
                var t = new Tabellone();
                double totale = RegoleTorneo.SecondiScelta;
                for (int turno = 1; turno <= Tabellone.Turni; turno++)
                {
                    if (turno > 1) totale += RegoleTorneo.SecondiPausa;
                    float lungo = 0f;
                    for (int k = 0; k < Tabellone.QuantiIncontri(turno); k++)
                    {
                        int i = Tabellone.PrimoIncontro(turno) + k;
                        (int x, int y) = t.Sfidanti(i);
                        foreach (int p in new[] { x, y }) { (Scelta s, Cammino c) = RegoleTorneo.ACaso(caso, chi[p], turno, cammini[p], false); set[p] = s.set; cammini[p] = c; }
                        var e = EquilibrioTest.Gioca(chi[x], set[x], chi[y], set[y], g * 977 + i, 0.55f, RegoleTorneo.DotiDi(cammini[x]), RegoleTorneo.DotiDi(cammini[y]));
                        int vince = e.vincitore == 1 ? x : y, perde = vince == x ? y : x;
                        lungo = Math.Max(lungo, e.durata);
                        lock (peso) { Conta(peso, cammini[vince], turno, true); Conta(peso, cammini[perde], turno, false); }
                        t.Segna(i, vince);
                    }
                    totale += lungo + 3;
                }
                durate[g] = totale;
                lock (vinti) vinti[(int)chi[t.Campione]]++;
            });
            Array.Sort(durate);
            Console.WriteLine($"{quanti} tornei: durata media {durate.Average() / 60:F1} minuti, da {durate[quanti / 10] / 60:F1} a {durate[quanti * 9 / 10] / 60:F1}");
            string[] nomi = { "strada 1 attacco", "strada 2 resistenza", "strada 3 agilità", "", "polso fermo", "mente rapida", "guardia salda", "linfa", "spirito libero", "fonte", "", "", "finale ultimate", "finale senza debolezza", "finale danno", "finale vita", "", "anticipo ai quarti", "anticipo in semifinale", "anticipo in finale" };
            for (int i = 0; i < nomi.Length; i++) if (nomi[i].Length > 0 && peso[i].n > 0) Console.WriteLine($"  {nomi[i],-24} {100f * peso[i].v / peso[i].n,5:F1}% di vittorie su {peso[i].n}");
            Console.WriteLine("  Campioni: " + string.Join(", ", classi.OrderByDescending(s => vinti[(int)s]).Select(s => $"{s} {vinti[(int)s]}")));
            return 0;
        }

        static void Conta((int v, int n)[] p, Cammino c, int turno, bool vinto)
        {
            void Uno(int i) => p[i] = (p[i].v + (vinto ? 1 : 0), p[i].n + 1);
            if (turno < 2) return;
            Uno(c.strada - 1);
            if (turno >= 3) Uno(4 + (c.strada - 1) * 2 + c.passo - 1);
            if (turno == 4 && c.finale > 0) Uno(12 + c.finale - 1);
            if (c.anticipo) Uno(17 + turno - 2);
        }
    }
}
