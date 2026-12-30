using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Scorciatoie per costruire le schermate dal codice.</summary>
    public static class Pezzi
    {
        /// <summary>Aggiunge un figlio con la sua classe di stile e lo restituisce.</summary>
        public static T Dentro<T>(this VisualElement padre, T figlio, string classe) where T : VisualElement
        {
            figlio.AddToClassList(classe);
            padre.Add(figlio);
            return figlio;
        }

        public static Button Bottone(string testo, System.Action quando)
        {
            var b = new Button(quando) { text = testo };
            b.ClearClassList();
            return b;
        }

        public static void Mostra(this VisualElement e, bool si) => e.style.display = si ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>Cambia il testo solo se è diverso: riscriverlo ogni fotogramma farebbe ricalcolare tutto.</summary>
        public static void Scrivi(this TextElement dove, string testo)
        {
            if (dove.text != testo) dove.text = testo;
        }

        /// <summary>Tiene un foglio di 1920 per 1080 centrato e intero in una finestra qualsiasi.</summary>
        public static void AdattaA(this VisualElement foglio, VisualElement schermo)
        {
            const float Larghezza = 1920f, Altezza = 1080f;
            schermo.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                float w = schermo.layout.width, h = schermo.layout.height;
                if (!(w > 1f) || !(h > 1f)) return;
                float scala = UnityEngine.Mathf.Min(w / Larghezza, h / Altezza);
                foglio.style.scale = new Scale(new UnityEngine.Vector3(scala, scala, 1f));
                foglio.style.left = (w - Larghezza) / 2f;
                foglio.style.top = (h - Altezza) / 2f;
            });
        }
    }
}
