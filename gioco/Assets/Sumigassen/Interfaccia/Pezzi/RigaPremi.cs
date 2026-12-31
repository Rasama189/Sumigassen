using System.Collections.Generic;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Ciò che si è guadagnato: medaglie, gocce d'inchiostro e lega.</summary>
    public class RigaPremi : VisualElement
    {
        readonly VisualElement medaglie;
        readonly Label testo;
        ulong viste = ulong.MaxValue;

        public RigaPremi()
        {
            AddToClassList("premi");
            medaglie = this.Dentro(new VisualElement(), "premi-medaglie");
            testo = this.Dentro(new Label(), "premi-testo");
        }

        public RigaPremi(Anagrafe.Premio p) : this()
        {
            ulong m = 0;
            foreach (int id in p.medaglie) m |= 1UL << (id - 1);
            Mostra(m, p.nuove);
            testo.Scrivi(Racconta(p));
        }

        public static string Racconta(Anagrafe.Premio p)
        {
            string t = $"<b>+{p.crediti}</b> {Premi.Moneta}";
            if (p.esperienza > 0) t += $", <b>+{p.esperienza}</b> esperienza";
            if (p.livello > p.livelloPrima)
            {
                t += $"\n<b>Ora sei un artista di livello {p.livello}!</b>";
                var nuovi = new List<string>();
                foreach (int s in Artista.SbloccateTra(p.livelloPrima, p.livello)) if (Anagrafe.Attuale?.Io is not { } io || !io.Ha((Sottoclasse)s)) nuovi.Add(Schede.NomeDi((Sottoclasse)s));
                var regali = new List<string>();
                foreach (var (capo, quale) in Sblocchi.RegalatiTra(p.livelloPrima, p.livello)) regali.Add(Guardaroba.Nome(capo, quale));
                if (regali.Count > 0) t += (regali.Count == 1 ? " Nel guardaroba c'è un regalo: " : " Nel guardaroba ci sono dei regali: ") + string.Join(", ", regali) + ".";
                if (nuovi.Count > 0) t += " Puoi prendere " + string.Join(", ", nuovi) + ".";
            }
            if (string.IsNullOrEmpty(p.dopo)) return t;
            string segno = p.punti >= 0 ? "+" : "";
            t += $"\n<b>{segno}{p.punti}</b> punti lega. ";
            return t + (p.prima != p.dopo ? $"Da {p.prima} a <b>{p.dopo}</b>" : p.dopo);
        }

        /// <summary>Le medaglie appena prese, un bit per ognuna. Quelle nuove per l'album lo dicono.</summary>
        public void Mostra(ulong prese, ICollection<int> nuove = null)
        {
            if (prese == viste) return;
            viste = prese;
            medaglie.Clear();
            for (int id = 1; id <= Medaglie.Tutte.Length; id++)
            {
                if ((prese >> (id - 1) & 1) == 0) continue;
                Medaglia m = Medaglie.Trova(id);
                var x = medaglie.Dentro(new VisualElement(), "premi-medaglia");
                x.Add(new Gettone(m, true, 46f));
                x.Dentro(new Label(nuove != null && nuove.Contains(id) ? $"{m.nome}\n<size=14>Nuova</size>" : m.nome), "premi-nome");
            }
        }

        public void Scrivi(string t) => testo.Scrivi(t);
    }
}
