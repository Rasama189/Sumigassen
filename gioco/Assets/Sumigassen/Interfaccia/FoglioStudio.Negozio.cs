using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Il negozio: si tocca una cosa e la si vede subito nella stanza, o addosso al proprio combattente. Poi si decide.</summary>
    public partial class FoglioStudio
    {
        static readonly (Posto posto, string nome)[] Reparti =
        {
            (Posto.Aspetto, "Combattenti"), (Posto.Manica, "Vestito"), (Posto.Mano, "Mano"), (Posto.Matita, "Matita"), (Posto.Tela, "Foglio"),
            (Posto.Lampada, "Lampada"), (Posto.Finestra, "Finestra"), (Posto.Scrivania, "Scrivania"), (Posto.Parete, "Parete")
        };

        Posto posto = Posto.Aspetto;
        /// <summary>L'articolo che si sta provando, zero se si guarda solo ciò che si ha.</summary>
        int provato;
        Ritratto ritratto;

        int InUso(Posto p) => Io != null ? Io.InUso(p) : Negozio.DiBase(p).id;

        // La stanza mostra ciò che si usa, più la cosa che si sta provando.
        void Arreda()
        {
            Studio s = Studio.Attuale;
            if (s == null) return;
            s.Possiede(Io != null ? Io.possedute : Artista.SenzaConto);
            foreach (var (p, _) in Reparti)
                if (p != Posto.Aspetto) s.Metti(aperta == Pagina.Negozio && provato != 0 && Negozio.Trova(provato).posto == p ? provato : InUso(p));
        }

        void PaginaNegozio()
        {
            Titolo("Negozio", Io == null ? "Guarda e prova quello che vuoi. Per prenderlo serve un account." : $"Hai {Io.crediti} {Premi.Moneta}. Si guadagnano solo giocando, e niente di ciò che prendi ti rende più forte.");
            var reparti = foglio.Dentro(new VisualElement(), "studio-reparti");
            foreach (var (p, nome) in Reparti)
            {
                Posto quale = p;
                reparti.Dentro(Pezzi.Bottone(nome, () => { posto = quale; provato = 0; }), "studio-reparto").EnableInClassList("aperto", p == posto);
            }
            var griglia = foglio.Dentro(new VisualElement(), "studio-articoli");
            int scelto = provato != 0 ? provato : InUso(posto);
            foreach (Articolo a in Negozio.Tutti)
            {
                if (a.posto != posto) continue;
                int id = a.id;
                bool suo = Io != null ? Io.Suo(id) : a.Gratis;
                var b = griglia.Dentro(Pezzi.Bottone("", () => provato = id), "studio-articolo");
                b.EnableInClassList("scelto", id == scelto);
                var colori = b.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "studio-colori");
                int quanti = a.posto == Posto.Finestra ? 2 : a.colori.Length;
                // I colori di sempre dipendono da chi si gioca: si mostrano i suoi.
                Stile mio = Stili.Di(OpzioniGioco.UltimaScelta.sottoclasse);
                if (quanti == 0) foreach (Color c in new[] { mio.abito, mio.abitoOmbra, mio.vivo }) colori.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "studio-colore").style.backgroundColor = c;
                for (int i = 0; i < quanti; i++) colori.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "studio-colore").style.backgroundColor = Stili.Colore(a, i);
                b.Dentro(new Label(a.nome) { pickingMode = PickingMode.Ignore }, "studio-articolo-nome");
                b.Dentro(new Label(id == InUso(posto) ? "In uso" : suo ? "È tuo" : $"{a.prezzo} gocce") { pickingMode = PickingMode.Ignore }, "studio-articolo-prezzo");
            }

            Articolo ora = Negozio.Trova(scelto);
            var piede = foglio.Dentro(new VisualElement(), "studio-piede");
            piede.Dentro(new Label(ora.nome), "studio-sezione");
            if (scelto == InUso(posto) || Io == null) return;
            if (Io.Suo(scelto)) Grande(piede, "Usa questo", () => Servizio.Usa(scelto));
            else
            {
                Button b = Grande(piede, $"Prendi per {ora.prezzo} gocce", () => Servizio.Compra(scelto));
                b.SetEnabled(Io.crediti >= ora.prezzo);
                if (Io.crediti < ora.prezzo) Nota(piede, $"Te ne mancano {ora.prezzo - Io.crediti}.");
            }
        }

        Image figura;

        void SeguiNegozio()
        {
            MostraFigura(posto == Posto.Aspetto, OpzioniGioco.UltimaScelta.sottoclasse, provato != 0 ? provato : InUso(Posto.Aspetto));
        }

        // Il personaggio accanto alla pagina.
        void MostraFigura(bool vesti, Sottoclasse chi, int aspetto)
        {
            if (ritratto == null) ritratto = Object.FindAnyObjectByType<Ritratto>();
            if (figura == null && ritratto != null)
            {
                figura = new Image { image = ritratto.Immagine, scaleMode = ScaleMode.ScaleToFit };
                figura.AddToClassList("studio-figura");
                SiGira(figura, gradi => ritratto.Gira(gradi));
            }
            if (figura == null) return;
            if (figura.parent == null) Insert(0, figura);
            figura.Mostra(vesti);
            if (vesti) ritratto.Mostra(chi, aspetto);
            else ritratto.Spegni();
        }

        void LasciaNegozio()
        {
            provato = 0;
            figura?.RemoveFromHierarchy();
            bozzaDi = null;
            if (ritratto != null) ritratto.Spegni();
        }
    }
}
