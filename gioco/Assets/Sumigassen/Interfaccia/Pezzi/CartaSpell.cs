using Sumi.Aspetto;
using Sumi.Regole;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Una delle dodici spell nella schermata di scelta. Quando è presa mostra il tasto che la lancia.</summary>
    public class CartaSpell : Button
    {
        public readonly Spell spell;
        readonly Label tasto = new();
        readonly VisualElement icona = new();
        readonly Label sotto;
        readonly string riga;
        bool presa;

        public CartaSpell(Spell spell)
        {
            this.spell = spell;
            ClearClassList();
            AddToClassList("carta");
            icona.AddToClassList("carta-icona");
            icona.pickingMode = PickingMode.Ignore;
            icona.generateVisualContent += c => Icone.Disegna(c.painter2D, Icone.Di(spell), new Rect(0, 0, icona.layout.width, icona.layout.height), presa ? Color.white : Tavolozza.Di(Schede.ElementoDi(spell.sottoclasse)), 2.4f);
            Add(icona);

            var testi = new VisualElement { pickingMode = PickingMode.Ignore };
            testi.AddToClassList("carta-testi");
            var nome = new Label(spell.nome) { pickingMode = PickingMode.Ignore };
            nome.AddToClassList("carta-nome");
            testi.Add(nome);
            sotto = new Label($"{(spell.Ultimate ? spell.superiore ? "Ultimate superiore" : "Ultimate" : spell.genere.ToString())}{(spell.Castata ? $" · cast {spell.cast:0.#} s" : " · istantanea")}{(spell.costo > 0f ? $" · costo {spell.costo:0}" : "")} · torna in {spell.ricarica:0} s") { pickingMode = PickingMode.Ignore };
            riga = sotto.text;
            sotto.AddToClassList("carta-sotto");
            testi.Add(sotto);
            Add(testi);

            tasto.AddToClassList("carta-tasto");
            tasto.pickingMode = PickingMode.Ignore;
            Add(tasto);
            Imposta("");
        }

        /// <summary>Durante il torneo: perché non si può ancora scegliere. Vuoto se è libera.</summary>
        public void Blocca(string motivo)
        {
            sotto.Scrivi(motivo.Length > 0 ? motivo : riga);
            EnableInClassList("bloccata", motivo.Length > 0);
        }

        /// <summary>Il tasto assegnato, vuoto se la spell non è stata presa.</summary>
        public void Imposta(string quale)
        {
            presa = quale.Length > 0;
            tasto.text = quale;
            tasto.style.visibility = presa ? Visibility.Visible : Visibility.Hidden;
            EnableInClassList("presa", presa);
            icona.MarkDirtyRepaint();
        }
    }
}
