using Sumi.Regole;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Quello che sta sopra la testa di un avversario: nome, vita, risorsa, stagger, effetti addosso e lancio in corso.</summary>
    public class Targa : VisualElement
    {
        public const float Larga = 232f;

        public readonly Label nome = new();
        public readonly Barra vita = new("vita"), risorsa = new("risorsa"), scossa = new("scossa");
        public readonly Bollo bollo = new();
        public readonly VisualElement effetti = new(), tacche = new();
        public readonly BarraLancio lancio = new("sopra");

        public Targa()
        {
            AddToClassList("targa");
            pickingMode = PickingMode.Ignore;
            effetti.AddToClassList("effetti");
            tacche.AddToClassList("riga");
            nome.AddToClassList("targa-nome");
            // Dal basso in alto: la risorsa è la più vicina alla testa, gli effetti e il lancio spingono verso l'alto.
            Add(lancio);
            Add(effetti);
            Add(nome);
            var barre = new VisualElement();
            barre.AddToClassList("con-bollo");
            barre.Add(vita);
            barre.Add(risorsa);
            barre.Add(bollo);
            Add(barre);
            Add(scossa);
            Add(tacche);
            for (int i = 0; i < Numeri.StaggerSquadra; i++) { var t = new VisualElement(); t.AddToClassList("stagger"); tacche.Add(t); }
            foreach (VisualElement e in Children()) e.pickingMode = PickingMode.Ignore;
        }

        /// <summary>La mette con la base in un punto dello schermo, un po' più piccola se il personaggio è lontano.</summary>
        public void Posa(Vector2 punto, float distanza, float grandezza)
        {
            style.left = punto.x - Larga / 2f;
            style.top = punto.y;
            style.scale = new Scale(Vector3.one * (Mathf.Clamp(9f / Mathf.Max(1f, distanza), 0.72f, 1f) * grandezza));
        }
    }
}
