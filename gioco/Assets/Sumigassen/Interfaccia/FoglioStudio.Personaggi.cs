using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>I personaggi: quali si possiedono, quando si sbloccano gli altri e quanto costano. Qui si scelgono anche i primi due, e si riceve il codice di recupero.</summary>
    public partial class FoglioStudio
    {
        Sottoclasse guardato = Sottoclasse.Lava;
        /// <summary>I primi due, mentre si stanno scegliendo.</summary>
        readonly List<Sottoclasse> scelti = new();

        void PaginaPersonaggi()
        {
            if (Io != null && Io.DaIniziare) { PrimiDue(); return; }
            scelti.Clear();
            string sopra = Io == null ? "Senza account, con altre persone si usano Lava e Ghiaccio. Contro il computer si provano tutte."
                : Io.livello >= Artista.LivelloMassimo ? $"Livello {Io.livello}, il massimo. Hai {Io.crediti} {Premi.Moneta}."
                : $"Livello {Io.livello}. Al prossimo mancano {Artista.NelLivello(Io.esperienza).servono - Artista.NelLivello(Io.esperienza).fatti} punti di esperienza. Hai {Io.crediti} {Premi.Moneta}.";
            Titolo("Personaggi", sopra);
            foreach (Elemento e in System.Enum.GetValues(typeof(Elemento)))
            {
                var riga = RigaElemento(e);
                foreach (Sottoclasse s in System.Enum.GetValues(typeof(Sottoclasse))) if (Schede.ElementoDi(s) == e) Carta(riga, s, StatoDi(s), s == guardato, Mio(s), !Mio(s) && !PuoPrendere(s), () => guardato = s);
            }

            var piede = foglio.Dentro(new VisualElement(), "personaggi-piede");
            Sezione(piede, Schede.NomeDi(guardato));
            Nota(piede, Schede.RuoloDi(guardato));
            Grande(piede, "Vestilo nel guardaroba", () => Apri(Pagina.Guardaroba), chiaro: true);
            if (Io == null || Mio(guardato)) return;
            int prezzo = Artista.PrezzoDi((int)guardato), livello = Artista.LivelloDi((int)guardato);
            if (Io.livello < livello) { Nota(piede, $"Si può prendere dal livello artista {livello}. Intanto la provi contro il computer."); return; }
            Button b = Grande(piede, Io.crediti < prezzo ? $"Costa {prezzo} gocce: te ne mancano {prezzo - Io.crediti}" : $"Prendi per {prezzo} gocce", () => Servizio.Sblocca(guardato));
            b.SetEnabled(Io.crediti >= prezzo);
        }

        void PrimiDue()
        {
            Titolo("I tuoi primi due", "Scegli i due personaggi con cui cominciare. Gli altri si sbloccano salendo di livello, e si prendono con le gocce d'inchiostro che guadagni giocando.");
            foreach (int n in Artista.Semplici)
            {
                var s = (Sottoclasse)n;
                var riga = RigaElemento(Schede.ElementoDi(s));
                Carta(riga, s, Schede.RuoloDi(s), scelti.Contains(s), scelti.Contains(s), false, () =>
                {
                    guardato = s;
                    if (scelti.Remove(s)) return;
                    if (scelti.Count >= Artista.DaScegliere) scelti.RemoveAt(0);
                    scelti.Add(s);
                });
            }
            var piede = foglio.Dentro(new VisualElement(), "personaggi-piede");
            bool pronti = scelti.Count == Artista.DaScegliere;
            Nota(piede, pronti ? "Questa scelta non si cambia, ma gli altri quattro si possono prendere dal livello 3." : "Tocca due personaggi. Puoi provarli tutti contro il computer prima di decidere.");
            Button b = Grande(piede, pronti ? $"Comincia con {Schede.NomeDi(scelti[0])} e {Schede.NomeDi(scelti[1])}" : $"Ne manca{(scelti.Count == 0 ? "no due" : " uno")}", () => { if (scelti.Count == Artista.DaScegliere) Servizio.Inizia(scelti[0], scelti[1]); });
            b.SetEnabled(pronti);
        }

        static bool Mio(Sottoclasse s) => Artista.Ha(Io != null ? Io.possedute : Artista.SenzaConto, (int)s);
        static bool PuoPrendere(Sottoclasse s) => Io != null && Io.livello >= Artista.LivelloDi((int)s);
        static string StatoDi(Sottoclasse s) => Mio(s) ? Io != null ? "È tuo" : "Da usare subito" : PuoPrendere(s) ? $"{Artista.PrezzoDi((int)s)} gocce" : $"Livello {Artista.LivelloDi((int)s)}";

        VisualElement RigaElemento(Elemento e)
        {
            var riga = foglio.Dentro(new VisualElement(), "personaggi-riga");
            var icona = riga.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "personaggi-elemento");
            icona.generateVisualContent += c => Icone.Disegna(c.painter2D, Icone.Di(e), new Rect(0, 0, icona.layout.width, icona.layout.height), Tavolozza.Di(e));
            return riga;
        }

        static void Carta(VisualElement riga, Sottoclasse s, string sotto, bool scelto, bool mio, bool chiuso, System.Action tocca)
        {
            var b = riga.Dentro(Pezzi.Bottone("", tocca), "personaggi-carta");
            b.EnableInClassList("scelto", scelto);
            b.EnableInClassList("mio", mio);
            b.EnableInClassList("chiuso", chiuso);
            b.Dentro(new Label(Schede.NomeDi(s)) { pickingMode = PickingMode.Ignore }, "personaggi-nome");
            b.Dentro(new Label(sotto) { pickingMode = PickingMode.Ignore }, "personaggi-stato");
        }

        void SeguiPersonaggi() => MostraFigura(true, guardato, InUso(Posto.Aspetto));

        // ---------- codice di recupero ----------

        void PaginaCodice()
        {
            string codice = Servizio.CodiceNuovo;
            Titolo("Il tuo codice", "Se dimentichi la parola d'ordine, questo codice è l'unico modo per rientrare. Lo vedi solo adesso: scrivilo su un foglio o salvalo in un posto sicuro, e non darlo a nessuno.");
            foglio.Dentro(new Label(codice), "codice");
            Button copia = null;
            copia = Grande(foglio, "Copia", () => { GUIUtility.systemCopyBuffer = codice; copia.Scrivi("Copiato"); }, chiaro: true);
            Grande(foglio, "L'ho salvato, andiamo avanti", () => Servizio.CodiceCopiato());
        }

        void PaginaRecupero()
        {
            Titolo("Parola d'ordine dimenticata", "Serve il codice ricevuto quando hai creato l'account.");
            TextField nome = Campo(foglio, "Nome", 14), codice = Campo(foglio, "Codice di recupero", 30), parola = null;
            nome.value = AvvioSessione.Nome;
            void Vai() => Servizio?.Recupera(nome.value, codice.value, parola.value);
            parola = Campo(foglio, "Parola d'ordine nuova", 128, segreto: true, invio: Vai);
            Grande(foglio, "Cambia ed entra", Vai);
            Grande(foglio, "Indietro", () => Apri(Pagina.Accesso), chiaro: true);
        }
    }
}
