using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;

namespace Sumi.Regole.Test
{
    /// <summary>Da lanciare a mano quando si cambiano i numeri: scrive Temp/equilibrio.txt nel progetto.</summary>
    public class TabellaEquilibrio
    {
        [Test, Explicit] public void ScriviTabella()
        {
            var t = new StringBuilder();
            void Riga(string nome, Sottoclasse a, SetSpell sa, Sottoclasse b, SetSpell sb, int quanti)
            {
                var esiti = new List<EquilibrioTest.Esito>();
                for (int i = 0; i < quanti; i++) esiti.Add(EquilibrioTest.Gioca(a, sa, b, sb, 5000 + i * 17));
                t.AppendLine(EquilibrioTest.Riassumi(nome, esiti));
            }
            const Sottoclasse L = Sottoclasse.Lava, G = Sottoclasse.Ghiaccio;
            Riga("Lava base / Ghiaccio base", L, Schede.SetIniziale(L), G, Schede.SetIniziale(G), 300);
            Riga("Lava avanzato / Ghiaccio avanzato", L, Schede.SetAvanzato(L), G, Schede.SetAvanzato(G), 300);
            Riga("Lava base / Ghiaccio avanzato", L, Schede.SetIniziale(L), G, Schede.SetAvanzato(G), 300);
            Riga("Lava avanzato / Ghiaccio base", L, Schede.SetAvanzato(L), G, Schede.SetIniziale(G), 300);
            Riga("Lava base / Lava avanzato", L, Schede.SetIniziale(L), L, Schede.SetAvanzato(L), 300);
            Riga("Ghiaccio base / Ghiaccio avanzato", G, Schede.SetIniziale(G), G, Schede.SetAvanzato(G), 300);
            File.WriteAllText("Temp/equilibrio.txt", t.ToString());
        }
    }
}
