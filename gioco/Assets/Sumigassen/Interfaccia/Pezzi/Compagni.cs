using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>I compagni di squadra, a sinistra: chi sono, quanta vita e risorsa hanno, chi è scelto per le cure.</summary>
    public class Compagni : VisualElement
    {
        sealed class Riga
        {
            public Foglietto foglio;
            public Label nome, nota;
            public Barra vita, risorsa; public Bollo bollo;
        }

        readonly List<Riga> righe = new();
        readonly List<PersonaggioInRete> loro = new();

        public Compagni()
        {
            AddToClassList("compagni");
            pickingMode = PickingMode.Ignore;
            for (int i = 0; i < 2; i++)
            {
                var r = new Riga { foglio = this.Dentro(new Foglietto(41 + i) { pickingMode = PickingMode.Ignore }, "compagno") };
                var testa = r.foglio.Dentro(new VisualElement(), "riga");
                testa.AddToClassList("tra");
                r.nome = testa.Dentro(new Label(), "compagno-nome");
                r.nota = testa.Dentro(new Label(), "compagno-nota");
                var barre = r.foglio.Dentro(new VisualElement(), "con-bollo");
                r.bollo = barre.Dentro(new Bollo(), "bollo");
                r.vita = barre.Dentro(new Barra("vita"), "vita");
                r.risorsa = barre.Dentro(new Barra("risorsa"), "risorsa");
                righe.Add(r);
            }
        }

        public void Aggiorna(PersonaggioInRete io, PersonaggioInRete scelto, uint ora)
        {
            this.Mostra(io.Squadra != 0);
            if (io.Squadra == 0) return;
            loro.Clear();
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (io.Con(p)) loro.Add(p);
            loro.Sort((a, b) => a.Numero.CompareTo(b.Numero));
            for (int i = 0; i < righe.Count; i++)
            {
                Riga r = righe[i];
                r.foglio.Mostra(i < loro.Count);
                if (i >= loro.Count) continue;
                PersonaggioInRete p = loro[i];
                StatoCombattente s = p.Combattente;
                bool vivo = s.vita > 0f;
                float quota = s.vita / (Numeri.Vita * (1f + p.Doti.vita));
                r.nome.Scrivi($"{p.Nome} · {Schede.NomeDi(p.Sottoclasse)}");
                r.nota.Scrivi(!vivo ? "Cancellato" : p.Assente != 0 ? "Scollegato" : ora < p.Azione.chiamaFino ? "Combo!" : p == scelto ? Tasti.Nome("Compagno") + " cure" : "");
                r.nota.EnableInClassList("oro", vivo && ora < p.Azione.chiamaFino);
                r.bollo.Imposta(p.Sottoclasse);
                r.vita.Imposta(quota, Tavolozza.Di(p.Sottoclasse), Mathf.CeilToInt(s.vita).ToString());
                r.risorsa.Imposta(p.Azione.risorsa / Numeri.RisorsaMassima, Tavolozza.RisorsaDi(p.Sottoclasse));
                r.foglio.EnableInClassList("fuori", !vivo);
                r.foglio.EnableInClassList("scelto", p == scelto && vivo);
            }
        }
    }
}
