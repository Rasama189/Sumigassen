using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// Il guardaroba: si tocca un pezzo o una tinta e il personaggio cambia subito. Ogni sottoclasse ha il suo abito, salvato su questo PC.
    /// In questa versione di prova è tutto aperto: livelli, medaglie e gocce arriveranno dopo.
    /// </summary>
    public partial class FoglioStudio
    {
        const int PerRiga = 6;

        static readonly (Capo capo, string nome, int inquadra)[] RepartiAbiti =
        {
            (Capo.Corporatura, "Corpo", 0), (Capo.Espressione, "Viso", 1), (Capo.Capelli, "Capelli", 1), (Capo.Segno, "Segni", 1), (Capo.Cappello, "Testa", 1), (Capo.Armatura, "Busto", 2),
            (Capo.Spalle, "Spalle", 2), (Capo.Guanti, "Mani", 2), (Capo.Gambali, "Gambe", 3), (Capo.Stivali, "Piedi", 3), (Capo.Mantello, "Schiena", 4)
        };

        Capo reparto = Capo.Corporatura;
        readonly List<VisualElement> bottoniPezzi = new(), bottoniTinte = new();
        Label nomeTinta;

        Abito AbitoMio => Guardaroba.Vero(Armadio.Di(guardato), guardato);

        void PaginaGuardaroba()
        {
            foglio.Dentro(new Label("Guardaroba"), "studio-pagina-titolo");
            var riga = foglio.Dentro(new VisualElement(), "guardaroba-chi");
            riga.Dentro(Pezzi.Bottone("<", () => Sposta(-1)), "guardaroba-freccia");
            riga.Dentro(new Label(Schede.NomeDi(guardato)), "guardaroba-nome");
            riga.Dentro(Pezzi.Bottone(">", () => Sposta(1)), "guardaroba-freccia");

            var reparti = foglio.Dentro(new VisualElement(), "studio-reparti");
            foreach (var (capo, nome, inquadra) in RepartiAbiti)
                reparti.Dentro(Pezzi.Bottone(nome, () => { reparto = capo; ritratto?.Inquadra(inquadra); }), "studio-reparto").EnableInClassList("aperto", capo == reparto);

            bottoniPezzi.Clear();
            var elenco = foglio.Dentro(new ScrollView(), "guardaroba-pezzi");
            elenco.AddToClassList("studio-elenco");
            Texture2D figurine = Resources.Load<Texture2D>("Guardaroba/figurine_" + reparto);
            int quanti = Guardaroba.Quanti(reparto), righe = Mathf.CeilToInt(quanti / (float)PerRiga);
            for (int i = 0; i < quanti; i++)
            {
                int quale = i;
                var b = elenco.Dentro(Pezzi.Bottone("", () => Indossa(reparto, quale)), "guardaroba-pezzo");
                b.Dentro(new Image { image = figurine, uv = new Rect(i % PerRiga / (float)PerRiga, 1f - (i / PerRiga + 1f) / righe, 1f / PerRiga, 1f / righe), scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }, "guardaroba-figurina");
                b.Dentro(new Label(Guardaroba.Nome(reparto, i)) { pickingMode = PickingMode.Ignore }, "guardaroba-pezzo-nome");
                bottoniPezzi.Add(b);
            }

            Capo tinta = Guardaroba.TintaDi(reparto);
            Stile stile = Stili.Di(guardato, InUso(Posto.Aspetto));
            nomeTinta = foglio.Dentro(new Label(), "studio-nota");
            nomeTinta.style.marginBottom = 4;
            bottoniTinte.Clear();
            var tinte = foglio.Dentro(new VisualElement(), "guardaroba-tinte");
            for (int i = 0; i < Guardaroba.Quanti(tinta); i++)
            {
                int quale = i;
                var b = tinte.Dentro(Pezzi.Bottone("", () => Indossa(tinta, quale)), "guardaroba-tinta");
                foreach (Color c in Tinte.Campioni(tinta, i, stile)) b.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "studio-colore").style.backgroundColor = c;
                bottoniTinte.Add(b);
            }

            var piede = foglio.Dentro(new VisualElement(), "guardaroba-piede");
            Grande(piede, "Tinta a tutto", TintaPerTutto, chiaro: true);
            Grande(piede, "A caso", () => Armadio.Metti(guardato, Guardaroba.ACaso(new System.Random())), chiaro: true);
            Grande(piede, "Come nasce", () => Armadio.Metti(guardato, default), chiaro: true);
        }

        void Sposta(int di)
        {
            int quante = System.Enum.GetValues(typeof(Sottoclasse)).Length;
            guardato = (Sottoclasse)(((int)guardato + di + quante) % quante);
        }

        void Indossa(Capo capo, int quale) => Armadio.Metti(guardato, AbitoMio.Con(capo, quale));

        // La tinta del posto aperto passa a tutti i vestiti. Dal corpo o dal viso si usa quella del busto.
        void TintaPerTutto()
        {
            Abito a = AbitoMio;
            int tinta = a[System.Array.IndexOf(Guardaroba.Vestiti, reparto) >= 0 ? Guardaroba.TintaDi(reparto) : Capo.TintaArmatura];
            foreach (Capo c in Guardaroba.Vestiti) a = a.Con(Guardaroba.TintaDi(c), tinta);
            Armadio.Metti(guardato, a);
        }

        static string NomeTinta(Capo tinta, int quale) => tinta switch
        {
            Capo.Pelle => "Colore della pelle", Capo.Iride => quale == 0 ? "Colore degli occhi: quello della sottoclasse" : "Colore degli occhi", Capo.TintaCapelli => quale == 0 ? "Colore dei capelli: quello della sottoclasse" : "Colore dei capelli",
            Capo.TintaSegno => quale == 0 ? "Tinta: la sua" : "Tinta: " + Tinte.Vestiti[quale].nome, _ => "Tinta: " + Tinte.Vestiti[quale].nome
        };

        void SeguiGuardaroba()
        {
            MostraFigura(true, guardato, InUso(Posto.Aspetto));
            Abito a = AbitoMio;
            Capo tinta = Guardaroba.TintaDi(reparto);
            for (int i = 0; i < bottoniPezzi.Count; i++) bottoniPezzi[i].EnableInClassList("scelto", i == a[reparto]);
            for (int i = 0; i < bottoniTinte.Count; i++) bottoniTinte[i].EnableInClassList("scelto", i == a[tinta]);
            nomeTinta?.Scrivi(NomeTinta(tinta, a[tinta]));
        }

        // Trascinando sul personaggio lo si gira.
        void SiGira(VisualElement e)
        {
            e.RegisterCallback<PointerDownEvent>(p => { if (p.button == 0) e.CapturePointer(p.pointerId); });
            e.RegisterCallback<PointerMoveEvent>(p => { if (e.HasPointerCapture(p.pointerId)) ritratto.Gira(-p.deltaPosition.x * 0.6f); });
            e.RegisterCallback<PointerUpEvent>(p => e.ReleasePointer(p.pointerId));
        }
    }
}
