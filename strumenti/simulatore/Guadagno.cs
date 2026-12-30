using System;
using System.Linq;
using System.Threading.Tasks;
using Sumi.Regole;
using Sumi.Regole.Test;

namespace Sumi.Simulatore
{
    /// <summary>Quante gocce e quanta esperienza si prendono in un'ora, giocando come un computer medio. Serve a scegliere prezzi e livelli.</summary>
    static class Guadagno
    {
        /// <summary>Scegliere, aspettare che comincino tutti e leggere la fine: tempo che passa senza combattere.</summary>
        const double Contorno = 60;

        public static int Misura(string[] a)
        {
            int quanti = a.Length > 1 ? int.Parse(a[1]) : 2000;
            var classi = (Sottoclasse[])Enum.GetValues(typeof(Sottoclasse));
            var gocce = new double[quanti];
            var punti = new double[quanti];
            var secondi = new double[quanti];
            Parallel.For(0, quanti, g =>
            {
                var caso = new Random(g * 17 + 3);
                Sottoclasse x = classi[caso.Next(classi.Length)], y = classi[caso.Next(classi.Length)];
                var e = EquilibrioTest.Gioca(x, Schede.SetAvanzato(x), y, Schede.SetAvanzato(y), g * 41 + 1, 0.55f, racconta: (io, _) =>
                {
                    gocce[g] = Premi.Medaglie(Medaglie.DelMatch(io)) + Premi.Partita(io.vinto);
                    punti[g] = Artista.Esperienza("duello", io.vinto, 0, false);
                });
                secondi[g] = e.durata + Contorno;
            });
            double ore = secondi.Sum() / 3600, allOra = gocce.Sum() / ore, esperienza = punti.Sum() / ore;
            double finoAlMassimo = Enumerable.Range(1, Artista.LivelloMassimo - 1).Sum(Artista.Serve) / esperienza;
            int costo = classi.Sum(s => Artista.PrezzoDi((int)s)) - 2 * Artista.PrezzoDi(Artista.Semplici[0]);
            Console.WriteLine($"{quanti} duelli da {secondi.Average():F0} secondi con le attese: {allOra:F0} gocce e {esperienza:F0} esperienza all'ora");
            Console.WriteLine($"  Livello {Artista.LivelloMassimo} in {finoAlMassimo:F0} ore. In quel tempo {allOra * finoAlMassimo:F0} gocce; tutte le sottoclassi ne costano {costo}, il {100 * costo / (allOra * finoAlMassimo):F0}%");
            return 0;
        }
    }
}
