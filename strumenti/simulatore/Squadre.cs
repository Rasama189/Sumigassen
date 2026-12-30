using System;
using System.Linq;
using System.Threading.Tasks;
using Sumi.Regole;
using Sumi.Regole.Test;

namespace Sumi.Simulatore
{
    /// <summary>Partite due contro due o tre contro tre tra computer: durata, combo e quanto rende ogni sottoclasse in squadra.</summary>
    static class Squadre
    {
        public static int Gioca(string[] a)
        {
            int n = a.Length > 1 ? int.Parse(a[1]) : 2, quante = a.Length > 2 ? int.Parse(a[2]) : 2000;
            var classi = (Sottoclasse[])Enum.GetValues(typeof(Sottoclasse));
            var esiti = new PartitaASquadre.Esito[quante];
            var vinte = new int[classi.Length];
            var giocate = new int[classi.Length];
            Parallel.For(0, quante, i =>
            {
                (var e, var chi) = PartitaASquadre.ACaso(n, i + 1);
                esiti[i] = e;
                lock (vinte) for (int k = 0; k < chi.Length; k++) { giocate[(int)chi[k]]++; if (e.squadra == k / n + 1) vinte[(int)chi[k]]++; }
            });
            Console.WriteLine($"{n} contro {n}, {quante} partite: durata {esiti.Average(e => e.durata):F0} s, scadute {100f * esiti.Count(e => e.motivo == Motivo.Tempo) / quante:F0}%");
            Console.WriteLine($"combo {esiti.Average(e => e.combo):F1} a partita, infuse {esiti.Average(e => e.infusioni):F1}, soffici {esiti.Average(e => e.soffici):F1}, leggendarie {esiti.Average(e => e.leggendarie):F2}; cure ai compagni {esiti.Average(e => e.cureAiCompagni):F0}; cadute {esiti.Average(e => e.cadute):F2}");
            foreach (int k in Enumerable.Range(0, classi.Length).OrderByDescending(k => (float)vinte[k] / Math.Max(1, giocate[k]))) Console.Write($"{classi[k]} {100f * vinte[k] / Math.Max(1, giocate[k]):F0}%  ");
            Console.WriteLine();
            return 0;
        }
    }
}
