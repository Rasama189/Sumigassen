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
        readonly VisualElement ricarica;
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
            sotto = new Label($"{(spell.Ultimate ? spell.superiore ? "Superiore" : "Ultimate" : spell.genere == Genere.Potenziamento ? "Potenzia" : spell.genere.ToString())}{(spell.Castata ? spell.Ultimate ? $" · {spell.cast:0.#} s" : $" · cast {spell.cast:0.#} s" : " · istantanea")}{(spell.costo > 0f ? $" · costo {spell.costo:0}" : "")}") { pickingMode = PickingMode.Ignore };
            riga = sotto.text;
            sotto.AddToClassList("carta-sotto");
            // La ricarica sta a destra, sempre intera: se manca posto si accorcia il resto della riga.
            var fila = new VisualElement { pickingMode = PickingMode.Ignore };
            fila.AddToClassList("carta-fila");
            fila.Add(sotto);
            ricarica = new VisualElement { pickingMode = PickingMode.Ignore };
            ricarica.AddToClassList("carta-ricarica");
            var orologio = new VisualElement { pickingMode = PickingMode.Ignore };
            orologio.AddToClassList("carta-orologio");
            orologio.generateVisualContent += c => Icone.Disegna(c.painter2D, Icone.Orologio, new Rect(0, 0, orologio.layout.width, orologio.layout.height), presa ? Color.white : Tavolozza.China, 2.6f);
            ricarica.Add(orologio);
            ricarica.Add(new Label($"{spell.ricarica:0} s") { pickingMode = PickingMode.Ignore });
            fila.Add(ricarica);
            testi.Add(fila);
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
            ricarica.Mostra(motivo.Length == 0);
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
            ricarica[0].MarkDirtyRepaint();
        }
    }
}
