using System;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Com'è andato il match: chi ha vinto, perché, e i numeri dei due a confronto.</summary>
    public class FoglioFine : VisualElement
    {
        static readonly (string nome, Func<Riepilogo, string> valore)[] Voci =
        {
            ("Danni inflitti", r => r.danni.ToString("0")),
            ("Vita recuperata", r => r.cure.ToString("0")),
            ("Precisione delle spell", r => r.spellLanciate == 0 ? "-" : r.Precisione + "%"),
            ("Colpi parati", r => r.perfette > 0 ? $"{r.parate} ({r.perfette} perfetti)" : r.parate.ToString()),
            ("Cast fermati", r => r.interruzioni.ToString()),
            ("Colpi schivati", r => r.schivate.ToString())
        };

        readonly Label esito, motivo, mio, suo;
        readonly (Label mio, Label suo)[] righe = new (Label, Label)[Voci.Length];
        readonly Button avanti;

        public FoglioFine(Action continua, Action esci)
        {
            var f = this.Dentro(new Foglietto(17) { pickingMode = PickingMode.Position }, "fine-finestra");
            esito = f.Dentro(new Label(), "fine-esito");
            motivo = f.Dentro(new Label(), "fine-motivo");
            var tabella = f.Dentro(new VisualElement(), "fine-tabella");
            (mio, _, suo) = Riga(tabella, "", "testa");
            for (int i = 0; i < Voci.Length; i++)
            {
                (Label a, Label voce, Label b) = Riga(tabella, Voci[i].nome, "");
                righe[i] = (a, b);
            }
            var piede = f.Dentro(new VisualElement(), "finestra-piede");
            var via = piede.Dentro(Pezzi.Bottone("Esci dalla stanza", esci), "menu-bottone");
            via.AddToClassList("chiaro");
            avanti = piede.Dentro(Pezzi.Bottone("Rivincita", continua), "menu-bottone");
        }

        static (Label, Label, Label) Riga(VisualElement dove, string nome, string classe)
        {
            var r = dove.Dentro(new VisualElement(), "fine-riga");
            if (classe.Length > 0) r.AddToClassList(classe);
            return (r.Dentro(new Label(), "fine-mio"), r.Dentro(new Label(nome), "fine-voce"), r.Dentro(new Label(), "fine-suo"));
        }

        public void Aggiorna(IncontroInRete i, PersonaggioInRete io, PersonaggioInRete altro, uint ora)
        {
            StatoIncontro s = i.Stato;
            esito.Scrivi(s.vincitore == 0 ? "Pari" : s.vincitore == io.Numero ? "Vittoria" : "Sconfitta");
            esito.style.color = s.vincitore == io.Numero ? Tavolozza.Sigillo : Tavolozza.China;
            motivo.Scrivi($"{FineMatch.Racconta(i.Motivo)} dopo {s.durata / 60}:{s.durata % 60:00}");
            mio.Scrivi($"{io.Nome} · {Schede.NomeDi(io.Sottoclasse)}");
            suo.Scrivi(altro != null ? $"{altro.Nome} · {Schede.NomeDi(altro.Sottoclasse)}" : "");
            for (int v = 0; v < Voci.Length; v++)
            {
                righe[v].mio.Scrivi(Voci[v].valore(io.Riepilogo));
                righe[v].suo.Scrivi(altro != null ? Voci[v].valore(altro.Riepilogo) : "");
            }
            bool aspetta = io.ContinuaPer == s.ripresa;
            avanti.SetEnabled(!aspetta);
            bool solo = altro == null || altro.Assente != 0;
            avanti.Scrivi((aspetta ? "Aspettiamo l'altro" : solo ? "Continua" : "Rivincita") + $" ({Mathf.CeilToInt(Tempo.Mancano(s.fine, ora))})");
        }
    }
}
