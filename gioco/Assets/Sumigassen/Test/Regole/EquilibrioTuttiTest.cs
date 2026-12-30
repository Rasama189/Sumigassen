using System;
using System.Text;
using NUnit.Framework;

namespace Sumi.Regole.Test
{
    public class EquilibrioTuttiTest
    {
        /// <summary>
        /// Un controllo veloce: pochi duelli per coppia, quindi margini larghi. La misura precisa la fa strumenti/simulatore
        /// con il comando equilibrio, dove ogni sottoclasse deve stare tra il 40% e il 60%.
        /// </summary>
        [Test] public void NessunaSottoclasseDominaOSoccombe()
        {
            var tutte = (Sottoclasse[])Enum.GetValues(typeof(Sottoclasse));
            var vinte = new int[tutte.Length];
            float durata = 0f;
            int duelli = 0;
            for (int i = 0; i < tutte.Length; i++)
                for (int j = i + 1; j < tutte.Length; j++)
                    for (int d = 0; d < 2; d++)
                    {
                        Sottoclasse a = tutte[d == 0 ? i : j], b = tutte[d == 0 ? j : i];
                        var e = EquilibrioTest.Gioca(a, d == 0 ? Schede.SetIniziale(a) : Schede.SetAvanzato(a), b, d == 0 ? Schede.SetIniziale(b) : Schede.SetAvanzato(b), 400 + i * 37 + j + d);
                        vinte[(e.vincitore == 1) == (d == 0) ? i : j]++;
                        durata += e.durata;
                        duelli++;
                    }
            var t = new StringBuilder();
            for (int i = 0; i < tutte.Length; i++) t.AppendLine($"{tutte[i]} {100 * vinte[i] / (2 * (tutte.Length - 1))}%");
            for (int i = 0; i < tutte.Length; i++) Assert.That(100f * vinte[i] / (2 * (tutte.Length - 1)), Is.InRange(22f, 78f), t.ToString());
            Assert.That(durata / duelli, Is.InRange(75f, 105f), $"durata media {durata / duelli} secondi");
        }
    }
}
