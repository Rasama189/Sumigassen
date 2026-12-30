using Sumi.Aspetto;
using Sumi.Regole;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Una spell spiegata in una riga: tasto, icona, nome, cosa fa, come parte e quando torna.</summary>
    public class RigaSpell : VisualElement
    {
        readonly Label tasto = new(), nome = new(), testo = new(), tempi = new();
        readonly VisualElement icona = new();
        Spell spell;

        public RigaSpell()
        {
            AddToClassList("riga-spell");
            tasto.AddToClassList("riga-tasto");
            icona.AddToClassList("riga-icona");
            nome.AddToClassList("riga-nome");
            testo.AddToClassList("riga-testo");
            tempi.AddToClassList("riga-tempi");
            foreach (VisualElement e in new[] { tasto, icona, nome, testo, tempi }) { e.pickingMode = PickingMode.Ignore; Add(e); }
            icona.generateVisualContent += c => { if (spell != null) Icone.Disegna(c.painter2D, Icone.Di(spell), new Rect(0, 0, icona.layout.width, icona.layout.height), Tavolozza.Di(Schede.ElementoDi(spell.sottoclasse)), 2.4f); };
        }

        public void Imposta(Spell s, string quale, SetSpell set, in Doti doti)
        {
            this.Mostra(s != null);
            if (s == null) return;
            tasto.Scrivi(quale);
            if (spell == s) return;
            spell = s;
            nome.Scrivi(s.nome);
            testo.Scrivi(s.descrizione);
            tempi.Scrivi((s.Castata ? $"cast {s.cast:0.#} s" : "istantanea") + $"\ntorna in {Azioni.RicaricaDi(s, set, doti):0} s");
            icona.MarkDirtyRepaint();
        }
    }
}
