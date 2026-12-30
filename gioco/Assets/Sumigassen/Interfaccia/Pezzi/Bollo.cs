using Sumi.Aspetto;
using Sumi.Regole;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Il bollo accanto alle barre: icona e colore dicono la sottoclasse, comunque sia vestito il personaggio.</summary>
    public class Bollo : VisualElement
    {
        Sottoclasse? chi;

        public Bollo()
        {
            AddToClassList("bollo");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += c =>
            {
                if (chi is not { } s || layout.width < 4f) return;
                float bordo = layout.width * 0.17f;
                Icone.Disegna(c.painter2D, IconeSottoclassi.Di(s), new Rect(bordo, bordo, layout.width - 2f * bordo, layout.height - 2f * bordo), Color.white, 2.3f);
            };
        }

        public void Imposta(Sottoclasse s)
        {
            if (chi == s) return;
            chi = s;
            style.backgroundColor = Tavolozza.Di(s);
            MarkDirtyRepaint();
        }
    }
}
