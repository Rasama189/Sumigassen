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
            ("Colpi schivati", r => r.schivate.ToString()),
            ("Combo", r => r.combo.ToString())
        };

        readonly Label esito, motivo, mio, suo;
        readonly (Label mio, Label suo)[] righe = new (Label, Label)[Voci.Length];
        readonly Button avanti;
        readonly RigaPremi premi;
        int ripresa;
        Anagrafe.Premio premio;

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
            premi = f.Dentro(new RigaPremi(), "fine-premi");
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

        // In squadra la colonna degli altri somma tutti gli avversari, la mia tutti noi.
        static Riepilogo Somma(PersonaggioInRete io, bool nostri)
        {
            var r = new Riepilogo();
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
            {
                if (nostri ? p != io && !io.Con(p) : !io.Contro(p)) continue;
                Riepilogo x = p.Riepilogo;
                r.danni += x.danni; r.cure += x.cure; r.subiti += x.subiti;
                r.spellLanciate += x.spellLanciate; r.spellASegno += x.spellASegno; r.parate += x.parate; r.perfette += x.perfette;
                r.schivate += x.schivate; r.ultimate += x.ultimate; r.interruzioni += x.interruzioni; r.combo += x.combo; r.eliminazioni += x.eliminazioni;
            }
            // Una combo la fanno in due: contarla a entrambi la raddoppierebbe.
            r.combo /= 2;
            return r;
        }

        static string Nomi(PersonaggioInRete io, bool nostri)
        {
            string t = nostri ? io.Nome : "";
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (nostri ? io.Con(p) : io.Contro(p)) t += (t.Length > 0 ? ", " : "") + p.Nome;
            return t;
        }

        public void Aggiorna(IncontroInRete i, PersonaggioInRete io, PersonaggioInRete altro, uint ora)
        {
            StatoIncontro s = i.Stato;
            bool vinto = i.HaVinto(io), squadre = i.ASquadre;
            esito.Scrivi(i.Pari ? "Pari" : vinto ? "Vittoria" : "Sconfitta");
            esito.style.color = vinto ? Tavolozza.Sigillo : Tavolozza.China;
            motivo.Scrivi($"{FineMatch.Racconta(i.Motivo)} dopo {s.durata / 60}:{s.durata % 60:00}");
            mio.Scrivi(squadre ? Nomi(io, true) : $"{io.Nome} · {Schede.NomeDi(io.Sottoclasse)}");
            suo.Scrivi(squadre ? Nomi(io, false) : altro != null ? $"{altro.Nome} · {Schede.NomeDi(altro.Sottoclasse)}" : "");
            Riepilogo miei = squadre ? Somma(io, true) : io.Riepilogo, suoi = squadre ? Somma(io, false) : altro != null ? altro.Riepilogo : default;
            for (int v = 0; v < Voci.Length; v++)
            {
                righe[v].mio.Scrivi(Voci[v].valore(miei));
                righe[v].suo.Scrivi(altro != null ? Voci[v].valore(suoi) : "");
            }
            // Le medaglie si sanno subito; gocce e punti li dice il servizio un attimo dopo.
            Anagrafe a = Anagrafe.Attuale;
            if (ripresa != s.ripresa) { ripresa = s.ripresa; premio = null; a?.AspettaPremi(); }
            if (a != null && a.Premi.Count > 0) { premio = a.Premi[^1]; a.Premi.Clear(); }
            premi.Mostra(io.Medaglie);
            premi.Scrivi(premio != null ? RigaPremi.Racconta(premio) : a?.Io != null ? "Sto contando le gocce..." : "");
            // Le combo esistono solo in squadra.
            righe[^1].mio.parent.Mostra(squadre);
            bool aspetta = io.ContinuaPer == s.ripresa;
            avanti.SetEnabled(!aspetta);
            bool solo = altro == null || altro.Assente != 0;
            avanti.Scrivi((aspetta ? squadre ? "Aspettiamo gli altri" : "Aspettiamo l'altro" : solo ? "Continua" : "Rivincita") + $" ({Mathf.CeilToInt(Tempo.Mancano(s.fine, ora))})");
        }
    }
}
